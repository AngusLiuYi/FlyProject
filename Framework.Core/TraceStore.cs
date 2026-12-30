using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// ITraceStore 最小实现：CSV 追加 + 按 SN 全表扫描（11.9 节 K6 技术推断，不臆造性能阈值）。
    /// 依据 v2.0 正式版第 10 节「数据追溯：按 SN 可查全过程」与 B11 固化（过程数据 CSV 文件）。
    /// ponytail: MES 回执列本轮留空不写（Fly 第 4 条「MES 先不做」）；
    /// Read 按简单逗号分隔取第 2 列 SN，字段内逗号 / 引号场景不处理，需要时再升级。
    /// </summary>
    public class TraceStore : ITraceStore
    {
        private readonly object syncRoot = new object();
        private readonly string folder;

        public TraceStore()
        {
            folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Trace");
        }

        public void Append(string sn, string step, string value, string result)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "," +
                CsvLine.Escape(sn) + "," + CsvLine.Escape(step) + "," +
                CsvLine.Escape(value) + "," + CsvLine.Escape(result) + Environment.NewLine;
            lock (syncRoot)
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd") + ".csv");
                File.AppendAllText(path, line, Encoding.UTF8);
            }
        }

        public string[] Read(string sn)
        {
            if (string.IsNullOrEmpty(sn))
            {
                return new string[0];
            }
            List<string> found = new List<string>();
            lock (syncRoot)
            {
                if (!Directory.Exists(folder))
                {
                    return found.ToArray();
                }
                string[] files = Directory.GetFiles(folder, "*.csv");
                for (int i = 0; i < files.Length; i++)
                {
                    string[] lines = File.ReadAllLines(files[i], Encoding.UTF8);
                    for (int j = 0; j < lines.Length; j++)
                    {
                        string[] fields = lines[j].Split(',');
                        if (fields.Length > 1 && fields[1] == sn)
                        {
                            found.Add(lines[j]);
                        }
                    }
                }
            }
            return found.ToArray();
        }
    }
}
