namespace Framework.Abstraction
{
    /// <summary>
    /// 页面插件契约。框架标准页与项目私有 UserControl 都实现本接口。
    /// 依据 v2.0 正式版第 4.4 节契约表、4.5 节私有页步骤 2、图 7「三条契约：挂载、多语言、边界」。
    /// AA4：OnStateChanged 复用 Y5 五态枚举 RuntimeState，不新造文档无定义的 GlobalStateWord。
    /// 页面只经 IHostContext 访问框架服务（图 7 ③ 边界），禁止直接碰驱动 / 单例。
    /// </summary>
    public interface IPluginView
    {
        /// <summary>插件唯一标识，如 FW.P03.JogTeach / PRJ.MeasureView（4.3 表）</summary>
        string PluginId { get; }

        /// <summary>显示名的词条 Key，不写死中文标题，导航文字才能跟着切语言（4.3 表）</summary>
        string DisplayNameKey { get; }

        /// <summary>拿上下文、订阅框架事件、初始化控件</summary>
        void OnInit(IHostContext context);

        /// <summary>页面显示时由 Manager 调用</summary>
        void OnActivate();

        /// <summary>页面隐藏时由 Manager 调用</summary>
        void OnDeactivate();

        /// <summary>重刷本页面全部文本；BB7 定启动时 / 挂载时调用一次，不做运行时热切换；B44 ① 由项目自己打底</summary>
        void ApplyLanguage();

        /// <summary>接收汇总状态并刷新页面</summary>
        void OnStateChanged(RuntimeState state);

        /// <summary>退订事件、释放资源（4.4 表「退订失败要记日志，避免事件泄漏」）</summary>
        void Dispose();
    }
}
