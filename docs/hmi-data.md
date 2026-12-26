# HMI 持久化、报警延迟与 HIVE 上报（待确认）

- 状态：**Proposed — 已确认存储方向，数据模型/接口与 SQLite 包待确认**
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

建议把“本地复位”和“上报 HIVE”彻底分离：

1. HMI 本地命令 → ViewModel → Business 报警服务（同一进程，无 HTTP 自调用、无远程轮询）。
2. 在设备程序的统一命令仲裁下完成当前状态、权限和必要 PLC 联锁检查；需要向 PLC 发复位命令时按设备协议执行。
3. 在同一本地 SQLite 事务中更新报警状态并写入待发送的 HIVE 事件（outbox），**不等待 HIVE HTTP 响应**。
4. 提交后通过进程内状态变更通知更新 HMI；Blazor 等其他 UI 再通过 WebAPI/通知机制读取最新状态。
5. 后台 worker 异步发送 HIVE；断网、超时或 HIVE 慢不会阻塞 HMI 的复位反馈。

必须区分几种状态：**点击已被 HMI 接受** ≠ **PLC/设备已确认复位** ≠ **HIVE 已收到**。如果复位需要 PLC 确认，HMI 可以先立即显示“正在等待设备确认”，最终只以设备/SDK 返回的结果为准，不能伪造成功。

“尽量减少延迟”需要在具体硬件上测量；关键路径内不做网络请求、不做轮询等待、不把高频采集或 SQL 写在 UI 线程。具体延迟上限（毫秒）和 PLC 侧复位语义需你确认。

## 4. HIVE HTTP 上报（建议使用持久 outbox）

建议采用**事务性 outbox**：

- 每个报警事件有唯一 `EventId`，保存可重放 payload；
- 本地保存和状态变更成功后，后台 worker 用 `HttpClient` 发送 HIVE；
- 按配置的超时/重试/指数退避发送；失败保留为待发送，重启后继续；
- 至少一次投递：HTTP 超时并不表示 HIVE 没收到，因此应带 EventId；若 HIVE 支持幂等/去重，按 EventId 去重；否则需定义重复容忍或查询确认机制；
- 多次失败达到阈值要可见（诊断/报警），不能静默丢弃；人工重试/导出需受权限控制；
- 不把 HIVE 响应、网络超时或异常堆栈直接显示给操作员；记录安全摘要。

待确认：HIVE 的 HTTP endpoint、认证方式、请求/响应 schema、是否批量、成功状态码/响应体、报警的产生/确认/复位哪些事件要发、重试次数/间隔、幂等去重、保留时间与最大队列大小。

## 5. SQLite 包与版本（D16，需你确认）

我建议使用 **`Microsoft.Data.Sqlite` 10.0.16**（MIT）作为直接 NuGet 包；它提供 SQLite 的 ADO.NET 接口，不引入 EF Core。该包已知会带入：

- `Microsoft.Data.Sqlite.Core` 10.0.16（MIT，`netstandard2.0`/`net8.0` 资产）；
- `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14（Apache-2.0）；
- `SQLitePCLRaw.core`、`SQLitePCLRaw.provider.e_sqlite3`、`SQLitePCLRaw.provider.dynamic_cdecl`、`SQLitePCLRaw.lib.e_sqlite3` 等传递包/原生库（完整闭包以首次还原后的 lock file 为准）。

**在得到你对 D16 的明确确认前，不添加此包、不执行还原、不提交锁文件。** 其他数据库/ORM（EF Core、Dapper、SQLCipher、SQLite 加密包等）都不在基线中；若以后需要静态加密或 ORM，另行确认。SQLite 数据库文件路径、备份/恢复、权限与迁移方案也待确定。

## 6. 待你确认

1. HIVE 的完整 HTTP 接口、鉴权、payload、成功标准、幂等去重、重试/保留/批量策略。
2. “立刻响应”的具体时延目标；复位是否需要等待 PLC 确认；确认/复位流程的准确语义。
3. 参数持久化的权威关系：SQLite 是 PLC 参数的主数据、备份、版本历史还是缓存？谁可写、写后是否回读校验？
4. 配方是否需要版本/审批/导入导出；报警/参数/审计历史的保留期与清理/备份/恢复策略。
5. SQLite 数据库文件的位置与 Windows 账户/ACL；是否需要静态加密（若需要可能新增 SQLCipher 等包，必须另行确认）。
6. 是否确认 D16 的 `Microsoft.Data.Sqlite` 10.0.16 及上述传递依赖？
