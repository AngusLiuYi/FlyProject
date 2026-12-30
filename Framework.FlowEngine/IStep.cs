namespace Framework.FlowEngine
{
    /// <summary>
    /// 工步执行结果。依据 v2.0 正式版 5.1 节契约表：
    /// Done / Waiting / Retry / Abort；Waiting 表示等条件，下一轮扫描再判，不占线程。
    /// CC4：枚举与 IStep 同文件，沿用 AxisConfig/AxisDriveType、PluginManifest/MountTarget 既有风格。
    /// </summary>
    public enum StepResult
    {
        /// <summary>本步完成，推进下一步</summary>
        Done,
        /// <summary>等条件，下一轮扫描再判</summary>
        Waiting,
        /// <summary>本步重来一次</summary>
        Retry,
        /// <summary>中止并进入异常态</summary>
        Abort
    }

    /// <summary>
    /// 单个工步契约。依据 v2.0 正式版 5.1 节契约表与 5.6 节「项目要写的」：
    /// 项目侧只写这一步做什么、什么条件算完成；何时调用、一轮推几步、超时怎么处理由框架负责。
    /// 工程推断：5.1 表只给成员名、未给参数与返回类型；Execute 取 IStepContext 入参、
    /// StepResult 返回、Timeout 取 int。
    /// CC4：Timeout 的单位与一切具体数值属 B17 / B27 留白，本轮不臆造，框架也不读取该值。
    /// </summary>
    public interface IStep
    {
        /// <summary>步号</summary>
        int StepNo { get; }

        /// <summary>步名</summary>
        string Name { get; }

        /// <summary>超时设定；单位与取值留白（B17 / B27）</summary>
        int Timeout { get; }

        /// <summary>进入本步，一次</summary>
        void Enter();

        /// <summary>每次扫描调用一次，必须非阻塞，不占线程</summary>
        StepResult Execute(IStepContext context);

        /// <summary>退出本步</summary>
        void Exit();

        /// <summary>本步异常时调用</summary>
        void OnFault();
    }
}
