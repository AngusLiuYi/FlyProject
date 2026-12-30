using System.Collections.Generic;
using Framework.Abstraction;

namespace Framework.Drivers
{
    /// <summary>
    /// 仿真 IO 适配器。依据 v2.0 第 8 节仿真行（VirtualIO）、B9 / 第 9 节 SignalMap 逻辑名映射、
    /// 第 7 节 IIO 契约「强制必须留痕」、B12。
    /// EE6：点位按逻辑名存字典，不写死物理点号（B17 / B27 留白）；强制与解除强制经 ILogService 留痕。
    /// B12「记人」由上层经 IAuthService 补操作人，本层不臆造用户名；LogService 落盘自带时刻。
    /// </summary>
    public class VirtualIO : DriverBase, IIO
    {
        private readonly Dictionary<string, bool> points = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> forced = new Dictionary<string, bool>();
        private readonly object syncRoot = new object();

        public VirtualIO(ILogService log)
            : base("VirtualIO", log)
        {
        }

        /// <summary>仿真档标识（图 15 仿真钩子）</summary>
        public override bool IsSimulation { get { return true; } }

        protected override OperationResult OnOpen()
        {
            return OperationResult.Ok();
        }

        protected override OperationResult OnClose()
        {
            lock (syncRoot)
            {
                points.Clear();
                forced.Clear();
            }
            return OperationResult.Ok();
        }

        /// <summary>按逻辑名读取输入点；未出现过的点按 false 处理，不臆造有效电平（B27）</summary>
        public bool Read(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            lock (syncRoot)
            {
                bool value;
                return points.TryGetValue(name, out value) && value;
            }
        }

        /// <summary>按逻辑名写入输出点；被强制的点拒绝写入，先解除强制</summary>
        public OperationResult Write(string name, bool value)
        {
            if (string.IsNullOrEmpty(name))
            {
                return TranslateError("IO", "逻辑名为空");
            }
            lock (syncRoot)
            {
                if (forced.ContainsKey(name))
                {
                    return TranslateError("IO", name + " 处于强制状态，写入被拒绝");
                }
                points[name] = value;
            }
            return OperationResult.Ok();
        }

        /// <summary>强制某点为指定值；强制必须留痕（第 7 节 / B12）</summary>
        public OperationResult Force(string name, bool value)
        {
            if (string.IsNullOrEmpty(name))
            {
                return TranslateError("IO", "逻辑名为空");
            }
            lock (syncRoot)
            {
                forced[name] = value;
                points[name] = value;
            }
            if (Log != null)
            {
                Log.Info(Name, "Force " + name + " = " + value);
            }
            return OperationResult.Ok();
        }

        /// <summary>解除强制；同样留痕</summary>
        public OperationResult ReleaseForce(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return TranslateError("IO", "逻辑名为空");
            }
            bool existed;
            lock (syncRoot)
            {
                existed = forced.Remove(name);
            }
            if (Log != null)
            {
                Log.Info(Name, "ReleaseForce " + name + " existed=" + existed);
            }
            return OperationResult.Ok();
        }

        /// <summary>读取全部点位当前值，返回字典副本，避免外部改动内部状态</summary>
        public Dictionary<string, bool> ReadAll()
        {
            lock (syncRoot)
            {
                return new Dictionary<string, bool>(points);
            }
        }
    }
}
