using System;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// 组合根：启动时一次性建立并注册所有对象，其他线程经 IHostContext 取用。
    /// 对应 v2.0 正式版第 7 节「组合根 + 单例生命周期」的折中方案：
    /// 只在启动一处集中 new，注册进对象表（Y4 落地三类单例）。
    /// 启动五阶段与初始化失败挂仿真依赖驱动实现，按 Q3 放最后。
    /// </summary>
    public class CompositionRoot : IHostContext
    {
        private readonly ObjectRegistry registry;
        private static CompositionRoot current;
        private static readonly object currentLock = new object();

        private CompositionRoot()
        {
            registry = new ObjectRegistry();
            // 单例对象只在启动一处创建（第 7 节）；运行期按接口 / 类型从对象表取
            // Z 轮约定：有接口的服务按接口类型注册（X4「按接口从容器取」），
            // 无接口的骨架按具体类型注册；两者都能用 Get(Type) 取。
            registry.Register(typeof(EventBus), new EventBus());
            registry.Register(typeof(CommandQueue), new CommandQueue());
            registry.Register(typeof(RuntimeData), new RuntimeData());
            registry.Register(typeof(IConfigStore), new ConfigStore());
            ILogService logService = new LogService();
            registry.Register(typeof(ILogService), logService);
            registry.Register(typeof(IAuthService), new AuthService(logService));
            registry.Register(typeof(ITraceStore), new TraceStore());
        }

        /// <summary>全局唯一的组合根实例</summary>
        public static CompositionRoot Current
        {
            get
            {
                lock (currentLock)
                {
                    if (current == null)
                    {
                        current = new CompositionRoot();
                    }
                    return current;
                }
            }
        }

        /// <summary>登记对象，按接口类型索引</summary>
        public void Register(Type type, object instance)
        {
            registry.Register(type, instance);
        }

        /// <summary>按接口类型取对象</summary>
        public object Get(Type type)
        {
            return registry.Get(type);
        }

        /// <summary>
        /// 投递命令到串行命令队列，由流程层按序取出并校验后执行（Y4）。
        /// 队列不自带消费线程，线程归 ThreadManager（11.5 V6）。
        /// </summary>
        public void Send(string command)
        {
            CommandQueue queue = registry.Get(typeof(CommandQueue)) as CommandQueue;
            if (queue != null)
            {
                queue.Enqueue(command);
            }
        }

        /// <summary>状态变化通知，供界面订阅</summary>
        public event Action<string> StateChanged;

        /// <summary>触发状态变化</summary>
        protected void RaiseStateChanged(string state)
        {
            Action<string> handler = StateChanged;
            if (handler != null)
            {
                handler(state);
            }
        }
    }
}
