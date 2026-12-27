# CD 目标平台与发布矩阵（目标/发布策略已确认，CD 尚未落地）

- 状态：**Targets and release policy accepted from user; release workflow pending (applications not all created)**
- 日期：2026-12-27
- 相关文档：[CI/CD 基线](ci-cd.md) · [单机 net48 WPF 边界](single-machine-portability.md) · [基础架构确认基线](architecture-baseline.md)

## 1. 已确认的目标平台

| 项目 | 目标平台 | 目标框架/运行时 | 发布形态/备注 |
|---|---|---|---|
| Avalonia UI | **macOS ARM 为主；新增 Linux、Windows** | .NET 10；`osx-arm64` 为主，Linux/Windows 默认 `linux-x64` / `win-x64`（如要 ARM64 另说） | 同一 Avalonia 应用发布多个平台的桌面制品；macOS 仅 Apple Silicon 作为主目标。 |
| WPF（.NET 10） | **Windows 10 21H2（build 19044）及以上**，x64 | .NET 10，Windows Desktop；目标 TFM 拟为 `net10.0-windows10.0.19044.0` | 自包含发布；最低 OS build 在项目创建时写入 `<SupportedOSPlatformVersion>`。 |
| WPF（.NET Framework 4.8） | **Windows 7 SP1 及以上**，当前项目 x64 | .NET Framework 4.8 | 目标机器须先安装 .NET Framework 4.8；Windows 7 需要 SP1 和系统更新。如要 32 位另出 x86。 |
| Blazor Web App | **Windows** 宿主/容器模式 | .NET 10，ASP.NET Core Runtime | 不发布 Linux 原生或 Linux 容器目标。优先 Windows 原生宿主；如需 Docker，则用 Windows 容器；二者最终形态待确认。 |

## 2. 发布与审批

- **发布位置：GitHub Releases。** 桌面制品/Blazor 制品作为 release assets；不创建 GHCR/Linux 容器发布。
- **触发方式：人工审批后发布。** 拟用 `workflow_dispatch` + 受保护的 GitHub Environment（例如 `release`，必需审阅人）在发布前暂停等待人工批准。当前尚未配置 release workflow/environment。
- **签名：视情况而定。** 默认可用未签名制品做内部验证；对外分发时，按目标平台要求补代码签名 / macOS notarization。当前没有签名证书或密钥，也没有强制签名门禁。
- 每次发布应生成 SHA-256 校验文件，并记录提交号、版本号、制品清单；具体版本号策略/保留期仍待确认。

## 3. OS 支持边界与注意事项

- 截至 2026-12-27，.NET 10 官方支持表把 Windows 10 列为 **LTSC/Enterprise** 版本（21H2、1809、1607）；用户指定 Windows 10 21H2 为最低 build。若现场包含普通 Windows 10 21H2/22H2 Home/Pro，需要明确接受该 OS 不在 .NET 10 支持表中的风险，或调整运行时。
- .NET Framework 4.8 可在 **Windows 7 SP1** 及以上使用；Windows 7 早已停止主流支持，车间部署需接受安全/patch 风险并安装 .NET Framework 4.8。
- Avalonia 主目标是 macOS ARM；Linux/Windows 是新增目标。Linux 桌面环境/发行版、Windows 10 最低 build、macOS 最低版本、ARM64 Linux/Windows 是否需要，仍待确认。
- 以上 OS 版本是发布要求，不代表已经完成现场兼容性认证。

## 4. 拟议的 CD 构建/发布方式

### Avalonia — macOS ARM 主目标 + Linux + Windows

- 在 GitHub runner 上按 RID 分别 `dotnet publish -c Release -r osx-arm64`、`linux-x64`、`win-x64`（Linux/Windows 默认架构未由用户明确，先以 x64 为提案）；
- macOS ARM 需在实际 arm64 runner 上打包验证；生成 `.app` / 压缩包；Linux/Windows 生成各自可运行的目录/压缩包；
- 对外分发前决定是否做 Apple 签名/notarization 与 Windows 代码签名；未签名包仅限内部验证。

### Windows 10 21H2+ — WPF .NET 10

- 在 Windows runner 用 `dotnet publish -c Release -r win-x64`；
- 项目创建时设置目标框架 `net10.0-windows10.0.19044.0`（或等效最低 OS build 19044 的配置）与 `<SupportedOSPlatformVersion>`；
- 发布 zip/安装包；真实交互测试仍需 Windows 21H2 以上环境。

### Windows 7 SP1+ — WPF .NET Framework 4.8

- 在 Windows runner 构建 `net48` x64，输出 zip/安装包；
- 目标机器需安装 .NET Framework 4.8（可作为安装器前置条件）；
- 当前单机验证项目已使用 `net48` 与 x64；尚需 Windows 7 SP1 实机验证。

### Windows 宿主 — Blazor Web

- 不再以 Linux/Docker Linux 为发布目标；运行在 Windows 宿主或 Windows 容器。
- Windows 原生发布：`dotnet publish -c Release -r win-x64`，可通过 Windows 宿主（IIS/Windows Service/Kestrel 等最终方式待定）运行；
- 若使用 Docker，则需使用 Windows Server 基础镜像的 Windows 容器；不能沿用 Linux 基础镜像；
- 需明确镜像/宿主的 OS 版本、端口、HTTPS 终止、运行账户、数据目录、健康检查。当前尚无 Blazor 应用项目或实际部署配置。

## 5. 仍待确认 / 尚未落地

1. **应用项目尚缺**：Avalonia、.NET 10 WPF、Blazor Web 项目还未创建；目前只有共享库和 net48 WPF 单机验证项目。CD 不能为不存在的项目伪造发布结果。
2. Avalonia 的 Linux/Windows 目标架构是否确认 x64；macOS 是否只接受 arm64、最低 macOS 版本。
3. Blazor 在 Windows 上采用 Windows Service、IIS、Kestrel 独立宿主还是 Windows 容器；Windows Server 版本？
4. 安装包格式（zip 还是 MSI/EXE/安装器）、版本号规则、Release 保留期/回滚策略。
5. 签名何时启用、由谁提供证书/密钥（目前未提供；未签名仅内部验证）。
6. 是否把 GitHub `release` Environment 的 required reviewer 设为仓库所有者或指定 GitHub 团队。

在这些确定前，不创建实际部署/发布 workflow、不向 GitHub Releases 上传制品，也不虚构 credentials。
