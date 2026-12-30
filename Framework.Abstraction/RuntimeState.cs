namespace Framework.Abstraction
{
    /// <summary>
    /// 设备状态字取值。依据 v2.0 正式版第 5 节图 9 / 5.1 表、7 节多语言词条表
    /// （空闲 / 自动 / 暂停 / 异常 / 复位中）与 5.2 表 StateMachine 五态。
    /// Y5：本层只定义取值与存储，状态机主循环与转换条件归 Framework.FlowEngine（3.2 / 5.2）。
    /// 图 9 的 Manual 为调试页旁路、不进主链，故不放进状态字。
    /// AA7：由 Framework.Core 上移本层、命名空间同步修改，五个取值不变。
    /// 原因是 IPluginView.OnStateChanged 在本层引用该枚举，留在 Core 会形成 Abstraction → Core 循环引用。
    /// </summary>
    public enum RuntimeState
    {
        /// <summary>空闲</summary>
        Idle = 0,
        /// <summary>自动运行</summary>
        Auto,
        /// <summary>暂停</summary>
        Pause,
        /// <summary>异常</summary>
        Fault,
        /// <summary>复位中</summary>
        Resetting
    }
}
