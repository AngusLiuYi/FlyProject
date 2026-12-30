using System;

namespace Framework.Blocks
{
    /// <summary>
    /// 时间类初版块。依据 v2.0 正式版第 6 节分类表「建议 Delay / WaitUntil 先进」与硬约束、图 13。
    /// DD6：记起始时刻 + 每扫描判定一次，绝不 Thread.Sleep / Application.DoEvents；
    /// 参数名与语义属工程推断（文档未给签名），数值由 Parameters 提供、不写死。
    /// </summary>
    public sealed class DelayBlock : FunctionBlockBase
    {
        private bool started;
        private DateTime start;

        public override string BlockId
        {
            get { return "Delay"; }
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
                // 不臆造默认延时：参数缺失 / 非法直接返回异常结果（B17 / B27 数值留白）
                return BlockResult.Fault("Milliseconds 未配置或非法");
            }
            if (!started)
            {
                started = true;
                start = context.Now;
            }
            if ((context.Now - start).TotalMilliseconds >= milliseconds)
            {
                return BlockResult.Done();
            }
            return BlockResult.Pending();
        }

        public override void Reset()
        {
            started = false;
            start = DateTime.MinValue;
        }
    }

    /// <summary>等待条件成立，可配超时；条件由 BlockContext.Condition 提供（纯逻辑块不碰硬件）。</summary>
    public sealed class WaitUntilBlock : FunctionBlockBase
    {
        private bool started;
        private DateTime start;

        public override string BlockId
        {
            get { return "WaitUntil"; }
        }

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
            if (!started)
            {
                started = true;
                start = context.Now;
            }
            if (context.Condition())
            {
                return BlockResult.Done();
            }
            int timeout = GetInt("TimeoutMilliseconds");
            // timeout <= 0 表示不设超时（不臆造默认超时值），只靠外部流程收尾
            if (timeout > 0 && (context.Now - start).TotalMilliseconds >= timeout)
            {
                return BlockResult.Timeout("WaitUntil 超时");
            }
            return BlockResult.Pending();
        }

        public override void Reset()
        {
            started = false;
            start = DateTime.MinValue;
        }
    }
}
