using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace AnoBossBridge;

// .NET compiles BossMod's encounter code the first time a fight is built, which stalls the game's draw thread for a
// moment. This compiles the same methods ahead of time on a background thread. PrepareMethod never runs them, so
// BossMod's state, settings and guidance are untouched. It is optional: a type or method that cannot be prepared is
// skipped, and compatibility results never depend on it.
internal static class Warmup
{
    internal sealed record Result(int Methods, int Skipped, long Milliseconds, bool Cancelled, string? Error = null);

    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static readonly string[] Fights = ["BossMod.Dawntrail.Ultimate.FRU.FRU", Activation.TeaNamespace + "TEA",
        Activation.UwuNamespace + "UWU", Activation.UcobNamespace + "UCOB"];

    // Shared code every fight reaches: arena geometry, state machine, module loading, and the replay recorder that
    // BossMod starts by itself when a module activates (only if the player has automatic recording on).
    private static readonly string[] Shared = ["StateMachine", "ArenaBounds", "ArenaBoundsCustom", "Shape", "Polygon", "PolygonClipper",
        "MiniArena", "EnumMetadata", "BossModuleManager", "ReplayManagementWindow", "ReplayRecorder", "AutoRecording", "RecordingSession"];

    internal static Result Run(Assembly boss, CancellationToken cancel)
    {
        var timer = Stopwatch.StartNew();
        int methods = 0, skipped = 0;
        var seen = new HashSet<Type>();
        string? error = null;
        var component = boss.GetType("BossMod.BossComponent");
        try
        {
            foreach (var method in Targets(boss, seen))
            {
                if (cancel.IsCancellationRequested) return new(methods, skipped, timer.ElapsedMilliseconds, true);
                try
                {
                    // Generic component methods share one compiled body for every component type.
                    if (method.IsGenericMethodDefinition) RuntimeHelpers.PrepareMethod(method.MethodHandle, [component!.TypeHandle]);
                    else RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    ++methods;
                }
                catch { ++skipped; }
            }
        }
        catch (Exception e) { error = e.GetBaseException().Message; } // BossMod's types could not be listed.
        return new(methods, skipped, timer.ElapsedMilliseconds, false, error);
    }

    private static IEnumerable<MethodBase> Targets(Assembly boss, HashSet<Type> seen)
    {
        // The state machine builder looks up enum names in this generated table. Only its registration is needed.
        var names = Methods(boss.GetType("BossMod.GeneratedEnumMetadata"), seen)
            .Where(m => m.Name is ".cctor" or "Get" || m.Name.StartsWith("Register", StringComparison.Ordinal));
        var fights = Fights.SelectMany(f => Hierarchy(boss, f + "States").SelectMany(t => t.GetNestedTypes(Declared).Prepend(t))
            .Concat(Hierarchy(boss, f)));
        var shared = Shared.SelectMany(n => Hierarchy(boss, "BossMod." + n)).SelectMany(t => t.GetNestedTypes(Declared).Prepend(t))
            .Concat(All(boss).Where(t => t.Namespace == "Clipper2Lib"));
        // The recorder writes the current world state as a list of operations.
        var operation = boss.GetType("BossMod.WorldState+Operation");
        var writes = All(boss).Where(t => operation?.IsAssignableFrom(t) == true)
            .SelectMany(t => Methods(t, seen)).Where(m => m.Name == "Write");
        var components = new[] { "BossModule", "GeneratedRegistries" }.Select(n => boss.GetType("BossMod." + n)).OfType<Type>()
            .SelectMany(t => t.GetMethods(Declared)).Where(m => m.Name is "ActivateComponent" or "FindComponent" or "TryCreateBossComponent"
                && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1);
        return names.Concat(fights.Concat(shared).SelectMany(t => Methods(t, seen))).Concat(components).Concat(writes);
    }

    // Listed only when reached, so a failure here cannot stop the fights themselves from being prepared.
    private static IEnumerable<Type> All(Assembly boss)
    {
        foreach (var type in boss.GetTypes()) yield return type;
    }

    private static IEnumerable<Type> Hierarchy(Assembly boss, string name)
    {
        for (var type = boss.GetType(name); type != null && type.Assembly == boss; type = type.BaseType) yield return type;
    }

    private static IEnumerable<MethodBase> Methods(Type? type, HashSet<Type> seen) =>
        type == null || type.ContainsGenericParameters || typeof(Delegate).IsAssignableFrom(type) || !seen.Add(type) ? []
            : type.GetMembers(Declared).OfType<MethodBase>().Where(m => !m.IsAbstract && !m.ContainsGenericParameters);
}
