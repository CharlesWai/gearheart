# AppFoundation 框架蓝图（基础设计资料）

- 状态：**Reference — 生产化基础架构以已确认的 B1–B10 基线为准；本文保留第一轮验证切片和详细设计资料**
- 工作名：`AppFoundation`（可改）
- 日期：2026-12-26
- 配套文档：[Product Principles](PRODUCT.md) · [Design Principles](DESIGN.md) · [Security and Threat Model](SECURITY.md) · [工业集成适配评估](industrial-integration.md) · [设备程序、旧版 SDK 与实时边界](device-runtime.md) · [HMI 功能](hmi.md) · [数据采集架构方向](data-acquisition.md) · [依赖与离线基线](dependencies.md) · [DSH 工具与 MCP](dsh-tooling.md) · [确认清单](confirmation-checklist.md)

> [**基础架构与主要模块确认基线（v1）**](architecture-baseline.md) 的 B1–B10 已获确认；本文保留第一轮验证切片和详细设计资料，与基线不一致处按基线确认结果更新。

## 1. 目标与非目标

### 目标

1. 一套共享的**业务层**与 **MVVM ViewModel**，同时被 Avalonia、WPF、Blazor 三个 UI 宿主使用。
2. UI 只负责显示与交互；**ViewModel 调用业务服务，业务服务通过端口调用驱动**。
3. 每个驱动项目只面对一类外部技术或资源，责任独立、依赖方向清晰，不做通用“大基础设施层”。
4. 使用 `CommunityToolkit.Mvvm` 与 Microsoft DI/IoC；每个模块用显式扩展方法注册，便于离线阅读、断点和替换。
5. 在 macOS 上可开发、构建、测试并运行 Avalonia 与 Blazor；WPF 在 Windows 上做真实运行验收。
6. 获确认后先交付一个可以端到端验证的薄切片，而不是只搭空壳工程。
7. 按照后续约束，业务层、表现层等核心基础类库使用 **`netstandard2.0`**，UI 与测试项目使用 **.NET 10**；基础类库不得无意依赖 net10 才有的 API。真实设备驱动/设备宿主的目标框架按厂商 SDK 实际支持决定，D14 正在修订（见[设备程序、旧版 SDK 与实时边界](device-runtime.md)）。
8. 面向全球：三份基础原则文档以英文为权威版本；用户可见文案有可本地化的边界，数据与展示遵守 locale-neutral 的存取与格式约定，具体见 [Product Principles](PRODUCT.md) 与 [Design Principles](DESIGN.md)。

### 第一轮明确不做

- 真实硬件、设备协议或生产业务领域实现；首轮只做验证用参考模块，真实业务将在架构确认后由你介绍，再单独做业务与模块设计。
- 登录、权限、多租户、云端同步、数据库、ORM、消息队列。
- 自动更新、安装包、发布流水线、完整的多语言本地化流程、主题系统、可插拔业务插件市场；首轮验证界面可以只用一种语言，但必须遵守 [Design Principles](DESIGN.md) 的 global-ready 与可访问性边界。
- 通用 Repository / Unit of Work / MediatR 风格管线 / AutoMapper / 通用 `Result<T>` 框架。
- 用 JavaScript/TypeScript 编写业务规则，或依赖 CDN、在线字体、在线图标。
- 在 macOS 上假装完成 WPF 的运行验证。

### 真实业务范围已补充（生产化待确认）

已收到你的真实业务范围：公司内部 PLC 设备、客户 MES、客户文件服务器、客户 HIVE、运动控制与视觉，业务核心是**工业数据采集**，以及设备程序的 **HMI 功能**。最新补充：每设备一个 **WPF 或 Avalonia 桌面设备程序**，启动时初始化 IHost 通用主机，同一进程承载 Business、驱动和供 Blazor 访问的 WebAPI；本地桌面 UI 走进程内业务服务（集成 HMI），Blazor 通过 HTTP WebAPI 进入同一服务。**窗口关闭/程序退出时 IHost 与 WebAPI 一起停止；厂商 SDK 通过原生 x64 P/Invoke 接入；平板作为调试设备通过 Blazor 网页跨机器访问；多个 UI 可同时读写同一设备。** Mac 仅用于开发且未来可能有 macOS 客户端；.NET 被期望承担实时闭环/插补/安全联锁。评估见[工业集成业务范围与架构适配评估](industrial-integration.md)，修订后的宿主形态、目标框架与实时边界见[设备程序、旧版 SDK 与实时边界](device-runtime.md)，HMI 范围见[HMI 功能](hmi.md)，采集与历史存储方向见[数据采集架构方向](data-acquisition.md)。需要先确认 D14、D15 和其中第 8 节的问题；HMI 的 SQLite/访问方式（D16/D17）与数据采集方向（D18）已按你的授权决定。

D14 未确认前，本文档的项目结构、目标框架、Blazor 仅 loopback、本地 JSON 验证与验收仍只作为**第一轮验证切片**的基线；不把生产网络、设备控制或客户系统接入偷偷加入这一轮。首轮的“验证工单”只验证技术链路，可以在真实模块到来后替换或降级为测试夹具。任何由此新增的 NuGet 包、DSH 插件或 MCP 仍按同一确认规则处理。

## 2. 分层与调用方向

```text
Avalonia View ─┐
WPF View ──────┼──> 共享 ViewModel ──> 业务服务（Business）
Blazor View ───┘                              │
                                              │ 调用业务层定义的驱动端口
                                              ▼
                                   ┌──────────┴──────────┐
                                   │                     │
                         JsonWorkItemStoreDriver   SystemInfoDriver
                         （独立驱动项目）            （独立驱动项目）
```

**调用方向是** View → ViewModel → 业务服务 → 驱动端口 → 具体驱动。

**编译依赖方向**并不是业务层引用驱动实现，而是：

- 业务层定义自己需要的端口（例如 `IWorkItemStore`、`ISystemInfoDriver`）；
- 驱动项目引用业务层并实现端口；
- 每个 UI 的启动/组合根引用驱动项目，通过扩展方法完成绑定。

这样业务层不依赖任何具体驱动，测试可换成内存假实现，UI 不需要知道数据来自 JSON 还是别处。运行时业务服务仍然是在“调用驱动”，只是通过抽象调用。

## 3. 项目与职责

### 计划中的目录

下列文件**目前均不存在**，这是确认后要创建的结构：

```text
AppFoundation.slnx
AppFoundation.macOS.slnf
src/
  AppFoundation.Business/
  AppFoundation.Presentation/
  AppFoundation.Drivers.WorkItems.Json/
  AppFoundation.Drivers.SystemInfo/
  AppFoundation.UI.Avalonia/
  AppFoundation.UI.Wpf/
  AppFoundation.UI.Blazor/
tests/
  AppFoundation.Business.Tests/
  AppFoundation.Presentation.Tests/
  AppFoundation.Drivers.WorkItems.Json.Tests/
```

### 责任表

| 项目 | 只负责 | 明确不负责 | 可引用 |
|---|---|---|---|
| `AppFoundation.Business` | 业务模型、规则、用例服务、驱动端口 | UI、MVVM、具体文件/OS/网络实现 | BCL；DI 抽象包仅用于注册扩展 |
| `AppFoundation.Presentation` | 共享 ViewModel、可绑定状态、命令、校验消息、ViewModel 注册 | Avalonia/WPF/Blazor 类型、业务规则、直接访问驱动或文件 | Business、CommunityToolkit.Mvvm、DI 抽象 |
| `AppFoundation.Drivers.*` | 把一类外部技术/资源适配为业务端口 | 业务规则、ViewModel、UI 类型、调用其他驱动 | Business（只实现其端口）、BCL |
| `AppFoundation.UI.*` | View、样式、平台启动、组合根 | 业务规则、直接调用服务/驱动、跨平台共享 XAML | Presentation；Business/驱动只在组合根中调用注册扩展 |
| `tests/*` | 自动化验证；可用假端口 | 成为生产代码依赖 | 被测项目、测试 SDK |

约束：

- `Business` 不引用任何其他生产项目；不建立空的 `Core`、`Common`、`Contracts`、`Infrastructure` 大杂烩项目。
- `Presentation` 不引用任何 UI 框架，也不引用任何具体驱动。
- 一个驱动 = 一个独立项目 = 一类外部职责；不允许“所有基础设施”共用一个 `Infrastructure` 项目。
- 驱动之间不互相引用；需要组合时由业务服务编排，或在组合根显式装配。
- 不为了形式而给每个小类加接口。只为真实边界、替换和测试点定义端口；业务服务本身仍然通过接口注入，方便测试。
- UI 的 View/Code-behind 不直接注入业务服务；通过 ViewModel 的属性和命令交互。组合根文件是唯一允许直接看到所有模块的地方。

## 4. 三套 UI 的共享边界

三套 UI **共享 ViewModel，不共享 XAML/Razor 视图**。Avalonia 用 `.axaml`，WPF 用 `.xaml`，Blazor 用 `.razor`，各自保持原生写法。

### 目标框架矩阵（按最新约束）

> **D14 修订提示：** 下表是第一轮验证切片的候选矩阵。真实设备程序必须适配厂商 SDK 的运行时；用户已说明厂商 SDK 不支持 .NET 10，因此**不得把“Drivers.* 全是 netstandard2.0”或“驱动改用 net10.0-windows”当成已批准的规则**。修订建议见[设备程序、旧版 SDK 与实时边界](device-runtime.md)；D14 确认前不创建真实设备驱动。

| 范围 | 目标框架 | 约束 |
|---|---|---|
| `Business`、`Presentation`、每个 `Drivers.*` | **`netstandard2.0`** | 基础类库；不以 UI 或测试的 TFM 为准，只使用该标准可用的 BCL API |
| `UI.Avalonia`、`UI.Blazor` | `net10.0` | 可以使用 .NET 10 SDK/API 与各自 UI 技术 |
| `UI.Wpf` | `net10.0-windows` | 同左，且只能在 Windows 上运行验收 |
| `tests/*` | `net10.0` | 测试项目直接跑在 .NET 10 上，引用 netstandard2.0 的类库 |

`netstandard2.0` 是供 .NET 10 宿主消费的 API 契约，不是新的运行时。已核对：`CommunityToolkit.Mvvm` 8.4.2 与 `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.16 均提供 `netstandard2.0` 资产。代价是 netstandard2.0 资产会引入额外的 Microsoft 兼容性传递包，详见[依赖与离线基线](dependencies.md)。

基础类库不使用的 net10-only API 包括 `TimeProvider` 与 `System.Text.Json`；不通过添加额外包、PolySharp 或切到多目标来绕过这一限制，除非先得到确认。

| 宿主 | 目标框架与入口 | 首轮选择与边界 |
|---|---|---|
| Avalonia | `net10.0`，`Avalonia` 12.2.2 桌面应用 | macOS 上实际运行与观察；视图使用编译绑定（能用的地方） |
| WPF | `net10.0-windows`，`UseWPF=true` | Windows 上构建、运行与验收。macOS 默认过滤掉该项目，不用“成功编译”代替运行验证 |
| Blazor | `net10.0`，Blazor Web App，`Interactive Server` 渲染模式 | 浏览器只做 UI；服务与驱动在本地 .NET 服务器进程执行。仅绑定 `localhost`，不使用远端资源，不选 WASM/Auto |

说明：

- Blazor 的服务端方案可以原样复用共享 ViewModel、业务层与现有驱动，不需要为浏览器复制一套存储逻辑。浏览器显示的是**服务器宿主**的系统信息与数据目录，这一点会在界面上标明。
- Blazor 页面需要订阅 ViewModel 的 `PropertyChanged` 并在 UI 线程触发 `StateHasChanged`。只在 `UI.Blazor` 中放一个很小的组件基类做这件事，不放进共享 ViewModel。
- Shared ViewModel 中禁止出现 `Window`、`Dispatcher`、`NavigationManager`、`IJSRuntime`、Avalonia/WPF/Blazor 命名空间。需要弹窗、导航或平台能力时，先提出具体需求，再决定由 UI 层处理还是抽象。
- 首轮只有一个主页面，不做通用导航框架，避免为三套 UI 引入不一致的路由或对话框抽象。
- WPF 的 UI 自动化不在首轮范围内。若后续要加，需要另行确认相关包与 Windows 运行环境。

## 5. MVVM 规则

1. 使用 **CommunityToolkit.Mvvm 8.4.2**：`ObservableObject`、`[ObservableProperty]`、`[RelayCommand]` / `[AsyncRelayCommand]`、`ObservableValidator`。不引入 ReactiveUI、Prism、Maui 工具包或另一套 MVVM 机制。
2. 共享 ViewModel 位于 `AppFoundation.Presentation`，只依赖 Business 契约、BCL 和 CommunityToolkit.Mvvm。
3. 命令方法统一用异步服务调用；`IsBusy` 在 `finally` 中复位。命令方法自己捕获预期错误并写入面向用户的 `ErrorMessage`；不允许未处理异常直接把界面打崩。
4. 集合使用 `ObservableCollection<T>`；只在 UI 上下文更新可绑定状态。业务层/驱动层不接触 UI 线程或 `SynchronizationContext`。
5. 表单校验由 ViewModel 负责（BCL DataAnnotations 或显式规则），业务服务仍然强制维护不变量；驱动不承担业务校验。
6. 不默认使用 Messenger 做页面间通信。需要时优先直接调用命令/服务；确实要解耦事件时再提出具体用例。
7. 不创建全局静态 `ServiceProvider` 或 ViewModel Locator。需要实例时，从作用域或构造函数注入取得。
8. 不从 View 的 code-behind 偷调业务服务。code-behind 只保留 `InitializeComponent`、纯视觉行为和必要的生命周期接线。

### 生命周期

- 驱动和业务服务：默认 `Singleton`；它们必须无当前 UI 状态，并保证并发调用安全。
- ViewModel：`Scoped`。Avalonia/WPF 每个窗口创建一个 DI 作用域并负责释放；Blazor Interactive Server 使用 circuit 作用域。
- 禁止把 ViewModel 注册为 `Singleton`，否则不同窗口/浏览器的状态会互相污染。
- 这些规则由 `AddAppFoundationPresentation()` 与各 UI 组合根落实；后续路径可读，不靠约定扫描。

## 6. DI / IoC 与模块扩展方法

使用 Microsoft 的 `Microsoft.Extensions.DependencyInjection`，不引入 Autofac 等第二套容器。模块拥有自己的注册扩展，组合根只做组合。

以下是**接口形状示意，不是现有源码**：

```csharp
services
    .AddWorkItems()                         // Business：业务服务
    .AddWorkItemJsonStore(dataDirectory)    // Driver：实现 IWorkItemStore
    .AddSystemInfo()                        // Business：系统信息服务
    .AddSystemInfoDriver()                  // Driver：实现 ISystemInfoDriver
    .AddAppFoundationPresentation()         // Presentation：共享 ViewModel
    .AddAvaloniaUi();                       // UI.Avalonia：该宿主自己的注册
```

规则：

1. 每个模块在自己的项目中暴露 `IServiceCollection` 扩展方法，扩展方法返回 `IServiceCollection`；所有注册都在这里完成。
2. 组合根只调用这些扩展方法，不散落注册具体类型；View 不注册服务，驱动不注册 ViewModel。
3. 不使用程序集扫描、约定自动注册、反射发现模块或静态全局服务定位器。显式注册虽然多几行，但离线阅读和断点最直接。
4. 允许为真实外部依赖提供工厂重载（例如传入数据目录），但不做通用 Options/Host/插件加载框架。配置来源由组合根决定。
5. 新模块的最小闭环：业务服务及其 `AddXxx()` → 如有外部依赖则新增独立驱动及 `AddXxxDriver()` → 测试 → UI 组合根调用扩展。若只有一个纯算法不需要外部依赖，不强行加驱动项目。
6. 不同宿主可有不同的组合根与数据目录，但共享同一套扩展方法命名和业务规则。

Blazor 的 Web SDK 自带 DI 实现；Avalonia/WPF 使用 Microsoft.Extensions.DependencyInjection 包；业务、驱动、表现层只引用 DI 抽象，以便提供注册扩展。

## 7. 首轮参考模块：验证工单

这是验证框架的薄切片，不是需要长期演进的生产领域模型。若你有真实业务领域，可在开工前替换名称和规则，但分层原则不变。

### Business 负责

- 模型：工单标识、标题、优先级（低/普通/高）、状态（待处理/已完成）、创建时间。
- 规则：去除首尾空白后标题必填且不超过 80 个字符；新建工单默认为待处理；只允许“待处理 → 已完成”，重复完成不改变数据；已完成工单不可再修改（首轮没有编辑功能）。
- 用例服务：加载列表、创建、标记完成、读取宿主环境信息。
- 创建时间由业务层使用 netstandard2.0 可用的 BCL `DateTimeOffset.UtcNow` 生成并保存为 UTC；首轮不为此增加时钟驱动或依赖 net10-only 的 `TimeProvider`。测试只对时间范围做稳定断言，不依赖精确时刻。
- 预期业务失败使用业务层自己的小异常类型，不作为程序崩溃；意外异常由 ViewModel 命令边界统一转成错误提示并复位 `IsBusy`。

### 驱动负责

1. **`AppFoundation.Drivers.WorkItems.Json`**
   - 已由业务层定义的 `IWorkItemStore` 端口提供 JSON 文件读写实现。
   - netstandard2.0 不包含 `System.Text.Json`；为不额外引入 NuGet 包，首轮 JSON 读写使用该标准内可用的 BCL `DataContractJsonSerializer`。不引入 Newtonsoft.Json 或数据库包。如果你希望改用 `System.Text.Json`，需要另行确认 Microsoft 的序列化包或允许该驱动多目标/改用 net10.0。
   - 数据目录由组合根通过扩展方法传入，默认放在当前用户的应用数据目录；Blazor 放在服务器本机的应用数据目录并在 UI 标明。
   - 自己处理路径、序列化、临时文件写入后替换、I/O 异常；不决定标题是否合法、状态能否改变。
   - 首轮假设同一时间只有一个进程写同一数据文件，不实现跨进程锁或数据库级并发语义。
   - 文件损坏时报告可读错误，不偷偷覆盖原文件。

2. **`AppFoundation.Drivers.SystemInfo`**
   - 实现 `ISystemInfoDriver`，通过 netstandard2.0 可用的 BCL 读取机器名、操作系统描述、进程架构与运行时版本；首轮不写平台专用 P/Invoke。
   - 只负责读取；如何展示、何时刷新、是否与业务错误合并由业务服务和 ViewModel 决定。
   - 在 Blazor 中读取的是服务器宿主，不是浏览器所在设备；UI 文案明确标注“宿主环境”。

### ViewModel 负责

- 列表、筛选（全部/待处理/已完成）、新建表单（标题、优先级）、标记完成、刷新、系统信息展示。
- `IsBusy`、`ErrorMessage`、验证反馈、选中项、命令可执行状态。
- 只调用业务服务接口；不接触文件、JSON、机器 API 或具体驱动类型。

### UI 负责

- 三套原生视图各自显示同一组 ViewModel 状态，并调用同一批命令。
- 不复制业务规则，不各自写一个“简化版 Service”。

## 8. 依赖、离线与可调试性

包清单、版本与许可见[依赖与离线基线](dependencies.md)。架构层只承诺以下原则：

1. **先确认后引入**：直接 NuGet 包、版本替换、工具包或测试包都先确认；版本由 `Directory.Packages.props` 集中且精确固定，不写浮动范围。
2. **不用网络运行**：无 CDN 字体/图标、无在线遥测、无远端 API。Blazor 仅使用本地服务器与本地静态资源。
3. **离线可复现**：`global.json` 固定 SDK、`packages.lock.json` 固定完整解析结果、本地 NuGet 源提供离线还原。离线包的保存与交付方式待确认。
4. **离线可读**：注册是普通的 `AddXxx()` 调用；不搞程序集扫描和隐式约定；不引入 AutoMapper/IL 织入/运行时插件发现。
5. **保留调试反馈**：不放宽未处理异常，不静默吞错；对用户显示可理解的错误，对开发者保留原始异常与堆栈。
6. 第三方包的 PDB/源码是否随包提供不受本仓库控制；我们自己的业务、驱动、ViewModel 与 UI 源码和文档全部在本地 Git 中，可离线阅读和调试。
7. 编译器和测试是主要反馈渠道；首轮不依赖在线文档、LSP 或浏览器自动化 MCP。

## 9. 测试与验收

### 自动化测试（MSTest）

- Business：规则、状态迁移、用假端口验证服务不依赖 JSON 实现。
- Drivers.WorkItems.Json：临时目录中的读写往返、重启后数据仍在、坏文件不覆盖、标题/状态规则仍由业务层决定。
- Presentation：命令对服务的调用、忙碌/错误状态、校验和集合更新。
- SystemInfo 驱动只做轻量断言（返回非空字段），避免绑定具体操作系统值。

### 首轮验收场景

1. 基础类库实际按 `netstandard2.0` 构建，三个 UI 与测试按各自的 .NET 10 目标构建；通过批准的扩展方法完成组合，不使用服务定位器，不在组合根之外散落注册。
2. 空列表启动；空标题得到校验提示；有效新建后出现在列表中。
3. 建两条不同优先级的工单；筛选“待处理/已完成/全部”结果正确。
4. 标记完成；状态只迁移一次；重启应用后数据仍在。
5. 将 JSON 文件设为不可读或写入不可用路径时，UI 显示错误且 `IsBusy` 复位，不崩溃。
6. 把真实驱动替换为内存假实现时，Business/Presentation 不改代码、测试仍通过，证明依赖方向和可替换性。
7. macOS 上实际启动 Avalonia 与 Blazor 并完成上述核心操作；Blazor 明确显示数据目录是服务器路径。
8. WPF 在 Windows 上构建并完成相同场景；没有 Windows 环境时，只把 WPF 标记为“待运行验证”，不宣称已验收。
9. 一次在线还原并准备好离线包后，断网完成构建、测试和启动；运行期不发起外部网络访问。

## 10. Git 与变更方式

- 当前仓库已初始化为本地 Git 仓库，`main` 分支；尚未设置 remote。
- GitHub 账户/仓库由你稍后提供；收到后添加 remote 并使用 GitHub Actions。CI 覆盖 macOS 与 Windows 的构建/测试，CD 等真实业务与部署目标明确后再设计，详见[CI/CD 基线](ci-cd.md)。当前没有创建 workflow、没有推送。
- 文档先以独立提案提交。获批后才开始源码提交。
- 提交应小而完整，采用 Conventional Commits 风格（如 `docs:`、`feat:`、`test:`、`fix:`）。使用短生命周期功能分支或直接在小步提交中推进；具体 remote 托管方式以后由你提供。
- 不提交 `bin/`、`obj/`、本机缓存、密钥或私人配置；不擅自 force-push 或改历史。
- 任何架构规则变更先更新蓝图或新增 ADR，再改代码；不通过“先写出来再说”绕过确认。
- 合并前必须跑通受影响的测试与构建；无法运行的验证要明确写出原因。
- 二进制离线包是否入 Git 是待确认项，在决定前不提交包。

## 11. 获批后的实施顺序

1. **环境**：安装官方 .NET 10 SDK（osx-arm64），记录确切版本，加入 `global.json`；核实 Git 当前身份。安装 SDK 不属于添加 NuGet 包。
2. **工程基线**：解决方案、项目骨架、目录约定、集中包版本、锁文件、解决方案筛选器、基础 README/命令。
3. **Business + 测试**：工单规则、服务、端口；用假驱动测试。
4. **Drivers + 测试**：JSON 驱动和系统信息驱动，独立注册扩展。
5. **Presentation + 测试**：共享 ViewModel、命令、状态和错误处理。
6. **Avalonia**：组合根、原生视图、macOS 实际启动观察。
7. **Blazor**：Interactive Server、组件订阅 ViewModel、浏览器观察；只监听 localhost。
8. **WPF**：Windows 目标项目、原生视图与组合根；在 Windows 运行验证，或在交付说明中保留未验证项。
9. **GitHub CI**：拿到账户/仓库后添加 remote，按[CI/CD 基线](ci-cd.md)创建并实际验证 macOS 与 Windows CI job；CD 暂缓到部署目标明确。
10. **离线验收与收尾**：准备离线包、断网验证、更新文档状态与依赖清单、完成 Git 提交。

每一步都应当可以单独构建和审查；不在确认前跳到后续步骤。

## 12. 待确认

具体推荐结论和回复方式见[确认清单](confirmation-checklist.md)。其中最容易影响后续代码走向的五点是：

1. 是否接受“业务层定义端口、驱动项目实现端口、UI 组合根绑定”的依赖方向；
2. 是否采用 Blazor Web App `Interactive Server`，以及共享同一套 ViewModel 而不是复制逻辑；
3. 是否批准列出的直接 NuGet 包（包括测试 SDK）及其完整传递依赖；
4. WPF 的真实运行验收是否由 Windows 环境承担，以及离线包采用哪种交付方式。
5. 是否接受基础类库全部使用 `netstandard2.0`（包括两个驱动），并接受首轮用 BCL 序列化/时间 API 以避免额外包；以及[GitHub CI/CD 基线](ci-cd.md)的边界。
6. 是否接受新增的 [Product Principles](PRODUCT.md)、[Design Principles](DESIGN.md)、[Security and Threat Model](SECURITY.md) 与现有蓝图一起作为基础基线；对应确认项为 D13。
7. 是否接受已修订的[工业集成适配评估](industrial-integration.md)与[设备程序、旧版 SDK 与实时边界](device-runtime.md)作为后续生产化增补方向，并回答其中的 R1–R6；对应确认项为 D14。确认方向后仍需按真实业务用例与厂商 SDK 清单更新本蓝图，不直接开始写源码。
