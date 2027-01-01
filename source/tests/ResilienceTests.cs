using System.Reflection;
using System.Reflection.Emit;
using AnoBossBridge;
using static SimulationGateTests;

internal static class ResilienceTests
{
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    internal static void Run()
    {
        Assembly Make(int version, Type fieldType, int value, bool noise)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ContractFixture" + version) { Version = new(version, 0, 0, 0) }, AssemblyBuilderAccess.RunAndCollect);
            var module = assembly.DefineDynamicModule("Main");
            if (noise) module.DefineType("UnrelatedAddedType").CreateType();
            var type = module.DefineType("ContractFixture", TypeAttributes.Public);
            type.DefineField("Value", fieldType, FieldAttributes.Public);
            var il = type.DefineMethod("Calculate", MethodAttributes.Public | MethodAttributes.Static, typeof(int), Type.EmptyTypes).GetILGenerator();
            il.Emit(OpCodes.Ldc_I4, value); il.Emit(OpCodes.Ret);
            type.CreateType(); return assembly;
        }
        var baseline = Make(1, typeof(int), 10, false);
        var type = baseline.GetType("ContractFixture")!;
        var requirement = new TypeContract("BossMod", type.FullName!, [new("Value", [ContractShape.Shape(type.GetField("Value")!)], null),
            new("Calculate", [ContractShape.Shape(type.GetMethod("Calculate")!)], [ContractShape.Fingerprint(type.GetMethod("Calculate")!)])]);
        var profile = new ContractProfile(new() { ["SimulationLock"] = [], [Activation.DiamondScenario] = [requirement], [Activation.FulgentScenario] = [] });
        var updated = new Compatibility(Make(999, typeof(int), 10, true), baseline, profile);
        Check(updated.Allows(Activation.DiamondScenario), "Unseen version and unrelated added type are accepted");
        var wrongShape = new Compatibility(Make(2, typeof(string), 10, false), baseline, profile);
        Check(!wrongShape.Allows(Activation.DiamondScenario) && wrongShape.Allows("SimulationLock") && wrongShape.Allows(Activation.FulgentScenario), "Changed field isolates one mechanic");
        var wrongBody = new Compatibility(Make(3, typeof(int), 11, false), baseline, profile);
        Check(wrongBody.Reason(Activation.DiamondScenario).Contains("behavior changed"), "Same signature with changed behavior requires review");
        var anoProfile = new ContractProfile(new() { ["SimulationLock"] = [requirement with { Dependency = "AnoMech" }] });
        Check(!new Compatibility(baseline, Make(4, typeof(long), 10, false), anoProfile).Allows("SimulationLock"), "AnoMech receives the same contract validation");

        var all = new ContractProfile(new[] { "Discovery", "SimulationLock", "Activation" }.Concat(Compatibility.Scenarios).ToDictionary(s => s, _ => Array.Empty<TypeContract>()));
        var notices = new List<string>();
        var validations = 0;
        Compatibility Validate(Assembly b, Assembly a) { ++validations; return new(b, a, all); }
        Ano.Game = new Game { Status = "Running", ActiveScenario = new AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustScenario() };
        object? ano = new Ano(); object? boss = new Boss();
        using var activation = new Activation(command => command == "/bmr" ? boss : ano, notices.Add, Validate, Sync);
        activation.Enable();
        var savedAno = ano;
        ano = null; activation.Tick();
        Check(!activation.ReadyForSimulations && notices.Count == 0 && activation.InnNotice == null, "Startup and dependency waits are silent");
        Check(activation.Simulations.Count == Compatibility.Scenarios.Length && activation.Simulations.All(r => r.State == SimulationState.Waiting) && activation.BossVersion == null,
            "Every supported simulation is listed as waiting before the check");
        Check(Activation.Rows.Select(r => r.Scenario).Order().SequenceEqual(Compatibility.Scenarios.Order()), "The window lists each supported simulation once");
        ano = savedAno;
        Ano.Game.Status = "Offline"; activation.Tick();
        Check(activation.ReadyForSimulations && notices.Count == 0 && activation.InnNotice == Activation.ReadyNotice, "Healthy idle status is queryable without chat");
        Check(activation.Simulations.All(r => r.State == SimulationState.Ready) && activation.PausedMessage == null && activation.BossVersion != null && activation.AnoVersion != null,
            "A clean check lists every simulation as ready");
        Ano.Game.Status = "Running"; activation.Tick();
        var old = (Boss)boss;
        Check(old._ws.Modified.Subscribers == 1 && validations == 1, "Validated once and subscribed");
        for (var i = 0; i < 20; ++i) activation.Tick();
        Check(validations == 1, "No repeated compatibility scanning on frames");
        var faultActor = new SimulationGateTests.Actor(25, 0x459F);
        var faultOwned = new SimulationGateTests.Module(faultActor); old._bossmod.LoadedModules.Add(faultOwned);
        Set(activation, "module", faultOwned); Set(activation, "manager", old._bossmod); Set(activation, "owner", old); Set(activation, "registered", true);
        // The fixture assembly intentionally has no BossMod.AI.AIManager; this exercises the actual exception path, not a status injection.
        activation.Tick();
        Check(faultOwned.Disposals == 1 && Get(activation, "runError") != null && old._ws.Modified.Subscribers == 1,
            "Actual mechanic exception tears down ownership without dropping the gate");
        Ano.Game.World.Children.Add(new SimEnemy(20, 19504)); var actor = new SimulationGateTests.Actor(20, 19504); old._ws.Actors.Add(actor);
        var unsupported = new SimulationGateTests.Module(actor); old._bossmod.LoadedModules.Add(unsupported);
        old._ws.Modified.Fire(new OpFrameStart());
        Check(unsupported.Disposals == 1 && activation.Enabled, "Mechanic failure leaves unsupported lock running");
        Ano.Game.Events.Elapsed = 12;
        boss = new Boss(); activation.Tick();
        Check(old._ws.Modified.Subscribers == 0 && ((Boss)boss)._ws.Modified.Subscribers == 1 && validations == 2 && activation.Status.Contains("fresh simulation"), "Reload detaches stale callbacks and fences an active run");
        Ano.Game.Events.Elapsed = 0; activation.Tick();
        Check(!(bool)Get(activation, "waitForFresh")!, "Restart unlocks reconnect");
        var previousWorld = ((Boss)boss)._ws;
        ano = null; activation.Tick();
        Check(previousWorld.Modified.Subscribers == 0 && activation.Enabled && activation.Status.Contains("Waiting"), "Dependency disappearance waits while enabled");
        ano = new Ano(); activation.Tick();
        Check(previousWorld.Modified.Subscribers == 1 && validations == 3, "Dependency return is revalidated");
        activation.Dispose(); Check(previousWorld.Modified.Subscribers == 0, "Disable detaches protection");
        Check(activation.Simulations.All(r => r.State == SimulationState.Off) && activation.PausedMessage == null, "A disabled bridge lists every simulation as off");

        // Shared mechanic failure must not disable the independently verified gate.
        var failedCore = all with { Groups = new(all.Groups) { ["Activation"] = [requirement] } };
        using var unavailable = new Activation(command => command == "/bmr" ? boss : ano, _ => { }, (b, a) => new(b, a, failedCore), Sync);
        unavailable.Enable(); unavailable.Tick();
        Check(previousWorld.Modified.Subscribers == 1 && unavailable.Status.Contains("activation unavailable"), "Core activation contract can fail with lock intact");
        Check(unavailable.InnNotice is { } core && core.StartsWith("Paused until SimBridge is updated for BossMod Reborn ") && !core.Contains("AnoMech")
            && core.Contains("real fights are unaffected"), "A BossMod change that pauses everything is explained on inn entry");
        Check(unavailable.Simulations.All(r => r.State == SimulationState.Paused) && unavailable.PausedMessage?.StartsWith("Paused until SimBridge is updated for BossMod Reborn ") == true,
            "A blocked core group lists every simulation as paused");
        unavailable.Dispose();

        var failedLock = all with { Groups = new(all.Groups) { ["SimulationLock"] = [requirement] } };
        using var lockUnavailable = new Activation(command => command == "/bmr" ? boss : ano, _ => { }, (b, a) => new(b, a, failedLock), Sync);
        lockUnavailable.Enable(); lockUnavailable.Tick();
        Check(previousWorld.Modified.Subscribers == 0 && lockUnavailable.Status.Contains("Integration paused"), "Failed lock contract never advertises protection or activates a mechanic");
        Check(lockUnavailable.InnNotice?.StartsWith("Paused until SimBridge is updated for BossMod Reborn ") == true, "Failed lock is explained on inn entry");
        lockUnavailable.Dispose();

        // One mechanic paused by an AnoMech change: the bridge stays ready and names what is paused and why.
        Ano.Game.Status = "Offline";
        var failedDiamond = all with { Groups = new(all.Groups) { [Activation.DiamondScenario] = [requirement with { Dependency = "AnoMech" }] } };
        using var partial = new Activation(command => command == "/bmr" ? boss : ano, _ => { }, (b, a) => new(b, a, failedDiamond), Sync);
        partial.Enable(); partial.Tick();
        Check(partial.ReadyForSimulations && partial.InnNotice is { } some && some.StartsWith(Activation.ReadyNotice + " Paused until SimBridge is updated for AnoMech ")
            && some.EndsWith(": P2 Diamond Dust. Details: /simbridge status.") && !some.Contains("BossMod Reborn"), "A partial pause names the paused mechanic and the updated dependency");
        Check(partial.Simulations.Single(r => r.State == SimulationState.Paused).Name == "P2 Diamond Dust" && partial.PausedMessage is { } message
            && message.StartsWith("Paused until SimBridge is updated for AnoMech ") && message.Contains("real fights are unaffected"), "The window lists only the paused mechanic and explains it");
        partial.Dispose(); Check(partial.InnNotice == null, "A disabled bridge has no inn notice");

        // Restarting a UWU simulation: BossMod can hold a module for the new Garuda while the old one closes.
        // The bridge connects after BossMod lets go of it, instead of failing the attempt.
        ano = new Ano(); boss = new Boss();
        Ano.Game = new Game { Status = "Running", ActiveScenario = new AnoMech.Scenarios.Uwu.UltimatePredation.UltimatePredationScenario() };
        Check(Ano.Game.ActiveScenario!.GetType().FullName == Activation.PredationScenario, "Fixture uses the supported Predation name");
        var restart = (Boss)boss;
        SimulationGateTests.Actor Enemy(ulong id, uint oid)
        {
            var enemy = new SimulationGateTests.Actor(id, oid);
            Ano.Game.World.Children.Add(new SimEnemy(id, oid)); restart._ws.Actors.Add(enemy);
            return enemy;
        }
        var garuda = Enemy(40, 0x2212); Enemy(41, 0x221A); Enemy(42, 0x2217); Enemy(43, 0x221E);
        var held = new SimulationGateTests.Module(garuda); restart._bossmod.PendingModules.Add(held);
        using var waiting = new Activation(command => command == "/bmr" ? boss : ano, _ => { }, (b, a) => new(b, a, all), Sync);
        waiting.Enable(); waiting.Tick(); waiting.Tick();
        Ano.Game.Events.Elapsed = 0.5; waiting.Tick(); Ano.Game.Events.Elapsed = 0; waiting.Tick();
        Check(!(bool)Get(waiting, "attempted")! && Get(waiting, "runError") == null && held.Disposals == 0, "The bridge waits while BossMod holds another simulation module");
        Ano.Game.Events.Elapsed = 1.6; waiting.Tick();
        Check((bool)Get(waiting, "attempted")! && Get(waiting, "runError") == null && waiting.Status.Contains("still holding another module"), "A module that stays is explained");
        Ano.Game.Events.Elapsed = 0; restart._bossmod.PendingModules.Clear(); waiting.Tick();
        // The fixture has no AI manager, so the attempt itself fails, but no longer on the other module.
        Check((bool)Get(waiting, "attempted")! && Get(waiting, "runError") is string attempt && !attempt.Contains("Another Bossmod module"), "The bridge connects once BossMod lets go of it");
        waiting.Dispose();
        Ano.Game = new Game();

        // The check runs off the draw thread: nothing is allowed or announced until it finishes,
        // and a result for dependencies that were replaced meanwhile is ignored.
        var checks = new List<Func<Compatibility>>(); var pending = new List<TaskCompletionSource<Compatibility>>(); var quiet = new List<string>();
        Task<Compatibility> Deferred(Func<Compatibility> check) { checks.Add(check); pending.Add(new()); return pending[^1].Task; }
        var firstWorld = ((Boss)boss)._ws;
        using var background = new Activation(command => command == "/bmr" ? boss : ano, quiet.Add, (b, a) => new(b, a, all), Deferred);
        background.Enable(); background.Tick(); background.Tick();
        Check(checks.Count == 1 && !background.ReadyForSimulations && background.InnNotice == null && background.Status.StartsWith("Checking compatibility")
            && firstWorld.Modified.Subscribers == 0 && quiet.Count == 0, "Nothing is allowed or announced while the check runs");
        boss = new Boss(); background.Tick();
        Check(checks.Count == 2, "A dependency reload during the check starts a new one");
        pending[0].SetResult(checks[0]()); background.Tick();
        Check(!background.ReadyForSimulations && background.Status.StartsWith("Checking compatibility"), "A result for replaced dependencies is ignored");
        pending[1].SetResult(checks[1]()); background.Tick();
        Check(background.ReadyForSimulations && background.InnNotice == Activation.ReadyNotice && ((Boss)boss)._ws.Modified.Subscribers == 1 && quiet.Count == 0,
            "The finished check arms the bridge on the next frame");
        background.Dispose();
        using var broken = new Activation(command => command == "/bmr" ? boss : ano, _ => { }, (b, a) => throw new InvalidOperationException("injected"), Sync);
        broken.Enable(); broken.Tick();
        Check(!broken.ReadyForSimulations && broken.Status.Contains("Compatibility check failed: injected")
            && broken.InnNotice?.StartsWith("Paused until SimBridge is updated") == true, "A check that throws pauses the bridge and explains it");
        Check(broken.Simulations.All(r => r.State == SimulationState.Paused) && broken.PausedMessage == null, "A runtime error is not presented as a dependency update");
        broken.Dispose();
        var real = Task.Run(() => new Compatibility(typeof(ResilienceTests).Assembly, typeof(ResilienceTests).Assembly, all)).Result;
        Check(real.Allows("Discovery") && real.CheckMilliseconds >= 0, "The check works off the calling thread and records its duration");

        // The warm-up compiles BossMod's fight code without running any of it, and skips whatever is missing.
        var warmed = Warmup.Run(typeof(ResilienceTests).Assembly, CancellationToken.None);
        Check(warmed is { Methods: > 0, Skipped: 0, Cancelled: false, Error: null } && !WarmupProbe.Ran, "Warm-up prepares methods without running them or any static initializer");
        Check(Warmup.Run(baseline, CancellationToken.None) is { Methods: 0, Skipped: 0 }, "Warm-up ignores a build without the expected types");
        Check(Warmup.Run(typeof(ResilienceTests).Assembly, new CancellationToken(true)) is { Methods: 0, Cancelled: true }, "Warm-up stops when cancelled");

        // Failed unload keeps ownership so a later cleanup attempt can finish.
        var manager = new Manager { ThrowUnload = true }; var owned = new SimulationGateTests.Module(actor); manager.LoadedModules.Add(owned);
        var planner = new FakePlanner(); planner.Suspend(Activation.PlanPauseReason);
        using var cleanup = new Activation(_ => null, _ => { });
        Set(cleanup, "module", owned); Set(cleanup, "manager", manager); Set(cleanup, "planner", planner);
        Set(cleanup, "pausedPlan", true); Set(cleanup, "registered", true);
        try { cleanup.Dispose(); } catch (InvalidOperationException) { }
        Check(ReferenceEquals(Get(cleanup, "module"), owned) && !planner.PlanSuspended, "Failed unload preserves ownership and still lifts the plan pause");
        manager.ThrowUnload = false; cleanup.Dispose();
        Check(owned.Disposals == 1 && Get(cleanup, "module") == null, "Cleanup retry succeeds once");
        Console.WriteLine("PASS 9/10: future versions, changed signatures/bodies, AnoMech checks, feature isolation, validation caching, reload/restart fencing, background compatibility check, window states, warm-up and cleanup retry");
    }
    private static Task<Compatibility> Sync(Func<Compatibility> check) => Task.FromResult(check());
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);
    private static object? Get(object target, string field) => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target);
    private sealed class Ano { public static Game Game { get; set; } = new(); }
    // Same layout as BossMod 7.5.8.16 PluginCommands: planner.Bossmods.WorldState. No BossMod.AI.AIManager on purpose (see above).
    private sealed class Boss { public Planner planner = new(); public World _ws => planner.Bossmods.WorldState!; public Manager _bossmod => planner.Bossmods; }
    private sealed class Planner { public Manager Bossmods { get; } = new() { WorldState = new() }; }
}
internal static class WarmupProbe { internal static bool Ran; internal static int Mark() { Ran = true; return 1; } }
namespace BossMod.Dawntrail.Ultimate.FRU
{
    internal sealed class FRU
    {
        private static readonly int Eager = WarmupProbe.Mark();
        public static int Read() => Eager;
    }
    internal sealed class FRUStates
    {
        private static readonly int Started;
        static FRUStates() { Started = WarmupProbe.Mark(); }
        public FRUStates() => WarmupProbe.Mark();
        public int Build() => Started + FRU.Read() + WarmupProbe.Mark();
    }
}
namespace AnoMech.Scenarios.Fru.P2DiamondDust { internal sealed class FruP2DiamondDustScenario; }
namespace AnoMech.Scenarios.Uwu.UltimatePredation { internal sealed class UltimatePredationScenario; }



