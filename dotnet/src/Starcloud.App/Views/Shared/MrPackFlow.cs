// 整合包安装后的联动：缺失的原版 + 加载器（fabric-loader / forge / neoforge）
//
// 这些版本是「依赖」而非用户要玩的版本：本次新装的统一打上依赖标记，
// 版本列表里就不会再为一次导入凭空多出两三个条目（见 VersionVisibility）。

using Starcloud.App.Localization;
using Starcloud.App.Services;
using Starcloud.Core.Services;

namespace Starcloud.App.Views.Shared;

internal static class MrPackFlow
{
    /// <summary>
    /// 按整合包依赖装原版与加载器。
    /// <para>返回 (中文摘要, **实际装出的加载器版本目录名**)。第二个值很关键：
    /// 旧版 Forge 安装器装出的目录叫 &lt;mc&gt;-Forge&lt;build&gt;-&lt;mc&gt;（如
    /// <c>1.7.10-Forge10.13.4.1614-1.7.10</c>），不是拼出来的 &lt;mc&gt;-forge-&lt;build&gt; ——
    /// 实例骨架的 inheritsFrom 必须指向真实目录，否则启动报「版本不存在」（issue #11）。</para>
    /// <para><paramref name="ct"/> 贯穿原版/加载器安装全程：调度中心取消任务时在这里退出。</para>
    /// </summary>
    public static async Task<(string Summary, string? LoaderVersionId)> EnsureGameAndLoaderAsync(
        MrPackInstallResult result, AppServices s, IProgress<BatchProgress>? progress,
        CancellationToken ct = default)
    {
        var game = result.GameVersion;
        var parts = new List<string>();
        string? installedLoaderId = null;
        var dotMc = s.Settings.DotMinecraft;
        // 联动安装是导入全程最耗时也最容易失败的一段（Forge 安装器要下载 jar + 跑安装流程），
        // 每一步「要不要装、装什么、从哪装、结果如何」都必须留痕，否则用户报
        // 「装了但启动不了 / 列表里没有」时无从下手（2026-11-06 幸运方块赛道排障教训）。
        LauncherLog.Write("modpack",
            $"联动安装开始：mc={game}，依赖 [{string.Join("，", result.Dependencies.Select(kv => $"{kv.Key}={kv.Value}"))}]");
        if (!string.IsNullOrEmpty(game))
        {
            if (!s.Installer.IsInstalled(dotMc, game))
            {
                var entry = (await s.Manifest.GetManifestAsync(false)).Versions
                    .FirstOrDefault(v => v.Id == game);
                if (entry is not null)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    LauncherLog.Write("modpack", $"原版 {game} 未安装，开始安装（清单 URL {entry.Url}）");
                    await s.Installer.InstallVanillaAsync(game, entry.Url, s.Settings, progress, ct);
                    sw.Stop();
                    LauncherLog.Write("modpack", $"原版 {game} 安装完成，{sw.Elapsed.TotalSeconds:F1}s");
                }
                else
                {
                    // 清单里找不到依赖的原版：不拦，但必须留痕 —— 后续启动会报「版本不存在」
                    LauncherLog.Write("modpack",
                        $"官方清单里没有 {game}：跳过原版安装，启动该整合包会因缺父版本失败");
                }
                // 本次为整合包新装的原版：标记为依赖，列表里不单独占一条
                VersionVisibility.MarkDependency(dotMc, game);
            }
            else
            {
                LauncherLog.Debug("modpack", $"原版 {game} 已安装，跳过");
            }
            parts.Add($"Minecraft {game}");

            var javaMajor = 8;
            try
            {
                var v = await s.Installer.LoadVersionAsync(dotMc, game);
                javaMajor = JavaRequirement.Resolve(game, v.JavaVersion);
                LauncherLog.Debug("modpack",
                    $"Java 需求解析：{game} 声明 javaVersion={v.JavaVersion?.Component ?? "无"}"
                    + $"（major={v.JavaVersion?.MajorVersion.ToString() ?? "未提供"}）"
                    + $" → 按 Java {javaMajor} 安装加载器");
            }
            catch (Exception ex)
            {
                // 读取失败按 Java 8 兜底，安装器会自动补齐运行时；失败原因留痕
                LauncherLog.Debug("modpack",
                    $"Java 需求解析失败（按 Java 8 兜底）：{ex.GetType().Name}: {ex.Message}");
            }
            LauncherLog.Debug("modpack", $"加载器安装按 Java {javaMajor} 走");

            if (result.Dependencies.TryGetValue("fabric-loader", out var fab))
            {
                var id = $"fabric-loader-{fab}-{game}";
                var existed = s.Installer.IsInstalled(dotMc, id);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                LauncherLog.Write("modpack",
                    existed ? $"Fabric {fab} 已安装，跳过" : $"开始安装 Fabric {fab}（目标版本 {id}）");
                await s.Installer.InstallFabricAsync(game, fab, s.Settings, progress, ct);
                if (!existed) VersionVisibility.MarkDependency(dotMc, id);
                if (!existed) LauncherLog.Write("modpack", $"Fabric {fab} 安装完成，{sw.Elapsed.TotalSeconds:F1}s");
                parts.Add($"Fabric {fab}");
            }
            if (result.Dependencies.TryGetValue("quilt-loader", out var quilt))
            {
                var id = $"quilt-loader-{quilt}-{game}";
                var existed = s.Installer.IsInstalled(dotMc, id);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                LauncherLog.Write("modpack",
                    existed ? $"Quilt {quilt} 已安装，跳过" : $"开始安装 Quilt {quilt}（目标版本 {id}）");
                await s.Installer.InstallQuiltAsync(game, quilt, s.Settings, progress, ct);
                if (!existed) VersionVisibility.MarkDependency(dotMc, id);
                if (!existed) LauncherLog.Write("modpack", $"Quilt {quilt} 安装完成，{sw.Elapsed.TotalSeconds:F1}s");
                parts.Add($"Quilt {quilt}");
            }
            if (result.Dependencies.TryGetValue("forge", out var forge))
            {
                var id = $"{game}-forge-{forge}";
                var existed = s.Installer.IsInstalled(dotMc, id);
                var url = ForgeInstallerService.ForgeInstallerUrl(game, forge);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                LauncherLog.Write("modpack",
                    existed ? $"Forge {forge} 已安装，跳过" : $"开始安装 Forge {forge}（安装器 {url}，Java {javaMajor}）");
                // 安装出的真实目录名以返回值为准：旧版安装器是 <mc>-Forge<build>-<mc>（issue #11），
                // 预测的 id 只在推断失败时兜底
                var installed = await s.Forge.InstallViaInstallerAsync(url, game, javaMajor, s.Settings, progress, ct);
                if (!existed) VersionVisibility.MarkDependency(dotMc, installed ?? id);
                if (!existed) LauncherLog.Write("modpack",
                    $"Forge {forge} 安装完成，{sw.Elapsed.TotalSeconds:F1}s（版本 {installed ?? id}）");
                installedLoaderId ??= installed;
                parts.Add($"Forge {forge}");
            }
            if (result.Dependencies.TryGetValue("neoforge", out var neo))
            {
                var id = $"neoforge-{neo}";
                var existed = s.Installer.IsInstalled(dotMc, id);
                var url = ForgeInstallerService.NeoForgeInstallerUrl(game, neo);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                LauncherLog.Write("modpack",
                    existed ? $"NeoForge {neo} 已安装，跳过" : $"开始安装 NeoForge {neo}（安装器 {url}，Java {javaMajor}）");
                var installed = await s.Forge.InstallViaInstallerAsync(url, game, javaMajor, s.Settings, progress, ct);
                if (!existed) VersionVisibility.MarkDependency(dotMc, installed ?? id);
                if (!existed) LauncherLog.Write("modpack",
                    $"NeoForge {neo} 安装完成，{sw.Elapsed.TotalSeconds:F1}s（版本 {installed ?? id}）");
                installedLoaderId ??= installed;
                parts.Add($"NeoForge {neo}");
            }
        }
        else
        {
            // 包没声明 MC 版本：骨架会用预览嗅探的版本兜底，这里把事实记下来
            LauncherLog.Write("modpack",
                "包依赖里没有 minecraft 版本：跳过原版/加载器联动，实例骨架将使用预览嗅探的版本");
        }

        var summary = parts.Count > 0
            ? Loc.T("已联动安装 ") + string.Join(" + ", parts)
            : Loc.T("共下载 {0} 个文件", result.DownloadedFiles);
        LauncherLog.Write("modpack", $"联动安装结束：{summary.Replace('\n', ' ')}");
        return (summary, installedLoaderId);
    }
}
