# 设备程序（IHost WebAPI）、旧版 SDK 与实时边界（待确认）

- 状态：**Proposed — 已按你明确“设备程序是 IHost + IoC 的 WebAPI 程序”修订；尚未批准**
- 日期：2026-12-26
- 相关文档：[工业集成适配评估](industrial-integration.md) · [框架蓝图](framework-blueprint.md) · [Security and Threat Model](SECURITY.md) · [确认清单](confirmation-checklist.md)

## 1. 已明确的设备程序形态

- **每台设备一个程序**；该程序使用 **`IHost` + Microsoft DI** 托管 ASP.NET Core **WebAPI**，是设备服务的宿主。
- Blazor 等 Web 端通过 **WebAPI** 访问设备；WPF、Avalonia 也可以作为 WebAPI 客户端。
- Mac 端目前用于开发；未来可以有 macOS 客户端应用。
- .NET 被期望承担实时闭环、插补和安全联锁。
- PLC：倍福、欧姆龙、汇川等；运动控制器：雷塞、固高、正运动、金橙子等；相机：海康、巴斯乐、映美晶等（具体型号与官方拼写待清单确认）。
- 相机链路：基于 TCP 的 GigE 与 USB；SDK 与运行环境是 **Windows 64 位**。
- **厂商 SDK 不支持 .NET 10 是现实约束。** 不得将驱动层 TFMs 统一设为 `net10.0-windows` 或 `netstandard2.0`。

此前建议的“通用无界面站点运行宿主”不再是单独的新框架；现在的具体形态是**每设备一个 IHost WebAPI 程序**。需要解决的剩余问题是：WebAPI 宿主使用现代 .NET，而旧厂商 SDK 运行在旧 .NET Framework 时，如何保持设备所有权与可运行性。

## 2. 已明确：设备程序的宿主结构

设备程序是 ASP.NET Core 的 `IHost` 宿主（`WebApplication` 本身实现 `IHost`；也可以使用 HostBuilder + WebHost 的方式）：

```text
每台设备一个 IHost WebAPI 程序（Windows x64 生产宿主）
  Program.cs / composition root
    builder.Services
      .AddDeviceBusiness()       // 业务服务与端口的模块扩展
      .Add<Xxx>Driver()          // 该设备所需的驱动模块扩展
      .AddDeviceWebApi();        // API 所需的控制器/端点/客户端约定
  HTTP endpoint
    -> 设备业务服务（Business）
      -> 驱动端口
        -> 独立驱动（厂商 SDK / 协议适配）
  IHost 生命周期：启动、健康、停止；设备连接与命令由该宿主独占
```

规则：

- 沿用现有的 `IServiceCollection` 扩展方法注册模式，不引入另一套容器或自研 host 生命周期；`IHost` 只作为官方宿主。
- WebAPI 控制器/最小 API 只做传输层的参数接收、调用业务服务和返回结果，不写业务规则、不直接访问驱动或厂商 SDK。
- 仍由 **Business 定义端口、独立驱动实现端口**。设备宿主是组合根，负责把具体驱动绑定到端口。
- 设备宿主是 PLC、运动控制器和相机 SDK 连接的**唯一所有者**；HTTP 请求不能诱导两个并发连接直接写同一设备。设备端命令的串行化/排队、幂等、超时、取消与结果状态属于必须设计的行为。
- UI 的 ViewModel 仍然只调用服务层；在 WebAPI 模式中，这个服务由**客户端 HTTP 服务代理**实现，再通过 WebAPI 调用设备程序。不要在 Blazor/WPF/Avalonia 中直接注入或调用设备驱动。
- API 使用明确的 DTO/契约，不把厂商 SDK 类型、内部实体或数据库行直接泄露给客户端。接口/字段设计待真实用例确认。
- ViewModel 面向的“业务服务契约”与 HTTP API 契约可以一致也可以分层，但不得为了复用接口而把 HTTP、状态码或序列化细节带进 Business。HTTP 服务的实现属于客户端适配层。
- 模块的服务注册使用 `AddXxx()` 扩展；WebAPI 端点映射如需单独注册，也应在设备宿主相关模块中显式完成，不使用反射扫描。

> 使用 `Microsoft.NET.Sdk.Web` 会引用 `Microsoft.AspNetCore.App` 共享框架；`IHost`、ASP.NET Core WebAPI 与基础 DI 组件来自该框架，不等于获准新增其他第三方 NuGet 包。任何显式新增包仍需逐项确认。

## 3. 目标框架冲突：IHost WebAPI 宿主 vs. 旧厂商 SDK

`IHost` 与当前 ASP.NET Core WebAPI 是面向现代 .NET 的宿主技术；旧厂商 SDK 却可能只支持 .NET Framework 4.8。这两者不能靠修改 `<TargetFramework>` 简单合并。

| 层次 | 候选目标框架 | 说明 |
|---|---|---|
| Business 契约、模型、端口 | `netstandard2.0` | 可同时被旧 SDK 适配程序与 .NET 10 宿主/UI 引用 |
| Presentation（共享 ViewModel） | `netstandard2.0` | 供 .NET 10 UI 使用；不引用任何设备 SDK |
| Avalonia、Blazor | `net10.0` | 作为 WebAPI 客户端；不直接加载厂商 SDK |
| WPF | `net10.0-windows`（待确认生产机 Windows 支持） | Windows 操作客户端 |
| 设备 WebAPI 宿主 | 支持 `IHost`/ASP.NET Core 的现代 .NET（建议 `net10.0`，有 Windows 专用代码时可 `net10.0-windows`） | 负责组合根、业务服务工作、HTTP 端点与设备所有权；不能假定可在 .NET Framework 4.8 上运行 |
| 厂商 SDK 驱动/适配器 | **按 SDK 实际支持决定** | 可能为 `netstandard2.0` 引用、原生 x64 互操作，或 `net48` x64 的独立适配进程 |
| 测试项目 | 核心库测试 `net10.0`；SDK 适配测试跟随被测宿主 | 旧 SDK 适配测试必须用 Windows x64 / 对应运行时 |

### 如果旧 SDK 不能加载进 net10 的设备宿主

不能直接在 net10 进程中引用 `net48` 程序集。建议按以下优先级处理，并需要你确认：

1. **同进程（首选）**：厂商 SDK 提供可用于 net10 的 .NET Standard/现代 .NET 包装，或 x64 原生 DLL 可通过受控 P/Invoke 使用；先验证具体 SDK，不能凭封装包名猜测。
2. **旧 SDK 适配子进程（可行时的推荐替代）**：设备 WebAPI 宿主仍是 net10 的 `IHost`；为不能在 net10 加载的 SDK 启动一个独立的 `.NET Framework 4.8` x64 适配进程（按 SDK/冲突运行时隔离），通过本机 IPC 把驱动端口请求转给它。这样“一个设备程序”在业务上仍是一个 WebAPI 服务，但物理上有宿主 + SDK 适配子进程，必须明确接受还是不允许。
3. **整个 WebAPI 宿主降回旧框架**：现代 ASP.NET Core/IHost 不支持 .NET Framework 4.8；不将过时且不受支持的 Web 栈作为本框架的默认方案。如果公司政策必须这样做，需要单独重新评估 WebAPI/Blazor 客户端方案。

`net48` 程序集不能被 net10 UI 项目直接 `ProjectReference`。即使将驱动放进独立子进程，Business/契约仍需以 `netstandard2.0` 共享。

具体 SDK、NuGet、原生运行库、版本与许可证都需逐项确认；Windows 构建机还需要对应 .NET Framework Developer Pack/运行时。不得因为“只是构建/测试需要”就自行添加包。

## 4. Mac 开发与未来的 macOS 应用

- 当前 Mac 作为开发机：可开发/测试 netstandard2.0 的 Business/Presentation、net10 的 Avalonia/Blazor、IHost WebAPI 的跨平台部分（用 fake/模拟驱动）。
- Mac 不能假定加载 Windows x64 厂商 SDK；真实硬件验证需要 Windows 宿主。若 WebAPI 宿主为 `net10.0-windows`，Mac 上至少应有一个目标为 `net10.0` 的模拟宿主/测试宿主用于开发和 CI。
- 没有真实硬件时使用**模拟驱动或远程 Windows 设备宿主**，不使用生产设备做开发试验。
- 未来 macOS 应用作为设备 WebAPI 的客户端，通过受控 HTTP 接口访问 Windows 设备程序；不要把 Windows 厂商 SDK 塞进 macOS 进程。
- 若未来要求 Mac 脱离 Windows 直连设备，需要另有 macOS 可运行的驱动/网关/硬件接口，当前不承诺。
- WPF 仍在 Windows 上验收；Mac 不运行 WPF。Blazor 可以在本机开发，但生产访问仍需要验证 WebAPI 地址、认证和权限。

## 5. 实时闭环、插补与安全联锁：仍需精确拆解

你提出“.NET 承担实时闭环/插补/安全联锁”。这三种含义必须分开，不能笼统确认：

| 实际含义 | 架构判断 |
|---|---|
| 厂商运动控制器/驱动器负责伺服闭环与插补；.NET 通过 SDK 下运动命令、切换轨迹、读状态并处理完成/报警 | **可以承接**：控制算法和硬实时仍在控制器硬件内。应明确这不是 .NET 进程自己在计算实时闭环 |
| .NET 进程在通用 Windows 上按固定周期计算插补/伺服闭环，并把设定值发给驱动器 | **当前不能确认**。标准 Windows + 普通 .NET 线程/GC 不提供硬实时保证；需要确定实时运行时、抖动上限、最坏响应和失败保护，可能需要实时 OS/扩展或专用控制器 |
| 安全联锁、急停、安全门、防撞由 .NET 普通进程判定并作为安全功能 | **不应默认接受**。安全功能通常需按适用机械/功能安全标准做风险评估、冗余/诊断与认证，由安全 PLC、安全继电器、安全驱动器/安全控制器承担。.NET 可做非安全级的工艺联锁、报警和状态管理；若要求按安全等级实现，需独立安全设计、认证和硬件选型 |

请提供：控制周期、允许抖动、从检测到停机的最大响应时间、要求的安全等级（如 PL/SIL）、安全功能清单，以及客户/公司已有的认证安全控制器、运动控制器或安全回路。没有这些数据，无法对硬实时/安全功能做负责任承诺。

如果最终确定是“控制器执行闭环/插补，.NET 负责命令、联动和监控”，现有分层可以继续；如果要求 .NET 自身承担硬实时闭环或安全功能，必须在开始业务编码前另立**实时/安全架构评审**，不能把普通 WebAPI 设备程序当作实时控制器。

## 6. 其他已确认/仍待确认的约束

- **生产网络与可靠性**：MES、文件服务器、HIVE 和 PLC 不保证永久在线；需要超时、重连、幂等、重试边界、本地暂存与恢复。离线开发要求仍成立，但生产要有断网降级策略。
- **生产安全**：操作员身份/权限/审计、客户系统凭据、OT/IT 网络分区仍需补；验证用无认证 Blazor/loopback 不能直接暴露到生产网络。WebAPI 一旦被 Blazor 访问，必须明确监听地址、协议、认证、授权、TLS 和审计。
- **业务与驱动边界**：按设备能力/业务域定义端口，按协议/厂商/设备类独立驱动；不建万能驱动，不把厂商 SDK 类型带入 ViewModel。
- **可测试性**：模拟驱动/模拟 WebAPI 是 Mac 与 CI 无硬件测试的必要条件；真实 SDK、真实硬件与客户系统必须在 Windows x64 上验收，不以 Mac 编译成功代替。
- **服务生命周期**：`IHost` 应有明确的启动失败、健康检查、优雅停止与错误处理；设备连接由它管理，避免请求级创建长连接。

## 7. 需要你确认的下一组问题

1. **设备程序粒度**：一台机台/工位一个 `IHost` WebAPI 程序（内部管理该设备的 PLC、运动控制器、相机驱动），还是每个 PLC、相机、运动控制器各一个 WebAPI 程序？该程序是否还需要带本地 UI？
2. **SDK 与运行时的衔接**：各品牌/型号 SDK 是否能在 .NET 10 的 WebAPI 宿主中同进程加载（需要 .NET Standard/现代包装或原生 x64 互操作），还是只能运行在 `.NET Framework 4.8`？如果只能后一种，你是否接受“net10 WebAPI 宿主 + net48 旧 SDK 适配子进程”，还是坚持单个物理进程？
3. **多 UI 并发权限**：是否允许多个 UI 同时读写同一台设备？是否区分只读监视与可写操作？谁可以下发运动/视觉命令？同一设备是否同一时刻只允许一个操作员？
4. **实时与安全**：上表三种含义中，你的实际要求是哪一种？周期、抖动、最大停机响应和安全等级是什么？哪些安全功能必须由认证硬件承担？
5. **生产设备 Windows 版本**：工控机是什么 Windows/位数，是否已安装 .NET Framework 4.8？是否允许安装 .NET 10 运行时用于设备 WebAPI/UI？
6. **客户 HIVE、MES、文件服务器**：接口协议、数据量、鉴权方式、失败容忍度（此前仍未收到具体答复）。

请优先回答第 1–4 项；它们决定是否能在保留 `IHost` WebAPI 设备程序的同时兼容旧 SDK，以及实时/安全目标是否需要新的平台方案。
