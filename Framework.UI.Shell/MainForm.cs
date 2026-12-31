using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.Core;
using Sunny.UI;

namespace Framework.UI.Shell
{
    /// <summary>
    /// P01 主框架（宿主窗体）：单窗体 + 内嵌页面，固定常驻、不参与清单勾选。
    /// 依据 v2.0 正式版 4.1 节 P01、图 3（全局操作区 / 导航栏 / 页面容器 / 底部状态条）与 4.2 节按钮语义表。
    /// II 轮首版：界面控件用 SunnyUI（B5 由 Fly 确认可用，3.10.0 放 packages/ 目录，不引入反射加载）。
    /// 页面只经 IHostContext 取服务（图 7 ③ 边界）；P01 自己不碰驱动、不直接 new 流程对象。
    /// ponytail: 不建设计器 / .resx / 页面基类 / 主题管理器，控件在构造里 new 出来 + Dock 摆放。
    /// 本版只落：全局按钮区（启动 / 停止 / 复位）+ 导航栏 + 页面容器 + 底部状态条；
    /// 报警横幅 P11、登录锁屏 P14、手/自动、模式、急停按钮、通讯状态灯按 Q3 留后（HTML 11.17 节）。
    /// </summary>
    public class MainForm : UIForm
    {
        private readonly IHostContext context;
        private readonly ILogService log;
        private readonly ILocalization localization;
        private readonly RuntimeData runtime;
        private readonly IAuthService auth;
        private readonly EventBus events;
        private readonly PluginManager plugins;

        private readonly UIPanel topPanel = new UIPanel();
        private readonly UIPanel bottomPanel = new UIPanel();
        private readonly UIPanel pageContainer = new UIPanel();
        private readonly UINavMenu navMenu = new UINavMenu();
        private readonly UIButton btnStart = new UIButton();
        private readonly UIButton btnStop = new UIButton();
        private readonly UIButton btnReset = new UIButton();
        private readonly UILabel lblState = new UILabel();
        private readonly UILedBulb ledState = new UILedBulb();
        private readonly UILabel lblUser = new UILabel();
        private readonly UILabel lblStep = new UILabel();
        private readonly UILabel lblAlarmCount = new UILabel();
        private readonly UILabel lblTime = new UILabel();
        private readonly Timer refreshTimer = new Timer();

        private readonly List<NavEntry> pages = new List<NavEntry>();
        private int currentPage = -1;
        private RuntimeState state = RuntimeState.Idle;

        public MainForm(IHostContext context)
        {
            this.context = context;
            log = Get<ILogService>();
            localization = Get<ILocalization>();
            runtime = Get<RuntimeData>();
            auth = Get<IAuthService>();
            events = Get<EventBus>();
            plugins = Get<PluginManager>();

            BuildLayout();
            BuildPages();
            if (events != null)
            {
                events.Subscribe("StateChanged", OnBusStateChanged);
            }
            ApplyLanguage();

            state = runtime == null ? RuntimeState.Idle : runtime.State;
            ApplyState(state);
            RefreshStatus();

            refreshTimer.Interval = 1000;
            refreshTimer.Tick += RefreshTimer_Tick;
            refreshTimer.Start();
            Log("P01 主窗体已创建：已挂载页面 " + pages.Count + " 个，默认页 "
                + (currentPage < 0 ? "无" : pages[currentPage].View.PluginId));
        }

        /// <summary>已挂载页面数（导航实际装上的，非控件实现的会被跳过）</summary>
        public int PageCount
        {
            get { return pages.Count; }
        }

        // ---- 布局 ----

        private void BuildLayout()
        {
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(960, 600);

            // 顶部：全局操作区（4.2 表：本版只做启动 / 停止 / 复位 + 状态灯）
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 56;
            topPanel.RectSides = ToolStripStatusLabelBorderSides.None;

            btnStart.Location = new Point(16, 10);
            btnStart.Size = new Size(96, 36);
            btnStart.Click += delegate { SendCommand("Start"); };

            btnStop.Location = new Point(120, 10);
            btnStop.Size = new Size(96, 36);
            btnStop.Click += delegate { SendCommand("Stop"); };

            btnReset.Location = new Point(224, 10);
            btnReset.Size = new Size(96, 36);
            btnReset.Click += delegate { SendCommand("Reset"); };

            ledState.Location = new Point(344, 18);
            ledState.Size = new Size(20, 20);
            ledState.On = true;

            lblState.Location = new Point(372, 14);
            lblState.Size = new Size(320, 28);
            lblState.TextAlign = ContentAlignment.MiddleLeft;

            topPanel.Controls.Add(btnStart);
            topPanel.Controls.Add(btnStop);
            topPanel.Controls.Add(btnReset);
            topPanel.Controls.Add(ledState);
            topPanel.Controls.Add(lblState);

            // 左侧：导航栏
            navMenu.Dock = DockStyle.Left;
            navMenu.Width = 180;
            navMenu.MenuItemClick += NavMenu_MenuItemClick;

            // 中间：页面容器（同一时刻只显示一页）
            pageContainer.Dock = DockStyle.Fill;
            pageContainer.RectSides = ToolStripStatusLabelBorderSides.None;

            // 底部：状态条（当前用户 / 当前步 / 报警数 / 时间）
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 36;
            bottomPanel.RectSides = ToolStripStatusLabelBorderSides.None;

            lblUser.Location = new Point(16, 8);
            lblUser.Size = new Size(200, 20);
            lblUser.TextAlign = ContentAlignment.MiddleLeft;

            lblStep.Location = new Point(232, 8);
            lblStep.Size = new Size(180, 20);
            lblStep.TextAlign = ContentAlignment.MiddleLeft;

            lblAlarmCount.Location = new Point(428, 8);
            lblAlarmCount.Size = new Size(160, 20);
            lblAlarmCount.TextAlign = ContentAlignment.MiddleLeft;

            lblTime.Location = new Point(620, 8);
            lblTime.Size = new Size(280, 20);
            lblTime.TextAlign = ContentAlignment.MiddleLeft;

            bottomPanel.Controls.Add(lblUser);
            bottomPanel.Controls.Add(lblStep);
            bottomPanel.Controls.Add(lblAlarmCount);
            bottomPanel.Controls.Add(lblTime);

            // 停靠顺序：先加边缘、最后把 Fill 提到最前，让它占剩余空间
            Controls.Add(pageContainer);
            Controls.Add(navMenu);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);
            pageContainer.BringToFront();
        }

        // ---- 页面装配 ----

        /// <summary>
        /// 按清单 Order 升序把已挂载页面挂到导航：页面控件 Dock=Fill 塞进容器，
        /// 清单标 DefaultPage 的当默认页（没有就取第一个）。非 Control 的页面跳过并记日志。
        /// </summary>
        private void BuildPages()
        {
            if (plugins == null)
            {
                return;
            }
            IPluginView[] views = plugins.GetViews();
            // 插入排序：按 Manifest.Order 升序，无清单的排后，稳定
            List<KeyValuePair<int, IPluginView>> sorted = new List<KeyValuePair<int, IPluginView>>();
            for (int i = 0; i < views.Length; i++)
            {
                PluginManifest manifest = plugins.GetManifest(views[i].PluginId);
                int order = manifest == null ? int.MaxValue : manifest.Order;
                int pos = sorted.Count;
                while (pos > 0 && sorted[pos - 1].Key > order)
                {
                    pos--;
                }
                sorted.Insert(pos, new KeyValuePair<int, IPluginView>(order, views[i]));
            }

            int defaultIndex = -1;
            for (int i = 0; i < sorted.Count; i++)
            {
                IPluginView view = sorted[i].Value;
                Control control = view as Control;
                if (control == null)
                {
                    Warn("页面不是 WinForms 控件，P01 跳过挂载：" + view.PluginId);
                    continue;
                }
                PluginManifest manifest = plugins.GetManifest(view.PluginId);
                string key = manifest != null && !string.IsNullOrEmpty(manifest.DisplayNameKey)
                    ? manifest.DisplayNameKey : view.DisplayNameKey;
                string title = L(key);
                if (string.IsNullOrEmpty(title))
                {
                    title = view.PluginId;
                }

                control.Dock = DockStyle.Fill;
                control.Visible = false;
                pageContainer.Controls.Add(control);

                int index = pages.Count;
                pages.Add(new NavEntry(view, control));
                navMenu.CreateNode(title, index);
                if (manifest != null && manifest.DefaultPage && defaultIndex < 0)
                {
                    defaultIndex = index;
                }
            }

            if (pages.Count == 0)
            {
                Warn("清单里没有可挂载的页面，主窗体只显示空容器");
                return;
            }
            if (defaultIndex < 0)
            {
                defaultIndex = 0;
            }
            ShowInitialPage(defaultIndex);
        }

        /// <summary>
        /// 首次显示默认页：其余页在 PluginManager 挂载阶段已被 OnActivate 过一次，这里补 OnDeactivate 抵消；
        /// 默认页在挂载阶段已 OnActivate，不重复调用（4.4 表五阶段 / 11.17 节 II4）。
        /// </summary>
        private void ShowInitialPage(int index)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                if (i == index)
                {
                    continue;
                }
                try
                {
                    pages[i].View.OnDeactivate();
                }
                catch (Exception ex)
                {
                    Error("页面 OnDeactivate 失败：" + pages[i].View.PluginId + "，" + ex.Message);
                }
            }
            currentPage = index;
            pages[index].Control.Visible = true;
            pages[index].Control.BringToFront();
            navMenu.SelectPage(index);
        }

        private void NavMenu_MenuItemClick(TreeNode node, NavMenuItem item, int pageIndex)
        {
            SwitchPage(pageIndex);
        }

        private void SwitchPage(int index)
        {
            if (index < 0 || index >= pages.Count || index == currentPage)
            {
                return;
            }
            if (currentPage >= 0)
            {
                NavEntry old = pages[currentPage];
                old.Control.Visible = false;
                try
                {
                    old.View.OnDeactivate();
                }
                catch (Exception ex)
                {
                    Error("页面 OnDeactivate 失败：" + old.View.PluginId + "，" + ex.Message);
                }
            }
            NavEntry now = pages[index];
            currentPage = index;
            now.Control.Visible = true;
            now.Control.BringToFront();
            try
            {
                now.View.OnActivate();
            }
            catch (Exception ex)
            {
                Error("页面 OnActivate 失败：" + now.View.PluginId + "，" + ex.Message);
            }
            Log("切换页面：" + now.View.PluginId);
        }

        // ---- 全局按钮 ----

        /// <summary>4.2 表：按钮只投命令，由流程层校验后执行；不直接调驱动 / 流程对象</summary>
        private void SendCommand(string command)
        {
            if (context == null)
            {
                return;
            }
            context.Send(command);
            if (log != null)
            {
                log.Operation(auth == null ? string.Empty : auth.CurrentUser, "P01 按钮投递命令 " + command);
            }
        }

        // ---- 状态与刷新 ----

        private void OnBusStateChanged(string stateText)
        {
            RuntimeState parsed;
            if (!Enum.TryParse(stateText, out parsed))
            {
                return;
            }
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string>(OnBusStateChanged), stateText);
                }
                catch (InvalidOperationException)
                {
                    // 窗体正在关闭，丢弃这一次刷新（ObjectDisposedException 是它的子类）
                }
                return;
            }
            ApplyState(parsed);
        }

        private void ApplyState(RuntimeState value)
        {
            state = value;
            lblState.Text = L("F_Status_State") + ": " + L("F_State_" + value);
            ledState.Color = StateColor(value);
            // 4.2 表：启动只在空闲；停止只在自动 / 暂停；复位只在异常或空闲（自动运行中禁止）
            btnStart.Enabled = value == RuntimeState.Idle;
            btnStop.Enabled = value == RuntimeState.Auto || value == RuntimeState.Pause;
            btnReset.Enabled = value == RuntimeState.Fault || value == RuntimeState.Idle;
            if (plugins != null)
            {
                plugins.OnStateChanged(value);
            }
        }

        private void RefreshStatus()
        {
            string user = auth == null ? string.Empty : auth.CurrentUser;
            lblUser.Text = L("F_Status_User") + ": " + (string.IsNullOrEmpty(user) ? "-" : user);
            lblStep.Text = L("F_P05_Step") + ": " + (runtime == null ? 0 : runtime.CurrentStep);
            lblAlarmCount.Text = L("F_Status_AlarmCount") + ": "
                + (runtime == null ? 0 : runtime.GetAlarmSnapshot().Length);
            lblTime.Text = L("F_Status_Time") + ": " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (!IsDisposed)
            {
                RefreshStatus();
            }
        }

        /// <summary>状态灯配色：空闲灰 / 自动绿 / 暂停橙 / 异常红 / 复位中蓝（界面表现，不改状态机）</summary>
        private static Color StateColor(RuntimeState value)
        {
            switch (value)
            {
                case RuntimeState.Auto: return Color.FromArgb(0, 180, 90);
                case RuntimeState.Pause: return Color.FromArgb(240, 160, 0);
                case RuntimeState.Fault: return Color.FromArgb(220, 40, 40);
                case RuntimeState.Resetting: return Color.FromArgb(0, 120, 215);
                default: return Color.FromArgb(140, 140, 140);
            }
        }

        // ---- 多语言（BB7：启动时选定，挂载时调一次，不做热切换） ----

        private void ApplyLanguage()
        {
            Text = L("F_AppTitle");
            btnStart.Text = L("F_Btn_Start");
            btnStop.Text = L("F_Btn_Stop");
            btnReset.Text = L("F_Btn_Reset");
        }

        // ---- 收尾 ----

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            refreshTimer.Stop();
            if (events != null)
            {
                events.Unsubscribe("StateChanged", OnBusStateChanged);
            }
            base.OnFormClosed(e);
        }

        // ---- 小工具 ----

        private T Get<T>() where T : class
        {
            return context == null ? null : context.Get(typeof(T)) as T;
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }

        private void Log(string text)
        {
            if (log != null)
            {
                log.Info("P01", text);
            }
        }

        private void Warn(string text)
        {
            if (log != null)
            {
                log.Warn("P01", text);
            }
        }

        private void Error(string text)
        {
            if (log != null)
            {
                log.Error("P01", text);
            }
        }

        /// <summary>导航条目：页面契约 + 页面控件（页面本身是 UserControl）</summary>
        private sealed class NavEntry
        {
            public NavEntry(IPluginView view, Control control)
            {
                View = view;
                Control = control;
            }

            public IPluginView View { get; private set; }

            public Control Control { get; private set; }
        }
    }
}
