using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Framework.Abstraction;
using Framework.Core;
using Framework.Drivers;
using Framework.FlowEngine;
using Framework.Localization;
using Framework.UI.Shell;
using Framework.UI.Standard;

namespace Device.Template
{
    /// <summary>
    /// 启动五阶段编排（3.3 节：配置 → 驱动逐卡降级 → 注册流程 → 各流程 OnInit → 就绪检查）
    /// 与停止 / 复位协调。FF6 裁决：编排落宿主侧，因为 Device.Template 引用全部 8 个 Framework 项目，
    /// 而 Framework.FlowEngine 不引用 Drivers / Localization / UI.Shell（9 个 csproj 实测）；
    /// 不给 FlowEngine 加反向引用，FlowManager 仍负责流程域内的注册 / 统一 tick / 状态汇总。
    /// 依据 2026-12-30 FF 轮 Fly 四项决策与 v2.0 正式版 3.3 / 3.4 / 4.4 / 5.2 / 8 / 11.5 / 11.11 / 11.14 节。
    /// ponytail: 一个类五个阶段方法，不建阶段基类 / 编排器 / 启动上下文。
    /// </summary>
    internal sealed class Startup
    {
        private readonly CompositionRoot root;
        private readonly ILogService log;
        private readonly string baseDir;
        private readonly List<StationFlow> flows = new List<StationFlow>();
        private ThreadManager threads;

        public Startup(CompositionRoot root)
        {
            this.root = root;
            log = root == null ? null : root.Get(typeof(ILogService)) as ILogService;
            baseDir = AppDomain.CurrentDomain.BaseDirectory;
        }

        /// <summary>按 3.3 顺序跑完五阶段</summary>
        public void Run()
        {
            RuntimeSettings settings = LoadConfiguration();
            BringUpDrivers();
            RegisterFlows();
            InitFlows();
            ReadyCheck(settings);
        }

        /// <summary>
        /// 正常退出：插件逆序退订 + 线程正常停止。
        /// T3 定：急停只置 RuntimeFlags.EstopInterlock 由流程层收尾，不调用 ThreadManager.Stop。
        /// </summary>
        public void Shutdown()
        {
            PluginManager plugins = root.Get(typeof(PluginManager)) as PluginManager;
            if (plugins != null)
            {
                plugins.Unload();
            }
            if (threads != null)
            {
                threads.Stop();
            }
            Log("宿主正常退出");
        }

        // ---- 阶段 1 配置 ----

        /// <summary>
        /// 统一运行时参数、双语词条、插件清单都从输出目录的 Config/ 与 Lang/ 读（FF8）。
        /// BB7：语言只在启动时按配置选定一次，不做运行时热重载。
        /// </summary>
        private RuntimeSettings LoadConfiguration()
        {
            WarmUpPageAssemblies();

            IConfigStore store = root.Get(typeof(IConfigStore)) as IConfigStore;
            RuntimeSettings settings = RuntimeSettings.Load(store);

            ILocalization localization = root.Get(typeof(ILocalization)) as ILocalization;
            int entryCount = LanguagePackLoader.Load(localization,
                Path.Combine(baseDir, "Lang", "Framework.csv"),
                Path.Combine(baseDir, "Lang", "Project.csv"), log);
            if (localization != null && !localization.SetCulture(settings.Culture))
            {
                Log("配置语言 " + settings.Culture + " 未挂载，保持默认语言");
            }

            PluginManager plugins = root.Get(typeof(PluginManager)) as PluginManager;
            int viewCount = plugins == null ? 0 : plugins.Load(LoadManifests());
            Log("阶段 1 配置完成：词条 " + entryCount + " 条，语言 " +
                (localization == null ? "-" : localization.CurrentCulture) + "，已挂载页面 " + viewCount + " 个");
            return settings;
        }

        /// <summary>
        /// 把「只被清单勾选、代码里不 new」的标准页程序集叫进 AppDomain（II3）。
        /// 原因：C# 编译器不为「代码里没用到类型」的 ProjectReference 生成 AssemblyRef（实测
        /// Device.Template.exe 的引用清单里没有 Framework.UI.Standard），CLR 就不加载它，
        /// 阶段 1 的 ModuleCatalog 只扫已加载程序集，P05 会扫不到。
        /// ponytail: 只用 typeof 锚一次程序集并记日志，不 new 页面、不决定挂不挂（那归 PluginManifest + PluginManager）。
        /// </summary>
        private void WarmUpPageAssemblies()
        {
            Assembly standard = typeof(StatusMonitorPage).Assembly;
            Log("阶段 1 标准页程序集已加载：" + standard.GetName().Name);
        }

        /// <summary>
        /// 插件清单格式 = JSON 数组，每项字段对应 PluginManifest（FF4）；默认值为空数组。
        /// 不臆造 PluginId / 词条 Key：新增页面后在清单里追加一条即可（B21 双保险由 PluginManager 把守）。
        /// </summary>
        private List<PluginManifest> LoadManifests()
        {
            List<PluginManifest> result = new List<PluginManifest>();
            IConfigStore store = root.Get(typeof(IConfigStore)) as IConfigStore;
            object[] items = SettingsJson.ParseArray(store == null ? null : store.Read("PluginManifest"));
            for (int i = 0; i < items.Length; i++)
            {
                Dictionary<string, object> v = items[i] as Dictionary<string, object>;
                if (v == null)
                {
                    continue;
                }
                PluginManifest m = new PluginManifest();
                m.PluginId = SettingsJson.GetString(v, "PluginId", string.Empty);
                m.Source = SettingsJson.GetString(v, "Source", string.Empty);
                m.Enabled = SettingsJson.GetBool(v, "Enabled", false);
                m.Order = SettingsJson.GetInt(v, "Order", 0);
                m.DockRegion = SettingsJson.GetString(v, "DockRegion", string.Empty);
                m.DisplayNameKey = SettingsJson.GetString(v, "DisplayNameKey", string.Empty);
                m.Params = SettingsJson.GetString(v, "Params", string.Empty);
                m.RequiredRole = ParseRole(SettingsJson.GetString(v, "RequiredRole", "Operator"));
                m.Visible = SettingsJson.GetBool(v, "Visible", true);
                m.Version = SettingsJson.GetString(v, "Version", string.Empty);
                m.DefaultPage = SettingsJson.GetBool(v, "DefaultPage", false);
                m.MountTarget = ParseMount(SettingsJson.GetString(v, "MountTarget", "Tab"));
                m.SlotId = SettingsJson.GetString(v, "SlotId", string.Empty);
                m.TargetPluginId = SettingsJson.GetString(v, "TargetPluginId", string.Empty);
                m.MinWidth = SettingsJson.GetInt(v, "MinWidth", 0);
                m.MinHeight = SettingsJson.GetInt(v, "MinHeight", 0);
                result.Add(m);
            }
            return result;
        }

        private static UserRole ParseRole(string text)
        {
            UserRole value;
            return Enum.TryParse(text, true, out value) ? value : UserRole.Operator;
        }

        private static MountTarget ParseMount(string text)
        {
            MountTarget value;
            return Enum.TryParse(text, true, out value) ? value : MountTarget.Tab;
        }

        // ---- 阶段 2 驱动逐卡降级 ----

        /// <summary>
        /// FF5：只开放仿真档，不引用任何厂商 SDK。DriverConfig.DriverType = "Virtual"，
        /// 未知 / 失败按 B3 / 图 14 标记不可用 + 报警 + 挂仿真，不阻断启动。
        /// 仿真档先建一根轴 + 一套 IO + 一条通讯；轴数量与编号属项目配置，不臆造清单。
        /// </summary>
        private void BringUpDrivers()
        {
            DriverFactory factory = root.Get(typeof(DriverFactory)) as DriverFactory;
            if (factory == null)
            {
                return;
            }
            DriverConfig config = new DriverConfig("Virtual", string.Empty, new Dictionary<string, string>());
            AxisConfig axis = new AxisConfig("Axis0", "仿真轴", 1.0, AxisDriveType.Unknown, 0, 0, 0);
            IAxis axisDevice = factory.CreateAxis(axis, config);
            IIO ioDevice = factory.CreateIO(config);
            ICommChannel commDevice = factory.CreateComm(config);
            root.Register(typeof(IAxis), axisDevice);
            root.Register(typeof(IIO), ioDevice);
            root.Register(typeof(ICommChannel), commDevice);

            string[] degraded = factory.DegradedDevices;
            for (int i = 0; i < degraded.Length; i++)
            {
                if (log != null)
                {
                    log.Alarm("Startup", "设备标记不可用并降级仿真：" + degraded[i]);
                }
            }
            Log("阶段 2 驱动逐卡降级完成：仿真轴 / IO / 通讯已注册，降级 " + degraded.Length + " 项");
        }

        // ---- 阶段 3 注册流程 ----

        /// <summary>
        /// 共用 ModuleCatalog 扫描工位流程类型（3.4 / B49①），再把示例流程实例化并注册（HH 轮）。
        /// B7（流程定义格式与步骤实例化签名）仍待 Fly 拍板：此处只装示例流程、直接 new，
        /// 步骤序列在 SampleStationFlow 构造里代码装配；正式流程清单按 B7 由配置驱动，届时替换这一段。
        /// </summary>
        private void RegisterFlows()
        {
            List<Type> types = ModuleCatalog.Find<StationFlow>(log);
            FlowManager manager = root.Get(typeof(IFlow)) as FlowManager;
            SampleStationFlow sample = new SampleStationFlow(root);
            if (manager != null && manager.Register(sample))
            {
                flows.Add(sample);
            }
            Log("阶段 3 注册流程：发现工位流程类型 " + types.Count + " 个，已注册 " + flows.Count
                + " 个（示例 ST01；B7 流程定义格式未定）");
        }

        // ---- 阶段 4 各流程 OnInit ----

        /// <summary>对阶段 3 已注册的每个流程调一次 OnInit（虚方法，示例未覆写）</summary>
        private void InitFlows()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].OnInit();
            }
            Log("阶段 4 各流程 OnInit 完成：" + flows.Count + " 个");
        }

        // ---- 阶段 5 就绪检查 ----

        /// <summary>
        /// FF7：只接 FlowScan 一条（FlowManager 同时实现 IFlow 与 IWorkerLoop，CC7）。
        /// 其余 4 个白名线程域尚无 IWorkerLoop 实现，按 Q3 留后，不造空转 worker。
        /// 数值全部来自统一配置（FF2），类内不写死。
        /// </summary>
        private void ReadyCheck(RuntimeSettings settings)
        {
            threads = new ThreadManager(settings.StopTimeoutMs);
            root.Register(typeof(ThreadManager), threads);
            IWorkerLoop flowScan = root.Get(typeof(IFlow)) as IWorkerLoop;
            if (flowScan != null)
            {
                threads.Add(flowScan, settings.FlowScanIntervalMs, settings.GetPriority("FlowScan"));
            }
            threads.Start();
            Log("阶段 5 就绪检查完成：已启动 " + threads.Count + " 条工作线程");
        }

        private void Log(string text)
        {
            if (log != null)
            {
                log.Info("Startup", text);
            }
        }
    }
}
