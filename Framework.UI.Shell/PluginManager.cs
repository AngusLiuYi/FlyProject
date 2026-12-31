using System;
using System.Collections.Generic;
using Framework.Abstraction;
using Framework.Core;

namespace Framework.UI.Shell
{
    /// <summary>
    /// UI 插件生命周期管理。依据 v2.0 正式版 4.4 表五阶段与图 5。
    /// BB5：本轮只做非窗体装配逻辑，插件容器用 List 表达；
    /// IViewSlot.Container 强转 Control 与 Dock=Fill 注入留宿主窗体阶段，不引入 SunnyUI。
    /// BB6：4.4 表「注册到 FlowManager」留待 Framework.FlowEngine 落地，本类不臆造 FlowManager 类型。
    /// BB7：ApplyLanguage 在挂载阶段调用一次，不做运行时热重载。
    /// ponytail: 单个类承担五阶段，不拆 Stage / Validator / Factory 等未被要求的抽象。
    /// </summary>
    public class PluginManager
    {
        private readonly IHostContext context;
        private readonly ILogService log;
        private readonly List<IPluginView> views = new List<IPluginView>();
        private readonly Dictionary<string, PluginManifest> mountedManifests =
            new Dictionary<string, PluginManifest>();

        public PluginManager(IHostContext context)
        {
            this.context = context;
            log = context == null ? null : context.Get(typeof(ILogService)) as ILogService;
        }

        /// <summary>已挂载插件数量</summary>
        public int Count
        {
            get { return views.Count; }
        }

        /// <summary>已挂载页面快照，供 P01 主窗体建导航（II 轮）</summary>
        public IPluginView[] GetViews()
        {
            return views.ToArray();
        }

        /// <summary>取某已挂载插件的清单条目；未挂载返回 null，P01 用它取 Order / DefaultPage（II 轮）</summary>
        public PluginManifest GetManifest(string pluginId)
        {
            PluginManifest manifest;
            if (!string.IsNullOrEmpty(pluginId) && mountedManifests.TryGetValue(pluginId, out manifest))
            {
                return manifest;
            }
            return null;
        }

        /// <summary>
        /// 五阶段装配：发现 → 校验 → 实例化 + 注入 → 挂载激活。
        /// 单个插件失败按 4.4 表「跳过 + 报警 + 记录」，不阻断宿主启动；返回成功挂载数。
        /// B21 双保险：既要在已加载程序集里扫到接口实现，也要在清单里登记且 Enabled。
        /// </summary>
        public int Load(IList<PluginManifest> manifests)
        {
            Dictionary<string, PluginManifest> enabled = new Dictionary<string, PluginManifest>();
            if (manifests != null)
            {
                for (int i = 0; i < manifests.Count; i++)
                {
                    PluginManifest item = manifests[i];
                    if (item != null && item.Enabled && !string.IsNullOrEmpty(item.PluginId))
                    {
                        enabled[item.PluginId] = item;
                    }
                }
            }

            List<Type> types = ModuleCatalog.Find<IPluginView>(log);
            for (int i = 0; i < types.Count; i++)
            {
                IPluginView view = null;
                try
                {
                    view = Activator.CreateInstance(types[i]) as IPluginView;
                    if (view == null)
                    {
                        continue;
                    }

                    // 校验：清单登记 + Enabled（B21 双保险）
                    // 工程推断：用实例化后的 PluginId 与清单比对，文档未给匹配算法。
                    PluginManifest manifest;
                    if (string.IsNullOrEmpty(view.PluginId) ||
                        !enabled.TryGetValue(view.PluginId, out manifest))
                    {
                        if (log != null)
                        {
                            log.Warn("PluginManager", "未登记或已禁用，跳过：" + types[i].FullName);
                        }
                        view.Dispose();
                        continue;
                    }

                    // B36 / BB3：框架版本号不能确定，本轮只记录清单 Version，不做兼容性判定。
                    // 4.4 表的「权限」校验归表现层权限显隐（第 2 节职责表），非窗体装配阶段不做。
                    if (!string.IsNullOrEmpty(manifest.Version) && log != null)
                    {
                        log.Info("PluginManager", view.PluginId + " version=" + manifest.Version);
                    }

                    // 实例化 + 注入
                    view.OnInit(context);

                    // 挂载激活：BB7 启动时 / 挂载时调一次 ApplyLanguage
                    view.ApplyLanguage();
                    view.OnActivate();
                    views.Add(view);
                    mountedManifests[view.PluginId] = manifest;
                    // BB6：注册到 FlowManager 留待 Framework.FlowEngine 落地，此处不接。
                }
                catch (Exception ex)
                {
                    if (log != null)
                    {
                        log.Error("PluginManager", "插件装配失败：" + types[i].FullName + "，" + ex.Message);
                    }
                    if (view != null)
                    {
                        SafeDispose(view);
                    }
                }
            }
            return views.Count;
        }

        /// <summary>停用卸载：逆序 OnDeactivate / Dispose，退订失败要记日志（4.4 表）</summary>
        public void Unload()
        {
            for (int i = views.Count - 1; i >= 0; i--)
            {
                IPluginView view = views[i];
                try
                {
                    view.OnDeactivate();
                }
                catch (Exception ex)
                {
                    if (log != null)
                    {
                        log.Error("PluginManager", "停用失败：" + view.PluginId + "，" + ex.Message);
                    }
                }
                SafeDispose(view);
            }
            views.Clear();
            mountedManifests.Clear();
        }

        /// <summary>状态转发：单点异常隔离，一个页面异常不影响其余页面</summary>
        public void OnStateChanged(RuntimeState state)
        {
            for (int i = 0; i < views.Count; i++)
            {
                try
                {
                    views[i].OnStateChanged(state);
                }
                catch (Exception ex)
                {
                    if (log != null)
                    {
                        log.Error("PluginManager", "状态刷新失败：" + views[i].PluginId + "，" + ex.Message);
                    }
                }
            }
        }

        private void SafeDispose(IPluginView view)
        {
            try
            {
                view.Dispose();
            }
            catch (Exception ex)
            {
                // 4.4 表「退订失败要记日志，避免事件泄漏」
                if (log != null)
                {
                    log.Error("PluginManager", "退订失败：" + view.PluginId + "，" + ex.Message);
                }
            }
        }
    }
}
