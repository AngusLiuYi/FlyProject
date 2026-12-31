using System;
using System.Drawing;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.Core;
using Sunny.UI;

namespace Framework.UI.Standard
{
    /// <summary>
    /// P05 状态监控（标准插件页，4.1 表）。II 轮首版。
    /// 依据 v2.0 正式版 4.1 节 P05：当前步号、步名、运行状态、循环时间、步超时倒计时。
    /// 本版只显示运行时数据区里已有的字段（状态字 / 当前步号 / 当前产品 SN / 报警）；
    /// 步名、循环时间、步超时倒计时在 RuntimeData 里没有对应字段，按 ponytail 不臆造（11.17 节）。
    /// 只经 IHostContext 取服务（图 7 ③ 边界），不 new 驱动 / 单例；全部文本走 ILocalization 词条。
    /// </summary>
    public class StatusMonitorPage : UIUserControl, IPluginView
    {
        private const int RowKeyLeft = 24;
        private const int RowValueLeft = 190;
        private const int RowWidth = 420;
        private const int RowHeight = 24;

        private readonly UILabel lblTitle = new UILabel();
        private readonly UILabel lblStateKey = new UILabel();
        private readonly UILabel lblStateValue = new UILabel();
        private readonly UILabel lblStepKey = new UILabel();
        private readonly UILabel lblStepValue = new UILabel();
        private readonly UILabel lblSnKey = new UILabel();
        private readonly UILabel lblSnValue = new UILabel();
        private readonly UILabel lblAlarmCaption = new UILabel();
        private readonly UILabel lblAlarmList = new UILabel();
        private readonly Timer refreshTimer = new Timer();

        private RuntimeData runtime;
        private ILocalization localization;
        private RuntimeState state = RuntimeState.Idle;

        public StatusMonitorPage()
        {
            FillColor = Color.White;
            RectSides = ToolStripStatusLabelBorderSides.None;
            Size = new Size(800, 600);

            lblTitle.Location = new Point(RowKeyLeft, 20);
            lblTitle.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            lblStateKey = AddRow(76, out lblStateValue);
            lblStepKey = AddRow(116, out lblStepValue);
            lblSnKey = AddRow(156, out lblSnValue);

            lblAlarmCaption.Location = new Point(RowKeyLeft, 204);
            lblAlarmCaption.Size = new Size(400, RowHeight);
            lblAlarmCaption.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblAlarmCaption);

            lblAlarmList.Location = new Point(RowKeyLeft, 244);
            lblAlarmList.Size = new Size(640, 200);
            lblAlarmList.AutoSize = false;
            lblAlarmList.TextAlign = ContentAlignment.TopLeft;
            Controls.Add(lblAlarmList);

            refreshTimer.Interval = 1000;
            refreshTimer.Tick += RefreshTimer_Tick;
        }

        // ---- IPluginView ----

        public string PluginId { get { return "FW.P05.StatusMonitor"; } }

        public string DisplayNameKey { get { return "F_Page_P05"; } }

        public void OnInit(IHostContext context)
        {
            runtime = context == null ? null : context.Get(typeof(RuntimeData)) as RuntimeData;
            localization = context == null ? null : context.Get(typeof(ILocalization)) as ILocalization;
            if (runtime != null)
            {
                state = runtime.State;
            }
            RefreshValues();
        }

        public void OnActivate()
        {
            RefreshValues();
            refreshTimer.Start();
        }

        public void OnDeactivate()
        {
            refreshTimer.Stop();
        }

        /// <summary>BB7：启动 / 挂载时调一次，不做运行时热切换</summary>
        public void ApplyLanguage()
        {
            lblTitle.Text = L("F_Page_P05");
            lblStateKey.Text = L("F_Status_State");
            lblStepKey.Text = L("F_P05_Step");
            lblSnKey.Text = L("F_P05_Sn");
            RefreshValues();
        }

        /// <summary>状态字由 P01 经 PluginManager 转发过来；FlowScan 线程触发时切回 UI 线程</summary>
        public void OnStateChanged(RuntimeState value)
        {
            if (IsDisposed)
            {
                return;
            }
            if (IsHandleCreated && InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<RuntimeState>(OnStateChanged), value);
                }
                catch (InvalidOperationException)
                {
                    // 控件正在销毁，丢弃这一次刷新（ObjectDisposedException 是它的子类）
                }
                return;
            }
            state = value;
            RefreshValues();
        }

        // 契约 IPluginView.Dispose() 由控件基类的 Dispose 满足；这里只停定时器（退订在基类释放控件时完成）
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- 内部 ----

        private UILabel AddRow(int top, out UILabel value)
        {
            UILabel key = new UILabel();
            key.Location = new Point(RowKeyLeft, top);
            key.Size = new Size(160, RowHeight);
            key.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(key);

            value = new UILabel();
            value.Location = new Point(RowValueLeft, top);
            value.Size = new Size(RowWidth, RowHeight);
            value.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(value);
            return key;
        }

        private void RefreshValues()
        {
            lblStateValue.Text = L("F_State_" + state);
            lblStepValue.Text = runtime == null ? "-" : runtime.CurrentStep.ToString();
            string sn = runtime == null ? string.Empty : runtime.CurrentProductSn;
            lblSnValue.Text = string.IsNullOrEmpty(sn) ? "-" : sn;

            string[] alarms = runtime == null ? new string[0] : runtime.GetAlarmSnapshot();
            lblAlarmCaption.Text = L("F_P05_Alarm") + " (" + alarms.Length + ")";
            lblAlarmList.Text = alarms.Length == 0 ? "-" : string.Join(Environment.NewLine, alarms);
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (!IsDisposed)
            {
                RefreshValues();
            }
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }
    }
}
