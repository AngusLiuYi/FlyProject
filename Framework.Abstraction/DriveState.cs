namespace Framework.Abstraction
{
    /// <summary>
    /// 402 状态机释义。W3 定稿：返回枚举，文案交 Localization，IAxis 不带 language 参数。
    /// 取值依据 CiA402 通用状态字（通用工程常识）；与本项目驱动器状态字是否完全吻合
    /// 不能确定，映射以驱动器手册为准，Unknown 用于未识别状态。
    /// </summary>
    public enum DriveState
    {
        /// <summary>未知 / 未映射</summary>
        Unknown = 0,
        /// <summary>未准备好接通</summary>
        NotReadyToSwitchOn,
        /// <summary>禁止接通</summary>
        SwitchOnDisabled,
        /// <summary>准备好接通</summary>
        ReadyToSwitchOn,
        /// <summary>已接通</summary>
        SwitchedOn,
        /// <summary>运行使能</summary>
        OperationEnabled,
        /// <summary>快速停机生效</summary>
        QuickStopActive,
        /// <summary>故障反应中</summary>
        FaultReactionActive,
        /// <summary>故障</summary>
        Fault
    }
}
