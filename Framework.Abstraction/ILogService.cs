namespace Framework.Abstraction
{
    /// <summary>
    /// 日志与报警：分级运行日志、报警与操作留痕。
    /// 依据 v2.0 正式版第 10 节「日志与报警」、B14（按天滚动、保留周期可配）、
    /// B12（强制 IO、改点位、复位、补传全部记人记时）。
    /// ponytail: 保留周期可配但不臆造数值，本轮不做自动清理；不自带落盘线程（线程归 ThreadManager）。
    /// </summary>
    public interface ILogService
    {
        /// <summary>运行日志</summary>
        void Info(string source, string text);

        /// <summary>警告日志</summary>
        void Warn(string source, string text);

        /// <summary>错误日志</summary>
        void Error(string source, string text);

        /// <summary>报警；code 为报警码，文案与处理指引由报警字典管理（第 10 节）</summary>
        void Alarm(string code, string text);

        /// <summary>操作留痕：记人记时（B12）</summary>
        void Operation(string user, string text);
    }
}
