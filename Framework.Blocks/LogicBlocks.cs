using System;

namespace Framework.Blocks
{
    /// <summary>
    /// 逻辑类初版块。依据 v2.0 正式版第 6 节分类表「建议比较 / 边沿 / 去抖先进」与硬约束。
    /// DD6：有状态块记起始时刻 + 每扫描判定一次，绝不 Thread.Sleep；
    /// 参数名（Mode / Lower / Upper / Milliseconds）属工程推断，数值由 Parameters 提供、不写死。
    /// </summary>
    public sealed class CompareBlock : FunctionBlockBase
    {
        public override string BlockId
        {
            get { return "Compare"; }
        }

        /// <summary>纯函数：比较与范围判定无状态（第 6 节 IsStateless）</summary>
        public override bool IsStateless
        {
            get { return true; }
        }

        public override BlockResult Execute(BlockContext context)
        {
            if (context == null)
            {
                return BlockResult.Fault("BlockContext 未提供");
            }
            string mode = GetText("Mode");
            double lower = GetDouble("Lower");
            double upper = GetDouble("Upper");
            bool result;
            switch (mode)
            {
                case "Greater":
                    result = context.Value > lower;
                    break;
                case "Less":
                    result = context.Value < upper;
                    break;
                case "InRange":
                    result = context.Value >= lower && context.Value <= upper;
                    break;
                default:
                    return BlockResult.Fault("Mode 未配置或非法（Greater / Less / InRange）");
            }
            return BlockResult.Done(result);
        }
    }

    /// <summary>上升沿 / 下降沿检测；输出 true 表示本扫描检测到边沿。</summary>
    public sealed class EdgeBlock : FunctionBlockBase
    {
        private bool hasLast;
        private bool last;

        public override string BlockId
        {
            get { return "Edge"; }
        }

        public override BlockResult Execute(BlockContext context)
        {
            if (context == null)
            {
                return BlockResult.Fault("BlockContext 未提供");
            }
            string mode = GetText("Mode");
            if (mode != "Rising" && mode != "Falling")
            {
                return BlockResult.Fault("Mode 未配置或非法（Rising / Falling）");
            }
            bool current = context.Signal;
            bool edge = hasLast && (mode == "Rising" ? (current && !last) : (!current && last));
            last = current;
            hasLast = true;
            return BlockResult.Done(edge);
        }

        public override void Reset()
        {
            hasLast = false;
            last = false;
        }
    }

    /// <summary>信号去抖：信号稳定超过 Milliseconds 才更新输出；输出为稳定后的信号值。</summary>
    public sealed class DebounceBlock : FunctionBlockBase
    {
        private bool hasCandidate;
        private bool candidate;
        private DateTime candidateSince;
        private bool output;

        public override string BlockId
        {
            get { return "Debounce"; }
        }

        public override BlockResult Execute(BlockContext context)
        {
            if (context == null)
            {
                return BlockResult.Fault("BlockContext 未提供");
            }
            int milliseconds = GetInt("Milliseconds");
            if (milliseconds <= 0)
            {
                return BlockResult.Fault("Milliseconds 未配置或非法");
            }
            if (!hasCandidate || context.Signal != candidate)
            {
                hasCandidate = true;
                candidate = context.Signal;
                candidateSince = context.Now;
            }
            else if ((context.Now - candidateSince).TotalMilliseconds >= milliseconds)
            {
                output = candidate;
            }
            return BlockResult.Done(output);
        }

        public override void Reset()
        {
            hasCandidate = false;
            candidate = false;
            candidateSince = DateTime.MinValue;
            output = false;
        }
    }
}
