using System;
using System.IO;
using System.Text;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// IConfigStore 最小实现：按 Config/&lt;name&gt;.json 读写文本。
    /// 依据 v2.0 正式版第 10 节「配置与持久化」与 B11 固化（配置用 JSON 文件）。
    /// ponytail: 不解析 JSON、不引入第三方库；内容解释权归调用方。
    /// 改配方 / 改点位的留痕由 ILogService.Operation 承担（B8）。
    /// </summary>
    public class ConfigStore : IConfigStore
    {
        private readonly object syncRoot = new object();
        private readonly string folder;

        public ConfigStore()
        {
            folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config");
        }

        public string Read(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            lock (syncRoot)
            {
                string path = Path.Combine(folder, name + ".json");
                if (!File.Exists(path))
                {
                    return string.Empty;
                }
                return File.ReadAllText(path, Encoding.UTF8);
            }
        }

        public void Write(string name, string text)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }
            lock (syncRoot)
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, name + ".json");
                File.WriteAllText(path, text ?? string.Empty, new UTF8Encoding(false));
            }
        }
    }
}
