using System;

namespace Framework.Abstraction
{
    /// <summary>
    /// 宿主上下文：插件与页面访问框架的唯一通道。
    /// 禁止直接创建驱动、读卡或访问全局单例。
    /// </summary>
    public interface IHostContext
    {
        /// <summary>按类型取已注册对象</summary>
        object Get(Type type);

        /// <summary>投递命令，由流程层校验后执行</summary>
        void Send(string command);

        /// <summary>状态变化通知</summary>
        event Action<string> StateChanged;
    }
}
