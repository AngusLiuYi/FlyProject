namespace Framework.Abstraction
{
    /// <summary>
    /// 通讯通道统一形状。TCP / 串口 / Modbus 通道共用，报文钩子喂通讯监控页。
    /// 依据 v2.0 正式版第 7 节接口契约表；不继承 IDevice，避免 Open / Close 签名冲突。
    /// </summary>
    public interface ICommChannel
    {
        /// <summary>打开通道</summary>
        OperationResult Open();

        /// <summary>关闭通道</summary>
        OperationResult Close();

        /// <summary>发送报文</summary>
        OperationResult Send(byte[] data);

        /// <summary>接收报文</summary>
        OperationResult Receive(out byte[] data);

        /// <summary>连接状态</summary>
        bool IsConnected { get; }

        /// <summary>心跳检测</summary>
        OperationResult Heartbeat();

        /// <summary>最近一次错误说明</summary>
        string LastError { get; }
    }
}
