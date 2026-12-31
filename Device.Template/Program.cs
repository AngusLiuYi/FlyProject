using System;
using System.Windows.Forms;
using Framework.Abstraction;
using Framework.Core;
using Framework.Drivers;
using Framework.FlowEngine;
using Framework.Localization;
using Framework.UI.Shell;

namespace Device.Template
{
    /// <summary>
    /// 设备项目入口。依据 v2.0 第 3.3 节：建组合根、读配置、注册流程与页面、开宿主窗体。
    /// EE9：在宿主侧把框架对象注册进组合根——Device.Template 引用全部 8 个 Framework 项目
    /// （9 个 csproj 实测），符合第 2 节依赖表；CompositionRoot 在 Framework.Core、
    /// 不反向引用这些实现，因此不形成循环引用，11.13 节 DD8 裁决本身不变。
    /// 有接口的按接口类型注册（11.7 节 X4），无接口的骨架按具体类型注册。
    /// FF6：启动五阶段编排与线程接线移交 Startup，Main 仍只几行（3.3）。
    /// HH：曾加 --demo 无界面演示分支验证纵向链路；II 轮 P01 宿主窗体落地后按 HH6 删掉，
    /// 改由 P01 的「启动」按钮投 Start 命令，Main 回到「注册 → Startup.Run → 开窗体 → Shutdown」。
    /// 厂商真实适配器、项目流程步、私有页面按 Fly 决策与 Q3 留后。
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // 必须在任何控件创建之前调：阶段 1 的 PluginManager 会实例化页面（UserControl），
            // 顺序反了会抛「在创建第一个 IWin32Window 对象之前必须调用 SetCompatibleTextRenderingDefault」
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            CompositionRoot root = CompositionRoot.Current;

            root.Register(typeof(ILocalization), new LocalizationService(root.Get(typeof(ILogService)) as ILogService));
            root.Register(typeof(DriverFactory), new DriverFactory(root.Get(typeof(ILogService)) as ILogService));
            root.Register(typeof(IFlow), new FlowManager(root));
            root.Register(typeof(PluginManager), new PluginManager(root));

            Startup startup = new Startup(root);
            startup.Run();

            try
            {
                using (MainForm form = new MainForm(root))
                {
                    Application.Run(form);
                }
            }
            catch (Exception ex)
            {
                // 宿主级兜底：窗体构造 / 消息循环里漏出的异常先落日志再抛，不然进程直接没了查不到原因
                ILogService log = root.Get(typeof(ILogService)) as ILogService;
                if (log != null)
                {
                    log.Error("Host", "未处理异常：" + ex.GetType().FullName + ": " + ex.Message
                        + " @ " + (ex.StackTrace ?? string.Empty).Replace("\r", string.Empty).Replace("\n", " <- "));
                }
                throw;
            }
            startup.Shutdown();
        }
    }
}
