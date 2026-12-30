using Framework.Abstraction;

namespace Framework.Drivers
{
    /// <summary>
    /// 仿真通讯通道。依据 v2.0 第 8 节仿真行（VirtualComm）、第 7 节 ICommChannel 契约、
    /// 第 8 节通讯行「异步触发 + 取结果，不阻塞扫描线程」与第 14 节「框架层不定义报文」。
    /// EE7 工程推断：Send 缓存最近一帧、Receive 回显该帧；不编造任何协议、报文格式与超时值。
    /// 本类同时满足 IDevice（由基类提供 Open / Close / LastError / Heartbeat），
    /// IsConnected 复用基类 IsReady，不另存一份连接状态（ponytail）。
    /// </summary>
    public class VirtualComm : DriverBase, ICommChannel
    {
        private byte[] pending;
        private readonly object syncRoot = new object();

        public VirtualComm(ILogService log)
            : base("VirtualComm", log)
        {
        }

        /// <summary>仿真档标识（图 15 仿真钩子）</summary>
        public override bool IsSimulation { get { return true; } }

        /// <summary>连接状态复用基类就绪状态</summary>
        public bool IsConnected { get { return IsReady; } }

        protected override OperationResult OnOpen()
        {
            return OperationResult.Ok();
        }

        protected override OperationResult OnClose()
        {
            lock (syncRoot)
            {
                pending = null;
            }
            return OperationResult.Ok();
        }

        /// <summary>心跳：仿真只在未打开时报失败，不做真实探测</summary>
        public override OperationResult Heartbeat()
        {
            if (!IsReady)
            {
                return TranslateError("COMM", "通道未打开");
            }
            return OperationResult.Ok();
        }

        /// <summary>发送报文；只缓存与留痕，不解析内容</summary>
        public OperationResult Send(byte[] data)
        {
            if (!IsReady)
            {
                return TranslateError("COMM", "通道未打开");
            }
            LogFrame("TX", data);
            lock (syncRoot)
            {
                pending = data == null ? null : (byte[])data.Clone();
            }
            return OperationResult.Ok();
        }

        /// <summary>取结果：回显最近一帧，无帧时返回空数组；立即返回，不等待、不阻塞</summary>
        public OperationResult Receive(out byte[] data)
        {
            lock (syncRoot)
            {
                data = pending == null ? new byte[0] : (byte[])pending.Clone();
            }
            LogFrame("RX", data);
            return OperationResult.Ok();
        }
    }
}
