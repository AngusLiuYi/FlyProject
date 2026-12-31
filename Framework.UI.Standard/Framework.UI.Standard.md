# 表现层 / 标准插件页 —— 功能说明

> **全局硬规则（Fly 于 2026-12-19 确立、2026-12-21 增补第 4 条，所有文件、所有后续改动一律适用）**
>
> 1. **三处同步、实时更新**：后续改动 / 更新程序，必须先同步修改 ① `docs/通用设备程序框架_架构设计_v2.0_正式版.html` ② 根目录项目 md ③ 对应文件夹的功能 md。用于其他同事 / AI 接手时不断档。
> 2. **人类可看懂、可维护**：不得为炫技使用过于复杂的语法。
> 3. **功能实现前先问**：每个功能实现前至少向 Fly 提出 3 个以上问题，明确意图与本次改动可能涉及的风险关联，得到答复后再动手。
> 4. **代码遵循 ponytail 约束**（2026-12-21 增补）：YAGNI、stdlib 优先、不写未被要求的抽象与「以后用得上」的脚手架、删除优先于增加；**尽可能简洁，避免不必要的代码段**。刻意简化处用 `ponytail:` 中文注释标明。

## 1. 本目录定位

标准插件页 P02–P14，由 PluginManifest 清单勾选；提供主题规范约束与命名插槽，供项目私有页注入。

**依据**：v2.0 正式版 3.2 / 4.3 / 4.5 / 4.6（章节号见 `docs/通用设备程序框架_架构设计_v2.0_正式版.html`）。以上为架构文档中的既定约定，不是程序事实；本目录自 II 轮（2026-12-31）起有 P05 状态监控页，JJ 轮（2026-12-31）加 P14 登录与锁屏页，现为 **5 个 .cs**（`StatusMonitorPage.cs`、`LoginPage.cs`、`LogAlarmPage.cs`、`AboutPage.cs`、`SettingsPage.cs`）。

## 2. 当前状态

- 阶段：**项目骨架已建立**（依 Fly 2026-12-19 Q2 授权开出 sln）
- 代码：**5 个 .cs** —— `StatusMonitorPage.cs`（II 轮，P05 状态监控）、`LoginPage.cs`（JJ 轮，P14 登录与锁屏，`FW.P14.Login`）、`LogAlarmPage.cs`（MM 轮，P06 日志报警，`FW.P06.LogAlarm`）、`AboutPage.cs`（NN 轮，P13 关于 / 版本 / 授权，`FW.P13.About`）与 `SettingsPage.cs`（OO 轮，P09 系统设置的语言切换入口，`FW.P09.Settings`）；均为 `UIUserControl` + `IPluginView`；csproj 引用 SunnyUI
- P05（II 轮）、P14（JJ 轮：登录 / 退出登录 / 锁屏，锁屏经 EventBus `UiLock` 通知 P01）与 P06（MM 轮：按天 CSV 日志列表 + 日期 / 级别 / 关键字筛选 + 导出需工程师及以上，报警历史取同一份日志的 `Alarm` 行）已落；P13（NN 轮：两列 `UIDataGridView`，程序 / 运行环境 / 当前语言 / 已加载程序集 / 已挂载插件版本 / 流程定义 · 配方 · 驱动 · 授权如实标未定义或未实现，0.0.0.0 显示「未设置」）已落；P09（OO 轮：只落 4.7 / BB7 已定清的语言切换入口——当前语言、语言下拉、保存（重启后生效），保存需管理员、不调 `SetCulture`、只改 `RuntimeSettings.json` 的 `Culture` 一个键、记 `Operation`；其余 5 项如实标未实现）已落；其余 7 个标准页（P02–P04、P07–P08、P10、P12）未做；B44 ② 控件命名约定仍未定。

## 3. 对应架构契约（摘自 HTML）

#### 依据：v2.0 正式版第 4.3 节（下表原样取自 HTML）

| 层 | 谁提供 | 能否拖选 | 作用 |
|---|---|---|---|
| ① 主题与布局规范 | 框架 | 否 | Theme、控件库、配色、字体、栅格、页面基类、全局按钮语义、报警横幅样式。锁死这一层，所有项目才「风格一致」。 |
| ② 标准插件库 | 框架 | 是 | P02–P14 的通用实现，项目按需勾选，不用每个项目重写。 |
| ③ 项目私有页 | 项目 | 是（登记到 Manifest） | 各项目不同的画面，但必须实现 IPluginView、用 IHostContext、遵循 ① 的主题与布局。 |

| 编号 | 页面 | 归属 | 可勾选 | 说明 |
|---|---|---|---|---|
| P01 | 主框架 Shell | 宿主固定 | 否 | 它是容器本身，勾掉就没地方挂页面；全局按钮区、状态条、导航都在这 |
| P02 | 主界面 | 标准插件 | 是 | Fly 明确点名「主界面也做插件」，按你的来 |
| P03 | 调试示教（轴控点动） | 标准插件 | 是 | Fly 点名；JOG / 回零 / 示教取点 |
| P04 | 点位 / 配方表单 | 标准插件 | 是 | 与 Recipes/ 配合，流程定义与配方分离继续有效 |
| P05 | 状态监控 | 标准插件 | 是 | 当前步 / 运行状态 / 循环时间 |
| P06 | 日志报警 | 标准插件 | 是 | 运行日志 + 报警历史 |
| P07 | IO 监控 | 标准插件 | 是 | Fly 点名；DI/DO 状态、强制、仿真；与 SignalMap 联动 |
| P08 | 通讯交互监控 | 标准插件 | 是 | 通道状态、原始帧、错误计数；解析器可插拔（v1.0 B16） |
| P09 | 系统设置与权限 | 标准插件 | 是 | 多语言切换入口放这里，状态栏加快捷入口（B38） |
| P10 | 生产统计与追溯 | 标准插件 | 是 | 按 SN 查过程数据 |
| P11 | 报警弹窗 / 横幅 | 宿主固定 | 否 | v1.0 定义为常驻顶部，不能勾掉 |
| P12 | MES 配置与补传 | 可选插件 | 是 | v1.0 B15 已定「可选插件」，现在归入可选类 |
| P13 | 关于 / 版本 / 授权 | 标准插件 | 是 | 显示框架版本、流程版本、插件版本 |
| P14 | 登录与锁屏 | 宿主固定 | 否 | 启动前置，权限与审计的入口，不能勾掉 |

| 字段 | 含义 | 说明 |
|---|---|---|
| PluginId | 插件唯一标识 | 如 FW.P03.JogTeach / PRJ.MeasureView |
| Source | 框架 / 项目 | 决定去哪个程序集找实现 |
| Enabled | 是否启用 | 「需要哪些拖哪些」的实际开关 |
| Order | 导航顺序 | 数值由项目定，本稿不给 |
| DockRegion | 主区 / 侧栏 / 弹窗 / 常驻条 | 布局位置；真要拖「位置大小」见 B29 |
| DisplayNameKey | 显示名的词条 Key | 不写死中文标题，导航文字才能跟着切语言 |
| Params | 页面私有参数 | 如默认显示哪几个轴、是否显示强制按钮 |
| RequiredRole / Visible | 权限与可见性 | 沿用 v1.0 权限分级（B12 待确认） |
| Version | 插件版本 | 用于与框架版本做兼容性校验（B36） |
| DefaultPage | 是否启动默认页 | 只能有一个 |

| 手段 | 约束 |
|---|---|
| 统一主题资源 | 颜色、字体、间距、圆角、控件样式由框架提供，插件与私有页只引用不自定义 |
| 统一页面基类 | 标题栏、按钮区、状态条、加载态、空态由基类生成，插件只填内容区 |
| 统一控件库 | 按钮、表格、指示灯、报警条用同一套；具体选型（含 SunnyUI 授权）不能确定，见 v1.0 |
| 布局栅格与停靠区 | 宿主只开放有限几个 DockRegion，防止私有页把界面撑乱 |
| 全局按钮语义表 | 启动 / 停止 / 复位 / 急停 / 手自动的前置条件与优先级，v1.0 已定义，插件不得另起一套 |
| 词条 Key 前缀 | 框架 F_ / 项目 P_<项目号>_，避免多语言词条冲突（第 5 节） |
| 挂载自检 | PluginManager 在校验阶段检查插件是否实现了 IPluginView、是否引用了主题资源；不合格跳过并报警 |

#### 依据：v2.0 正式版第 4.5 节（下表原样取自 HTML）

| 对象 | 装配方式 | 是否要重编译 |
|---|---|---|
| 框架标准页 P02–P14 | PluginManifest 清单勾选（Enabled / Order / DockRegion） | 否，改配置 |
| 项目私有页 | VS 设计器直接编辑拖拽 UserControl，实现 IPluginView，编译进 Views.dll | 是：控件布局、InitializeComponent、.resx 都要编译 |
| 拖拽设计器 | 不做（B29 已定），v1.2 第 3.4 节的「方案 B 二期」作废 | — |

| 步 | 动作 |
|---|---|
| 1 | 项目里新建 UserControl，用 VS 设计器拖控件、摆布局（原生 WinForm 体验，4.8 完全支持） |
| 2 | 实现 IPluginView：OnInit / OnActivate / ApplyLanguage / OnStateChanged / Dispose |
| 3 | 在 PluginManifest 登记 PluginId、DisplayNameKey、挂载目标（独立页或 SlotId） |
| 4 | 编译成 Views.dll，宿主启动时反射创建并挂到目标容器 |
| 5 | 改布局 → 重新编译 Views.dll → 停宿主 → 重启（同第 1 节的加载边界） |

| 读法 | 做法 | 框架要加什么 |
|---|---|---|
| ① 独立 Tab 页 | 私有页与 P02–P14 并列，挂进导航 | 几乎不用加，Manifest 登记即可 |
| ② 注入已有页面内部 | 标准页预留命名插槽，私有控件 Dock=Fill 塞进去（第 4 节） | 要加 IViewSlot 契约、SlotId 配置、尺寸自适应 |
| ③ 两者都要 | Manifest 里用「挂载目标」字段区分 | 两条路径并存，宿主按字段分派 |

#### 依据：v2.0 正式版第 4.6 节（下表原样取自 HTML）

| 成员 | 说明 |
|---|---|
| SlotId | 命名插槽标识，如 P02_MainContent；框架标准页声明自己开放哪些 Slot |
| Container | 宿主提供的容器控件（Panel 等），私有 UserControl 以 Dock=Fill 加入 |
| 一槽一控件 | 同一 Slot 同一时刻只挂一个控件，重复登记在启动校验阶段报错 |
| 状态条 / 报警横幅不开放 | 框架统一区域不允许私有页覆盖，保证风格一致（v1.2 第 3.5 节） |
| 尺寸自适应 | 容器尺寸变化时私有控件跟随；是否允许私有页指定最小尺寸 → 归 B43 一并确认 |

| 字段 | 含义 |
|---|---|
| MountTarget | Tab（独立页）/ Slot（注入） |
| SlotId | MountTarget = Slot 时填目标插槽名 |
| TargetPluginId | 目标标准页的 PluginId，用于校验 Slot 是否存在 |

| 方式 | 做法 | 代价 |
|---|---|---|
| ① 项目自己实现 | 私有页在 ApplyLanguage() 里手动给每个控件赋 Localize(key) | 简单直接，但控件多时繁琐、容易漏 |
| ② 框架按控件名自动套词条 | 约定「控件名 = 词条 Key 后缀」，宿主递归遍历控件树自动赋值 | 省事，但要定命名约定，且动态生成的控件处理麻烦 |
| ③ 私有页不参与多语言 | 项目私有页固定一种语言 | 最省事，但和「UI 多语言」整体目标不一致 |

## 4. 实现约束

- 遵守全局硬规则 2：代码以人类可读、可维护为先，不使用炫技式复杂语法。
- 层间依赖只能向下；反向更新走事件总线 / 命令队列（v2.0 正式版第 2、11 节）。
- 具体数值（周期、去抖、点号、超时）在 v2.0 正式版第 14 节仍标为**不能确定 / 需复核**，实现时不得臆造。

---

## 6. A6 落点（2026-12-19 确认）

轴控点动 / JOG 标准页显示 Position / Velocity / Torque（力矩）三项常用反馈（T5 统一力矩口径），数据来自运行时数据区快照（事件订阅刷新，不读卡）；其余轴状态字段作为备选，需要时专门去读取。页面刷新频率由 UI 侧节流合并决定，不进 ThreadManager 受控线程组。
---

## 7. U6 对 JOG 页的影响（2026-12-19，未改代码）

- 常用三项 = Position / Velocity / **Torque(double)**，显示到电机 JOG 页；其余字段按需专门读取，不进周期刷新（A6 / T5 / U6）。
- **Torque 单位与换算未给，不能确定**；UI 仍只读运行时数据区快照，不读卡、不发指令。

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

## 9. AA1–AA7 后的落点（2026-12-28）

表现层第一步按 Fly「全部按照推荐实现」只落**接口契约**：`IPluginView` / `PluginManifest`（含 `MountTarget`）/ `ILocalization` / `IViewSlot` 均在 `Framework.Abstraction`，**本目录仍为 0 个 .cs**（AA2 / AA5）。`Framework.Localization` 后续只放 `ILocalization` 实现与框架内置词条；`B43` 取 ③（Tab / Slot 按 Manifest 字段分派），`B44` 按 13 节 ①+②，`B5` SunnyUI 可用但本阶段不引入（许可 Fly 自行搞定）。

**仍不能确定**：B5 商用授权具体条款、B31 语言包格式、B17 / B27 数值、真实编译有无告警。实现类、UserControl / .resx / 设计器仍按 Q3 放最后；**PluginManager 已按 BB 轮阶段 A 落地（非窗体装配，见 11.11 节）**。依据：v2.0 第 4.4 / 4.5 / 4.6 / 4.7 / 13 / 14 节与 HTML 11.10 / 11.11 节。
| 2026-12-29 | DD1–DD10 功能块层与多语言最小实现落地 | 按 Fly「继续做，汇报卡点」做 `Framework.Blocks` 6 个 .cs（`IFunctionBlock` / `FunctionBlockBase` / 时间类 / 逻辑类 / 流程辅助类 / `DataConvert`）与 `Framework.Localization/LocalizationService.cs` 1 个 .cs，全库 46→53 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；延时块非阻塞、参数不写死数值，`ILocalization` 实现不解析 B31 格式；DD8 依赖方向裁决 CompositionRoot 不注册这两层实现、装配按 Q3 留后；HTML 新增 11.13 节（18 图 / 84 表） | Fly 本轮指令「继续做，汇报卡点」+ 上一轮自主推进授权 + v2.0 第 0.2 / 3.2 / 3.3 / 3.4 / 4.7 / 6 / 8 / 11.11 / 11.12 / 14 节 + 11.13 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-30 | EE1–EE11 驱动层仿真适配器 + 宿主装配接线落地 | 按 Fly「继续制作，直到有需要我帮忙决策的再找我汇报」做 `Framework.Drivers` 5 个 .cs（`DriverBase` / `VirtualAxis` / `VirtualIO` / `VirtualComm` / `DriverFactory` 含 `DriverConfig`），全库 53→58 个 .cs，9 个 csproj 结构不变、0.2 决策状态不变（8 / 37 / 4）；B13 仿真档落地、逐卡降级按 B3 / 图 14、不调 `Assembly.LoadFrom`（BB3）、不编造厂商 SDK 与数值；`Device.Template/Program.cs` 在组合根注册 `LocalizationService` / `DriverFactory` / `FlowManager` / `PluginManager`，解除 DD8 注册卡点（Core 仍不改）；线程启动与五阶段编排因 B17 / B27 数值留白留待 Fly 决策；HTML 新增 11.14 节（18 图 / 87 表） | Fly 本轮指令「继续制作，直到有需要我帮忙决策的再找我汇报」+ 自主推进授权 + v2.0 第 2 / 3.2 / 3.3 / 3.5 / 7 / 8 / 13 / 14 节 + 11.14 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-30 | FF1–FF10 统一配置默认值 / 双语 CSV 语言包 / 插件清单 / 启动五阶段与线程接线落地 | 按 Fly 四项决策做 `Framework.Core/RuntimeSettings.cs`（统一 B17/B27 配置读取，含 SettingsJson）、`Framework.Localization/LanguagePackLoader.cs`（CSV 双语词条装载）、`Device.Template/Startup.cs`（3.3 五阶段编排 + FlowScan 线程接线）共 3 个 .cs（全库 58→61 个），新增 4 份默认配置文件（RuntimeSettings.json / PluginManifest.json / Framework.csv / Project.csv）；B17/B27 转 Fly 确认，0.2 决策状态 8→10 / 37 / 4→2；B31 语言包格式定为 CSV 5 列双语；只开放仿真、厂商 SDK 等项目落地再写；配置内数值为仿真档默认初值、现场量产值仍不能确定；HTML 新增 11.15 节（18 图 / 90 表） | Fly 本轮四项决策 + git 提交指令 + 自主推进授权 + v2.0 第 0.2 / 3.2 / 3.3 / 4.7 / 8 / 10 / 13 / 14 节 + 11.15 节 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | GG 轮：开发路线与项目进度汇总 | 在权威 HTML 新增第 16 节（4 表）：16.1 六段开发路线、16.2 建仓至 FF 的轮次时间线（.cs 0→61）、16.3 9 个项目进度总表（61 个 .cs 实测）、16.4 未完成清单（A 需 Fly 拍板 5 项 / B 按 Q3 留后 9 项 / C 不能确定 6 项）、16.5 下一步建议；同时修正头部「未开解决方案、未写代码」与 note「共 5 项」两处过期表述，第 15 节补 git 提交记录（8908a5b / 73827dd）；不改代码、不改决策，0.2 决策状态不变（10 / 37 / 2）；HTML 18 图 / 118 表 | Fly 2026-12-31「输出既定的开发路线、项目进度及已完成、未完成的工作，统一在 HTML 中」+ v2.0 第 2 / 3.2 / 3.3 / 4.1 / 5 / 6 / 8 节 + 11.5–11.15 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | HH 轮：仓库净化 + 首次真实编译 + 纵向链路 | 按 Fly「先通过 gittignore 净化仓库，然后继续制作，直到有需要我帮忙决策的再找我汇报」：新增 `.gitignore`、`git rm --cached` 取消跟踪 147 个 VS 产物（跟踪 244→97，提交 2b60828）；`dotnet build DeviceFramework.sln` 首次真实编译通过（0 错 1 警告 CS2008，UI.Standard 无源文件）；修正 FF 轮 `LanguagePackLoader` 调不存在的 `ILocalization.Load` 编译错误（转 `LocalizationService` 调 `Load`，契约不改）；新增 `Device.Template/Flows/SampleStationFlow.cs`（示例工位 ST01 + 3 个示例步骤），`Startup` 阶段 3 注册 + 阶段 4 `OnInit`，`Program` 加 `--demo` 无界面演示，实测日志走通 回零 → Auto → 到位 10 → Completed → Idle；全库 .cs 61→62，0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.16 节（18 图 / 118 表） | Fly 2026-12-31 指令 + 自主推进授权 + v2.0 第 3.3 / 5.1 / 5.6 / 16.5 节 + 11.16 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |

## 10. II 轮：P05 状态监控页落地（2026-12-31）

按 Fly「1、使用sunnyUI 2、先有示例流程即可。继续做」：

- **`StatusMonitorPage.cs`（P05）**：`PluginId = FW.P05.StatusMonitor`、`DisplayNameKey = F_Page_P05`，继承 SunnyUI `UIUserControl` 并实现 `IPluginView`；显示设备状态字、当前步号、当前产品 SN、报警条数与报警列表；自带 1 秒 `Timer`（`OnActivate` 启动 / `OnDeactivate` 停止 / `Dispose(bool)` 释放）。
- 只经 `IHostContext` 取 `RuntimeData` / `ILocalization`，不 new 驱动 / 单例；全部文本走词条（`ApplyLanguage` 逐控件赋值，走 B44 ①，未启用 ② 控件名约定）；`OnStateChanged` 由 P01 转发过来，跨线程时 `BeginInvoke` 回 UI 线程。
- **未做**：4.1 表里的「步名 / 循环时间 / 步超时倒计时」在 `RuntimeData` 里没有对应字段，按 ponytail 不臆造。
- csproj 加 `packages/SunnyUI.3.10.0` 引用；`Config/PluginManifest.json` 默认加 1 条 P05 示例（Order 50 / DockRegion Main / DefaultPage true 均为示例值）；`Framework.csv` 新增 `F_Page_P05` / `F_P05_Step` / `F_P05_Sn` / `F_P05_Alarm` 等词条。依据：v2.0 4.1 节 P05、11.17 节 II6 / II8。
| 2026-12-31 | II 轮：引入 SunnyUI 3.10.0 + P01 主窗体 + P05 状态监控页 | 按 Fly「1、使用sunnyUI 2、先有示例流程即可。继续做」：SunnyUI 3.10.0（net472）放 `packages/SunnyUI.3.10.0/`，UI.Shell / UI.Standard / Device.Template 三个 csproj 用 HintPath 引用（PackageReference 在旧格式 csproj 实测不通，CS0246）；新增 `Framework.UI.Shell/MainForm.cs`（P01：顶栏 启动 / 停止 / 复位 + 状态灯 + 状态字、`UINavMenu` 导航、页面容器、底部状态条；订阅 EventBus 跨线程刷新；按钮只 Send 命令）与 `Framework.UI.Standard/StatusMonitorPage.cs`（P05：状态字 / 当前步号 / SN / 报警，自带 1 秒刷新）；`PluginManager` 增 `GetViews()` / `GetManifest()`；`PluginManifest.json` 加 1 条 P05 示例、`Framework.csv` 11→19 条；`Program` 删 `--demo` 改 `Application.Run(MainForm)`，`Startup` 阶段 1 用 `typeof(StatusMonitorPage)` 预热程序集（Roslyn 不为未用到的 ProjectReference 生成 AssemblyRef，实测不预热挂载 0 页）；`SetCompatibleTextRenderingDefault` 提到 Main 第一行；实测 `dotnet build` 0 错 0 警告、挂载 1 页、点「启动」走通 回零→Auto→到位 10→Completed→Idle、关窗正常退出；全库 .cs 62→64；B7 由 Fly 定「示例即可」（不做配置驱动）；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.17 节（18 图 / 118 表） | Fly 2026-12-31「1、使用sunnyUI 2、先有示例流程即可。继续做」+ 自主推进授权 + v2.0 第 3.3 / 4.1 / 4.2 / 4.4 / 4.6 / 16.5 节 + 11.17 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | JJ 轮：P14 登录与锁屏页 + P01 锁屏遮罩 | 按 Fly「继续做」：新增 Framework.UI.Standard/LoginPage.cs（P14 登录与锁屏，FW.P14.Login：当前用户 / 当前角色、用户名 + 角色下拉、登录 / 退出登录 / 锁屏）；锁屏经 EventBus 主题 UiLock 通知 P01，MainForm 增锁屏遮罩（Anchor 四边全铺 + 居中白框，解锁走 AuthService.Login 并记 Operation）；PluginManifest.json 加 FW.P14.Login（Order 140，示例值）、Framework.csv 19→36 条；dotnet build 0 错 0 警告；实测阶段 1 词条 36 条、挂载 2 页；临时把 P14 设默认页验证 登录 → 退出登录 → 锁屏 → 解锁 全链路（日志见 HTML 11.18 节 JJ4），验证后恢复默认页 P05 并重建冒烟；全库 .cs 64→65、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.18 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.1 / 4.2 / 4.4 / 4.7 / 第 10 节 + 11.18 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | KK 轮：P11 报警横幅（P01 宿主固定，不新增 .cs） | 按 Fly「继续做」：在 Framework.UI.Shell/MainForm.cs（P01）里落 P11 报警横幅——顶栏下方 Dock=Top 的红底横幅（alarmPanel + 报警文本 + 确认按钮），只读 RuntimeData.GetAlarmSnapshot() 显示「报警 (条数): 第一条」，随 P01 既有 1 秒计时器刷新、无新事件主题；确认记 Operation（「P11 确认报警 N 条」）并只做界面屏蔽，不改 RuntimeData（报警表仍由复位流程 ClearAlarms 清空）；Framework.csv 36→38 条（+F_P11_Title / F_P11_Ack）；dotnet build 0 错 0 警告；实测（临时环境变量注入 EStop + btnAlarmAck.PerformClick() + Reset，测完删除）：横幅显示「报警 (1): 急停联锁：全部流程进 Fault」→ 确认后隐藏且状态条报警数仍 1 → 复位后报警数 0、状态 空闲；全库 65 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.19 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.1 / 4.3 / 4.7 / 第 10 节 + 11.19 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | LL 轮：P01 手 / 自动切换按钮（不新增 .cs，手动不进五态） | 按 Fly「继续做」：`RuntimeData` 增 `ManualMode`（bool，同锁写法）；`FlowManager` 增 `ManualOn` / `ManualOff` 命令 → `SwitchManual`（仅空闲态允许，非空闲 `Warn` 拒绝并留痕；成功写 `RuntimeData` + `Operation` 日志 + `EventBus` 主题 `ManualMode`；手动档下 `Start` 被拒）；`MainForm` 顶栏增 `btnManual`（文字「手/自动: 手动 / 自动」，非空闲态点击 UI 层拒绝 + `UIMessageTip.ShowWarning`，空闲态投命令，手动档 `btnStart` 置灰）；`Framework.csv` 38→42 条（+4）；`dotnet build` 0 错 0 警告；实测（临时环境变量 `FW_VERIFY_MANUAL` 注入 EStop / Reset / 点击 / Start，测完删除）：Fault 态被拒 → Reset → 切手动（截图「手/自动: 手动」+ 启动置灰）→ 手动档发 Start 被 FlowManager 拒 → 切回自动（截图「手/自动: 自动」+ 启动恢复）→ 正常退出；全库 65 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.20 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 第 4.2 表 / 第 5 节 / 第 10 节 / 11.17 节 + 11.20 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | MM 轮：P06 日志报警页（只读按天 CSV，导出需工程师及以上） | 按 Fly「继续做」：新增 `Framework.UI.Standard/LogAlarmPage.cs`（P06 日志报警，`FW.P06.LogAlarm`，`UIUserControl` + `IPluginView`：日期 / 级别 / 关键字筛选 + `UIDataGridView` 四列时间 / 级别 / 来源 / 内容 + 导出；最多显示最近 500 条）；`Framework.Core/LogService.cs` 增只读属性 `LogFolder`（不改 `ILogService` 契约，页面向下转型读取）；报警历史取同一份按天 CSV 的 `Alarm` 级别行，不新造存储；导出需 `Engineer` 及以上，操作员点击提示并 `Operation` 留痕；`PluginManifest.json` 加 `FW.P06.LogAlarm`（Order 60、Operator、DefaultPage false）；`Framework.UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 42→62 条（+20）；`dotnet build` 0 错 0 警告；实测（临时改默认页 + `FW_VERIFY_P06`，测完已删并改回 P05）：Alarm 筛选 18 条、关键字「阶段」141 条、操作员导出被拒（Operation 留痕）、工程师导出 365 行 CSV（UTF-8 BOM）、提示行「已导出: p06_export.csv」；修复提示标签与计数标签重叠 / 右锚越界两处布局问题；全库 65→66 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.21 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P06 / 4.3 表 / 第 10 节 / 11.17 节 II5 + 11.21 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | NN 轮：P13 关于 / 版本 / 授权页（只读实读信息，不编造版本号） | 按 Fly「继续做」：新增 `Framework.UI.Standard/AboutPage.cs`（P13 关于 / 版本 / 授权，`FW.P13.About`，`UIUserControl` + `IPluginView`：标题 + 说明 + 两列 `UIDataGridView`（项目 / 版本 · 状态，只读、次列铺满、四边 Anchor）；实读宿主与已加载 `Framework.*` 程序集 AssemblyVersion / `PluginManager.GetViews()` + `GetManifest().Version` / `ILocalization.CurrentCulture`，流程定义 / 配方 / 驱动 / 授权四行如实标「未定义」或「未实现」，0.0.0.0 显示「未设置」不充当版本号；单次 300 ms Timer 在装配结束后补一次重建以列出本页自己）；`PluginManifest.json` 加 `FW.P13.About`（Order 130、Operator、DefaultPage false、Version 1.0）；`Framework.UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 62→77 条（+15）；`dotnet build` 0 错 0 警告；实测（临时把 DefaultPage 改到 P13，测完已改回 P05 并重建冒烟）：词条 77 条、挂载 4 页、截图逐行核对 9 个程序集未设置 / 4 个插件 1.0 / 四个未定义或未实现项、关窗正常退出；全库 66→67 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.22 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P13 / 4.3 表 / 4.4 表 / 11.17 节 II5 + 11.22 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
| 2026-12-31 | OO 轮：P09 系统设置的语言切换入口（写配置、重启生效） | 按 Fly「继续做」：新增 `Framework.UI.Standard/SettingsPage.cs`（P09 系统设置与权限，`FW.P09.Settings`，`UIUserControl` + `IPluginView`：当前语言 / 语言下拉（`AvailableCultures`）/ 保存（重启后生效）/ 结果提示；按 4.7 + BB7 只实现语言切换，其余 5 项如实标未实现；保存需 `HasPermission(Admin)`，只改 `RuntimeSettings.json` 的 `Culture` 一个键（正则就地替换，保留 `_Note` 与其余键），不调 `SetCulture`、不广播 `LanguageChanged`，成功记 `Operation`、被拒记 `Warn`；改名 `RefreshView` 消除 CS0114）；`Framework.Core/ConfigStore.cs` 的 `Write` 改 `new UTF8Encoding(false)` 无 BOM 写出；`PluginManifest.json` 加 `FW.P09.Settings`（Order 90、Admin、DefaultPage false、Version 1.0）；`UI.Standard.csproj` 加 1 个 Compile 项；`Framework.csv` 77→88 条（+11）；`dotnet build` 0 错 0 警告；实测（临时把 DefaultPage 改到 P09 + 环境变量入口，测完已删并改回 P05 重建冒烟）：Operator 保存被拒提示 + `Warn` 日志；Admin 选 en-US 保存 → 配置仅 `Culture` 变化；重启后日志「词条 88 条，语言 en-US，已挂载页面 5 个」且界面全英文；同一路径存回 zh-CN → 文件前 3 字节 7B 0A 20 无 BOM；最终冒烟挂载 5 页、默认页 P05、导航五项；全库 67→68 个 .cs、9 个 csproj 不变；0.2 决策状态不变（10 / 37 / 2）；HTML 新增 11.23 节（18 图 / 118 表） | Fly 2026-12-31「继续做」+ 自主推进授权 + v2.0 4.1 表 P09 行 + 4.7 节（BB7 修订版）+ 4.3 表 + 11.23 节 + 仓库实测 | ① docs HTML ② 项目 md ③ 功能 md |
