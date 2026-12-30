using System;
using Framework.Core;

namespace Device.Template
{
    /// <summary>
    /// 设备项目入口。最小模型：建立组合根后启动宿主，
    /// 暂不注册任何驱动与流程，具体实现放最后。
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            CompositionRoot root = CompositionRoot.Current;
            Host host = new Host(root);
            host.Run();
        }
    }
}
