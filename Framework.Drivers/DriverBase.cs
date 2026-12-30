using Framework.Abstraction;

namespace Framework.Drivers
{
    /// <summary>
    /// 驱动统一基类。依据 v2.0 正式版图 15「统一基类：连接 / 断开 / 心跳 / 报文日志钩子 /
    /// 仿真钩子 / 错误码映射」与第 7 节 IDevice 契约表。
    /// EE4：本类只承载公共生命周期与钩子，不调用任何厂商 SDK；
    /// 厂商错误码由具体适配器翻译成 OperationResult 后返回上层，绝不原样外泄（第 2 节职责表）。
    /// 本轮无真实错误码表，TranslateError 只提供翻译出口，不臆造厂商码与含义。
    /// </summary>
    public abstract class DriverBase : IDevice
    {
        private readonly ILogService log;
        private bool isReady;
        private string lastError;

        /// <summary>name 为设备名称；log 为日志与报警服务，可为 null</summary>
        protected DriverBase(string name, ILogService log)
        {
            Name = name;
            this.log = log;
            lastError = string.Empty;
        }

        /// <summary>设备名称</summary>
        public string Name { get; private set; }

        /// <summary>是否就绪</summary>
        public bool IsReady { get { return isReady; } }

        /// <summary>最近一次错误说明</summary>
        public string LastError { get { return lastError; } }

        /// <summary>仿真钩子：仿真适配器重写为 true（图 15 / B13）</summary>
        public virtual bool IsSimulation { get { return false; } }

        /// <summary>打开设备；子类只实现 OnOpen，就绪状态由基类统一维护</summary>
        public OperationResult Open()
        {
            OperationResult result = OnOpen();
            isReady = result.IsOk;
            return result;
        }

        /// <summary>关闭设备</summary>
        public OperationResult Close()
        {
            OperationResult result = OnClose();
            isReady = false;
            return result;
        }

        /// <summary>心跳检测钩子，默认成功；具体适配器按硬件重写</summary>
        public virtual OperationResult Heartbeat()
        {
            return OperationResult.Ok();
        }

        /// <summary>子类实现打开动作</summary>
        protected abstract OperationResult OnOpen();

        /// <summary>子类实现关闭动作</summary>
        protected abstract OperationResult OnClose();

        /// <summary>
        /// 错误码映射出口：记录最近错误、写错误日志、返回失败结果。
        /// code 由具体适配器解释成可读文案后传入；本层不再向上抛裸错误码。
        /// </summary>
        protected OperationResult TranslateError(string code, string text)
        {
            lastError = string.IsNullOrEmpty(text) ? code : text;
            if (log != null)
            {
                log.Error(Name, "驱动错误 " + code + "：" + text);
            }
            return OperationResult.Fail(lastError);
        }

        /// <summary>报文日志钩子：喂通讯监控页（第 8 节 / 图 15）；只记方向与长度，不解析协议内容</summary>
        protected void LogFrame(string direction, byte[] data)
        {
            if (log != null)
            {
                log.Info(Name, direction + " len=" + (data == null ? 0 : data.Length));
            }
        }

        /// <summary>子类清除错误说明</summary>
        protected void ClearError()
        {
            lastError = string.Empty;
        }

        /// <summary>日志服务，供子类记录操作留痕</summary>
        protected ILogService Log { get { return log; } }
    }
}
