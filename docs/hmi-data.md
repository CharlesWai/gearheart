# HMI 持久化、报警延迟与 HIVE 上报（部分已决策）

- 状态：**Accepted for SQLite access and local alarm-reset path by owner delegation; data model and HIVE interface still pending**
- 日期：2026-12-27
- 相关文档：[HMI 功能](hmi.md) · [HMI 角色、权限与本地登录](hmi-access-control.md) · [Security and Threat Model](SECURITY.md) · [依赖与离线基线](dependencies.md)

## 1. 已确认要求

- 配方、报警、参数需要持久化。
- 报警需要通过 HTTP 发送到 HIVE 系统。
- 报警复位要立刻响应，尽量减少延迟。
- 登录用户/角色/权限数据也使用本地 SQLite。

## 2. 本地持久化边界

建议新增一个**独立的 SQLite 数据驱动项目**（名字待定，例如 `Drivers.Hmi.Sqlite`）实现 Business 定义的端口；HMI/ViewModel 不直接写 SQL，也不直接访问数据库文件。

建议的数据域（逻辑表，不等同最终 schema）：

| 数据域 | 内容 | 说明 |
|---|---|---|
| 用户与安全 | 用户、密码 Hash、角色、权限、继承、审计 | 见[角色与本地登录](hmi-access-control.md) |
| 配方 | 配方头、版本/状态、参数行 | 需确认版本、审批、启用/停用、导入导出 |
| 参数 | 参数定义/当前值/修订、修改人/时间 | 需确认 SQLite 是 PLC 参数的主数据还是备份/缓存；写 PLC 前后的权威关系 |
| 报警 | 报警定义（如需）、实例、发生/确认/复位时间、级别、来源、操作员 | 要能重启恢复，不能只存在内存 |
| 报警待发送 | 待发 HIVE 的事件、payload、事件 ID、状态、重试次数/下一次重试时间 | 用于断网/重启后的可靠补发 |
| 审计 | 登录、权限修改、PLC 参数写、报警复位等 | 保留期和访问权限待定 |
| Schema 版本 | 数据库结构迁移版本 | 升级时必须可回滚/备份 |

本地 SQLite 应是设备程序独占写入口（本地 HMI、WebAPI 都经 Business 服务）；多个 UI 并发读写同一设备不意味着绕过服务直接写数据库。

## 3. 报警复位的低延迟路径

已决定把“本地复位”和“上报 HIVE”彻底分离：

1. HMI 本地命令 → ViewModel → Business 报警服务（同一进程，无 HTTP 自调用、无远程轮询）。
2. 在设备程序的统一命令仲裁下完成当前状态、权限和必要 PLC 联锁检查；需要向 PLC 发复位命令时按设备协议执行。
3. 在同一本地 SQLite 事务中更新报警状态并写入待发送的 HIVE 事件（outbox），**不等待 HIVE HTTP 响应**。
4. 提交后通过进程内状态变更通知更新 HMI；Blazor 等其他 UI 再通过 WebAPI/通知机制读取最新状态。
5. 后台 worker 异步发送 HIVE；断网、超时或 HIVE 慢不会阻塞 HMI 的复位反馈。

必须区分几种状态：**点击已被 HMI 接受** ≠ **PLC/设备已确认复位** ≠ **HIVE 已收到**。如果复位需要 PLC 确认，HMI 可以先立即显示“正在等待设备确认”，最终只以设备/SDK 返回的结果为准，不能伪造成功。

**本地 HMI 报警复位反馈目标为 ≤100 ms**（从操作到 HMI 显示已受理；在目标工控机上实测，不能把未测硬件当作已达标）。该目标不包含等待 PLC 最终确认的时间；关键路径内不做网络请求、不做轮询等待、不把高频采集或 SQL 写在 UI 线程。PLC 侧复位是否成功只以设备/SDK 返回为准。

## 4. HIVE HTTP 上报（建议使用持久 outbox）

建议采用**事务性 outbox**：

- 每个报警事件有唯一 `EventId`，保存可重放 payload；
- 本地保存和状态变更成功后，后台 worker 用 `HttpClient` 发送 HIVE；
- 按配置的超时/重试/指数退避发送；失败保留为待发送，重启后继续；
- 至少一次投递：HTTP 超时并不表示 HIVE 没收到，因此应带 EventId；若 HIVE 支持幂等/去重，按 EventId 去重；否则需定义重复容忍或查询确认机制；
- 多次失败达到阈值要可见（诊断/报警），不能静默丢弃；人工重试/导出需受权限控制；
- 不把 HIVE 响应、网络超时或异常堆栈直接显示给操作员；记录安全摘要。

已决定：报警的**产生、确认、复位**等生命周期事件都生成唯一 `EventId` 并至少一次发送；未确认全部细节之前，按这个最小事件集合实现 outbox。仍待确认：HIVE 的 HTTP endpoint、认证方式、请求/响应 schema、是否批量、成功状态码/响应体、重试次数/间隔、幂等去重、保留时间与最大队列大小。

## 5. SQLite 包与版本（D16，已决定）

依你的授权，决定使用 **`Microsoft.Data.Sqlite` 10.0.16**（MIT）作为直接 NuGet 包；它提供 SQLite 的 ADO.NET 接口，是底层提供程序，本身不是 ORM（叠加 Dapper 的决定见第 6 节）。各关联包的作用：

- `Microsoft.Data.Sqlite`：便利入口/元包，拉取 `Microsoft.Data.Sqlite.Core` 与原生 SQLite 运行时捆绑；本身基本不含实现 DLL。
- `Microsoft.Data.Sqlite.Core` 10.0.16（MIT，`netstandard2.0`/`net8.0` 资产）：托管 ADO.NET 提供程序，提供 `SqliteConnection`、`SqliteCommand`、`SqliteDataReader`、事务、参数等。
- `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14（Apache-2.0）：选择和初始化 SQLite 原生库的捆绑包，让我们的代码不用自己部署/初始化本机 SQLite。
- `SQLitePCLRaw.core`：托管的底层 SQLite 抽象/接口层，上面的 ADO.NET 提供程序通过它调用原生库。
- `SQLitePCLRaw.provider.e_sqlite3`：把 core 的调用绑定到 SQLite 原生实现的 provider。
- `SQLitePCLRaw.provider.dynamic_cdecl`：部分平台上按系统方式动态加载原生库的 provider（bundle 的传递依赖之一）。
- `SQLitePCLRaw.lib.e_sqlite3`（及 bundle 按目标平台/RID 解析出的原生资产）：真正编译好的 SQLite 原生库；它们不是额外业务框架。

这些虽然看起来包多，但分工是“ADO.NET API → 低层封装 → provider → 原生 SQLite 引擎”，不是多套 ORM。完整闭包以首次还原后的 lock file 为准。

该包已按 D16 由用户授权决定，但目前尚未安装、未还原，也不会在整体架构确认前开始写源码。其他数据库/ORM（EF Core、SQLCipher、SQLite 加密包等）不采用；以后若需要静态加密，另行确认。SQLite 数据库文件路径、备份/恢复、权限与迁移方案仍待设计。

## 6. SQLite 访问方式（D17，已决定：Dapper）

依你的授权，决定使用 **Dapper 2.1.100 + Microsoft.Data.Sqlite 10.0.16**：Dapper 负责参数化 SQL 与结果映射，Microsoft.Data.Sqlite 是底层 ADO.NET 提供程序；不使用 EF Core。

决策理由（面向工控数据采集）：

- Dapper 保留显式 SQL、参数和事务，行为容易调试，启动/运行开销小于 EF Core；又比纯手写 ADO.NET 映射更省样板。
- 当前 SQLite 只保存用户/角色、配方、参数、报警和 outbox 等事务型数据，表关系清晰，不需要 EF Core 的变更追踪/对象模型。
- EF Core SQLite 会引入更多关系型/核心/提供程序包和迁移工具，且其变更追踪与 LINQ 生成 SQL 的隐式行为不利于对报警/outbox 事务和高频采集路径做性能/延迟分析。
- Dapper 2.1.100 的 `net10.0` 资产没有额外 NuGet 依赖（已查 nuspec）；它是 Apache-2.0 许可的独立包。`Microsoft.Data.Sqlite` 仍是必需的底层 ADO.NET 提供程序，不能被 Dapper 替代。
- 默认迁移使用显式编号 SQL 脚本与数据库 schema 版本，不用 EF Core migrations。Dapper 不负责迁移。

仍必须参数化查询、显式事务；报警状态与 outbox 写入同一本地事务。个别 PRAGMA/大容量批量操作允许在 SQLite 驱动内使用原生 ADO.NET SQL，但常态映射统一使用 Dapper。Dapper 已按 D17 决定，但包尚未安装；也不能在整体架构确认前开始源码。

## 7. 待你确认

1. HIVE 的完整 HTTP 接口、鉴权、payload、成功标准、幂等去重、重试/保留/批量策略。
2. 复位是否需要等待 PLC 确认；确认/复位流程的准确业务语义（已定本地 HMI 反馈目标 ≤100 ms，仍须在目标硬件实测）。
3. 参数持久化的权威关系：SQLite 是 PLC 参数的主数据、备份、版本历史还是缓存？谁可写、写后是否回读校验？
4. 配方是否需要版本/审批/导入导出；报警/参数/审计历史的保留期与清理/备份/恢复策略。
5. SQLite 数据库文件的位置与 Windows 账户/ACL；是否需要静态加密（若需要可能新增 SQLCipher 等包，必须另行确认）。
