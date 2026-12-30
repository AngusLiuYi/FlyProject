using System;
using System.Collections.Generic;

namespace Framework.Blocks
{
    /// <summary>
    /// 功能块统一契约。依据 v2.0 正式版第 6 节「统一契约 IFunctionBlock」、成员表与图 13。
    /// DD2：契约与本层数据载体全部放 Framework.Blocks，不上移 Abstraction。
    /// DD4：BlockContext / BlockResult 的具体成员文档未给签名，属工程推断，已在各处标明。
    /// ponytail: 契约、上下文、结果与枚举同文件，避免为几行数据载体新开文件。
    /// </summary>
    public interface IFunctionBlock
    {
        /// <summary>唯一标识（第 6 节 BlockId）</summary>
        string BlockId { get; }

        /// <summary>参数集合；延时、上下限、次数等从配置读，不写死在代码里（第 6 节 Parameters）</summary>
        IDictionary<string, string> Parameters { get; }

        /// <summary>每次扫描调用一次，返回未完成 / 完成 / 超时 / 异常；不阻塞</summary>
        BlockResult Execute(BlockContext context);

        /// <summary>有状态块清空内部状态；流程复位 / 重新进入工步时调用（第 6 节 Reset）</summary>
        void Reset();

        /// <summary>纯函数块为 true；延时、边沿、计数、去抖为 false（第 6 节 IsStateless）</summary>
        bool IsStateless { get; }
    }

    /// <summary>Execute 结果取值。依据第 6 节「未完成 / 完成 / 超时 / 异常」。</summary>
    public enum BlockOutcome
    {
        Pending,
        Done,
        Timeout,
        Fault
    }

    /// <summary>
    /// 执行结果。Value 用于承载纯函数块的判定 / 加工结果（DD4 工程推断，文档未给签名）。
    /// </summary>
    public sealed class BlockResult
    {
        public BlockOutcome Outcome { get; private set; }
        public string Message { get; private set; }
        public object Value { get; private set; }

        private BlockResult(BlockOutcome outcome, string message, object value)
        {
            Outcome = outcome;
            Message = message ?? string.Empty;
            Value = value;
        }

        public static BlockResult Pending()
        {
            return new BlockResult(BlockOutcome.Pending, null, null);
        }

        public static BlockResult Done()
        {
            return new BlockResult(BlockOutcome.Done, null, null);
        }

        /// <summary>纯函数块带输出；如公差判定 true = OK、false = NG</summary>
        public static BlockResult Done(object value)
        {
            return new BlockResult(BlockOutcome.Done, null, value);
        }

        public static BlockResult Timeout(string message)
        {
            return new BlockResult(BlockOutcome.Timeout, message, null);
        }

        public static BlockResult Fault(string message)
        {
            return new BlockResult(BlockOutcome.Fault, message, null);
        }
    }

    /// <summary>
    /// 每次扫描的上下文，由调用方（流程步）填入。
    /// DD4：Now / Condition / Value / Signal 四个成员属工程推断（第 6 节未给 BlockContext 签名）。
    /// Now 由调用方传入，单测时可给虚拟时钟值，满足第 6 节「有状态块可用虚拟时钟单测」。
    /// </summary>
    public sealed class BlockContext
    {
        /// <summary>本次扫描时刻</summary>
        public DateTime Now { get; set; }

        /// <summary>条件判定，供 WaitUntil / Retry 使用</summary>
        public Func<bool> Condition { get; set; }

        /// <summary>数值输入，供 Compare / Tolerance 使用</summary>
        public double Value { get; set; }

        /// <summary>开关量输入，供 Edge / Debounce 使用</summary>
        public bool Signal { get; set; }
    }
}
