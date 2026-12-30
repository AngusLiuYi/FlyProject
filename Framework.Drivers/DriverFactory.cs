using System;
using System.Collections.Generic;
using Framework.Abstraction;

namespace Framework.Drivers
{
    /// <summary>
    /// 驱动配置载体。依据 v2.0 图 15「DriverFactory · 读 DriverConfig（驱动类型 / 程序集 / 参数）」。
    /// EE8 工程推断：文档只给三个名称、未给字段类型，此处取最小可读形态。
    /// Assembly 字段只记录、<strong>不执行 Assembly.LoadFrom</strong>（3.5 节 / 11.11 节 BB3 / B49①）；
    /// Parameters 由项目侧配置提供，本类不解析任何配置文件格式（B11 固化的 JSON 文本解释权归调用方）。
    /// </summary>
    public class DriverConfig
    {
        /// <summary>驱动类型；本轮只有图 15 的 Virtual 档，不臆造厂商型号</summary>
        public string DriverType { get; private set; }

        /// <summary>程序集名，仅记录用；本轮不据此加载文件</summary>
        public string Assembly { get; private set; }

        /// <summary>参数表；键与取值由项目配置决定，本类不解释</summary>
        public Dictionary<string, string> Parameters { get; private set; }

        public DriverConfig(string driverType, string assembly, Dictionary<string, string> parameters)
        {
            DriverType = driverType;
            Assembly = assembly;
            Parameters = parameters;
        }
    }

    /// <summary>
    /// 驱动工厂。依据 v2.0 图 15、3.3 节「驱动逐卡降级」、13 节 B3、图 14 降级规则
    /// 「初始化失败不阻断启动：该设备标记不可用 + 自动挂仿真驱动 + 报警」。
    /// EE8：本轮只认编译期已引用的仿真档；真实厂商适配器待厂商运控卡型号与 SDK 对 4.8 支持
    /// 确定后按同一模板扩展（EE10，需 Fly 决策）。
    /// ponytail: 一个分派检查 + 一个降级出口，不建适配器注册表、不开反射加载通道。
    /// </summary>
    public class DriverFactory
    {
        private readonly ILogService log;
        private readonly List<string> degraded = new List<string>();

        public DriverFactory(ILogService log)
        {
            this.log = log;
        }

        /// <summary>已降级（标记不可用）的设备名，供 3.3 启动五阶段的就绪检查读取（EE10 留后）</summary>
        public string[] DegradedDevices
        {
            get
            {
                lock (degraded)
                {
                    return degraded.ToArray();
                }
            }
        }

        /// <summary>创建轴适配器；非仿真档一律降级到仿真（B3 / 图 14）</summary>
        public IAxis CreateAxis(AxisConfig axisConfig, DriverConfig config)
        {
            EnsureSimulation(config, "Axis");
            return new VirtualAxis(axisConfig, log);
        }

        /// <summary>创建 IO 适配器</summary>
        public IIO CreateIO(DriverConfig config)
        {
            EnsureSimulation(config, "IO");
            return new VirtualIO(log);
        }

        /// <summary>创建通讯通道</summary>
        public ICommChannel CreateComm(DriverConfig config)
        {
            EnsureSimulation(config, "Comm");
            return new VirtualComm(log);
        }

        /// <summary>
        /// 逐卡降级检查。缺配置或 Virtual 档直接放行；其它类型按 B3 / 图 14
        /// 标记不可用 + 报警 + 自动挂仿真，不抛异常、不阻断启动。
        /// 工程推断：降级分派算法文档未给；本轮只有仿真档，故创建动作固定为 Virtual。
        /// </summary>
        private void EnsureSimulation(DriverConfig config, string device)
        {
            if (config == null || string.IsNullOrEmpty(config.DriverType) ||
                string.Equals(config.DriverType, "Virtual", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            lock (degraded)
            {
                if (!degraded.Contains(device))
                {
                    degraded.Add(device);
                }
            }
            if (log != null)
            {
                log.Warn("DriverFactory", device + " 驱动类型 " + config.DriverType + " 不可用，降级仿真");
                log.Alarm("DriverFallback", device + " 降级为仿真驱动");
            }
        }
    }
}
