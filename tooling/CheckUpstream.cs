using System.Runtime.Loader;
using AnoBossBridge;

// Read-only upstream check: loads a BossMod Reborn and an AnoMech build from folders and runs
// SimBridge's own compatibility check (the reviewed contracts embedded in this tool) against them.
// It never changes Contracts.json; a reported issue still needs a human review of the upstream diff.
// Usage: CheckUpstream <BossMod folder> <AnoMech folder> <Dalamud folder> [report.md]
if (args.Length < 3)
{
    Console.Error.WriteLine("Usage: CheckUpstream <BossMod folder> <AnoMech folder> <Dalamud folder> [report.md]");
    return 2;
}
var (bossDir, anoDir, dalamudDir) = (Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
var context = new AssemblyLoadContext("SimBridge upstream check", true);
context.Resolving += (_, name) =>
{
    foreach (var dir in new[] { bossDir, anoDir, dalamudDir })
    {
        var path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) return context.LoadFromAssemblyPath(path);
    }
    return null;
};
var boss = context.LoadFromAssemblyPath(Path.Combine(bossDir, "BossModReborn.dll"));
var ano = context.LoadFromAssemblyPath(Path.Combine(anoDir, "AnoMech.dll"));
var result = new Compatibility(boss, ano);

static string Short(string group) => group.Split('.').Last().Replace("Scenario", "");
var failing = result.Issues.Where(g => g.Value.Length > 0).ToArray();
var report = new List<string>
{
    $"BossMod Reborn {boss.GetName().Version}, AnoMech {ano.GetName().Version}: " +
        (failing.Length == 0 ? $"all {result.Issues.Count} compatibility groups pass." : $"{failing.Length} of {result.Issues.Count} compatibility groups report issues."),
    "",
    "| Group | Result |",
    "| --- | --- |",
};
foreach (var (group, errors) in result.Issues)
    report.Add($"| {Short(group)} | {(errors.Length == 0 ? "pass" : string.Join("<br>", errors.Select(e => e.Replace("|", "\\|").Replace("`", "&#96;"))))} |");
foreach (var line in report) Console.WriteLine(line);
if (args.Length > 3) File.WriteAllLines(args[3], report);
return failing.Length == 0 ? 0 : 1;
