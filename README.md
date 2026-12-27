# AppFoundation

> **当前阶段：基础架构与主要模块待最终确认。**
> 本仓库目前只有设计与协作文档，**还没有创建任何 .NET 源码或项目文件，也没有安装 NuGet 包、DSH 插件或 MCP**。

`AppFoundation` 是当前使用的工作名，用作解决方案、项目与命名空间前缀；如果已有正式名称，在开工前替换即可。

目标是用一套共享的业务层和 MVVM ViewModel，支撑三个 UI 宿主：

- **Avalonia**：在 macOS 上开发与运行；
- **WPF**：面向 Windows；
- **Blazor Web App**：在浏览器中验证业务与 UI。

驱动层按外部职责拆成独立项目，业务层通过自己定义的端口调用驱动。所有模块显式地用扩展方法注册到 Microsoft DI 容器，不引入额外 MVVM 框架或 IoC 容器。

按照后续补充的约束：**Business、Presentation 和各 Driver 等基础类库使用 `netstandard2.0`**；Avalonia、WPF、Blazor 及测试项目使用 **.NET 10**。首轮只做框架验证切片；真实业务将在架构确认后由你介绍，再单独做模块设计。

这是面向全球的框架：产品、设计与安全三份基础原则文档以英文为权威版本，用户可见界面遵循可本地化与无障碍设计原则。

GitHub 账户/仓库稍后由你提供。CI/CD 已纳入方案：拿到仓库后使用 GitHub Actions；在真实业务与部署目标明确前，不虚构发布步骤。详见 [CI/CD 基线](docs/ci-cd.md)。

已收到真实业务范围：公司内部 PLC 设备、客户 MES、客户文件服务器、客户 HIVE、运动控制与视觉，业务核心是**工业数据采集**；设备程序还内置 HMI。已明确每设备一个由 **WPF 或 Avalonia 启动的 IHost 通用主机设备程序**，同一进程承载业务、驱动和 WebAPI，Blazor 通过该 WebAPI 访问。已确认：窗口关闭/程序退出时 IHost 与 WebAPI 一起停止；厂商 SDK 通过**原生 x64 P/Invoke**接入；平板作为调试设备通过 Blazor 网页跨机器访问；多个 UI 可同时读写同一设备。Mac 用于开发且未来可能有 macOS 客户端。分层骨架可以承接，但并发命令语义、认证/授权、实时/安全边界与生产网络仍需按[工业集成适配评估](docs/industrial-integration.md)及[设备程序、旧版 SDK 与实时边界](docs/device-runtime.md)确认 D14 后才能冻结；首个验证切片仍以本地演示数据为准。

## 先读什么

| 文档 | 内容 |
|---|---|
| [**基础架构与主要模块确认基线**](docs/architecture-baseline.md) | **当前开工前需要确认的 B1–B9；业务细节已后置，不阻塞** |
| [确认清单](docs/confirmation-checklist.md) | 详细决策台账；业务细节问题已后置，不阻塞基础架构确认 |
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
| [单机 .NET Framework 4.8 WPF 与模块复用边界](docs/single-machine-portability.md) | 单机 net48 WPF 的共享核心复用、客户 UI 控件隔离与 Hosting 拆分（B9/D19） |
| [依赖与离线基线](docs/dependencies.md) | 拟引入的 NuGet 包、版本、用途、未经确认的边界与离线方式 |
| [DSH 工具与 MCP](docs/dsh-tooling.md) | 当前环境核实结果、建议引入的 DSH 插件/MCP、明确不引入的项 |
| [CI/CD 基线](docs/ci-cd.md) | 拿到 GitHub 仓库后的 Actions 构建/测试计划与 CD 延后边界 |
| [AGENTS.md](AGENTS.md) | 给后续编码 Agent 的仓库级硬性规则、固定维护计划（M1–M7）、思考模式及文档/测试/注释规范 |

## 当前已核实

- 工作目录为空目录起步；已初始化本地 Git 仓库，默认分支 `main`，未配置远程仓库。
- GitHub 账户与远程仓库尚未提供；因此还没有添加 remote、推送或 GitHub Actions workflow。
- macOS 26.5.1、arm64；Git 2.39.5 可用。
- **本机尚未找到 .NET SDK**：`dotnet` 不在 PATH，常见安装位置也没有。安装官方 .NET 10 SDK 是获批后的第一步。
- DSH 当前运行版本为 `0.3.0-rc.5`，Desktop profile 为 `desktop`。
- 当前会话没有连接任何 MCP server，也没有可用的 C# LSP 工具；内置的文件、搜索、终端、测试与桌面观察工具足够推进第一阶段。
- 已核对所选依赖包内可用的目标资产：`CommunityToolkit.Mvvm` 8.4.2 与 `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.16 都提供 `netstandard2.0`；启用基础类库的 `netstandard2.0` 目标会带来额外的 Microsoft 兼容性传递包，已记录在依赖文档中。

## 确认闸门

请先阅读[基础架构与主要模块确认基线](docs/architecture-baseline.md)。详细[确认清单](docs/confirmation-checklist.md)保留为此前的决策台账，业务细节已后置，不阻塞基础架构确认。在你明确确认基础架构之前，不会：

1. 创建或修改任何 `.cs`、`.csproj`、`.xaml`、`.razor` 等源码/项目文件；
2. 还原或添加 NuGet 包；
3. 安装或切换 .NET SDK；
4. 修改 DSH profile、启用插件或接入 MCP；
5. 为仓库添加远程地址、推送或创建 GitHub Actions workflow（GitHub 账户/仓库由你稍后提供）。

确认后，实施顺序与每步验收见[框架蓝图](docs/framework-blueprint.md#11-获批后的实施顺序)。

## 语言约定（建议）

- 面向全球的三份基础原则文档 [Product Principles](docs/PRODUCT.md)、[Design Principles](docs/DESIGN.md) 与 [Security and Threat Model](docs/SECURITY.md) 以英文为权威版本；
- 现有架构、决策与交接的内部文档暂以中文维护。公开前需要对应英文版，但每份文档保持一个权威源，避免双语内容悄悄分叉；
- 代码标识符、公开 API 名与资源键使用英文命名规范；源码注释保持简短，详细背景另建并链接源码说明文档，详见 [AGENTS.md](AGENTS.md)；
- 用户可见文案必须位于可本地化的边界后；首轮验证界面可以使用中文，但不得把语言写进业务逻辑、驱动或不可替换的标识中。正式声称支持某语言前，需要完成该语言的核心流程验证。

本仓库尚未选择开源许可证。
