namespace Framework.Core
{
    /// <summary>
    /// 工作循环接口（U4）。由 ThreadManager 为其分配一条独立 Thread（V1 形态 B）并周期性调用；
    /// 由组合根 / 配置手动加入队列（T4 / V6）；接口只描述"被调用"，不持有线程、不带周期与优先级（V2）。
    /// DoWork 必须非阻塞、尽快返回，禁止线程睡眠与死等（v2.0 正式版第 6 节）。
    /// </summary>
    public interface IWorkerLoop
    {
        /// <summary>循环名称，用于日志与队列识别</summary>
        string Name { get; }

        /// <summary>所属工作线程每一轮调用一次</summary>
        void DoWork();
    }
}
