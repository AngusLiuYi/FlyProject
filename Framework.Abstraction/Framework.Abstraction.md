# 抽象层 / 接口契约 —— 功能说明

> **全局硬规则（Fly 于 2026-12-19 确立、2026-12-21 增补第 4 条，所有文件、所有后续改动一律适用）**
>
> 1. **三处同步、实时更新**：后续改动 / 更新程序，必须先同步修改 ① `docs/通用设备程序框架_架构设计_v2.0_正式版.html` ② 根目录项目 md ③ 对应文件夹的功能 md。用于其他同事 / AI 接手时不断档。
> 2. **人类可看懂、可维护**：不得为炫技使用过于复杂的语法。
> 3. **功能实现前先问**：每个功能实现前至少向 Fly 提出 3 个以上问题，明确意图与本次改动可能涉及的风险关联，得到答复后再动手。
> 4. **代码遵循 ponytail 约束**（2026-12-21 增补）：YAGNI、stdlib 优先、不写未被要求的抽象与「以后用得上」的脚手架、删除优先于增加；**尽可能简洁，避免不必要的代码段**。刻意简化处用 `ponytail:` 中文注释标明。

## 1. 本目录定位

接口契约集中地：IAxis / IIO / IStation / IHostContext 等；设备语义留在本层，卡指令不出现在这里。

**依据**：v2.0 正式版 3.2 / 7（章节号见 `docs/通用设备程序框架_架构设计_v2.0_正式版.html`）。以上为架构文档中的既定约定，不是程序事实；本目录当前**仅有占位 md，无任何程序代码**。

## 2. 当前状态

- 阶段：**项目骨架已建立**（依 Fly 2026-12-19 Q2 授权开出 sln）
- 代码：**抽象层已收口（X1–X4）、Z 轮补齐横切服务接口契约、AA 轮落 4 类表现层契约并上移 RuntimeState（均 2026-12-28），共 23 个 .cs**：9 个接口（IAxis / IIO / IStation / IHostContext / ICommChannel / ICamera / IScanner / IMeter / IMesClient / IDevice 中的 10 个接口见下方契约表）与 OperationResult / AxisFeedback / DriveState / AxisConfig
- 该目录对应的接口契约已完成；驱动 / 流程 / 页面等具体实现放最后（Q3）。

## 3. 对应架构契约（摘自 HTML）

#### 依据：v2.0 正式版第 7 节（下表原样取自 HTML）

| 点 | 原方案：每类 static Instance | 折中：组合根 + 单例生命周期 |
|---|---|---|
| 建对象的地方 | 分散在各类内部 | 只在启动一处集中 new，注册进对象表 |
| 别的线程怎么拿 | XXX.Instance | Devices.Axis(n) / 按接口从容器取，效果一样 |
| 一张卡打开失败 | 静态构造抛异常，容易整个程序起不来 | 该设备标记不可用、挂仿真、报警，UI 照常起来看日志 |
| 换成仿真 / 换卡 | 要改每个类的 Instance 实现 | 改配置 + 换一个适配器，其他不动 |
| 单元测试 | 全局状态难隔离 | 可以注入替身 |
| 代价 | 简单、直观、上手快 | 多一层容器概念，启动代码稍长 |

| 接口 | 成员 / 签名 | 说明 |
|---|---|---|
| IAxis | Enable / Disable、Home、Jog、MoveAbs、MoveRel、Stop、GetPos、GetState、SetSpeed、ResetAlarm | 你列的四项都在；状态查询与报警清除必须补上，否则流程层没法判到位和异常 |
| IIO | ReadDI、ReadDO、WriteDO、Force、ReleaseForce、ReadAll | 点表按「编号 / 名称 / 极性 / 是否可强制 / 仿真值」统一；强制必须留痕 |
| ICommChannel | Open、Close、Send、Receive、IsConnected、Heartbeat、LastError | 所有 TCP / 串口 / Modbus 通道统一形状，报文钩子喂通讯监控页 |
| ICamera | Trigger、GetResult、SetParam、IsReady | 视觉软件多为 TCP/IP，异步取结果，不要阻塞扫描线程 |
| IScanner / IMeter | Read、ReadValue | 扫码枪、RS-485 仪表；仪表走 Modbus RTU |
| IMesClient | Upload、Query、Reupload、PendingCount | 上传失败进队列，支持补传 |
| IDevice | Open、Close、IsReady、LastError、Name | 所有驱动基类共有，供组合根统一初始化与健康检查 |
| IStation | Run、Pause、Resume、Reset、EStop、CurrentState | 流程层对表现层的门面 |

| 分类 | 对象 | 理由 |
|---|---|---|
| 单例 | 设备对象、点位表、报警字典、配置、日志服务、事件总线、Devices 门面 | 全局唯一、创建成本高、状态要共享 |
| 瞬态 | 工步、报文、一次任务、产品上下文（每片一个） | 每次都新，不能复用，复用会串数据 |
| 单例但线程独占 | 流程扫描线程、命令队列 | 只允许一个线程推进，避免并发改状态 |

## 5. 轴控参考对应（2026-12-19 归档）

参考 `ParentAxisMontion.cs`：卡号 / 从站号 / 轴号 / 减速比（Pluse / Unit）/ 驱动器类型在**实例化时**由配置确定，
本项目对应 `Device.Template/Config/AxisConfig`，经 DriverFactory 传入适配器。
**A1 已确认（2026-12-19）**：参考项目 `SetSdo` / `GetSdo` / `TorqueLimitSet` / `AxisStateMachine` 等 CiA402 专有能力**接入 `IAxis` 接口，属基本功能实现**，不再另立扩展接口；接口中出现统一语义能力名，CardId / SlaveId / SDO 裸地址 / 厂商偏移换算仍只在驱动层（第 8 节）。原「IAxis 保持纯功能语义、是否另立扩展接口待确认」表述作废。最小模型 `IAxis.cs` 尚未包含这批成员，属**待实现**，进入实现前按规则 3 先问 3+ 问题。

## 4. 实现约束

- 遵守全局硬规则 2：代码以人类可读、可维护为先，不使用炫技式复杂语法。
- 层间依赖只能向下；反向更新走事件总线 / 命令队列（v2.0 正式版第 2、11 节）。
- 具体数值（周期、去抖、点号、超时）在 v2.0 正式版第 14 节仍标为**不能确定 / 需复核**，实现时不得臆造。

---

## 6. A1–A6 落点（2026-12-19 确认）

- **A1（已定）**：`SetSdo` / `GetSdo` / `TorqueLimitSet` / `AxisStateMachine` 等 CiA402 专有能力**接入 `IAxis` 接口，属基本功能实现**，不另立扩展接口；接口里出现的是统一语义能力名，厂商裸地址与偏移换算仍在驱动层（第 8 节）。最小模型 `IAxis.cs` 目前只有 6 个方法，这批成员**待实现**，进入实现前按规则 3 先问 3+ 问题。
- **A3 / T1–T6 边界**：接口层不定义线程；线程启停与优先级归 `Framework.Core` 的 ThreadManager（第 11.2 节，受控专用 Thread 集合、DC 档位只作优先级参考）；DC 同步由主站 / 驱动保证，上位机不强制对齐几毫秒。
---

## 7. U3 / U6 类型定稿（2026-12-19，尚未写 .cs）

- **U3**：`AxisConfig` 字段类型 —— Position = `string`、DriveType = **枚举**、CardId / SlaveId / AxisId = `int`。配合 A2 单个配置类、A4 构造时写入只读、T6 Position = 轴安装位置标识。
- **U6**：`Torque` 用 `double`（单位与换算未给，**不能确定**）。
- **U2**：泛型、lambda 可用，A1 的 `SetSdo` 等成员签名不再受「禁用高级语法」约束；可参考 Demo 的 `SetSdo<T>` 形态，但以整体简洁为先。
- 本轮 U1 指定首个落点在 `Framework.Core/ThreadManager`，**本目录未改任何 .cs**；`IAxis` 的 A1 成员与 `AxisConfig` 属下一落点。

---


## 9. W1–W6 接口契约层一次定型（2026-12-24）

- **IAxis 增补**：Stop / SetSpeed / ResetAlarm / `SetSdo(string,int)` / `GetSdo(string,out int)` / SetTorqueLimit / `GetDriveState(out DriveState, out ushort)` / `GetFeedback(out AxisFeedback)`；沿用 MoveTo / GetPosition，不造同义成员。
- **新增**：`AxisFeedback.cs`（Position / Velocity / Torque 三个 double 属性）、`DriveState.cs`（CiA402 通用状态字枚举，与本项目驱动器吻合度**不能确定**）、`ICommChannel.cs` / `ICamera.cs` / `IScanner.cs` / `IMeter.cs` / `IMesClient.cs` / `IDevice.cs`。
- **IIO 增补**：Force / ReleaseForce / `ReadAll()` 返回 `Dictionary<string,bool>`；契约表 ReadDI / ReadDO / WriteDO 由按逻辑名的 Read / Write 承担（ponytail：不造同义成员）。
- **IStation 未动（W 轮）**：第 7 节契约表「表现层门面」与现有「项目侧工位流程钩子」语义冲突，标需复核；**2026-12-28 X3 已拍板不复刻门面**，见第 10 节。
- A1 定稿的「402 能力进接口」至此落地；厂商裸地址与偏移换算仍只在驱动层（第 8 节）。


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


## 10. X1–X4 抽象层收口（2026-12-28）

Fly「直接完成全部抽象层」。范围依 3.2 / 第 7 节界定，本目录为唯一落点。

| 编号 | 本目录改动 | 依据 |
|---|---|---|
| X1 | `IAxis.cs` 增 `OperationResult MoveRel(double distance)`；契约表 GetState 由 W3 的 `GetDriveState(out DriveState, out ushort)` 承担，不造同义成员 | 第 7 节契约表、11.6 / 11.7 节 |
| X2 | 新增 `AxisConfig.cs`（含 `AxisDriveType`），从 `Device.Template/Config/` 上移本层，命名空间 `Framework.Abstraction`；W5 字段类型与构造签名不变 | 11.6 warn 候选方案一；第 2 节依赖表允许驱动层引用抽象层 |
| X3 | `IStation.cs` 保留 OnInit / OnTick / OnReset 钩子，补中文注释说明与第 5 节 `IFlow` 门面的分工；**不复刻** Run / Pause / Resume / Reset / EStop / CurrentState | 第 5 节 IFlow 契约表已定义「流程层对外的唯一门面」；ponytail 不造重复接口 |
| X4 | 不新增 Devices 门面类型，由 `Framework.Core/CompositionRoot.Get(Type)` 承担 | 第 7 节折中表「按接口从容器取，效果一样」；3.2 把组合根归 Core |

**X 轮完成态**：当时 14 个 .cs，契约表 8 行接口 + IHostContext 宿主上下文全部有落点；当时 csproj 登记 14 个 Compile 项（Z 轮后为 18 个，见第 12 节）。`Device.Template.csproj` 移除 `Config\AxisConfig.cs` 编译项。
**仍不能确定**：SDO 地址表与 CiA402 适用性、DriveState 与本项目状态字吻合度、AxisDriveType 厂商型号、Ratio 量纲、Torque 单位与换算、B17 / B27 数值；真实编译未做。依据：Fly 2026-12-28 指令；v2.0 第 2 / 3.2 / 5 / 7 / 11.6 / 11.7 / 14 节。

| 2026-12-28 | Y1–Y6 抽象层职责收口（Core 基础设施） | 按第 2 节职责表与 3.2 补齐 Framework.Core：新增 RuntimeData / EventBus / CommandQueue / RuntimeState 四个 .cs，CompositionRoot 接线 Send 并注册三个单例；抽象层接口项目仍 14 个 .cs，Core 由 6 增至 10 个 | Fly 本轮指令「所有抽象层，继续完善」+ v2.0 第 2 / 3.2 / 7 / 10 / 11.5 / 14 节 | ① docs HTML ② 项目 md ③ 功能 md |


## 11. Y 轮对本层的影响（2026-12-28）

Y1–Y6 只补 `Framework.Core` 的运行时数据区 / 事件总线 / 命令队列 / 状态字，`RuntimeData` 引用本层 `AxisFeedback` 与本层 `RuntimeState`（Y 轮时位于 Core，AA7 已上移），`Framework.Core` 引用 `Framework.Abstraction` 方向不变；**Y 轮本层 14 个 .cs 未改任何一行**（Z 轮新增 4 个接口契约，见第 12 节）。依据：v2.0 第 2 / 3.2 / 11.8 节。

## 12. Z1–Z8 对本层的影响（2026-12-28）

Fly 五问答复后，第 10 节剩余横切服务的**接口契约**按 K5 裁决落本层（本层无任何 ProjectReference，是最底层，实现放 `Framework.Core`，不形成循环引用）：

| 文件 | 成员 / 形态 | 依据 |
|---|---|---|
| `IConfigStore.cs` | `string Read(string name)` / `void Write(string name, string text)` | 第 10 节「配置与持久化」、B11 固化（JSON 配置）；`ponytail:` 文本存取不解析 JSON，内容解释归调用方 |
| `ILogService.cs` | `Info` / `Warn` / `Error` / `Alarm` / `Operation` | 第 10 节「日志与报警」、B14、B12「记人记时」；保留周期可配但不臆造数值 |
| `IAuthService.cs` | `UserRole`（同文件，Operator / Engineer / Admin）、`CurrentUser` / `CurrentRole` / `Login` / `HasPermission` / `Logout` | 第 10 节「权限与审计」、B12 三级权限；不臆造密码 / 账号表 |
| `ITraceStore.cs` | `void Append(string sn, string step, string value, string result)` / `string[] Read(string sn)` | 第 10 节「数据追溯：按 SN 可查全过程」；CSV 全表扫描属技术推断（K6） |

本层 14→**18** 个 .cs，csproj 登记 18 个 Compile 项；X1–X4 的 14 个文件本轮**未改任何一行**。`IMesClient` 保留不动（Fly 第 4 条「MES 先不做」是不实现，不是删接口）。表现层第一步定调「先做接口契约」（`IPluginView` / `PluginManifest` / `ILocalization`），本轮不写表现层 .cs（撞 B5 / B43 / B44 复核项）。**仍不能确定**：真实编译未做、有无编译告警；B17 / B27 数值、B5 授权。依据：Fly 2026-12-28 五问答复；v2.0 第 2 / 3.2 / 7 / 10 / 13 / 14 节；11.9 节 K1–K6 / Z1–Z8。

| 2026-12-28 | Z1–Z8 基础设施横切服务落地 | 按 Fly 五问答复做第 10 节剩余横切服务的接口契约 + 最小实现：Abstraction 新增 4 个接口（14→18）、Core 新增 4 个实现（10→14）、CompositionRoot 注册 4 个单例；B11 冲突检测 K1–K6 完成，介质固化为 JSON 配置 + CSV 过程数据、数据库暂不启用，B11 转 Fly 确认（决策状态 4→5 / 39→38）；MES / 表现层 .cs / 数据库仍不做 | Fly 本轮五问答复 + v2.0 第 2 / 3.2 / 7 / 8 / 10 / 13 / 14 节 + 11.9 节 B11 冲突检测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | AA1–AA7 表现层接口契约落地 | 按 Fly「全部按照推荐实现，sunnyUI 可以用，许可我自行搞定」落 4 类契约（IPluginView / PluginManifest / ILocalization / IViewSlot 放 Framework.Abstraction，18→23 个 .cs），RuntimeState 由 Core 上移 Abstraction（Core 14→13）；B43 取 ③、B5 转 Fly 确认（0.2 决策状态 5→7 / 6→4）；只落契约不写实现、不引入 SunnyUI；全库 33→37 个 .cs，HTML 新增 11.10 节（18 图 / 75 表） | Fly 本轮指令 + v2.0 第 2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.10 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | BB1–BB7 阶段 A 插件发现与生命周期落地 | 按 Fly「全部按照推荐先做一版出来」落 `Framework.Core/ModuleCatalog.cs`（3.4 / B49① 共用类型发现）与 `Framework.UI.Shell/PluginManager.cs`（4.4 表五阶段的非窗体装配逻辑）；Core 13→14、UI.Shell 0→1、全库 37→39 个 .cs，9 个 csproj 结构不变；Fly 确认多语言**不做热重载、重启后切换可接受**，B31 修订并转 Fly 确认（0.2 状态 7→8 / 38→37），`ILocalization` 契约签名不变；HTML 新增 11.11 节（18 图 / 78 表） | Fly 本轮指令 + v2.0 第 0.2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.11 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | CC1–CC10 流程层契约与 FlowManager 调度骨架落地 | 按 Fly 自主推进授权一次做完 `Framework.FlowEngine` 阶段，新增 `IFlow` / `IStep` / `IStepContext` / `MaterialContext` / `LocalState` / `StationFlow` / `FlowManager` 共 7 个 .cs（0→7），全库 39→46 个 .cs，9 个 csproj 结构不变；`FlowManager` 实现 `IFlow` 门面与 `IWorkerLoop`（Name = `FlowScan`），统一 tick 消费 `CommandQueue`、按 T3 读 `RuntimeFlags.EstopInterlock` 收尾、状态汇总写 `RuntimeData` 与 `EventBus`；`WaitFor` 非阻塞；BB6 的 FlowManager 类型阻塞解除但接线按 Q3 留后；0.2 决策状态不变（8 / 37 / 4）；HTML 新增 11.12 节（18 图 / 81 表） | Fly 本轮指令「好的，继续做」+ 上一轮自主推进授权 + v2.0 第 3.2 / 3.3 / 5.1 / 5.2 / 5.5 / 6 / 9 / 11.2 / 11.5 / 14 节 + 11.12 节 | ① docs HTML ② 项目 md ③ 功能 md |

## 13. AA1–AA7 表现层接口契约落地（2026-12-28）

**本目录 18→23 个 .cs**：新增 `IPluginView.cs` / `PluginManifest.cs`（含 `MountTarget` 枚举）/ `ILocalization.cs` / `IViewSlot.cs`，并从 `Framework.Core` 上移 `RuntimeState.cs`（命名空间改 `Framework.Abstraction`，枚举取值不变）。依据：Fly「全部按照推荐实现，sunnyUI 可以用，许可我自行搞定」；v2.0 第 2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节与 HTML 11.10 节。

- **AA2 / AA3**：接口与纯数据放本层（沿用 11.9 节 K5），`IViewSlot.Container` 用 `object` 传递、UI 层自行转换为 `Control`，本层**不引用** `System.Windows.Forms`（`ponytail:` 刻意简化）。
- **AA4**：`IPluginView.OnStateChanged(RuntimeState state)` 复用五态枚举，不新造 `GlobalStateWord`；`IHostContext` 签名不变。
- **AA7**：`RuntimeState` 上移是本层引用该枚举的必要前提，否则形成 `Abstraction → Core` 循环；`Framework.Core/RuntimeData.cs` 已有 `using Framework.Abstraction;`，无需改动。
- **AA5 / AA6**：只落契约，不写实现类、不碰 UserControl / .resx / 设计器、不实现 PluginManager、**不引入 SunnyUI**（B5 授权由 Fly 自行搞定，商用条款细节框架侧不能确定）。
- **仍不能确定**：B17 / B27 数值、B34 安全、B46 措辞歧义、B31 语言包格式、真实编译有无告警（编译命令此前被执行环境 LOLBin 策略拦下，本轮未重试等价命令）。

**BB7 注释同步**：`ILocalization.cs` 与 `IPluginView.cs` 仅中文注释改为「启动时选定、重启生效 / 挂载时调用一次」，**接口签名一个成员都不改**；本层仍 23 个 .cs。依据：11.11 节 BB7。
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
