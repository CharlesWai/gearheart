# GitHub CI/CD 基线（CI 已落地；CD 目标已定，release workflow 待实现）

- 状态：**Accepted — GitHub Actions CI 已启用并在 macOS/Windows 通过；CD 目标与发布策略已确认，尚未创建 release workflow**
- 日期：2026-12-27
- 仓库：[CharlesWai/gearheart](https://github.com/CharlesWai/gearheart)（Public，默认分支 `main`）
- 工作流：[.github/workflows/ci.yml](../.github/workflows/ci.yml)

## 1. 仓库与访问

- 代号 **Gearheart（齿轮之心）**，仓库名 `gearheart`；GitHub 所有者 `CharlesWai`。
- 由用户通过 GitHub 官方设备登录授权 `gh` CLI 创建并推送；没有把密码、PAT、token 或私钥写入仓库。
- `origin` 为 `https://github.com/CharlesWai/gearheart.git`，`main` 跟踪 `origin/main`。
- GitHub Actions 已启用；当前只使用 GitHub 官方 action，并固定在下列 commit：
  - `actions/checkout` — `3d3c42e5aac5ba805825da76410c181273ba90b1`（v7.0.1）
  - `actions/setup-dotnet` — `0f4a354dd5547a28c70b7853dbd95d5b67886e73`（v6.1.0）

## 2. 实际工作流

触发：`push` 到 `main`、`pull_request`、`workflow_dispatch`；concurrency 取消同 ref 的旧运行；顶层权限 `contents: read`。每次 checkout 设置 `persist-credentials: false`。两个 job 均按 `global.json`（SDK `10.0.100`，`rollForward: latestFeature`）运行 `actions/setup-dotnet`。

### macOS

当前 `runs-on: macos-15-intel`（x64）。GitHub 的 macOS arm64 托管 runner 在 2026-12-27/28 多次 15 分钟仍无法分配到机器；本 job 只验证与架构无关的 `netstandard2.0` 共享库，因此改用可用的 Intel runner。Avalonia 的 `osx-arm64` 发布任务仍需在 arm64 runner（或等效 Apple Silicon 构建环境）验证。

1. `dotnet restore AppFoundation.macOS.slnf --locked-mode`
2. `dotnet build AppFoundation.macOS.slnf -c Release --no-restore`
3. `dotnet test --project tests/AppFoundation.Presentation.Tests/AppFoundation.Presentation.Tests.csproj -c Release --no-build`

`AppFoundation.macOS.slnf` 只包含 Business、Drivers.SystemInfo、Hosting、Presentation 和测试；WPF/net48 相关项目不在 macOS 构建范围。

### Windows

1. `dotnet restore AppFoundation.slnx --locked-mode`
2. `dotnet build AppFoundation.slnx -c Release --no-restore`
3. `dotnet test --project tests/AppFoundation.Presentation.Tests/AppFoundation.Presentation.Tests.csproj -c Release --no-build`

Windows job 构建完整解决方案（包括 WPF Controls 与 net48 WPF Standalone）。NuGet 还原使用已提交的 7 个 `packages.lock.json`；`RestorePackagesWithLockFile=true` 在 `Directory.Build.props` 中开启，`--locked-mode` 防止 CI 静默改写依赖。

测试使用 Microsoft.Testing.Platform 模式：`global.json` 设置 `test.runner = Microsoft.Testing.Platform`，命令使用 `dotnet test --project ...`（`.NET 10 SDK` 不再接受旧的 VSTest 目标）。这不是新增包，MSTest.Sdk 仍为 4.5.3。

## 3. 已运行结果

- **成功运行：** [run 52066248976](https://github.com/CharlesWai/gearheart/actions/runs/52066248976)（commit `232c23e`）
  - macOS：构建成功，测试 **5/5 通过**（17s）。
  - Windows：完整解决方案构建成功，测试 **5/5 通过**（1m8s）。
  - Restore 在锁定模式下成功；未出现被提升为错误的警告。
- 删除首次 bootstrap 条件并统一 locked-mode 后，[run 52066845723](https://github.com/CharlesWai/gearheart/actions/runs/52066845723)（commit `2684277`）再次成功：macOS 13s、Windows 1m6s，两个 job 各 **5/5** 测试通过。
- 首次运行（`53fd944`，run `52065925330`）在 restore/build 成功后，于 test 步骤失败：`.NET 10 SDK` 的 VSTest 目标不再支持 Microsoft.Testing.Platform。已通过 `global.json` 的 MTP runner 设置和 `dotnet test --project` 修复，并重新运行成功。
- 仅文档的 `d649d50` 和 `23c3150` 运行遇到 GitHub macOS arm64 托管 runner 容量不足（15 分钟仍未分配到机器，job 被取消），不是代码失败；工作流随后切换为 `macos-15-intel`。
- GitHub 托管 Windows runner 只证明 WPF **可构建、自动化测试可通过**；没有启动交互式 WPF 窗口做人工验收。该验收仍需 Windows 交互环境。

## 4. 当前未包含的边界

- 未设置 branch protection / required status checks；这需要仓库管理员在 GitHub 设置中确认。
- 未创建 CD workflow、发布环境、密钥或实际发布步骤；CD 目标/发布策略已记录，但 Avalonia、.NET 10 WPF、Blazor 应用项目尚未创建。
- CI 未连接真实 PLC、运动、视觉、HIVE 或客户网络；只验证当前源码、组件与测试。
- 没有第三方 Marketplace action、覆盖率/截图对比/UI 自动化包。

## 5. 后续 CD（目标/发布策略已确认，workflow 待实现）

已确认：Avalonia 为 **macOS ARM 主目标 + Linux/Windows x64 与 ARM64**；WPF .NET 10 为 **Windows 10 21H2+、x64**；WPF .NET Framework 4.8 为 **Windows 7 SP1+、x64**；Blazor Web 为 **Windows 宿主/Windows 容器 + Linux 容器/Linux 原生**。Windows 交付 **EXE 安装包 + ZIP**；发布到 **GitHub Releases**，**人工审批触发**，**签名按情况启用**（未签名只用于内部验证）。版本号原则为“不新增模块的小改动递增版本号”，建议按 SemVer PATCH；新增模块 MINOR、破坏性变更 MAJOR（待确认）。目标矩阵、OS 边界与未决项见 [CD 目标平台与发布矩阵](cd-targets.md)。

当前仍没有实际 release workflow：Avalonia、.NET 10 WPF、Blazor 应用项目尚未创建；Blazor 的 Windows 宿主形式（IIS/Windows Service/Kestrel）和 EXE 安装器技术（Inno Setup 等）仍待确定。不做未经确认的发布。

## 6. 离线开发

GitHub 托管 CI 走 nuget.org 还原已锁定版本的包。车间离线交付仍按[依赖与离线基线](dependencies.md)选择的方案另行准备 SDK/目标包和 NuGet 离线归档；不能把 GitHub 上的 CI 结果当作离线机器已经可构建。
