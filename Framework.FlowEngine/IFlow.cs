namespace Framework.FlowEngine
{
    /// <summary>
    /// 流程层对外的唯一门面。依据 v2.0 正式版 5.1 节契约表与 11.7 节 X3
    /// （第 7 节契约表的 Run / Pause / … 与本接口重复，抽象层不复刻门面，门面归本层落点）。
    /// CC3：由 FlowManager 实现（5.2 表「唯一调度者」）。
    /// 工程推断：5.1 表只给成员名、未给 Load 的参数类型与 CurrentStep 是属性还是方法；
    /// 此处 Load 用 object 占位、CurrentStep 取 int 属性，均在签名上取最小可读形态。
    /// </summary>
    public interface IFlow
    {
        /// <summary>载入流程定义；definition 的具体格式未定（B7 版本号 + 校验），本轮不解析</summary>
        void Load(object definition);

        /// <summary>启动</summary>
        void Run();

        /// <summary>暂停</summary>
        void Pause();

        /// <summary>恢复</summary>
        void Resume();

        /// <summary>复位</summary>
        void Reset();

        /// <summary>急停</summary>
        void EStop();

        /// <summary>当前步号</summary>
        int CurrentStep { get; }
    }
}
