# 框架核心 / 组合根 —— 功能说明

> **全局硬规则（Fly 于 2026-12-19 确立、2026-12-21 增补第 4 条，所有文件、所有后续改动一律适用）**
>
> 1. **三处同步、实时更新**：后续改动 / 更新程序，必须先同步修改 ① `docs/通用设备程序框架_架构设计_v2.0_正式版.html` ② 根目录项目 md ③ 对应文件夹的功能 md。用于其他同事 / AI 接手时不断档。
> 2. **人类可看懂、可维护**：不得为炫技使用过于复杂的语法。
> 3. **功能实现前先问**：每个功能实现前至少向 Fly 提出 3 个以上问题，明确意图与本次改动可能涉及的风险关联，得到答复后再动手。
> 4. **代码遵循 ponytail 约束**（2026-12-21 增补）：YAGNI、stdlib 优先、不写未被要求的抽象与「以后用得上」的脚手架、删除优先于增加；**尽可能简洁，避免不必要的代码段**。刻意简化处用 `ponytail:` 中文注释标明。

## 1. 本目录定位

组合根、对象注册表、事件总线、命令队列、状态字；一次性建立对象并注册，供各线程按接口取用。

**依据**：v2.0 正式版 3.2 / 7 / 10 / 11（章节号见 `docs/通用设备程序框架_架构设计_v2.0_正式版.html`）。以上为架构文档中的既定约定，不是程序事实；本目录当前**仅有占位 md，无任何程序代码**。

## 2. 当前状态

- 阶段：**项目骨架已建立**（依 Fly 2026-12-19 Q2 授权开出 sln）
- 代码：已生成最小模型 3 个骨架文件（ObjectRegistry / CompositionRoot / Host）
- 该目录**抽象层职责已落地（Y1–Y6，2026-12-28）；Z1–Z8 补齐横切服务最小实现（2026-12-28）；AA7 移出 RuntimeState 后共 13 个 .cs**；驱动 / 流程 / 页面 / 五态状态机主循环 / 启动五阶段降级仿真仍按 Q3 放最后。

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

#### 依据：v2.0 正式版第 10 节（下表原样取自 HTML）

| 能力 | 内容 | 关键约定 |
|---|---|---|
| 运行时数据区 | 点位镜像、轴状态、设备状态字、当前步、报警表、产品上下文 | 单一真相源；UI 只读；跨线程用快照 / 读写锁 |
| 配置与持久化 | 点位表、配方、报警字典、用户权限、系统参数、DriverConfig | 介质已固化：配置 JSON 文件、过程数据 CSV 文件；SQLite / MySQL 暂不启用（2026-12-28 Z 轮，见 HTML 11.9 节）。改配方必须留修改日志 |
| 日志与报警 | 运行日志、操作日志、报警历史、报文日志 | 分级、按天滚动、保留周期可配；报警字典带码 / 等级 / 文案 / 处理指引 / 触发与恢复 |
| 事件总线 / 命令队列 | 状态变更、报警、IO 变化、当前步、报文 | 下层发事件，上层订阅；页面退订要彻底；命令队列串行消费 |
| 权限与审计 | 操作员 / 工程师 / 管理员 | 按钮可用性按角色；强制 IO、改点位、复位、补传全部记人记时 |
| 数据追溯 | 每片产品的 SN、每步判定、原始值、报警、MES 回执 | 按 SN 可查全过程；这是验收争议时唯一能自证的数据 |
| MES 对接 | 上传、查询、失败队列、补传 | 可选插件（B15），接口留在抽象层；2026-12-28 Z 轮：本轮不实现。补传介质留空 |
| 异常与联锁 | 驱动断线、步超时、安全信号 | 统一在流程层判定，路由到「报当前步 / 停整机 / 通知上下游」 |

#### 依据：v2.0 正式版第 11 节（下表原样取自 HTML）

| 线程 | 职责 | 周期 / 触发 | 禁止事项 |
|---|---|---|---|
| UI 线程 | 页面刷新、接收操作 | 事件驱动，高频数据节流合并 | 读卡、发指令、阻塞等待、写实时数据区 |
| 流程扫描线程（1 条） | 推进工步、判定条件、发命令 | 固定扫描周期 待确认：周期值 | 开子线程、阻塞延时、直接改控件 |
| IO 采集线程 | 轮询 DI/DO、轴状态、位置 | 固定周期，写点位镜像 | 做业务判定（判定归流程层） |
| 通讯线程 / 线程池 | Socket、MES、视觉、仪表收发 | 事件 / 心跳驱动 | 直接改流程状态，一律回事件或结果队列 |
| 日志与追溯 | 异步落盘 | 队列消费 | 同步写盘阻塞扫描线程 |

## 5. 轴控参考对应（2026-12-19 归档）

参考 `AxisActStruct`（Name / AxisMachine / AxisState / Position / Velocity / Torque / ErrorCode / StatusStr / IsStopping）
与 `AxisStateActionEvent`：本项目对应**运行时数据区的轴状态快照** + 事件总线广播，UI 只看快照、不读卡。
参考项目用 `GVL.AxisMontions` 静态数组 + 全局轮询任务持有轴对象；本版按 B2 / B3 走**组合根 + 对象注册表**，不采用全局静态数组。

## 4. 实现约束

- 遵守全局硬规则 2：代码以人类可读、可维护为先，不使用炫技式复杂语法。
- 层间依赖只能向下；反向更新走事件总线 / 命令队列（v2.0 正式版第 2、11 节）。
- 具体数值（周期、去抖、点号、超时）在 v2.0 正式版第 14 节仍标为**不能确定 / 需复核**，实现时不得臆造。

---

## 6. A3 / T1–T6 线程模型落点（2026-12-19 定稿）

- **T1 定稿**：`ThreadManager` 归本层（与组合根 / 对象注册表同层），管的是**受控专用 Thread 集合**（不用 .NET `ThreadPool`）；统一 `StartAll` / `StopAll` 与**线程优先级**。**不强制上位机达到 1 / 2 / 4 ms**，DC 档位只作优先级参考，具体优先级取值留白。
- 启动顺序接 v1.1 启动五阶段之后，正常停止按逆序；**T3 定稿：急停时只置联锁标志、由流程层收尾，ThreadManager 不执行 `StopAll`**；急停 DI 按 B18 只做联锁 / 记录 / 报警，安全由硬切 STO 保证。
- UI 线程是 `Application.Run` 的 STA 消息循环，**不进池**；线程只写运行时数据区快照，UI 只读。
- **A6 / T5 定稿**：轴状态快照常用三项 = Position / Velocity / **Torque（力矩）**；统一使用力矩反馈，与参考 Demo 的 `AxisActStruct` 一致；其余字段按需专门读取，不进周期刷新。上一版「电流 / Current」表述作废。
---

## 7. U1 首个实现落点：ThreadManager（2026-12-19）

本目录是 U1 指定的首个实现落点，新增 3 个 .cs：

| 文件 | 作用 | 依据 |
|---|---|---|
| `IWorkerLoop.cs` | 接口 `Name` + `DoWork()`；工作循环实现它，由外部手动加入队列 | U4 |
| `ThreadManager.cs` | 一条受控总线程遍历队列快照逐个 `DoWork()`；`Add` / `Count` / `Start` / `Stop` / `IsRunning` / `SetPriority` | U4 / T1 / T3 / T4 |
| `RuntimeFlags.cs` | 全局联锁标志 `public static volatile bool EstopInterlock` | U5 |

- **U4 形态**：接口 → 手动 `Add` 进 `List<IWorkerLoop>` → 总线程循环遍历快照调用；遍历前复制快照，单个循环异常 try / catch 隔离，不终止总线程。
- **T1**：`SetPriority(ThreadPriority)` 体现优先级；DC 1 / 2 / 4 ms 档位只作优先级参考，不强制对齐几毫秒；循环间隔 `intervalMs` 由构造参数传入，**数值属 B17 / B27 留白，不臆造**。
- **T3 安全边界**：急停**不调用** `Stop()`，只置 `RuntimeFlags.EstopInterlock`，由流程层扫描中读取后收尾；`Stop()` 仅用于正常停止 / 退出。
- **T4**：485 IO 的具体实现及实例化由项目配置管，本类只管 `Add` 后的调用。
- **U2**：泛型、lambda 可以使用；本批代码仍取简，未刻意引入。
- **待复核（不能确定）**：U4「一条总线程遍历队列」与 T1「受控专用 Thread 集合」字面的差异，本版按 U4 字面落地并在 HTML 11.3 节 warn 留痕；若本意为每个工作循环独立 Thread，需回编号改定稿。
- 当前 `Host.Run()` **未接入** ThreadManager（启动五阶段后由组合根 Add 并 Start），保持「具体实现放最后」的渐进顺序。
- **2026-12-21 形态重新打开**：Fly 提出单总线程队头阻塞担忧，倾向「每个工作循环独立 Thread、受 ThreadManager 控」。本文件对应代码**暂不改动**，`ThreadManager.cs` 仍为形态 A；U4 定稿状态在 HTML 11.3 节已改回待拍板，对比与待拍板项见 11.4 节。新增硬规则 4（ponytail）同样适用于后续改写：以改本文件对应代码为主，不新开文件、不加未被要求的抽象。

## 8. V1–V7 定稿后的形态 B 落点

`ThreadManager.cs` 已按 11.5 节改写：私有 `WorkerEntry` 持有 Thread + intervalMs + priority；`ThreadManager(int stopTimeoutMs)`、`bool Add(IWorkerLoop, int, ThreadPriority)`（白名单 + 重名校验）、`void SetPriority(string, ThreadPriority)`、`Start()` 各起一条 Thread、`Stop()` 逆序逐条 Join。`IWorkerLoop.cs` 仅同步中文注释，接口成员不变；`RuntimeFlags.cs` 不动。急停仍按 T3 只置联锁标志。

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


## X4 对本层的影响（2026-12-28）

图 14 的 Devices 门面按第 7 节折中表「`Devices.Axis(n)` / 按接口从容器取，效果一样」由现有 `CompositionRoot.Get(Type)` 承担，不新增类型（硬规则 4 ponytail）；3.2 已把组合根与对象注册表归本层。X 轮当时运行时数据区、事件总线、命令队列仍按 Q3 放最后、未改任何 Core 下的 .cs；**该状态已由下方第 10 节 Y1–Y6（2026-12-28 同日）取代**，Devices 门面结论本身不变。依据：v2.0 第 3.2 / 7 / 11.7 / 11.8 节。

| 2026-12-28 | Y1–Y6 抽象层职责收口（Core 基础设施） | 按第 2 节职责表与 3.2 补齐 Framework.Core：新增 RuntimeData / EventBus / CommandQueue / RuntimeState 四个 .cs，CompositionRoot 接线 Send 并注册三个单例；抽象层接口项目仍 14 个 .cs，Core 由 6 增至 10 个 | Fly 本轮指令「所有抽象层，继续完善」+ v2.0 第 2 / 3.2 / 7 / 10 / 11.5 / 14 节 | ① docs HTML ② 项目 md ③ 功能 md |


## 10. Y1–Y6 抽象层职责收口（2026-12-28）

Fly「所有抽象层，继续完善」。依据第 2 节职责表（抽象层含「组合根与生命周期、实时数据区」；运行时数据区为「点位镜像、轴状态、产品上下文、报警表的单一真相源」，禁止被 UI 直接写、被多个线程无锁写）、3.2（本目录 = 组合根、对象注册表、事件总线、命令队列、状态字）、第 10 节、11.5 V5 / V6。

| 文件 | 作用 | 约定 |
|---|---|---|
| `RuntimeData.cs` | 运行时数据区 | 点位镜像 `Dictionary<string,bool>`、按轴号 `AxisFeedback`、`State` / `CurrentStep` / `CurrentProductSn`、报警表；`lock` + 快照，UI 只读；`ponytail:` 用 BCL `lock` 与字典副本，不上 `ReaderWriterLockSlim`（11.5 V5 不新建并发框架） |
| `EventBus.cs` | 事件总线 | `Subscribe(topic, handler)` / `Unsubscribe` / `Publish`；发布前复制订阅者快照；`IHostContext.StateChanged` 为 X 轮已定型的插件契约，不动；Publish 不吞异常，由发布线程 try/catch 隔离 |
| `CommandQueue.cs` | 命令队列 | `Enqueue` / `TryDequeue` / `Count`，`lock` 串行消费；**不自带消费线程**（线程归 ThreadManager，V6），消费与校验由流程层落点执行 |
| `RuntimeState.cs` | 状态字 | `Idle/Auto/Pause/Fault/Resetting` 五态取值（第 5 节图 9 / 5.1 表、5.2 表），`Manual` 为旁路不进状态字；**只定义取值与存储，状态机主循环归 `Framework.FlowEngine`** |

`CompositionRoot.cs` 本轮改动：构造注册 EventBus / CommandQueue / RuntimeData 三个单例（第 7 节「只在启动一处集中 new」），`Send()` 由占位改为投递到 CommandQueue；`StateChanged` / `RaiseStateChanged` / `Get` / `Register` 签名不变。`Host.cs` / `ObjectRegistry.cs` / `ThreadManager.cs` / `IWorkerLoop.cs` / `RuntimeFlags.cs` 未改。csproj 新增 4 个 Compile 项（共 10 个）。

**仍不能确定**：真实编译未做，不能确定有无编译告警；所有具体数值（扫描周期、去抖、点号、超时、线程优先级、stopTimeoutMs）属 B17 / B27 留白，未编造。依据：v2.0 第 2 / 3.2 / 3.3 / 5 / 7 / 9 / 10 / 11.2 / 11.5 / 11.8 / 14 节。

## 11. Z1–Z8 基础设施横切服务最小实现（2026-12-28）

Fly 五问答复：范围取 A（第 10 节剩余横切服务）、接口契约 + 最小实现、B11 固化、MES 不做 / 权限与日志要做 / 暂不做数据库 / csv、json 为首要、表现层先做接口契约。B11 冲突检测 K1–K6 见 HTML 11.9 节。

| 文件 | 作用 | 约定 |
|---|---|---|
| `ConfigStore.cs` | `IConfigStore` 最小实现 | 按 `Config/<name>.json` 读写文本，`lock` 保护；`ponytail:` 不解析 JSON、不引入第三方库；B8 修改留痕由 `LogService.Operation` 承担；OO 轮 `Write` 改 `new UTF8Encoding(false)` 无 BOM 写出（原 `Encoding.UTF8` 会加 BOM） |
| `LogService.cs` | `ILogService` 最小实现 | 按天一个 CSV 追加「时间 / 级别 / 来源 / 内容」，`lock`；B14 保留周期可配但**不臆造数值**，本轮不做自动清理 |
| `AuthService.cs` | `IAuthService` 最小实现 | 内存态三级角色，登录记一条操作日志；B12 未定义认证方式，不臆造密码 / 账号表；「记人记时」复用 `LogService` |
| `TraceStore.cs` | `ITraceStore` 最小实现 | 追加 CSV「时间 / SN / 步 / 原始值 / 判定」，`Read(sn)` 全表扫描过滤（K6 技术推断）；MES 回执列本轮留空不写 |

`CompositionRoot.cs` 本轮改动：构造再注册 4 个单例（第 7 节「只在启动一处集中 new」），`Get` / `Register` / `Send` / `StateChanged` 签名不变；X4「Devices 门面由 `CompositionRoot.Get(Type)` 承担」不变。介质为 JSON 配置 + CSV 过程数据 / 日志 / 追溯，**不引入数据库与第三方 JSON 库**（ponytail / B11 固化）。本目录 10→**14** 个 .cs，csproj 登记 14 个 Compile 项。

**本轮不做**：MES 实现、数据库、异常与联锁（第 10 节「统一在流程层判定」）、五态状态机主循环、启动五阶段降级仿真、表现层 .cs。**仍不能确定**：真实编译未做、有无编译告警；B17 / B27 数值、B34 安全、B5 授权、CSV 大数据量性能阈值（K6 为推断）。依据：Fly 2026-12-28 五问答复；v2.0 第 2 / 3.2 / 7 / 10 / 13 / 14 节；11.9 节。

| 2026-12-28 | Z1–Z8 基础设施横切服务落地 | 按 Fly 五问答复做第 10 节剩余横切服务的接口契约 + 最小实现：Abstraction 新增 4 个接口（14→18）、Core 新增 4 个实现（10→14）、CompositionRoot 注册 4 个单例；B11 冲突检测 K1–K6 完成，介质固化为 JSON 配置 + CSV 过程数据、数据库暂不启用，B11 转 Fly 确认（决策状态 4→5 / 39→38）；MES / 表现层 .cs / 数据库仍不做 | Fly 本轮五问答复 + v2.0 第 2 / 3.2 / 7 / 8 / 10 / 13 / 14 节 + 11.9 节 B11 冲突检测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | AA1–AA7 表现层接口契约落地 | 按 Fly「全部按照推荐实现，sunnyUI 可以用，许可我自行搞定」落 4 类契约（IPluginView / PluginManifest / ILocalization / IViewSlot 放 Framework.Abstraction，18→23 个 .cs），RuntimeState 由 Core 上移 Abstraction（Core 14→13）；B43 取 ③、B5 转 Fly 确认（0.2 决策状态 5→7 / 6→4）；只落契约不写实现、不引入 SunnyUI；全库 33→37 个 .cs，HTML 新增 11.10 节（18 图 / 75 表） | Fly 本轮指令 + v2.0 第 2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.10 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | BB1–BB7 阶段 A 插件发现与生命周期落地 | 按 Fly「全部按照推荐先做一版出来」落 `Framework.Core/ModuleCatalog.cs`（3.4 / B49① 共用类型发现）与 `Framework.UI.Shell/PluginManager.cs`（4.4 表五阶段的非窗体装配逻辑）；Core 13→14、UI.Shell 0→1、全库 37→39 个 .cs，9 个 csproj 结构不变；Fly 确认多语言**不做热重载、重启后切换可接受**，B31 修订并转 Fly 确认（0.2 状态 7→8 / 38→37），`ILocalization` 契约签名不变；HTML 新增 11.11 节（18 图 / 78 表） | Fly 本轮指令 + v2.0 第 0.2 / 3.2 / 3.4 / 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节 + 11.11 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-28 | CC1–CC10 流程层契约与 FlowManager 调度骨架落地 | 按 Fly 自主推进授权一次做完 `Framework.FlowEngine` 阶段，新增 `IFlow` / `IStep` / `IStepContext` / `MaterialContext` / `LocalState` / `StationFlow` / `FlowManager` 共 7 个 .cs（0→7），全库 39→46 个 .cs，9 个 csproj 结构不变；`FlowManager` 实现 `IFlow` 门面与 `IWorkerLoop`（Name = `FlowScan`），统一 tick 消费 `CommandQueue`、按 T3 读 `RuntimeFlags.EstopInterlock` 收尾、状态汇总写 `RuntimeData` 与 `EventBus`；`WaitFor` 非阻塞；BB6 的 FlowManager 类型阻塞解除但接线按 Q3 留后；0.2 决策状态不变（8 / 37 / 4）；HTML 新增 11.12 节（18 图 / 81 表） | Fly 本轮指令「好的，继续做」+ 上一轮自主推进授权 + v2.0 第 3.2 / 3.3 / 5.1 / 5.2 / 5.5 / 6 / 9 / 11.2 / 11.5 / 14 节 + 11.12 节 | ① docs HTML ② 项目 md ③ 功能 md |

## 13. AA7 状态字上移（2026-12-28）

`RuntimeState.cs` 由本目录移至 `Framework.Abstraction`，命名空间改 `Framework.Abstraction`、`Idle / Auto / Pause / Fault / Resetting` 五个取值不变；本目录 **14→13 个 .cs**，`Framework.Core.csproj` 删除对应 Compile 项，其余 13 个 .cs **未改任何一行**（`RuntimeData.cs` 已有 `using Framework.Abstraction;`）。

**原因**：AA4 把 `IPluginView.OnStateChanged(RuntimeState)` 落在抽象层，若枚举仍在本层会形成 `Abstraction → Core` 循环引用；与 X2 上移 `AxisConfig` 同理。本轮 Core 侧不新增类型、不改动组合根注册（AA5 只落契约）。依据：v2.0 第 2 / 3.2 / 11.8 / 11.10 节。**真实编译未做**，不能确定有无编译告警。

## 14. BB 轮：ModuleCatalog 落点（2026-12-28）

新增 `ModuleCatalog.cs`：按 3.4 / B49① 从 `AppDomain.CurrentDomain.GetAssemblies()` 的已加载程序集里发现实现接口的类型，**不调 `Assembly.LoadFrom`**；`Find<T>()` 返回类型列表，实例化与 `Enabled` 判定归 `PluginManager`（BB3，B21 双保险）。本目录 13→**14** 个 .cs，csproj 新增 1 个 Compile 项。B36 只保留 `Version` 字段比对，**不臆造框架版本号**。依据：v2.0 3.4 / 3.5 / 4.4 节、11.11 节 BB2 / BB3。

**CC 轮补充（2026-12-28）**：本目录 `CommandQueue` / `RuntimeFlags` / `RuntimeData` / `EventBus` / `IWorkerLoop` 的消费方已由 `Framework.FlowEngine/FlowManager.cs` 落地（统一 tick，`Name = "FlowScan"` 属 11.2 节白名单）；本轮**未改 Core 任何 .cs**，仍 14 个 .cs。急停按 T3 只置 `RuntimeFlags.EstopInterlock`、由流程层收尾，`ThreadManager.Stop` 仍仅用于正常停止。依据：11.12 节 CC7。
| 2026-12-29 | DD1–DD10 功能块层与多语言最小实现落地 | 按 Fly「继续做，汇报卡点」做 `Framework.Blocks` 6 个 .cs（`IFunctionBlock` / `FunctionBlockBase` / 时间类 / 逻辑类 / 流程辅助类 / `DataConvert`）与 `Framework.Localization/LocalizationService.cs` 1 个 .cs，全库 46→53 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；延时块非阻塞、参数不写死数值，`ILocalization` 实现不解析 B31 格式；DD8 依赖方向裁决 CompositionRoot 不注册这两层实现、装配按 Q3 留后；HTML 新增 11.13 节（18 图 / 84 表） | Fly 本轮指令「继续做，汇报卡点」+ 上一轮自主推进授权 + v2.0 第 0.2 / 3.2 / 3.3 / 3.4 / 4.7 / 6 / 8 / 11.11 / 11.12 / 14 节 + 11.13 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-30 | EE1–EE11 驱动层仿真适配器 + 宿主装配接线落地 | 按 Fly「继续制作，直到有需要我帮忙决策的再找我汇报」做 `Framework.Drivers` 5 个 .cs（`DriverBase` / `VirtualAxis` / `VirtualIO` / `VirtualComm` / `DriverFactory` 含 `DriverConfig`），全库 53→58 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；B13 仿真档落地、逐卡降级按 B3 / 图 14、不调 `Assembly.LoadFrom`（BB3）、不编造厂商 SDK 与数值；`Device.Template/Program.cs` 在组合根注册 `LocalizationService` / `DriverFactory` / `FlowManager` / `PluginManager`，解除 DD8 注册卡点（Core 仍不改）；线程启动与五阶段编排因 B17 / B27 数值留白留待 Fly 决策；HTML 新增 11.14 节（18 图 / 87 表） | Fly 本轮指令「继续制作，直到有需要我帮忙决策的再找我汇报」+ 自主推进授权 + v2.0 第 2 / 3.2 / 3.3 / 3.5 / 7 / 8 / 13 / 14 节 + 11.14 节 | ① docs HTML ② 项目 md ③ 功能 md |

**EE 轮补充（2026-12-30）**：`CompositionRoot` 本轮**一行未改**；Blocks / Localization / Drivers 的实现由
`Device.Template/Program.cs` 在宿主侧注册（EE9），未形成 Core 反向引用，11.13 节 DD8 裁决不变。
`ThreadManager` 当时仍未创建 / 未 `Add`：其 `stopTimeoutMs` / `intervalMs` / `priority` 属 B17 / B27 数值留白，
需 Fly 决策后接入（EE10）。依据：11.14 节。

**FF 轮状态（2026-12-30）**：本目录 **15 个 .cs**。新增 `RuntimeSettings.cs`（含 `SettingsJson`）：
统一从 `Config/RuntimeSettings.json` 读 B17 / B27 数值，缺键回退类内兜底初值；JSON 解析用 4.8 BCL
`JavaScriptSerializer`（`System.Web.Extensions`），**不引第三方 JSON 库**；`GetPriority` 按线程域名解析
`ThreadPriority`。`CompositionRoot` **仍一行未改**；`ThreadManager` 的创建、`Add` 与 `Start` 已由
`Device.Template/Startup.cs` 阶段 5 按统一配置完成（FF7），Core 只提供类型与工具，不自行启动线程。
**配置内数值是仿真档默认初值、现场量产值仍不能确定**，依据 11.15 节 FF2 / FF8。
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
