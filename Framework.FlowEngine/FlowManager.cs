using System;
using System.Collections.Generic;
using Framework.Abstraction;
using Framework.Core;

namespace Framework.FlowEngine
{
    /// <summary>
    /// 唯一调度者：管所有工位流程实例的注册、启停、统一 tick、单步、状态汇总、物料路由、报警联锁（5.2 表 / 图 10）。
    /// 同时实现 IFlow（5.1 表流程层对外唯一门面，CC3）与 IWorkerLoop（11.2 节线程域表 / V1–V7，CC7）。
    /// Name 固定 "FlowScan"，与 ThreadManager 白名单中的流程扫描线程一致；本类不建线程、不自带循环。
    /// 依据 v2.0 正式版 3.3 / 5.2 / 5.3 / 5.5 节、第 9 节 Estop 表与 T3、11.5 节 V6、图 12。
    /// CC9：本轮只落统一 tick 与门面转发，3.3 启动五阶段编排与初始化失败挂仿真按 Q3 放最后。
    /// </summary>
    public class FlowManager : IFlow, IWorkerLoop
    {
        private readonly ILogService log;
        private readonly CommandQueue commands;
        private readonly EventBus events;
        private readonly RuntimeData runtime;
        private readonly List<StationFlow> flows = new List<StationFlow>();

        // 交接区（5.5 图 12 Req / Ack）。ponytail: 合并进 Manager，不新开文件。
        private readonly Dictionary<string, MaterialContext> handover =
            new Dictionary<string, MaterialContext>();

        private RuntimeState lastPublished = RuntimeState.Idle;
        private bool estopHandled;
        private bool singleStepMode;
        private bool stepPending;
        private bool manualMode;

        public FlowManager(IHostContext context)
        {
            log = context == null ? null : context.Get(typeof(ILogService)) as ILogService;
            commands = context == null ? null : context.Get(typeof(CommandQueue)) as CommandQueue;
            events = context == null ? null : context.Get(typeof(EventBus)) as EventBus;
            runtime = context == null ? null : context.Get(typeof(RuntimeData)) as RuntimeData;
        }

        /// <summary>工作循环名，对应 11.2 节线程域与 ThreadManager 白名单（CC7）</summary>
        public string Name { get { return "FlowScan"; } }

        /// <summary>已注册工位流程数</summary>
        public int Count { get { return flows.Count; } }

        /// <summary>当前是否单步模式（5.3 表 / 5.2 表「单步控制」）</summary>
        public bool SingleStepMode { get { return singleStepMode; } }

        /// <summary>当前是否手动模式（4.2 表手/自动，LL 轮）；运行时数据区 RuntimeData.ManualMode 是 UI 读的那份</summary>
        public bool ManualMode { get { return manualMode; } }

        // ---- IFlow 门面 ----

        /// <summary>当前步号，取运行时数据区当前值</summary>
        public int CurrentStep { get { return runtime == null ? 0 : runtime.CurrentStep; } }

        /// <summary>
        /// 载入流程定义。CC3：definition 类型与流程定义格式文档未给（B7 版本号 + 校验），
        /// 本轮只记日志、不解析、不臆造格式；五阶段编排按 Q3 放最后。
        /// </summary>
        public void Load(object definition)
        {
            if (log != null)
            {
                log.Info("FlowManager", "流程定义已载入，格式校验按 B7 与启动五阶段留后");
            }
        }

        /// <summary>启动：按注册顺序进入 Auto</summary>
        public void Run()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].Start();
            }
        }

        /// <summary>统一挂起（5.2 表）</summary>
        public void Pause()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].PauseFlow();
            }
        }

        /// <summary>统一恢复</summary>
        public void Resume()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].ResumeFlow();
            }
        }

        /// <summary>
        /// 复位：统一复位顺序（含交接区清空，5.2 / 5.3 表）；急停后必须走完整复位，不允许断点续跑。
        /// T3：软件联锁标志在流程层收尾时清除，ThreadManager 不 Stop（第 9 节 B18 安全边界）。
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].ResetFlow();
            }
            lock (handover)
            {
                handover.Clear();
            }
            if (runtime != null)
            {
                runtime.ClearAlarms();
            }
            RuntimeFlags.EstopInterlock = false;
            estopHandled = false;
        }

        /// <summary>急停：抢占全部流程，进 Fault 并留痕（第 9 节 Estop 表）</summary>
        public void EStop()
        {
            HandleEstop();
        }

        // ---- 注册与交接区 ----

        /// <summary>
        /// 注册工位流程，校验工位号不重复（5.2 表）。
        /// 工程推断：5.2 表另要求「依赖顺序无环」，但本轮无依赖声明契约，按 ponytail 不做环检测。
        /// </summary>
        public bool Register(StationFlow flow)
        {
            if (flow == null || string.IsNullOrEmpty(flow.StationNo))
            {
                return false;
            }
            for (int i = 0; i < flows.Count; i++)
            {
                if (flows[i].StationNo == flow.StationNo)
                {
                    if (log != null)
                    {
                        log.Warn("FlowManager", "工位号重复，跳过注册：" + flow.StationNo);
                    }
                    return false;
                }
            }
            flows.Add(flow);
            return true;
        }

        /// <summary>交接区请求：同一区域已有物料时拒绝，防重防丢（5.5 图 12 / 5.2 表）</summary>
        public bool Request(string zoneId, MaterialContext material)
        {
            if (string.IsNullOrEmpty(zoneId) || material == null)
            {
                return false;
            }
            lock (handover)
            {
                if (handover.ContainsKey(zoneId))
                {
                    return false;
                }
                handover[zoneId] = material;
            }
            material.AddHandover(material.FromStation, zoneId);
            return true;
        }

        /// <summary>交接区应答：取走物料并记去向，返回 null 表示区域无物料</summary>
        public MaterialContext Acknowledge(string zoneId, string toStation)
        {
            if (string.IsNullOrEmpty(zoneId))
            {
                return null;
            }
            MaterialContext material;
            lock (handover)
            {
                if (!handover.TryGetValue(zoneId, out material))
                {
                    return null;
                }
                handover.Remove(zoneId);
            }
            material.ToStation = toStation;
            material.AddHandover(zoneId, toStation);
            return material;
        }

        // ---- IWorkerLoop：统一 tick ----

        /// <summary>
        /// 每轮扫描一次：T3 急停联锁收尾 → 消费一条命令 → 依次推每个流程一步 → 状态汇总。
        /// 工程推断（CC7）：命令字符串取值文档未给命令字典，此处按 5.1 / 5.3 表动作名取最小集合。
        /// 单点异常隔离，不向 ThreadManager 的循环体外抛。
        /// </summary>
        public void DoWork()
        {
            if (RuntimeFlags.EstopInterlock)
            {
                if (!estopHandled)
                {
                    HandleEstop();
                }
                return;
            }
            estopHandled = false;

            ConsumeCommand();

            bool advance = !singleStepMode || stepPending;
            stepPending = false;
            if (advance)
            {
                for (int i = 0; i < flows.Count; i++)
                {
                    try
                    {
                        flows[i].Tick();
                    }
                    catch (Exception ex)
                    {
                        // 单个流程异常只置本流程 Fault，不拖死其余流程与扫描线程
                        flows[i].EnterFault("Tick: " + ex.Message);
                    }
                }
            }

            PublishState();
        }

        private void ConsumeCommand()
        {
            string command;
            if (commands == null || !commands.TryDequeue(out command))
            {
                return;
            }
            switch (command)
            {
                case "Start":
                    // LL：手动是旁路，控制权在调试页，流程层挂起不接启动（4.2 表手/自动）
                    if (manualMode)
                    {
                        if (log != null)
                        {
                            log.Warn("FlowManager", "手动模式下拒绝启动，请先切回自动");
                        }
                        break;
                    }
                    Run();
                    break;
                case "Pause":
                    Pause();
                    break;
                case "Resume":
                    Resume();
                    break;
                case "Stop":
                    StopAll();
                    break;
                case "Reset":
                    Reset();
                    break;
                case "EStop":
                    EStop();
                    break;
                case "StepModeOn":
                    singleStepMode = true;
                    break;
                case "StepModeOff":
                    singleStepMode = false;
                    break;
                case "Step":
                    // 单步模式下每收到一次 Step 命令才推进（5.3 表）
                    stepPending = true;
                    break;
                case "ManualOn":
                    SwitchManual(true);
                    break;
                case "ManualOff":
                    SwitchManual(false);
                    break;
                default:
                    if (log != null)
                    {
                        log.Warn("FlowManager", "未知命令，已丢弃：" + command);
                    }
                    break;
            }
        }

        private void StopAll()
        {
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].StopFlow();
            }
        }

        /// <summary>
        /// 手 / 自动切换（4.2 表，LL 轮）：仅空闲态允许，非空闲一律拒绝并留痕；
        /// 切手动后流程层挂起（拒绝启动），设备控制权归调试页，复位不清这个标志（操作员自己切回）。
        /// 不进 RuntimeState 五态——手动是旁路，状态字仍显示空闲（11.20 节）。
        /// </summary>
        private void SwitchManual(bool manual)
        {
            RuntimeState current = runtime == null ? RuntimeState.Idle : runtime.State;
            if (current != RuntimeState.Idle)
            {
                if (log != null)
                {
                    log.Warn("FlowManager", "手/自动切换被拒绝：当前状态 " + current + "，仅空闲态允许切换");
                }
                return;
            }
            if (manualMode == manual)
            {
                return;
            }
            manualMode = manual;
            if (runtime != null)
            {
                runtime.ManualMode = manual;
            }
            if (log != null)
            {
                log.Operation(string.Empty, "手/自动切换 -> " + (manual ? "手动" : "自动"));
            }
            if (events != null)
            {
                events.Publish("ManualMode", manual ? "1" : "0");
            }
        }

        private void HandleEstop()
        {
            estopHandled = true;
            // 第 9 节 Estop 表：必记，含触发前后各流程当前步
            if (log != null)
            {
                for (int i = 0; i < flows.Count; i++)
                {
                    log.Error("FlowManager", "急停前 " + flows[i].StationNo
                        + " step=" + flows[i].Local.CurrentStep + " state=" + flows[i].State);
                }
                log.Alarm("ESTOP", "急停联锁置位，全部流程进 Fault");
            }
            for (int i = 0; i < flows.Count; i++)
            {
                flows[i].EnterFault("Estop interlock");
            }
            if (runtime != null)
            {
                runtime.AddAlarm("急停联锁：全部流程进 Fault");
            }
            if (events != null)
            {
                events.Publish("Alarm", "ESTOP");
            }
        }

        private void PublishState()
        {
            // 状态汇总：各流程状态 → 工位状态 → 全局设备状态字 → 事件总线（5.2 表 / 图 12）
            // 工程推断（CC8）：文档未给「最高级」优先级顺序，此处取 Fault > Resetting > Pause > Auto > Idle。
            RuntimeState summary = RuntimeState.Idle;
            int summaryRank = Rank(summary);
            int currentStep = 0;
            for (int i = 0; i < flows.Count; i++)
            {
                int rank = Rank(flows[i].State);
                if (rank > summaryRank)
                {
                    summaryRank = rank;
                    summary = flows[i].State;
                }
                if (flows[i].State == RuntimeState.Auto)
                {
                    currentStep = flows[i].Local.CurrentStep;
                }
            }
            if (runtime != null)
            {
                runtime.State = summary;
                runtime.CurrentStep = currentStep;
            }
            if (summary != lastPublished)
            {
                lastPublished = summary;
                if (events != null)
                {
                    events.Publish("StateChanged", summary.ToString());
                }
                if (log != null)
                {
                    log.Info("FlowManager", "设备状态字 -> " + summary);
                }
            }
        }

        private static int Rank(RuntimeState state)
        {
            switch (state)
            {
                case RuntimeState.Fault: return 5;
                case RuntimeState.Resetting: return 4;
                case RuntimeState.Pause: return 3;
                case RuntimeState.Auto: return 2;
                default: return 1;
            }
        }
    }
}
