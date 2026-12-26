# GitHub CI/CD 基线（待确认）

- 状态：**Proposed — GitHub 账户/仓库尚未提供；当前没有 remote、没有 Actions workflow**
- 日期：2026-12-26
- 适用范围：拿到 GitHub 仓库后的持续集成与后续持续交付

## 1. 已确定的方向与边界

- 使用 **GitHub Actions** 做 CI/CD，仓库由你在架构确认后提供。
- CI 必须覆盖：macOS 上构建/测试 Avalonia、Blazor 与全部基础类库；Windows 上构建 WPF 并运行测试。后端基础类库在两边都应可构建。
- 恢复 NuGet 包时使用 `packages.lock.json` 的 locked mode，SDK 使用仓库 `global.json` 固定的版本；不在 CI 里临时安装或升级包。
- CI 可以联网从 nuget.org 还原已确认的包；本地离线开发使用[依赖与离线基线](dependencies.md)中选定的本地源。两条路径必须由同一份集中版本和锁文件保持一致。
- CI 只使用 GitHub 官方维护的基础 Action（如 `actions/checkout`、`actions/setup-dotnet`），不引入第三方 Marketplace Action；Action 引用固定在经审查的不可变提交/精确版本上，不随浮动标签自动变化；`GITHUB_TOKEN` 默认只读。
- **CD 的具体部署目标与步骤等真实业务介绍后再设计**：目前不知道要发布的是桌面安装包、Blazor 服务、内部工具还是其他形态，不能先虚构发布流程、服务器或密钥。
- 只需提供 GitHub 仓库地址/名称与需要的分支；**不要把 GitHub 密码、PAT 或私钥发在对话或提交进仓库**。如需推送，使用本机已有的 GitHub 登录方式或你认可的安全凭证流程。

## 2. 首轮 CI 计划（拿到仓库后落地）

计划新增 `.github/workflows/ci.yml`，触发条件为 `push` 与 `pull_request`；同一分支的新运行取消旧运行。

### macOS job

- 使用 GitHub 托管的 macOS runner，检出仓库；
- 按 `global.json` 安装/选择 .NET 10 SDK；
- 以 locked mode 恢复包；
- 构建 `AppFoundation.macOS.slnf`（不含 WPF），运行全部测试；
- 确认构建后锁文件没有被静默改写。

### Windows job

- 使用 GitHub 托管的 Windows runner，检出仓库；
- 按 `global.json` 安装/选择 .NET 10 SDK；
- 以 locked mode 恢复完整解决方案的包；
- 构建包含 WPF 的完整解决方案，运行全部测试；
- 同样确认锁文件没有被静默改写。

CI 的通过标准是 **0 错误、0 被提升为错误的警告、全部已添加测试通过**。未实际执行过的检查不会写成通过。

### 暂不在托管 CI 中承诺的事

- GitHub 托管 Windows runner 可以证明 WPF **能构建、相关测试能通过**，但不能自动等价于交互式桌面体验验收。WPF 的真实窗口操作仍需 Windows 上的手工验证，或以后提供可交互的自托管 Windows runner 并另行确认 UI 自动化方案。
- 不在 CI 中启动需要图形会话的 Avalonia/Blazor 手工冒烟；macOS 上的实际界面验证仍按[框架蓝图](framework-blueprint.md#9-测试与验收)的验收场景执行。
- 不把第三方代码覆盖率、截图对比或浏览器自动化包作为 CI 基线；如要加入，先确认依赖和离线影响。

## 3. 后续 CD（真实业务与部署目标明确后）

届时单独确认：

- 交付物：例如 macOS `.app`/安装包、Windows 安装程序、Blazor 部署包或容器，哪一种真正需要；
- 发布触发：标签、手工审批还是合并到指定分支；
- 环境与密钥：GitHub Environments、OIDC 或受控 Secrets；
- 签名/公证/证书与版本号策略；
- 回滚与制品保留期限。

在这些内容确认前，不创建部署 workflow，不向任何服务器或商店发布。

## 4. 离线 CI（仅在需要时）

如果最终要求 CI runner 也完全断网：

- 需要带本地 NuGet 源和固定 SDK 的自托管 runner；
- 需要提前把离线包归档同步到 runner，并校验哈希；
- 这会影响 runner 的维护与安全边界，另行确认。

首轮默认方案是“开发离线可复现、GitHub 托管 CI 在线还原已锁定的包”。

## 5. 接收到 GitHub 仓库后的步骤

1. 核对仓库地址、分支和可见性，添加本地 remote；
2. 按[确认清单](confirmation-checklist.md)的结论落地源码与 CI workflow；
3. 在首次 push / PR 上实际观察 macOS 与 Windows 两个 job，记录结果；
4. 若仓库权限允许，和你在 GitHub 上确认是否将这两个 job 设为必需检查；不擅自修改仓库权限。
