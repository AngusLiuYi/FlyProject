using System;
using System.Collections.Generic;
using System.Globalization;

namespace Framework.Blocks
{
    /// <summary>
    /// 功能块薄基类。DD3：只为消除 7 个块重复的 BlockId / Parameters / Reset / IsStateless 样板，
    /// 不引入层级、不写「以后用得上」的抽象（ponytail）。
    /// 参数一律从 Parameters 读；缺失返回安全默认值或由调用方判非法，绝不写死业务数值（B17 / B27 留白）。
    /// </summary>
    public abstract class FunctionBlockBase : IFunctionBlock
    {
        private readonly Dictionary<string, string> parameters = new Dictionary<string, string>();

        public abstract string BlockId { get; }

        public IDictionary<string, string> Parameters
        {
            get { return parameters; }
        }

        public virtual bool IsStateless
        {
            get { return false; }
        }

        public abstract BlockResult Execute(BlockContext context);

        public virtual void Reset()
        {
        }

        /// <summary>参数是否已配置；用于纯函数块区分「缺失」与「配置为 0」</summary>
        protected bool Has(string name)
        {
            return !string.IsNullOrEmpty(name) && parameters.ContainsKey(name);
        }

        /// <summary>读整数参数；缺失或非法返回 0（安全默认，不臆造业务数值）</summary>
        protected int GetInt(string name)
        {
            string text = GetText(name);
            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return 0;
        }

        /// <summary>读浮点参数；缺失或非法返回 0</summary>
        protected double GetDouble(string name)
        {
            string text = GetText(name);
            double value;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return 0;
        }

        protected string GetText(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            string text;
            return parameters.TryGetValue(name, out text) ? (text ?? string.Empty) : string.Empty;
        }
    }
}
