using System;

namespace Framework.Blocks
{
    /// <summary>
    /// 流程辅助类初版块。依据 v2.0 正式版第 6 节分类表「建议重试 / 公差先进」与硬约束。
    /// DD6：有状态块记起始时刻 + 每扫描判定一次，绝不 Thread.Sleep；
    /// 参数名（MaxCount / IntervalMilliseconds / Lower / Upper）属工程推断，数值由 Parameters 提供、不写死。
    /// </summary>
    public sealed class RetryBlock : FunctionBlockBase
    {
        private int count;
        private bool hasLastTry;
        private DateTime lastTry;

        public override string BlockId
        {
            get { return "Retry"; }
        }

        /// <summary>纯逻辑：块只做「次数 + 间隔」计数，条件满足判定由 Condition 提供，不执行设备动作。</summary>
        public override BlockResult Execute(BlockContext context)
        {
            if (context == null)
            {
                return BlockResult.Fault("BlockContext 未提供");
            }
            if (context.Condition == null)
            {
                return BlockResult.Fault("Condition 未提供");
            }
            int maxCount = GetInt("MaxCount");
            if (maxCount <= 0)
            {
                return BlockResult.Fault("MaxCount 未配置或非法");
            }
            if (context.Condition())
            {
                return BlockResult.Done();
            }
            int interval = GetInt("IntervalMilliseconds");
            if (hasLastTry && interval > 0 && (context.Now - lastTry).TotalMilliseconds < interval)
            {
                return BlockResult.Pending();
            }
            count++;
            lastTry = context.Now;
            hasLastTry = true;
            if (count >= maxCount)
            {
                return BlockResult.Fault("重试次数耗尽");
            }
            return BlockResult.Pending();
        }

        public override void Reset()
        {
            count = 0;
            hasLastTry = false;
            lastTry = DateTime.MinValue;
        }
    }

    /// <summary>公差判定（上下限 / OK-NG）；输出 true = OK、false = NG。</summary>
    public sealed class ToleranceBlock : FunctionBlockBase
    {
        public override string BlockId
        {
            get { return "Tolerance"; }
        }

        /// <summary>纯函数：上下限判定无状态</summary>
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
            if (!Has("Lower") || !Has("Upper"))
            {
                return BlockResult.Fault("Lower / Upper 未配置");
            }
            double lower = GetDouble("Lower");
            double upper = GetDouble("Upper");
            if (upper < lower)
            {
                return BlockResult.Fault("上下限非法");
            }
            bool ok = context.Value >= lower && context.Value <= upper;
            return BlockResult.Done(ok);
        }
    }
}
