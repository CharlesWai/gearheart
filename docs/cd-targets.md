# CD 目标平台与发布矩阵（目标/发布策略已确认，CD 尚未落地）

- 状态：**Targets and release policy accepted from user; release workflow pending (applications not all created)**
- 日期：2026-12-27
- 相关文档：[CI/CD 基线](ci-cd.md) · [单机 net48 WPF 边界](single-machine-portability.md) · [基础架构确认基线](architecture-baseline.md)

## 1. 已确认的目标平台

| 项目 | 目标平台 | 目标框架/运行时 | 发布形态/备注 |
|---|---|---|---|
| Avalonia UI | **macOS ARM 为主；Linux 和 Windows 的 x64 + ARM64** | .NET 10；macOS `osx-arm64`；Linux/Windows 同时支持 `x64` 与 `arm64` | 同一个 Avalonia 应用发布多个平台；macOS 主目标仍为 Apple Silicon。 |
| WPF（.NET 10） | **Windows 10 21H2（build 19044）及以上，x64** | .NET 10，Windows Desktop；目标 TFM 为 `net10.0-windows10.0.19044.0` | 自包含发布；最低 OS build 在项目创建时设置。 |
| WPF（.NET Framework 4.8） | **Windows 7 SP1 及以上，x64** | .NET Framework 4.8 | 目标机器须安装 .NET Framework 4.8；Windows 7 需 SP1 与系统更新。如要 32 位另出 x86。 |
| Blazor Web App | **Windows 宿主 + Windows 容器；Linux 容器 + Linux 原生** | .NET 10 / ASP.NET Core Runtime | 四种模式均列入目标；具体优先组合与 Windows 宿主形态（IIS/Service/Kestrel）待定；Linux/Windows 默认 x64，未要求 Linux ARM64。 |

**Windows 交付要求：**需要 **EXE 安装包**，并且同时提供 **ZIP**。至少覆盖 WPF .NET 10、WPF .NET 4.8 和 Avalonia Windows 桌面发布；Blazor Web 的 Windows 制品是否也用 EXE 安装包待确认。

## 2. 发布与审批

- **发布位置：GitHub Releases。** 桌面制品/Blazor 制品作为 release assets；不默认启用 GHCR 或其他 registry。容器镜像如也要仅经 Releases 交付，需要另定镜像归档 (`docker save`) 形式。
- **触发方式：人工审批后发布。** 计划用 `workflow_dispatch` + 受保护的 GitHub Environment（例如 `release`，必需审阅人）在发布前暂停等待人工批准。当前尚未配置 release workflow/environment。
- **签名：视情况而定。** 默认可用未签名制品做内部验证；对外分发时，按目标平台要求补代码签名 / macOS notarization。当前没有签名证书或密钥，也没有强制签名门禁。
- 每次发布应生成 SHA-256 校验文件，并记录提交号、版本号、制品清单；Release 保留期与回滚策略仍待定。

## 3. OS 支持边界与注意事项

- 截至 2026-12-27，.NET 10 官方支持表把 Windows 10 列为 **LTSC/Enterprise** 版本（21H2、1809、1607）；用户指定 Windows 10 21H2 为最低 build。若现场包含普通 Windows 10 Home/Pro，需要明确接受该 OS 不在 .NET 10 支持表中的风险，或调整运行时。
- .NET Framework 4.8 可在 **Windows 7 SP1** 及以上使用；Windows 7 已停止主流支持，车间部署需接受安全/补丁风险并安装 .NET Framework 4.8。
- Avalonia 主目标是 macOS ARM；Linux/Windows 已确认 x64 + ARM64。Linux 桌面环境/发行版、macOS 最低版本仍待确认。
- 以上是发布要求，不代表已经完成现场兼容性认证。

## 4. 拟议的 CD 构建/发布方式

### Avalonia — macOS ARM 主目标 + Linux/Windows x64 & ARM64

- 按 RID 分别发布：`osx-arm64`（主目标）、`linux-x64`、`linux-arm64`、`win-x64`、`win-arm64`。
- Windows 制品交付 **EXE 安装包 + ZIP**；macOS 建议 `.app`/压缩包（发布形态待确认）；Linux 建议 tar.gz（待确认）。
- macOS 需在 arm64 runner 验证；Linux/Windows 多架构制品需要对应的 runner 或交叉发布流程。
- 对外分发前再决定 Apple 签名/notarization 与 Windows 代码签名；未签名包仅限内部验证。

### Windows 10 21H2+ — WPF .NET 10

- Windows runner 用 `dotnet publish -c Release -r win-x64`；项目 TFM 为 `net10.0-windows10.0.19044.0`（或等效最低 OS build 19044 的配置）。
- 产出 **EXE 安装包 + ZIP**；真实交互测试仍需 Windows 21H2 以上环境。

### Windows 7 SP1+ — WPF .NET Framework 4.8

- Windows runner 构建 `net48` x64，产出 **EXE 安装包 + ZIP**；
- 目标机器需安装 .NET Framework 4.8（可作为安装器前置条件）；
- 当前单机验证项目已使用 `net48` 与 x64；尚需 Windows 7 SP1 实机验证。

### Blazor Web — Windows / Linux 宿主与容器

- Windows 宿主：`dotnet publish -c Release -r win-x64`，采用 IIS、Windows Service 或 Kestrel 独立宿主（最终形式待定），并打 ZIP/安装包。
- Windows 容器：使用 Windows Server 基础镜像（不能沿用 Linux 基础镜像）。
- Linux 原生：`dotnet publish -c Release -r linux-x64`（目标发行版/RID 待定），产出压缩包。
- Linux 容器：使用 .NET 10 ASP.NET Core Linux 基础镜像；容器 registry/GitHub Releases 交付形式待定。
- 需明确基础镜像 tag、运行用户、端口、HTTPS 终止位置、健康检查与数据目录；当前尚无 Blazor 应用项目或实际部署配置。

**安装包技术未定**：EXE 安装器可考虑 Inno Setup（尚未引入工具/动作，需确认）；不能用未确认的第三方打包方案直接上线。ZIP 是必需的简单回退制品。

## 5. 版本号规则

用户已给出原则：**不新增模块的变更属于小改动，递增版本号。**

建议采用语义化版本 `vMAJOR.MINOR.PATCH`，并按以下映射落地（待确认）：

- **PATCH ++**：不新增模块的小改动（修复、内部调整、小功能）；
- **MINOR ++**：新增模块；
- **MAJOR ++**：破坏兼容性/架构级变更。

发布 tag 与制品版本使用同一个 `vMAJOR.MINOR.PATCH`；每次发布只在人工审批通过后创建/发布。初始版本号与是否采用上述精确映射仍待确认。

## 6. 仍待确认 / 尚未落地

1. **应用项目尚缺**：Avalonia、.NET 10 WPF、Blazor Web 项目还未创建；目前只有共享库和 net48 WPF 单机验证项目。CD 不能为不存在的项目伪造发布结果。
2. Blazor 的 Windows 宿主形式（IIS/Windows Service/Kestrel）与四种模式的优先发布组合；Windows 容器镜像的构建/运行 runner 支持需验证。
3. EXE 安装器采用哪种技术（Inno Setup/WiX/自研）；Linux/macOS 发布格式（tar.gz/dmg/app）是否确认。
4. 初始版本号与 PATCH/MINOR/MAJOR 的精确对应；Release 保留期/回滚策略。
5. 签名何时启用、由谁提供证书/密钥（目前未提供；未签名仅内部验证）。
6. 把 GitHub `release` Environment 的 required reviewer 设为仓库所有者或指定 GitHub 团队。
7. 容器镜像只走 GitHub Releases 时的镜像归档形式；是否另要 GHCR。

在这些确定前，不创建实际发布 workflow、不向 GitHub Releases 上传制品，也不虚构 credentials。
