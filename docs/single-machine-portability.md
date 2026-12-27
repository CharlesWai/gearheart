# 单机 .NET Framework 4.8 WPF 与模块复用边界（已确认，实施中）

- 状态：**Accepted — B9/D19 已获确认；正在落地 net48 WPF 单机验证项目**
- 日期：2026-12-27
- 相关文档：[基础架构确认基线](architecture-baseline.md) · [框架蓝图](framework-blueprint.md) · [HMI 功能](hmi.md) · [依赖与离线基线](dependencies.md)

## 1. 新场景

你会临时接到一个**单机程序**需求：

- UI 使用 **WPF**；
- 设备 SDK 使用 **.NET Framework 4.8**；
- 客户另有一套自己的 UI 风格与控件库；
- 希望单机程序能**完整复用现有架构的每个可复用模块/组件**；
- 必须避免任何项目模块职责越界。

## 2. 能复用与不能复用

**可以完整复用（并应保持可复用）的共享核心：**

- `AppFoundation.Business`（业务规则、应用服务和驱动端口）；
- `AppFoundation.Presentation`（共享、UI 中立的 ViewModel）；
- `AppFoundation.Hosting`（通用 `IHost` 组合/启动；见第 4 节拆分）；
- 目标支持 `net48`/`netstandard2.0` 的驱动、SQLite 持久化逻辑、权限/应用服务等；
- 共享契约与 DTO。单机 WPF UI 只负责显示、交互、客户风格与控件。

**不能也不应被 .NET Framework 4.8 复用的平台专用件：**

- `AppFoundation.DeviceHosting` 中的 ASP.NET Core WebAPI/Kestrel 托管（当前为 .NET 10）；
- `AppFoundation.Clients.Http`（Blazor/远程客户端基础设施）；
- `AppFoundation.UI.Wpf`、`AppFoundation.UI.Avalonia`、`AppFoundation.UI.Blazor` 这三个 .NET 10 UI 工程项目及其 XAML/Razor。

“完整复用每一个模块”如果被理解为连上述 .NET 10-only WebAPI/Blazor/Avalonia 宿主也要在 net48 运行，那么**与当前技术基线冲突，不能作此承诺**，也不应为了单机需求把整个框架降级。正确做法是：**共享核心完整复用，平台宿主按需替换**。单机程序是否还需要 WebAPI/Blazor 需确认；默认单机不使用它们。

## 3. 单机程序的目标框架建议

| 组件 | 单机程序的用法 |
|---|---|
| `AppFoundation.Business` | 直接引用 `netstandard2.0` 资产 |
| `AppFoundation.Presentation` | 直接引用 `netstandard2.0` 资产；WPF .NET Framework 4.8 可消费；CommunityToolkit.Mvvm 使用其 `netstandard2.0` 资产 |
| `AppFoundation.Hosting` | `netstandard2.0` 共享主机模块；使用 Microsoft.Extensions.Hosting 10.0.16（支持 net462/netstandard2.0） |
| 设备/外部系统驱动 | 按 SDK 支持选择 `net48`、`netstandard2.0` 或多目标；接口仍在 Business 的 `netstandard2.0` 契约中 |
| SQLite + Dapper 持久化 | 已选包提供 net48 可用的 `netstandard2.0`/`net461` 资产，理论上可在 net48 WPF 复用；实际编译/运行需在 net48 项目中验证 |
| 客户 WPF UI 与控件库 | 客户自己的 WPF 项目（`net48`，`UseWPF=true`）；引用共享核心与所需驱动，不引用 Avalonia/Blazor/.NET 10 WebAPI 宿主 |
| `AppFoundation.DeviceHosting`/`Clients.Http`/`UI.Wpf`/`UI.Avalonia`/`UI.Blazor` | **不参与** .NET Framework 4.8 单机复用；参考 UI 或远程客户端宿主 |

单机 WPF 使用 IHost 通用主机时，需要新增 NuGet 直接依赖 **`Microsoft.Extensions.Hosting` 10.0.16**（已核实包内有 `net462` 和 `netstandard2.0` 资产）；它是新的依赖决定 **D19**，未确认前不添加。该包会带来 Microsoft.Extensions.Configuration/Logging/FileProviders 等大量传递包，完整闭包按首次还原后的锁文件记录。

## 4. 为复用而拆分 Hosting

为做到“职责不越界”，原 `AppFoundation.DeviceHosting` 拆成两个模块：

1. **`AppFoundation.Hosting`（`netstandard2.0`）**
   - 通用 `IHost` 构建/启动/停止、DI 组合的公共部分；
   - 不依赖 ASP.NET Core、不依赖 WPF/Avalonia/Blazor、不包含 WebAPI 路由；
   - 可被 .NET 10 设备程序和 .NET Framework 4.8 单机 WPF 共同引用。
2. **`AppFoundation.DeviceHosting`（.NET 10）**
   - 仅面向 .NET 10 设备程序的 ASP.NET Core WebAPI 端点/Kestrel 集成、HTTP 宿主策略；
   - 引用 Hosting 与共享契约，不写业务规则、不直接访问驱动；
   - 单机 net48 不使用。

`AppFoundation.Clients.Http` 仍只属于远程/Blazor 客户端；它不应被单机 WPF 引用。

## 5. 客户 UI 风格及控件库的边界

- 客户 UI 风格、控件库、XAML 资源字典、主题和图标只存在于**客户 WPF UI 项目或它自己的 UI 库**；
- Business、Presentation、Hosting、Drivers、DeviceHosting 不得引用任何 WPF 控件库或客户 UI 命名空间；
- Presentation 中不写 WPF 的 `Control`、`Window`、`Brush`、`Style`、`ResourceDictionary` 类型，也不为某个客户 UI 控件写适配代码；
- 客户 UI 使用共享 ViewModel 和 Business 服务；UI 的 code-behind 只做视图/组合根接线；
- UI 可替换（我们演示的 WPF UI vs 客户 WPF UI vs Avalonia/Blazor）是架构设计的正常结果，不是复制业务逻辑。

## 6. 责任边界的强制方式

建议用项目引用 + 后续架构测试强制以下方向，任何越界引用都作为编译/代码审查失败：

| 项目 | 可以引用 | 禁止引用 |
|---|---|---|
| `Business` | BCL、DI 抽象、共享契约 | 任何 UI 框架、ASP.NET Core、任何驱动实现、SQL/HTTP 客户端 |
| `Presentation` | Business 契约、CommunityToolkit.Mvvm、DI 抽象 | WPF/Avalonia/Blazor、设备 SDK/驱动、SQLite/HTTP 实现、客户控件库 |
| `Hosting` | BCL、Microsoft.Extensions.Hosting/DI 抽象 | UI 框架、ASP.NET Core WebAPI、具体驱动/业务规则 |
| `DeviceHosting`（.NET 10） | ASP.NET Core、Hosting、共享契约 | UI 控件、具体驱动、业务规则实现 |
| `Clients.Http` | 共享契约、BCL HTTP | UI 框架、驱动/SQL、业务规则实现 |
| `Drivers.*` | Business 端口/契约、BCL、必要的原生互操作 | Presentation/UI、其他驱动、业务规则实现 |
| `UI.Wpf`/`UI.Avalonia`/`UI.Blazor` | Presentation、必要的业务契约/Hosting；WPF/Avalonia/Blazor 自己的 UI 库 | 另一个 UI 框架、设备 SDK 直接在 View 中使用 |
| 客户 WPF UI（net48） | Presentation、Business、Hosting、需要的驱动/客户 UI 控件库 | Avalonia/Blazor/.NET 10 WebAPI 宿主、无权限直接访问 SQL/驱动 |

这里的“Driver 引用”特指组合根注册所需的模块扩展；View/ViewModel 不能直接看到或调用驱动实现。源码开始后会用架构测试/项目引用检查来验证这些方向，不靠口头约定。

## 7. 确认结果

1. 单机 .NET Framework 4.8 WPF 程序按 B9 处理：**不需要 WebAPI/Blazor**，复用共享 Business/Presentation/Hosting 与所需驱动/持久化；这些 .NET 10-only 宿主不参与。
2. Hosting 按基线拆为 `AppFoundation.Hosting`（netstandard2.0，可复用）和 `AppFoundation.DeviceHosting`（.NET 10 WebAPI 专用）。
3. D19 的 `Microsoft.Extensions.Hosting` 10.0.16 及 Microsoft.Extensions.* 传递依赖已确认用于 net48 单机程序的 IHost。
4. 用户进一步明确（B10）：可复用 UI 控件放在独立控件类库，各 UI 启动项目负责本应用的主题与二次样式封装；客户 UI 控件库只由客户 UI 项目引用，共享核心不得引用。

## 8. 当前落地（2026-12-27）

按用户最新要求，先建立一套用于现场环境验证的 .NET Framework 4.8 单机 WPF 应用骨架，使用 `IHost`（`Microsoft.Extensions.Hosting` 10.0.16，D19）并验证 WPF UI 控件库与启动项目样式层的分工：

- `AppFoundation.UI.Wpf.Controls`：独立 WPF 控件类库，目标 `net48;net10.0-windows`，只提供基础控件；
- `AppFoundation.UI.Wpf.Standalone`：net48 单机 WPF 启动项目，引用控件库并在本项目 `Theme` 中做二次样式封装；
- 共享 `AppFoundation.Business`、`AppFoundation.Presentation`、`AppFoundation.Hosting` 及 `AppFoundation.Drivers.SystemInfo` 被该 net48 项目按原目标框架引用。

Windows 构建/运行验收步骤见仓库 [README](../README.md) 的“单机 WPF 验证项目”章节；GitHub Actions 已在 Windows 构建 WPF 单机验证项目并通过测试；交互式窗口运行验收仍需 Windows 手工完成。
