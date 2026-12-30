using System;

namespace Framework.Core
{
    /// <summary>
    /// 宿主。最小模型只做就绪提示，不启动流程、不打开界面。
    /// 对应 v2.0 正式版第 3.3 节「Program.Main → 组合根 → Host.Run()」。
    /// </summary>
    public class Host
    {
        private readonly CompositionRoot root;

        public Host(CompositionRoot root)
        {
            this.root = root;
        }

        /// <summary>运行宿主</summary>
        public void Run()
        {
            if (root == null)
            {
                Console.WriteLine("Composition root is missing.");
                return;
            }
            Console.WriteLine("Framework host is ready. Minimal model only.");
        }
    }
}
