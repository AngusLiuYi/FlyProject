namespace Framework.Abstraction
{
    /// <summary>
    /// 轴常用反馈三项。A6 / T5 / U6 定稿：位置、速度、力矩。
    /// 其余字段按需专门读取，不进周期刷新（第 10 节快照只写自己那块）。
    /// 单位与换算不能确定，由驱动层按手册处理。
    /// </summary>
    public struct AxisFeedback
    {
        /// <summary>位置</summary>
        public double Position { get; set; }

        /// <summary>速度</summary>
        public double Velocity { get; set; }

        /// <summary>力矩（U6 定 double）</summary>
        public double Torque { get; set; }
    }
}
