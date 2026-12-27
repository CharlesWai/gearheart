# CD 目标平台与发布矩阵（目标已确认，CD 尚未落地）

- 状态：**Platform targets accepted from user; release/packaging workflow pending**
- 日期：2026-12-27
- 相关文档：[CI/CD 基线](ci-cd.md) · [单机 net48 WPF 边界](single-machine-portability.md) · [基础架构确认基线](architecture-baseline.md)

## 1. 用户确认的目标平台

| 项目 | 用户指定的目标平台 | 目标框架/运行时（拟定） | 发布形态/备注 |
|---|---|---|---|
| Avalonia UI | **macOS ARM** | .NET 10，`osx-arm64` | Apple Silicon 专用；不含 Intel mac。建议发布 macOS `.app` / 压缩包。 |
| WPF（.NET 10） | **Windows 10 及以上** | .NET 10，Windows Desktop Runtime | 建议 x64、self-contained publish；具体最低 build/Windows 10 版本需按下方说明确认。 |
| WPF（.NET Framework 4.8） | **Windows 7 及以上** | .NET Framework 4.8，当前单机验证项目为 x64 | 需先安装 .NET Framework 4.8；Windows 7 必须是 SP1 且有相应系统更新。若需 32 位 Windows，需单独出 x86 构建。 |
| Blazor Web App | **Docker / Linux / Windows** | .NET 10 / ASP.NET Core Runtime | 建议至少提供 Linux 容器镜像（`linux-x64`）、Linux 原生发布、Windows 原生发布；是否还需要 Windows 容器（Windows Server/Nano Server）另行确认。 |

以上是部署目标；具体应用项目尚未全部创建（目前只有 net48 单机 WPF 验证项目与共享库），因此还不能为四个目标完成真实发布和部署验证。

## 2. 需要特别核对的 OS 支持边界

- 截至 2026-12-27，微软的 .NET 10 支持表列出的 Windows 10 版本限于 **LTSC/Enterprise（21H2、1809、1607）**，并说明普通 Windows 10 consumer 版本支持受 Windows 生命周期限制。用户的目标“Windows 10 及以上”需要进一步确认：现场是否是 **Windows 10 LTSC/Enterprise**，还是包含普通 Windows 10 22H2 等版本？若是后者，需要确认 .NET 10 在该现场 OS 上是否仍有可接受的支持状态，或调整平台选择。
- .NET Framework 4.8 可在 **Windows 7 SP1** 及以上使用，但 Windows 7 本身早已停止主流支持；车间部署需接受这一平台的安全风险和系统补丁要求，并安装 .NET Framework 4.8。
- macOS 目标仅为 **ARM**；若需要 Intel mac、macOS 最低版本或通用二进制，另行确认。
- 以上 OS 版本是发布要求，不代表已经完成现场兼容性认证。

## 3. 拟议的 CD 构建/发布方式

CD 应构建并交付实际制品，不能只“构建源码”。待相应项目和发布目标确认后，建议：

### macOS ARM — Avalonia

- 在 `macos-latest`（当前 CI runner 为 arm64）用 `dotnet publish -c Release -r osx-arm64`；
- 生成 `.app` 与压缩包，写入 SHA-256 校验；
- 对外分发前需要 Apple Developer ID 签名与 notarization；证书/密钥尚未提供，未签名包只适合内部验证。

### Windows 10+ — WPF .NET 10

- 在 Windows runner 用 `dotnet publish -c Release -r win-x64`；
- 明确最低 Windows OS 版本与 `<SupportedOSPlatformVersion>`，生成 zip/安装包；
- 发布前检查 Windows 10 版本支持边界（见第 2 节）；真实调试仍需 Windows 交互式环境。

### Windows 7+ — WPF .NET Framework 4.8

- 在 Windows runner 构建 `net48` x64，输出 zip/安装包；
- 目标机器需安装 .NET Framework 4.8（可为安装器前置条件）；
- 该应用不受 .NET 10 运行时支持表约束，但 Windows 7 的安全更新风险必须记录；
- 当前单机验证项目已使用 `net48` 与 x64，尚需验证 Windows 7 SP1 实机运行。

### Blazor Web — Docker / Linux / Windows

- Linux 容器：用 .NET 10 ASP.NET Core 基础镜像构建并推送（候选：GHCR）；目标架构待定（建议 linux/amd64，是否需要 arm64 另定）。
- Linux 原生发布：`dotnet publish -c Release -r linux-x64`（或目标发行版所需 RID）。
- Windows 原生发布：`dotnet publish -c Release -r win-x64`；是否同时发布 Windows Server 容器需另行确认。
- 镜像需要明确基础镜像 tag、运行用户、端口、HTTPS 终止位置、健康检查和环境变量；这些尚未确定。

## 4. 发布流程待确认

1. **发布位置**：GitHub Releases（桌面制品）/ GitHub Container Registry（Blazor 镜像）是建议的起点；是否还要发布到客户内网服务器或客户 MES/HIVE 环境？
2. **触发方式**：Git tag（如 `v1.2.3`）自动发布，还是需要人工审批；首发版本号是什么？
3. **安装包/签名**：是否需要 MSI/EXE 安装器、代码签名、macOS notarization？当前没有证书/密钥。
4. **Blazor 运行模式**：只做 Linux 容器、Linux 原生、Windows 原生，还是三者都要？Docker 目标是 Linux 容器还是 Windows 容器？
5. **WPF .NET 10 的 CPU 架构与最低 Windows 10 build**：默认假设 x64；是否要 ARM64?
6. **制品保留/回滚**：Release 保留期限、回滚方式、版本号规则。

在这些确定前，不创建实际部署 workflow、不向服务器/商店/容器仓库发布，也不虚构生产 credentials。
