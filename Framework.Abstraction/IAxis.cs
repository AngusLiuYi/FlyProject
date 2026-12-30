namespace Framework.Abstraction
{
    /// <summary>
    /// 轴控接口。只定义功能语义，不出现任何厂商卡指令与裸地址。
    /// 依据 v2.0 正式版第 7 节接口契约表、11.1 节 A1 定稿、11.6 节 W1–W6 定稿。
    /// </summary>
    public interface IAxis
    {
        /// <summary>轴编号</summary>
        int AxisId { get; }

        /// <summary>使能</summary>
        OperationResult Enable();

        /// <summary>失能</summary>
        OperationResult Disable();

        /// <summary>回零</summary>
        OperationResult Home();

        /// <summary>点动，direction 为方向</summary>
        OperationResult Jog(int direction);

        /// <summary>定位到目标位置（对应契约表 MoveAbs）</summary>
        OperationResult MoveTo(double position);

        /// <summary>相对移动 distance（对应契约表 MoveRel，X1 补齐）</summary>
        OperationResult MoveRel(double distance);

        /// <summary>停止</summary>
        OperationResult Stop();

        /// <summary>设置运行速度</summary>
        OperationResult SetSpeed(double speed);

        /// <summary>读取当前位置（对应契约表 GetPos）</summary>
        double GetPosition();

        /// <summary>清除报警；流程层靠它判异常恢复</summary>
        OperationResult ResetAlarm();

        /// <summary>
        /// 写 SDO 逻辑项。itemName 为逻辑名，
        /// 到厂商裸地址与子索引的映射只在驱动层配置中完成（第 8 节）。
        /// </summary>
        OperationResult SetSdo(string itemName, int value);

        /// <summary>读 SDO 逻辑项，value 为读回值</summary>
        OperationResult GetSdo(string itemName, out int value);

        /// <summary>设置力矩限制</summary>
        OperationResult SetTorqueLimit(double limit);

        /// <summary>查询 402 状态机释义；rawCode 带回状态字原值便于排查，文案交 Localization。
        /// 契约表的 GetState 由本方法承担，不另造同义成员（ponytail）</summary>
        OperationResult GetDriveState(out DriveState state, out ushort rawCode);

        /// <summary>读取常用反馈三项；其余字段按需专门读取，不进周期刷新（A6 / T5）</summary>
        OperationResult GetFeedback(out AxisFeedback feedback);
    }
}
