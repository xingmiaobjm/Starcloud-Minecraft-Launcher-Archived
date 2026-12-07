# Starcloud Minecraft Launcher（已归档）

> **本仓库已归档，不再接受功能更新、问题修复或 PR。**
>
> 新的跨平台实现与后续开发已迁移至：
> **[xingmiaobjm/Starcloud-Minecraft-Launcher](https://github.com/xingmiaobjm/Starcloud-Minecraft-Launcher)**
>
> 本仓库保留为历史快照，供查阅与追溯旧版实现。

## 这是什么

Starcloud Minecraft Launcher（SCML）是星云创新（Nebula Innovation）主导开发的 Minecraft Java 版启动器。

本仓库是它的 **Windows 旧实现**：最后一代主实现采用 **C# / .NET 8 + WinUI 3**——亚克力窗口、
`NavigationView` 侧栏、Fluent 控件体系，视觉风格与 Windows 11 系统应用一致。
仓库内同时保留了更早的历史路线：

- `dotnet/`：.NET + WinUI 3 主实现（归档前的活跃代码）
- `flutter/`：Flutter + fluent_ui 跨平台试验
- `legacy/`：Rust + Tauri + Preact 实现，以及 Uno 跨平台 POC（均已归档，仅作参考）

归档时的版本线为 **0.4.0-beta.1**（2026-11-06，`fc8e9d2`）。

## 归档理由

新版启动器把架构收敛为「**一个内核、万物皆插件**」：桌面、Bridge、安卓共用同一套
插件内核，启动后端与渲染器都通过契约替换；界面改用 **Avalonia + Stellaria** 实现跨平台。
WinUI 3 只能运行在 Windows，且与桌面壳耦合较深，因此旧实现整体封存，不再继续演进。

旧版沉淀下来的功能语义——版本管理、加载器安装、整合包、内容下载、账户、运行状态、
Nova、插件系统等——会在新仓库中按新架构逐步承接。

## 历史功能（归档版本）

- **版本管理**：Mojang 官方清单本地缓存；原版一键安装（客户端 jar / 库 / 资源 / natives，全程 SHA1 校验）
- **ModLoader**：Fabric / Quilt（profile 合并、`inheritsFrom` 继承链）、Forge / NeoForge（官方安装器）
- **版本隔离**：默认隔离 mods / 存档 / 配置 / 资源包 / 光影 5 类内容，可按版本单独覆盖
- **内容管理**：版本详情页按 Mod / 资源包 / 光影 / 存档浏览，拖入即安装；停用只改名不删文件；Mod 支持检查更新与冲突扫描
- **整合包**：导入 Modrinth `.mrpack`、CurseForge `manifest.json`、MultiMC / Prism 实例包，也可反向导出
- **资源下载**：Modrinth / CurseForge 双源搜索、依赖提示、中文译文与图标缓存；CurseForge 接口分层回退（官方 API → MCIM → curse.tools），构建期注入的 Key 不入库
- **账户**：微软设备码登录（OAuth 2.0 device code → XBL → XSTS → Minecraft），以及 authlib-injector / Yggdrasil 第三方登录；令牌只存内存
- **启动与运行状态**：新旧参数格式兼容、G1GC 优化、Java 自动补齐、防双开；CPU / 内存 / GPU 实时曲线与日志尾吸底
- **联机与跨设备**：Terracotta 等联机方案；同一 Starcloud ID 的设备局域网互发现，存档 / 版本配置推送与网内 P2P 下载（SHA1 校验失败回退公网）
- **存档**：世界备份 / 恢复 / 清理，跨版本运行态提示
- **SC 实验室**：投影工坊（litematic / nbt / schematic 解析、3D 预览、空间模式）、投影社区、彩色文字生成器、指令助手
- **Nova 助手**：顶栏入口 + 游戏内浮窗，多套第三方 LLM，可生成并执行启动配置计划
- **插件系统**：`.mclplug`（`manifest.json` + Jint JS 沙箱 / Python 子进程），权限白名单，支持启动参数、插件面板与声明式 UI 草案
- **Java 管理**：检测 PATH / JAVA_HOME，一键下载 Adoptium Temurin JDK 8 / 21
- **外观与界面**：主题跟随系统、自绘标题栏、可调毛玻璃；四档全局动效；调度中心聚合长任务

## 构建（仅作历史参考）

> 归档后不再保证以下命令在当前 SDK / 依赖版本下仍可运行。

前置：Windows 10 1809+（build 17763）/ Windows 11 x64，.NET SDK 8.0+。

```powershell
# 在仓库根目录执行（解决方案为 .slnx 格式）
dotnet build dotnet/Starcloud.slnx
dotnet run --project dotnet/src/Starcloud.App
dotnet test dotnet/Starcloud.slnx

# 官方分发版：把共用的 CurseForge API Key 编进内核（密钥不入库，见 secrets/README.md）
dotnet build dotnet/Starcloud.slnx -c Release -p:CurseForgeApiKey=<key>
```

> **XAML 全量编译需要 MSVC 工具链**：`obj/` 被清掉后重新编译时，Windows App SDK 的
> XAML 编译器会去 `<VS 安装根>\VC\Tools\MSVC` 找 `vcmeta.dll`；若该 VS 没装 C++ 组件
> （报 `GetLatestMSVCVersion 任务意外失败`），显式指定一个装了 C++ 工具的目录即可：
> `dotnet build dotnet/src/Starcloud.App -p:VCToolsInstallDir="C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207\"`

## 目录结构（摘要）

```
├── dotnet/                  # Windows 主实现（归档前活跃）
│   ├── Starcloud.slnx
│   ├── src/Starcloud.Core/  # 核心库：模型 / 插件宿主 / 下载、安装、启动、账户、Nova 等服务
│   ├── src/Starcloud.App/   # WinUI 3 应用：壳、页面、对话框、浮窗
│   └── tests/               # Core 单元与集成测试
├── flutter/                 # Flutter 跨平台试验（内核 / Fluent 壳）
├── legacy/                  # Rust + Tauri + Preact 实现；Uno POC（已归档）
├── docs/                    # 架构 / API / 用户手册 / 插件规范
├── tools/                   # 打包与本地化脚本
└── examples/plugins/        # .mclplug 插件示例
```

## 相关仓库

- **新仓库（继续开发）**：<https://github.com/xingmiaobjm/Starcloud-Minecraft-Launcher>
- 安卓端在独立仓库开发，不属于本仓库的归档范围

## 许可证

本项目采用 [MIT 许可证](LICENSE)，并附带署名条款：使用、复制、修改本项目源码或在
其基础上实质衍生的产品与项目，需在面向用户的位置（产品关于页 / 设置页，或文档与
README）注明灵感或模块来源为「星云创新 (Nebula Innovation)」，并写明项目名称
「Starcloud Minecraft Launcher」。完整条款见 [LICENSE](LICENSE)。

---

Minecraft 是 Mojang Studios / Microsoft 的商标与版权作品；本项目与 Mojang / Microsoft 无隶属关系。
