using System.Reflection;
using System.Text.Json;

namespace AnoBossBridge;

internal sealed record MemberContract(string Name, string[] Shapes, string[]? Bodies);
internal sealed record TypeContract(string Dependency, string Type, MemberContract[] Members);
internal sealed record ContractProfile(Dictionary<string, TypeContract[]> Groups, bool CheckAnoLayouts = false);

internal sealed class Compatibility
{
    private static readonly Lazy<ContractProfile> Profile = new(() => JsonSerializer.Deserialize<ContractProfile>(
        typeof(Compatibility).Assembly.GetManifestResourceStream("SimBridge.Contracts.json")
            ?? throw new InvalidOperationException("Embedded compatibility profile missing"))!);
    internal static readonly string[] Scenarios = [Activation.Scenario, Activation.DarklitScenario, Activation.RelativityScenario,
        Activation.CrystallizeScenario, Activation.DiamondScenario, Activation.FulgentScenario, Activation.LightRampantScenario, Activation.ParadiseScenario, Activation.PredationScenario, Activation.SuppressionScenario, Activation.ExaflaresScenario,
        Activation.AnnihilationScenario, Activation.GaolsScenario, Activation.LimitCutScenario, Activation.WormholeScenario];
    internal Dictionary<string, string[]> Issues { get; } = [];
    internal string BossVersion { get; }
    internal string AnoVersion { get; }
    internal Guid BossBuild { get; }
    internal Guid AnoBuild { get; }
    internal Type? ExaflarePoolType { get; private set; }
    internal long CheckMilliseconds { get; }
    internal bool Allows(string group) => Issues.TryGetValue(group, out var errors) && errors.Length == 0;
    internal string Reason(string group) => string.Join("; ", Issues.GetValueOrDefault(group) ?? ["Compatibility was not checked"]);
    internal void Block(string group, string error) => Issues[group] = [error];
    internal object Snapshot() => new { BossVersion, AnoVersion, BossBuild, AnoBuild,
        Validation = "Runtime contracts and guarded methods; live testing is separate", CheckMilliseconds, Issues };

    internal Compatibility(Assembly boss, Assembly ano, ContractProfile? profile = null)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        BossVersion = boss.GetName().Version?.ToString() ?? "unknown";
        AnoVersion = ano.GetName().Version?.ToString() ?? "unknown";
        BossBuild = boss.ManifestModule.ModuleVersionId;
        AnoBuild = ano.ManifestModule.ModuleVersionId;
        profile ??= Profile.Value;
        foreach (var (group, requirements) in profile.Groups)
        {
            var errors = new List<string>();
            foreach (var contract in requirements)
            {
                try
                {
                    var assembly = contract.Dependency == "BossMod" ? boss : ano;
                    var type = assembly.GetType(contract.Type, true)!;
                    foreach (var expected in contract.Members)
                    {
                        var members = ContractShape.Members(type, expected.Name);
                        if (!members.Select(ContractShape.Shape).Order().SequenceEqual(expected.Shapes.Order()))
                            errors.Add($"{contract.Dependency}: {contract.Type}.{expected.Name} signature changed");
                        else if (expected.Bodies != null && !members.Cast<MethodBase>().Select(ContractShape.Fingerprint).Order().SequenceEqual(expected.Bodies.Order()))
                            errors.Add($"{contract.Dependency}: {contract.Type}.{expected.Name} behavior changed; review required");
                    }
                }
                catch (Exception e) { errors.Add($"{contract.Dependency}: {contract.Type}: {e.GetBaseException().Message}"); }
            }
            if (profile.CheckAnoLayouts)
            {
                try
                {
                    if (group == "SimulationLock") ValidateSessionStatus(ano);
                    if (group == Activation.ExaflaresScenario) ExaflarePoolType = ValidateExaflareHelpers(ano);
                }
                catch (Exception e) { errors.Add("AnoMech: " + e.GetBaseException().Message); }
            }
            Issues[group] = errors.ToArray();
        }
        CheckMilliseconds = timer.ElapsedMilliseconds;
    }

    private static void ValidateSessionStatus(Assembly ano)
    {
        var status = ano.GetType("AnoMech.Core.Game.SessionStatus", true)!;
        string[] shared = ["Offline", "InZone", "Running", "RunningWithMistake", "Failed", "Frozen", "CompletedWithMistake"];
        string[] names = status.GetField("CompletedFailed") == null
            ? [.. shared, "Succeeded"] : [.. shared, "CompletedFailed", "Succeeded"];
        if (!status.IsEnum || Enum.GetUnderlyingType(status) != typeof(int) || Enum.GetNames(status).Length != names.Length
            || names.Where((name, value) => !Equals(status.GetField(name)?.GetRawConstantValue(), value)).Any())
            throw new InvalidOperationException("Unknown session status layout. Review required.");
    }

    private static Type? ValidateExaflareHelpers(Assembly ano)
    {
        var scenario = ano.GetType(Activation.ExaflaresScenario, true)!;
        var enemyList = typeof(List<>).MakeGenericType(ano.GetType("AnoMech.Core.SimObjects.SimEnemy", true)!);
        var pool = ano.GetType("AnoMech.Core.SimObjects.SimHelperPool");
        var field = pool == null ? scenario.GetField("laneHelpers", ContractShape.Flags) : pool.GetField("helpers", ContractShape.Flags);
        if (field?.FieldType != enemyList || !field.IsPrivate || !field.IsInitOnly || field.IsStatic)
            throw new InvalidOperationException("Unknown Exaflares helper collection. Review required.");
        if (pool == null)
        {
            var helperId = ano.GetType("AnoMech.Scenarios.Ucob.UcobConstants+BNpcBaseId", true)!.GetField("Helper");
            if (helperId?.FieldType != typeof(uint) || !helperId.IsLiteral || !Equals(helperId.GetRawConstantValue(), Activation.ExaflareHelperOid))
                throw new InvalidOperationException("Unknown Exaflares lane helper identity.");
        }
        else if (scenario.GetField("laneHelpers", ContractShape.Flags) != null)
            throw new InvalidOperationException("Ambiguous Exaflares helper layout.");
        return pool;
    }
}
