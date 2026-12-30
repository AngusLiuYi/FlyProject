using System;
using System.Collections.Generic;
using System.Threading;
using System.Web.Script.Serialization;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// 统一运行时参数：B17 / B27 的全部数值只从 Config/RuntimeSettings.json 读这一处。
    /// 依据 2026-12-30 FF 轮 Fly 答复「B17 与 B27 均通过一个统一的配置文件进行读取，配置文件先写默认值」，
    /// 以及 11.5 节 V4 / V7（周期、优先级、stopTimeoutMs 由配置传入，类内不臆造数值）。
    /// 重要：下面的字段初值只是「配置文件缺失或键缺失时的兜底」，且配置文件里写的是
    /// 仿真档默认初值、不是现场量产值；现场硬件对应的取值仍不能确定，按项目改配置文件即可。
    /// ponytail: 用公开字段 + 一个 Load，不建配置节 / 绑定器 / 校验器。
    /// </summary>
    public class RuntimeSettings
    {
        /// <summary>启动时选定的语言；BB7 定不做热重载，换语言改本值后重启生效</summary>
        public string Culture = "zh-CN";

        /// <summary>ThreadManager 逐条 Join 的等待上限（V7）</summary>
        public int StopTimeoutMs = 2000;

        /// <summary>5 个线程域各自的循环间隔（11.2 线程域表 / V4）</summary>
        public int FlowScanIntervalMs = 10;
        public int AxisEcatIoIntervalMs = 2;
        public int Rs485IoIntervalMs = 20;
        public int CommunicationIntervalMs = 50;
        public int LogTraceIntervalMs = 100;

        /// <summary>5 个线程域各自的 OS 优先级（V1 / V4），用名字配置便于人工改</summary>
        public string FlowScanPriority = "Normal";
        public string AxisEcatIoPriority = "AboveNormal";
        public string Rs485IoPriority = "Normal";
        public string CommunicationPriority = "Normal";
        public string LogTracePriority = "BelowNormal";

        /// <summary>按钮去抖时间（B27 / 第 9 节 DebounceMs）</summary>
        public int DebounceMs = 20;

        /// <summary>流程默认等待超时，供 WaitFor 调用方按项目配置传入（B17）</summary>
        public int WaitTimeoutMs = 5000;

        /// <summary>有效电平是否高电平（B27 / 第 9 节 ActiveLevel）</summary>
        public bool ActiveHigh = true;

        /// <summary>按钮逻辑名，对应第 9 节 SignalMap 的 LogicalName；点号由项目配置填，此处不臆造</summary>
        public string EstopDiName = "EstopFeedback";
        public string StartDiName = "Start";
        public string StopDiName = "Stop";
        public string ResetDiName = "Reset";

        /// <summary>从统一配置读一次；缺文件、缺键、格式不合法一律回退到上面的兜底值，不阻断启动（B3）</summary>
        public static RuntimeSettings Load(IConfigStore store)
        {
            RuntimeSettings s = new RuntimeSettings();
            string text = store == null ? null : store.Read("RuntimeSettings");
            Dictionary<string, object> v = SettingsJson.ParseObject(text);

            s.Culture = SettingsJson.GetString(v, "Culture", s.Culture);
            s.StopTimeoutMs = SettingsJson.GetInt(v, "StopTimeoutMs", s.StopTimeoutMs);
            s.FlowScanIntervalMs = SettingsJson.GetInt(v, "FlowScanIntervalMs", s.FlowScanIntervalMs);
            s.AxisEcatIoIntervalMs = SettingsJson.GetInt(v, "AxisEcatIoIntervalMs", s.AxisEcatIoIntervalMs);
            s.Rs485IoIntervalMs = SettingsJson.GetInt(v, "Rs485IoIntervalMs", s.Rs485IoIntervalMs);
            s.CommunicationIntervalMs = SettingsJson.GetInt(v, "CommunicationIntervalMs", s.CommunicationIntervalMs);
            s.LogTraceIntervalMs = SettingsJson.GetInt(v, "LogTraceIntervalMs", s.LogTraceIntervalMs);
            s.FlowScanPriority = SettingsJson.GetString(v, "FlowScanPriority", s.FlowScanPriority);
            s.AxisEcatIoPriority = SettingsJson.GetString(v, "AxisEcatIoPriority", s.AxisEcatIoPriority);
            s.Rs485IoPriority = SettingsJson.GetString(v, "Rs485IoPriority", s.Rs485IoPriority);
            s.CommunicationPriority = SettingsJson.GetString(v, "CommunicationPriority", s.CommunicationPriority);
            s.LogTracePriority = SettingsJson.GetString(v, "LogTracePriority", s.LogTracePriority);
            s.DebounceMs = SettingsJson.GetInt(v, "DebounceMs", s.DebounceMs);
            s.WaitTimeoutMs = SettingsJson.GetInt(v, "WaitTimeoutMs", s.WaitTimeoutMs);
            s.ActiveHigh = SettingsJson.GetBool(v, "ActiveHigh", s.ActiveHigh);
            s.EstopDiName = SettingsJson.GetString(v, "EstopDiName", s.EstopDiName);
            s.StartDiName = SettingsJson.GetString(v, "StartDiName", s.StartDiName);
            s.StopDiName = SettingsJson.GetString(v, "StopDiName", s.StopDiName);
            s.ResetDiName = SettingsJson.GetString(v, "ResetDiName", s.ResetDiName);
            return s;
        }

        /// <summary>按线程域名取优先级；未知名字或非法取值回退 Normal，不让启动崩</summary>
        public ThreadPriority GetPriority(string workerName)
        {
            string text;
            switch (workerName)
            {
                case "AxisEcatIo": text = AxisEcatIoPriority; break;
                case "Rs485Io": text = Rs485IoPriority; break;
                case "FlowScan": text = FlowScanPriority; break;
                case "Communication": text = CommunicationPriority; break;
                case "LogTrace": text = LogTracePriority; break;
                default: text = "Normal"; break;
            }
            ThreadPriority value;
            if (Enum.TryParse(text, true, out value))
            {
                return value;
            }
            return ThreadPriority.Normal;
        }
    }

    /// <summary>
    /// 极简 JSON 读取工具：用 4.8 BCL 的 JavaScriptSerializer 把文本转字典 / 数组，
    /// 只做扁平键取值，不引第三方库（11.9 节 Z3 / 11.15 节 FF8）。
    /// 与 RuntimeSettings 同文件，宿主侧读插件清单也复用它（ponytail: 一处解析两处用）。
    /// </summary>
    public static class SettingsJson
    {
        public static Dictionary<string, object> ParseObject(string text)
        {
            return Deserialize(text) as Dictionary<string, object>;
        }

        public static object[] ParseArray(string text)
        {
            object[] items = Deserialize(text) as object[];
            return items ?? new object[0];
        }

        public static int GetInt(Dictionary<string, object> values, string key, int fallback)
        {
            object value;
            if (values == null || !values.TryGetValue(key, out value) || value == null)
            {
                return fallback;
            }
            if (value is int)
            {
                return (int)value;
            }
            int result;
            if (int.TryParse(Convert.ToString(value), out result))
            {
                return result;
            }
            return fallback;
        }

        public static bool GetBool(Dictionary<string, object> values, string key, bool fallback)
        {
            object value;
            if (values == null || !values.TryGetValue(key, out value) || value == null)
            {
                return fallback;
            }
            if (value is bool)
            {
                return (bool)value;
            }
            bool result;
            if (bool.TryParse(Convert.ToString(value), out result))
            {
                return result;
            }
            return fallback;
        }

        public static string GetString(Dictionary<string, object> values, string key, string fallback)
        {
            object value;
            if (values == null || !values.TryGetValue(key, out value) || value == null)
            {
                return fallback;
            }
            string text = Convert.ToString(value);
            return string.IsNullOrEmpty(text) ? fallback : text;
        }

        private static object Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }
            try
            {
                return new JavaScriptSerializer().DeserializeObject(text);
            }
            catch (Exception)
            {
                // 配置不合法时回退默认值，不阻断启动（B3）；具体错误由调用方日志提示
                return null;
            }
        }
    }
}
