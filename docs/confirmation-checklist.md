# 确认清单

> 本文件是**详细决策台账**。[基础架构与主要模块确认基线](architecture-baseline.md) 的 B1–B11 已获确认；随后已创建 net48 WPF 单机验证项目、控件库与最小共享骨架（尚未在本机还原/构建）。下面的 D14/D15–D18 业务细节仍后置，不代表已经进入对应真实业务实现。
>
> 后续新增/调整依赖或进入具体业务前，仍需按下面的决策项逐项确认；不要再把本页早期的“按推荐方案确认”当作当前开工指令。

## 推荐方案一页摘要

- 工作名 `AppFoundation`；一套 `Business` + 一套共享 `Presentation`（ViewModel）+ 三个常规 UI 宿主：Avalonia、WPF、Blazor Web App，另支持 B9 的 net48 单机 WPF 验证宿主。
- `Business`、`Presentation`、`Hosting` 使用 **`netstandard2.0`**；常规 UI 与测试项目使用 **`.NET 10`**；B9 单机 WPF 是 **.NET Framework 4.8**。真实设备程序是 WPF/Avalonia 的 .NET 10 进程（IHost + WebAPI），通过**原生 x64 P/Invoke**调用厂商 SDK；Windows x64 才能加载原生 DLL，驱动封装目标随宿主/互操作决定，见 D14。
- 面向全球：三份英文基础原则文档 [Product Principles](PRODUCT.md)、[Design Principles](DESIGN.md)、[Security and Threat Model](SECURITY.md) 与蓝图一起作为基线。
- 设备程序还包含 [HMI 功能](hmi.md)（含[角色/登录](hmi-access-control.md)、[持久化/HIVE](hmi-data.md)）；范围与未决问题见 D15，SQLite 包与访问方式已决定为 Microsoft.Data.Sqlite 10.0.16 + Dapper 2.1.100（D16/D17，不用 EF Core）。
- 主要业务是工控数据采集。已决定采集与 HMI 解耦、SQLite 仅作本地事务型存储、原始高频历史走独立 `IHistoryStore` 端口（D18），详见[数据采集架构方向](data-acquisition.md)。
- 单机 net48 WPF 需复用共享核心与客户 UI 控件隔离；共享核心/客户 UI 边界与 Hosting 拆分见[单机复用边界](single-machine-portability.md)（B9）；net48 通用 IHost 的 `Microsoft.Extensions.Hosting` 10.0.16 传递依赖见 D19。
- WPF 可复用控件独立为控件类库；各 UI 启动项目在本应用 Theme 中做二次样式封装（B10）。
- Avalonia 在 macOS 实际验证；Blazor 选 Web App `Interactive Server`，在浏览器验证；WPF 代码与原生视图照建，但**真实运行验收必须在 Windows 上进行**。
- ViewModel → 业务服务 → 业务层定义的驱动端口 → 独立驱动项目。每个驱动单独一个项目，只处理自己的外部技术。
- 使用 `CommunityToolkit.Mvvm` 与 Microsoft DI；所有模块通过各自项目中的 `AddXxx()` 扩展方法注册，不用程序集扫描，不引入第二套 MVVM/IoC 框架。
- 曾计划用“验证工单”薄切片验证链路；目前先落地的是 B9 的 net48 单机 WPF + 系统信息小驱动验证，尚未做真实硬件、数据库、登录或通用底层框架。
- 直接 NuGet 依赖只有下方 D5 表列出的几项；测试使用 Microsoft MSTest SDK；其余第三方包一律再确认。
- **不新增 DSH 插件，不连接任何 MCP server**；使用 DSH 现有文件/终端/桌面工具、Git CLI、编译器/测试。
- Git 使用本地 `main` 起始；本次文档作为独立提案提交；暂不配置远程仓库。GitHub 账户/仓库由你稍后提供，届时按 D12 接入 GitHub Actions CI/CD。

## 逐项确认

### D1 — 工作名与首轮范围

推荐：以 `AppFoundation` 为工作名和项目/命名空间前缀；首轮范围是框架工程基线 + 一个验证用“工单”模块 + 一条“宿主系统信息”驱动，不提前做真实业务领域、登录、数据库、安装包或正式发布流水线。**真实业务等你后续介绍后再单独设计；验证工单不是最终业务模型。**

如你有正式名称或真实业务领域替代“验证工单”，请在回复中直接给出。

### D2 — 目标框架、UI 宿主与 SDK

推荐：

- 基础类库 `Business`、`Presentation`、`Drivers.*` 使用 **`netstandard2.0`**；Avalonia 目标 `net10.0`；WPF 目标 `net10.0-windows`（`UseWPF=true`）；Blazor 目标 `net10.0`，选择 **Blazor Web App + Interactive Server**，只监听 `localhost`；测试项目目标 `net10.0`。
- 基础类库只用 `netstandard2.0` 可用的 API；首轮用 `DateTimeOffset.UtcNow` 取得创建时间，用 BCL `DataContractJsonSerializer` 读写 JSON，不为此新增包或给类库改多目标。
- 安装官方 **.NET 10 SDK** for osx-arm64（构建 UI/测试和 netstandard2.0 类库都用它），并用 `global.json` 固定实际版本。
- macOS 日常构建/测试使用不包含 WPF 的解决方案筛选器；WPF 构建与运行在 Windows 上验收。
- 共享 ViewModel，**不共享 XAML/Razor 视图**；不引入 Browser WASM、MAUI 或跨平台 XAML 兼容层。

详见[框架蓝图第 4 节](framework-blueprint.md#4-三套-ui-的共享边界)。

### D3 — 分层、MVVM 与 DI 规则

推荐：

1. 业务层定义自己需要的驱动端口；驱动项目引用业务层并实现端口；UI 只在组合根绑定具体驱动。运行调用方向仍是 ViewModel → Service → Driver。
2. `Business` 不引用驱动；`Presentation` 不引用驱动或任何 UI 框架；驱动不引用 UI、ViewModel 或其他驱动。
3. 使用 `CommunityToolkit.Mvvm` 的 `ObservableObject`/`[ObservableProperty]`/`[RelayCommand]`/`ObservableValidator` 等；不引入 ReactiveUI、Prism 等。
4. 使用 Microsoft DI；每个模块在自己的项目中用显式 `IServiceCollection` 扩展方法（`AddWorkItems()`、`AddWorkItemJsonStore(...)` 等）注册；组合根只调用它们。不用服务定位器、静态 `ServiceProvider`、反射扫描或约定注册。
5. 驱动和业务服务默认 Singleton；ViewModel 为 Scoped（桌面端每个窗口一个作用域，Blazor 每个 circuit 一个作用域）。

详见[框架蓝图第 2–6 节](framework-blueprint.md#2-分层与调用方向)及 [AGENTS.md](../AGENTS.md)。

### D4 — 首轮验证模块与驱动边界

推荐：

- **验证工单**：标题（去空白后 1–80 字符）、低/普通/高优先级、待处理/已完成状态、创建时间；只允许“待处理 → 已完成”。页面可加载、筛选、新建、标记完成、刷新并显示错误/忙碌状态。
- 驱动一 `AppFoundation.Drivers.WorkItems.Json`：实现业务层端口，只做 JSON 文件读写、路径和 I/O 处理；为保持 `netstandard2.0` 且不加序列化 NuGet 包，使用 BCL `DataContractJsonSerializer`；不写业务状态机和 UI。
- 驱动二 `AppFoundation.Drivers.SystemInfo`：实现业务层端口，只通过 BCL 读取宿主环境；在 Blazor 中显示的是服务器宿主，界面会明确标注。
- 不为首轮引入通用 Repository、UnitOfWork、MediatR、对象映射或通用 `Result<T>` 框架；也不为每个小函数造接口。

详见[框架蓝图第 7 节](framework-blueprint.md#7-首轮参考模块验证工单)。

### D5 — 直接 NuGet 依赖

推荐批准以下**直接依赖与确切版本**（目前都尚未安装）：

| 包 ID | 版本 | 用途 |
|---|---:|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | 共享 ViewModel 的 MVVM 工具包 |
| `Avalonia` | 12.2.2 | Avalonia 核心 |
| `Avalonia.Desktop` | 12.2.2 | Avalonia 桌面宿主 |
| `Avalonia.Themes.Fluent` | 12.2.2 | Avalonia Fluent 主题 |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.16 | 模块注册扩展所需的 DI 抽象 |
| `Microsoft.Extensions.DependencyInjection` | 10.0.16 | Avalonia/WPF 组合根使用的 Microsoft DI 容器 |
| `MSTest.Sdk` | 4.5.3 | 测试项目的 SDK/组件 |

不批准未列出的直接包：没有 AutoMapper、MediatR、FluentValidation、Serilog/NLog、Newtonsoft.Json、Moq、FluentAssertions、额外 Avalonia 控件/字体/诊断包、browser/UI 自动化包等。Blazor 的 DI 与 ASP.NET Core 共享框架自带，不再添加 NuGet 包；Microsoft.Extensions.* 的其他扩展包也不在基线内。

详见[依赖与离线基线](dependencies.md)。

### D6 — 传递依赖的处理

推荐：批准 D5 中的包以及它们正常解析出的**完整传递依赖闭包**；首次还原后会把锁定文件与完整包清单留档，若出现异常或额外的直接依赖，先停下再确认。

选择 `netstandard2.0` 会额外带入一些 Microsoft 兼容性传递包（已核实包括 `Microsoft.Bcl.AsyncInterfaces`、`System.ComponentModel.Annotations`、`System.Memory`、`System.Runtime.CompilerServices.Unsafe`、`System.Threading.Tasks.Extensions` 等，最终以锁文件为准）。D5 的**直接包清单不变**；这些兼容包一并请你在 D6 中确认。

如果必须逐个审查传递依赖，请回复说明；我会先只解析包清单给你逐项确认，再继续写源码/还原。

### D7 — 离线包交付方式

推荐 **方案 B**：Git 只跟踪源码、集中版本与 `packages.lock.json`；另生成 `offline-packages` 归档（带 SHA-256 校验），包含还原所需 `.nupkg` 和许可文件，供断网时作为本地源。

其他选项：A 把 `.nupkg` 提交进 Git（单仓库最方便但仓库含二进制）；C 只靠这台机器已有 NuGet 缓存（最省事但不能保证干净目录离线还原）。.NET SDK 需另行安装或携带；如连未装 SDK 的气隙机器也要从零开始，请说明。

详见[依赖与离线基线第 5 节](dependencies.md#5-离线策略请选择)。

### D8 — DSH 插件与 MCP

推荐：**首轮不新增插件、不连接 MCP**。使用 DSH 现有文件/终端/后台任务、Git CLI、编译器/测试与桌面观察能力；`AGENTS.md` 已由 DSH 内置的 agent-instructions 机制实际加载。当前 Desktop 安装没有 C# LSP 或浏览器 MCP 包，所以不把它们写成现成能力；后续若确实需要，再按准确包名和离线影响单独确认。

详见[DSH 工具与 MCP](dsh-tooling.md)。

### D9 — Git 起始方式

推荐：本地 `main` 分支起步，先把文档提案提交为一个独立提交；**在 GitHub 账户/仓库提供前**不添加远程、不推送、不加 Git LFS、不提交离线包。之后小步提交，使用 Conventional Commits 前缀；每个提交保持可构建（源码阶段开始后）。提供 GitHub 仓库后，remote 与 CI/CD 按 D12 落地。

### D10 — WPF 的验收边界

推荐接受：当前会话在 macOS 上，**不能完成 WPF 的真实运行验收**。首轮会创建并静态检查 WPF 项目；Windows 上的构建、自动化测试可以与 GitHub Windows runner 配合，但只有 Windows 上实际运行并完成同样核心场景后，才把它标记为验收完成。若没有 Windows 交互环境，交付中会明确写“WPF 待 Windows 运行验证”，不会用 mac 上编译成功或 CI 构建成功代替。

如你能提供 Windows 主机/运行方式，请在回复中说明；无法提供也请明确。

### D11 — 获批后的实施与验收

推荐按[框架蓝图第 11 节](framework-blueprint.md#11-获批后的实施顺序)实施：SDK → 工程基线 → Business+测试 → Drivers+测试 → Presentation+测试 → Avalonia → Blazor → WPF/Windows 验证 → GitHub CI → 离线与验收。

验收以[框架蓝图第 9 节](framework-blueprint.md#9-测试与验收)的场景为准；每次只提交真实运行过的结果，无法验证的项明确列出。

### D12 — GitHub CI/CD（CI 已落地）

已落地：公开仓库 [CharlesWai/gearheart](https://github.com/CharlesWai/gearheart) 已创建，`.github/workflows/ci.yml` 在 `push`/`pull_request`/`workflow_dispatch` 上运行 macOS 与 Windows 两个 job：按 `global.json` 安装 .NET SDK、按 `packages.lock.json` 以 locked 模式还原、构建并测试（Windows 包含 WPF 构建；macOS 使用 `AppFoundation.macOS.slnf`）。只使用 GitHub 官方基础 Action，并固定在确切的 commit。CI 可以使用 nuget.org 还原已锁定的包；本地离线开发仍待 D7 选择本地源。

CD 不在现在虚构：等真实业务与部署目标（桌面安装包、Blazor 服务等）明确后再确认发布步骤、环境密钥、签名与回滚。真正操作前由你提供仓库地址/名称；不要把密码、PAT 或私钥发到对话或提交里。

实际结果：run 52066248976 在 macOS 与 Windows 均通过构建和 5/5 测试；详见 [CI/CD 基线](ci-cd.md)。

### D13 — Product, Design, and Security Principles

推荐接受三份新增的英文基础原则文档，与现有框架蓝图一起作为同一基线：

- [Product Principles](PRODUCT.md)：产品定位、服务对象、决策优先顺序、面向全球与离线等产品承诺；
- [Design Principles](DESIGN.md)：分层与依赖方向、MVVM、错误与状态、无障碍、本地化/全球适用与原生体验；
- [Security and Threat Model](SECURITY.md)：资产、信任边界、首批威胁与控制、安全评审触发条件与漏洞报告边界。

三份文档的权威语言是英文，服务全球读者；现有内部架构/交接文档暂保持中文。第一轮验证仍只做本地验证与演示数据，不因这些原则而宣称生产可用。若你对其中原则有不同意见，请指出文件与小节。

### D14 — 工业业务生产化架构增补

已收到你的真实业务范围（PLC、MES、文件服务器、HIVE、运动控制、视觉），以及最新答复：每设备一个 WPF/Avalonia 设备程序、启动时初始化 IHost 通用主机、同一进程承载业务/驱动/WebAPI，Blazor 通过 WebAPI 访问；窗口关闭/程序退出时 IHost 与 WebAPI 一起停止；厂商 SDK 通过原生 x64 P/Invoke 接入（不再规划旧 .NET Framework SDK 适配子进程）；**平板作为调试设备通过 Blazor 网页跨机器访问，多个 UI 可同时读写同一设备**；.NET 承担实时闭环/插补/安全联锁的期望。

推荐按[工业集成业务范围与架构适配评估（第二版）](industrial-integration.md)和[设备程序、旧版 SDK 与实时边界](device-runtime.md)修订方向：

- **A1 — 每设备一个 WPF/Avalonia 设备程序，启动时初始化 IHost**：每设备一个桌面设备程序；启动时创建 `IHost` 通用主机，**同一 IHost/进程**承载 Business、设备服务、驱动和 WebAPI。WPF/Avalonia 本地 UI 走进程内业务服务；Blazor 经该 WebAPI 进入同一业务服务；WebAPI 入口不直接访问驱动。**窗口关闭/程序退出时 IHost 与 WebAPI 一起停止（已确认）**，不默认后台驻留。**平板通过 Blazor 跨机器访问、多个 UI 同时读写同一设备（已确认）**；所有写/运动命令必须经过设备程序统一的应用服务/命令仲裁入口，设计状态校验、串行化或排队、幂等、超时/取消、冲突返回；设备粒度与权限/并发语义仍待确认。
- **A2 — 原生 x64 P/Invoke 与目标框架**：核心 Business/Presentation 保持 `netstandard2.0`；WPF/Avalonia 设备程序使用 .NET 10（WPF 候选 `net10.0-windows`；Avalonia 加载 Windows 原生 SDK 时运行于 Windows x64）。厂商 SDK 通过**原生 x64 P/Invoke**调用；**不再规划旧 SDK 适配子进程，也不要求厂商提供 .NET 10 托管 SDK**。驱动封装目标随宿主/互操作需求决定，不强制 `netstandard2.0`；Windows 64 位原生 DLL/头文件/许可证和调用约定待清单确认。
- **A3 — 网络与可靠性**：保留离线开发要求，但生产需处理 MES/HIVE/文件服务器断网、重试、幂等、暂存与恢复。
- **A4 — 实时与安全边界**：如果由厂商控制器执行闭环/插补、.NET 仅下命令和监控，则可承接；若 .NET 在普通 Windows 上自行计算硬实时闭环/插补，当前不能确认；安全级联锁须按风险评估由安全控制器/安全回路承担，普通 .NET 进程不能自动承诺。
- **A5 — 生产安全**：跨机器 WebAPI 访问和多 UI 同时读写已确认，因此必须补齐用户认证、调试/操作/只读角色授权、审计、Blazor 与设备 WebAPI 之间的 HTTPS/TLS/服务凭据、OT/IT 网络边界与危险命令控制；Blazor loopback 验证不能直接用于生产。
- **A6 — 业务域与驱动边界**：不造万能驱动；按业务能力/协议/厂商独立建模。
- **A7 — 模拟与验证**：模拟驱动用于无硬件 CI；真实 SDK/硬件/客户系统必须在 Windows x64 上验收，不以 Mac 编译成功代替。

请优先回答[设备程序、旧版 SDK 与实时边界](device-runtime.md)第 8 节：设备程序粒度与 WPF/Avalonia 二选一、**Blazor 宿主部署位置与平板调试权限、用户认证方式**、实时/安全的具体含义与指标、各 SDK 的原生 DLL/P/Invoke 清单，以及生产 Windows 版本。客户 HIVE/MES/文件服务器的接口与数据流仍待补充。D14 只是方向确认，不授权添加任何 SDK、NuGet 包、工具或直接开始源码；原生 DLL、NuGet 包和版本仍按确认规则处理。

### D15 — HMI 功能（主要设计已决策；业务细节待确认）

已收到你的 HMI 答复：HMI 集成在现有 WPF/Avalonia 桌面界面；使用工控触摸屏或可触摸普通 Windows PC；HMI 需要读写 PLC 参数等；报警复位要立刻响应、尽量低延迟；操作员/调试/维护角色分级、权限可编辑可继承；本地 SQLite 校验密码 Hash 登录；配方、报警、参数需要 SQLite 持久化；报警通过 HTTP 发送到 HIVE。

依据你“按专业角度决定”的授权，以下事项已决定：

- HMI 仍是同一 WPF/Avalonia 设备程序中的 UI 功能，复用共享 ViewModel、Business、IHost 与统一命令仲裁入口，不直接访问驱动、不承担安全级联锁；
- RBAC 权限模型、初始角色/权限矩阵与本地 SQLite 密码 Hash（PBKDF2-HMAC-SHA256，BCL 无新增包）见 [HMI 角色、权限与本地登录](hmi-access-control.md)；初始层级“操作员 → 维护 → 调试”，管理员单独；单父角色继承，每用户一个角色；
- SQLite 持久化由独立驱动实现业务端口；本地 HMI 报警复位反馈目标 **≤100 ms**（需目标硬件实测），本地复位路径不等待 HIVE；HIVE outbox 后台 HTTP 至少一次投递；见 [HMI 持久化、报警延迟与 HIVE 上报](hmi-data.md)。
- 数据采集边界见[数据采集架构方向](data-acquisition.md)（D18）。

仍需确认：PLC 参数分组/范围/联锁/写后回读；触摸屏分辨率/Windows 版本；复位是否需等待 PLC 确认；HIVE HTTP 接口/鉴权/payload/重试/幂等；参数权威来源、配方版本/保留/备份；本地 HMI 与 Blazor/WebAPI 是否共用账号；数据库文件防篡改。D15 的业务细节尚未全部确认。

### D16 — SQLite NuGet 依赖（已决定）

依据你的授权，决定使用直接包 **`Microsoft.Data.Sqlite` 10.0.16**（MIT）作为 SQLite ADO.NET 提供程序。已知传递依赖包括 `Microsoft.Data.Sqlite.Core` 10.0.16、`SQLitePCLRaw.bundle_e_sqlite3` 2.1.14（Apache-2.0）、`SQLitePCLRaw.core`、`SQLitePCLRaw.provider.e_sqlite3`、`SQLitePCLRaw.provider.dynamic_cdecl`、`SQLitePCLRaw.lib.e_sqlite3` 等；完整闭包由首次还原后的 `packages.lock.json` 确认。当前仍未安装、未还原；整体架构确认前不开始源码。若以后要 SQLite 静态加密，另行确认额外包。

### D17 — SQLite 访问方式（已决定：Dapper）

`Microsoft.Data.Sqlite` 是 ADO.NET 提供程序，不是 ORM；Dapper 和 EF Core 都叠加在它之上。

- **已决定使用 Dapper 2.1.100 + Microsoft.Data.Sqlite 10.0.16**；不采用 EF Core，也不以纯手写 ADO.NET 作为默认。
- Dapper 负责参数化 SQL/结果映射；保留显式 SQL、显式事务、显式 schema 版本迁移；对报警+outbox 的本地事务和高频采集场景更可控、开销更低。
- Dapper 2.1.100 的 net10.0 资产没有额外 NuGet 依赖（已查 nuspec）；许可为 Apache-2.0。它不负责迁移，迁移用显式 SQL 脚本。
- EF Core 会带入更多关系型/核心/提供程序包、迁移工具、变更追踪与 LINQ 隐式行为；对数据采集类设备程序不作为首选。
- 不可同时混用 Dapper 和 EF Core。D16 仅覆盖 `Microsoft.Data.Sqlite`，D17 追加 `Dapper` 2.1.100；当前均未安装。

详见 [HMI 持久化、报警延迟与 HIVE 上报](hmi-data.md) 第 6 节。

### D18 — 数据采集架构方向（已决定）

你的程序主要是工控数据采集业务。依据你的授权，采用以下方向：

- 采集在 IHost 的后台服务中执行；每协议/厂商一个驱动，UI/ViewModel 不轮询 SDK；
- **SQLite 只存低容量事务型数据**（用户/角色、配方、参数、报警、outbox、审计），**不作为高频原始历史库**；
- 从第一天定义独立的 `IHistoryStore` 端口；历史存储与 SQLite 分离，具体时序存储待实际采样频率/标签数量/保留期数据后确认，不提前新增数据库包；
- 采集数据带源时间戳、采集时间、质量/状态与序号；使用有界流水线/批量写入/背压，采集失败要显示为过期/不可用，不得展示旧值当实时值；
- 扩展方向为边缘缓存/断点续传 → 中央历史库；HMI/Business 不依赖具体历史库。

待现场数据：tag 数、采样周期、保留天数、可接受丢失窗口、存储/查询需求。详见[数据采集架构方向](data-acquisition.md)。

### D19 — 单机 .NET Framework 4.8 通用主机依赖（已决定）

你补充了单机 WPF、.NET Framework 4.8 SDK、客户自定义 UI 风格/控件库且要复用共享架构的场景。基础架构基线新增 B9：共享核心（Business、Presentation、Hosting、支持 net48 的驱动/SQLite 持久化）可复用；.NET 10-only WebAPI/Blazor/Avalonia 宿主不参与；Hosting 拆为 netstandard2.0 通用部分与 .NET 10 WebAPI 部分；客户 UI 控件库只在客户 UI 项目引用。

用户已要求 net48 单机 WPF 使用 `IHost` 通用主机，故决定新增直接包 **`Microsoft.Extensions.Hosting` 10.0.16** 及其 Microsoft.Extensions.* 传递依赖（已核实包内有 `net462`/`netstandard2.0` 资产）。当前尚未还原/安装，构建需在 Windows + .NET SDK 环境进行。详见[单机复用边界](single-machine-portability.md)与[依赖基线](dependencies.md)。

### D20 — 国际化（i18n）方案（已决定）

资源归属与文案边界为基线 B11：共享 Presentation/各 UI 拥有各自资源，控件库不含应用文案，Business/Driver 只返回错误码/结构化状态，用户可见文案必须走可本地化资源。

用户已确认实现方式：**.NET 内置 `.resx` + `ResourceManager` + 共享 `ILocalizationService`，无重启即时切换**；不新增第三方 i18n NuGet 或 `Microsoft.Extensions.Localization`。采用中性英语 + `*.zh-CN.resx` 卫星资源。已实现 `INotifyPropertyChanged`/`CultureChanged` 通知、WPF 语言绑定和语言选择器；详见[国际化方案](i18n.md)。

## 本次确认不包含

- 任何未列出的 NuGet 包、DSH 插件或 MCP；
- 安装真实设备驱动、数据库、登录授权或云服务；
- 在未收到 GitHub 账户/仓库前的远程配置、推送、Actions workflow，或任何未确认部署目标的发布；
- 首轮真实业务实现、部署实施或开源许可证选择；
- 在未得到你确认前开始写源码。
