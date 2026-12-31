using System;
using Framework.Abstraction;
using Framework.FlowEngine;

namespace Device.Template
{
    /// <summary>
    /// 示例工位流程：把「配置 → 驱动 → 流程 → 线程 → 日志」串成一条纵向链路，只为仿真自检用，
    /// 不代表任何真实工艺。依据 v2.0 正式版 5.6 节与 16.5 节「下一步建议」第 ② 条。
    /// B7（流程定义格式与步骤实例化签名）未定，示例先用代码在构造里装配步骤序列；
    /// 正式版本由项目配置 / FlowManager 按 B7 决定，届时替换本类即可。
    /// </summary>
    internal sealed class SampleStationFlow : StationFlow
    {
        // 演示用目标位：仿真档占位值，不是现场工艺参数（B17 / B27 现场数值仍不能确定）
        private const double SampleTarget = 10.0;

        public SampleStationFlow(IHostContext context)
            : base("ST01", "示例工位", context)
        {
            AddStep(new HomeAxisStep(1, "轴回零"));
            AddStep(new MoveAxisStep(2, "轴走位", SampleTarget));
            AddStep(new FinishStep(3, "记录结果"));
        }
    }

    /// <summary>
    /// 示例步骤 1：调 IAxis.Home 回零。失败即 Abort 进 Fault。
    /// 步骤只写“这一步做什么、什么条件算完成”，何时调用与超时由框架负责（5.6 节）。
    /// </summary>
    internal sealed class HomeAxisStep : IStep
    {
        public HomeAxisStep(int stepNo, string name)
        {
            StepNo = stepNo;
            Name = name;
        }

        public int StepNo { get; private set; }

        public string Name { get; private set; }

        /// <summary>0 表示未设超时；单位与取值属 B17 / B27 留白，框架不读（CC4）</summary>
        public int Timeout { get { return 0; } }

        public void Enter() { }

        public void Exit() { }

        public void OnFault() { }

        public StepResult Execute(IStepContext context)
        {
            IAxis axis = context.Devices.Get(typeof(IAxis)) as IAxis;
            if (axis == null)
            {
                context.Alarm("SAMPLE_NO_AXIS", "示例流程取不到轴设备");
                return StepResult.Abort;
            }
            OperationResult result = axis.Home();
            if (!result.IsOk)
            {
                context.Alarm("SAMPLE_HOME_FAIL", "轴回零失败：" + result.Message);
                return StepResult.Abort;
            }
            if (context.Logger != null)
            {
                context.Logger.Info("SampleFlow", "轴回零完成，当前位置 " + axis.GetPosition());
            }
            return StepResult.Done;
        }
    }

    /// <summary>
    /// 示例步骤 2：轴定位到目标位。首次执行下发 MoveTo 后返回 Waiting，
    /// 之后每轮只读位置判到位——展示「一步一扫描、等待不占线程」（5.1 表）。
    /// </summary>
    internal sealed class MoveAxisStep : IStep
    {
        // 到位判定容差：示例占位值，真实阈值属 B17 / B27 留白
        private const double PositionTolerance = 1e-6;

        private readonly double target;
        private bool started;

        public MoveAxisStep(int stepNo, string name, double target)
        {
            StepNo = stepNo;
            Name = name;
            this.target = target;
        }

        public int StepNo { get; private set; }

        public string Name { get; private set; }

        /// <summary>0 表示未设超时；单位与取值属 B17 / B27 留白，框架不读（CC4）</summary>
        public int Timeout { get { return 0; } }

        public void Enter()
        {
            started = false;
        }

        public void Exit() { }

        public void OnFault() { }

        public StepResult Execute(IStepContext context)
        {
            IAxis axis = context.Devices.Get(typeof(IAxis)) as IAxis;
            if (axis == null)
            {
                context.Alarm("SAMPLE_NO_AXIS", "示例流程取不到轴设备");
                return StepResult.Abort;
            }

            if (!started)
            {
                OperationResult result = axis.MoveTo(target);
                if (!result.IsOk)
                {
                    context.Alarm("SAMPLE_MOVE_FAIL", "轴定位失败：" + result.Message);
                    return StepResult.Abort;
                }
                started = true;
                return StepResult.Waiting;
            }

            double position = axis.GetPosition();
            if (Math.Abs(position - target) <= PositionTolerance)
            {
                if (context.Logger != null)
                {
                    context.Logger.Info("SampleFlow", "轴到位 " + position);
                }
                return StepResult.Done;
            }
            return StepResult.Waiting;
        }
    }

    /// <summary>示例步骤 3：把结果写进物料上下文，标「已完成」（5.5 节每工位追加、不覆盖）</summary>
    internal sealed class FinishStep : IStep
    {
        public FinishStep(int stepNo, string name)
        {
            StepNo = stepNo;
            Name = name;
        }

        public int StepNo { get; private set; }

        public string Name { get; private set; }

        /// <summary>0 表示未设超时；单位与取值属 B17 / B27 留白，框架不读（CC4）</summary>
        public int Timeout { get { return 0; } }

        public void Enter() { }

        public void Exit() { }

        public void OnFault() { }

        public StepResult Execute(IStepContext context)
        {
            context.ProductContext.AddResult("示例流程完成");
            context.ProductContext.Status = MaterialStatus.Completed;
            if (context.Logger != null)
            {
                context.Logger.Info("SampleFlow", "示例流程完成：MaterialStatus="
                    + context.ProductContext.Status);
            }
            return StepResult.Done;
        }
    }
}
