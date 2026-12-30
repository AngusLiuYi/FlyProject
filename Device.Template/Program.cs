using System;
using Framework.Abstraction;
using Framework.Core;
using Framework.Drivers;
using Framework.FlowEngine;
using Framework.Localization;
using Framework.UI.Shell;

namespace Device.Template
{
    /// <summary>
    /// 设备项目入口。依据 v2.0 第 3.3 节：建组合根、读配置、注册流程与页面、调框架的 Host.Run()。
    /// EE9：在宿主侧把框架对象注册进组合根——Device.Template 引用全部 8 个 Framework 项目
    /// （9 个 csproj 实测），符合第 2 节依赖表；CompositionRoot 在 Framework.Core、
    /// 不反向引用这些实现，因此不形成循环引用，11.13 节 DD8 裁决本身不变。
    /// 有接口的按接口类型注册（11.7 节 X4），无接口的骨架按具体类型注册。
    /// FF6：启动五阶段编排与线程接线移交 Startup，Main 仍只几行（3.3）。
    /// 厂商真实适配器、项目流程步、私有页面按 Fly 决策与 Q3 留后。
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            CompositionRoot root = CompositionRoot.Current;
            ILogService log = root.Get(typeof(ILogService)) as ILogService;

            root.Register(typeof(ILocalization), new LocalizationService(log));
            root.Register(typeof(DriverFactory), new DriverFactory(log));
            root.Register(typeof(IFlow), new FlowManager(root));
            root.Register(typeof(PluginManager), new PluginManager(root));

            Startup startup = new Startup(root);
            startup.Run();
            new Host(root).Run();
            startup.Shutdown();
        }
    }
}
