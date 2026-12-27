# 工业集成业务范围与架构适配评估（待确认，第二版）

- 状态：**Proposed — 已根据你的最新答复修订；尚未批准，也没有开始源码**
- 日期：2026-12-26
- 相关文档：[设备程序、旧版 SDK 与实时边界](device-runtime.md) · [HMI 功能](hmi.md) · [框架蓝图](framework-blueprint.md) · [Product Principles](PRODUCT.md) · [Design Principles](DESIGN.md) · [Security and Threat Model](SECURITY.md) · [确认清单](confirmation-checklist.md)
- 最新范围补充：设备程序还包含 **HMI 功能**，见 [hmi.md](hmi.md)（D15）。
- 业务核心进一步明确为**工业数据采集**；采集与 HMI 解耦、SQLite 只保存事务型数据、原始高频历史走独立 `IHistoryStore` 端口的方向见[数据采集架构方向](data-acquisition.md)（D18）。

## 1. 结论

**分层骨架仍然可以承接这些业务，但上一版的生产化建议需要修正，不能直接确认“已能承担实时闭环/插补/安全联锁”。**

可以保留的核心：

- ViewModel → 业务服务 → 业务端口 → 独立驱动的调用链；
- 一套 Business 和共享 ViewModel、多个原生 UI 宿主；
- 每个外部技术/设备类一个独立驱动项目，扩展方法显式注册，Microsoft DI，`CommunityToolkit.Mvvm`；
- 离线源码调试、Git、macOS/Windows CI，以及 WPF 的 Windows 验收边界。

最新答复带来的关键修正：

1. **厂商 SDK 通过原生 x64 P/Invoke 接入。** 不再规划旧 `.NET Framework 4.8` SDK 适配子进程，也不要求厂商提供 .NET 10 托管 SDK；设备程序使用 .NET 10 的 WPF/Avalonia、IHost 与 WebAPI，直接调用原生 x64 DLL。核心 Business/契约继续保持 `netstandard2.0`。
2. **设备程序的形态已经明确：每台设备一个 WPF 或 Avalonia 桌面程序，程序启动时初始化 `IHost` 通用主机；同一 `IHost`/同一进程承载 Business、设备和供 Blazor 访问的 WebAPI。** WPF/Avalonia 本地 UI 调用进程内服务，Blazor 通过 HTTP 调用该 WebAPI。窗口关闭/程序退出时 IHost 与 WebAPI 一起停止。设备程序是唯一设备所有者，不能再让各 UI 各自打开 PLC/运动/相机 SDK。**平板作为调试设备通过 Blazor 网页访问、需要跨机器连接；多个 UI 可以同时读写同一设备。** 设备粒度、认证/授权与并发命令语义仍需确认。
3. **实时闭环、插补、安全联锁不能只凭“.NET 承担”这几个字纳入现有架构。** 需要区分：是调用厂商运动控制器来执行闭环/插补，还是 .NET 进程在 Windows 上自行计算实时控制；以及“安全联锁”是否要求安全认证。详见[设备程序、旧版 SDK 与实时边界](device-runtime.md)。
4. **Mac 端当前用于开发，未来可能有 macOS 应用。** 未来 macOS 应用应通过设备宿主的受控接口工作，不应假定可以直接加载 Windows x64 厂商 SDK。

上一版 A1“泛化的无界面站点运行宿主”、A2“允许厂商驱动使用 net10.0-windows”、旧 SDK 适配子进程方案以及“独立无界面 WebAPI 设备程序”的理解均已撤回；现按你明确的 **WPF/Avalonia 启动 IHost，同一进程承载业务、驱动与 WebAPI，Blazor 通过 WebAPI 访问；窗口关闭/程序退出时 IHost 和 WebAPI 一起停止；厂商 SDK 通过原生 x64 P/Invoke 接入**修订。详见[设备运行边界文档](device-runtime.md)。

## 2. 已补充的事实

| 你补充的内容 | 对架构的影响 |
|---|---|
| 每个设备一个程序，使用 IHost 通用主机，由 WPF/Avalonia 启动时初始化 | 每设备一个 WPF 或 Avalonia 桌面设备程序；同一 IHost 进程中承载 UI、Business、驱动和 WebAPI。还需确认“设备”粒度是一个机台/工位，还是每个 PLC、相机、运动控制器各一个设备程序 |
| 可能多个 UI 项目访问框架；Blazor 通过 WebAPI 访问设备 | 本地 WPF/Avalonia UI 在进程内调用 Business；Blazor 通过 HTTP WebAPI 进入同一 Business。共享 ViewModel 的客户端服务在 Blazor 端是 HTTP 代理。需要授权、并发控制和单一命令入口，禁止各自创建驱动连接 |
| 平板作为调试设备通过 Blazor 网页访问 | 必须支持 **Blazor 宿主/设备 WebAPI 的跨机器访问**；网络监听、防火墙、HTTPS/TLS、认证、角色（调试/操作/只读）、审计待设计。具体 Blazor 部署位置仍待确认 |
| 多个 UI 同时读写同一设备 | 允许多个 UI 并发读写；不能依赖“单控制租约”。所有写/运动命令进入设备程序统一的应用服务/命令仲裁入口，进行状态校验、串行化或排队、幂等、超时、取消和冲突返回；只读请求也须遵守 SDK 线程安全规则。需要认证/授权与审计 |
| Mac 端用于开发；未来可能有 macOS 应用 | 当前 Mac 不能作为真实 Windows x64 设备 SDK 的宿主；开发用模拟驱动或远程 Windows 宿主，未来 Mac 应用是受控客户端 |
| .NET 承担实时闭环/插补/安全联锁 | 需拆解为“调用控制器完成闭环/插补”“.NET 自行实时计算”“安全相关联锁”三种不同层级；当前架构只对第一种有明确承接路径，其余需要单独立项，详见设备运行边界文档 |
| PLC：倍福、欧姆龙、汇川等 | 每个协议/厂商一个驱动项目；必须按实际型号与 SDK 建立兼容性清单；不能由一个泛化驱动覆盖 |
| 运动控制器：雷塞、固高、正运动、金橙子等；相机：海康、巴斯乐、映美晶等；GigE（TCP）/USB；SDK 与 Windows 为 64 位 | 通过原生 x64 P/Invoke 接入；需确认各 SDK 的版本、DLL、头文件、调用约定、线程/内存约束、许可证与 x64 前置依赖；若只有 .NET Framework 托管封装且没有可用的原生 C ABI，该型号需单独决策 |
| 厂商没有这么新的 SDK | 通过原生 x64 P/Invoke 接入厂商 SDK；不要求 .NET 10 托管 SDK，也不引入旧 .NET Framework 适配子进程。原生 DLL、头文件、许可证和 P/Invoke 验证清单仍需确认 |
| WPF/Avalonia 窗口关闭/程序退出时 IHost 和 WebAPI 一起停止 | 不默认提供后台驻留或独立服务宿主；Blazor 只在设备桌面程序运行期间可访问 WebAPI。后台服务与设备连接同样随 IHost 停止 |
| 厂商 SDK 用原生 x64 P/Invoke | 设备程序在 Windows x64 内调用原生 DLL；原生崩溃可能同时带走 UI、IHost 和 WebAPI；必须验证调用约定、结构体/指针/内存所有权、线程与超时、异常/崩溃恢复和部署依赖 |

## 3. 能力适配判断

| 业务 | 判断 |
|---|---|
| 公司内部 PLC 设备 | 能按独立驱动/端口承接；需明确具体协议与型号、地址/类型/字节序、重连/超时、读写权限、设备所有权。厂商 SDK 运行时限制决定它放在哪个宿主 |
| 客户 MES | 适合通过业务端口 + 独立集成驱动承接；还需接口文档、鉴权、幂等/重试、故障补偿、审计和断网行为 |
| 客户文件服务器 | 适合独立文件交换驱动；需确认 SMB/SFTP 等协议、凭据、临时写入/原子重命名、校验、大文件与路径安全 |
| 客户 HIVE | 有可用 .NET 接入方式就能用独立适配器承接；仍需确认 HIVE 的实际身份、协议、数据量、批处理/查询语义和是否依赖非 .NET 运行时 |
| 运动控制 | **有条件的适配**：若控制器/驱动器执行闭环与插补，.NET 通过 SDK 下命令、读状态、编排流程，则可承接；若要求通用 Windows 上的 .NET 进程承担硬实时闭环/插补，当前不能承诺。安全认证联锁必须由安全相关控制器/硬件承担，除非另行完成实时/安全方案 |
| 视觉 | 适合以独立采集/视觉驱动 + 业务服务承接；需评估相机厂商 SDK、Windows x64、内存/吞吐、触发与 PLC 握手、算法与采集职责，以及结果超时/复检 |
| 单设备 WPF/Avalonia + IHost + Blazor | 形态已明确：WPF/Avalonia 本地 UI 走进程内业务服务，Blazor 经该 IHost 提供的 WebAPI 进入同一业务服务；窗口/程序结束后全部停止。仍需跨机器边界、权限、并发和故障语义 |
| Mac 开发 / 未来 macOS 应用 | Mac 可以开发和验证核心库、ViewModel、UI 与模拟适配；真实 SDK 仅在 Windows x64 宿主验证。未来 macOS 应用作为远程客户端，或需另行证明可用的跨平台驱动 |
| 生产安全 | 当前验证用无认证 Blazor、loopback、本地 JSON 不足以直接进入生产；仍待生产身份/授权/审计、凭据和 OT/IT 边界设计 |

## 4. 修订后的 A1–A7

### A1 — 每设备一个 WPF/Avalonia 设备程序，启动时初始化 IHost

每个设备程序是一个 WPF 或 Avalonia 桌面程序，启动时创建并启动 `IHost` 通用主机；同一个 IHost/进程承载 Business、设备服务、驱动、后台服务与 WebAPI。组合根通过 `IServiceCollection` 扩展方法注册模块；WPF/Avalonia 本地 UI 直接调用同一 DI 容器中的业务服务，Blazor 通过该 IHost 中的 WebAPI 调用业务服务，WebAPI 入口不直接调用驱动。设备程序是设备所有者，不能各自打开 SDK 连接。**窗口关闭/程序退出时 IHost 与 WebAPI 一起停止（已确认）**，没有默认后台驻留。**平板通过 Blazor 跨机器访问、多个 UI 同时读写同一设备（已确认）**；所有写命令必须经过设备程序的统一应用服务/命令仲裁入口，设计幂等、排队/串行化、超时/取消与冲突返回。设备粒度与权限细节仍待确认。

### A2 — 原生 x64 P/Invoke 与目标框架

- Business、契约、端口与共享 Presentation 继续 `netstandard2.0`；
- UI、IHost、WebAPI 使用 .NET 10（WPF 候选 `net10.0-windows`；Avalonia 在 Windows 加载原生 SDK 时必须运行于 Windows x64；生产机是否支持 .NET 10 待确认）；ASP.NET Core 共享框架提供 Hosting/DI/WebAPI 基础能力，不等于允许任意新增 NuGet 包；
- 设备程序/互操作层通过**原生 x64 P/Invoke** 调用厂商 SDK；不再要求厂商提供 .NET 10 托管 SDK，也不再以 `net48` 适配子进程为默认方案；不把旧 .NET Framework 托管 SDK 程序集加载进 net10 进程；
- 驱动封装项目按互操作和宿主需求选目标（例如 `net10.0-windows`；仅 BCL 互操作且验证通过时可 `netstandard2.0`）；**不再统一要求所有 `Drivers.*` 为 netstandard2.0**；
- P/Invoke 适配需明确调用约定、结构体布局、编码、句柄/非托管内存生命周期、线程限制与超时/取消；局部 `unsafe` 只放最小 adapter。原生 SDK 崩溃会杀死 WPF/Avalonia、IHost 与 WebAPI，需有最小复现、回归测试和恢复策略；
- 原生 DLL、x64 运行库、VC++ Redistributable 等前置依赖、版本与许可证逐项确认并交付；Mac 不能调用这些 Windows 原生 DLL，最多用于无硬件开发、模拟或远程客户端。

### A3 — 生产网络与可靠集成

当前“运行期不依赖网络”的验证假设不能覆盖 MES/HIVE/文件服务器。保留离线开发和调试硬要求；生产运行需要明确受控网络、断网降级、重试、幂等、暂存与恢复、审计。仍需按用例定义成功标准。

### A4 — 实时与安全边界

请将需求落到以下之一：厂商控制器执行伺服闭环/插补，.NET 只下命令和监控；或 .NET 进程在 Windows 上自行计算实时闭环/插补；或安全相关联锁由 .NET 实现。第一种有承接路径；第二、第三种需要新的实时/安全设计、数据（周期、抖动、响应时间、安全等级）与验证，当前不能确认。详见[设备程序、旧版 SDK 与实时边界](device-runtime.md)。

### A5 — 生产安全

跨机器 WebAPI 访问和多 UI 同时读写已确认，因此生产前必须补齐用户认证、调试/操作/只读角色授权、审计、Blazor 与设备 WebAPI 间的 HTTPS/TLS 或受控服务凭据、防火墙/网络边界、危险命令控制与日志。验证基线（loopback、无认证）只能用于开发，不得直接暴露到生产网络。

### A6 — 业务域与驱动边界

按业务能力定义端口，按协议/厂商/设备类建独立驱动。一个驱动不调用另一个驱动；跨设备顺序由 Business 编排。不把厂商 SDK 类型、HTTP DTO 或数据库行泄露给 ViewModel。

### A7 — 模拟与现场验证

每个硬件/协议驱动都要有模拟实现或 fake，用于无硬件的 Mac/CI 开发。真实原生 SDK、真实硬件与客户系统需要在 Windows x64 上做单独验收；不把 Mac 编译成功当作硬件验证。新增托管包（如有）仍需按 NuGet/依赖规则确认，原生 DLL 也需要许可证与交付确认。

## 5. 仍待你回答的问题

1. “每个设备一个程序”的粒度：一台机台/工位一个 WPF/Avalonia 设备程序，还是每个 PLC、相机、运动控制器各一个？同一设备是否只运行 WPF/Avalonia 的其中一个？
2. Blazor 部署与权限：Blazor Web 宿主部署在哪台机器？平板是否只访问 Blazor 网页、再由 Blazor 调用设备 WebAPI，还是浏览器会直接访问 WebAPI？平板“调试设备”的角色允许哪些读写？用户认证由谁提供，角色如何划分？
3. .NET 的“实时闭环/插补/安全联锁”具体是哪一种？控制周期、抖动、最大停机响应、安全等级（如 PL/SIL）以及现在由什么控制器/安全回路负责？
4. 各品牌/型号的原生 SDK 清单：版本、DLL、头文件、x64、调用约定/导出函数、许可证、是否能提供最小示例与 Windows 测试环境？哪些型号只有 .NET Framework 托管封装、没有可用的原生 C ABI？
5. 生产工控机的 Windows 版本，是否支持并允许安装 .NET 10 运行时用于 WPF/Avalonia、IHost 和 WebAPI？
6. 客户 HIVE、MES、文件服务器的接口、鉴权、数据量、重试/断网容忍度（之前尚未回答）。

## 6. 文档影响与状态

这些是待你确认后的修改，当前没有直接改掉基础原则：

- [Product Principles](PRODUCT.md) 的运行期离线表述、[Security and Threat Model](SECURITY.md) 的本地验证假设仍需要按 D14 改写；
- 现有 [AGENTS.md](../AGENTS.md) 的“Drivers.* 全部 netstandard2.0”与 [依赖基线](dependencies.md) 的目标框架矩阵在 D14 修订前不再是可执行的驱动目标框架结论；**驱动框架代码必须等 D14 确认后再写**；
- 框架蓝图保留第一轮验证切片方案，不把新硬件/网络/安全假设偷偷加进去；
- 本次只更新评估文档和确认清单，没有安装任何 SDK、NuGet 包或写源码。

D14 的确认前，请优先回应[设备运行边界文档](device-runtime.md)第 8 节的第 1–3 项。IHost 生命周期与 SDK 运行时衔接已经确认。
