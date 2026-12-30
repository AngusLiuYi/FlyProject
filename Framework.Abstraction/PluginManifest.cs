namespace Framework.Abstraction
{
    /// <summary>挂载目标（4.6 表 MountTarget：Tab 独立页 / Slot 注入）；B43 已定 ③ 两者都支持</summary>
    public enum MountTarget
    {
        /// <summary>独立 Tab 页，与 P02–P14 并列</summary>
        Tab,
        /// <summary>注入标准页命名插槽</summary>
        Slot
    }

    /// <summary>
    /// 插件清单条目：勾选哪些标准页、私有页挂哪里（3.2「PluginManifest.*」、4.3 字段表、4.6 挂载字段表）。
    /// AA1：B43 取 ③，MountTarget / SlotId / TargetPluginId 按 4.6 表落地；
    /// 4.6 表「是否允许私有页指定最小尺寸」一并定为允许，MinWidth / MinHeight 为 0 表示不指定，不臆造数值。
    /// ponytail: 纯数据类，只登记字段；本阶段不实现解析 / 校验 / 反射装配（归后续 PluginManager，Q3）。
    /// </summary>
    public class PluginManifest
    {
        /// <summary>插件唯一标识</summary>
        public string PluginId { get; set; }

        /// <summary>来源：框架 / 项目，决定去哪个程序集找实现（4.3 表）</summary>
        public string Source { get; set; }

        /// <summary>是否启用（清单勾选的实际开关）</summary>
        public bool Enabled { get; set; }

        /// <summary>导航顺序；数值由项目定，本稿不给（4.3 表）</summary>
        public int Order { get; set; }

        /// <summary>停靠区：主区 / 侧栏 / 弹窗 / 常驻条（4.3 表）</summary>
        public string DockRegion { get; set; }

        /// <summary>显示名的词条 Key</summary>
        public string DisplayNameKey { get; set; }

        /// <summary>页面私有参数（4.3 表，如默认显示哪几个轴）</summary>
        public string Params { get; set; }

        /// <summary>所需角色；沿用 B12 三级权限（4.3 表 RequiredRole），复用 UserRole</summary>
        public UserRole RequiredRole { get; set; }

        /// <summary>是否可见（4.3 表 RequiredRole / Visible）</summary>
        public bool Visible { get; set; }

        /// <summary>插件版本，用于与框架版本做兼容性校验（B36）</summary>
        public string Version { get; set; }

        /// <summary>是否启动默认页，只能有一个（4.3 表）</summary>
        public bool DefaultPage { get; set; }

        /// <summary>挂载目标：Tab 独立页 / Slot 注入（4.6 表、B43 ③）</summary>
        public MountTarget MountTarget { get; set; }

        /// <summary>MountTarget = Slot 时填目标插槽名，如 P02_MainContent（4.6 表）</summary>
        public string SlotId { get; set; }

        /// <summary>目标标准页的 PluginId，用于校验 Slot 是否存在（4.6 表）</summary>
        public string TargetPluginId { get; set; }

        /// <summary>私有页最小宽度；0 表示不指定（AA1 拍 4.6 表尺寸自适应）</summary>
        public int MinWidth { get; set; }

        /// <summary>私有页最小高度；0 表示不指定（AA1 拍 4.6 表尺寸自适应）</summary>
        public int MinHeight { get; set; }
    }
}
