using System.Collections.Generic;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// 运行时数据区：单一真相源。依据 v2.0 正式版第 2 节职责表、第 10 节、
    /// 11.2 节 T3 与 11.5 节 V5（各线程只写自己那块快照、UI 只读、不新建并发框架）。
    /// 点位镜像、轴状态、设备状态字、当前步、报警表、当前产品 SN 都放这里。
    /// ponytail: 复用 ObjectRegistry 现有的「字典 + lock」写法，用 BCL 的 lock 与副本做快照，
    /// 不上 ReaderWriterLockSlim；需要更细粒度读写锁时再升级这一类，不提前建并发框架。
    /// </summary>
    public class RuntimeData
    {
        private readonly object syncRoot = new object();
        private readonly Dictionary<string, bool> pointMirror = new Dictionary<string, bool>();
        private readonly Dictionary<int, AxisFeedback> axisFeedback = new Dictionary<int, AxisFeedback>();
        private readonly List<string> alarms = new List<string>();

        private RuntimeState state = RuntimeState.Idle;
        private int currentStep;
        private string currentProductSn = string.Empty;
        private bool manualMode;

        /// <summary>写入单个点位镜像值，由 IO 采集线程调用</summary>
        public void SetPoint(string name, bool value)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }
            lock (syncRoot)
            {
                pointMirror[name] = value;
            }
        }

        /// <summary>点位镜像快照，UI 只读，返回副本避免外部改动内部数据</summary>
        public Dictionary<string, bool> GetPointSnapshot()
        {
            lock (syncRoot)
            {
                return new Dictionary<string, bool>(pointMirror);
            }
        }

        /// <summary>写入某轴常用反馈三项，由轴控循环调用（A6 / T5 / U6）</summary>
        public void SetAxisFeedback(int axisId, AxisFeedback feedback)
        {
            lock (syncRoot)
            {
                axisFeedback[axisId] = feedback;
            }
        }

        /// <summary>读取某轴反馈快照；AxisFeedback 是结构，返回即副本</summary>
        public AxisFeedback GetAxisFeedback(int axisId)
        {
            lock (syncRoot)
            {
                AxisFeedback value;
                if (axisFeedback.TryGetValue(axisId, out value))
                {
                    return value;
                }
                return new AxisFeedback();
            }
        }

        /// <summary>设备状态字；转换逻辑不在这里（Y5）</summary>
        public RuntimeState State
        {
            get
            {
                lock (syncRoot)
                {
                    return state;
                }
            }
            set
            {
                lock (syncRoot)
                {
                    state = value;
                }
            }
        }

        /// <summary>当前步号</summary>
        public int CurrentStep
        {
            get
            {
                lock (syncRoot)
                {
                    return currentStep;
                }
            }
            set
            {
                lock (syncRoot)
                {
                    currentStep = value;
                }
            }
        }

        /// <summary>
        /// 手 / 自动：true = 手动。LL 轮新增，由 FlowManager 在空闲态切换时写入，UI 只读。
        /// 手动是五态之外的旁路（4.2 表 / 11.20 节），不进 RuntimeState。
        /// </summary>
        public bool ManualMode
        {
            get
            {
                lock (syncRoot)
                {
                    return manualMode;
                }
            }
            set
            {
                lock (syncRoot)
                {
                    manualMode = value;
                }
            }
        }

        /// <summary>当前产品 SN；产品上下文每片一份由交接区管理，这里只记当前 SN</summary>
        public string CurrentProductSn
        {
            get
            {
                lock (syncRoot)
                {
                    return currentProductSn;
                }
            }
            set
            {
                lock (syncRoot)
                {
                    currentProductSn = value ?? string.Empty;
                }
            }
        }

        /// <summary>追加一条报警文本</summary>
        public void AddAlarm(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            lock (syncRoot)
            {
                alarms.Add(text);
            }
        }

        /// <summary>清空报警表，复位流程调用</summary>
        public void ClearAlarms()
        {
            lock (syncRoot)
            {
                alarms.Clear();
            }
        }

        /// <summary>报警表快照，UI 只读</summary>
        public string[] GetAlarmSnapshot()
        {
            lock (syncRoot)
            {
                return alarms.ToArray();
            }
        }
    }
}
