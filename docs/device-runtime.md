# 设备程序（WPF/Avalonia + IHost WebAPI）、旧版 SDK 与实时边界（待确认）

- 状态：**Reference — 设备程序与 P/Invoke 方向已随 B1–B10 确认；实时/安全等业务细节后置**
- 相关文档：[工业集成适配评估](industrial-integration.md) · [框架蓝图](framework-blueprint.md) · [Security and Threat Model](SECURITY.md) · [确认清单](confirmation-checklist.md)

## 1. 已明确的设备程序形态

- **设备程序是一个 WPF 或 Avalonia 桌面程序。** 程序启动时初始化 **`IHost` 通用主机**，用 Microsoft DI/IoC 承载业务服务、设备和供 Blazor 访问的 WebAPI。
- **设备程序还有一个 HMI 功能。** 当前理解为 WPF/Avalonia 的本地界面承担现场 HMI；是否另有独立 HMI 项目/窗口待确认。候选范围、交互要求与待确认问题见 [HMI 功能](hmi.md)（D15）。
- **WPF/Avalonia 本地 UI 和 WebAPI 在同一个 `IHost`/同一进程中**；它们调用同一套 Business 服务和端口。
- **Blazor Web 端不是设备驱动宿主**：它通过 HTTP 调用设备程序暴露的 WebAPI 访问设备。
- 每台设备一个设备程序；可能多个 UI 项目共享框架，Blazor 是其中通过 WebAPI 访问设备的客户端。
- Mac 当前用于开发；未来可能有 macOS 应用。
- .NET 被期望承担实时闭环、插补和安全联锁。
- PLC：倍福、欧姆龙、汇川等；运动控制器：雷塞、固高、正运动、金橙子等；相机：海康、巴斯乐、映美晶等（具体型号与官方拼写待清单确认）。
- 相机链路：基于 TCP 的 GigE 与 USB；SDK 与运行环境是 Windows 64 位。
- **窗口关闭或程序退出时，`IHost` 和 WebAPI 一起停止。** 不默认提供托盘/后台驻留；Blazor 只在桌面程序运行期间能访问该设备程序。
- **厂商 SDK 通过原生 x64 P/Invoke 接入**：不再规划 `.NET Framework 4.8` 旧 SDK 适配子进程，也不要求厂商提供 .NET 10 的托管 SDK。
- **平板会作为调试设备通过 Blazor 网页访问；WebAPI 需要支持跨机器访问。**
- **多个 UI（本地 WPF/Avalonia、Blazor 会话、平板）可以同时读写同一设备。**

之前的“独立无界面 WebAPI 设备程序”理解有误，已撤回：设备程序不是无界面的独立服务端程序，而是**由 WPF/Avalonia 启动并持有 IHost 的桌面程序**；WebAPI 是该 IHost 向 Blazor 提供的访问面。

## 2. 正确的宿主结构与所有权

```text
每台设备一个 WPF 或 Avalonia 桌面程序（同一时间选一种 UI 宿主）

  UI 进程启动
    └─ 创建并启动 IHost 通用主机
         ├─ 配置 / Microsoft DI（AddXxx() 扩展注册各模块）
         ├─ Business 服务 / 设备端口 / 独立驱动
         ├─ 后台服务（连接、重连、调度、状态维护等）
         └─ ASP.NET Core WebAPI（由该设备程序提供）

  WPF/Avalonia View
    └─ 共享 ViewModel → Business 服务（同一进程、同一 DI 容器）

  Blazor Web
    └─ 共享 ViewModel → 客户端 HTTP 服务 → WebAPI
         → Business 服务 → 端口 → 驱动 → PLC / 运动控制器 / 相机
```

规则：

- **`IHost` 是设备程序的通用主机和组合根。** 使用 `IServiceCollection` 扩展方法注册各模块，不引入自研 Host、第二套容器或反射扫描。
- 桌面的 WPF/Avalonia UI 与 WebAPI 必须调用同一套业务服务，不能各自复制一份规则；只有传输层入口不同。
- **设备 SDK 连接和命令只有一个所有者**：该设备程序的 IHost 进程。Blazor 不能在其他进程中直接打开设备驱动或 SDK。
- WPF/Avalonia 的本地 ViewModel 调用进程内业务服务；Blazor 的 ViewModel 调用 HTTP 客户端服务，再由设备 WebAPI 进入同一业务服务。ViewModel 仍然只依赖 UI 中立的服务契约。
- 本地 UI 与 Blazor 并发访问同一设备时，由设备业务服务/设备驱动程序完成命令串行化、排队、幂等、超时和错误返回；不能靠两个 UI 各自判断状态。
- `IHost` 的生命周期由桌面程序管理：程序启动时初始化/`StartAsync`，窗口关闭/程序退出时正常停止；后台服务、设备连接与 WebAPI 都跟随该生命周期。**已确认不会在窗口关闭后继续提供 Blazor 访问。** 如未来需要，属新增需求，需重新设计。
- WebAPI 控制器/最小 API 只做协议适配：接收请求、调用业务服务并返回 DTO/结果，不写业务规则、不直接访问驱动。
- 设备程序的业务、DI 和 WebAPI 基础组件来自已确认的 Microsoft 运行时/共享框架；仍不得自行引入其他 NuGet 包或第三方 Web 框架。

## 3. 目标框架与旧 SDK 的冲突

`IHost` + 当前 ASP.NET Core WebAPI 属于现代 .NET。**已确定用原生 x64 P/Invoke 调用厂商 SDK**，因此不走“旧 .NET Framework 托管 SDK 程序集加载进 net10 进程”的路线；目标框架与互操作边界按下面处理：

| 对象 | 候选目标框架 | 说明 |
|---|---|---|
| Business 契约、模型、端口 | `netstandard2.0` | 可被不同 .NET 运行时共享 |
| Presentation（共享 ViewModel） | `netstandard2.0` | 供 UI 项目使用；不引用任何设备 SDK |
| Blazor Web | `net10.0` | HTTP 客户端；不直接加载设备 SDK |
| WPF 设备程序（IHost + WebAPI + UI） | 候选 `net10.0-windows`（待确认） | 同一进程里同时有 WPF、IHost、WebAPI；生产机 OS 是否支持 .NET 10 待确认 |
| Avalonia 设备程序（IHost + WebAPI + UI） | 候选 `net10.0`；加载 Windows 原生 SDK 时必须运行在 **Windows x64**，条件允许时用 `net10.0-windows` | Mac 可用于无硬件开发/模拟；不能加载 Windows x64 原生 SDK |
| 厂商 SDK 驱动/互操作层 | 随宿主/平台；可为 `net10.0-windows` 或仅用 BCL 互操作时的 `netstandard2.0`（需验证） | 通过原生 x64 P/Invoke 调用厂商 SDK；不把旧 .NET Framework 托管 SDK 程序集加载进 net10 进程，也不要求厂商 .NET 10 托管 SDK |
| 持久/后台服务 | 依附于设备程序的 IHost | 与桌面程序同生命周期；已确认随窗口关闭/程序退出停止，不默认增加服务宿主 |

关键限制：

- **不再使用“旧 SDK 适配子进程”**。若某个厂商/型号只能提供 .NET Framework 托管封装且没有可用的原生 C ABI，不能靠当前 P/Invoke 方案接入；该型号需要单独列出和决策，不能假定可用。
- WPF/Avalonia 设备程序必须运行在 Windows x64 才能调用这些原生 DLL；Mac 只用于无硬件开发、模拟或远程客户端，不执行 Windows 原生 SDK。
- **P/Invoke 风险与约束**：必须按厂商头文件/文档精确声明调用约定、结构体布局、指针/数组/字符串编码、句柄所有权和释放顺序；优先用 `SafeHandle`/显式释放，不依赖 GC 猜测非托管资源生命周期。封送和内存访问需用局部 `unsafe` 时只放在最小 adapter 内。
- 非托管调用可能阻塞或崩溃；长调用不能占用 UI 线程，设备调用需要按设备串行化并设超时/取消。**原生 SDK 崩溃会杀死同一进程的 WPF/Avalonia、IHost 与 WebAPI**，这是单进程 P/Invoke 方案接受的残余风险；必须有最小复现、回归测试与现场可恢复策略。
- 原生 DLL、x64 运行库、VC++ Redistributable 等前置依赖、版本与许可证要逐项确认并随部署交付；不得因“只是构建/测试需要”自行添加包。
- 不把整个 WPF/Avalonia 设备程序降级到 .NET Framework 4.8；逻辑上的业务层/契约仍保持 `netstandard2.0`。

## 4. Blazor 与本地 UI 的访问边界

- **WPF/Avalonia 本地 UI**：在进程内通过 DI 调用 Business 服务，不必经过 HTTP 自调用。
- **Blazor Web**：通过 HTTP 调用同一个设备程序 IHost 中的 WebAPI，然后进入同一 Business 服务。
- Blazor 使用与 WPF/Avalonia 相同的共享 ViewModel，但它的服务实现是 HTTP 客户端代理，不依赖服务端驱动或厂商 SDK。
- 必须定义一套明确的 HTTP API 契约和 DTO；不把厂商 SDK 类型或内部领域实体直接暴露给 Blazor。API 路由、版本、错误格式、幂等键和调用关联待业务用例确定。
- **跨机器访问已确认**：平板作为调试设备通过 Blazor 网页访问，因此 Blazor Web 宿主与设备 WebAPI 之间必须支持跨机器 HTTP(S)。具体 Blazor 部署位置与网络拓扑待确认；第一轮验证切片仍可用 loopback 开发，但生产设计必须包含受控的跨机器访问。
- **多个 UI 并发读写已确认**：本地 WPF/Avalonia、多个 Blazor 会话/平板等可以同时读写同一设备。所有写命令/运动命令必须进入设备程序的同一应用服务/命令仲裁入口，由设备程序统一校验状态、排序或排队、幂等、超时、取消并返回关联结果；不能依赖各 UI 自己加锁或“先读后写”的假设。只读请求也按设备 SDK 的线程安全规则处理。
- 平板/远程 Blazor 是额外网络边界：必须设计用户认证、角色授权（例如调试、操作、只读）、审计，以及 Blazor 宿主与设备 WebAPI 之间的 HTTPS/TLS、服务凭据与网络安全策略。这些机制尚未选定，但不能因为“局域网”就暴露无认证接口。
- 必须定义并发命令语义：命令标识与关联 ID、幂等、状态版本或条件检查、冲突响应、队列上限、取消/超时、多个 UI 之间的状态刷新或通知。如果两个命令会同时改变同一设备/轴/相机，设备程序必须可预测地拒绝、串行化或排队，不能同时下发给非线程安全的原生 SDK。

## 5. Mac 开发与未来的 macOS 应用

- 当前 Mac 用于开发：可以开发/测试 netstandard2.0 的 Business/Presentation、net10 的 Avalonia/Blazor，并在 Mac 上启动 IHost + WebAPI + fake 驱动。
- **Mac 不能加载 Windows x64 原生 SDK 或 P/Invoke DLL**；真实硬件验证只能在 Windows x64 设备程序进行，Mac 不使用生产设备做开发试验。
- 未来 macOS 应用可以采用同一套架构（Avalonia 启动 IHost），但只有在实际设备 SDK 可在 macOS 运行，或通过 Windows 设备程序/网关远程访问时，才能真正控制设备。不能直接假定 Windows 厂商 SDK 跨平台。
- 若要求“Mac 离线直连设备”，需要另行验证 macOS 驱动或硬件接口；当前不承诺。
- WPF 仍只在 Windows 上验收；Mac 不运行 WPF。

## 6. 实时闭环、插补与安全联锁：仍需精确拆解

你提出“.NET 承担实时闭环/插补/安全联锁”。这三种职责必须分开，不能笼统确认：

| 实际含义 | 架构判断 |
|---|---|
| 厂商运动控制器/驱动器负责伺服闭环与插补；.NET 设备程序通过 SDK 下运动命令、切换轨迹、读状态并处理完成/报警 | **可以承接**：控制算法和硬实时仍在控制器硬件内。应明确这不是 .NET 进程自己在计算实时闭环 |
| .NET 设备程序在通用 Windows 上按固定周期计算插补/伺服闭环，并把设定值发给驱动器 | **当前不能确认**。标准 Windows + 普通 .NET 线程/GC 不提供硬实时保证；需要确定实时运行时、抖动上限、最坏响应和失败保护，可能需要实时 OS/扩展或专用控制器 |
| 安全联锁、急停、安全门、防撞由 .NET 普通进程判定并作为安全功能 | **不应默认接受**。安全功能通常需按适用机械/功能安全标准做风险评估、冗余/诊断与认证，由安全 PLC、安全继电器、安全驱动器/安全控制器承担。.NET 可做非安全级的工艺联锁、报警和状态管理；若要求按安全等级实现，需独立安全设计、认证和硬件选型 |

请提供：控制周期、允许抖动、从检测到停机的最大响应时间、安全等级（如 PL/SIL）、安全功能清单，以及客户/公司已有的认证安全控制器、运动控制器或安全回路。没有这些数据，无法对硬实时/安全功能做负责任承诺。

如果最终确定是“控制器执行闭环/插补，.NET 负责命令、联动和监控”，现有分层可以继续；如果要求 .NET 设备程序自身承担硬实时闭环或安全功能，必须在开始业务编码前另立**实时/安全架构评审**，不能把普通 WPF/Avalonia 设备程序当作实时安全控制器。

## 7. 其他约束

- **生产网络与可靠性**：MES、文件服务器、HIVE 和 PLC 不保证永久在线；需要超时、重连、幂等、重试边界、本地暂存与恢复。离线开发要求仍成立，但生产要有断网降级策略。
- **生产安全**：操作员身份/权限/审计、客户系统凭据、OT/IT 网络分区仍需补；验证用无认证 Blazor/loopback 不能直接暴露到生产网络。
- **业务与驱动边界**：按设备能力/业务域定义端口，按协议/厂商/设备类独立驱动；不建万能驱动，不把厂商 SDK 类型带入 ViewModel。
- **可测试性**：模拟驱动/模拟 WebAPI 是 Mac 与 CI 无硬件测试的必要条件；真实 SDK、真实硬件与客户系统必须在 Windows x64 上验收，不以 Mac 编译成功代替。
- **服务生命周期**：已确认 IHost/WebAPI 随窗口关闭或程序退出停止；启动失败、健康检查、优雅停止与设备连接释放仍需实现与验证。

## 8. 需要你确认的下一组问题

1. **设备程序粒度**：一台机台/工位一个 WPF 或 Avalonia 设备程序（内部管理该设备的 PLC、运动控制器、相机驱动），还是每个 PLC、相机、运动控制器各一个设备程序？同一台设备运行时是否只会启动 WPF 或 Avalonia 的其中一个？
2. **Blazor 部署位置与权限**：Blazor Web 宿主运行在哪台机器上？平板浏览器是只连接 Blazor 宿主，再由 Blazor 宿主调用设备 WebAPI，还是浏览器会直接访问 WebAPI？平板“调试设备”的权限边界是什么？用户认证由谁提供，各角色（调试/操作/只读）允许哪些读写命令？
3. **实时与安全**：上表三种含义中，你的实际要求是哪一种？周期、抖动、最大停机响应和安全等级是什么？哪些安全功能必须由认证硬件承担？
4. **SDK/P/Invoke 清单**：每个品牌/型号对应的原生 SDK 版本、DLL 和头文件、x64、调用约定/导出函数、许可证、是否能提供最小示例与 Windows x64 测试环境？哪些型号只有 .NET Framework 托管封装、没有可用的原生 C ABI？
5. **生产设备 Windows 版本**：工控机是什么 Windows 版本/位数？是否支持并允许安装 .NET 10 运行时用于 WPF/Avalonia、IHost 和 WebAPI？
6. **客户 HIVE、MES、文件服务器**：接口协议、数据量、鉴权方式、失败容忍度（此前仍未收到具体答复）。

已确认：IHost/WebAPI 随桌面程序停止；使用原生 x64 P/Invoke；平板通过 Blazor 跨机器访问；多个 UI 可同时读写同一设备。请优先回答第 1–3 项，其余信息用于后续实现设计。
