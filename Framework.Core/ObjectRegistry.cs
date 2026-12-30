using System;
using System.Collections.Generic;

namespace Framework.Core
{
    /// <summary>
    /// 对象注册表：用字典保存「类型 → 实例」，加锁保证多线程访问安全。
    /// </summary>
    public class ObjectRegistry
    {
        private readonly Dictionary<Type, object> items = new Dictionary<Type, object>();
        private readonly object syncRoot = new object();

        /// <summary>登记一个对象</summary>
        public void Register(Type type, object instance)
        {
            if (type == null || instance == null)
            {
                return;
            }
            lock (syncRoot)
            {
                items[type] = instance;
            }
        }

        /// <summary>按类型取对象，未登记时返回 null</summary>
        public object Get(Type type)
        {
            if (type == null)
            {
                return null;
            }
            lock (syncRoot)
            {
                object value;
                if (items.TryGetValue(type, out value))
                {
                    return value;
                }
                return null;
            }
        }

        /// <summary>已登记对象数量</summary>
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
