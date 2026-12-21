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

    internal static Result Run(Assembly boss, CancellationToken cancel)
    {
        var timer = Stopwatch.StartNew();
        int methods = 0, skipped = 0;
        var seen = new HashSet<Type>();
        string? error = null;
        try
        {
            foreach (var method in Targets(boss, seen))
            {
                if (cancel.IsCancellationRequested) return new(methods, skipped, timer.ElapsedMilliseconds, true);
                try { RuntimeHelpers.PrepareMethod(method.MethodHandle); ++methods; }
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
        return names.Concat(fights.Append(boss.GetType("BossMod.StateMachine")).SelectMany(t => Methods(t, seen)));
    }

    private static IEnumerable<Type> Hierarchy(Assembly boss, string name)
    {
        for (var type = boss.GetType(name); type != null && type.Assembly == boss; type = type.BaseType) yield return type;
    }

    private static IEnumerable<MethodBase> Methods(Type? type, HashSet<Type> seen) =>
        type == null || type.ContainsGenericParameters || !seen.Add(type) ? []
            : type.GetMembers(Declared).OfType<MethodBase>().Where(m => !m.IsAbstract && !m.ContainsGenericParameters);
}
