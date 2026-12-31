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
    /// JJ 轮加锁屏遮罩（响应 EventBus 主题 "UiLock"，由 P14 发）；
    /// KK 轮加报警横幅（P11）：常驻顶部、宿主固定不可勾掉，无报警隐藏，确认只做界面屏蔽 + 审计日志；
    /// LL 轮加手 / 自动按钮（4.2 表）：只投 ManualOn / ManualOff 命令，切换判断在 FlowManager；
    /// 模式（生产 / 空跑 / 单步 / 仿真）、急停按钮、通讯状态灯按 Q3 留后（HTML 11.17–11.20 节）。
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
        private readonly UIButton btnManual = new UIButton();
        private readonly UILabel lblState = new UILabel();
        private readonly UILedBulb ledState = new UILedBulb();
        private readonly UILabel lblUser = new UILabel();
        private readonly UILabel lblStep = new UILabel();
        private readonly UILabel lblAlarmCount = new UILabel();
        private readonly UILabel lblTime = new UILabel();
        private readonly Timer refreshTimer = new Timer();

        // 报警横幅（KK 轮，P11）：插在顶栏与页面之间，只读 RuntimeData 的报警快照；确认状态只在界面这一层
        private readonly UIPanel alarmPanel = new UIPanel();
        private readonly UILabel lblAlarmText = new UILabel();
        private readonly UIButton btnAlarmAck = new UIButton();
        private string ackedAlarmSignature = string.Empty;

        // 锁屏遮罩（JJ 轮）：铺满客户区盖住顶栏 / 导航 / 页面 / 状态条，只在收到 UiLock 后显示
        private readonly UIPanel lockPanel = new UIPanel();
        private readonly UIPanel lockBox = new UIPanel();
        private readonly UILabel lblLockTitle = new UILabel();
        private readonly UILabel lblLockUserKey = new UILabel();
        private readonly UILabel lblLockRoleKey = new UILabel();
        private readonly UILabel lblLockHint = new UILabel();
        private readonly UITextBox txtLockUser = new UITextBox();
        private readonly UIComboBox cmbLockRole = new UIComboBox();
        private readonly UIButton btnUnlock = new UIButton();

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
                events.Subscribe("UiLock", OnBusLock);
                events.Subscribe("ManualMode", OnBusManualMode);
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

            // 顶部：全局操作区（4.2 表：本版做启动 / 停止 / 复位 / 手自动 + 状态灯）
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

            // 手 / 自动（LL 轮）：按钮文字显示当前档，点了只投命令，拒绝判断在 UI 与 FlowManager 两层
            btnManual.Location = new Point(328, 10);
            btnManual.Size = new Size(136, 36);
            btnManual.Click += delegate { ManualClick(); };

            ledState.Location = new Point(480, 18);
            ledState.Size = new Size(20, 20);
            ledState.On = true;

            lblState.Location = new Point(508, 14);
            lblState.Size = new Size(320, 28);
            lblState.TextAlign = ContentAlignment.MiddleLeft;

            topPanel.Controls.Add(btnStart);
            topPanel.Controls.Add(btnStop);
            topPanel.Controls.Add(btnReset);
            topPanel.Controls.Add(btnManual);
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

            // 报警横幅（P11）：红底白字，紧贴顶栏下方；无报警时隐藏
            alarmPanel.Dock = DockStyle.Top;
            alarmPanel.Height = 34;
            alarmPanel.RectSides = ToolStripStatusLabelBorderSides.None;
            alarmPanel.FillColor = Color.FromArgb(220, 40, 40);
            alarmPanel.Visible = false;

            lblAlarmText.Location = new Point(16, 4);
            lblAlarmText.Size = new Size(820, 26);
            lblAlarmText.TextAlign = ContentAlignment.MiddleLeft;
            lblAlarmText.ForeColor = Color.White;
            lblAlarmText.BackColor = alarmPanel.FillColor;

            btnAlarmAck.Size = new Size(96, 26);
            btnAlarmAck.Click += delegate { AckAlarm(); };

            alarmPanel.Controls.Add(lblAlarmText);
            alarmPanel.Controls.Add(btnAlarmAck);
            alarmPanel.Resize += delegate { LayoutAlarmBar(); };

            // 停靠顺序：WinForms 按 Z 顺序从后往前停靠，Add 顺序反过来就是停靠顺序。
            // 想要 底栏 → 顶栏 → 报警横幅 → 左侧导航 → 页面填满，所以 alarmPanel 加在 navMenu 之后、topPanel 之前。
            Controls.Add(pageContainer);
            Controls.Add(navMenu);
            Controls.Add(alarmPanel);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);
            pageContainer.BringToFront();
            BuildLockPanel();
        }

        /// <summary>
        /// 锁屏遮罩：用 Anchor 四边全铺而不是 Dock=Fill——Dock=Fill 会被先停靠的顶栏 / 导航 / 状态条
        /// 挤到中间那块，盖不住它们（WinForms 停靠按 Z 顺序从后到前算）。内部 lockBox 居中，随面板尺寸重算。
        /// </summary>
        private void BuildLockPanel()
        {
            lockPanel.Location = new Point(0, 0);
            lockPanel.Size = ClientSize;
            lockPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lockPanel.RectSides = ToolStripStatusLabelBorderSides.None;
            lockPanel.FillColor = Color.FromArgb(240, 242, 245);

            lockBox.Size = new Size(420, 300);
            lockBox.RectSides = ToolStripStatusLabelBorderSides.None;
            lockBox.FillColor = Color.White;

            lblLockTitle.Location = new Point(0, 30);
            lblLockTitle.Size = new Size(420, 36);
            lblLockTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblLockTitle.Font = new Font(lblLockTitle.Font.FontFamily, 14F, FontStyle.Bold);

            lblLockUserKey.Location = new Point(52, 96);
            lblLockUserKey.Size = new Size(90, 30);
            lblLockUserKey.TextAlign = ContentAlignment.MiddleLeft;

            txtLockUser.Location = new Point(150, 94);
            txtLockUser.Size = new Size(220, 34);
            txtLockUser.TextAlignment = ContentAlignment.MiddleLeft;

            lblLockRoleKey.Location = new Point(52, 142);
            lblLockRoleKey.Size = new Size(90, 30);
            lblLockRoleKey.TextAlign = ContentAlignment.MiddleLeft;

            cmbLockRole.Location = new Point(150, 140);
            cmbLockRole.Size = new Size(220, 34);
            cmbLockRole.DropDownStyle = UIDropDownStyle.DropDownList;

            btnUnlock.Location = new Point(150, 192);
            btnUnlock.Size = new Size(120, 36);
            btnUnlock.Click += delegate { UnlockClick(); };

            lblLockHint.Location = new Point(52, 244);
            lblLockHint.Size = new Size(320, 24);
            lblLockHint.TextAlign = ContentAlignment.MiddleLeft;
            lblLockHint.ForeColor = Color.FromArgb(200, 90, 0);

            lockBox.Controls.Add(lblLockTitle);
            lockBox.Controls.Add(lblLockUserKey);
            lockBox.Controls.Add(txtLockUser);
            lockBox.Controls.Add(lblLockRoleKey);
            lockBox.Controls.Add(cmbLockRole);
            lockBox.Controls.Add(btnUnlock);
            lockBox.Controls.Add(lblLockHint);
            lockPanel.Controls.Add(lockBox);
            lockPanel.Resize += delegate { CenterLockBox(); };
            CenterLockBox();

            lockPanel.Visible = false;
            Controls.Add(lockPanel);
            lockPanel.BringToFront();
        }

        private void CenterLockBox()
        {
            int x = Math.Max(0, (lockPanel.Width - lockBox.Width) / 2);
            int y = Math.Max(0, (lockPanel.Height - lockBox.Height) / 2);
            lockBox.Location = new Point(x, y);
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
            // 4.2 表：停止只在自动 / 暂停；复位只在异常或空闲（自动运行中禁止）；启动由 RefreshManualUi 算
            btnStop.Enabled = value == RuntimeState.Auto || value == RuntimeState.Pause;
            btnReset.Enabled = value == RuntimeState.Fault || value == RuntimeState.Idle;
            RefreshManualUi();
            if (plugins != null)
            {
                plugins.OnStateChanged(value);
            }
        }

        // ---- 手 / 自动（LL 轮，4.2 表） ----

        /// <summary>
        /// 点按钮：非空闲态由 UI 当场拒绝并提示（4.2 表「运行中切换必须拒绝并提示」），
        /// 空闲态则投 ManualOn / ManualOff 命令；流程层收到后还会再校验一次（命令是异步的）。
        /// </summary>
        private void ManualClick()
        {
            if (runtime == null)
            {
                return;
            }
            if (runtime.State != RuntimeState.Idle)
            {
                Warn("手/自动切换被拒绝：当前状态 " + runtime.State);
                UIMessageTip.ShowWarning(L("F_Manual_Reject"), 3000);
                return;
            }
            SendCommand(runtime.ManualMode ? "ManualOff" : "ManualOn");
        }

        /// <summary>
        /// 手动档下流程层挂起，启动按钮置灰（底层 FlowManager 也会拒绝启动）；
        /// 按钮文字显示当前档，状态字仍是原有五态，不把「手动」塞进 RuntimeState。
        /// </summary>
        private void RefreshManualUi()
        {
            bool manual = runtime != null && runtime.ManualMode;
            btnManual.Text = L("F_Btn_Manual") + ": " + L(manual ? "F_Mode_Manual" : "F_Mode_Auto");
            btnStart.Enabled = state == RuntimeState.Idle && !manual;
        }

        /// <summary>FlowManager 切换成功后发来；FlowScan 线程触发时切回 UI 线程</summary>
        private void OnBusManualMode(string data)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string>(OnBusManualMode), data);
                }
                catch (InvalidOperationException)
                {
                    // 窗体正在关闭，丢弃这一次刷新
                }
                return;
            }
            RefreshManualUi();
            Log("手/自动界面已刷新：" + (runtime != null && runtime.ManualMode ? "手动" : "自动"));
        }

        private void RefreshStatus()
        {
            string user = auth == null ? string.Empty : auth.CurrentUser;
            lblUser.Text = L("F_Status_User") + ": " + (string.IsNullOrEmpty(user) ? "-" : user);
            lblStep.Text = L("F_P05_Step") + ": " + (runtime == null ? 0 : runtime.CurrentStep);
            lblAlarmCount.Text = L("F_Status_AlarmCount") + ": "
                + (runtime == null ? 0 : runtime.GetAlarmSnapshot().Length);
            lblTime.Text = L("F_Status_Time") + ": " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            RefreshManualUi();
            RefreshAlarmBar();
        }

        // ---- 报警横幅（KK 轮，P11） ----

        /// <summary>确认按钮贴右，报警文字占剩余宽度；横幅显隐时尺寸会变，所以在 Resize 里重算</summary>
        private void LayoutAlarmBar()
        {
            btnAlarmAck.Location = new Point(
                Math.Max(0, alarmPanel.Width - btnAlarmAck.Width - 12),
                Math.Max(0, (alarmPanel.Height - btnAlarmAck.Height) / 2));
            lblAlarmText.Size = new Size(Math.Max(0, btnAlarmAck.Left - 24), alarmPanel.Height - 8);
        }

        /// <summary>
        /// 1 秒定时器里跟着刷，不另开事件：报警表只有纯文本（没有级别、没有处理指引字段），
        /// 所以横幅显示「报警 (条数): 第一条」，不臆造级别与指引（11.19 节口径）。
        /// 报警清空（复位流程 ClearAlarms）后，已确认标记一并清掉，下一次报警会重新弹出。
        /// </summary>
        private void RefreshAlarmBar()
        {
            string[] alarms = runtime == null ? new string[0] : runtime.GetAlarmSnapshot();
            if (alarms.Length == 0)
            {
                alarmPanel.Visible = false;
                ackedAlarmSignature = string.Empty;
                return;
            }
            string signature = alarms.Length + "|" + alarms[0];
            if (signature == ackedAlarmSignature)
            {
                return;
            }
            lblAlarmText.Text = L("F_P11_Title") + " (" + alarms.Length + "): " + alarms[0];
            if (!alarmPanel.Visible)
            {
                alarmPanel.Visible = true;
                LayoutAlarmBar();
            }
        }

        /// <summary>
        /// 确认：本版不改 RuntimeData（不新增确认 / 删除单条报警的契约），只在本界面屏蔽当前这条报警并记审计日志；
        /// 报警表仍由复位流程统一清空。报警条数或首条文本变化后会重新弹出。
        /// </summary>
        private void AckAlarm()
        {
            string[] alarms = runtime == null ? new string[0] : runtime.GetAlarmSnapshot();
            if (alarms.Length == 0)
            {
                return;
            }
            ackedAlarmSignature = alarms.Length + "|" + alarms[0];
            alarmPanel.Visible = false;
            if (log != null)
            {
                log.Operation(auth == null ? string.Empty : auth.CurrentUser,
                    "P11 确认报警 " + alarms.Length + " 条");
            }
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

        // ---- 锁屏（JJ 轮，P14 发 UiLock） ----

        /// <summary>P14 锁屏按钮发来；FlowScan 线程触发时切回 UI 线程</summary>
        private void OnBusLock(string data)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string>(OnBusLock), data);
                }
                catch (InvalidOperationException)
                {
                    // 窗体正在关闭，丢弃这一次锁屏
                }
                return;
            }
            ShowLock();
        }

        private void ShowLock()
        {
            if (lockPanel.Visible)
            {
                return;
            }
            lockPanel.Visible = true;
            lockPanel.BringToFront();
            lblLockHint.Text = string.Empty;
            txtLockUser.Focus();
            Log("P01 锁屏遮罩已显示");
        }

        /// <summary>B12 未定义认证方式：解锁只要求用户名 + 角色，由 AuthService.Login 落审计</summary>
        private void UnlockClick()
        {
            if (auth == null)
            {
                return;
            }
            string name = txtLockUser.Text == null ? string.Empty : txtLockUser.Text.Trim();
            if (name.Length == 0)
            {
                lblLockHint.Text = L("F_Lock_NeedUser");
                txtLockUser.Focus();
                return;
            }
            auth.Login(name, PickRole(cmbLockRole));
            lockPanel.Visible = false;
            if (log != null)
            {
                log.Operation(name, "P01 解锁");
            }
            RefreshStatus();
        }

        private void FillRoleItems(UIComboBox cmb)
        {
            int selected = cmb.SelectedIndex;
            cmb.Items.Clear();
            cmb.Items.Add(L("F_Role_Operator"));
            cmb.Items.Add(L("F_Role_Engineer"));
            cmb.Items.Add(L("F_Role_Admin"));
            cmb.SelectedIndex = selected >= 0 ? selected : 0;
        }

        private static UserRole PickRole(UIComboBox cmb)
        {
            switch (cmb.SelectedIndex)
            {
                case 1: return UserRole.Engineer;
                case 2: return UserRole.Admin;
                default: return UserRole.Operator;
            }
        }

        // ---- 多语言（BB7：启动时选定，挂载时调一次，不做热切换） ----

        private void ApplyLanguage()
        {
            Text = L("F_AppTitle");
            btnStart.Text = L("F_Btn_Start");
            btnStop.Text = L("F_Btn_Stop");
            btnReset.Text = L("F_Btn_Reset");
            lblLockTitle.Text = L("F_Lock_Title");
            lblLockUserKey.Text = L("F_P14_UserName");
            lblLockRoleKey.Text = L("F_P14_PickRole");
            btnUnlock.Text = L("F_Lock_Unlock");
            btnAlarmAck.Text = L("F_P11_Ack");
            FillRoleItems(cmbLockRole);
        }

        // ---- 收尾 ----

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            refreshTimer.Stop();
            if (events != null)
            {
                events.Unsubscribe("StateChanged", OnBusStateChanged);
                events.Unsubscribe("UiLock", OnBusLock);
                events.Unsubscribe("ManualMode", OnBusManualMode);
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
