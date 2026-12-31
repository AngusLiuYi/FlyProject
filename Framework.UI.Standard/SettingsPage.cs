using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Framework.Abstraction;
using Sunny.UI;

namespace Framework.UI.Standard
{
    /// <summary>
    /// P09 系统设置与权限（标准插件页，4.1 表：用户与角色、参数、驱动选择、日志级别、路径、开机自启）。
    /// OO 轮首版：4.1 表该页列了 6 项，本版只落 4.7 节已定义清楚的「语言切换入口」
    /// （BB7 / B38：选择后写入配置、重启生效、不做运行时热重载，<c>ILocalization</c> 接口不调 SetCulture）。
    /// 其余 5 项（用户与角色 / 参数 / 驱动选择 / 日志级别 / 路径 / 开机自启）框架里没有对应服务与口径，
    /// 页面上如实标注「未实现」，不造字段、不写假配置。
    /// 权限：4.1 表该页角色为「管理员」，保存时按 IAuthService.HasPermission(Admin) 校验（同 P06 导出的做法）。
    /// 写配置只改 RuntimeSettings.json 的 Culture 一个键，原文其余键与 _Note 说明原样保留，不整文件重写。
    /// 只经 IHostContext 取服务（图 7 ③ 边界）；文本全走 ILocalization 词条。
    /// </summary>
    public class SettingsPage : UIUserControl, IPluginView
    {
        private const int LeftKey = 24;
        private const int LeftInput = 170;

        private readonly UILabel lblTitle = new UILabel();
        private readonly UILabel lblNote = new UILabel();
        private readonly UILabel lblCurrentKey = new UILabel();
        private readonly UILabel lblCurrentValue = new UILabel();
        private readonly UILabel lblPickKey = new UILabel();
        private readonly UILabel lblResult = new UILabel();
        private readonly UIComboBox cmbCulture = new UIComboBox();
        private readonly UIButton btnSave = new UIButton();

        private ILocalization localization;
        private IConfigStore store;
        private IAuthService auth;
        private ILogService log;

        public SettingsPage()
        {
            FillColor = Color.White;
            RectSides = ToolStripStatusLabelBorderSides.None;
            Size = new Size(800, 600);

            lblTitle.Location = new Point(LeftKey, 20);
            lblTitle.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            lblNote.Location = new Point(LeftKey, 58);
            lblNote.Size = new Size(740, 44);
            lblNote.TextAlign = ContentAlignment.MiddleLeft;
            lblNote.ForeColor = Color.FromArgb(120, 120, 120);
            Controls.Add(lblNote);

            lblCurrentKey.Location = new Point(LeftKey, 120);
            lblCurrentKey.Size = new Size(130, 28);
            lblCurrentKey.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblCurrentKey);

            lblCurrentValue.Location = new Point(LeftInput, 120);
            lblCurrentValue.Size = new Size(320, 28);
            lblCurrentValue.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblCurrentValue);

            lblPickKey.Location = new Point(LeftKey, 160);
            lblPickKey.Size = new Size(130, 28);
            lblPickKey.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblPickKey);

            cmbCulture.Location = new Point(LeftInput, 158);
            cmbCulture.Size = new Size(220, 34);
            cmbCulture.DropDownStyle = UIDropDownStyle.DropDownList;
            Controls.Add(cmbCulture);

            btnSave.Location = new Point(LeftInput, 208);
            btnSave.Size = new Size(200, 38);
            btnSave.Click += delegate { Save(); };
            Controls.Add(btnSave);

            lblResult.Location = new Point(LeftKey, 264);
            lblResult.Size = new Size(720, 24);
            lblResult.TextAlign = ContentAlignment.MiddleLeft;
            lblResult.ForeColor = Color.FromArgb(200, 90, 0);
            Controls.Add(lblResult);
        }

        // ---- IPluginView ----

        public string PluginId { get { return "FW.P09.Settings"; } }

        public string DisplayNameKey { get { return "F_Page_P09"; } }

        public void OnInit(IHostContext context)
        {
            localization = context == null ? null : context.Get(typeof(ILocalization)) as ILocalization;
            store = context == null ? null : context.Get(typeof(IConfigStore)) as IConfigStore;
            auth = context == null ? null : context.Get(typeof(IAuthService)) as IAuthService;
            log = context == null ? null : context.Get(typeof(ILogService)) as ILogService;
            FillCultures();
            RefreshView();
        }

        public void OnActivate()
        {
            FillCultures();
            RefreshView();
        }

        public void OnDeactivate()
        {
        }

        /// <summary>BB7：启动 / 挂载时调一次，不做运行时热切换</summary>
        public void ApplyLanguage()
        {
            lblTitle.Text = L("F_Page_P09");
            lblNote.Text = L("F_P09_Note");
            lblCurrentKey.Text = L("F_P09_Current");
            lblPickKey.Text = L("F_P09_Pick");
            btnSave.Text = L("F_P09_Save");
            RefreshView();
        }

        public void OnStateChanged(RuntimeState state)
        {
            // 本页只做设置项，不跟五态联动
        }

        // ---- 动作 ----

        private void Save()
        {
            string user = auth == null ? string.Empty : auth.CurrentUser;
            if (auth == null || !auth.HasPermission(UserRole.Admin))
            {
                lblResult.Text = L("F_P09_Denied");
                Log("P09 语言设置被拒绝：需管理员权限，当前角色 " +
                    (auth == null ? "未知" : auth.CurrentRole.ToString()), true, user);
                return;
            }
            string pick = cmbCulture.SelectedItem as string;
            if (string.IsNullOrEmpty(pick))
            {
                lblResult.Text = L("F_P09_NoPick");
                return;
            }
            if (!IsAvailable(pick))
            {
                lblResult.Text = string.Format(L("F_P09_Unavailable"), pick);
                return;
            }
            string current = localization == null ? string.Empty : localization.CurrentCulture;
            if (string.Equals(pick, current, StringComparison.OrdinalIgnoreCase))
            {
                lblResult.Text = string.Format(L("F_P09_Same"), pick);
                return;
            }
            if (!WriteCulture(pick))
            {
                lblResult.Text = L("F_P09_WriteFail");
                Log("P09 写配置失败：RuntimeSettings.json 的 Culture 未能写入 " + pick, true, user);
                return;
            }
            lblResult.Text = string.Format(L("F_P09_Saved"), pick, current);
            Log("P09 语言设置写入配置 " + pick + "，重启后生效（当前仍为 " + current + "）", false, user);
        }

        // ---- 内部 ----

        /// <summary>可选语言 = ILocalization.AvailableCultures（框架内置 + 项目外挂合并结果，4.7 表）</summary>
        private void FillCultures()
        {
            string[] cultures = localization == null ? new string[0] : localization.AvailableCultures;
            string selected = cmbCulture.SelectedItem as string;
            cmbCulture.Items.Clear();
            for (int i = 0; i < cultures.Length; i++)
            {
                if (!string.IsNullOrEmpty(cultures[i]))
                {
                    cmbCulture.Items.Add(cultures[i]);
                }
            }
            int index = -1;
            if (!string.IsNullOrEmpty(selected))
            {
                index = cmbCulture.Items.IndexOf(selected);
            }
            if (index < 0 && localization != null)
            {
                index = cmbCulture.Items.IndexOf(localization.CurrentCulture);
            }
            cmbCulture.SelectedIndex = index >= 0 ? index : (cmbCulture.Items.Count > 0 ? 0 : -1);
        }

        private void RefreshView()
        {
            lblCurrentValue.Text = localization == null ? "-" : localization.CurrentCulture;
        }

        private bool IsAvailable(string culture)
        {
            string[] cultures = localization == null ? new string[0] : localization.AvailableCultures;
            for (int i = 0; i < cultures.Length; i++)
            {
                if (string.Equals(cultures[i], culture, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 只改 RuntimeSettings.json 里的 Culture 值：有该键就就地替换字符串字面量，
        /// 没有就在对象末尾补一个键；原文其余内容（含 _Note 说明与键顺序）原样保留。
        /// 不用 JavaScriptSerializer 反序列化再回写，避免丢说明键、重排键、改格式。
        /// </summary>
        private bool WriteCulture(string culture)
        {
            if (store == null || string.IsNullOrEmpty(culture) ||
                culture.IndexOf('"') >= 0 || culture.IndexOf('\\') >= 0)
            {
                return false;
            }
            string text = store.Read("RuntimeSettings");
            if (string.IsNullOrEmpty(text))
            {
                store.Write("RuntimeSettings", "{\n  \"Culture\": \"" + culture + "\"\n}\n");
                return true;
            }
            Regex pattern = new Regex("(\"Culture\"\\s*:\\s*\")[^\"]*(\")");
            if (pattern.IsMatch(text))
            {
                text = pattern.Replace(text, match => match.Groups[1].Value + culture + match.Groups[2].Value, 1);
            }
            else
            {
                int close = text.LastIndexOf('}');
                if (close < 0)
                {
                    return false;
                }
                string head = text.Substring(0, close);
                bool hasMembers = head.IndexOf('{') >= 0 &&
                    head.Substring(head.IndexOf('{') + 1).Trim().Length > 0;
                text = head.TrimEnd() + (hasMembers ? ",\n" : "\n") +
                    "  \"Culture\": \"" + culture + "\"\n" + text.Substring(close);
            }
            store.Write("RuntimeSettings", text);
            return true;
        }

        private void Log(string operation, bool warn, string user)
        {
            if (log == null)
            {
                return;
            }
            if (warn)
            {
                log.Warn("P09", operation);
            }
            else
            {
                log.Operation(user, operation);
            }
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }
    }
}
