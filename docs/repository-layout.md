# 仓库目录布局与离线维护

- 状态：当前实际布局（2026-12-27）
- 相关文档：[README](../README.md) · [依赖与离线基线](dependencies.md) · [单机 net48 WPF 复用边界](single-machine-portability.md)

## 1. 当前物理目录

项目文件已经使用**物理文件夹**按项目分开放置；`AppFoundation.slnx` 里的 `/src/`、`/tests/` 也对应真实目录，不是只存在于解决方案的虚拟分组。

```text
AppFoundation/
├─ AppFoundation.slnx              # 解决方案
├─ AppFoundation.macOS.slnf       # 不含 WPF 的 macOS 构建筛选
├─ .github/workflows/ci.yml        # GitHub Actions CI
├─ Directory.Build.props           # 公共 MSBuild 设置
├─ Directory.Packages.props        # 集中 NuGet 版本
├─ global.json                     # .NET SDK 与 MSBuild SDK 版本
├─ README.md / AGENTS.md
├─ docs/                           # 架构、依赖、设计、决策文档
├─ src/
│  ├─ AppFoundation.Business/
│  ├─ AppFoundation.Drivers.SystemInfo/
│  ├─ AppFoundation.Hosting/
│  ├─ AppFoundation.Presentation/
│  │  ├─ Localization/
│  │  ├─ Resources/
│  │  └─ SingleMachineValidation/
│  ├─ AppFoundation.UI.Wpf.Controls/
│  └─ AppFoundation.UI.Wpf.Standalone/
│     ├─ Resources/
│     └─ Themes/
└─ tests/
   └─ AppFoundation.Presentation.Tests/
```

- 一个项目一个目录，目录名与 `.csproj`/程序集名一致。
- 每个项目内部按功能/技术职责再分子目录（如 `Localization`、`Resources`、`SingleMachineValidation`）。
- UI 的 `Theme`、`Resources` 各自留在 UI 启动项目；控件类库自身是独立目录/项目。
- `src/` 和 `tests/` 分开；测试不放进生产项目。
- 代码与项目文件只使用仓库内相对路径，没有外部绝对路径依赖。

## 2. 生成物与离线包

以下目录是生成物或本机/离线交付目录，被 `.gitignore` 忽略，不是源码：

```text
bin/  obj/  TestResults/  artifacts/  offline-packages/
```

离线交付时不能只复制 `src/`：`Directory.Build.props`、`Directory.Packages.props`、`global.json` 和 `AppFoundation.slnx` 也在仓库根目录，必须连同整个仓库一起复制/归档。

## 3. 离线维护现状与步骤

**现状（尚未完成离线可用交付）**：

- GitHub Actions 已在 macOS/Windows 还原并构建通过；7 个项目的 `packages.lock.json` 已生成、已提交并由 CI 锁定模式验证；
- 当前 Mac 本机仍没有 .NET SDK，因此没有本地 `obj/` 还原产物；
- `.gitignore` 已预留 `offline-packages/`，但目录尚未填充 `.nupkg`；
- .NET 10 SDK、.NET Framework 4.8 目标包/Developer Pack 是工具链安装项，不是 NuGet 包，也不会自动存在于仓库中。

推荐的离线交付流程（D7 推荐方案 B，尚待你最终确认）：

1. 可在可联网的 Windows 构建机安装 .NET 10 SDK、.NET Framework 4.8 目标包后运行 `dotnet restore AppFoundation.slnx`。（锁文件生成已完成——见 GitHub Actions 首次运行。）
2. 把还原所需的 `.nupkg`、许可文件和 SHA-256 清单归档到仓库同级的 `offline-packages/nuget/`；该目录不提交 Git。
3. 准备 `.NET 10 SDK`、`.NET Framework 4.8 Developer Pack` 与必要的 Windows 安装介质，随离线包一起送入车间。
4. 将整个仓库（含根目录配置文件）+ 离线包归档复制到离线工位；配置只指向本地源的 `NuGet.config`，用锁定模式还原、构建、测试。
5. 在干净目录做一次全离线还原验收；WPF 的交互式运行仍需 Windows 验证。

详细包依赖见[依赖与离线基线](dependencies.md)；当前 CI 已在托管 runner 验证，但离线交付方式 D7 仍待选择。**在完成上述归档前，不能把“复制仓库”当作可离线构建。**
