# AppFoundation

[![CI](https://github.com/CharlesWai/gearheart/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/CharlesWai/gearheart/actions/workflows/ci.yml)

> **仓库代号：Gearheart（齿轮之心）— 工业现场每一次采集，都汇成这颗可复用的心。**
> **GitHub：** [CharlesWai/gearheart](https://github.com/CharlesWai/gearheart)（Public）
> **当前阶段：基础架构已确认（B1–B11）；net48 单机 WPF 验证项目已由 GitHub Actions CI 构建、测试通过。**
> 本机 macOS 仍无 .NET SDK，未本地构建；WPF 的交互式窗口验收仍需 Windows。

`AppFoundation` 是当前使用的工作名，用作解决方案、项目与命名空间前缀；如果已有正式名称，在开工前替换即可。

目标是用一套共享的业务层和 MVVM ViewModel，支撑三个 UI 宿主：

- **Avalonia**：在 macOS 上开发与运行；
- **WPF**：面向 Windows；
- **Blazor Web App**：在浏览器中验证业务与 UI。

另外按 B9/B10 支持 **.NET Framework 4.8 单机 WPF 宿主**，复用同一套共享核心；可复用 WPF 控件放在独立控件类库，**应用/客户的主题和二次控件样式留在各 UI 启动项目**。

驱动层按外部职责拆成独立项目，业务层通过自己定义的端口调用驱动。所有模块显式地用扩展方法注册到 Microsoft DI 容器，不引入额外 MVVM 框架或 IoC 容器。

按照后续补充的约束：**Business、Presentation、Hosting 及 Driver 等可复用类库使用 `netstandard2.0`**；Avalonia、WPF、Blazor 及测试项目使用 **.NET 10**；net48 单机 WPF 是已批准的另一宿主。当前只做最小验证切片；具体业务在后续确认后另行设计。

这是面向全球的框架：产品、设计与安全三份基础原则文档以英文为权威版本，用户可见界面遵循可本地化与无障碍设计原则。

GitHub 仓库已接入并启用 Actions：Windows 与 macOS 均完成构建和测试。CD 目标已细化（见 [CD 目标平台与发布矩阵](docs/cd-targets.md)）：Avalonia 的 Linux/Windows 需 x64 + ARM64；Blazor 覆盖 Windows 宿主/容器与 Linux 容器/原生；Windows 交付 EXE 安装包 + ZIP；发布到 GitHub Releases，人工审批触发，签名按情况启用。release workflow 仍未创建。

已收到真实业务范围：公司内部 PLC 设备、客户 MES、客户文件服务器、客户 HIVE、运动控制与视觉，业务核心是**工业数据采集**；设备程序还内置 HMI。已明确每设备一个由 **WPF 或 Avalonia 启动的 IHost 通用主机设备程序**，同一进程承载业务、驱动和 WebAPI，Blazor 通过该 WebAPI 访问。已确认：窗口关闭/程序退出时 IHost 与 WebAPI 一起停止；厂商 SDK 通过**原生 x64 P/Invoke**接入；平板作为调试设备通过 Blazor 网页跨机器访问；多个 UI 可同时读写同一设备。Mac 用于开发且未来可能有 macOS 客户端。架构与模块边界已按[基础架构确认基线](docs/architecture-baseline.md)确认；并发命令语义、认证/授权、实时/安全边界与生产网络仍在进入相应业务前按[工业集成适配评估](docs/industrial-integration.md)及[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)确认。

## 单机 WPF 验证项目（.NET Framework 4.8）

按 B9/B10 先落地的最小垂直切片，用于现场环境验证：

| 项目 | 目标框架 | 作用 |
|---|---|---|
| `src/AppFoundation.Business` | `netstandard2.0` | 系统信息应用服务与驱动端口 |
| `src/AppFoundation.Drivers.SystemInfo` | `netstandard2.0` | 业务端口的最小宿主系统信息驱动 |
| `src/AppFoundation.Presentation` | `netstandard2.0` | 共享的 `SingleMachineValidationViewModel` |
| `src/AppFoundation.Hosting` | `netstandard2.0` | 通用 `IHost` 创建与内容根配置 |
| `src/AppFoundation.UI.Wpf.Controls` | `net48;net10.0-windows` | 独立 WPF 控件类库（`FieldButton`、`FieldCard`） |
| `src/AppFoundation.UI.Wpf.Standalone` | `net48`，x64 | 现场验证 WPF 启动项目，使用 IHost、共享 ViewModel 和控件库；主题/二次样式在 `Themes/AppTheme.xaml` |
| `tests/AppFoundation.Presentation.Tests` | `net10.0` | ViewModel 的 MSTest 测试（成功加载/失败反馈/IsBusy 复位） |

**Windows 构建/运行前置条件**：Windows x64、.NET SDK 10（`global.json` 为 `10.0.100`，允许 `latestFeature` 前滚）和 .NET Framework 4.8 Developer Pack/目标包。

```powershell
# 在仓库根目录执行
dotnet restore AppFoundation.slnx --locked-mode
dotnet build AppFoundation.slnx -c Debug
dotnet test --project tests\AppFoundation.Presentation.Tests\AppFoundation.Presentation.Tests.csproj -c Debug
.\src\AppFoundation.UI.Wpf.Standalone\bin\Debug\net48\AppFoundation.UI.Wpf.Standalone.exe
```

验证内容包括：WPF/IHost 启动、DI 组合、ViewModel 加载系统信息、刷新/错误/忙碌状态、控件库与应用主题的边界、English/简体中文无重启即时切换、窗口关闭时停止 IHost。**GitHub Actions 已在 macOS 与 Windows 通过 restore/build/test（各 5/5 测试通过）；本机 Mac 仍无 SDK，未在本地运行这些命令，WPF 交互式窗口仍需 Windows 验收。**

## 先读什么

| 文档 | 内容 |
|---|---|
| [**基础架构与主要模块确认基线**](docs/architecture-baseline.md) | **已确认的 B1–B11；包含 net48 WPF、控件库与样式层、i18n 资源边界** |
| [确认清单](docs/confirmation-checklist.md) | 详细决策台账；后续业务细节仍后置 |
| [框架蓝图](docs/framework-blueprint.md) | 分层、依赖方向、MVVM、DI、驱动边界、验证模块、验收与实施顺序 |
| [Product Principles](docs/PRODUCT.md) | 产品原则（英文，面向全球的权威版本） |
| [Design Principles](docs/DESIGN.md) | 设计原则（英文）：架构与 UI/UX、无障碍、本地化 |
| [Security and Threat Model](docs/SECURITY.md) | 安全与威胁模型（英文） |
| [工业集成适配评估](docs/industrial-integration.md) | PLC、MES、文件服务器、HIVE、运动控制、视觉对当前架构的适配与待确认问题 |
| [设备程序、旧版 SDK 与实时边界](docs/device-runtime.md) | 每设备一个程序、旧 SDK 目标框架、多 UI 访问与 .NET 实时/安全边界（D14 修订） |
| [HMI 功能与设备人机界面](docs/hmi.md) | 本地 HMI 的候选范围、交互要求、架构影响与待确认问题（D15） |
| [HMI 角色、权限与本地登录](docs/hmi-access-control.md) | 分级角色、可继承权限、本地 SQLite 密码 Hash 登录（D15） |
| [HMI 持久化、报警延迟与 HIVE 上报](docs/hmi-data.md) | 本地 SQLite 数据、低延迟报警复位、HTTP 上报，以及 D16/D17 SQLite 包与访问方式 |
| [数据采集架构方向](docs/data-acquisition.md) | 采集与 HMI 解耦、SQLite 边界、历史存储端口与已决策的工程方向（D18） |
| [单机 .NET Framework 4.8 WPF 与模块复用边界](docs/single-machine-portability.md) | 单机 net48 WPF 的共享核心复用、客户 UI 控件隔离与 Hosting 拆分（B9/B10/D19） |
| [国际化（i18n）方案](docs/i18n.md) | `.resx` + `ResourceManager` + 共享 `ILocalizationService`，English/简体中文无重启即时切换（B11/D20） |
| [仓库目录布局与离线维护](docs/repository-layout.md) | 物理项目目录、相对路径、生成物/离线包位置与离线交付前置 |
| [依赖与离线基线](docs/dependencies.md) | 已决定与待确认的 NuGet 包、版本、用途与离线方式 |
| [DSH 工具与 MCP](docs/dsh-tooling.md) | 当前环境核实结果、建议引入的 DSH 插件/MCP、明确不引入的项 |
| [CI/CD 基线](docs/ci-cd.md) | GitHub Actions macOS/Windows CI 已通过；构建、测试、锁文件与 CD 边界 |
| [CD 目标平台与发布矩阵](docs/cd-targets.md) | Avalonia macOS ARM + Linux/Windows x64+ARM64；WPF .NET 10 Windows 10 21H2+；net48 Windows 7 SP1+；Blazor Windows/Linux 宿主与容器；EXE+ZIP；GitHub Releases + 人工审批 |
| [AGENTS.md](AGENTS.md) | 给后续编码 Agent 的仓库级硬性规则、固定维护计划（M1–M7）、思考模式及文档/测试/注释规范 |

## 当前已核实

- 已连接到公开 GitHub 仓库 [CharlesWai/gearheart](https://github.com/CharlesWai/gearheart)，默认分支 `main`，本地 `origin/main` 已跟踪。
- GitHub Actions CI 已启用并通过：macOS job 构建共享类库并跑测试 5/5 通过；Windows job 构建完整 WPF 单机验证解决方案并跑测试 5/5 通过。
- macOS 26.5.1、arm64；Git 2.39.5 可用。
- **本机尚未找到 .NET SDK**：`dotnet` 不在 PATH，常见安装位置也没有；本地还原/构建未执行，CI 已在托管 runner 完成还原/构建/测试。
- DSH 当前运行版本为 `0.3.0-rc.5`，Desktop profile 为 `desktop`。
- 当前会话没有连接任何 MCP server，也没有可用的 C# LSP 工具；内置的文件、搜索、终端、测试与桌面观察工具足够推进第一阶段。
- 已核对所选依赖包内可用的目标资产：`CommunityToolkit.Mvvm` 8.4.2 与 `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.16 都提供 `netstandard2.0`；启用基础类库的 `netstandard2.0` 目标会带来额外的 Microsoft 兼容性传递包，已记录在依赖文档中。

## 当前实施状态

[基础架构与主要模块确认基线](docs/architecture-baseline.md) 的 B1–B11 已确认；当前已按 B9/B10 创建 net48 单机 WPF 验证项目与独立控件库。详细[确认清单](docs/confirmation-checklist.md)仍是业务细节台账，其中 D14/D15–D18 的后置项不代表已确认的真实业务实现。

仍保留的边界：未经确认不新增 NuGet 包/工具、不改 DSH profile 或接入 MCP；CD 与发布配置仍未设计，当前只有 CI。Windows WPF 已通过构建与自动化测试，但交互式窗口运行验收仍需 Windows 手工完成。

## 语言约定（建议）

- 面向全球的三份基础原则文档 [Product Principles](docs/PRODUCT.md)、[Design Principles](docs/DESIGN.md) 与 [Security and Threat Model](docs/SECURITY.md) 以英文为权威版本；
- 现有架构、决策与交接的内部文档暂以中文维护。公开前需要对应英文版，但每份文档保持一个权威源，避免双语内容悄悄分叉；
- 代码标识符、公开 API 名与资源键使用英文命名规范；源码注释保持简短，详细背景另建并链接源码说明文档，详见 [AGENTS.md](AGENTS.md)；
- 用户可见文案必须位于可本地化的边界后；首轮验证界面可以使用中文，但不得把语言写进业务逻辑、驱动或不可替换的标识中。正式声称支持某语言前，需要完成该语言的核心流程验证。

本仓库尚未选择开源许可证。
