using System.Collections.Generic;

namespace Framework.Core
{
    /// <summary>
    /// 命令队列：串行消费。依据 v2.0 正式版第 10 节「命令队列串行消费」
    /// 与第 9 节「Start 转命令队列，就绪检查通过才进 Auto」。
    /// Y4：只做入队 / 出队，不自带消费线程——线程归 ThreadManager（11.5 V6），
    /// 消费、校验与状态推进由流程层落点执行。
    /// </summary>
    public class CommandQueue
    {
        private readonly object syncRoot = new object();
        private readonly Queue<string> items = new Queue<string>();

        /// <summary>投递命令</summary>
        public void Enqueue(string command)
        {
            if (string.IsNullOrEmpty(command))
            {
                return;
            }
            lock (syncRoot)
            {
                items.Enqueue(command);
            }
        }

        /// <summary>按序取出一条命令；队列空时返回 false</summary>
        public bool TryDequeue(out string command)
        {
            lock (syncRoot)
            {
                if (items.Count == 0)
                {
                    command = string.Empty;
                    return false;
                }
                command = items.Dequeue();
                return true;
            }
        }

        /// <summary>待消费命令数</summary>
        public int Count
        {
            get
            {
                lock (syncRoot)
                {
                    return items.Count;
                }
            }
        }
    }
}
