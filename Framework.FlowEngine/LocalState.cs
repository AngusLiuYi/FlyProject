using System.Collections.Generic;
using Framework.Abstraction;

namespace Framework.FlowEngine
{
    /// <summary>
    /// 本工位局部状态。依据 v2.0 正式版 5.2 表 LocalState 行
    /// 「本工位状态字、当前步号、循环计数、本工位过程数据」与 5.4 节「流程内状态」。
    /// 框架结构，项目读写；每个 StationFlow 独立一份，不共享（图 10）。
    /// ponytail: 过程数据用字典 + 字符串值，不建专门的过程数据模型。
    /// </summary>
    public class LocalState
    {
        private readonly Dictionary<string, string> data = new Dictionary<string, string>();

        /// <summary>本工位状态字</summary>
        public RuntimeState State { get; set; }

        /// <summary>当前步号</summary>
        public int CurrentStep { get; set; }

        /// <summary>循环计数，工步 Retry 时递增</summary>
        public int LoopCount { get; set; }

        /// <summary>写一项本工位过程数据</summary>
        public void SetData(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            data[key] = value ?? string.Empty;
        }

        /// <summary>读一项本工位过程数据；不存在返回空字符串</summary>
        public string GetData(string key)
        {
            string value;
            if (key != null && data.TryGetValue(key, out value))
            {
                return value;
            }
            return string.Empty;
        }

        /// <summary>清空，复位流程调用（5.3 表「清各流程 LocalState」）</summary>
        public void Clear()
        {
            State = RuntimeState.Idle;
            CurrentStep = 0;
            LoopCount = 0;
            data.Clear();
        }
    }
}
