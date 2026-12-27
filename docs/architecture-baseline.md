# 基础架构与主要模块确认基线（v1）

- 状态：**Accepted — 基础架构与主要模块已确认（含 B9/B10/B11）；业务细节仍后置**
- 确认日期：2026-12-27；用户要求新建 .NET Framework 4.8 单机 WPF 验证项目并按独立控件库/UI 启动项目样式层落地
- 日期：2026-12-27
- 相关文档：[框架蓝图](framework-blueprint.md) · [工业集成适配评估](industrial-integration.md) · [设备程序与实时边界](device-runtime.md) · [HMI 功能](hmi.md) · [数据采集架构方向](data-acquisition.md) · [AGENTS.md](../AGENTS.md)

本次只确认**基础架构、主要模块、运行时边界和工程底线**。具体 PLC 型号/参数、HIVE HTTP 接口、报警定义、HMI 页面、采样频率/保留期、客户业务规则等内容一律后置，不阻塞本基线，也不需要现在回答。

业务细节到达后，先在对应专题文档确认真实用例，再按本基线和现有变更规则调整；不会用未知业务重写基础架构。

## B1 — 平台与目标框架

- 生产代码与测试只用 **.NET/C#**；不引入 JavaScript/TypeScript 业务工程或自定义 JS 业务规则。
- **常规三宿主设备程序、WebAPI、Blazor 与测试使用 .NET 10 LTS**；`Business`、共享 `Presentation` 与通用 Hosting 保留 `netstandard2.0`，只使用该目标可用的 BCL API。另支持 **.NET Framework 4.8 单机 WPF profile**（见 B9）。
- **我们的 WPF 设备程序**目标 `net10.0-windows`，**Avalonia** 目标 `net10.0`，**Blazor Web App** 使用 Interactive Server；macOS 可开发和验证 Avalonia/Blazor，WPF 运行验收仅在 Windows 上做。客户 WPF 4.8 单机程序的目标与边界见 B9。
- 真实设备程序运行在 **Windows x64**，通过**原生 x64 P/Invoke**调用厂商 SDK；不再使用旧 `.NET Framework` 托管 SDK 适配子进程。驱动/互操作项目目标随宿主与 SDK 需求决定，不强制 `netstandard2.0`；Mac 不加载 Windows 原生 DLL。
- 部署目标：Avalonia UI 以 macOS ARM 为主，Linux/Windows 均需 x64 + ARM64；WPF .NET 10 为 Windows 10 21H2+ x64；WPF .NET Framework 4.8 为 Windows 7 SP1+ x64；Blazor Web 为 Windows 宿主/Windows 容器 + Linux 容器/Linux 原生。Windows 交付 EXE 安装包 + ZIP；发布到 GitHub Releases、人工审批触发、签名按需；版本号按“不新增模块的小改动递增”规则。详见 [CD 目标平台与发布矩阵](cd-targets.md)。
- 运行时/第三方包升级需得到确认；当前已按授权决定 SQLite + Dapper（见 B6）。

## B2 — 分层与依赖方向

```text
UI View
  → Presentation ViewModel
    → 应用服务契约（Business）
      → 业务服务 / 业务规则
        → 业务层定义的驱动端口
          → 独立驱动项目 → 外部技术/SDK
```

- `Business` 拥有应用服务契约、业务规则、DTO 和驱动端口；不引用任何具体驱动、UI 或驱动实现。
- 驱动项目只引用 Business（端口/契约）与自身需要的运行时/原生库，不引用 Presentation、UI 或其他驱动。不建“万能基础设施”项目。
- `Presentation` 不引用 UI 框架或驱动；只依赖共享服务契约、CommunityToolkit.Mvvm 与 BCL。
- `UI.Avalonia`/`UI.Wpf` 是设备程序的组合根；`UI.Blazor` 是 HTTP 客户端，不引用任何设备驱动。View/Code-behind 不直接调用 Business 服务或驱动。
- 不引入通用 Repository/Unit of Work、MediatR、AutoMapper 等无实际必要的封装。

## B3 — 主要项目与模块

以下为工作名，具体项目名可在开工前统一确认。

| 模块/项目 | 目标 | 责任 |
|---|---|---|
| `AppFoundation.Business` | `netstandard2.0` | 业务模型/规则、应用服务契约与实现、驱动端口、访问控制与权限检查；功能上覆盖数据采集、HMI 应用服务、报警/配方/参数、外部集成等 |
| `AppFoundation.Presentation` | `netstandard2.0` | 各 UI 共享的、UI 框架中立的 ViewModel、命令、校验与状态模型；可被 .NET 10 与 .NET Framework 4.8 WPF 使用 |
| `AppFoundation.Hosting` | `netstandard2.0` | 通用 `IHost` 组合/启动、DI 组合公共部分；不依赖 ASP.NET Core/UI，可供 .NET 10 设备程序和 net48 单机 WPF 共用 |
| `AppFoundation.DeviceHosting` | .NET 10 | ASP.NET Core WebAPI/Kestrel 端点映射与设备 HTTP 宿主适配；只编排，不写业务规则、不访问驱动；单机 net48 不使用 |
| `AppFoundation.Clients.Http` | .NET 10 | 以 HTTP 实现共享应用服务契约，供 Blazor/远程客户端使用；不引用设备驱动 |
| `AppFoundation.Drivers.*` | 适配宿主/原生 SDK 的要求 | 每协议/厂商/外部系统一个独立驱动项目：PLC、运动、视觉、SQLite、HIVE HTTP 等，各自只做外部适配 |
| `AppFoundation.UI.Wpf`、`AppFoundation.UI.Avalonia` | `net10.0-windows` / `net10.0` | 设备程序：启动 IHost、同一进程提供 WebAPI、承载本地 HMI；组合具体模块与驱动 |
| `AppFoundation.UI.Wpf.Controls` | `net48;net10.0-windows` | WPF 可复用控件类库：只放控件 API/行为与结构性视觉，不放应用品牌色/主题风格 |
| `AppFoundation.UI.Wpf.Standalone` | `net48`（WPF，现场验证） | 单机验证宿主：引用共享核心与控件库，并在启动项目自己的 Theme 中做二次样式封装 |
| `AppFoundation.UI.Blazor` | `net10.0` | 浏览器客户端，通过 WebAPI 访问设备；不直接持有驱动/SDK |
| `tests/*` | `net10.0` | 业务、驱动适配、Presentation 的自动化测试；UI 运行不能造假，Windows/WPF 在 Windows 验收 |

HMI 不是单独的后台服务或驱动；它是 WPF/Avalonia 设备程序中的 UI 模块。SQLite 持久化、HTTP 客户端/认证、报警 outbox 等按各自的业务边界放在独立驱动或 `Clients.Http`，不把 SQL/SDK/HTTP 细节带进 ViewModel。

## B4 — 运行结构与 UI 访问

- **每设备一个 WPF 或 Avalonia 设备程序**；程序启动时初始化 `IHost` 通用主机，同一进程承载 Business、驱动、WebAPI 和本地 HMI。窗口关闭/程序退出时 IHost、WebAPI、后台服务一起停止，不默认后台驻留。
- 本地 WPF/Avalonia HMI 通过同一 DI 容器调用 Business 服务，不经过 HTTP 自调用；授权、命令仲裁、幂等与错误规则仍由 Business/应用服务执行。
- **Blazor Web 是跨机器 WebAPI 客户端**（平板可作为调试设备）。本地 HMI、Blazor 会话/其他 UI 可同时读写同一设备；所有写/运动命令进入设备程序的统一应用服务/命令仲裁入口，不允许各 UI 自行假设独占或自行加锁。
- WebAPI 只作传输层：接收请求、调用应用服务并返回 DTO；不实现业务规则、不直接访问驱动。WebAPI 的跨机器访问必须有认证、授权、TLS/网络安全与审计；具体认证协议/部署拓扑可以作为后续设计，不改变本基线。
- 业务是否/hard real-time 由后续专题确认，但**普通 WPF/Avalonia + IHost 进程不是安全级控制器**：急停、安全门、安全联锁、硬实时伺服闭环等不能按本基线自动视为可由该进程实现；若确需 .NET 承担，必须另立实时/安全架构评审和认证方案。

## B5 — MVVM、DI 与契约

- 统一使用 `CommunityToolkit.Mvvm`；共享 ViewModel 只依赖 UI 中立的服务契约、BCL 与工具包。ViewModel 不访问 SQL、HTTP、SDK、驱动或 UI 框架类型。
- 本地 HMI 在 DI 中注册 Business 的服务实现；Blazor 在 DI 中注册 `Clients.Http` 的 HTTP 实现；两边共享同一组应用服务契约与 DTO。HTTP 协议细节局限在 HTTP 客户端/端点适配中，不进入 ViewModel。
- 使用 Microsoft DI；每个模块提供显式 `AddXxx()` 扩展，组合根只调用扩展。禁止程序集扫描/自动注册、静态 `ServiceProvider`、ViewModel Locator 和第二套 IoC 容器。
- 服务/驱动默认 Singleton（无当前 UI 状态、可并发）；ViewModel 为 Scoped（桌面每个窗口/Blazor 每个 circuit）。并发安全由设备程序/应用服务和驱动自己保证。
- 接口只用于真实的可替换边界或测试点；不为了“可扩展”制造通用仓储/管理器/万能消息接口。

## B6 — 数据、持久化、身份与报警边界

- **SQLite + Dapper**：已决定 `Microsoft.Data.Sqlite` 10.0.16 + `Dapper` 2.1.100；不使用 EF Core。SQLite 只承担本地低容量、事务型数据：用户/角色/权限、配方、参数、报警/审计、HIVE outbox、schema 版本等。
- 高频、长期原始采集历史走独立的 `IHistoryStore` 端口；SQLite 不是历史数据库。历史存储的具体产品/格式待实际采样率、tag 数、保留期数据确定，不提前加数据库包。
- **权限**：初始 RBAC 层级为操作员 → 维护人员 → 调试人员，管理员单独；单父角色继承、每用户一个角色、权限可编辑；以 Business 授权检查为准。初始权限矩阵见 [HMI 角色、权限与本地登录](hmi-access-control.md)。
- **登录**：本地 SQLite 保存密码 Hash，使用 .NET 内置 PBKDF2-HMAC-SHA256 + 每用户随机盐 + 版本化参数；不存明文密码、不可逆保存之后也不得记录 Hash。WebAPI 使用同一用户/权限源或受控服务身份的方式待认证设计确认，不能明文传输密码。
- **报警**：本地 HMI 报警复位反馈目标 ≤100 ms（目标硬件实测）；本地复位与 HIVE 上报分离，SQLite 事务保存报警状态和 outbox，HIVE HTTP 后台异步至少一次投递并带唯一 EventId。报警产生/确认/复位均生成事件。
- 采集数据带源时间戳、采集时间、质量和序号；业务层/驱动层处理超时、重连、背压和失败状态，不能把旧值当实时值显示。
- 生产 WebAPI/Blazor 跨机器访问、操作员身份、客户凭据、OT/IT 网络边界、日志/审计等安全要求在实现前按 Security 文档补齐；验证用无认证 loopback 模式不能直接上生产网络。

## B7 — 驱动与 SDK 规则

- 一个协议/厂商/外部职责一个独立 Driver 项目；驱动只做外部适配（连接、读写/订阅、协议/内存、I/O 和错误转换），不写业务规则、不碰 UI、不调用其他驱动。
- 设备 SDK 通过原生 x64 P/Invoke 接入；必须封装调用约定、结构体布局、编码、句柄/非托管内存所有权、线程限制、超时和清理。原生崩溃会杀死设备程序的 HMI + IHost + WebAPI，需有最小复现、回归测试和现场恢复策略。
- 每个驱动和外部系统的实际操作所需能力、协议、重试/幂等语义等仍按具体业务用例设计；不把它们作为架构确认的前置条件。

## B8 — 工程底线

- 代码约定、单元测试命名（PascalCase + `Test` / 异步 `AsyncTest`）、私有字段 `_camelCase`、简短注释、渐进式文档、固定维护计划与根因模式继续遵守 [AGENTS.md](../AGENTS.md)。
- 测试使用已确认的 MSTest SDK；核心业务、驱动和 Presentation 要有自动化测试；Windows x64/WPF/真实硬件/SDK 的验收只能在对应环境完成，不能以 Mac 编译替代。
- 公开 GitHub 仓库 [CharlesWai/gearheart](https://github.com/CharlesWai/gearheart) 已接入；GitHub Actions CI（macOS + Windows）已用锁文件还原、构建并通过各 5/5 测试；CD 目标与发布策略已定，待应用项目与 release workflow 落地。仍不新增 DSH 插件/MCP。
- **NuGet 规则继续生效**：已确认的包和新增决定按依赖文档执行；任何新包需确认。`Microsoft.Data.Sqlite`/Dapper 已决定但当前切片尚未引用。

## B9 — .NET Framework 4.8 单机 WPF 与客户 UI 复用边界

新增场景：临时接到的单机 WPF 程序使用 .NET Framework 4.8 SDK，并有客户自己的 UI 风格/控件库。本基线的处理是：

- **共享核心完整复用，平台宿主按需替换**：`Business`、`Presentation`、`Hosting`、共享契约以及支持 net48 的驱动/SQLite 持久化可被 net48 WPF 引用；`DeviceHosting`（.NET 10 WebAPI）、`Clients.Http`、`UI.Avalonia`、`UI.Wpf`（.NET 10 参考宿主）、`UI.Blazor` 不参与 net48 单机复用。不能要求 .NET 10-only WebAPI/Blazor 在 net48 中运行。
- **拆分 Hosting**：`AppFoundation.Hosting` 为 netstandard2.0 可复用通用主机；`AppFoundation.DeviceHosting` 为 .NET 10 WebAPI 专用。单机 WPF 可用 `Hosting` 初始化 IHost，但不启动 WebAPI。
- 单机 WPF 使用 IHost，新增 `Microsoft.Extensions.Hosting` 10.0.16 及 Microsoft.Extensions.* 传递依赖（D19，已确认）；其 `net462`/`netstandard2.0` 资产支持 net48。
- **客户 UI 风格/控件库只在客户 WPF UI 项目/程序集**；Business、Presentation、Hosting、Drivers、DeviceHosting 不得引用任何 WPF 控件库或客户命名空间。Presentation 不写 WPF 控件/样式/主题；客户 UI 只绑定共享 ViewModel 与调用共享服务。
- 任何模块的职责越界由项目引用和后续架构测试强制：Business 不引用 UI/Driver/ASP.NET Core；Presentation 不引用 WPF/Avalonia/Blazor/Driver/SQL/HTTP 实现；Drivers 不引用 UI/Presentation/其他驱动；Hosting 不引用 ASP.NET Core/UI；WebAPI/客户端只做传输适配。
- 详细目标框架、各模块禁止引用和建议架构图见[单机 .NET Framework 4.8 WPF 与模块复用边界](single-machine-portability.md)。

## B10 — WPF 控件库与各 UI 启动项目的样式层

- 可复用 UI 控件放在独立的 `AppFoundation.UI.Wpf.Controls` 控件类库中；该库只包含控件 API、行为和与控件结构有关的通用视觉，不包含某个应用/客户的品牌色、字体、主题或业务文案。
- **对应 UI 的启动项目负责本应用的二次样式封装**：在启动项目的 Theme/Style/ResourceDictionary 中定义颜色、字体、模板和相关样式（可基于控件库的样式扩展或派生控件）。该启动项目的主题不得反向污染控件库或其他 UI。
- `Presentation` 只提供 UI 中立的 ViewModel、命令和状态，不包含 WPF 样式、控件模板、客户控件库或任何 UI 类型。
- 控件库不引用 Business/Presentation/Driver；UI 启动项目/组合根按需引用控件库、共享核心与驱动。客户自定义 UI 控件库也只在其 UI 项目中引用，共享核心不得引用。
- 当前首批验证落地：net48 单机 WPF 启动项目使用 `AppFoundation.UI.Wpf.Controls`，但主题、颜色与二次样式定义在该启动项目内。

## B11 — 本地化资源与文案职责边界

- 所有用户可见文案必须来自可本地化资源（`.resx`）；业务规则、协议、持久化数据和日志不依赖界面语言，错误用稳定的错误码/状态表达。
- 共享 ViewModel 的文案资源属于 `AppFoundation.Presentation/Resources`；每个 UI 启动项目只拥有自己的窗口标题、菜单及该 UI 专属文案，放自己的 `Resources`。
- `AppFoundation.Business` 和 `Drivers.*` **不返回最终展示文案**；它们返回错误码、结构化状态或 DTO。原始异常/SDK 诊断信息不得直接作为操作员提示显示，由 ViewModel 映射为本地化文本。
- WPF/Avalonia 控件类库与其主题**不内含应用/客户专属文案**；使用方通过 Content/Header 等属性传入由资源提供的文案。客户 UI 自己的资源只由客户 UI 项目维护。
- 本地化不是协议或数据库字段的业务值；不要持久化可翻译文本作为业务标识，不要把界面文案放进 Business 规则或 Driver。
- 实现已确认并写入源码：`.resx` + `ResourceManager` + 共享 `ILocalizationService`，不新增 i18n 包；中性英语 + `zh-CN` 卫星资源；通过 `INotifyPropertyChanged`/`CultureChanged` 在运行中即时切换语言，无需重启。详见[国际化方案](i18n.md)（D20）；CI 构建与测试已通过，交互式 UI 未验收。

## 不在本次基础架构确认中

以下内容后置，不作为本次确认/开工前置条件：

- 具体 PLC、运动控制器、相机型号与 SDK、协议、参数地址/类型、采样周期；
- 具体 MES/文件/HIVE 接口、鉴权、payload、字段映射、重试/去重/保留策略；
- 具体 HMI 页面/操作命令、报警定义与阈值、配方业务、工艺流程图；
- 具体的角色/参数/诊断界面与命令权限矩阵的细项（初始架构和可编辑模型已定，细节后续确认）；
- 采样数据量、历史保留周期、时序库选型；
- 硬实时闭环/插补/安全联锁的实现方案与安全认证（该项需要单独立项；不阻塞普通 HMI/数据采集架构开发）。

## 实施状态

1. 2026-12-27 本基线 B1–B11 获用户确认，确认清单同步记录；具体业务专题仍后置。
2. 用户随后要求先落地 B9 的 net48 WPF 单机验证；已创建最小共享 Business/Presentation/Hosting、SystemInfo 驱动、独立 WPF 控件类库和 net48 单机启动项目。
3. 测试项目为 `tests/AppFoundation.Presentation.Tests`（net10.0/MSTest）；GitHub Actions run 52066248976 已在 macOS 与 Windows 构建并通过各 5/5 测试（Windows job 含 WPF 构建）。当前本机 macOS 仍无 SDK，WPF 交互式窗口尚未人工验收。
4. 业务专题、真实驱动和新增包仍未获批；源码阶段不扩展没有真实用例的抽象。

## 如何确认

可以直接回复：**“基础架构确认”**。

如果只需改个别点，请指定编号，例如：**“B3 的 Clients.Http 暂不建项目；B6 的权限矩阵调整…；其余确认”**。
