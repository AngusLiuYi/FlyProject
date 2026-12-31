# 项目私有配置 —— 功能说明

> **全局硬规则（Fly 于 2026-12-19 确立、2026-12-21 增补第 4 条，所有文件、所有后续改动一律适用）**
>
> 1. **三处同步、实时更新**：后续改动 / 更新程序，必须先同步修改 ① `docs/通用设备程序框架_架构设计_v2.0_正式版.html` ② 根目录项目 md ③ 对应文件夹的功能 md。用于其他同事 / AI 接手时不断档。
> 2. **人类可看懂、可维护**：不得为炫技使用过于复杂的语法。
> 3. **功能实现前先问**：每个功能实现前至少向 Fly 提出 3 个以上问题，明确意图与本次改动可能涉及的风险关联，得到答复后再动手。
> 4. **代码遵循 ponytail 约束**（2026-12-21 增补）：YAGNI、stdlib 优先、不写未被要求的抽象与「以后用得上」的脚手架、删除优先于增加；**尽可能简洁，避免不必要的代码段**。刻意简化处用 `ponytail:` 中文注释标明。

## 1. 本目录定位

SignalMap（DI/DO 双向映射）、DriverConfig、轴/IO 数量、Socket 目标地址等；急停/启停按钮映射到此，点号一律 DI?/DO? 占位。

**依据**：v2.0 正式版 3.2 / 9 / 图 16–17（章节号见 `docs/通用设备程序框架_架构设计_v2.0_正式版.html`）。以上为架构文档中的既定约定，不是程序事实；本目录当前**仅有占位 md，无任何程序代码**。

## 2. 当前状态

- 阶段：**项目骨架已建立**（依 Fly 2026-12-19 Q2 授权开出 sln）
- 代码：**已建 `DeviceFramework.sln` 与 9 个 csproj 占位；本目录暂无 .cs 源码**（最小模型仅落在 Abstraction / Core / Device.Template）
- 该目录对应的程序功能尚未实现；实现前须按全局硬规则 3 向 Fly 提出 3 个以上澄清问题。

## 3. 对应架构契约（摘自 HTML）

#### 依据：v2.0 正式版第 9 节（下表原样取自 HTML）

| 逻辑名 | 方向 | 物理占位 | 来源 / 去向 | 优先级 | 框架行为 | 备注 |
|---|---|---|---|---|---|---|
| EstopFeedback | DI | DI? | 安全继电器辅助触点 | 最高（抢占） | 状态记录 + 流程联锁 + 报警 + 状态栏 | 不产生停机指令，急停由硬件执行 |
| EstopSoftwareCmd | DO | DO? | 软件 → 外部 | 最高 | 由急停逻辑 / 流程联锁置位 | 电气含义 B34，涉及安全 |
| Start | DI | DI? | 启动按钮 | 高 | 仅空闲态有效，投命令队列 | B9 延续 |
| Stop | DI | DI? | 停止按钮 | 高 | 仅运行 / 暂停态有效 | B9 延续 |
| Reset | DI | DI? | 复位按钮 | 高 | 仅异常态有效 | B9 延续；急停释放后是否需二次确认见 B37 |
| SafetyDoor / LightCurtain | DI | DI? | 预留 | 高 | 联锁（按项目配置启用） | 是否有该硬件不能确定 |
| StackLight_Red | DO | DO? | 三色灯红 | 中 | 由全局状态字驱动 | 控制归属 B33 |
| StackLight_Yellow | DO | DO? | 三色灯黄 | 中 | 由全局状态字驱动 | 同上 |
| StackLight_Green | DO | DO? | 三色灯绿 | 中 | 由全局状态字驱动 | 同上 |
| ButtonLamp_* | DO | DO? | 按钮灯 / 指示（若带灯） | 低 | 状态回显 | 「启停复的 DO」具体所指 B28 |
| Buzzer | DO | DO? | 蜂鸣器（预留） | 中 | 报警联动 | 可选，按项目配置 |

| 字段 | 含义 | 说明 |
|---|---|---|
| LogicalName | 逻辑信号名 | 框架与流程只认这个，如 EstopFeedback / Start |
| Direction | DI / DO | 本轮新增，B9 只有 DI |
| PhysicalPoint | 物理点号 | 项目配置填，本稿 DI? / DO? 占位 |
| Polarity | 常开 / 常闭 | 急停按工程惯例建议常闭（断线即触发），但具体接法不能确定 |
| ActiveLevel | 有效电平 | 由硬件定，不给数值 |
| DebounceMs | 去抖时间 | 数值留白，沿袭 B27 |
| TriggerEdge | 上升沿 / 下降沿 / 电平 | 急停用电平保持更稳（建议，非定论） |
| Priority | 优先级 | 急停最高，任何状态抢占；启停复只在对应状态生效 |
| Enabled / Description | 启用开关 / 注释 | 预留信号不启用时不参与扫描 |

| 原约定 | 本轮 |
|---|---|
| B9：ButtonMap 只管「逻辑按钮名 → DI 点」 | 扩为 SignalMap，管 DI + DO 双向；新增急停反馈、软件急停 DO、三色灯、按钮灯 |
| v1.1 第 1.4 节：接法 A / B 二选一，倾向 B | 已定为 B，A 作废 |
| v1.0 B10：急停后必须复位重来 | 继续有效；是否需要「手动复位确认」才允许重新上使能，见 B37 |

| 字段 | 含义 | 说明 |
|---|---|---|
| LogicalName | 逻辑按钮名 | Estop / Start / Stop / Reset，框架枚举固定 |
| DiPoint | 映射到的 DI 编号 | 项目填，不同设备不同 |
| Polarity | 常开 / 常闭 | 常闭更安全，断线也能触发急停 |
| ActiveLevel | 有效电平 | 高 / 低 |
| DebounceMs | 去抖时间 | 数值由现场硬件定，本稿不给数值 待确认 B27 |
| Edge | 触发边沿 | 上升沿 / 下降沿 / 电平保持 |
| Priority | 优先级 | 急停最高，可抢占任何状态 |

| 按钮 | 生效状态 | 框架动作 | 落痕 |
|---|---|---|---|
| Estop 急停 | 任何状态，抢占 | 置全局急停标志 → 所有 StationFlow 进 Fault → 输出安全态 → 记报警 | 必记，含触发前后各流程当前步 |
| Start 启动 | 仅 Idle | 转命令队列，就绪检查通过才进 Auto | 记操作人 / 时间 / 被拒原因 |
| Stop 停止 | Auto / Pause | 当前步安全收尾后回 Idle | 记停止时各流程停在第几步 |
| Reset 复位 | Fault / Idle | 清报警 → 回零归位 → 清上下文 → 交接区清空 → 回 Idle | 复位全过程留痕 |

| 接法 | 链路 | 软件卡死时 | 适用 |
|---|---|---|---|
| A · DI 唯一路径 | 按钮 → DI 模块 → 软件读到 → 发停机指令 | 急停失效。软件卡死、扫描线程阻塞、通信中断时按下去没用 | 风险较高，一般只用于低风险或已有更高层安全回路的场合 |
| B · 硬件回路 + DI 并联反馈 | 按钮 → 硬件回路直接切伺服使能 / 接触器电源；同时并一路 DI 给软件做状态记录、流程联锁、报警 | 硬件照常断电，软件只是没收到反馈 | 常规做法，安全等级由硬件回路保证 |

## 5. 轴控参考对应（2026-12-19 归档）

参考项目 `FrmLoadCard.cs` 从配置表读入 `List<AxisInitConfigStruct>`（CardID / SlaveID / AxisID / ServoDriveType / Pluse / Unit，
500–512 行），按卡类型分别配 `LtdmcConfigStruct` / `GtsConfigStruct` / `LcConfigStruct` / `ImcConfigStruct`，
初始化时 new 对应子类。本项目对应：本目录增 **`AxisConfig`**（逻辑名 + 统一从 0 开始的编号 + 减速比 + 驱动器类型），
卡专属配置项由 `Framework.Drivers` 的适配器配置承担，经 `DriverConfig` 关联；**配置只读、项目私有**。

## 4. 实现约束

- 遵守全局硬规则 2：代码以人类可读、可维护为先，不使用炫技式复杂语法。
- 层间依赖只能向下；反向更新走事件总线 / 命令队列（v2.0 正式版第 2、11 节）。
- 具体数值（周期、去抖、点号、超时）在 v2.0 正式版第 14 节仍标为**不能确定 / 需复核**，实现时不得臆造。

---

## 6. A2 / A4 落点（2026-12-19 确认）

- **A2**：采用**单个 `AxisConfig` 配置类含全部字段**，不拆「通用 + 卡专属」两层（参考项目做法不采用）。
- **A4 / T6**：可按项目配置，**构造时就写入**、只读；字段 Name / **Position（轴安装位置标识，描述性字段，非数值位置 / 初值）** / Ratio(Pluse·Unit) / DriveType / CardId / SlaveId / AxisId，经 `DriverFactory` 传入适配器。
- 与 `SignalMap`（DI/DO 逻辑名映射）、`DriverConfig` 同级、项目私有。
- **T4**：485 远程 IO 的具体实现及实例化由本目录配置决定，调用由 ThreadManager 统一管。
- **仍不能确定**：所有点号、周期、去抖、线程优先级数值仍属 B17 / B27 留白。
---

## 7. U3 AxisConfig 字段类型定稿（2026-12-19，未写 .cs）

| 字段 | 类型 | 依据 |
|---|---|---|
| Name | `string` | A4 |
| Position | `string`（轴安装位置标识，描述性） | U3 / T6 |
| DriveType | **枚举** | U3 |
| CardId / SlaveId / AxisId | `int` | U3 |
| Ratio | 未给类型，**不能确定** | A4 / U3 |

- **A2 / A4**：单个 `AxisConfig` 含全部字段，构造时由 `DriverFactory` 一次性写入、只读。
- **U6**：`Torque` 用 `double`，单位与换算未给。
- **U4 / T4**：485 IO 的具体实现及实例化由本目录配置管，调用由 `Framework.Core/ThreadManager` 统一管；总线程循环间隔、线程优先级等数值仍属 B17 / B27 留白。
- 本目录本轮**未写任何 .cs**。

## 8. V1–V7 定稿后的落点

项目配置需提供 5 个线程名对应的 intervalMs 与 ThreadPriority，以及 stopTimeoutMs；数值继续按 B17 / B27 留白，由配置传入，代码内不臆造默认值。

---


## 9. W1–W6 AxisConfig 落地（2026-12-24）

- 新增 `Config/AxisConfig.cs`：A2 单个配置类含全部字段，A4 构造注入 + private set 只读；Name / Position = `string`、Ratio = `double`（W5 按推荐定稿，此前 U3 未给类型）、DriveType = `AxisDriveType` 枚举、CardId / SlaveId / AxisId = `int`；T6 Position = 轴安装位置标识。
- 同文件含 `AxisDriveType` 枚举：`Unknown` / `CiA402` / `PulseDirection` 三个通用类别占位值，**不臆造厂商型号**。
- W6：`AxisConfig` 纯数据类，不调用任何 SDK；卡指令在「驱动逐卡降级」阶段由适配器下发。
- **需复核（2026-12-28 X2 已拍板）**：第 2 节依赖方向使 `Framework.Drivers` 无法引用本类型 → 取「配置契约上移 Abstraction」，本文件已移至 `Framework.Abstraction/AxisConfig.cs`（命名空间 `Framework.Abstraction`），字段与构造签名沿用 W5 不变；本目录回到「仅有占位 md，无任何程序代码」。Ratio 量纲 / 单位、Torque 单位与换算**不能确定**。


## 10. FF 轮配置文件落地（2026-12-30）

本目录仍**无 .cs 源码**，但已有两份默认配置文件（配置文件不是程序代码）：

- `RuntimeSettings.json`：B17 / B27 全部数值的**唯一**读取处（FF2）。`Framework.Core/RuntimeSettings.cs`
  经 `IConfigStore.Read("RuntimeSettings")` 取文本后解析，缺键回退类内兜底值。文件内数值是
  **仿真档默认初值、不是现场量产值；现场取值仍不能确定**，按项目改本文件即可，代码内不写死。
  含 `_Note` 说明键（框架不读取）。OO 轮起 P09 语言切换只改 `Culture` 一个键（正则就地替换，其余键与 `_Note` 原样保留；`ConfigStore.Write` 无 BOM 写出）。
- `PluginManifest.json`：插件清单，格式 = JSON 数组、每项字段对应 `PluginManifest`（FF4）。
  当前默认值为 **5 条示例**（`FW.P05.StatusMonitor` / `FW.P14.Login` / `FW.P06.LogAlarm` / `FW.P13.About` / `FW.P09.Settings`，Order 与角色为示例值）；
**不臆造 PluginId / 词条 Key**；新页面落地后追加一条并置 `Enabled=true`。

两文件以 `Device.Template.csproj` 的 `Content` + `CopyToOutputDirectory` 随生成进输出目录
（FF8），`ConfigStore` 从 `AppDomain.CurrentDomain.BaseDirectory/Config` 读取。
`Config/RuntimeSettings.json` 的键名与 `RuntimeSettings` 字段一一对应；`PluginManifest.json`
由 `Device.Template/Startup.cs` 用 `SettingsJson.ParseArray` 解析。依据 11.15 节 FF2 / FF4 / FF8。

---

## 变更记录

| 日期 | 版本 | 变更内容 | 依据 | 同步了哪三处 |
|---|---|---|---|---|
| 2026-12-19 | 占位初建 | 建立目录占位与本功能 md；**不含任何程序代码** | v2.0 正式版 | docs HTML / 项目 md / 本功能 md |
| 2026-12-19 | 占位→开项目 | md 改为与文件夹同名；开出 DeviceFramework.sln 与 9 个 csproj 占位；工作区 HTML 源按 Q1 删除；HTML 与项目 md 同步 | Fly 本轮答复（命名规则 / Q1 / Q2 / Q3 / Q4） | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 最小模型 | 生成最小模型（5 个接口契约 + 3 个核心骨架 + Program.cs）；csproj 登记 Compile 项；确立英文命名 / 中文注释约定 | Fly 本轮指令「先直接生成最小模型，不需要询问我」 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 轴控参考分析 | 归档 DhProductCtrlDemo/ParentAxisMontion.cs 的「实例化配置 vs 实时调用」边界、与本项目三处冲突及不能确定项；**未改任何代码** | Fly 本轮输入 + 参考文件 ParentAxisMontion.cs / LtdmcMontion.cs / FrmLoadCard.cs / GVL.cs | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 轴控确认 + A3 线程模型 | 归档 A1–A6 轴控确认（402 能力进 IAxis / 单个 AxisConfig / 构造写入 / 软着陆归 Blocks / 常用三项）与 A3 线程模型增补；**未改任何 .cs** | Fly 本轮 A1–A6 答复 + A3 线程模型构想 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | T1–T6 线程与轴控定稿 | 归档 T1–T6 定稿：受控 Thread 集合 + DC 档位只作优先级、主站保证同步、急停只置联锁标志由流程层收尾、485 配置管实例 ThreadManager 管调用、A6 统一力矩、A4 Position 为安装位置标识；**未改任何 .cs** | Fly 本轮 T1–T6 答复 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | U1–U6 定稿 + ThreadManager 实现 | 归档 U1–U6（首个落点 ThreadManager / 泛型与 lambda 可用 / AxisConfig 字段类型 / 接口队列形态 / 全局联锁标志 / Torque double）；实现 Framework.Core 的 IWorkerLoop / ThreadManager / RuntimeFlags 并登记 csproj；U4 对 T1 的形态细化已标注待复核 | Fly 本轮 U1–U6 答复 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-21 | 硬规则 4 + 线程形态再讨论 | 新增全局硬规则 4（代码遵循 ponytail 约束：YAGNI / stdlib 优先 / 避免不必要代码段）；归档单总线程队头阻塞担忧与「独立线程受 ThreadManager 控」倾向，U4 形态重新打开待拍板；**未改任何 .cs** | Fly 本轮输入 + @skill#ponytail 约束 | ① docs HTML ② 项目 md ③ 功能 md |

> 后续任何改动，请先按 `文档同步规范.md` 更新三处，并在本表追加一行。

| 2026-12-21 | V1–V7 定稿 + 形态 B 落地 | 归档 V1–V7 按推荐拍板（独立 Thread 受 ThreadManager 控）；改写 ThreadManager.cs 为形态 B，IWorkerLoop 仅同步注释，csproj 无新增文件 | Fly 本轮指令「全部按照推荐走」 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-24 | W1–W6 定稿 + 接口契约层落地 | W1–W6 按推荐拍板（SetSdo/GetSdo 逻辑名 + out int、DriveState 枚举、AxisFeedback 三项、AxisConfig 落项目私有 Config、构造注入只读、卡指令在驱动降级阶段下发）；按 Q3 把第 7 节接口契约表一次定型，新增 9 个 .cs（共 21 个），2 个 csproj 登记 Compile 项并修过时注释；具体实现仍放最后 | Fly 本轮指令「按照推荐做，一次可以多做一些再统一汇报」 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-28 | X1–X4 抽象层收口 | 按 3.2 / 第 7 节界定范围完成 Framework.Abstraction：IAxis 补 MoveRel；AxisConfig 上移 Abstraction 解决驱动层可见性；IStation 语义冲突拍板不复刻门面；Devices 门面由 CompositionRoot.Get(Type) 承担；共 14 个 .cs，2 个 csproj 调整 | Fly 本轮指令「直接完成全部抽象层」+ v2.0 第 3.2 / 5 / 7 / 11.6 / 14 节 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-28 | Y1–Y6 抽象层职责收口（Core 基础设施） | 按第 2 节职责表与 3.2 补齐 Framework.Core：新增 RuntimeData / EventBus / CommandQueue / RuntimeState 四个 .cs，CompositionRoot 接线 Send 并注册三个单例；抽象层接口项目仍 14 个 .cs，Core 由 6 增至 10 个 | Fly 本轮指令「所有抽象层，继续完善」+ v2.0 第 2 / 3.2 / 7 / 10 / 11.5 / 14 节 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-28 | Z1–Z8 基础设施横切服务落地 | 按 Fly 五问答复做第 10 节剩余横切服务的接口契约 + 最小实现：Abstraction 新增 4 个接口（14→18）、Core 新增 4 个实现（10→14）、CompositionRoot 注册 4 个单例；B11 冲突检测 K1–K6 完成，介质固化为 JSON 配置 + CSV 过程数据、数据库暂不启用，B11 转 Fly 确认（决策状态 4→5 / 39→38）；MES / 表现层 .cs / 数据库仍不做 | Fly 本轮五问答复 + v2.0 第 2 / 3.2 / 7 / 8 / 10 / 13 / 14 节 + 11.9 节 B11 冲突检测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | AA1–AA7 表现层接口契约落地 | 按 Fly「全部按照推荐实现，sunnyUI 可以用，许可我自行搞定」落 4 类契约（IPluginView / PluginManifest / ILocalization / IViewSlot 放 Framework.Abstraction，18→23 个 .cs），RuntimeState 由 Core 上移 Abstraction（Core 14→13）；B43 取 ③、B5 转 Fly 确认（0.2 决策状态 5→7 / 6→4）；只落契约不写实现、不引入 SunnyUI；全库 33→37 个 .cs，HTML 新增 11.10 节（18 图 / 75 表） | Fly 本轮指令 + v2.0 第 2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.10 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | BB1–BB7 阶段 A 插件发现与生命周期落地 | 按 Fly「全部按照推荐先做一版出来」落 `Framework.Core/ModuleCatalog.cs`（3.4 / B49① 共用类型发现）与 `Framework.UI.Shell/PluginManager.cs`（4.4 表五阶段的非窗体装配逻辑）；Core 13→14、UI.Shell 0→1、全库 37→39 个 .cs，9 个 csproj 结构不变；Fly 确认多语言**不做热重载、重启后切换可接受**，B31 修订并转 Fly 确认（0.2 状态 7→8 / 38→37），`ILocalization` 契约签名不变；HTML 新增 11.11 节（18 图 / 78 表） | Fly 本轮指令 + v2.0 第 0.2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.11 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | CC1–CC10 流程层契约与 FlowManager 调度骨架落地 | 按 Fly 自主推进授权一次做完 `Framework.FlowEngine` 阶段，新增 `IFlow` / `IStep` / `IStepContext` / `MaterialContext` / `LocalState` / `StationFlow` / `FlowManager` 共 7 个 .cs（0→7），全库 39→46 个 .cs，9 个 csproj 结构不变；`FlowManager` 实现 `IFlow` 门面与 `IWorkerLoop`（Name = `FlowScan`），统一 tick 消费 `CommandQueue`、按 T3 读 `RuntimeFlags.EstopInterlock` 收尾、状态汇总写 `RuntimeData` 与 `EventBus`；`WaitFor` 非阻塞；BB6 的 FlowManager 类型阻塞解除但接线按 Q3 留后；0.2 决策状态不变（8 / 37 / 4）；HTML 新增 11.12 节（18 图 / 81 表） | Fly 本轮指令「好的，继续做」+ 上一轮自主推进授权 + v2.0 第 3.2 / 3.3 / 5.1 / 5.2 / 5.5 / 6 / 9 / 11.2 / 11.5 / 14 节 + 11.12 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-29 | DD1–DD10 功能块层与多语言最小实现落地 | 按 Fly「继续做，汇报卡点」做 `Framework.Blocks` 6 个 .cs（`IFunctionBlock` / `FunctionBlockBase` / 时间类 / 逻辑类 / 流程辅助类 / `DataConvert`）与 `Framework.Localization/LocalizationService.cs` 1 个 .cs，全库 46→53 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；延时块非阻塞、参数不写死数值，`ILocalization` 实现不解析 B31 格式；DD8 依赖方向裁决 CompositionRoot 不注册这两层实现、装配按 Q3 留后；HTML 新增 11.13 节（18 图 / 84 表） | Fly 本轮指令「继续做，汇报卡点」+ 上一轮自主推进授权 + v2.0 第 0.2 / 3.2 / 3.3 / 3.4 / 4.7 / 6 / 8 / 11.11 / 11.12 / 14 节 + 11.13 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-30 | EE1–EE11 驱动层仿真适配器 + 宿主装配接线落地 | 按 Fly「继续制作，直到有需要我帮忙决策的再找我汇报」做 `Framework.Drivers` 5 个 .cs（`DriverBase` / `VirtualAxis` / `VirtualIO` / `VirtualComm` / `DriverFactory` 含 `DriverConfig`），全库 53→58 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；B13 仿真档落地、逐卡降级按 B3 / 图 14、不调 `Assembly.LoadFrom`（BB3）、不编造厂商 SDK 与数值；`Device.Template/Program.cs` 在组合根注册 `LocalizationService` / `DriverFactory` / `FlowManager` / `PluginManager`，解除 DD8 注册卡点（Core 仍不改）；线程启动与五阶段编排因 B17 / B27 数值留白留待 Fly 决策；HTML 新增 11.14 节（18 图 / 87 表） | Fly 本轮指令「继续制作，直到有需要我帮忙决策的再找我汇报」+ 自主推进授权 + v2.0 第 2 / 3.2 / 3.3 / 3.5 / 7 / 8 / 13 / 14 节 + 11.14 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-30 | FF1–FF10 统一配置默认值 / 双语 CSV 语言包 / 插件清单 / 启动五阶段与线程接线落地 | 按 Fly 四项决策做 `Framework.Core/RuntimeSettings.cs`（统一 B17/B27 配置读取，含 SettingsJson）、`Framework.Localization/LanguagePackLoader.cs`（CSV 双语词条装载）、`Device.Template/Startup.cs`（3.3 五阶段编排 + FlowScan 线程接线）共 3 个 .cs（全库 58→61 个），新增 4 份默认配置文件（RuntimeSettings.json / PluginManifest.json / Framework.csv / Project.csv）；B17/B27 转 Fly 确认，0.2 决策状态 8→10 / 37 / 4→2；B31 语言包格式定为 CSV 5 列双语；只开放仿真、厂商 SDK 等项目落地再写；配置内数值为仿真档默认初值、现场量产值仍不能确定；HTML 新增 11.15 节（18 图 / 90 表） | Fly 本轮四项决策 + git 提交指令 + 自主推进授权 + v2.0 第 0.2 / 3.2 / 3.3 / 4.7 / 8 / 10 / 13 / 14 节 + 11.15 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | GG 轮：开发路线与项目进度汇总 | 在权威 HTML 新增第 16 节（4 表）：16.1 六段开发路线、16.2 建仓至 FF 的轮次时间线（.cs 0→61）、16.3 9 个项目进度总表（61 个 .cs 实测）、16.4 未完成清单（A 需 Fly 拍板 5 项 / B 按 Q3 留后 9 项 / C 不能确定 6 项）、16.5 下一步建议；同时修正头部「未开解决方案、未写代码」与 note「共 5 项」两处过期表述，第 15 节补 git 提交记录（8908a5b / 73827dd）；不改代码、不改决策，0.2 决策状态不变（10 / 37 / 2）；HTML 18 图 / 118 表 | Fly 2026-12-31「输出既定的开发路线、项目进度及已完成、未完成的工作，统一在 HTML 中」+ v2.0 第 2 / 3.2 / 3.3 / 4.1 / 5 / 6 / 8 节 + 11.5–11.15 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | HH 轮：仓库净化 + 首次真实编译 + 纵向链路 | 按 Fly「先通过 gittignore 净化仓库，然后继续制作，直到有需要我帮忙决策的再找我汇报」：新增 `.gitignore`、`git rm --cached` 取消跟踪 147 个 VS 产物（跟踪 244→97，提交 2b60828）；`dotnet build DeviceFramework.sln` 首次真实编译通过（0 错 1 警告 CS2008，UI.Standard 无源文件）；修正 FF 轮 `LanguagePackLoader` 调不存在的 `ILocalization.Load` 编译错误（转 `LocalizationService` 调 `Load`，契约不改）；新增 `Device.Template/Flows/SampleStationFlow.cs`（示例工位 ST01 + 3 个示例步骤），`Startup` 阶段 3 注册 + 阶段 4 `OnInit`，`Program` 加 `--demo` 无界面演示，实测日志走通 回零 → Auto → 到位 10 → Completed → Idle；全库 .cs 61→62，0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.16 节（18 图 / 118 表） | Fly 2026-12-31 指令 + 自主推进授权 + v2.0 第 3.3 / 5.1 / 5.6 / 16.5 节 + 11.16 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | II 轮：引入 SunnyUI 3.10.0 + P01 主窗体 + P05 状态监控页 | 按 Fly「1、使用sunnyUI 2、先有示例流程即可。继续做」：SunnyUI 3.10.0（net472）放 `packages/SunnyUI.3.10.0/`，UI.Shell / UI.Standard / Device.Template 三个 csproj 用 HintPath 引用（PackageReference 在旧格式 csproj 实测不通，CS0246）；新增 `Framework.UI.Shell/MainForm.cs`（P01：顶栏 启动 / 停止 / 复位 + 状态灯 + 状态字、`UINavMenu` 导航、页面容器、底部状态条；订阅 EventBus 跨线程刷新；按钮只 Send 命令）与 `Framework.UI.Standard/StatusMonitorPage.cs`（P05：状态字 / 当前步号 / SN / 报警，自带 1 秒刷新）；`PluginManager` 增 `GetViews()` / `GetManifest()`；`PluginManifest.json` 加 1 条 P05 示例、`Framework.csv` 11→19 条；`Program` 删 `--demo` 改 `Application.Run(MainForm)`，`Startup` 阶段 1 用 `typeof(StatusMonitorPage)` 预热程序集（Roslyn 不为未用到的 ProjectReference 生成 AssemblyRef，实测不预热挂载 0 页）；`SetCompatibleTextRenderingDefault` 提到 Main 第一行；实测 `dotnet build` 0 错 0 警告、挂载 1 页、点「启动」走通 回零→Auto→到位 10→Completed→Idle、关窗正常退出；全库 .cs 62→64；B7 由 Fly 定「示例即可」（不做配置驱动）；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.17 节（18 图 / 118 表） | Fly 2026-12-31「1、使用sunnyUI 2、先有示例流程即可。继续做」+ 自主推进授权 + v2.0 第 3.3 / 4.1 / 4.2 / 4.4 / 4.6 / 16.5 节 + 11.17 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | JJ 轮：P14 登录与锁屏页 + P01 锁屏遮罩 | 按 Fly「继续做」：新增 Framework.UI.Standard/LoginPage.cs（P14 登录与锁屏，FW.P14.Login：当前用户 / 当前角色、用户名 + 角色下拉、登录 / 退出登录 / 锁屏）；锁屏经 EventBus 主题 UiLock 通知 P01，MainForm 增锁屏遮罩（Anchor 四边全铺 + 居中白框，解锁走 AuthService.Login 并记 Operation）；PluginManifest.json 加 FW.P14.Login（Order 140，示例值）、Framework.csv 19→36 条；dotnet build 0 错 0 警告；实测阶段 1 词条 36 条、挂载 2 页；临时把 P14 设默认页验证 登录 → 退出登录 → 锁屏 → 解锁 全链路（日志见 HTML 11.18 节 JJ4），验证后恢复默认页 P05 并重建冒烟；全库 .cs 64→65、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.18 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.1 / 4.2 / 4.4 / 4.7 / 第 10 节 + 11.18 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | KK 轮：P11 报警横幅（P01 宿主固定，不新增 .cs） | 按 Fly「继续做」：在 Framework.UI.Shell/MainForm.cs（P01）里落 P11 报警横幅——顶栏下方 Dock=Top 的红底横幅（alarmPanel + 报警文本 + 确认按钮），只读 RuntimeData.GetAlarmSnapshot() 显示「报警 (条数): 第一条」，随 P01 既有 1 秒计时器刷新、无新事件主题；确认记 Operation（「P11 确认报警 N 条」）并只做界面屏蔽，不改 RuntimeData（报警表仍由复位流程 ClearAlarms 清空）；Framework.csv 36→38 条（+F_P11_Title / F_P11_Ack）；dotnet build 0 错 0 警告；实测（临时环境变量注入 EStop + btnAlarmAck.PerformClick() + Reset，测完删除）：横幅显示「报警 (1): 急停联锁：全部流程进 Fault」→ 确认后隐藏且状态条报警数仍 1 → 复位后报警数 0、状态 空闲；全库 65 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.19 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.1 / 4.3 / 4.7 / 第 10 节 + 11.19 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | LL 轮：P01 手 / 自动切换按钮（不新增 .cs，手动不进五态） | 按 Fly「继续做」：`RuntimeData` 增 `ManualMode`（bool，同锁写法）；`FlowManager` 增 `ManualOn` / `ManualOff` 命令 → `SwitchManual`（仅空闲态允许，非空闲 `Warn` 拒绝并留痕；成功写 `RuntimeData` + `Operation` 日志 + `EventBus` 主题 `ManualMode`；手动档下 `Start` 被拒）；`MainForm` 顶栏增 `btnManual`（文字「手/自动: 手动 / 自动」，非空闲态点击 UI 层拒绝 + `UIMessageTip.ShowWarning`，空闲态投命令，手动档 `btnStart` 置灰）；`Framework.csv` 38→42 条（+4）；`dotnet build` 0 错 0 警告；实测（临时环境变量 `FW_VERIFY_MANUAL` 注入 EStop / Reset / 点击 / Start，测完删除）：Fault 态被拒 → Reset → 切手动（截图「手/自动: 手动」+ 启动置灰）→ 手动档发 Start 被 FlowManager 拒 → 切回自动（截图「手/自动: 自动」+ 启动恢复）→ 正常退出；全库 65 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.20 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.2 表 / 第 5 节 / 第 10 节 / 11.17 节 + 11.20 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | MM 轮：P06 日志报警页（只读按天 CSV，导出需工程师及以上） | 按 Fly「继续做」：新增 `Framework.UI.Standard/LogAlarmPage.cs`（P06 日志报警，`FW.P06.LogAlarm`，`UIUserControl` + `IPluginView`：日期 / 级别 / 关键字筛选 + `UIDataGridView` 四列时间 / 级别 / 来源 / 内容 + 导出；最多显示最近 500 条）；`Framework.Core/LogService.cs` 增只读属性 `LogFolder`（不改 `ILogService` 契约，页面向下转型读取）；报警历史取同一份按天 CSV 的 `Alarm` 级别行，不新造存储；导出需 `Engineer` 及以上，操作员点击提示并 `Operation` 留痕；`PluginManifest.json` 加 `FW.P06.LogAlarm`（Order 60、Operator、DefaultPage false）；`Framework.UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 42→62 条（+20）；`dotnet build` 0 错 0 警告；实测（临时改默认页 + `FW_VERIFY_P06`，测完已删并改回 P05）：Alarm 筛选 18 条、关键字「阶段」141 条、操作员导出被拒（Operation 留痕）、工程师导出 365 行 CSV（UTF-8 BOM）、提示行「已导出: p06_export.csv」；修复提示标签与计数标签重叠 / 右锚越界两处布局问题；全库 65→66 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.21 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P06 / 4.3 表 / 第 10 节 / 11.17 节 II5 + 11.21 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | NN 轮：P13 关于 / 版本 / 授权页（只读实读信息，不编造版本号） | 按 Fly「继续做」：新增 `Framework.UI.Standard/AboutPage.cs`（P13 关于 / 版本 / 授权，`FW.P13.About`，`UIUserControl` + `IPluginView`：标题 + 说明 + 两列 `UIDataGridView`（项目 / 版本 · 状态，只读、次列铺满、四边 Anchor）；实读宿主与已加载 `Framework.*` 程序集 AssemblyVersion / `PluginManager.GetViews()` + `GetManifest().Version` / `ILocalization.CurrentCulture`，流程定义 / 配方 / 驱动 / 授权四行如实标「未定义」或「未实现」，0.0.0.0 显示「未设置」不充当版本号；单次 300 ms Timer 在装配结束后补一次重建以列出本页自己）；`PluginManifest.json` 加 `FW.P13.About`（Order 130、Operator、DefaultPage false、Version 1.0）；`Framework.UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 62→77 条（+15）；`dotnet build` 0 错 0 警告；实测（临时把 DefaultPage 改到 P13，测完已改回 P05 并重建冒烟）：词条 77 条、挂载 4 页、截图逐行核对 9 个程序集未设置 / 4 个插件 1.0 / 四个未定义或未实现项、关窗正常退出；全库 66→67 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.22 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P13 / 4.3 表 / 4.4 表 / 11.17 节 II5 + 11.22 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | OO 轮：P09 系统设置的语言切换入口（写配置、重启生效） | 按 Fly「继续做」：新增 `Framework.UI.Standard/SettingsPage.cs`（P09 系统设置与权限，`FW.P09.Settings`，`UIUserControl` + `IPluginView`：当前语言 / 语言下拉（`AvailableCultures`）/ 保存（重启后生效）/ 结果提示；按 4.7 + BB7 只实现语言切换，其余 5 项如实标未实现；保存需 `HasPermission(Admin)`，只改 `RuntimeSettings.json` 的 `Culture` 一个键（正则就地替换，保留 `_Note` 与其余键），不调 `SetCulture`、不广播 `LanguageChanged`，成功记 `Operation`、被拒记 `Warn`；改名 `RefreshView` 消除 CS0114）；`Framework.Core/ConfigStore.cs` 的 `Write` 改 `new UTF8Encoding(false)` 无 BOM 写出；`PluginManifest.json` 加 `FW.P09.Settings`（Order 90、Admin、DefaultPage false、Version 1.0）；`UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 77→88 条（+11）；`dotnet build` 0 错 0 警告；实测（临时把 DefaultPage 改到 P09 + 环境变量入口，测完已删并改回 P05 重建冒烟）：Operator 保存被拒提示 + `Warn` 日志；Admin 选 en-US 保存 → 配置仅 `Culture` 变化；重启后日志「词条 88 条，语言 en-US，已挂载页面 5 个」且界面全英文；同一路径存回 zh-CN → 文件前 3 字节 7B 0A 20 无 BOM；最终冒烟挂载 5 页、默认页 P05、导航五项；全库 67→68 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.23 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P09 行 + 4.7 节（BB7 修订版）+ 4.3 表 + 11.23 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
