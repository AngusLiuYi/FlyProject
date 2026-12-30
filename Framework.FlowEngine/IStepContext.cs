using System.Threading;
using Framework.Abstraction;

namespace Framework.FlowEngine
{
    /// <summary>
    /// 工步上下文：工步能碰到的全部东西，由框架注入，不自己 new。
    /// 依据 v2.0 正式版 5.1 节契约表（Devices / Recipe / ProductContext / Logger / Alarm / CancelToken）。
    /// 工程推断（CC4）：5.1 表只给成员名、不给类型与形态，此处取 4.8 BCL 常规最小形态：
    /// - Devices 取 IHostContext（插件与页面访问框架的唯一通道）；
    /// - Logger 取 ILogService，Alarm 作转发 ILogService.Alarm 的动作（不新开报警类型，ponytail:）；
    /// - ProductContext 取本层 MaterialContext；
    /// - CancelToken 取 stdlib 的 System.Threading.CancellationToken；
    /// - Recipe 结构未定（B7 版本号 + 校验），用 object 占位，实现方按项目需要自行转换。
    /// 以上形态若与后续 Fly 拍板的细节不符，可在框架彻底实现后按节奏替换本接口。
    /// </summary>
    public interface IStepContext
    {
        /// <summary>设备与框架服务的唯一通道</summary>
        IHostContext Devices { get; }

        /// <summary>型号配方；结构未定，object 占位</summary>
        object Recipe { get; }

        /// <summary>当前物料上下文</summary>
        MaterialContext ProductContext { get; }

        /// <summary>日志与操作留痕</summary>
        ILogService Logger { get; }

        /// <summary>报一个报警；code 为报警码，文案由报警字典管理</summary>
        void Alarm(string code, string text);

        /// <summary>取消令牌；本轮未提供取消源，返回未取消的令牌</summary>
        CancellationToken CancelToken { get; }
    }
}
