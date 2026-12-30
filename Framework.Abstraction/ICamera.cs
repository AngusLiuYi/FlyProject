namespace Framework.Abstraction
{
    /// <summary>
    /// 视觉相机。多为 TCP/IP，异步取结果，不要阻塞扫描线程。
    /// 依据 v2.0 正式版第 7 节接口契约表。
    /// </summary>
    public interface ICamera
    {
        /// <summary>触发拍照</summary>
        OperationResult Trigger();

        /// <summary>取回结果</summary>
        OperationResult GetResult(out string result);

        /// <summary>设置参数</summary>
        OperationResult SetParam(string name, string value);

        /// <summary>是否就绪</summary>
        bool IsReady { get; }
    }
}
