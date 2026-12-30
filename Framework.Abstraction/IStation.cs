namespace Framework.Abstraction
{
    /// <summary>
    /// 工位流程契约。项目侧只需实现这些钩子，
    /// 何时执行、执行几步由框架 FlowManager 决定。
    /// X3 拍板：第 7 节契约表的 Run / Pause / Resume / Reset / EStop / CurrentState
    /// 与第 5 节 IFlow 的「流程层对外的唯一门面」重复，门面归 Framework.FlowEngine 落点，
    /// 本接口不复刻门面成员（ponytail：不造重复接口）。
    /// </summary>
    public interface IStation
    {
        /// <summary>工位编号</summary>
        string StationId { get; }

        /// <summary>初始化钩子</summary>
        void OnInit();

        /// <summary>单次扫描钩子</summary>
        void OnTick();

        /// <summary>复位钩子</summary>
        void OnReset();
    }
}
