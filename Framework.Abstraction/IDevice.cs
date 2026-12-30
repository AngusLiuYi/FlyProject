namespace Framework.Abstraction
{
    /// <summary>
    /// 所有驱动基类共有，供组合根统一初始化与健康检查。
    /// 依据 v2.0 正式版第 7 节接口契约表。
    /// </summary>
    public interface IDevice
    {
        /// <summary>设备名称</summary>
        string Name { get; }

        /// <summary>打开设备</summary>
        OperationResult Open();

        /// <summary>关闭设备</summary>
        OperationResult Close();

        /// <summary>是否就绪</summary>
        bool IsReady { get; }

        /// <summary>最近一次错误说明</summary>
        string LastError { get; }
    }
}
