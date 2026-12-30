using System;
using System.Collections.Generic;
using System.Threading;
using Framework.Abstraction;

namespace Framework.FlowEngine
{
    /// <summary>
    /// 工位流程基类：一个工位 = 一个实例，各自带状态机、当前步、状态字、物料上下文，独立实例不共享（图 10）。
    /// 依据 v2.0 正式版 5.2 成员表与 5.1 状态 / 工步契约表、图 9 五态状态机。
    /// CC5：自身实现 IStepContext，Execute(this) 注入，不新造 StepContext 类（ponytail:）。
    /// 项目侧只覆写 6 个钩子与写 IStep 实现，不写调度；何时调用、一轮推几步由 FlowManager 决定。
    /// CC6：五态状态机主循环落在本类；Manual 为调试页旁路、不进状态字（Y5 / 图 9）。
    /// </summary>
    public class StationFlow : IStepContext
    {
        private readonly IHostContext context;
        private readonly ILogService log;
        private readonly List<IStep> steps = new List<IStep>();
        private int stepIndex;
        private bool stepEntered;

        // WaitFor 的非阻塞等待状态：只记起始时刻与条件，每轮扫描判定一次（第 6 节）
        private Func<bool> waitCondition;
        private Action waitOnTimeout;
        private DateTime waitStart;
        private int waitTimeoutMs;

        /// <summary>工位号；项目配置 + 特性标记，Manager 按它排序和路由（5.2 表）</summary>
        public string StationNo { get; private set; }

        /// <summary>工位名</summary>
        public string Name { get; private set; }

        /// <summary>本工位状态字，转换条件按 5.1 表</summary>
        public RuntimeState State { get; private set; }

        /// <summary>本工位局部状态（5.2 表 LocalState）</summary>
        public LocalState Local { get; private set; }

        /// <summary>当前物料（5.2 表 MaterialContext），一片一份</summary>
        public MaterialContext Material { get; private set; }

        /// <summary>型号配方由 FlowManager / 项目注入；结构未定（B7），object 占位</summary>
        public object Recipe { get; set; }

        public StationFlow(string stationNo, string name, IHostContext context)
        {
            StationNo = stationNo ?? string.Empty;
            Name = name ?? string.Empty;
            this.context = context;
            log = context == null ? null : context.Get(typeof(ILogService)) as ILogService;
            Local = new LocalState();
            Material = new MaterialContext();
            State = RuntimeState.Idle;
        }

        // ---- IStepContext ----

        public IHostContext Devices { get { return context; } }

        public MaterialContext ProductContext { get { return Material; } }

        public ILogService Logger { get { return log; } }

        /// <summary>报一个报警，转发到统一日志服务（不新开报警类型）</summary>
        public void Alarm(string code, string text)
        {
            if (log != null)
            {
                log.Alarm(code, text);
            }
        }

        /// <summary>
        /// 工程推断：5.1 表只给成员名、未给取消源形态；本轮未提供取消源，
        /// 返回未取消的令牌，取消策略待框架彻底实现后按 Fly 节奏细化。
        /// </summary>
        public CancellationToken CancelToken { get { return new CancellationToken(false); } }

        // ---- 流程定义与项目钩子 ----

        /// <summary>由 FlowManager 按项目流程清单装入工步序列（类内不自行扫描、不自行实例化）</summary>
        public void AddStep(IStep step)
        {
            if (step != null)
            {
                steps.Add(step);
            }
        }

        /// <summary>初始化钩子，项目按需覆写</summary>
        public virtual void OnInit() { }

        /// <summary>启动钩子，项目按需覆写</summary>
        public virtual void OnStart() { }

        /// <summary>每轮扫描钩子，项目按需覆写；不写调度</summary>
        public virtual void OnTick() { }

        /// <summary>暂停 / 挂起钩子，项目按需覆写</summary>
        public virtual void OnPause() { }

        /// <summary>复位钩子，项目按需覆写</summary>
        public virtual void OnReset() { }

        /// <summary>异常钩子，项目按需覆写</summary>
        public virtual void OnFault() { }

        /// <summary>
        /// 非阻塞等待：等 IO / 等到位 / 等视觉结果统一走它（5.1 表、第 6 节、8 节参考 Demo 冲突分析）。
        /// 只登记条件与起始时刻，由 Tick 每轮判定一次；绝不 Thread.Sleep / Application.DoEvents。
        /// 工程推断：timeoutMs 单位与数值属 B17 / B27 留白，本轮不臆造，由调用方按项目配置传入。
        /// </summary>
        protected void WaitFor(Func<bool> condition, int timeoutMs, Action onTimeout)
        {
            waitCondition = condition;
            waitOnTimeout = onTimeout;
            waitTimeoutMs = timeoutMs;
            waitStart = DateTime.UtcNow;
        }

        // ---- 状态机与扫描（由 FlowManager 调用，项目侧不写调度）----

        /// <summary>Idle -> Auto（5.1 表：启动命令且前置条件满足）</summary>
        internal void Start()
        {
            if (State != RuntimeState.Idle)
            {
                return;
            }
            State = RuntimeState.Auto;
            Local.State = State;
            OnStart();
        }

        /// <summary>Auto -> Pause（暂停保持点位与上下文）</summary>
        internal void PauseFlow()
        {
            if (State != RuntimeState.Auto)
            {
                return;
            }
            State = RuntimeState.Pause;
            Local.State = State;
            OnPause();
        }

        /// <summary>Pause -> Auto</summary>
        internal void ResumeFlow()
        {
            if (State != RuntimeState.Pause)
            {
                return;
            }
            State = RuntimeState.Auto;
            Local.State = State;
        }

        /// <summary>
        /// 停止：当前步安全收尾 → 挂起 → 回 Idle（5.3 表）。
        /// 工程推断：5.2 钩子表未列 OnStop，「各流程挂起」复用 OnPause 钩子。
        /// </summary>
        internal void StopFlow()
        {
            ClearWait();
            State = RuntimeState.Idle;
            Local.State = State;
            OnPause();
        }

        /// <summary>复位：清报警 → 回零归位 → 清上下文 → 回 Idle（5.3 表）；急停后必须走完整复位</summary>
        internal void ResetFlow()
        {
            ClearWait();
            State = RuntimeState.Resetting;
            Local.State = State;
            OnReset();
            Local.Clear();
            Material.Clear();
            stepIndex = 0;
            stepEntered = false;
            State = RuntimeState.Idle;
            Local.State = State;
        }

        /// <summary>进入异常态：报警、联锁置位、留痕（图 9、第 9 节 Estop 表）</summary>
        internal void EnterFault(string reason)
        {
            ClearWait();
            State = RuntimeState.Fault;
            Local.State = State;
            if (log != null)
            {
                log.Alarm("FLOW_FAULT", StationNo + " step=" + Local.CurrentStep + " " + reason);
            }
            OnFault();
        }

        /// <summary>
        /// 单轮扫描：只推一个工步，Waiting 不占线程（图 9 / 图 10 / 5.2 表「统一 tick」）。
        /// 由 FlowManager 每轮调用一次；单点异常由本类转成 Fault，不向外扩散到扫描线程。
        /// </summary>
        internal void Tick()
        {
            if (State != RuntimeState.Auto)
            {
                return;
            }

            // 项目钩子每轮一次；钩子异常按单点失败进 Fault，不拖死扫描线程
            try
            {
                OnTick();
            }
            catch (Exception ex)
            {
                EnterFault("OnTick: " + ex.Message);
                return;
            }

            // WaitFor 等待中：条件满足继续推进、超时进 Fault、否则本轮什么都不做
            if (waitCondition != null)
            {
                bool satisfied;
                try
                {
                    satisfied = waitCondition();
                }
                catch (Exception ex)
                {
                    EnterFault("WaitFor condition: " + ex.Message);
                    return;
                }
                if (satisfied)
                {
                    ClearWait();
                    CompleteStep();
                    return;
                }
                if (waitTimeoutMs > 0 &&
                    (DateTime.UtcNow - waitStart).TotalMilliseconds >= waitTimeoutMs)
                {
                    Action callback = waitOnTimeout;
                    ClearWait();
                    if (callback != null)
                    {
                        callback();
                    }
                    EnterFault("WaitFor timeout");
                }
                return;
            }

            if (stepIndex >= steps.Count)
            {
                // 流程走完 → 空闲（5.1 表 Auto 退出条件）
                StopFlow();
                return;
            }

            IStep step = steps[stepIndex];
            if (!stepEntered)
            {
                step.Enter();
                stepEntered = true;
                Local.CurrentStep = step.StepNo;
                if (Material != null)
                {
                    Material.CurrentStep = step.StepNo;
                }
            }

            StepResult result;
            try
            {
                result = step.Execute(this);
            }
            catch (Exception ex)
            {
                step.OnFault();
                EnterFault("Execute: " + ex.Message);
                return;
            }

            switch (result)
            {
                case StepResult.Done:
                    CompleteStep();
                    break;
                case StepResult.Waiting:
                    // 等条件，下一轮扫描再判，不占线程（5.1 表）
                    break;
                case StepResult.Retry:
                    Local.LoopCount++;
                    break;
                case StepResult.Abort:
                    step.OnFault();
                    EnterFault("Step aborted: " + step.Name);
                    break;
            }
        }

        private void CompleteStep()
        {
            if (stepIndex < steps.Count)
            {
                steps[stepIndex].Exit();
            }
            stepEntered = false;
            stepIndex++;
            if (stepIndex < steps.Count)
            {
                Local.CurrentStep = steps[stepIndex].StepNo;
            }
        }

        private void ClearWait()
        {
            waitCondition = null;
            waitOnTimeout = null;
            waitTimeoutMs = 0;
        }
    }
}
