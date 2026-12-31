using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Framework.Abstraction;

namespace Framework.Localization
{
    /// <summary>
    /// 语言包装载。依据 2026-12-30 FF 轮 Fly 答复「语言包以 csv 文件保存，列抬头写明位置、
    /// 中文名称、简要描述、中文、英文双语。框架与项目私有可分别两处两个文件存放」，
    /// 以及 v2.0 正式版 4.7 节、图 8 的 F_ / P_ 词条 Key 前缀、11.11 节 BB7（启动时选定、不做热重载）。
    /// CSV 5 列口径：位置 = 词条 Key，中文名称 / 简要描述 供人工对照（框架不读取），
    /// 中文 = zh-CN 文案，英文 = en-US 文案（后两列即双语文案列）。
    /// 词条内容属默认初值、可改，不是确认的现场文案。
    /// ponytail: 一个装载口 + 一个读文件 + 一个 CSV 分隔，不建词条模型 / 语言包管理器。
    /// </summary>
    public static class LanguagePackLoader
    {
        /// <summary>中文文案列对应的语言名（BCL CultureInfo 名称）</summary>
        public const string ChineseCulture = "zh-CN";

        /// <summary>英文文案列对应的语言名</summary>
        public const string EnglishCulture = "en-US";

        /// <summary>
        /// 读框架与项目两个 CSV，合并成两种语言后灌入 ILocalization.Load。
        /// 先框架后项目，同名 Key 由项目覆盖；图 8 的前缀规则用于避免实际冲突。
        /// 返回成功装载的词条行数，供启动阶段记日志。
        /// </summary>
        public static int Load(ILocalization localization, string frameworkCsv, string projectCsv, ILogService log)
        {
            Dictionary<string, string> chinese = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> english = new Dictionary<string, string>(StringComparer.Ordinal);
            int count = Read(frameworkCsv, chinese, english, log) + Read(projectCsv, chinese, english, log);
            // DD7：Load 在实现类 LocalizationService 上，ILocalization 接口（4.7 节契约表）没有装载成员，
            // 故此处向下转一次；接口契约不改。
            LocalizationService service = localization as LocalizationService;
            if (service != null)
            {
                service.Load(ChineseCulture, chinese);
                service.Load(EnglishCulture, english);
            }
            return count;
        }

        private static int Read(string path, Dictionary<string, string> chinese,
                               Dictionary<string, string> english, ILogService log)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                if (log != null)
                {
                    log.Warn("LanguagePack", "语言包不存在，跳过：" + path);
                }
                return 0;
            }

            int count = 0;
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }
                    string[] cells = Split(line);
                    if (cells.Length < 5)
                    {
                        continue;
                    }
                    if (cells[0].Trim() == "位置")
                    {
                        continue; // 列抬头
                    }
                    string key = cells[0].Trim();
                    if (key.Length == 0)
                    {
                        continue;
                    }
                    chinese[key] = cells[3].Trim();
                    english[key] = cells[4].Trim();
                    count++;
                }
            }
            catch (Exception ex)
            {
                // 单个语言包失败不阻断启动（B3）；缺词条由 ILocalization 回退默认语言并记日志
                if (log != null)
                {
                    log.Error("LanguagePack", "语言包读取失败：" + path + "，" + ex.Message);
                }
            }
            return count;
        }

        /// <summary>
        /// CSV 行分隔：支持双引号包裹与 "" 转义，与 Framework.Core/LogService 的 CsvLine.Escape 写入侧对称。
        /// ponytail: 只做本框架自己写出的 CSV 形态，不处理字段内换行等未出现的情况。
        /// </summary>
        private static string[] Split(string line)
        {
            List<string> cells = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        cell.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        quoted = true;
                    }
                    else if (c == ',')
                    {
                        cells.Add(cell.ToString());
                        cell.Length = 0;
                    }
                    else
                    {
                        cell.Append(c);
                    }
                }
            }
            cells.Add(cell.ToString());
            return cells.ToArray();
        }
    }
}
