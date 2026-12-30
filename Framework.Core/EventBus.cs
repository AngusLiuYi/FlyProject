using System;
using System.Collections.Generic;

namespace Framework.Core
{
    /// <summary>
    /// 事件总线：下层发事件，上层订阅。依据 v2.0 正式版第 10 节
    /// 「状态变更、报警、IO 变化、当前步、报文；页面退订要彻底」。
    /// 按主题名分发，data 为字符串载荷；不引入外部依赖（4.8 BCL）。
    /// IHostContext.StateChanged 是 X 轮已定型的插件契约，不在本类重复实现。
    /// </summary>
    public class EventBus
    {
        private readonly object syncRoot = new object();
        private readonly Dictionary<string, List<Action<string>>> handlers =
            new Dictionary<string, List<Action<string>>>();

        /// <summary>订阅某个主题</summary>
        public void Subscribe(string topic, Action<string> handler)
        {
            if (string.IsNullOrEmpty(topic) || handler == null)
            {
                return;
            }
            lock (syncRoot)
            {
                List<Action<string>> list;
                if (!handlers.TryGetValue(topic, out list))
                {
                    list = new List<Action<string>>();
                    handlers[topic] = list;
                }
                if (!list.Contains(handler))
                {
                    list.Add(handler);
                }
            }
        }

        /// <summary>退订某个主题；页面关闭时必须调用，避免订阅残留（第 10 节）</summary>
        public void Unsubscribe(string topic, Action<string> handler)
        {
            if (string.IsNullOrEmpty(topic) || handler == null)
            {
                return;
            }
            lock (syncRoot)
            {
                List<Action<string>> list;
                if (handlers.TryGetValue(topic, out list))
                {
                    list.Remove(handler);
                    if (list.Count == 0)
                    {
                        handlers.Remove(topic);
                    }
                }
            }
        }

        /// <summary>
        /// 发布事件。发布前复制订阅者快照，避免回调里再次订阅导致集合修改异常；
        /// 不吞异常，由发布方线程（ThreadManager 的 try/catch）做异常隔离。
        /// </summary>
        public void Publish(string topic, string data)
        {
            if (string.IsNullOrEmpty(topic))
            {
                return;
            }
            Action<string>[] snapshot;
            lock (syncRoot)
            {
                List<Action<string>> list;
                if (!handlers.TryGetValue(topic, out list))
                {
                    return;
                }
                snapshot = list.ToArray();
            }
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i](data);
            }
        }
    }
}
