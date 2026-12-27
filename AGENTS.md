# AGENTS.md — AppFoundation 仓库规则

本文件约束整个仓库内的编码 Agent。开始任何修改前先读本文件、[README](README.md) 与当前任务相关的文档。

## 当前阶段：基础架构已确认，按批准范围实施

- [**基础架构与主要模块确认基线**](docs/architecture-baseline.md)（B1–B11）已于 2026-12-27 获用户确认。可按已批准范围创建/修改源码、执行 `dotnet restore`、安装已批准 NuGet 包。
- 当前已批准的首批实施范围是 **.NET Framework 4.8 单机 WPF 现场验证项目、独立 WPF 控件类库和启动项目样式层**，以及复用它的最小共享 Business/Presentation/Hosting/SystemInfo 模块。不要借此扩大真实数据采集、PLC 驱动、SQLite/HMI 或 WebAPI 业务实现。
- [确认清单](docs/confirmation-checklist.md) 的 D14 业务细节与 D15–D18 等专项仍后置，不视为已确认；涉及真实业务、新增依赖或架构变化时先更新基线并请求确认。仍不新增 DSH 插件/MCP。
- 文档、`.gitignore`/`.gitattributes` 等属于协作文件；代码改动必须同步相关文档与测试。

## 不可违反的约束

1. **全 .NET**：生产代码和测试只用 .NET/C#。不加入 npm/TypeScript 业务工程、Python 服务或自定义 JavaScript 业务规则。Blazor 的框架自带脚本允许；不引入 CDN、在线字体/图标或运行时云依赖。
   基础类库 `Business`、`Presentation` 的目标框架是 `netstandard2.0`；常规 UI 与测试项目是 .NET 10，net48 单机 WPF 是 B9 批准的另一宿主。**已确认的设备 SDK 接入方式是原生 x64 P/Invoke**：WPF/Avalonia 的 .NET 10 设备程序在 Windows x64 中直接调用原生 DLL；不再规划旧 `.NET Framework 4.8` SDK 适配子进程，也不要求厂商提供 .NET 10 托管 SDK。不要假定所有 `Drivers.*` 都仍是 `netstandard2.0`：其目标随宿主/互操作需求决定。真实设备驱动只在获批的验证 slice/业务范围内开始；D14 的业务细节已后置。详见[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)。
2. **UI 边界**：View 只做显示与交互；ViewModel 调用业务服务；业务服务通过业务层定义的驱动端口调用驱动。View/Code-behind 不得直接调用业务服务或驱动。ViewModel 不得直接访问驱动、文件系统或平台 API。
3. **共享边界**：`AppFoundation.Presentation` 中的 ViewModel 不得引用 Avalonia、WPF、Blazor、`Microsoft.AspNetCore.*`、`System.Windows.*`、`IJSRuntime`、Dispatcher/Window 等 UI 类型。三套 UI 共享 ViewModel，不共享视图，不复制业务规则。
4. **驱动独立性**：一个驱动项目只处理一类外部技术/资源；驱动不包含业务规则或 UI 知识，不引用另一个驱动。驱动接口由业务用例所需定义，不为每个小函数或每个类造接口。
5. **MVVM**：统一使用 `CommunityToolkit.Mvvm`。不引入 Prism、ReactiveUI、CommunityToolkit.Maui、AutoMapper、MediatR 或其他 MVVM/映射/管线框架。
6. **DI/IoC**：使用 Microsoft DI。每个模块在自己的项目中通过显式 `IServiceCollection` 扩展方法注册自己；组合根只组合这些扩展。禁止程序集扫描/约定自动注册、全局静态 `ServiceProvider`、ViewModel Locator 或第二套容器。
7. **NuGet 闸门**：除已确认清单中的包外，**新增、移除、升级、降级任何 NuGet 包或工具包（包括测试、分析器、诊断、字体、UI 控件、浏览器自动化、传递依赖强制版本）都必须先征得用户明确确认**。不得因为“只是开发依赖”“测试用”“官方包”就自行添加。不要直接编辑已锁定的包版本；先更新依赖文档并取得确认。
8. **可复现与离线**：版本集中在 `Directory.Packages.props`，不写浮动版本；SDK 版本由 `global.json` 固定；锁文件纳入 Git。不得添加运行时网络调用或要求在线资源的构建步骤。离线策略未确认前不提交包二进制。
9. **TDD/验证优先**：业务规则和驱动行为先写/补测试；ViewModel 的异步命令必须复位 `IsBusy` 并把预期错误转成 UI 可见的错误状态。没有实际运行的检查不得声称通过。
10. **平台诚实**：Avalonia 的 macOS 验证与 Blazor 的本地浏览器验证可以在本机做；**WPF 的真实构建/运行验收只在 Windows 上做**。不能把 mac 上“编译通过”写成 WPF 已运行验证；无法验证就明确标记未验证。

## 分层速查

- `AppFoundation.Business`：业务模型、规则、用例服务、驱动端口。无 UI、无驱动实现引用；除 DI 注册抽象外尽量只依赖 BCL。
- `AppFoundation.Presentation`：共享 ViewModel、命令、状态、校验与 ViewModel 注册。可引用 Business、CommunityToolkit.Mvvm、DI 抽象。
- `AppFoundation.UI.Wpf.Controls`：WPF 可复用控件类库，只放控件 API/行为与通用结构；客户或应用的主题、颜色与二次样式放在对应 UI 启动项目的 Theme/Style，不可反向污染控件库。
- `AppFoundation.Hosting`：`netstandard2.0` 的通用 IHost/DI 启动组合，不依赖 ASP.NET Core 或任何 UI；`AppFoundation.DeviceHosting` 才是 .NET 10 的 WebAPI 宿主适配。
- `AppFoundation.Clients.Http`：通过 HTTP 实现共享服务契约，供 Blazor/远程客户端；不属于 .NET Framework 4.8 单机程序。
- `AppFoundation.Drivers.*`：实现 Business 定义的端口。可引用 Business 与 BCL；不引用 Presentation、UI 或其他驱动。
- `AppFoundation.UI.*`：原生 View、平台启动、组合根和该 UI 自己的注册。只有组合根和必要启动代码可以引用具体业务/驱动扩展；View/ViewModel 不能直接看到驱动。
- `tests/*`：自动化测试和测试用假实现；不为生产代码反向依赖测试项目。

生命周期默认值：业务服务/驱动为 Singleton（必须无 UI 状态、可并发）；ViewModel 为 Scoped（桌面每窗口一个作用域，Blazor Interactive Server 每 circuit 一个作用域）。不要将 ViewModel 改为 Singleton。

## 工程约定

- 当前验证切片的目标框架：`Business`、`Presentation`、`Hosting`、`Drivers.SystemInfo` 为 **`netstandard2.0`**；`UI.Wpf.Controls` 为 `net48;net10.0-windows`；单机验证程序 `UI.Wpf.Standalone` 为 `net48`；测试项目 `net10.0`。常规 Avalonia/Blazor/WPF 设备程序的后续目标是 `.NET 10`（WPF `net10.0-windows`、Blazor Interactive Server 仅 localhost）。**真实设备程序按 D14 已确认方向：WPF/Avalonia 桌面 `.NET 10` 进程 + IHost + WebAPI，经原生 x64 P/Invoke 调用厂商 SDK；Driver 封装目标随宿主/互操作决定，不强制 `netstandard2.0`。** Windows x64 才能加载这些原生 DLL，Mac 只做无硬件开发/模拟；详见[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)。
- 设备程序形态（已确认方向，D14 业务细节后置）：每设备一个 WPF 或 Avalonia 桌面设备程序，启动时初始化 `IHost` 通用主机；**同一 IHost/进程**承载 Business、驱动和供 Blazor 访问的 WebAPI。WPF/Avalonia 本地 UI 走进程内业务服务，Blazor 通过 HTTP WebAPI 进入同一业务服务；WebAPI 入口不直接访问驱动；不得让多个 UI 各自打开设备连接。**窗口关闭/程序退出时 IHost 与 WebAPI 一起停止**，不默认后台驻留。**已确认平板作为调试设备通过 Blazor 跨机器访问、多个 UI 可以同时读写同一设备**；所有写/运动命令必须经过设备程序的统一应用服务/命令仲裁入口（状态校验、串行化或排队、幂等、超时、取消、冲突返回），不能依赖单个 UI 自己加锁。API 契约、认证/授权与并发语义仍待设计。
- `netstandard2.0` 类库只使用该目标可用的 BCL API；例如不要直接使用 `TimeProvider` 或 `System.Text.Json`。首轮时钟使用 BCL 的 `DateTimeOffset.UtcNow`，JSON 驱动使用 netstandard2.0 可用的 BCL 序列化，不为此自行添加包或 PolySharp。`record`/`init` 等需要额外运行时类型的语法也不要无确认启用。
- SDK 风格项目、nullable 开启、隐式 using 开启、确定性构建、默认将警告视为错误；使用 SDK 自带分析器，不添加 StyleCop 等分析器包。
- 文件作用域命名空间；异步方法通常以 `Async` 结尾（单元测试使用下文规定的 `AsyncTest`）并接收/传递 `CancellationToken`（确实无异步的 UI 命令除外）；除 UI 事件处理器外不用 `async void`。
- **单元测试方法命名**：严格使用 PascalCase，并以 `Test` 后缀明确标识；每个单词首字母大写，不用下划线分词，不以 `Test` 前缀或编号代替语义。异步测试方法以 `AsyncTest` 后缀结尾（`Test` 必须在最后）。方法名必须直接说明测试的场景与预期结果，例如 `RejectsBlankTitleWithoutChangingStoredItemsTest()`、`MarksAnItemCompletedOnlyOnceTest()`、`LoadsPreviouslySavedItemsOnStartupAsyncTest()`；禁止 `Test1`、`Test_Create_EmptyTitle`、单写 `Create()` 这类无法看出目的的命名。
- **私有字段命名**：私有字段（private field，常被口语称为“私有变量”）使用下划线开头的小驼峰：`_` + camelCase，例如 `private readonly IWorkItemService _workItemService;`、`_isBusy`。公共/受保护成员仍按 .NET 约定使用 PascalCase；不要把下划线前缀用于参数、局部变量或公共属性。
- 所有面向用户的错误来自 ViewModel 的 UI 中立状态；业务/驱动层不显示弹窗、不写 UI 文案以外的展示逻辑。不要静默吞异常。
- 代码里不写“补丁式”魔法注册、隐式反射发现或运行时 IL 技巧。显式、可读、可下断点优先。
- **代码注释保持简短**：不要写长篇大论的注释、逐行复述代码、把教程或设计讨论塞进注释或长段 XML 文档注释。注释只解释非显而易见的“为什么”、约束、不变量、风险或外部协议；若确实需要介绍代码背景、设计取舍、数据流或跨文件原理，新建一篇聚焦的源码说明 Markdown 文档（放入 `docs/` 的文档树并从相关入口/父文档链接），代码里只留必要的简短指向，如 `// Why: docs/...md`。公开 API 的 XML 注释保持简短，详细背景放到该 Markdown 文档。
- 面向全球的基础原则文档 [Product Principles](docs/PRODUCT.md)、[Design Principles](docs/DESIGN.md)、[Security and Threat Model](docs/SECURITY.md) 以及公开文档以英文为权威版本；内部架构/决策/交接文档暂可用中文。C# 标识符、公开 API 名与资源键用英文；简短注释可使用中文。用户可见文案放在可本地化边界后，不把语言写进业务逻辑或驱动；正式声称支持某 locale 前必须实际验证核心流程。
- 不修改 `bin/`、`obj/` 或其他生成物；不把临时脚本留在生产项目中。
- 不创建无必要的空抽象、通用基类、Helper/Common 项目或只转发调用的层。新增抽象必须服务于真实的可替换边界或测试。
- **单机 .NET Framework 4.8 WPF 需复用共享核心**：`Business`、`Presentation`、`Hosting` 保持 `netstandard2.0`，不得引用 WPF/Avalonia/Blazor、ASP.NET Core 或具体驱动；客户 UI 风格/控件库只能被客户 WPF UI 项目引用，共享核心不得引用它。不能把 .NET 10-only 的 WebAPI/Blazor/Avalonia 宿主说成可被 net48 复用。详见[单机复用边界](docs/single-machine-portability.md)。
- **本地化资源边界（B11，硬约束）**：用户可见文案必须来自 `.resx` 等可本地化资源。共享 ViewModel 的文案资源归 `AppFoundation.Presentation/Resources`；各 UI 启动项目只拥有自己的 UI 专属文案；WPF/Avalonia 控件类库和主题不含应用/客户专属文案。`Business` 与 `Drivers.*` 不返回最终展示文案（返回错误码/结构化状态/DTO），原始异常或 SDK 消息不能直接展示给操作员；协议与持久化数据不使用可翻译文本作为业务标识。详见[国际化方案](docs/i18n.md)。

## 代码规范、命名与静态状态

- **所有源码遵循 .NET 官方语法与 API 规范。** C# 源码使用官方 .NET/C# 编码约定和 SDK 自带分析器：类型、方法、属性、事件使用 PascalCase；参数、局部变量使用 camelCase；私有字段使用下划线开头的小驼峰（`_camelCase`）；接口以 `I` 开头；异步方法通常以 `Async` 结尾（单元测试遵循上文 `AsyncTest` 规则）；默认一个文件一个主要类型，使用文件作用域命名空间和一致的 using 顺序。XAML、Razor 等源码遵循各自技术栈的官方约定，并保持同一业务术语。**单元测试方法同样使用 PascalCase，并以 `Test` 结尾**，不能为了区分测试而改大小写。不得靠压制或关闭分析器来规避规范；确需局部例外时收窄到具体位置并写明原因，且不得为此自行添加分析器包。
- **命名必须自解释，注释不能替代命名。** 所有变量、参数、字段、函数/方法、类型与测试的名称都要直接表达“它是什么”或“它做什么”，优先使用业务术语和动作，让人不看注释也能知道职责。禁止无意义缩写、单字母变量（极小作用域的循环索引除外）、编号和模糊名称，例如 `data`、`obj`、`tmp`、`helper`、`manager`、`Process1`、`DoWork()`。布尔值使用 `is` / `has` / `can` / `should` 等明确语义，集合用复数，方法用动词短语；名称首先应回答业务问题，而不是描述实现细节（如 `_openWorkItems` 优于 `_list2`，`RejectsBlankTitleWithoutChangingStoredItemsTest()` 优于 `TestCreate()`）。如果需要注释才能解释名称，先改名。
- **非必要不使用静态变量。** 禁止用 `static` 字段或静态属性保存可变全局状态、缓存、测试开关、服务定位器或跨窗口/跨请求数据；不要用静态成员绕过 DI。需要共享状态时，通过 Microsoft DI 显式注册实例并声明生命周期。仅为编译期常量、真正不可变的只读值或无状态的纯函数/扩展方法保留静态形式；扩展方法在 C# 中必须是静态的，这不等于允许静态状态。若确有必要使用静态字段，先说明生命周期、并发安全、重置方式和必要性，并在审查中确认。
- **接口与扩展方法可参考成熟 .NET 实现。** 对接口边界、扩展方法形状、命名或分层拿不准时，可以研究 Serilog 及 Microsoft 的 BCL、ASP.NET Core、Microsoft.Extensions 等成熟项目的公开 API 与源码，学习它们如何用清晰接口、小方法和显式扩展表达意图；不要照搬不合适的模式，也不要因为参考就引入依赖。Serilog 等开源项目的任何实现代码若被复用，必须遵守其许可证；**参考不等于获准添加 Serilog NuGet 包、静态全局 Logger 或改变已确认的依赖清单。**

## 文档结构：渐进式披露

工作区内所有文档（包括 README、AGENTS 和各层专题文档）都遵循渐进式披露原则：

- **入口像目录，细节按需下钻。** 最外层文档只保留目的、关键摘要和指向小文档的链接；每个小文档聚焦一个主题，也可继续链接更细的子文档。读者应能在合适的层级停下。
- **一处细节只在一处维护。** 父文档只保留摘要和链接，不复制子文档正文；修改一个细节时只改最具体的那篇小文档，只有摘要、导航或接口变化时才更新父文档。
- **文档必须可达。** 新文档通过相对 Markdown 链接从 README 或对应的父文档进入，不允许成为孤立文件；移动、拆分或重命名时同步更新所有链接与锚点。
- **控制单篇规模。** 当一篇文档开始横跨多个独立主题，或入口页不断堆积细节时，拆成小文档并由原位置链接过去；不为少改几处链接而继续扩大一篇长文。
- **这条规则也约束 AGENTS.md 自身。** 入口保留可执行的短规则和链接，长篇背景放进专题文档，不要让 AGENTS 变成百科。

拆分时仍要遵守 M7 的文档同步与链接检查要求；不得用拆分制造重复、矛盾或无人可达的文档。

## 新增一个模块的做法

1. 在 Business 中按一个内聚业务能力添加模型、规则和服务，并提供该能力的 `AddXxx()` 扩展方法。
2. 只有需要外部技术/资源时，才新增独立驱动项目；在 Business 定义最小端口，驱动实现它，并在驱动项目中提供 `AddXxxDriver(...)`。
3. 为业务规则、驱动适配、ViewModel 行为补测试；用假端口证明 Business 不依赖具体驱动。
4. 在需要该能力的所有 UI 组合根里调用扩展方法；不在 View 里注册、不复制业务逻辑。
5. 如果新增了依赖、改变分层/目标框架/运行平台或公共约定，先更新本文件、框架蓝图或 ADR 并请求确认。

## 思考模式：根因彻底修复

用于“问题会重复出现、表面通过不算修好”的任务。本仓库固定用于 M4「修复偶发失败的测试」；其他任务也可以按用户要求采用此模式。目标不是让本轮跑绿，而是找到并消除产生问题的根因。

- **怎么找：用 CI 里的数据找。** 候选集必须来自 GitHub Actions 的真实运行记录（失败、重跑、取消、测试报告、日志等可用数据），覆盖上次检查到本次的 CI 数据。不能凭印象、本地偶发或“最近哪条红了”。CI 不可用或数据不完整时，明确写出缺口及影响；不能用推断或伪造数据补齐，不能声称“已找全”。当前还没有 CI 和测试时，本模式记录“不适用”，不虚报执行。
- **怎么查：只要求查彻底，不规定步骤。** 不规定检查顺序、工具或固定技术路线；可以自由采用任何合规手段，但结论必须有可复核的证据。查到能解释触发条件、失败机制和为何只偶发之前，不因“重试通过”就停止。每项发现、根因判断、修复与复验结果都要留下记录。
- **修哪些：所有偶发失败的测试，从根因上修。** 对本次 CI 数据范围内识别出的所有偶发失败测试逐项处理，不挑容易的、不只修第一个、不静默留待下次。每个根因都要修复；多个测试共享根因时，修共享根因并说明覆盖了哪些测试。不能用无条件重试、增大等待、静默跳过或删除测试来掩盖。根因超出本仓库、无权限或需要额外依赖时，明确写出阻塞和未完成项，不宣称已完成；新增依赖仍先确认。
- **多久做一次：每周一次。** 固定为每周第一个工作日；发现新的偶发失败时仍按 M4 立即优先处理，不等下周。

**完成标准**：基于真实的 CI 数据列出完整候选清单与范围；每项都有证据支持的根因、修复和复验结果；不存在已识别但既未修复又未说明阻塞的偶发失败测试。不能运行的检查或缺失的 CI 数据要如实写明。

## 固定维护计划（M1–M7）

以下是长期有效的固定周期维护任务，不是一次性建议。它们**不替代、也不放宽当前确认闸门、NuGet 闸门和 DSH 边界**：架构尚未确认、源码/测试/CI/发布物尚不存在时，对应任务只能记录为“本周期不适用”，不能为了执行任务而先写源码、装包、接入 MCP 或改 DSH profile。M7 从文档阶段起立即生效。

本文件只定义任务、频率和完成标准，**不会自动触发任务**；如要注册 DSH 定时调度，需另行得到用户明确要求并确认频率、时区和目标会话。

### 默认节奏

- **每周第一个工作日**：M4、M7 的巡检部分。
- **每月第一个工作日**：M1、M2、M3、M5、M6。
- **事件触发**：任何变更都要执行 M7；第一次发现偶发失败就执行 M4；版本实际发布或上线后执行 M3。
- 一项任务如果本周期没有可执行对象（例如还没有 CI、还没有发布物、还没有“已上线”功能），明确写“不适用/未执行”及原因，不虚报完成。
- 每项任务保持范围小、结果可审查，不借维护之名做无关的大重构；发现较大的问题，先记录为建议并单独请求确认。

### M1 — 清理冗余死代码

- 每月一次；大版本发布前加做一次。
- 查找未使用的类型/成员/参数/局部代码、未用 using、重复实现、已被替代的旧路径、过期开关分支和无引用资源；结合编译器/分析器提示、全仓搜索、测试与 Git 历史确认，不凭感觉删。
- **公开 API 是框架契约**：仅因仓库内没有调用，不足以判定公开类型/成员为死代码；删除或破坏性调整公开 API 前要作为架构/兼容性决策提出。
- 行为不变：先补足必要测试，再做小步删除；不得改变现有业务行为，不擅自扩大清理范围。
- 完成标准：给出“删除项 + 依据 + 保留项”；macOS/适用平台构建、相关测试通过，且不新增被抑制的警告。

### M2 — 对应用做模糊测试，排查崩溃问题

- 每月一次；解析、输入校验、状态迁移、文件读写或 UI 输入边界发生较大变化后加做一次。
- 面向应用的可控输入面：JSON 数据与坏文件、表单/命令边界值、超长或异常文本、重复点击、并发或取消、损坏的持久化数据等。首轮用现有测试工程或 BCL 编写本地、可复现的输入生成器即可，不默认引入第三方模糊测试包或在线服务；需要时先确认。
- 使用固定随机种子，限定时间与资源；只在临时目录和测试数据上运行，不污染真实用户数据、不访问生产服务、不对文件系统/硬件做破坏性操作。
- 每个发现的崩溃、挂起或未处理异常：保留种子/输入，尽量缩减成最小复现，补一个回归测试，再修复或明确记录优先级；不能只把日志留在临时输出里。
- 无 GUI/应用目标或当前环境无法运行时，记录限制；不把“没有运行”写成“没有崩溃”。

### M3 — 固化已上线的实验代码

- 每月一次；每次实际发布或上线后复核。
- 只处理有证据表明**已上线并经过真实使用**的实验功能（例如 Experimental 标记、临时开关、试验分支），用发布记录/部署记录/实际使用反馈确认，不仅凭“代码存在很久了”。
- 对每个候选决定：固化（去掉实验标记/开关和已无用的旧路径，使验证过的行为成为默认，同步测试与文档）、删除未使用的实验（遵循 M1 的证据要求），或保留并写明原因与下次复核点。
- 尚未上线、证据不足或仍无法判断的，不强行固化；不能因为时间过去就默认实验成功。
- 完成标准：明确每项去向及证据；相关构建、测试和 UI 验证通过；用户可见变化已写进文档。

### M4 — 修复偶发失败的测试

- 按上文[“思考模式：根因彻底修复”](#思考模式根因彻底修复)执行；每周一次（每周第一个工作日），覆盖上次检查到本次的 CI 数据。新出现的偶发失败仍要立即优先处理，不带病继续加功能。
- 偶发失败指相同提交、相同环境无代码变更时，测试可能失败也可能通过。**识别和修复范围是所有从 CI 数据中筛出的偶发失败测试，不只是第一条或容易修的那部分。**
- 每项都从根因修复并验证；不规定排查步骤，但必须查彻底。**不得用无条件重试、任意增大 sleep、静默跳过或直接删除测试来掩盖问题。** 确实必须暂时隔离时，先征得用户同意并说明范围、原因和恢复条件。
- 完成标准：使用真实的 CI 数据列出完整清单，给出每项的证据、根因、改动和复验结果；仍无法解决或数据不足的项保持可见并说明阻塞，不声称已修复或“已全部找全”。

### M5 — 优化持续集成（CI）速度

- 每月一次；CI 中位耗时明显变差、CI 配置变更前后或准备发版前加做。
- 先以 GitHub Actions 的真实耗时记录基线，找出瓶颈，再一次只改一个变量并对比前后结果；目标可以是缩短总时长/关键 job 时长，不能凭感觉“优化”。
- 优先做低风险改进：去除重复步骤、合理并行、使用 GitHub 官方 Action 的缓存能力、降低不必要的安装/还原。缓存必须允许缓存未命中时仍能正确还原；不得缓存密钥或污染锁文件。
- **不得通过删减测试、减少必需平台矩阵、跳过 Windows 构建、忽略警告、改成非锁定还原或使用未确认的第三方 Action/NuGet 包来“提速”。**
- 完成标准：记录前后数据、改变项及其取舍；macOS/Windows CI 的覆盖范围不降低，更新 CI 文档。

### M6 — 减小打包体积

- 每月一次；发布前加做。只有真实打包/发布产物存在后任务才适用；当前还没有发布目标时记录“不适用”。
- 先量测真实发布产物的总大小与构成，再找可安全移除的未用资源/重复文件/不必要内容；然后才评估 SDK 的发布选项（如裁剪、压缩或其他内置选项）。不得为了减少几百 KB 引入不必要的新依赖。
- 体积优化后必须验证所有交付 UI/入口和关键业务场景；裁剪/AOT 等可能影响反射、序列化、XAML 的行为，不能只以“构建成功”验收。
- 保留离线调试需要的 PDB/符号和必要诊断能力；需要把符号单独归档，而不是直接删掉。不得使用不可信压缩/打包工具。
- 完成标准：优化前后实测大小与命令、移除项、取舍、跨平台验证结果；新增依赖先确认。没有测量就不算完成。

### M7 — 保持文档同步更新

- 每次改动即执行；每月做一次全量一致性巡检。
- 改动行为、模块边界、目标框架、依赖及版本、离线/CI 配置、测试命令、DSH 工具、UX/可访问性、安全边界、工业集成假设或验收标准时，在同一提交或同一变更中更新 README、[基础架构确认基线](docs/architecture-baseline.md)、[Product Principles](docs/PRODUCT.md)、[Design Principles](docs/DESIGN.md)、[Security and Threat Model](docs/SECURITY.md)、[工业集成适配评估](docs/industrial-integration.md)、[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)、[HMI 功能](docs/hmi.md)、[HMI 角色与登录](docs/hmi-access-control.md)、[HMI 持久化与 HIVE](docs/hmi-data.md)、[数据采集架构方向](docs/data-acquisition.md)、[单机复用边界](docs/single-machine-portability.md)、[国际化方案](docs/i18n.md)、[仓库布局](docs/repository-layout.md)、[框架蓝图](docs/framework-blueprint.md)、[依赖基线](docs/dependencies.md)、[CI/CD 基线](docs/ci-cd.md)、[CD 目标平台](docs/cd-targets.md)、[确认清单](docs/confirmation-checklist.md) 与相关 AGENTS 规则。
- 用户确认状态变化（例如从 Proposed 到 Accepted）要如实记录；不要擅自把未确认的推荐项标成已确认。删除或重命名文件时同步修复全部 Markdown 相对链接与锚点。
- 月检要对照 .csproj/集中包版本/CI workflow/锁文件与实际行为，找出过时或矛盾的说法，修正文档；无法验证的陈述写明未验证。
- 完成标准：变更涉及的文档与代码在同一次审查中一致；链接/锚点可解析；没有人会按过时文档做出错误操作。文档未同步的变更不能视为完成。

## Git 与工作流

- 当前公开 GitHub 仓库为 [CharlesWai/gearheart](https://github.com/CharlesWai/gearheart)，`origin` 指向它，`main` 跟踪 `origin/main`。不要 force-push、改写已推送历史、提交密钥或本机缓存；推送前先审查 diff 与 CI。
- `.github/workflows/ci.yml` 已启用 macOS 与 Windows 两个 CI job，按锁文件 locked restore、构建并跑测试。不要删除或绕过 CI，不要无视失败直接推送。CD 等真实业务和部署目标明确后再设计；不要添加上下文未确认的部署目标或第三方 Actions。
- 使用小而完整的提交；文档用 `docs:`，功能用 `feat:`，测试用 `test:`，修复用 `fix:`，重构/工程维护用 `refactor:`/`chore:`。提交信息可使用英文。
- 开始任务前检查 `git status`，保留用户已有的改动；不要覆盖或回滚与当前任务无关的修改。
- 完成后检查 diff，运行受影响的构建和测试；输出中注明实际运行的命令、结果和未验证项。
- 架构决策改变时记录原因与替代方案（更新蓝图或新增 ADR），不要只改代码让文档失真。
- 不提交 .NET 构建产物、IDE 本机状态、离线包归档或临时文件；离线包交付方式见已确认的依赖文档。

## 与 DSH 相关的边界

- 当前基线是：**不新增 DSH 插件、不接入 MCP**。不得把安装插件、修改 `~/.dsh` profile、添加 MCP 配置作为普通代码实现的一部分。
- 若你判断确实需要 C# LSP、浏览器 MCP 或其它 DSH 能力，先说明名称、用途、离线影响、可撤销性，等用户确认后再动。
- DSH 的桌面自动化/观察必须遵循当前会话的 `computer-use` 技能要求；只做验证所需的操作，不干扰用户其它窗口。

## 文档与事实来源

- 入口：[README](README.md)；确认：[**基础架构确认基线**](docs/architecture-baseline.md)；产品：[Product Principles](docs/PRODUCT.md)；设计：[Design Principles](docs/DESIGN.md)；安全：[Security and Threat Model](docs/SECURITY.md)；业务适配：[工业集成适配评估](docs/industrial-integration.md)、[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)、[HMI 功能](docs/hmi.md)、[HMI 角色与登录](docs/hmi-access-control.md)、[HMI 持久化与 HIVE](docs/hmi-data.md)、[数据采集架构方向](docs/data-acquisition.md)、[单机复用边界](docs/single-machine-portability.md)、[国际化方案](docs/i18n.md)；架构：[框架蓝图](docs/framework-blueprint.md)；包：[依赖基线](docs/dependencies.md)；DSH 工具：[工具基线](docs/dsh-tooling.md)；CI/CD：[CI/CD 基线](docs/ci-cd.md)、[CD 目标平台](docs/cd-targets.md)；决策台账：[确认清单](docs/confirmation-checklist.md)。
- 实现前以仓库当前内容和实际工具输出为准，不凭旧记忆断言版本、路径或已安装状态。无法核实时明确写出未核实。
