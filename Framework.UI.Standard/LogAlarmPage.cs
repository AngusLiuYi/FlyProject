using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.Core;
using Sunny.UI;

namespace Framework.UI.Standard
{
    /// <summary>
    /// P06 日志报警（标准插件页，4.1 表：运行日志、报警历史、按等级 / 时间 / 码筛选、导出（受限））。
    /// MM 轮首版。
    /// 数据源：LogService 按天落盘的 CSV（Log/yyyyMMdd.csv），只读不改；报警历史就是同一份日志里
    /// Level = Alarm 的记录（source 列为报警码），当前框架没有独立的报警历史存储，本页不新造存储。
    /// 导出按 4.1 表「全部（导出受限）」理解成「需工程师及以上权限」，每次导出 / 被拒都记 Operation（B12 记人记时）。
    /// 只经 IHostContext 取服务（图 7 ③ 边界）；文本全走 ILocalization 词条。
    /// ponytail: 不做分页、不做异步读盘、不做虚拟模式，最多显示最近 MaxRows 条，够用就好。
    /// </summary>
    public class LogAlarmPage : UIUserControl, IPluginView
    {
        private const int MaxRows = 500;
        private const int RowHeight = 34;

        private readonly UILabel lblTitle = new UILabel();
        private readonly UILabel lblDate = new UILabel();
        private readonly UIComboBox cmbDate = new UIComboBox();
        private readonly UILabel lblLevel = new UILabel();
        private readonly UIComboBox cmbLevel = new UIComboBox();
        private readonly UILabel lblKeyword = new UILabel();
        private readonly UITextBox txtKeyword = new UITextBox();
        private readonly UIButton btnSearch = new UIButton();
        private readonly UIButton btnExport = new UIButton();
        private readonly UILabel lblHint = new UILabel();
        private readonly UILabel lblCount = new UILabel();
        private readonly UIDataGridView grid = new UIDataGridView();

        private sealed class LogRow
        {
            public string Time;
            public string Level;
            public string Source;
            public string Text;
        }

        private LogService logService;
        private IAuthService auth;
        private ILocalization localization;
        private bool loading;

        public LogAlarmPage()
        {
            FillColor = Color.White;
            RectSides = ToolStripStatusLabelBorderSides.None;
            Size = new Size(800, 600);

            lblTitle.Location = new Point(24, 18);
            lblTitle.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            lblDate.Location = new Point(24, 68);
            lblDate.Size = new Size(50, RowHeight);
            lblDate.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblDate);

            cmbDate.Location = new Point(78, 66);
            cmbDate.Size = new Size(130, RowHeight);
            cmbDate.DropDownStyle = UIDropDownStyle.DropDownList;
            cmbDate.SelectedIndexChanged += delegate { RefreshLog(); };
            Controls.Add(cmbDate);

            lblLevel.Location = new Point(224, 68);
            lblLevel.Size = new Size(50, RowHeight);
            lblLevel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblLevel);

            cmbLevel.Location = new Point(278, 66);
            cmbLevel.Size = new Size(120, RowHeight);
            cmbLevel.DropDownStyle = UIDropDownStyle.DropDownList;
            cmbLevel.SelectedIndexChanged += delegate { RefreshLog(); };
            Controls.Add(cmbLevel);

            lblKeyword.Location = new Point(414, 68);
            lblKeyword.Size = new Size(62, RowHeight);
            lblKeyword.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblKeyword);

            txtKeyword.Location = new Point(480, 66);
            txtKeyword.Size = new Size(170, RowHeight);
            txtKeyword.TextAlignment = ContentAlignment.MiddleLeft;
            txtKeyword.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    RefreshLog();
                }
            };
            Controls.Add(txtKeyword);

            btnSearch.Location = new Point(666, 66);
            btnSearch.Size = new Size(84, RowHeight);
            btnSearch.Click += delegate { RefreshLog(); };
            Controls.Add(btnSearch);

            btnExport.Location = new Point(758, 66);
            btnExport.Size = new Size(84, RowHeight);
            btnExport.Click += delegate { ExportLog(); };
            Controls.Add(btnExport);

            lblCount.Location = new Point(24, 110);
            lblCount.Size = new Size(250, 24);
            lblCount.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblCount);

            lblHint.Location = new Point(280, 110);
            lblHint.Size = new Size(780, 24);
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            lblHint.ForeColor = Color.FromArgb(200, 90, 0);
            Controls.Add(lblHint);

            grid.Location = new Point(24, 140);
            grid.Size = new Size(752, 436);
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
            grid.Columns.Add("time", "Time");
            grid.Columns.Add("level", "Level");
            grid.Columns.Add("source", "Source");
            grid.Columns.Add("text", "Text");
            grid.Columns[0].Width = 166;
            grid.Columns[1].Width = 84;
            grid.Columns[2].Width = 130;
            grid.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Controls.Add(grid);
        }

        // ---- IPluginView ----

        public string PluginId { get { return "FW.P06.LogAlarm"; } }

        public string DisplayNameKey { get { return "F_Page_P06"; } }

        public void OnInit(IHostContext context)
        {
            logService = context == null ? null : context.Get(typeof(ILogService)) as LogService;
            auth = context == null ? null : context.Get(typeof(IAuthService)) as IAuthService;
            localization = context == null ? null : context.Get(typeof(ILocalization)) as ILocalization;
            FillDates();
            RefreshLog();
        }

        public void OnActivate()
        {
            FillDates();
            RefreshLog();
        }

        public void OnDeactivate()
        {
        }

        /// <summary>BB7：启动 / 挂载时调一次，不做运行时热切换</summary>
        public void ApplyLanguage()
        {
            lblTitle.Text = L("F_Page_P06");
            lblDate.Text = L("F_P06_Date");
            lblLevel.Text = L("F_P06_Level");
            lblKeyword.Text = L("F_P06_Keyword");
            btnSearch.Text = L("F_P06_Search");
            btnExport.Text = L("F_P06_Export");
            txtKeyword.Watermark = L("F_P06_KeywordTip");
            grid.Columns[0].HeaderText = L("F_P06_ColTime");
            grid.Columns[1].HeaderText = L("F_P06_ColLevel");
            grid.Columns[2].HeaderText = L("F_P06_ColSource");
            grid.Columns[3].HeaderText = L("F_P06_ColText");
            FillLevels();
            RefreshLog();
        }

        public void OnStateChanged(RuntimeState state)
        {
            // 本页只读日志文件，不跟五态联动（日志本身由 LogService 落盘）
        }

        // 契约 IPluginView.Dispose() 由控件基类的 Dispose 满足；本页没有定时器与事件订阅

        // ---- 内部 ----

        private void FillDates()
        {
            loading = true;
            string keep = cmbDate.SelectedItem as string;
            cmbDate.Items.Clear();
            if (logService != null && Directory.Exists(logService.LogFolder))
            {
                string[] files = Directory.GetFiles(logService.LogFolder, "*.csv");
                Array.Sort(files);
                Array.Reverse(files);
                for (int i = 0; i < files.Length; i++)
                {
                    string name = Path.GetFileNameWithoutExtension(files[i]);
                    if (name.Length == 8)
                    {
                        cmbDate.Items.Add(name.Substring(0, 4) + "-" + name.Substring(4, 2) + "-" + name.Substring(6, 2));
                    }
                }
            }
            if (keep != null && cmbDate.Items.Contains(keep))
            {
                cmbDate.SelectedItem = keep;
            }
            else if (cmbDate.Items.Count > 0)
            {
                cmbDate.SelectedIndex = 0;
            }
            loading = false;
        }

        private void FillLevels()
        {
            loading = true;
            int keep = cmbLevel.SelectedIndex;
            cmbLevel.Items.Clear();
            cmbLevel.Items.Add(L("F_P06_All"));
            cmbLevel.Items.Add("Info");
            cmbLevel.Items.Add("Warn");
            cmbLevel.Items.Add("Error");
            cmbLevel.Items.Add("Alarm");
            cmbLevel.Items.Add("Operation");
            cmbLevel.SelectedIndex = keep >= 0 && keep < cmbLevel.Items.Count ? keep : 0;
            loading = false;
        }

        private void RefreshLog()
        {
            if (loading)
            {
                return;
            }
            grid.Rows.Clear();
            lblHint.Text = string.Empty;
            string date = cmbDate.SelectedItem as string;
            if (logService == null || string.IsNullOrEmpty(date))
            {
                lblCount.Text = L("F_P06_NoLog");
                return;
            }
            string path = Path.Combine(logService.LogFolder, date.Replace("-", string.Empty) + ".csv");
            if (!File.Exists(path))
            {
                lblCount.Text = L("F_P06_NoLog");
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException ex)
            {
                lblCount.Text = L("F_P06_ReadFail");
                lblHint.Text = ex.Message;
                return;
            }

            List<LogRow> rows = ParseLines(lines);
            string level = cmbLevel.SelectedIndex <= 0 ? string.Empty : (cmbLevel.SelectedItem as string);
            string keyword = txtKeyword.Text == null ? string.Empty : txtKeyword.Text.Trim();
            List<LogRow> matched = new List<LogRow>();
            for (int i = 0; i < rows.Count; i++)
            {
                LogRow row = rows[i];
                if (!string.IsNullOrEmpty(level) && row.Level != level)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(keyword) && !Matches(row, keyword))
                {
                    continue;
                }
                matched.Add(row);
            }

            int start = matched.Count > MaxRows ? matched.Count - MaxRows : 0;
            for (int i = start; i < matched.Count; i++)
            {
                grid.Rows.Add(matched[i].Time, matched[i].Level, matched[i].Source, matched[i].Text);
            }
            if (matched.Count > MaxRows)
            {
                lblCount.Text = string.Format(L("F_P06_Count"), matched.Count) + "，" +
                    string.Format(L("F_P06_Shown"), matched.Count - start);
            }
            else
            {
                lblCount.Text = string.Format(L("F_P06_Count"), matched.Count);
            }
            if (grid.Rows.Count > 0)
            {
                grid.FirstDisplayedScrollingRowIndex = grid.Rows.Count - 1;
                grid.ClearSelection();
            }
        }

        private static bool Matches(LogRow row, string keyword)
        {
            return row.Source.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || row.Text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || row.Level.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || row.Time.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>按行解析 CSV；跨行的内容（写入时被换行切断）合并到上一条的 Text 上（ponytail：不处理其它怪格式）</summary>
        private static List<LogRow> ParseLines(string[] lines)
        {
            List<LogRow> rows = new List<LogRow>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (i == 0 && line.Length > 0 && line[0] == '\uFEFF')
                {
                    line = line.Substring(1);
                }
                if (line.Length == 0)
                {
                    continue;
                }
                List<string> fields = SplitCsv(line);
                if (fields.Count < 4)
                {
                    if (rows.Count > 0)
                    {
                        rows[rows.Count - 1].Text += " " + line;
                    }
                    continue;
                }
                LogRow row = new LogRow();
                row.Time = fields[0];
                row.Level = fields[1];
                row.Source = fields[2];
                row.Text = fields[3];
                rows.Add(row);
            }
            return rows;
        }

        private static List<string> SplitCsv(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
                else if (ch == '"')
                {
                    inQuotes = true;
                }
                else if (ch == ',')
                {
                    fields.Add(current.ToString());
                    current.Length = 0;
                }
                else
                {
                    current.Append(ch);
                }
            }
            fields.Add(current.ToString());
            return fields;
        }

        private void ExportLog()
        {
            string user = auth == null ? string.Empty : auth.CurrentUser;
            if (auth == null || !auth.HasPermission(UserRole.Engineer))
            {
                lblHint.Text = L("F_P06_ExportDenied");
                if (logService != null)
                {
                    logService.Operation(user, "P06 导出被拒绝：需工程师及以上权限，当前角色 " +
                        (auth == null ? "未知" : auth.CurrentRole.ToString()));
                }
                return;
            }
            if (grid.Rows.Count == 0)
            {
                lblHint.Text = L("F_P06_Nothing");
                return;
            }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV (*.csv)|*.csv";
                dialog.FileName = "Log_" + ((cmbDate.SelectedItem as string) ?? "all").Replace("-", string.Empty) + ".csv";
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
                ExportTo(dialog.FileName, user);
            }
        }

        /// <summary>把当前表格内容写 CSV 并记 Operation；路径来自保存对话框（验证入口直接调用它，不经对话框）</summary>
        private void ExportTo(string path, string user)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Esc(L("F_P06_ColTime")) + "," + Esc(L("F_P06_ColLevel")) + "," +
                Esc(L("F_P06_ColSource")) + "," + Esc(L("F_P06_ColText")));
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                DataGridViewRow row = grid.Rows[i];
                sb.AppendLine(Esc(Convert.ToString(row.Cells[0].Value)) + "," + Esc(Convert.ToString(row.Cells[1].Value)) +
                    "," + Esc(Convert.ToString(row.Cells[2].Value)) + "," + Esc(Convert.ToString(row.Cells[3].Value)));
            }
            try
            {
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            }
            catch (IOException ex)
            {
                lblHint.Text = L("F_P06_ExportFail");
                if (logService != null)
                {
                    logService.Warn("P06", "导出失败：" + ex.Message);
                }
                return;
            }
            lblHint.Text = L("F_P06_Exported") + ": " + Path.GetFileName(path);
            if (logService != null)
            {
                logService.Operation(user, "P06 导出日志 " + grid.Rows.Count + " 条 -> " + path);
            }
        }

        private static string Esc(string value)
        {
            string text = value ?? string.Empty;
            if (text.IndexOf(',') >= 0 || text.IndexOf('"') >= 0 || text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            return text;
        }

        private string L(string key)
        {
            return localization == null || string.IsNullOrEmpty(key) ? string.Empty : localization.Get(key);
        }
    }
}
