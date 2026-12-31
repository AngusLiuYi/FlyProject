using System;
using System.Threading;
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
    /// HH：加 --demo 无界面演示分支，用于纵向链路自检；P01 宿主窗体落地后删掉本分支，改由界面按钮发命令。
    /// 厂商真实适配器、项目流程步、私有页面按 Fly 决策与 Q3 留后。
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            CompositionRoot root = CompositionRoot.Current;
            ILogService log = root.Get(typeof(ILogService)) as ILogService;

            root.Register(typeof(ILocalization), new LocalizationService(log));
            root.Register(typeof(DriverFactory), new DriverFactory(log));
            root.Register(typeof(IFlow), new FlowManager(root));
            root.Register(typeof(PluginManager), new PluginManager(root));

            Startup startup = new Startup(root);
            startup.Run();

            if (Array.IndexOf(args, "--demo") >= 0)
            {
                RunDemo(root, log);
            }

            new Host(root).Run();
            startup.Shutdown();
        }

        /// <summary>
        /// 无界面演示（--demo）：发一条 Start 命令让示例流程走一遍仿真，等设备状态从 Auto 回到 Idle 后退出，
        /// 日志落 Log/yyyyMMdd.csv，用来验证「配置 → 驱动 → 流程 → 线程 → 日志」纵向链路。
        /// 等待上限取配置的 WaitTimeoutMs（B17），不另造数值；订阅只活在本进程内，退出即结束。
        /// </summary>
        private static void RunDemo(CompositionRoot root, ILogService log)
        {
            EventBus events = root.Get(typeof(EventBus)) as EventBus;
            RuntimeData runtime = root.Get(typeof(RuntimeData)) as RuntimeData;
            RuntimeSettings settings = RuntimeSettings.Load(root.Get(typeof(IConfigStore)) as IConfigStore);

            ManualResetEvent finished = new ManualResetEvent(false);
            bool sawAuto = false;
            Action<string> onState = delegate(string state)
            {
                if (state == "Auto")
                {
                    sawAuto = true;
                }
                else if (state == "Idle" && sawAuto)
                {
                    finished.Set();
                }
            };
            if (events != null)
            {
                events.Subscribe("StateChanged", onState);
            }

            root.Send("Start");
            bool completed = finished.WaitOne(settings.WaitTimeoutMs);
            if (events != null)
            {
                events.Unsubscribe("StateChanged", onState);
            }
            if (log != null)
            {
                log.Info("Demo", "演示结束：流程走完=" + completed + "，设备状态="
                    + (runtime == null ? "-" : runtime.State.ToString())
                    + "，当前步=" + (runtime == null ? 0 : runtime.CurrentStep));
            }
        }
    }
}
