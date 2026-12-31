using System;
using System.Drawing;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.Core;
using Sunny.UI;

namespace Framework.UI.Standard
{
    /// <summary>
    /// P14 登录与锁屏（标准插件页，4.1 表）。JJ 轮首版。
    /// 依据 v2.0 正式版 4.1 节 P14：用户切换、离岗锁屏、操作审计关联。
    /// 只用现有 IAuthService（Login / Logout / CurrentUser / CurrentRole）与 ILogService.Operation；
    /// B12 未定义认证方式（无密码 / 无账号表），本页不做口令校验、不臆造账号数据。
    /// 锁屏由本页发 EventBus 主题 "UiLock"，P01 主窗体收到后盖上遮罩；
    /// 页面只经 IHostContext 取服务（图 7 ③ 边界），全部文本走 ILocalization 词条。
    /// </summary>
    public class LoginPage : UIUserControl, IPluginView
    {
        private const int LeftKey = 24;
        private const int LeftInput = 170;
        private const int RowHeight = 32;

        private readonly UILabel lblTitle = new UILabel();
        private readonly UILabel lblUserKey = new UILabel();
        private readonly UILabel lblUserValue = new UILabel();
        private readonly UILabel lblRoleKey = new UILabel();
        private readonly UILabel lblRoleValue = new UILabel();
        private readonly UILabel lblNameKey = new UILabel();
        private readonly UILabel lblRolePickKey = new UILabel();
        private readonly UILabel lblHint = new UILabel();
        private readonly UITextBox txtUser = new UITextBox();
        private readonly UIComboBox cmbRole = new UIComboBox();
        private readonly UIButton btnLogin = new UIButton();
        private readonly UIButton btnLogout = new UIButton();
        private readonly UIButton btnLock = new UIButton();

        private IAuthService auth;
        private ILocalization localization;
        private ILogService log;
        private EventBus events;

        public LoginPage()
        {
            FillColor = Color.White;
            RectSides = ToolStripStatusLabelBorderSides.None;
            Size = new Size(800, 600);

            lblTitle.Location = new Point(LeftKey, 20);
            lblTitle.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            AddKeyValue(70, lblUserKey, lblUserValue);
            AddKeyValue(104, lblRoleKey, lblRoleValue);

            lblNameKey.Location = new Point(LeftKey, 150);
            lblNameKey.Size = new Size(130, 30);
            lblNameKey.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblNameKey);

            txtUser.Location = new Point(LeftInput, 148);
            txtUser.Size = new Size(220, 34);
            txtUser.TextAlignment = ContentAlignment.MiddleLeft;
            Controls.Add(txtUser);

            lblRolePickKey.Location = new Point(LeftKey, 192);
            lblRolePickKey.Size = new Size(130, 30);
            lblRolePickKey.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblRolePickKey);

            cmbRole.Location = new Point(LeftInput, 190);
            cmbRole.Size = new Size(220, 34);
            cmbRole.DropDownStyle = UIDropDownStyle.DropDownList;
            Controls.Add(cmbRole);

            btnLogin.Location = new Point(LeftInput, 242);
            btnLogin.Size = new Size(96, 36);
            btnLogin.Click += delegate { DoLogin(); };
            Controls.Add(btnLogin);

            btnLogout.Location = new Point(LeftInput + 108, 242);
            btnLogout.Size = new Size(96, 36);
            btnLogout.Click += delegate { DoLogout(); };
            Controls.Add(btnLogout);

            btnLock.Location = new Point(LeftInput + 216, 242);
            btnLock.Size = new Size(96, 36);
            btnLock.Click += delegate { DoLock(); };
            Controls.Add(btnLock);

            lblHint.Location = new Point(LeftKey, 300);
            lblHint.Size = new Size(660, 24);
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            lblHint.ForeColor = Color.FromArgb(200, 90, 0);
            Controls.Add(lblHint);
        }

        // ---- IPluginView ----

        public string PluginId { get { return "FW.P14.Login"; } }

        public string DisplayNameKey { get { return "F_Page_P14"; } }

        public void OnInit(IHostContext context)
        {
            auth = context == null ? null : context.Get(typeof(IAuthService)) as IAuthService;
            localization = context == null ? null : context.Get(typeof(ILocalization)) as ILocalization;
            log = context == null ? null : context.Get(typeof(ILogService)) as ILogService;
            events = context == null ? null : context.Get(typeof(EventBus)) as EventBus;
            RefreshCurrent();
        }

        public void OnActivate()
        {
            RefreshCurrent();
        }

        public void OnDeactivate()
        {
        }

        /// <summary>BB7：启动 / 挂载时调一次，不做运行时热切换</summary>
        public void ApplyLanguage()
        {
            lblTitle.Text = L("F_Page_P14");
            lblUserKey.Text = L("F_Status_User");
            lblRoleKey.Text = L("F_P14_Role");
            lblNameKey.Text = L("F_P14_UserName");
            lblRolePickKey.Text = L("F_P14_PickRole");
            btnLogin.Text = L("F_P14_Login");
            btnLogout.Text = L("F_P14_Logout");
            btnLock.Text = L("F_P14_Lock");

            // 角色下拉按 UserRole 顺序填充（Operator 最低 → Admin 最高），索引即枚举值
            int selected = cmbRole.SelectedIndex;
            cmbRole.Items.Clear();
            cmbRole.Items.Add(L("F_Role_Operator"));
            cmbRole.Items.Add(L("F_Role_Engineer"));
            cmbRole.Items.Add(L("F_Role_Admin"));
            cmbRole.SelectedIndex = selected >= 0 ? selected : 0;

            RefreshCurrent();
        }

        /// <summary>P14 不显示设备状态，状态变化只刷新当前用户行（角色可能被别处改过）</summary>
        public void OnStateChanged(RuntimeState state)
        {
        }

        // ---- 动作 ----

        private void DoLogin()
        {
            if (auth == null)
            {
                return;
            }
            string name = txtUser.Text == null ? string.Empty : txtUser.Text.Trim();
            if (name.Length == 0)
            {
                lblHint.Text = L("F_P14_UserEmpty");
                return;
            }
            auth.Login(name, PickRole());
            lblHint.Text = L("F_P14_LoggedIn");
            RefreshCurrent();
        }

        private void DoLogout()
        {
            if (auth == null)
            {
                return;
            }
            auth.Logout();
            lblHint.Text = L("F_P14_LoggedOut");
            RefreshCurrent();
        }

        /// <summary>离岗锁屏：只发主题，遮罩由 P01 主窗体负责（页面不直接摸窗体的控件）</summary>
        private void DoLock()
        {
            if (events != null)
            {
                events.Publish("UiLock", "1");
            }
            if (log != null)
            {
                log.Operation(auth == null ? string.Empty : auth.CurrentUser, "P14 锁屏");
            }
            lblHint.Text = L("F_P14_Locked");
        }

        private UserRole PickRole()
        {
            switch (cmbRole.SelectedIndex)
            {
                case 1: return UserRole.Engineer;
                case 2: return UserRole.Admin;
                default: return UserRole.Operator;
            }
        }

        private void RefreshCurrent()
        {
            string user = auth == null ? string.Empty : auth.CurrentUser;
            lblUserValue.Text = string.IsNullOrEmpty(user) ? "-" : user;
            UserRole role = auth == null ? UserRole.Operator : auth.CurrentRole;
            lblRoleValue.Text = L("F_Role_" + role);
        }

        // ---- 内部 ----

        private void AddKeyValue(int top, UILabel key, UILabel value)
        {
            key.Location = new Point(LeftKey, top);
            key.Size = new Size(130, 26);
            key.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(key);

            value.Location = new Point(LeftInput, top);
            value.Size = new Size(320, 26);
            value.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(value);
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }
    }
}
