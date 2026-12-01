using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using AnoBossBridge;

// Maintainer-only, read-only helper: prints the guarded-method fingerprints and constructor shapes
// that the installed BossMod Reborn build actually has, so they can be reviewed against Contracts.json.
// It never writes Contracts.json. args[0] = BossMod Reborn version folder name (for example 7.5.8.13).
var pluginStore = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "installedPlugins");
var hooks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
var bossDir = Path.Combine(pluginStore, "BossModReborn", args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (var dir in new[] { bossDir, hooks })
        if (File.Exists(Path.Combine(dir, name.Name + ".dll"))) return AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir, name.Name + ".dll"));
    return null;
};
var boss = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(bossDir, "BossModReborn.dll"));
var results = new List<object>();

void Body(string type, string member)
{
    var t = boss.GetType(type, true)!;
    var members = ContractShape.Members(t, member);
    if (members.Length == 0) throw new Exception($"Missing member {type}.{member}");
    results.Add(new { Type = type, Name = member, Bodies = members.Cast<MethodBase>().Select(ContractShape.Fingerprint).Order().ToArray() });
}

void Shapes(string type, string member)
{
    var t = boss.GetType(type, true)!;
    var members = ContractShape.Members(t, member);
    if (members.Length == 0) throw new Exception($"Missing member {type}.{member}");
    results.Add(new { Type = type, Name = member, Shapes = members.Select(ContractShape.Shape).Order().ToArray() });
}

// The four guarded methods reported as "behavior changed" on BossMod Reborn 7.5.8.13.
Body("BossMod.BossModuleManager", "LoadModule");
Body("BossMod.Stormblood.Ultimate.UWU.UWUStates", "P4Predation");
Body("BossMod.Stormblood.Ultimate.UWU.UWUStates", "Phase5Ultima");
Body("BossMod.Stormblood.Ultimate.UWU.UWUStates", "P5Suppression");
// Constructor shapes (static constructors included) so the hand-edited Contracts.json entries can be confirmed.
Shapes("BossMod.Stormblood.Ultimate.UWU.UWU", ".ctor");
Shapes("BossMod.Stormblood.Ultimate.UCOB.UCOB", ".ctor");

Console.WriteLine($"BossMod Reborn {boss.GetName().Version} ({bossDir})");
Console.WriteLine(JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
