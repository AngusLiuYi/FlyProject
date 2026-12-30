using System;
using System.Collections.Generic;
using System.Reflection;
using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// 模块目录：从编译期已引用的程序集里发现实现接口的类型。
    /// 依据 v2.0 正式版 3.4 节「流程步与页面共用一套 ModuleCatalog」、B49①、B21。
    /// BB3：用 AppDomain.CurrentDomain.GetAssemblies() + GetTypes()，
    /// 不调 Assembly.LoadFrom（3.5 节：破坏 EnC 的是加载文件，不是 Activator.CreateInstance）。
    /// ponytail: 无状态扫描器，不进对象表、不建线程、不缓存程序集清单；Find 每次现扫。
    /// </summary>
    public static class ModuleCatalog
    {
        /// <summary>
        /// 发现所有可实例化的 T 实现类型。
        /// 单个程序集类型枚举失败按 4.4 表「记日志并跳过」，不阻断宿主启动。
        /// </summary>
        public static List<Type> Find<T>(ILogService log)
        {
            List<Type> result = new List<Type>();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types;
                try
                {
                    types = assemblies[i].GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // 部分类型加载失败时仍能拿到可加载的那部分，其余跳过
                    if (log != null)
                    {
                        log.Warn("ModuleCatalog", assemblies[i].GetName().Name + " 部分类型加载失败：" + ex.Message);
                    }
                    types = ex.Types;
                }
                catch (Exception ex)
                {
                    if (log != null)
                    {
                        log.Warn("ModuleCatalog", assemblies[i].GetName().Name + " 类型枚举失败：" + ex.Message);
                    }
                    continue;
                }

                if (types == null)
                {
                    continue;
                }
                for (int j = 0; j < types.Length; j++)
                {
                    Type type = types[j];
                    if (type == null || type.IsAbstract || type.IsInterface)
                    {
                        continue;
                    }
                    if (typeof(T).IsAssignableFrom(type))
                    {
                        result.Add(type);
                    }
                }
            }
            return result;
        }
    }
}
