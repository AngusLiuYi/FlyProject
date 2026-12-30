namespace Framework.Abstraction
{
    /// <summary>
    /// 轴配置。A2 定：单个类含全部字段，不拆通用 / 卡专属两层。
    /// A4 定：按项目配置在构造时一次性写入、之后只读。
    /// U3 定字段类型、T6 定 Position 语义、W5 定 Ratio 用 double 与字段形状。
    /// X2 定落点：从 Device.Template/Config 上移本层，使 Framework.Drivers 适配器
    /// 构造注入时类型可见（第 2 节依赖表允许驱动层引用抽象层）；字段与构造签名不变。
    /// 本类不调用任何厂商 SDK；卡指令下发在「驱动逐卡降级」阶段由适配器完成（W6）。
    /// </summary>
    public class AxisConfig
    {
        /// <summary>轴名称</summary>
        public string Name { get; private set; }

        /// <summary>轴安装位置标识（T6：描述性字段，不是数值位置 / 初值）</summary>
        public string Position { get; private set; }

        /// <summary>减速比 Pluse / Unit；量纲与单位不能确定</summary>
        public double Ratio { get; private set; }

        /// <summary>驱动器类型</summary>
        public AxisDriveType DriveType { get; private set; }

        /// <summary>卡号</summary>
        public int CardId { get; private set; }

        /// <summary>从站号</summary>
        public int SlaveId { get; private set; }

        /// <summary>轴号</summary>
        public int AxisId { get; private set; }

        /// <summary>构造时一次写入全部字段，之后只读</summary>
        public AxisConfig(string name, string position, double ratio,
                          AxisDriveType driveType, int cardId, int slaveId, int axisId)
        {
            Name = name;
            Position = position;
            Ratio = ratio;
            DriveType = driveType;
            CardId = cardId;
            SlaveId = slaveId;
            AxisId = axisId;
        }
    }

    /// <summary>
    /// 驱动器类型。只放通用类别占位值，不臆造厂商型号（W5）；
    /// 具体型号按项目配置扩展，此处不做「以后用得上」的枚举项。
    /// </summary>
    public enum AxisDriveType
    {
        /// <summary>未指定</summary>
        Unknown = 0,
        /// <summary>CiA402 类驱动器</summary>
        CiA402,
        /// <summary>脉冲方向类驱动器</summary>
        PulseDirection
    }
}
