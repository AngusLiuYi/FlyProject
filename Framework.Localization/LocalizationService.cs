using System;
using System.Collections.Generic;
using System.Globalization;
using Framework.Abstraction;

namespace Framework.Localization
{
    /// <summary>
    /// ILocalization 最小实现。依据 v2.0 正式版第 4.7 节成员表、步 2 / 3，
    /// 以及 11.11 节 BB7（启动时选定语言、重启生效、不做热重载）。
    /// DD7：词条由 Load(culture, entries) 显式灌入，不解析任何语言包文件格式（B31 不能确定）；
    /// 默认语言取 CultureInfo.CurrentCulture.Name（BCL 实测值，非臆造）；
    /// 缺词条回退默认语言并记日志、返回空串，不把 Key 显示给操作员（4.7 表）。
    /// ponytail: 只做契约要求的取词 / 切换 / 格式，内置词条内容一个都没编；
    /// B38 偏好持久化归 3.3 启动阶段（按 Q3 留后），本类不碰 IConfigStore。
    /// </summary>
    public class LocalizationService : ILocalization
    {
        private readonly object syncRoot = new object();
        private readonly Dictionary<string, Dictionary<string, string>> cultures =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private readonly ILogService log;
        private readonly string defaultCulture;
        private string currentCulture;

        /// <summary>
        /// BB7：事件能力保留但本版不主动广播（不做运行时热重载）。
        /// ponytail: 用显式 add/remove 保留事件能力，避免「事件从未使用」的编译告警。
        /// </summary>
        private Action<string> languageChangedHandlers;

        public event Action<string> LanguageChanged
        {
            add { languageChangedHandlers += value; }
            remove { languageChangedHandlers -= value; }
        }

        public LocalizationService(ILogService log)
        {
            this.log = log;
            defaultCulture = CultureInfo.CurrentCulture.Name;
            currentCulture = defaultCulture;
        }

        /// <summary>
        /// 装载一种语言的词条。由启动阶段把框架内置词条与项目外挂词条合并后灌入；
        /// 不读取目录、不解析文件格式（B31 语言包格式不能确定），格式解释权留给调用方。
        /// </summary>
        public void Load(string culture, IDictionary<string, string> entries)
        {
            if (string.IsNullOrEmpty(culture) || entries == null)
            {
                return;
            }
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> item in entries)
            {
                if (!string.IsNullOrEmpty(item.Key))
                {
                    copy[item.Key] = item.Value ?? string.Empty;
                }
            }
            lock (syncRoot)
            {
                cultures[culture] = copy;
            }
        }

        public string Get(string key)
        {
            string culture;
            lock (syncRoot)
            {
                culture = currentCulture;
            }
            return Get(key, culture);
        }

        public string Get(string key, string culture)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }
            string wanted = string.IsNullOrEmpty(culture) ? defaultCulture : culture;
            string text;
            if (TryGet(wanted, key, out text))
            {
                return text;
            }
            if (!string.Equals(wanted, defaultCulture, StringComparison.OrdinalIgnoreCase) &&
                TryGet(defaultCulture, key, out text))
            {
                Warn("词条 " + key + " 在语言 " + wanted + " 缺失，回退默认语言");
                return text;
            }
            Warn("词条 " + key + " 缺失，且默认语言无对应词条");
            return string.Empty;
        }

        public string CurrentCulture
        {
            get
            {
                lock (syncRoot)
                {
                    return currentCulture;
                }
            }
        }

        /// <summary>校验语言已挂载后才切换；不通过保持原语言（4.7 步 2 / 3）。BB7 本版不广播。</summary>
        public bool SetCulture(string culture)
        {
            if (string.IsNullOrEmpty(culture))
            {
                return false;
            }
            lock (syncRoot)
            {
                if (!cultures.ContainsKey(culture))
                {
                    return false;
                }
                currentCulture = culture;
            }
            return true;
        }

        /// <summary>已挂载语言列表（框架内置 + 项目外挂合并结果），供 P09 下拉使用</summary>
        public string[] AvailableCultures
        {
            get
            {
                lock (syncRoot)
                {
                    string[] names = new string[cultures.Count];
                    cultures.Keys.CopyTo(names, 0);
                    return names;
                }
            }
        }

        /// <summary>数值格式随 Culture；数值本身不变、不做单位换算（4.7 表）</summary>
        public string FormatNumber(double value)
        {
            return value.ToString(Culture());
        }

        /// <summary>日期格式随 Culture</summary>
        public string FormatDate(DateTime value)
        {
            return value.ToString("d", Culture());
        }

        private bool TryGet(string culture, string key, out string text)
        {
            lock (syncRoot)
            {
                Dictionary<string, string> table;
                if (cultures.TryGetValue(culture, out table) && table.TryGetValue(key, out text))
                {
                    return true;
                }
            }
            text = null;
            return false;
        }

        private CultureInfo Culture()
        {
            string culture = CurrentCulture;
            try
            {
                return CultureInfo.GetCultureInfo(culture);
            }
            catch (CultureNotFoundException)
            {
                // 未知语言名不让格式化抛异常；不臆造格式，退回 BCL 固定格式
                return CultureInfo.InvariantCulture;
            }
        }

        private void Warn(string text)
        {
            ILogService service = log;
            if (service != null)
            {
                service.Warn("Localization", text);
            }
        }
    }
}
