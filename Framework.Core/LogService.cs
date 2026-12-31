using System;
using System.IO;
using System.Text;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// ILogService 最小实现：按天一个 CSV，分级追加。
    /// 依据 v2.0 正式版第 10 节「日志与报警」、B14（按天滚动、保留周期可配）、B12（记人记时）。
    /// ponytail: 保留周期可配但不臆造数值，本轮不做自动清理；
    /// 不自带落盘线程（线程归 ThreadManager，11.5 V6）；复用 BCL 的 File / lock，不新建并发框架。
    /// </summary>
    public class LogService : ILogService
    {
        private readonly object syncRoot = new object();
        private readonly string folder;

        public LogService()
        {
            folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
        }

        /// <summary>
        /// 日志目录只读入口（KK 后轮 P06 日志报警页用）。
        /// 不改 ILogService 契约：页面按类型取到 ILogService 后向下转型读这一个属性，
        /// 与 LanguagePackLoader 读 Load 的先例一致（11.21 节 KK/LL 轮注记）。
        /// </summary>
        public string LogFolder { get { return folder; } }

        public void Info(string source, string text)
        {
            Write("Info", source, text);
        }

        public void Warn(string source, string text)
        {
            Write("Warn", source, text);
        }

        public void Error(string source, string text)
        {
            Write("Error", source, text);
        }

        public void Alarm(string code, string text)
        {
            Write("Alarm", code, text);
        }

        public void Operation(string user, string text)
        {
            Write("Operation", user, text);
        }

        private void Write(string level, string source, string text)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "," +
                CsvLine.Escape(level) + "," + CsvLine.Escape(source) + "," +
                CsvLine.Escape(text) + Environment.NewLine;
            lock (syncRoot)
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd") + ".csv");
                File.AppendAllText(path, line, Encoding.UTF8);
            }
        }
    }

    /// <summary>
    /// CSV 单元转义。与 LogService 同文件，避免为几行工具方法新开文件（ponytail）。
    /// ponytail: 只处理写入转义；读取侧按简单逗号分隔，字段内换行场景不处理，需要时再升级。
    /// </summary>
    internal static class CsvLine
    {
        internal static string Escape(string value)
        {
            string text = value ?? string.Empty;
            if (text.IndexOf(',') >= 0 || text.IndexOf('"') >= 0 ||
                text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            return text;
        }
    }
}
