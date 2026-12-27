# 依赖与离线基线

- 状态：**Accepted in part — D16/D17/D19 等已决定；GitHub Actions 已按锁文件在 Windows/macOS 成功 restore，7 个 `packages.lock.json` 已提交。本机 Mac 仍无 .NET SDK，未本地还原；未批准包仍不在基线**
- 日期：2026-12-26
- 版本来源：当日直接查询 nuget.org 的包版本索引；实际还原后以 `packages.lock.json` 为准

> **D14 target update:** Per the owner's decision, the device program is a .NET 10 WPF/Avalonia process that starts an `IHost` and hosts WebAPI; vendor SDKs are accessed as **native x64 DLLs through P/Invoke**, not through old .NET Framework managed wrappers. The matrix and package list below still describe the first validation slice. Native SDK DLLs, headers, licenses, redistributables, and any new managed package still require confirmation. See [设备程序、旧版 SDK 与实时边界](device-runtime.md).

## 1. 确认规则

1. 除 `CommunityToolkit.Mvvm` 与 Avalonia 是由需求指定的技术选型外，引入任何其他 NuGet 包前都要得到你的明确确认。
2. 确认对象包括直接依赖、版本替换、测试 SDK、工具包，以及由这些包带进来的传递依赖。**未确认前不执行 restore，不自动更新版本。**
3. 版本只在 `Directory.Packages.props` 中集中声明，各项目不写版本号；不写 `*`、浮动版本或预览版。
4. 所有直接依赖使用下表的确切稳定版本。还原后提交每个项目的 `packages.lock.json`；以后升级、降级或新增包都必须再次确认。
5. 不使用“为了方便”而顺手加进来的包：没有 AutoMapper、MediatR、FluentValidation、Serilog/NLog、Newtonsoft.Json、Moq、FluentAssertions、数据库/ORM、遥测或遥测 UI 包。

### 目标框架与兼容性核实（本轮新增）

第一轮验证切片按以下约束：**`Business`、`Presentation` 与验证用 `Drivers.*` 为 `netstandard2.0`；UI 与测试项目保持 .NET 10**，其中 Avalonia/Blazor 为 `net10.0`、WPF 为 `net10.0-windows`、测试为 `net10.0`。**真实设备程序按 D14 已确认方向：WPF/Avalonia 的 .NET 10 进程 + IHost + WebAPI，经原生 x64 P/Invoke 调用厂商 SDK；驱动封装目标随宿主/互操作需求，不强制 `netstandard2.0`。Windows x64 原生 DLL/头文件/许可证仍待清单确认。**

已下载这些候选包并查看包内 `lib/` 资产与 `.nuspec`：

- `CommunityToolkit.Mvvm` 8.4.2 提供 `netstandard2.0`、`netstandard2.1`、`net8.0` 等资产。其 `netstandard2.0` 依赖组会带入 `Microsoft.Bcl.AsyncInterfaces`（最低 10.0.1）、`System.ComponentModel.Annotations` 5.0.0、`System.Memory` 4.6.3、`System.Runtime.CompilerServices.Unsafe` 6.1.2；这些兼容包自身还可能有传递依赖。
- `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.16 提供 `netstandard2.0` 资产；它的 `netstandard2.0` 依赖组要求 `Microsoft.Bcl.AsyncInterfaces` 10.0.16 与 `System.Threading.Tasks.Extensions` 4.6.3。
- `Microsoft.Extensions.DependencyInjection` 10.0.16 同样提供 `netstandard2.0` 等资产，但首轮只在 .NET 10 的 Avalonia/WPF 组合根引用它的实现资产。

这意味着选择 `netstandard2.0` 不会增加下面的**直接包**，但会增加上述 Microsoft 兼容性**传递包**与还原体积；它们属于本次请你在 D6 中确认的闭包。首次实际还原后仍以 `packages.lock.json` 的完整结果为准。

netstandard2.0 不含 `TimeProvider`、`System.Text.Json` 等现代 API。首轮对应做法是：

- 创建时间用 BCL `DateTimeOffset.UtcNow`；
- JSON 驱动用 netstandard2.0 可用的 BCL `DataContractJsonSerializer`（已核对该类型存在于 netstandard2.0 参考程序集）；
- 不为了“写法现代”自行添加 System.Text.Json、PolySharp 或时间抽象包，也不无确认地给基础类库多目标或切到 net10.0。若你更希望用 `System.Text.Json`，请明确说明，需要新增包或调整该驱动的目标框架。

## 2. 请求确认的直接依赖

### 需求指定

| 包 ID | 版本 | 使用位置 | 作用 |
|---|---:|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | Presentation | `ObservableObject`、生成式属性/命令、`ObservableValidator` |
| `Avalonia` | 12.2.2 | UI.Avalonia | Avalonia 核心控件与运行时 API |
| `Avalonia.Desktop` | 12.2.2 | UI.Avalonia | macOS/Windows/Linux 桌面宿主支持 |
| `Avalonia.Themes.Fluent` | 12.2.2 | UI.Avalonia | Fluent 基础控件主题 |

不引入 `Avalonia.Diagnostics`、`Avalonia.Fonts.Inter`、`Avalonia.ReactiveUI`、任何额外的 Avalonia 控件/主题包；首轮不引入额外字体包，依赖 Avalonia 默认字体与系统字体回退。

### Microsoft 官方 IoC/DI

| 包 ID | 版本 | 使用位置 | 作用 |
|---|---:|---|---|
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.16 | Business、Drivers、Presentation | 提供 `IServiceCollection`，用于模块自己的 `AddXxx()` 注册扩展 |
| `Microsoft.Extensions.DependencyInjection` | 10.0.16 | UI.Avalonia、UI.Wpf | 提供实际容器与 `BuildServiceProvider()` |

说明：

- 选择 10.0.x 是与 UI/测试的 `.NET 10 LTS` 对齐；抽象包仍提供 `netstandard2.0` 资产供基础类库消费。nuget.org 当前还有 11.0.1，但首轮不跨主版本采用。
- 使用 Microsoft 自带 DI，不再引入 Autofac、DryIoc、SimpleInjector 等容器。
- Blazor Web App 的 `Microsoft.NET.Sdk.Web` 自带 DI 实现与 `IServiceCollection`，不额外添加这两个包；它编译引用的是共享框架中的同一组 Microsoft 抽象。
- 不添加 `Microsoft.Extensions.Hosting`、`Configuration`、`Options`、`Logging` 等额外扩展包。首轮需要的数据目录由组合根作为扩展方法参数传入；日志先用框架/BCL 自带调试能力与异常链，不为了“基础框架完整”先包一层日志库。

### 自动化测试

| 包 ID | 版本 | 使用位置 | 作用 |
|---|---:|---|---|
| `MSTest.Sdk` | 4.5.3 | `tests/*` | MSTest 的项目 SDK，提供测试构建/发现/运行入口及其 MSTest 组件 |

说明：

- `MSTest.Sdk` 是 MSBuild 项目 SDK 形式的包，不是普通的 `PackageReference`，仍会从 NuGet 还原，因此列入确认。
- 当前项目的 `MSTest.Sdk` 4.5.3 通过 `global.json` 的 `msbuild-sdks` 固定，测试项目以 `Sdk="MSTest.Sdk"` 引用；版本仍不在项目内浮动。
- 首轮测试范围见[框架蓝图](framework-blueprint.md#9-测试与验收)。不添加 UI 自动化包、Mock 库、断言库或覆盖率包。
- 不选用 xUnit/NUnit；如果你更希望使用其中一个，请在确认时说明，我会把测试 SDK 换成你指定的那一套并重新列出直接/传递依赖。

### HMI 本地持久化（D16/D17，已决定）

| 包 ID | 版本 | 使用位置 | 作用 |
|---|---:|---|---|
| `Microsoft.Data.Sqlite` | 10.0.16 | HMI SQLite 持久化驱动 | SQLite 的 ADO.NET 提供程序（底层；Dapper/EF Core 若选用会叠加其上） |
| `Dapper` | 2.1.100 | HMI SQLite 持久化驱动 | 轻量 micro-ORM，只做参数化 SQL/结果映射；SQL、事务和 schema 迁移仍由我们手动控制 |

- 已知传递包：`Microsoft.Data.Sqlite.Core` 10.0.16、`SQLitePCLRaw.bundle_e_sqlite3` 2.1.14、`SQLitePCLRaw.core`、`SQLitePCLRaw.provider.e_sqlite3`、`SQLitePCLRaw.provider.dynamic_cdecl`、`SQLitePCLRaw.lib.e_sqlite3` 及 bundle 解析出的原生库/平台包；完整闭包以实际还原后的 lock 文件为准。
- `Microsoft.Data.Sqlite` 与 `Microsoft.Data.Sqlite.Core` 为 MIT；`SQLitePCLRaw.*` 为 Apache-2.0；`Dapper` 2.1.100 为 Apache-2.0，其 `net10.0` 资产没有额外 NuGet 依赖（已查 nuspec）。
- 这些包已按 D16/D17 决定并在 `Directory.Packages.props` 登记版本；当前验证切片尚未引用它们，因此尚未进入当前 `packages.lock.json`，也尚未本地安装。SQLite 数据库文件位置、迁移、备份和 ACL 待 HMI 设计确认。

### SQLite 访问方式（D17，已决定：Dapper）

已决定使用 **Dapper + Microsoft.Data.Sqlite**，保留显式 SQL/参数/事务和显式 SQL 迁移，不采用 EF Core，也不以纯手写 ADO.NET 作为默认。EF Core SQLite（`Microsoft.EntityFrameworkCore.Sqlite` 10.0.16 等）不在当前基线；若未来评估 ORM，必须再次确认。数据采集场景下 SQLite 仅保存事务型数据，高容量历史另走独立历史存储端口；详见[数据采集架构方向](data-acquisition.md)与[HMI 持久化文档](hmi-data.md)第 6 节。

### 单机 .NET Framework 4.8 WPF 的通用主机（D19，已决定）

| 包 ID | 版本 | 使用位置 | 作用 |
|---|---:|---|---|
| `Microsoft.Extensions.Hosting` | 10.0.16 | 单机 net48 WPF 引用的共享 `AppFoundation.Hosting`，也供 .NET 10 设备程序使用 | 通用 `IHost`、DI/配置/日志/后台服务宿主；包内有 `net462` 与 `netstandard2.0` 资产 |

- 已核实 `Microsoft.Extensions.Hosting` 10.0.16 的 `net462`/`netstandard2.0` 资产存在；`net48` 可作为 net462 资产消费者。
- 它会带来 `Microsoft.Extensions.Configuration.*`、`Microsoft.Extensions.Logging.*`、`Microsoft.Extensions.FileProviders.*`、`Microsoft.Extensions.Options` 等大量传递包；实际 CI 还原的完整闭包已记录在 `src/AppFoundation.Hosting/packages.lock.json`（以及使用 Hosting 的其他项目锁文件）中。
- 单机 net48 WPF 不需要 ASP.NET Core WebAPI；`Microsoft.AspNetCore.App` 的 .NET 10 共享框架不能用于 net48。通用 `Hosting` 与 .NET 10 `DeviceHosting` 必须分开。
- D19 只解决共享通用主机依赖；是否会新增其他 .NET Framework 兼容包，按实际项目需要另行确认。用户已要求单机 net48 WPF 使用 `IHost`，D19 据此确认；GitHub Actions 已在 Windows job 用 locked 模式还原并构建通过，本机尚未安装。

## 3. 传递依赖与许可

- 上述包会带入传递依赖与原生运行库。例如 Avalonia 桌面运行时需要其渲染、窗口系统、Skia 等配套包；`MSTest.Sdk` 会带入 MSTest 的测试框架/适配器等子包。**这些由 NuGet 解析，不是我们手工挑选的新依赖。**
- 请确认是否接受“已批准的这些包及其解析出的完整传递闭包”。首次成功还原后，我会用 `packages.lock.json` 和 `dotnet list package --include-transitive` 的记录把完整闭包留档；如果实际解析出你不同意的包或版本，先停下来重新确认，不继续引入其他包。
- 若你要求逐个传递包预先确认，请在回复中说明；我会先用包清单还原/解析到临时位置，逐项列出后再等你确认，期间不写源码、不提交包。
- 已列 Avalonia/Microsoft/CommunityToolkit/MSTest 包采用 MIT 许可（以各 `.nupkg` 内 LICENSE 与版权文件为准）；`SQLitePCLRaw.*` 传递包与 `Dapper` 为 Apache-2.0。还原后会在 `THIRD-PARTY-NOTICES.md` 集中记录直接包及实际使用的传递包；第一轮不选择开源许可证。

## 4. 版本与可复现性

获批后的基线约定：

- `global.json`：已固定 `.NET 10` SDK `10.0.100` 与 `rollForward: latestFeature`，并设置 `test.runner: Microsoft.Testing.Platform`；CI 按此安装 SDK。当前 Mac 本机仍没有 SDK。
- `Directory.Packages.props`：启用 Central Package Management，集中管理下表与后续获批包的版本。
- `Directory.Build.props`：第一轮验证切片中 `Business`/`Presentation`/验证用 `Drivers.*` 为 `netstandard2.0`，UI/测试为 .NET 10 对应目标；真实设备程序按 D14 的 P/Invoke 方向，驱动封装目标由宿主/互操作需求决定。启用 nullable、implicit usings、确定性构建；统一语言版本，默认把警告视为错误；使用 SDK 自带分析器，不添加 Analyzer 包。
- `packages.lock.json`：每个可还原项目提交锁文件；离线或复现构建使用 locked mode，防止静默解析到新版本。
- 源码、文档、锁文件由 Git 跟踪；构建产物 `bin/`、`obj/`、`TestResults/` 不进 Git。
- 版本升级必须先改本文件并获得确认，再统一更新包和锁文件。

## 5. 离线策略（请选择）

目标分两层：

1. **离线调试**：源码、文档、`.pdb`、依赖缓存都在本机时，断网也能阅读、构建、断点调试；
2. **从干净目录离线还原**：不需要访问 nuget.org，把精确版本的 `.nupkg` 作为本地源。

两层的区别是 NuGet 包放在哪里。以下方案请选择其一：

### 方案 A：离线包提交到 Git

把还原所需的 `.nupkg` 与许可文件放在比如 `third_party/nuget/`，写入 Git；`NuGet.config` 清除在线源，只指向该本地目录。

- 优点：克隆仓库即可离线还原，最省心、单份交付。
- 代价：仓库包含几十 MB 甚至更多的二进制，Git 历史膨胀，查看 diff 和克隆变慢。

### 方案 B（推荐）：Git 只跟踪源码，离线包另附交付

Git 跟踪源码、文档、集中版本和 `packages.lock.json`；首次在线还原后，把所需 `.nupkg` 收到 `offline-packages/nuget/`（该目录被 `.gitignore` 忽略），并生成带 SHA-256 校验的 `offline-packages` 归档随仓库一起交付。文档记录从归档配置本地源的步骤。

- 优点：Git 保持以文本为主；离线环境仍可完全脱离网络还原。
- 代价：交付时要同时带上离线包归档，多一个文件。

### 方案 C：只依赖当前机器的 NuGet 缓存

不另做离线源；第一次联网还原后，同一台机器的 `~/.nuget/packages` 继续支持断网构建与调试。

- 优点：零额外工作。
- 代价：换机器、清理缓存或“从干净目录离线还原”不能保证；不推荐作为基线。

无论选 A/B/C，`.NET SDK` 本身都不是 NuGet 包，必须已安装或另行携带安装介质。CI 已按 `global.json` 使用 .NET 10 SDK；当前本机 Mac 还没有 SDK，离线车间仍需准备 SDK、.NET Framework 4.8 目标包和 NuGet 离线归档。如果需要连未装 SDK 的气隙机器也从零离线构建，请说明，我会把 SDK 介质与校验值也列入交付清单。

## 6. 本次没有打算引入的项

- 第三方 MVVM 框架：Prism、ReactiveUI、CommunityToolkit.Maui、Caliburn.Micro 等。
- 第三方 IoC 容器：Autofac、DryIoc、SimpleInjector 等。
- 第三方校验/映射/管线/日志/序列化/数据库库：FluentValidation、AutoMapper、MediatR、Serilog、NLog、Newtonsoft.Json、Entity Framework Core 或其他 ORM/数据库驱动等。已另行决定的 `Microsoft.Data.Sqlite`/`Dapper` 属已确认范围。
- 额外 Avalonia 控件、主题、字体、诊断面板、无头测试包。
- 浏览器自动化测试包、UI 截图对比包、代码覆盖率包或 BenchmarkDotNet 等。
- 为了让 netstandard2.0 类库使用现代 API 而额外加入的 PolySharp、System.Text.Json、TimeProvider 兼容包等。

如果后续需要其中任一项，会先说明用途、替代方案、版本、传递依赖和离线影响，得到你的明确同意后再引入。
