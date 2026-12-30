using System.Collections.Generic;
using Framework.Abstraction;

namespace Framework.Drivers
{
    /// <summary>
    /// 仿真轴适配器。依据 v2.0 第 8 节仿真行（VirtualAxis / 无硬件跑通全流程）、图 15 Virtual 档、B13。
    /// 构造注入 AxisConfig + ILogService（A4 / W6 / 11.7 节 X2 上移后类型可见）；不调用任何厂商 SDK。
    /// EE5 工程推断：MoveTo 直接把目标写入当前位置、不模拟运动学——扫描周期 / 速度属 B17 / B27 留白，
    /// 无时钟就无法做位置积分；速度 / 力矩反馈恒为 0（"无"，不是业务数值），单位与换算按 U6 仍不能确定。
    /// SDO 只按逻辑名存取，裸地址与子索引映射留给真实适配器（11.6 节 W2）。
    /// </summary>
    public class VirtualAxis : DriverBase, IAxis
    {
        private readonly AxisConfig config;
        private readonly Dictionary<string, int> sdo = new Dictionary<string, int>();
        private readonly object syncRoot = new object();
        private bool enabled;
        private bool alarm;
        private double position;

        public VirtualAxis(AxisConfig config, ILogService log)
            : base(config == null ? "VirtualAxis" : config.Name, log)
        {
            this.config = config;
        }

        /// <summary>轴编号，取配置中的统一编号；换算放真实适配器（第 8 节厂商偏移换算）</summary>
        public int AxisId { get { return config == null ? 0 : config.AxisId; } }

        /// <summary>仿真档标识（图 15 仿真钩子）</summary>
        public override bool IsSimulation { get { return true; } }

        protected override OperationResult OnOpen()
        {
            return OperationResult.Ok();
        }

        protected override OperationResult OnClose()
        {
            enabled = false;
            return OperationResult.Ok();
        }

        public OperationResult Enable()
        {
            enabled = true;
            return OperationResult.Ok();
        }

        public OperationResult Disable()
        {
            enabled = false;
            return OperationResult.Ok();
        }

        /// <summary>回零：仿真直接把位置归零，不模拟回零过程（无时钟 / 周期数值）</summary>
        public OperationResult Home()
        {
            lock (syncRoot)
            {
                position = 0;
            }
            return OperationResult.Ok();
        }

        /// <summary>点动：只校验方向并留痕，不模拟运动学（EE5）</summary>
        public OperationResult Jog(int direction)
        {
            if (direction == 0)
            {
                return TranslateError("JOG", "方向不能为 0");
            }
            if (Log != null)
            {
                Log.Info(Name, "Jog direction=" + direction);
            }
            return OperationResult.Ok();
        }

        /// <summary>定位到目标位置；仿真直接到位，让流程层能判到位与继续走步</summary>
        public OperationResult MoveTo(double position)
        {
            lock (syncRoot)
            {
                this.position = position;
            }
            return OperationResult.Ok();
        }

        /// <summary>相对移动</summary>
        public OperationResult MoveRel(double distance)
        {
            lock (syncRoot)
            {
                position += distance;
            }
            return OperationResult.Ok();
        }

        /// <summary>停止；仿真无运动过程可停</summary>
        public OperationResult Stop()
        {
            return OperationResult.Ok();
        }

        /// <summary>设置运行速度；仿真不模拟运动学，只留痕不写死速度值</summary>
        public OperationResult SetSpeed(double speed)
        {
            if (Log != null)
            {
                Log.Info(Name, "SetSpeed " + speed);
            }
            return OperationResult.Ok();
        }

        /// <summary>读取当前位置</summary>
        public double GetPosition()
        {
            lock (syncRoot)
            {
                return position;
            }
        }

        /// <summary>清除报警；流程层靠它判异常恢复</summary>
        public OperationResult ResetAlarm()
        {
            alarm = false;
            ClearError();
            return OperationResult.Ok();
        }

        /// <summary>写 SDO 逻辑项；逻辑名到裸地址的映射在真实适配器的配置中完成（W2）</summary>
        public OperationResult SetSdo(string itemName, int value)
        {
            if (string.IsNullOrEmpty(itemName))
            {
                return TranslateError("SDO", "逻辑项名为空");
            }
            lock (syncRoot)
            {
                sdo[itemName] = value;
            }
            return OperationResult.Ok();
        }

        /// <summary>读 SDO 逻辑项；未写过时返回 0 并说明，不臆造地址表</summary>
        public OperationResult GetSdo(string itemName, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(itemName))
            {
                return TranslateError("SDO", "逻辑项名为空");
            }
            lock (syncRoot)
            {
                if (!sdo.TryGetValue(itemName, out value))
                {
                    return TranslateError("SDO", "逻辑项 " + itemName + " 无仿真值");
                }
            }
            return OperationResult.Ok();
        }

        /// <summary>设置力矩限制；仿真不模拟负载，只留痕不写死上限值</summary>
        public OperationResult SetTorqueLimit(double limit)
        {
            if (Log != null)
            {
                Log.Info(Name, "SetTorqueLimit " + limit);
            }
            return OperationResult.Ok();
        }

        /// <summary>
        /// 402 状态机释义：仿真按使能 / 报警给出最简状态。
        /// rawCode 为状态字原值；仿真未接状态字，取 0 并明确说明，不臆造本项目驱动器状态字
        /// （11.6 节「DriveState 与本项目状态字吻合度不能确定」）。
        /// </summary>
        public OperationResult GetDriveState(out DriveState state, out ushort rawCode)
        {
            rawCode = 0;
            if (alarm)
            {
                state = DriveState.Fault;
            }
            else if (enabled)
            {
                state = DriveState.OperationEnabled;
            }
            else
            {
                state = DriveState.ReadyToSwitchOn;
            }
            return OperationResult.Ok();
        }

        /// <summary>
        /// 常用反馈三项（A6 / T5 / U6）。仿真无时钟与负载模型，Velocity / Torque 恒为 0；
        /// 单位与换算不能确定，按驱动器反馈原值理解，不做换算。
        /// </summary>
        public OperationResult GetFeedback(out AxisFeedback feedback)
        {
            feedback = new AxisFeedback();
            lock (syncRoot)
            {
                feedback.Position = position;
            }
            feedback.Velocity = 0;
            feedback.Torque = 0;
            return OperationResult.Ok();
        }
    }
}
