using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.UI.Shell;
using Sunny.UI;

namespace Framework.UI.Standard
{
    /// <summary>
    /// P13 关于 / 版本 / 授权（标准插件页，4.1 表：程序版本、流程定义版本、配方版本、驱动版本、授权信息）。
    /// NN 轮首版。
    /// 数据全部实读：宿主与已加载程序集的 AssemblyVersion、已挂载插件的清单 Version、当前语言。
    /// 流程定义（B7 未定）/ 配方 / 真实驱动 / 授权体系在框架里还没有实体，表格如实标「未定义 / 未实现」；
    /// B36 版本号未定且当前无 AssemblyInfo，AssemblyVersion 默认 0.0.0.0 → 显示「未设置」，不编造版本号。
    /// 只经 IHostContext 取服务（图 7 ③ 边界）；文本全走 ILocalization 词条。
    /// </summary>
    public class AboutPage : UIUserControl, IPluginView
    {
        private readonly UILabel lblTitle = new UILabel();
        private readonly UILabel lblHint = new UILabel();
        private readonly UIDataGridView grid = new UIDataGridView();
        private readonly Timer lateFillTimer = new Timer();

        private ILocalization localization;
        private PluginManager plugins;

        public AboutPage()
        {
            FillColor = Color.White;
            RectSides = ToolStripStatusLabelBorderSides.None;
            Size = new Size(800, 600);

            lblTitle.Location = new Point(24, 18);
            lblTitle.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            lblHint.Location = new Point(24, 58);
            lblHint.Size = new Size(752, 44);
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            lblHint.ForeColor = Color.FromArgb(120, 120, 120);
            Controls.Add(lblHint);

            grid.Location = new Point(24, 108);
            grid.Size = new Size(752, 468);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoGenerateColumns = false;
            grid.BackgroundColor = Color.White;
            grid.Columns.Add("item", "Item");
            grid.Columns.Add("version", "Version");
            grid.Columns[0].Width = 300;
            grid.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Controls.Add(grid);

            // 阶段 1 里本页 OnActivate 跑完才把本页连同清单加进已挂载表，
            // 所以「插件」行要等装配结束后再补一次（单次 300 ms），否则启动时看不到本页自己。
            lateFillTimer.Interval = 300;
            lateFillTimer.Tick += delegate
            {
                lateFillTimer.Stop();
                if (!IsDisposed)
                {
                    RebuildRows();
                }
            };
        }

        // ---- IPluginView ----

        public string PluginId { get { return "FW.P13.About"; } }

        public string DisplayNameKey { get { return "F_Page_P13"; } }

        public void OnInit(IHostContext context)
        {
            localization = context == null ? null : context.Get(typeof(ILocalization)) as ILocalization;
            plugins = context == null ? null : context.Get(typeof(PluginManager)) as PluginManager;
            RebuildRows();
        }

        public void OnActivate()
        {
            RebuildRows();
            lateFillTimer.Start();
        }

        public void OnDeactivate()
        {
            lateFillTimer.Stop();
        }

        /// <summary>BB7：启动 / 挂载时调一次，不做运行时热切换</summary>
        public void ApplyLanguage()
        {
            lblTitle.Text = L("F_Page_P13");
            lblHint.Text = L("F_P13_Hint");
            grid.Columns[0].HeaderText = L("F_P13_ColItem");
            grid.Columns[1].HeaderText = L("F_P13_ColVersion");
            RebuildRows();
        }

        public void OnStateChanged(RuntimeState state)
        {
            // 本页只显示静态版本信息，不跟五态联动
        }

        // 契约 IPluginView.Dispose() 由控件基类的 Dispose 满足；这里只停定时器
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lateFillTimer.Stop();
                lateFillTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- 内部 ----

        /// <summary>整表重建：程序 / 运行环境 / 语言 / 程序集 / 插件 / 未落地的四项</summary>
        private void RebuildRows()
        {
            grid.Rows.Clear();
            Assembly entry = Assembly.GetEntryAssembly();
            string appName = entry == null ? "Device.Template" : entry.GetName().Name;
            grid.Rows.Add(L("F_P13_App"), appName + " " + VersionText(entry == null ? null : entry.GetName().Version));
            grid.Rows.Add(L("F_P13_Runtime"), ".NET CLR " + Environment.Version);
            grid.Rows.Add(L("F_P13_Culture"), localization == null ? "-" : localization.CurrentCulture);

            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            List<string> names = new List<string>();
            Dictionary<string, Version> versions = new Dictionary<string, Version>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < loaded.Length; i++)
            {
                string name = loaded[i].GetName().Name;
                if (name != appName && !name.StartsWith("Framework.", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!versions.ContainsKey(name))
                {
                    versions.Add(name, loaded[i].GetName().Version);
                    names.Add(name);
                }
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], appName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                grid.Rows.Add(names[i], VersionText(versions[names[i]]));
            }

            if (plugins != null)
            {
                IPluginView[] views = plugins.GetViews();
                for (int i = 0; i < views.Length; i++)
                {
                    PluginManifest manifest = plugins.GetManifest(views[i].PluginId);
                    string version = manifest == null || string.IsNullOrEmpty(manifest.Version)
                        ? L("F_P13_Undefined")
                        : manifest.Version;
                    grid.Rows.Add(L("F_P13_Plugin") + ": " + views[i].PluginId, version);
                }
            }

            grid.Rows.Add(L("F_P13_FlowVer"), L("F_P13_Undefined"));
            grid.Rows.Add(L("F_P13_RecipeVer"), L("F_P13_Undefined"));
            grid.Rows.Add(L("F_P13_DriverVer"), L("F_P13_Undefined"));
            grid.Rows.Add(L("F_P13_License"), L("F_P13_NotImplemented"));
        }

        /// <summary>0.0.0.0（未写 AssemblyVersion）按「未设置」显示，不拿它充当版本号</summary>
        private string VersionText(Version version)
        {
            if (version == null || version == new Version(0, 0, 0, 0))
            {
                return L("F_P13_Unset");
            }
            return version.ToString();
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }
    }
}
