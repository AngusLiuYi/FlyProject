# FlyProject —— 通用设备程序框架

> **全局硬规则（Fly 于 2026-12-19 确立、2026-12-21 增补第 4 条，所有文件、所有后续改动一律适用）**
>
> 1. **三处同步、实时更新**：后续改动 / 更新程序，必须先同步修改 ① `docs/通用设备程序框架_架构设计_v2.0_正式版.html` ② 根目录项目 md ③ 对应文件夹的功能 md。用于其他同事 / AI 接手时不断档。
> 2. **人类可看懂、可维护**：不得为炫技使用过于复杂的语法。
> 3. **功能实现前先问**：每个功能实现前至少向 Fly 提出 3 个以上问题，明确意图与本次改动可能涉及的风险关联，得到答复后再动手。
> 4. **代码遵循 ponytail 约束**（2026-12-21 增补）：YAGNI、stdlib 优先、不写未被要求的抽象与「以后用得上」的脚手架、删除优先于增加；**尽可能简洁，避免不必要的代码段**。刻意简化处用 `ponytail:` 中文注释标明。

## 当前状态

**当前进度（2026-12-31，OO 轮）：9 个 csproj / 68 个 .cs，既定路线前 5 段已落地（抽象层、Core 基座、流程骨架、功能块与多语言、仿真驱动与启动编排），HH 轮起示例流程把「配置 → 驱动 → 流程 → 线程 → 日志」纵向链路在仿真下走通、dotnet build 通过，II 轮引入 SunnyUI 3.10.0 并落 P01 主窗体 + P05 状态监控页，JJ 轮落 P14 登录与锁屏页 + P01 锁屏遮罩、KK 轮落 P11 报警横幅、LL 轮落 P01 手 / 自动切换按钮、MM 轮落 P06 日志报警页、NN 轮落 P13 关于 / 版本 / 授权页、OO 轮落 P09 系统设置的语言切换入口（其余 7 页未开始）；总览见 HTML 第 16 节。**依 Fly 2026-12-19 指令「可以开始生成文件架构占位，并生成 md 文档」建立；解决方案与 csproj 占位已开出（Q2），最小模型、`Framework.Core/ThreadManager`（形态 B）、W1–W6 接口契约层均已落地；**2026-12-28 按 Fly「直接完成全部抽象层」收口 `Framework.Abstraction`（14 个 .cs），两处遗留复核项 X2 / X3 已拍板**；驱动、流程步、页面、五态状态机主循环、启动五阶段降级仿真等具体实现仍放最后。正式开项目、写第一个功能前，须按全局硬规则 3 先向 Fly 提出 3 个以上澄清问题。Core 侧运行时数据区 / 事件总线 / 命令队列 / 状态字同日按 Y1–Y6 补齐（`Framework.Core` 10 个 .cs），详见 HTML 11.8 节。**2026-12-28 Z1–Z8**：按 Fly 五问答复做第 10 节剩余横切服务的「接口契约 + 最小实现」——`Framework.Abstraction` 14→18 个 .cs、`Framework.Core` 10→14 个 .cs、全库 25→33 个 .cs；介质固化为 JSON 配置 + CSV 过程数据、数据库暂不启用，B11 由「按倾向定」转 Fly 确认；MES、表现层 .cs、数据库仍不做。B11 冲突检测 K1–K6 与 Z 轮裁决详见 HTML 11.9 节。 **2026-12-28 AA1–AA7**：表现层第一步按「全部按推荐」落 4 类接口契约（IPluginView / PluginManifest / ILocalization / IViewSlot 放 Abstraction），RuntimeState 由 Core 上移 Abstraction 避免循环引用；抽象层 18→23、Core 14→13、全库 33→37 个 .cs；B43 取 ③、B5 转 Fly 确认（SunnyUI 可用、许可 Fly 自行搞定），0.2 决策状态 5→7 / 6→4；只落契约不写实现、不引入 SunnyUI。详见 HTML 11.10 节。 **2026-12-28 BB1–BB7**：按「全部按推荐先做一版」完成阶段 A——`Framework.Core/ModuleCatalog.cs`（3.4 / B49① 共用类型发现）与 `Framework.UI.Shell/PluginManager.cs`（4.4 表五阶段的非窗体装配）；Core 13→14、UI.Shell 0→1、全库 37→39 个 .cs，9 个 csproj 结构不变。同时 Fly 确认多语言**不做热重载、重启后切换可接受**，B31 修订并转 Fly 确认（0.2 决策状态 7→8 / 38→37），`ILocalization` 契约签名不变。详见 HTML 11.11 节（18 图 / 78 表）。 **2026-12-28 CC1–CC10**：按自主推进授权一次做完 `Framework.FlowEngine` 阶段（7 个 .cs，全库 39→46 个），`FlowManager` 实现 `IFlow` 门面与 `IWorkerLoop`（`FlowScan` 统一 tick），`WaitFor` 非阻塞；BB6 类型阻塞解除但接线按 Q3 留后；0.2 决策状态不变。详见 HTML 11.12 节（18 图 / 81 表）。 **2026-12-29 DD1–DD10**：按「继续做，汇报卡点」做 `Framework.Blocks`（6 个 .cs）与 `Framework.Localization`（1 个 .cs），全库 46→53 个；延时块非阻塞、参数不写死数值，`ILocalization` 实现不解析 B31 语言包格式；DD8 依赖方向裁决 `CompositionRoot` 不注册这两层实现（避免循环引用），装配归 3.3 启动五阶段按 Q3 留后；0.2 决策状态不变。详见 HTML 11.13 节（18 图 / 84 表）。 **2026-12-30 EE1–EE11**：按「继续制作，直到有需要我帮忙决策的再找我汇报」做 `Framework.Drivers` 仿真档 5 个 .cs（`DriverBase` / `VirtualAxis` / `VirtualIO` / `VirtualComm` / `DriverFactory` 含 `DriverConfig`），全库 53→58 个；B13 仿真驱动进初版落地、逐卡降级按 B3 / 图 14、不调 `Assembly.LoadFrom`、不编造厂商 SDK 与数值；`Device.Template/Program.cs` 在组合根注册 `LocalizationService` / `DriverFactory` / `FlowManager` / `PluginManager`，解除 DD8 注册卡点（Core 仍不改、无循环引用）；0.2 决策状态不变。**线程启动与启动五阶段编排需 B17 / B27 数值，词条装载需 B31 语言包格式，真实适配器需厂商 SDK 型号——这几项是待 Fly 决策的卡点**。详见 HTML 11.14 节（18 图 / 87 表）。 **2026-12-30 FF1–FF10**：按 Fly 四项决策（B17 / B27 统一配置读默认值、B31 语言包 CSV 双语、JSON 默认值、只开放仿真不引 SDK）落 <code>Framework.Core/RuntimeSettings.cs</code>、<code>Framework.Localization/LanguagePackLoader.cs</code>、<code>Device.Template/Startup.cs</code> 共 3 个 .cs（全库 58→61 个），新增 4 份默认配置文件（<code>RuntimeSettings.json</code> / <code>PluginManifest.json</code> / <code>Framework.csv</code> / <code>Project.csv</code>）；启动五阶段编排与 <code>FlowScan</code> 线程接线落地，B17 / B27 转 Fly 确认（0.2 状态 8→10 / 37 / 4→2，剩 B34 / B46）。<strong>配置内数值是仿真档默认初值、现场量产值仍不能确定</strong>；厂商真实适配器按 Fly 决策等项目落地再写。详见 HTML 11.15 节（18 图 / 90 表）。 **2026-12-31 GG 轮**：在权威 HTML 新增第 16 节，汇总既定开发路线（六段）、落地轮次时间线（建仓至 FF，.cs 0→61）、9 个项目进度总表、未完成清单（A 需 Fly 拍板 5 项 / B 按 Q3 留后 9 项 / C 不能确定 6 项）与下一步建议；并修正头部「未开解决方案、未写代码」与 note「共 5 项」两处过期表述、第 15 节补 git 提交记录；不改代码、不改决策，0.2 决策状态不变（10 / 37 / 2）。详见 HTML 第 16 节（18 图 / 118 表）。 **2026-12-31 HH 轮**：按 Fly「先通过 gittignore 净化仓库，然后继续制作」——① 新增 `.gitignore`，取消跟踪 `.vs` / `bin` / `obj` / `*.csproj.user` 共 147 个文件（跟踪文件 244→97），提交 `2b60828`；② `dotnet build DeviceFramework.sln` 首次真实编译通过（0 错 1 警告 `CS2008`，`Framework.UI.Standard` 无源文件），并修正 FF 轮 `LanguagePackLoader` 调不存在的 `ILocalization.Load` 的编译错误；③ 新增 `Device.Template/Flows/SampleStationFlow.cs`（示例工位 ST01 + 3 个示例步骤）并接通 `Startup` 阶段 3 / 4 与 `Program --demo`，仿真下走通「回零 → Auto → 到位 10 → Completed → Idle」（日志见 HTML 11.16 节 HH5）；全库 62 个 .cs，0.2 决策状态不变（10 / 37 / 2）。详见 HTML 11.16 节（18 图 / 118 表）。 **2026-12-31 II 轮**：按 Fly「1、使用sunnyUI 2、先有示例流程即可。继续做」——① SunnyUI 3.10.0（net472，GPL-3.0）放 `packages/SunnyUI.3.10.0/`，`UI.Shell` / `UI.Standard` / `Device.Template` 三个 csproj 直接 `Reference` + HintPath （NuGet PackageReference 在旧格式 csproj 下实测不通，CS0246），未用 `Assembly.LoadFrom`；② 新增 `Framework.UI.Shell/MainForm.cs`（P01 主窗体：顶栏 启动 / 停止 / 复位 + 状态灯 + 状态字、`UINavMenu` 导航、页面容器、底部状态条；订阅 `EventBus` 跨线程刷新，按钮只 `Send` 命令）与 `Framework.UI.Standard/StatusMonitorPage.cs`（P05 状态监控页：状态字 / 当前步号 / 当前产品 SN / 报警，自带 1 秒刷新）；③ `PluginManager` 增 `GetViews()` / `GetManifest()`；`PluginManifest.json` 加 1 条 P05 示例、`Framework.csv` 词条 11→19 条；`Program` 删 `--demo` 改 `Application.Run(MainForm)`；修复两处实测问题（Roslyn 不为未用到的 ProjectReference 生成 AssemblyRef → `Startup` 阶段 1 用 `typeof(StatusMonitorPage)` 预热程序集；`SetCompatibleTextRenderingDefault` 须在任何控件创建前调用）；④ 实测 `dotnet build` 0 错 0 警告，窗体挂载 1 页，外部 PostMessage 点「启动」走通 回零 → Auto → 到位 10 → Completed → Idle，关窗「宿主正常退出」；全库 64 个 .cs；B7 由 Fly 定「先有示例流程即可」（不做配置驱动）；0.2 决策状态不变（10 / 37 / 2）。详见 HTML 11.17 节（18 图 / 118 表）。

## 目录与文档地图

```
D:\Angus\GitHub\FlyProject\
├─ DeviceFramework.sln           【已开出】9 个 csproj 的解决方案（Q2）
├─ README.md                    项目入口 / 文档地图
├─ 项目说明.md                  项目级 md：全局硬规则、决策状态、接手指引
├─ 架构设计.md                  HTML → md 精要（章节索引 / 图 / 需复核）
├─ 文档同步规范.md              规则 1 的可执行流程与 checklist
├─ docs/                        【权威源】通用设备程序框架_架构设计_v2.0_正式版.html + docs.md
├─ Framework.Core/              组合根、对象注册表、事件总线、命令队列、状态字
├─ Framework.Abstraction/       接口契约 IAxis / IIO / IStation / IHostContext
├─ Framework.Drivers/           运控卡适配器 + DriverFactory
├─ Framework.Blocks/            IFunctionBlock + 标准块库
├─ Framework.FlowEngine/        FlowManager / StationFlow / 五态状态机 / 交接区
├─ Framework.UI.Shell/          P01 主框架、全局操作区、报警横幅、登录锁屏
├─ Framework.UI.Standard/       标准插件页 P02–P14（清单勾选）
├─ Framework.Localization/      ILocalization + 框架内置词条
└─ Device.Template/             【占位名】每台设备一个 exe 项目
   ├─ Config/                  SignalMap、DriverConfig、轴/IO 数量、Socket 地址
   ├─ Flows/                   各工位 StationFlow 实现
   ├─ Views/                   项目私有 UserControl（VS 设计器拖拽）
   ├─ Lang/<Culture>/          项目外挂语言包
   └─ Recipes/                 型号配方
```
> 目录结构**完全依据 v2.0 正式版第 3.2 节**「解决方案与项目结构（v2.0 定稿；已开出 sln 与 csproj 占位）」与第 12 节「以第 3.2 节为准」。`Device.Template` 是占位名，实际为 `Device.<设备名>`；**已按 Q2 开出 `DeviceFramework.sln` 与 9 个 csproj 占位**（.NET Framework 4.8），**已生成最小模型 9 个 .cs 文件**；**U1 首个实现落点 <code>Framework.Core/ThreadManager</code> 已落地**（IWorkerLoop / ThreadManager / RuntimeFlags，共 12 个 .cs；2026-12-21 V1–V7 拍板后 <code>ThreadManager.cs</code> 已改写为形态 B，文件数不变；<strong>2026-12-24 W1–W6</strong> 接口契约层一次定型，新增 9 个 .cs（共 21 个），具体实现仍放最后；<strong>2026-12-28 X1–X4</strong> 抽象层收口，<code>AxisConfig</code> 上移后抽象层 14 个 .cs、总数仍 21 个；<strong>2026-12-28 Y1–Y6 / Z1–Z8</strong> 后 Core 14 个 .cs、抽象层 18 个 .cs，全库共 33 个 .cs，详见 HTML 11.8 / 11.9 节；<strong>2026-12-28 AA1–AA7</strong> 后抽象层 23 个 .cs、Core 13 个 .cs，全库 37 个 .cs；<strong>2026-12-28 BB1–BB7</strong> 后 Core 14 个 .cs、UI.Shell 1 个 .cs，全库 39 个 .cs；<strong>2026-12-28 CC1–CC10</strong> 后 FlowEngine 7 个 .cs，全库 46 个 .cs；<strong>2026-12-29 DD1–DD10</strong> 后 Blocks 6 个 .cs、Localization 1 个 .cs，全库 53 个 .cs，详见 HTML 11.10 / 11.11 / 11.12 / 11.13 节；<strong>2026-12-30 EE1–EE11</strong> 后 Drivers 5 个 .cs，全库 58 个 .cs，详见 HTML 11.14 节；<strong>2026-12-30 FF1–FF10</strong> 后 Core 15 个 .cs、Localization 2 个 .cs、Device.Template 2 个 .cs，全库 61 个 .cs，详见 HTML 11.15 节）。

每个文件夹内有一份**与文件夹同名的 md**（如 `Framework.Core.md`、`Config.md`、`docs.md`），内容包含：本目录定位、对应 v2.0 正式版的章节号与原样契约表、实现约束、变更记录。

## 三处同步（规则 1 的落点）

| 处 | 文件 | 作用 |
|---|---|---|
| ① 架构 HTML | `docs/通用设备程序框架_架构设计_v2.0_正式版.html` | 架构权威源，含 18 图 / 118 表 / 决策总表 |
| ② 项目 md | `README.md` / `项目说明.md` / `架构设计.md` / `文档同步规范.md` | 项目级全局信息、规则、决策状态 |
| ③ 功能 md | 各文件夹 `<文件夹名>.md` | 该部分程序功能的约定与变更记录 |

**后续改动 / 更新程序，必须先同步修改这三处**，再动代码。流程与 checklist 见 `文档同步规范.md`。

## 轴控参考（2026-12-19 归档）

`docs/` 的 HTML 第 8 节末已归档对 `D:\Angus\GitHub\DhProductCtrlDemo\...\ParentAxisMontion.cs` 的分析：
**实例化时明确**（卡号 / 从站号 / 轴号 / 减速比等，落 `Device.Template/Config/` 的 `AxisConfig`）与
**实时调用**（SDO 读写、力矩 / 速度反馈、402 状态机反馈等，落运行时数据区与驱动层；T5 统一力矩口径）的边界，
以及三处不能照搬的冲突（阻塞等待、地址硬编码、C# 9+ 语法）。**本轮未改任何代码**。

## 引用源

- 本目录全部结构与契约来自 `通用设备程序框架_架构设计_v2.0_正式版.html`（v2.0 正式版，**唯一权威源位于本项目 `docs/`**；工作区 `程序/框架/` 那份已按 Q1 删除），其引用源见该文件第 15 节。
- 三条全局硬规则来自 Fly 2026-12-19 输入原文。
- 目录树之外的任何内容（.NET 版本、SDK、点号、数值）**不能确定**，见 `架构设计.md` 第 4 节。

---

## 变更记录

| 日期 | 版本 | 变更内容 | 依据 | 同步了哪三处 |
|---|---|---|---|---|
| 2026-12-19 | 占位初建 | 建立目录占位与全部 md 文档；**不含任何程序代码** | v2.0 正式版 | ① docs HTML ② 项目 md ③ 15 份功能 md |

| 2026-12-19 | 占位→开项目 | md 改为与文件夹同名；开出 DeviceFramework.sln 与 9 个 csproj 占位；工作区 HTML 源按 Q1 删除；HTML 与项目 md 同步 | Fly 本轮答复（命名规则 / Q1 / Q2 / Q3 / Q4） | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 最小模型 | 生成最小模型（5 个接口契约 + 3 个核心骨架 + Program.cs）；csproj 登记 Compile 项；确立英文命名 / 中文注释约定 | Fly 本轮指令「先直接生成最小模型，不需要询问我」 | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 轴控参考分析 | 归档 DhProductCtrlDemo/ParentAxisMontion.cs 的「实例化配置 vs 实时调用」边界、与本项目三处冲突及不能确定项；**未改任何代码** | Fly 本轮输入 + 参考文件 ParentAxisMontion.cs / LtdmcMontion.cs / FrmLoadCard.cs / GVL.cs | ① docs HTML ② 项目 md ③ 功能 md |

| 2026-12-19 | 文档修复与编译实证 | 修复本文档被误覆盖；依据 VS 生成产物确认最小模型编译成功；图表数同步为 18 图 / 54 表 | 本机 bin/obj 产物时间戳（16:13）与源码时间戳（16:01） | ① 项目 md ② 本功能 md（功能 md 内容未变，未加行） |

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
