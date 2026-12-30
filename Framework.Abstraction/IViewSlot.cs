namespace Framework.Abstraction
{
    /// <summary>
    /// 命名插槽契约。依据 v2.0 正式版第 4.6 节成员表、图 7、4.5 节读法 ②「要加 IViewSlot 契约」；B43 已定 ③。
    /// 约束（写进注释，不新增成员，ponytail）：一槽一控件，重复登记在启动校验阶段报错；
    /// 状态条 / 报警横幅不开放；容器尺寸变化时私有控件跟随，尺寸下限由 PluginManifest.MinWidth / MinHeight 给出。
    /// </summary>
    public interface IViewSlot
    {
        /// <summary>命名插槽标识，如 P02_MainContent；框架标准页声明自己开放哪些 Slot</summary>
        string SlotId { get; }

        /// <summary>
        /// 宿主提供的容器控件（4.6 表写 Panel 等）。
        /// ponytail: 用 object 传递、UI 层自行转换为 System.Windows.Forms.Control，
        /// 避免最底层的 Framework.Abstraction 引用 WinForms（AA3）。
        /// </summary>
        object Container { get; }
    }
}
