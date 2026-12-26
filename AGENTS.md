# AGENTS.md — AppFoundation 仓库规则

本文件约束整个仓库内的编码 Agent。开始任何修改前先读本文件、[README](README.md) 与当前任务相关的文档。

## 当前闸门：文档确认前不写源码

- 在 [确认清单](docs/confirmation-checklist.md) 仍为“待确认”且用户没有在对话中明确确认前：**不要创建或修改 `.cs`、`.csproj`、`.slnx`/`.slnf`、`.xaml`、`.axaml`、`.razor` 等源码/项目文件，不执行 `dotnet restore`，不安装 NuGet 包，不改 DSH profile 或加 MCP。**
- 文档、`.gitignore`/`.gitattributes` 等提案与协作文件不属于源码，可在文档阶段维护。
- 用户确认后，先更新确认状态的记录，再按[框架蓝图第 11 节](docs/framework-blueprint.md#11-获批后的实施顺序)实施。不要在确认时自作主张扩大首轮范围。

## 不可违反的约束

1. **全 .NET**：生产代码和测试只用 .NET/C#。不加入 npm/TypeScript 业务工程、Python 服务或自定义 JavaScript 业务规则。Blazor 的框架自带脚本允许；不引入 CDN、在线字体/图标或运行时云依赖。
   基础类库（Business、Presentation、`Drivers.*`）的目标框架是 `netstandard2.0`；UI 与测试项目是 .NET 10。不能为了写起来方便让基础类库引用只有 net10.0 才有的 API；如确需现代 API、额外兼容包或多目标，先征得确认。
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
- `AppFoundation.Drivers.*`：实现 Business 定义的端口。可引用 Business 与 BCL；不引用 Presentation、UI 或其他驱动。
- `AppFoundation.UI.*`：原生 View、平台启动、组合根和该 UI 自己的注册。只有组合根和必要启动代码可以引用具体业务/驱动扩展；View/ViewModel 不能直接看到驱动。
- `tests/*`：自动化测试和测试用假实现；不为生产代码反向依赖测试项目。

生命周期默认值：业务服务/驱动为 Singleton（必须无 UI 状态、可并发）；ViewModel 为 Scoped（桌面每窗口一个作用域，Blazor Interactive Server 每 circuit 一个作用域）。不要将 ViewModel 改为 Singleton。

## 工程约定

- 目标框架按最新约束：`Business`、`Presentation`、`Drivers.*` 为 **`netstandard2.0`**；Avalonia `net10.0`，Blazor `net10.0`（Web App / Interactive Server，仅 localhost），WPF `net10.0-windows`，测试项目 `net10.0`。macOS 构建过滤器不包含 WPF。
- `netstandard2.0` 类库只使用该目标可用的 BCL API；例如不要直接使用 `TimeProvider` 或 `System.Text.Json`。首轮时钟使用 BCL 的 `DateTimeOffset.UtcNow`，JSON 驱动使用 netstandard2.0 可用的 BCL 序列化，不为此自行添加包或 PolySharp。`record`/`init` 等需要额外运行时类型的语法也不要无确认启用。
- SDK 风格项目、nullable 开启、隐式 using 开启、确定性构建、默认将警告视为错误；使用 SDK 自带分析器，不添加 StyleCop 等分析器包。
- 文件作用域命名空间；异步方法以 `Async` 结尾并接收/传递 `CancellationToken`（确实无异步的 UI 命令除外）；除 UI 事件处理器外不用 `async void`。
- 所有面向用户的错误来自 ViewModel 的 UI 中立状态；业务/驱动层不显示弹窗、不写 UI 文案以外的展示逻辑。不要静默吞异常。
- 代码里不写“补丁式”魔法注册、隐式反射发现或运行时 IL 技巧。显式、可读、可下断点优先。
- 文档/UI 文案以中文为主；C# 标识符英文。注释解释原因，不复述代码。
- 不修改 `bin/`、`obj/` 或其他生成物；不把临时脚本留在生产项目中。
- 不创建无必要的空抽象、通用基类、Helper/Common 项目或只转发调用的层。新增抽象必须服务于真实的可替换边界或测试。

## 新增一个模块的做法

1. 在 Business 中按一个内聚业务能力添加模型、规则和服务，并提供该能力的 `AddXxx()` 扩展方法。
2. 只有需要外部技术/资源时，才新增独立驱动项目；在 Business 定义最小端口，驱动实现它，并在驱动项目中提供 `AddXxxDriver(...)`。
3. 为业务规则、驱动适配、ViewModel 行为补测试；用假端口证明 Business 不依赖具体驱动。
4. 在需要该能力的所有 UI 组合根里调用扩展方法；不在 View 里注册、不复制业务逻辑。
5. 如果新增了依赖、改变分层/目标框架/运行平台或公共约定，先更新本文件、框架蓝图或 ADR 并请求确认。

## Git 与工作流

- 当前是本地 `main` 仓库，未配置 remote。不要擅自添加 remote、推送、改写历史、force-push、提交密钥或本机缓存。
- 你提供 GitHub 账户/仓库后，remote 与 GitHub Actions 按[CI/CD 基线](docs/ci-cd.md)配置。首轮 CI 包含 macOS 与 Windows 构建/测试；CD 等真实业务和部署目标明确后再设计。不要添加上下文未确认的部署目标或第三方 Actions。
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

- 入口：[README](README.md)；架构：[框架蓝图](docs/framework-blueprint.md)；包：[依赖基线](docs/dependencies.md)；DSH 工具：[工具基线](docs/dsh-tooling.md)；CI/CD：[CI/CD 基线](docs/ci-cd.md)；确认：[确认清单](docs/confirmation-checklist.md)。
- 实现前以仓库当前内容和实际工具输出为准，不凭旧记忆断言版本、路径或已安装状态。无法核实时明确写出未核实。
