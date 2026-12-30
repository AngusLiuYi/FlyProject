using System;
using System.Collections.Generic;
using System.Threading;

namespace Framework.Core
{
    /// <summary>
    /// 线程管理器：V1 拍板取形态 B——每个工作循环一条独立 Thread，由本类统一启停与优先级。
    /// 解决 U4 单总线程的队头阻塞、以及 SetPriority 对队列内调用无效两个问题（11.4 节）。
    /// 周期与优先级由 Add 传入（V2 / V4），实例化由组合根 / 配置负责（T4 / V6）。
    /// 按 T3，急停只置 RuntimeFlags.EstopInterlock 由流程层收尾，Stop 仅用于正常停止。
    /// 按 V5，各线程只写自己那块运行时数据区快照，UI 只读；跨线程同步复用 ObjectRegistry 的 lock，不另建并发框架。
    /// </summary>
    public class ThreadManager
    {
        // V3：5 个固定工作循环名，对应 11.2 节线程域表（UI 的 STA 消息循环不进池）。
        // ponytail: 只做白名单与重名校验，不设数值上限；超量由配置侧控制。
        private static readonly string[] AllowedNames =
        {
            "AxisEcatIo", "Rs485Io", "FlowScan", "Communication", "LogTrace"
        };

        // ponytail: 私有数据持有者，不是新抽象；每条线程一份自己的循环参数与运行状态。
        private class WorkerEntry
        {
            public IWorkerLoop Worker;
            public int IntervalMs;
            public ThreadPriority Priority;
            public Thread Thread;
            public volatile bool Running;
        }

        private readonly List<WorkerEntry> workers = new List<WorkerEntry>();
        private readonly object workersLock = new object();
        private readonly int stopTimeoutMs;
        private volatile bool running;

        /// <summary>
        /// stopTimeoutMs 为逐线程 Join 的等待上限（V7），由配置 / 组合根传入，类内不臆造数值。
        /// ponytail: 统一单值超时；现场若需要按线程分级超时再升级，不做「以后用得上」的配置项。
        /// </summary>
        public ThreadManager(int stopTimeoutMs)
        {
            this.stopTimeoutMs = stopTimeoutMs;
        }

        /// <summary>当前是否在运行</summary>
        public bool IsRunning
        {
            get { return running; }
        }

        /// <summary>已登记的工作循环数量</summary>
        public int Count
        {
            get
            {
                lock (workersLock)
                {
                    return workers.Count;
                }
            }
        }

        /// <summary>
        /// 手动加入工作循环（U4 保留）。intervalMs / priority 在 Add 时另传（V2 / V4），接口不变。
        /// 白名单与重名校验属输入校验，按 ponytail 不简化。
        /// </summary>
        public bool Add(IWorkerLoop worker, int intervalMs, ThreadPriority priority)
        {
            if (worker == null)
            {
                return false;
            }
            if (Array.IndexOf(AllowedNames, worker.Name) < 0)
            {
                return false;
            }
            lock (workersLock)
            {
                if (Find(worker.Name) != null)
                {
                    return false;
                }
                WorkerEntry entry = new WorkerEntry();
                entry.Worker = worker;
                entry.IntervalMs = intervalMs;
                entry.Priority = priority;
                workers.Add(entry);
            }
            return true;
        }

        /// <summary>设置指定工作循环线程的 OS 优先级（V1：DC 档位体现在优先级上，此处真正生效）</summary>
        public void SetPriority(string name, ThreadPriority value)
        {
            lock (workersLock)
            {
                WorkerEntry entry = Find(name);
                if (entry == null)
                {
                    return;
                }
                entry.Priority = value;
                if (entry.Thread != null && entry.Thread.IsAlive)
                {
                    entry.Thread.Priority = value;
                }
            }
        }

        /// <summary>统一启动全部工作线程；重复启动不生效</summary>
        public void Start()
        {
            if (running)
            {
                return;
            }
            running = true;
            lock (workersLock)
            {
                for (int i = 0; i < workers.Count; i++)
                {
                    WorkerEntry entry = workers[i];
                    entry.Running = true;
                    entry.Thread = new Thread(Loop);
                    entry.Thread.IsBackground = true;
                    entry.Thread.Name = "Framework." + entry.Worker.Name;
                    entry.Thread.Priority = entry.Priority;
                    entry.Thread.Start(entry);
                }
            }
        }

        /// <summary>
        /// 正常停止 / 退出时调用（T3：急停不调用本方法，急停只置联锁标志由流程层收尾）。
        /// 按 11.2 的 T1 note 逆序停止；逐条 Join 的等待上限由构造参数传入（V7）。
        /// </summary>
        public void Stop()
        {
            running = false;
            lock (workersLock)
            {
                for (int i = workers.Count - 1; i >= 0; i--)
                {
                    WorkerEntry entry = workers[i];
                    entry.Running = false;
                    if (entry.Thread != null)
                    {
                        entry.Thread.Join(stopTimeoutMs);
                        entry.Thread = null;
                    }
                }
            }
        }

        // 在 workersLock 内调用；按名字找已登记的工作循环
        private WorkerEntry Find(string name)
        {
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i].Worker.Name == name)
                {
                    return workers[i];
                }
            }
            return null;
        }

        // 每条线程自己的循环体：DoWork → 异常隔离 → 按自身间隔节流
        private void Loop(object state)
        {
            WorkerEntry entry = (WorkerEntry)state;
            while (entry.Running)
            {
                try
                {
                    entry.Worker.DoWork();
                }
                catch (Exception ex)
                {
                    // 单个循环异常只记录，不拖死其他工作线程；日志接入后改走统一告警
                    Console.WriteLine("Worker loop failed: " + entry.Worker.Name + " / " + ex.Message);
                }

                // 仅本线程按自身间隔节流；DoWork 内禁止阻塞等待（第 6 节）
                if (entry.Running && entry.IntervalMs > 0)
                {
                    Thread.Sleep(entry.IntervalMs);
                }
            }
        }
    }
}
