using System.Collections;
using System.Reflection;
using static AnoBossBridge.Probe;

namespace AnoBossBridge;

internal enum SimulationState { Off, Waiting, Ready, Paused }
internal sealed record SimulationRow(string Fight, string Name, SimulationState State);

// Contract-checked adapter. SimulationGate only owns positively identified simulation modules.
// The compatibility check reads hundreds of BossMod and AnoMech methods. It runs off the game's draw thread
// (runCheck, Task.Run by default) so loading or updating a dependency never freezes the game; until it
// finishes, nothing is allowed. Tests pass a synchronous runner.
internal sealed class Activation(Func<string, object?> findPlugin, Action<string> say,
    Func<Assembly, Assembly, Compatibility>? validate = null, Func<Func<Compatibility>, Task<Compatibility>>? runCheck = null) : IDisposable
{
    internal const string Scenario = "AnoMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseScenario";
    internal const string DarklitScenario = "AnoMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongScenario";
    internal const string RelativityScenario = "AnoMech.Scenarios.Fru.P3UltimateRelativity.FruP3UltimateRelativityScenario";
    internal const string CrystallizeScenario = "AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeScenario";
    internal const string DiamondScenario = "AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustScenario";
    internal const string FulgentScenario = "AnoMech.Scenarios.Fru.P5FulgentBlade.FruP5FulgentBladeScenario";
    internal const string LightRampantScenario = "AnoMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantScenario";
    internal const string ParadiseScenario = "AnoMech.Scenarios.Fru.P5ParadiseRegained.FruP5ParadiseRegainedScenario";
    internal const int GaolsPhase = 2, PredationPhase = 3, AnnihilationPhase = 3, SuppressionPhase = 4;
    internal const string ExaflaresScenario = "AnoMech.Scenarios.Ucob.P5Exaflares.UcobP5ExaflaresScenario";
    internal const string UcobNamespace = "BossMod.Stormblood.Ultimate.UCOB.";
    internal const int ExaflaresPhase = 5;
    internal const uint BahamutOid = 0x1FE8;
    internal const string SuppressionScenario = "AnoMech.Scenarios.Uwu.UltimateSuppression.UltimateSuppressionScenario";
    internal const string PredationScenario = "AnoMech.Scenarios.Uwu.UltimatePredation.UltimatePredationScenario";
    internal const string AnnihilationScenario = "AnoMech.Scenarios.Uwu.UltimateAnnihilation.UltimateAnnihilationScenario";
    internal const string GaolsScenario = "AnoMech.Scenarios.Uwu.P3TitanGaols.UwuP3TitanGaolsScenario";
    internal const uint GarudaOid = 0x2212, TitanOid = 0x2217;
    internal const string UwuNamespace = "BossMod.Stormblood.Ultimate.UWU.";
    internal const string LimitCutScenario = "AnoMech.Scenarios.Tea.I1LimitCut.TeaI1LimitCutScenario";
    internal const string WormholeScenario = "AnoMech.Scenarios.Tea.P3Wormhole.TeaP3WormholeScenario";
    internal const string TeaNamespace = "BossMod.Shadowbringers.Ultimate.TEA.";
    internal const int LimitCutPhase = 1, WormholePhase = 2;
    internal const uint LivingLiquidOid = 0x2C47, BruteJusticeOid = 0x2C4C, CruiseChaserOid = 0x2C4E, AlexanderPrimeOid = 0x2C53;
    internal static bool IsSupported(string? scenario) => scenario is Scenario or DarklitScenario or RelativityScenario
        or CrystallizeScenario or DiamondScenario or FulgentScenario or LightRampantScenario or ParadiseScenario or PredationScenario or SuppressionScenario or ExaflaresScenario
        or AnnihilationScenario or GaolsScenario or LimitCutScenario or WormholeScenario;
    internal static (uint State, float Delay, string Label) Entry(string scenario) => scenario switch
    {
        // AnoMech's first Hawk Blasters land at 6.27 s; enter at the native "First aoe" condition.
        LimitCutScenario => (0x01000010u, 6.3f, "Limit Cut"),
        // Alexander Prime starts the Wormhole Formation cast at 1.0 s.
        WormholeScenario => (0x02040000u, 1f, "Wormhole Formation"),
        ExaflaresScenario => (0x05030000u, 3f, "P5 Exaflares"),
        SuppressionScenario => (0x04000000u, 2.5f, "Ultimate Suppression"),
        PredationScenario => (0x03020000u, 2.5f, "Ultimate Predation"),
        AnnihilationScenario => (0x03040000u, 2.5f, "Ultimate Annihilation"),
        // AnoMech opens with Titan's side Geocrush before Upheaval. Native cast-start states advance on any cast,
        // so enter at that Geocrush cast to keep the native sequence aligned. The earlier "Disappear" state would
        // also predict boulder burials that this simulation never spawns.
        GaolsScenario => (0x02021001u, 5.5f, "Titan Gaols"),
        Scenario => (0x02030000u, 2.1f, "P3 Apocalypse"),
        DarklitScenario => (0x02100020u, 6.6f, "P4 Darklit Dragonsong"),
        RelativityScenario => (0x02010000u, 1f, "P3 Ultimate Relativity"),
        CrystallizeScenario => (0x02130000u, 1f, "P4 Crystallize Time"),
        DiamondScenario => (0x01020000u, 2f, "P2 Diamond Dust"),
        FulgentScenario => (0x03010000u, 1.5f, "P5 Fulgent Blade"),
        LightRampantScenario => (0x01050000u, 3f, "P2 Light Rampant"),
        ParadiseScenario => (0x03020000u, 1.3f, "P5 Paradise Regained"),
        _ => throw new InvalidOperationException("Unsupported scenario")
    };
    internal static (int Phase, uint OID, string BossField) Boss(string scenario) => scenario switch
    {
        DiamondScenario or LightRampantScenario => (1, 0x459Fu, "_bossP2"),
        FulgentScenario or ParadiseScenario => (3, 0x45AFu, "_bossP5"),
        DarklitScenario or CrystallizeScenario => (2, 0x45A9u, "_bossP4Usurper"),
        Scenario or RelativityScenario => (2, 0x45A7u, "_bossP3"),
        _ => throw new InvalidOperationException("Unsupported scenario")
    };
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // BossMod 7.5.8.16 replaced the rotation preset with a planner that has its own pause switch.
    internal const string PlanPauseReason = "Paused by SimBridge during a simulation";
    private object? owner, manager, module, planner, lastScenario;
    private bool pausedPlan;
    private double lastElapsed = double.MaxValue;
    private bool attempted, savedOverride;
    private RoleSync? roles;
    private SimulationGate? gate;
    private Compatibility? compatibility;
    private Task<Compatibility>? pendingCheck;
    private CancellationTokenSource? warmupCancel;
    private Task<Warmup.Result>? warmup;
    private object? boundBoss, boundAno, boundGame, boundWorld, boundManager;
    private bool wasBound, waitForFresh;
    private string? runError, cleanupError;
    internal object? ExaflaresDiagnostics
    {
        get
        {
            if (module?.GetType().FullName != UcobNamespace + "UCOB") return null;
            var component = Items(Read(module, "Components")).FirstOrDefault(c => c.GetType().FullName == UcobNamespace + "P5Exaflare");
            return component == null ? null : new { NumCasts = Read(component, "NumCasts"), ActiveLines = (Read(component, "Lines") as ICollection)?.Count };
        }
    }
    internal object? CompatibilityDiagnostics => compatibility?.Snapshot();
    internal object? RoleDiagnostics => roles?.Snapshot();
    internal object? LockDiagnostics => gate?.Snapshot();
    internal object? WarmupDiagnostics => warmup is { IsCompletedSuccessfully: true } done ? done.Result : warmup?.Status.ToString();
    // How long building and loading the module took on the draw thread, for the last ten connections.
    internal object ConnectDiagnostics => connections.ToArray();
    private readonly Queue<object> connections = new();
    private const string IdleStatus = "Armed; waiting for a supported simulation.";
    internal bool ReadyForSimulations => Enabled && Status == IdleStatus && gate?.Attached == true
        && compatibility != null && Compatibility.Scenarios.Any(compatibility.Allows);
    internal bool Enabled { get; private set; }
    internal string Status { get; private set; } = "Disabled";
    internal const string ReadyNotice = "Ready for supported simulations.";

    // Shown on inn entry. A dependency update that SimBridge has not been checked against pauses the bridge
    // (fail-closed); say so in plain words instead of staying silent. Loading and reconnect waits stay quiet.
    internal string? InnNotice
    {
        get
        {
            if (!Enabled || compatibility is not { } checks) return null;
            if (ReadyForSimulations)
            {
                var paused = Compatibility.Scenarios.Where(s => !checks.Allows(s)).ToArray();
                return paused.Length == 0 ? ReadyNotice
                    : $"{ReadyNotice} Paused until SimBridge is updated for {ChangedDependency(checks, paused)}: "
                        + string.Join(", ", paused.Select(s => Entry(s).Label)) + ". Details: /simbridge status.";
            }
            var blocked = CoreGroups.Where(g => !checks.Allows(g)).ToArray();
            if (blocked.Length == 0)
            {
                if (Compatibility.Scenarios.Any(checks.Allows)) return null;
                blocked = Compatibility.Scenarios;
            }
            return $"Paused until SimBridge is updated for {ChangedDependency(checks, blocked)}. Simulations run without "
                + "BossMod guidance; real fights are unaffected. Details: /simbridge status.";
        }
    }

    // Read-only view for the window.
    internal string? BossVersion => compatibility?.BossVersion;
    internal string? AnoVersion => compatibility?.AnoVersion;
    internal IReadOnlyList<SimulationRow> Simulations => Rows.Select(r => new SimulationRow(r.Fight, r.Name, State(r.Scenario))).ToArray();

    // Only when the compatibility check found a changed dependency. A runtime error is explained by Status instead.
    internal string? PausedMessage
    {
        get
        {
            if (!Enabled || compatibility is not { } checks) return null;
            var blocked = CoreGroups.Where(g => !checks.Allows(g)).ToArray();
            if (blocked.Length == 0) blocked = Compatibility.Scenarios.Where(s => !checks.Allows(s)).ToArray();
            if (!blocked.SelectMany(g => checks.Issues.GetValueOrDefault(g) ?? []).Any(e =>
                e.StartsWith("BossMod:", StringComparison.Ordinal) || e.StartsWith("AnoMech:", StringComparison.Ordinal))) return null;
            return $"Paused until SimBridge is updated for {ChangedDependency(checks, blocked)}. Paused simulations run without "
                + "BossMod guidance; real fights are unaffected.";
        }
    }

    private SimulationState State(string scenario) => !Enabled ? SimulationState.Off
        : compatibility is not { } checks ? SimulationState.Waiting
        : CoreGroups.All(checks.Allows) && checks.Allows(scenario) ? SimulationState.Ready : SimulationState.Paused;

    private static readonly string[] CoreGroups = ["Discovery", "SimulationLock", "Activation"];
    private const string Fru = "Futures Rewritten (FRU)", Tea = "The Epic of Alexander (TEA)",
        Uwu = "The Weapon's Refrain (UWU)", Ucob = "The Unending Coil of Bahamut (UCoB)";
    internal static readonly (string Fight, string Name, string Scenario)[] Rows =
    [
        (Fru, "P2 Diamond Dust", DiamondScenario), (Fru, "P2 Light Rampant", LightRampantScenario),
        (Fru, "P3 Ultimate Relativity", RelativityScenario), (Fru, "P3 Apocalypse", Scenario),
        (Fru, "P4 Darklit Dragonsong", DarklitScenario), (Fru, "P4 Crystallize Time", CrystallizeScenario),
        (Fru, "P5 Fulgent Blade", FulgentScenario), (Fru, "P5 Paradise Regained", ParadiseScenario),
        (Tea, "P2 Limit Cut", LimitCutScenario), (Tea, "P3 Wormhole Formation", WormholeScenario),
        (Uwu, "P3 Titan Gaols", GaolsScenario), (Uwu, "P4 Ultimate Predation", PredationScenario),
        (Uwu, "P4 Ultimate Annihilation", AnnihilationScenario), (Uwu, "P4 Ultimate Suppression", SuppressionScenario),
        (Ucob, "P5 Exaflares", ExaflaresScenario)
    ];

    private static string ChangedDependency(Compatibility checks, IEnumerable<string> groups)
    {
        var errors = groups.SelectMany(g => checks.Issues.GetValueOrDefault(g) ?? []).ToArray();
        var boss = errors.Any(e => e.StartsWith("BossMod:", StringComparison.Ordinal));
        var ano = errors.Any(e => e.StartsWith("AnoMech:", StringComparison.Ordinal));
        string bossName = "BossMod Reborn " + checks.BossVersion, anoName = "AnoMech " + checks.AnoVersion;
        return boss == ano ? bossName + " and " + anoName : boss ? bossName : anoName;
    }

    internal void Enable()
    {
        if (Enabled) return;
        if (cleanupError != null) { ResetSession(); cleanupError = null; }
        Enabled = true;
        boundBoss = boundAno = boundGame = boundWorld = boundManager = null;
        compatibility = null;
        pendingCheck = null;
        wasBound = waitForFresh = false;
        runError = null;
        attempted = false;
        lastElapsed = double.MaxValue;
        Report("Armed for supported simulations. Start a fresh simulation at normal speed.", announce: false);
    }

    internal void Tick()
    {
        if (!Enabled) return;
        if (cleanupError != null) { Report("Cleanup needs attention: " + cleanupError + ". Disable/re-enable to retry."); return; }
        try { TickDependencies(); }
        catch (Exception e)
        {
            var error = e.GetBaseException().Message;
            try { ResetSession(); }
            catch (Exception cleanup) { cleanupError = cleanup.GetBaseException().Message; }
            compatibility?.Block("Discovery", error);
            Report("Integration unavailable: " + error + ". Simulation lock unavailable.");
        }
    }

    private void TickDependencies()
    {
        var ano = findPlugin("/anomech");
        var boss = findPlugin("/bmr");
        if (!ReferenceEquals(ano, boundAno) || !ReferenceEquals(boss, boundBoss))
        {
            ResetSession();
            boundAno = ano; boundBoss = boss;
            boundGame = boundWorld = boundManager = null;
            compatibility = null;
            StopWarmup();
            pendingCheck = boss != null && ano != null ? StartCheck(boss.GetType().Assembly, ano.GetType().Assembly) : null;
        }
        if (boss == null || ano == null)
        {
            Report("Waiting for AnoMech and BossMod to load. Simulation lock unavailable.", announce: false);
            return;
        }
        if (pendingCheck != null)
        {
            if (!pendingCheck.IsCompleted)
            {
                Report("Checking compatibility with BossMod and AnoMech. Simulation lock unavailable.", announce: false);
                return;
            }
            compatibility = pendingCheck.Result;
            pendingCheck = null;
            if (CoreGroups.All(compatibility.Allows)) StartWarmup(boss.GetType().Assembly);
        }
        if (compatibility == null || !compatibility.Allows("Discovery"))
        {
            Report("Dependency interface unavailable: " + compatibility?.Reason("Discovery") + ". Simulation lock unavailable.");
            return;
        }
        var game = Read(ano.GetType(), "Game");
        var currentManager = BossManager(boss);
        var currentWorld = BossWorld(boss);
        if (!ReferenceEquals(game, boundGame) || !ReferenceEquals(currentWorld, boundWorld) || !ReferenceEquals(currentManager, boundManager))
        {
            ResetSession();
            boundGame = game; boundWorld = currentWorld; boundManager = currentManager;
            waitForFresh = wasBound;
            if (game != null && currentWorld != null && currentManager != null)
            {
                wasBound = true;
                if (compatibility.Allows("SimulationLock") && compatibility.Allows("Activation"))
                {
                    lastScenario = Read(game, "ActiveScenario");
                    lastElapsed = Convert.ToDouble(Read(Read(game, "Events"), "Elapsed"));
                }
            }
        }
        if (game == null || currentManager == null || currentWorld == null)
        {
            Report("Waiting for dependency initialization. Simulation lock unavailable.", announce: false);
            return;
        }
        if (!compatibility.Allows("SimulationLock"))
        {
            Report("Simulation lock unavailable: " + compatibility.Reason("SimulationLock") + ". Integration paused.");
            return;
        }
        try
        {
            gate ??= new SimulationGate(() => boundGame, () => module);
            gate.Bind(currentWorld, currentManager);
        }
        catch (Exception e)
        {
            compatibility.Block("SimulationLock", e.GetBaseException().Message);
            ResetSession();
            Report("Simulation lock unavailable: " + compatibility.Reason("SimulationLock") + ". Integration paused.");
            return;
        }
        if (!compatibility.Allows("Activation"))
        {
            Report("Mechanic activation unavailable: " + compatibility.Reason("Activation") + ". Simulation lock active.");
            return;
        }
        try { TickScenario(game, boss); }
        catch (Exception e)
        {
            runError = e.GetBaseException().Message;
            attempted = true;
            try { Release(); }
            catch (Exception cleanup) { cleanupError = cleanup.GetBaseException().Message; }
            Report("This simulation disconnected: " + runError + ". Simulation lock active; start a fresh run after resolving the issue.");
        }
    }

    private Task<Compatibility> StartCheck(Assembly boss, Assembly ano)
    {
        Compatibility Check()
        {
            try { return validate?.Invoke(boss, ano) ?? new Compatibility(boss, ano); }
            catch (Exception e)
            {
                // Fail closed: only Discovery is listed, and it is blocked, so nothing is allowed.
                var failed = new Compatibility(boss, ano, new ContractProfile(new() { ["Discovery"] = [] }));
                failed.Block("Discovery", "Compatibility check failed: " + e.GetBaseException().Message);
                return failed;
            }
        }
        return (runCheck ?? (check => Task.Run(check)))(Check);
    }

    private void StartWarmup(Assembly boss)
    {
        StopWarmup();
        var cancel = (warmupCancel = new()).Token;
        warmup = Task.Run(() => Warmup.Run(boss, cancel));
    }

    // Stop promptly when BossMod reloads or the bridge is disabled, so the old assembly can unload.
    private void StopWarmup()
    {
        warmupCancel?.Cancel();
        warmupCancel = null;
        warmup = null;
    }

    private void ResetSession()
    {
        try { gate?.Dispose(); gate = null; }
        finally { Release(); }
        attempted = false;
        runError = null;
    }

    private void TickScenario(object game, object boss)
    {
        var scenario = Read(game, "ActiveScenario");
        var elapsed = Convert.ToDouble(Read(Read(game, "Events"), "Elapsed"));
        var running = Read(game, "Status")?.ToString() is "Running" or "RunningWithMistake";
        var fresh = !ReferenceEquals(lastScenario, scenario) || elapsed < lastElapsed - 0.01;
        lastScenario = scenario;
        lastElapsed = elapsed;
        if (fresh || !running)
        {
            Release();
            attempted = false;
            runError = null;
            waitForFresh = false;
        }
        if (module != null && (!ReferenceEquals(owner, boss) || !ReferenceEquals(manager, BossManager(boss)))) Release();
        if (!running || !IsSupported(scenario?.GetType().FullName) || boss == null)
        {
            Release();
            Report(running ? "Unsupported simulation; BossMod simulation modules blocked." : IdleStatus, announce: running);
            return;
        }
        if (waitForFresh) { Report("Dependencies reconnected. Start a fresh simulation. Simulation lock active."); return; }
        var currentScenarioName = scenario!.GetType().FullName!;
        if (!compatibility!.Allows(currentScenarioName))
        {
            Report(Entry(currentScenarioName).Label + " unavailable: " + compatibility.Reason(currentScenarioName) + ". Simulation lock active.");
            return;
        }
        if (runError != null) return;
        if (Read(game, "Paused") is true || Convert.ToDouble(Read(game, "EventTimeScale")) != 1)
        {
            Release();
            attempted = true;
            Report("Simulation paused or speed changed. Restart at normal speed to reconnect.");
            return;
        }
        if (module != null)
        {
            if (!List(manager!, "LoadedModules").Contains(module))
            {
                Release();
                Report("Bossmod unloaded the bridge module. Restart the simulation to retry.");
            }
            else if (Read(BossAi(boss), "Beh") != null || Read(planner!, "PlanSuspended") is not true)
                throw new InvalidOperationException("Bossmod AI or plan pause changed during the test; bridge disconnected.");
            else roles?.Sync(module);
            return;
        }
        if (attempted) return;
        if (elapsed > 1.5)
        {
            attempted = true;
            Report(gate?.Waiting == true
                ? "Bossmod is still holding another module for this simulation. Check that the fight is enabled in Bossmod's supported fights settings, then restart the simulation."
                : "Start was missed. Restart the simulation with the bridge enabled.");
            return;
        }
        // BossMod finds some simulated bosses itself. Connect once it has let go of that module:
        // SimulationGate unloads a loaded one, and BossMod drops a pending one with its actor.
        if (gate?.Waiting == true) return;
        var scenarioName = scenario!.GetType().FullName!;
        var world = BossWorld(boss) ?? throw new InvalidOperationException("Bossmod world unavailable");
        var isUwu = scenarioName is PredationScenario or SuppressionScenario or AnnihilationScenario or GaolsScenario;
        var isTea = scenarioName is LimitCutScenario or WormholeScenario;
        object? FindActor(uint oid)
        {
            var matches = Items(Read(Read(game, "World"), "Children")).Where(a =>
                a.GetType().Name == "SimEnemy" && Convert.ToUInt32(Read(a, "BNpcBaseId")) == oid);
            var sim = isUwu || isTea || scenarioName == ExaflaresScenario ? matches.SingleOrDefault() : matches.FirstOrDefault();
            if (sim == null) return null;
            var id = Convert.ToUInt64(Read(sim, "EntityId"));
            return id == 0 ? null : Items(Read(world, "Actors")).FirstOrDefault(a =>
                Convert.ToUInt64(Read(a, "InstanceID")) == id && Convert.ToUInt32(Read(a, "OID")) == oid);
        }

        if (scenarioName == ExaflaresScenario)
        {
            var bahamut = FindActor(BahamutOid);
            if (bahamut == null) return;
            var helpersReady = compatibility.ExaflarePoolType is Type pool
                ? ExaflarePoolReady(Read(game, "World")!, world, pool) : ExaflareLanesReady(scenario!, world);
            if (!helpersReady) return;
            attempted = true;
            Attach(boss, world, bahamut, null, elapsed, scenarioName);
            return;
        }
        if (scenarioName == GaolsScenario)
        {
            // AnoMech's Titan Gaols spawns Titan only; Garuda, Ifrit and Ultima must stay absent.
            var titan = FindActor(TitanOid);
            if (titan == null) return;
            if (FindActor(GarudaOid) != null || FindActor(0x221A) != null || FindActor(0x221E) != null)
                throw new InvalidOperationException("Titan Gaols spawned other primals; review required.");
            attempted = true;
            Attach(boss, world, titan, null, elapsed, scenarioName);
            return;
        }
        if (isTea)
        {
            // AnoMech never spawns Living Liquid. Limit Cut has Brute Justice and Cruise Chaser only;
            // Wormhole adds Alexander Prime.
            var wormhole = scenarioName == WormholeScenario;
            var bj = FindActor(BruteJusticeOid);
            var cc = FindActor(CruiseChaserOid);
            var alex = wormhole ? FindActor(AlexanderPrimeOid) : null;
            if (bj == null || cc == null || wormhole && alex == null) return;
            if (FindActor(LivingLiquidOid) != null || !wormhole && FindActor(AlexanderPrimeOid) != null)
                throw new InvalidOperationException("TEA simulation spawned unexpected bosses; review required.");
            attempted = true;
            Attach(boss, world, cc, null, elapsed, scenarioName, tea: new TeaActors(bj, cc, alex));
            return;
        }
        if (isUwu)
        {
            var garuda = FindActor(GarudaOid);
            var ifrit = FindActor(0x221A);
            var titan = FindActor(TitanOid);
            var ultima = FindActor(0x221E);
            if (garuda == null || ifrit == null || titan == null || ultima == null) return;
            if (scenarioName == SuppressionScenario && !SimActorsReady(game, world, 0x2213, 2)) return;
            attempted = true;
            Attach(boss, world, garuda, null, elapsed, scenarioName, new(ifrit, titan, ultima));
            return;
        }

        var actor = FindActor(Boss(scenarioName).OID);
        if (actor == null) return;
        var phase4 = scenarioName is DarklitScenario or CrystallizeScenario;
        var oracle = phase4 ? FindActor(0x45AB) : null;
        if (phase4 && oracle == null) return;
        roles = RoleSync.Create(game, world);
        if (roles == null) return;
        attempted = true;
        Attach(boss, world, actor, oracle, elapsed, scenarioName);
    }

    internal const uint ExaflareHelperOid = 0x18D6;

    internal static bool ExaflarePoolReady(object simulationWorld, object bossWorld, Type poolType)
    {
        var pool = Items(Read(simulationWorld, "Children")).SingleOrDefault(child => child.GetType() == poolType);
        if (pool == null) return false;
        var helpers = Items(Read(pool, "helpers")).ToArray();
        // Each of the six lines can cast on a different helper. Later hits reuse the pool.
        return helpers.Length >= 6 && ExaflareActorsPresent(helpers, bossWorld);
    }

    internal static bool ExaflareLanesReady(object scenario, object world)
    {
        // The simulation can also spawn a general-purpose helper with this OID.
        // Only the scenario's six assigned lane actors have to be present.
        var lanes = Items(Read(scenario, "laneHelpers")).ToArray();
        return lanes.Length == 6 && ExaflareActorsPresent(lanes, world);
    }

    private static bool ExaflareActorsPresent(object[] lanes, object world)
    {
        var expected = new HashSet<ulong>();
        foreach (var lane in lanes)
        {
            if (lane == null || Convert.ToUInt32(Read(lane, "BNpcBaseId")) != ExaflareHelperOid) return false;
            var id = Convert.ToUInt64(Read(lane, "EntityId"));
            if (id == 0 || !expected.Add(id)) return false;
        }
        var observed = Items(Read(world, "Actors")).Where(a => Convert.ToUInt32(Read(a, "OID")) == ExaflareHelperOid)
            .Select(a => Convert.ToUInt64(Read(a, "InstanceID")));
        return expected.IsSubsetOf(observed);
    }

    // Match every helper by its AnoMech identity, including multiple enemies with a shared OID.
    internal static bool SimActorsReady(object game, object world, uint oid, int required)
    {
        var simulated = Items(Read(Read(game, "World"), "Children"))
            .Where(a => a.GetType().Name == "SimEnemy" && Convert.ToUInt32(Read(a, "BNpcBaseId")) == oid)
            .Select(a => Convert.ToUInt64(Read(a, "EntityId"))).ToArray();
        if (simulated.Length != required || simulated.Contains(0UL) || simulated.Distinct().Count() != required) return false;
        var observed = Items(Read(world, "Actors")).Where(a => Convert.ToUInt32(Read(a, "OID")) == oid)
            .Select(a => Convert.ToUInt64(Read(a, "InstanceID"))).ToHashSet();
        return observed.SetEquals(simulated);
    }

    internal sealed record UwuActors(object Ifrit, object Titan, object Ultima)
    {
        internal void Bind(object encounter, object garuda)
        {
            // In the full encounter BossMod remembers Ifrit during P2.
            Write(encounter, "_mainIfrit", Ifrit);
            if (!ReferenceEquals(Invoke(encounter, "Garuda"), garuda)
                || !ReferenceEquals(Invoke(encounter, "Ifrit"), Ifrit)
                || !ReferenceEquals(Invoke(encounter, "Titan"), Titan)
                || !ReferenceEquals(Invoke(encounter, "Ultima"), Ultima))
                throw new InvalidOperationException("UWU actor identities do not match this simulation.");
        }
    }

    internal sealed record TeaActors(object BruteJustice, object CruiseChaser, object? AlexanderPrime)
    {
        internal void Bind(object encounter)
        {
            // Native TEA finds these lazily by OID in UpdateModule (??=); bind the simulation's own actors up front.
            Write(encounter, "_bruteJustice", BruteJustice);
            Write(encounter, "_cruiseChaser", CruiseChaser);
            Write(encounter, "_alexPrime", AlexanderPrime);
            if (!ReferenceEquals(Invoke(encounter, "BruteJustice"), BruteJustice)
                || !ReferenceEquals(Invoke(encounter, "CruiseChaser"), CruiseChaser)
                || !ReferenceEquals(Invoke(encounter, "AlexPrime"), AlexanderPrime)
                || Invoke(encounter, "PerfectAlex") != null || Invoke(encounter, "LiquidHand") != null
                || Read(Invoke(encounter, "BossP1"), "IsDestroyed") is not true)
                throw new InvalidOperationException("TEA actor identities do not match this simulation.");
        }
    }

    internal static object TeaSeed(object actor)
    {
        // Native TEA uses Living Liquid (P1) as its primary throughout the encounter. AnoMech's TEA
        // simulations have no Living Liquid. This managed constructor argument never enters either world.
        var seed = ConstructorSeed(actor, LivingLiquidOid);
        Write(seed, "IsDestroyed", true);
        Write(seed, "IsTargetable", false);
        return seed;
    }

    internal static object ConstructorSeed(object actor, uint oid)
    {
        var seed = typeof(object).GetMethod("MemberwiseClone", Flags)!.Invoke(actor, null)!;
        Write(seed, "OID", oid);
        return seed;
    }

    internal static object ExaflaresSeed(object bahamut)
    {
        // Native UCOB uses Twintania as its primary throughout the encounter. In P5
        // she is gone. This managed constructor argument never enters either world.
        var seed = ConstructorSeed(bahamut, 0x1FDF);
        Write(seed, "IsDestroyed", true);
        Write(seed, "IsTargetable", false);
        return seed;
    }

    internal static object GaolsSeed(object titan)
    {
        // Native UWU uses Garuda as its primary throughout the encounter. AnoMech's Titan Gaols has
        // no Garuda, so Garuda() must read as absent. This managed constructor argument never enters either world.
        var seed = ConstructorSeed(titan, GarudaOid);
        Write(seed, "IsDestroyed", true);
        Write(seed, "IsTargetable", false);
        return seed;
    }

    internal static void BindGaols(object encounter, object titan)
    {
        if (Invoke(encounter, "Garuda") != null || Invoke(encounter, "Ifrit") != null
            || !ReferenceEquals(Invoke(encounter, "Titan"), titan) || Invoke(encounter, "Ultima") != null)
            throw new InvalidOperationException("UWU Titan Gaols actor identities do not match this simulation.");
    }

    internal static void StartExaflares(object machine, DateTime now)
    {
        // Start() enters P1 and installs Twintania components that can span phases.
        // Initialize the two native Start clocks and enter P5 directly.
        Write(machine, "_activation", now);
        Write(machine, "_curTime", now);
        Invoke(machine, "TransitionToPhase", ExaflaresPhase);
    }

    private void Attach(object boss, object world, object actor, object? oracle, double elapsed,
        string scenarioName, UwuActors? uwuActors = null, TeaActors? tea = null)
    {
        var mgr = BossManager(boss)!;
        if (List(mgr, "LoadedModules").Count != 0 || List(mgr, "PendingModules").Count != 0)
            throw new InvalidOperationException("Another Bossmod module is loaded. Close the demo/encounter before testing.");
        if (Read(BossAi(boss), "Beh") != null)
            throw new InvalidOperationException("Turn Bossmod AI off before enabling the bridge.");

        owner = boss;
        manager = mgr;
        savedOverride = (bool)Read(mgr, "_activeModuleOverridden")!;
        planner = BossPlanner(boss)!;
        // Leave a pause the player already chose untouched; only a pause made here is undone later.
        if (Read(planner, "PlanSuspended") is not true)
        {
            Invoke(planner, "Suspend", PlanPauseReason);
            pausedPlan = true;
        }
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            int phaseIndex;
            bool isExaflares = scenarioName == ExaflaresScenario, isGaols = scenarioName == GaolsScenario;
            if (isExaflares)
            {
                var type = boss.GetType().Assembly.GetType(UcobNamespace + "UCOB", true)!;
                module = Activator.CreateInstance(type, [world, ExaflaresSeed(actor)])!;
                Write(module, "_bahamutPrime", actor);
                if (!ReferenceEquals(Invoke(module, "BahamutPrime"), actor) || Invoke(module, "Twintania") != null)
                    throw new InvalidOperationException("UCoB P5 actor binding failed.");
                phaseIndex = ExaflaresPhase;
            }
            else if (uwuActors != null)
            {
                var type = boss.GetType().Assembly.GetType("BossMod.Stormblood.Ultimate.UWU.UWU", true)!;
                module = Activator.CreateInstance(type, [world, actor])!;
                uwuActors.Bind(module, actor);
                phaseIndex = scenarioName switch
                {
                    SuppressionScenario => SuppressionPhase,
                    AnnihilationScenario => AnnihilationPhase,
                    _ => PredationPhase
                };
            }
            else if (isGaols)
            {
                var type = boss.GetType().Assembly.GetType("BossMod.Stormblood.Ultimate.UWU.UWU", true)!;
                module = Activator.CreateInstance(type, [world, GaolsSeed(actor)])!;
                BindGaols(module, actor);
                phaseIndex = GaolsPhase;
            }
            else if (tea != null)
            {
                var type = boss.GetType().Assembly.GetType(TeaNamespace + "TEA", true)!;
                module = Activator.CreateInstance(type, [world, TeaSeed(actor)])!;
                tea.Bind(module);
                phaseIndex = scenarioName == WormholeScenario ? WormholePhase : LimitCutPhase;
            }
            else
            {
                // The constructor selects its state machine using P1's OID. Clone only the managed
                // actor for construction; never change the real actor or insert a synthetic actor.
                var seed = ConstructorSeed(actor, 0x459Bu);
                var type = boss.GetType().Assembly.GetType("BossMod.Dawntrail.Ultimate.FRU.FRU", true)!;
                module = Activator.CreateInstance(type, [world, seed])!;
                Write(module, "PrimaryActor", actor);
                var encounter = Boss(scenarioName);
                Write(module, encounter.BossField, actor);
                if (oracle != null) Write(module, "_bossP4Oracle", oracle);
                phaseIndex = encounter.Phase;
            }
            var built = timer.ElapsedMilliseconds;
            var machine = Read(module, "StateMachine")!;
            var phases = List(machine, "Phases");
            if (phaseIndex >= phases.Count) throw new InvalidOperationException("Expected encounter phase is missing; review required.");
            var phase = phases[phaseIndex]!;
            var setup = Entry(scenarioName);
            var entry = FindState(Read(phase, "InitialState")!, setup.State);
            Write(entry, "Duration", (float)Math.Max(0, setup.Delay - elapsed));
            Write(phase, "InitialState", entry);
            // Retail's phase completion condition expects the absent P1 actor to be dead
            // (for Titan Gaols, the absent Garuda would end the Titan phase immediately; TEA's
            // BJ+CC and Alexander Prime checks read boss HP, which the simulation does not model).
            if (!isExaflares && uwuActors == null) Write(phase, "Update", null);
            var now = (DateTime)Read(world, "CurrentTime")!;
            if (isExaflares) StartExaflares(machine, now);
            else
            {
                Invoke(machine, "Start", now);
                Invoke(machine, "TransitionToPhase", phaseIndex);
            }
            if (oracle != null)
                foreach (var name in scenarioName == DarklitScenario ? new[] { "P4AkhRhai", "P4FragmentOfFate" } : new[] { "P4FragmentOfFate" })
                    module.GetType().GetMethod("ActivateComponent")!.MakeGenericMethod(
                        module.GetType().Assembly.GetType("BossMod.Dawntrail.Ultimate.FRU." + name, true)!).Invoke(module, null);
            // Natively still active from the skipped Weight of the Land puddles; the Reappear state deactivates it.
            if (isGaols)
                module.GetType().GetMethod("ActivateComponent")!.MakeGenericMethod(
                    module.GetType().Assembly.GetType(UwuNamespace + "P3WeightOfTheLand", true)!).Invoke(module, null);
            var entered = timer.ElapsedMilliseconds;
            Invoke(mgr, "LoadModule", module, false);
            registered = true;
            if (!List(mgr, "LoadedModules").Contains(module))
                throw new InvalidOperationException("Encounter module was not loaded. Enable it in Bossmod's supported fights settings.");
            Write(mgr, "ActiveModule", module);
            Invoke(Read(mgr, "ModuleActivated")!, "Fire", module);
            if (connections.Count == 10) connections.Dequeue();
            connections.Enqueue(new { Simulation = setup.Label, At = DateTime.UtcNow, Milliseconds = timer.ElapsedMilliseconds, BuildMilliseconds = built,
                EnterMilliseconds = entered - built, LoadMilliseconds = timer.ElapsedMilliseconds - entered });
            var encounterName = isExaflares ? "UCoB" : uwuActors != null || isGaols ? "UWU" : tea != null ? "TEA" : "FRU";
            Report($"Connected: {encounterName} {setup.Label}.");
        }
        catch { Release(); throw; }
    }

    internal static object FindState(object initial, uint id)
    {
        var pending = new Stack<object>();
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        pending.Push(initial);
        while (pending.TryPop(out var state))
        {
            if (!visited.Add(state)) continue;
            if (Convert.ToUInt32(Read(state, "ID")) == id) return state;
            foreach (var next in Items(Read(state, "NextStates"))) pending.Push(next);
        }
        throw new InvalidOperationException($"Expected Bossmod state {id:X8} is missing");
    }

    private void Release()
    {
        var owned = module;
        Exception? failure = null;
        try
        {
            if (owned != null && manager != null)
            {
                var index = List(manager, "LoadedModules").IndexOf(owned);
                if (index >= 0)
                {
                    Invoke(Read(manager, "ModuleDeactivated")!, "Fire", owned);
                    Invoke(manager, "UnloadModule", index);
                }
                // A failed construction/setup has not handed the instance to the manager yet.
                // One that BossMod moved to pending is left to BossMod; see SimulationGate.
                else if (!registered && !List(manager, "PendingModules").Contains(owned)) ((IDisposable)owned).Dispose();
                if (Read(manager, "ActiveModule") == null)
                    Write(manager, "_activeModuleOverridden", savedOverride);
            }
        }
        catch (Exception e) { failure = e; }
        try
        {
            if (planner != null && pausedPlan && Read(planner, "PlanSuspended") is true
                && Equals(Read(planner, "SuspendReason"), PlanPauseReason))
                Write(planner, "PlanSuspended", false);
        }
        catch (Exception e) { failure = failure == null ? e : new AggregateException(failure, e); }
        // Preserve ownership after a failed cleanup so disable/re-enable can retry it.
        if (failure != null) throw new InvalidOperationException("Owned module cleanup failed: " + failure.GetBaseException().Message, failure);
        module = owner = manager = planner = null;
        pausedPlan = false;
        roles = null;
        registered = false;
    }

    private bool registered;
    private void Report(string message, bool announce = true)
    {
        if (Status == message) return;
        Status = message;
        if (announce) say(message);
    }
    private static IEnumerable<object> Items(object? value) => value is IEnumerable items ? items.Cast<object>() : [];
    private static IList List(object value, string name) => (IList)Read(value, name)!;
    private static object? Invoke(object target, string name, params object?[] args) =>
        (target.GetType().GetMethod(name, Flags) ?? throw new MissingMethodException(target.GetType().FullName, name)).Invoke(target, args);
    internal static void Write(object target, string name, object? value)
    {
        var type = target.GetType();
        if (type.GetProperty(name, Flags) is { } property) property.SetValue(target, value);
        else if (type.GetField(name, Flags) is { } field) field.SetValue(target, value);
        else throw new MissingMemberException(type.FullName, name);
    }

    public void Dispose()
    {
        Enabled = false;
        StopWarmup();
        try { ResetSession(); cleanupError = null; }
        catch (Exception e) { cleanupError = e.GetBaseException().Message; throw; }
        boundBoss = boundAno = boundGame = boundWorld = boundManager = null;
        compatibility = null;
        pendingCheck = null;
        Status = "Disabled";
    }
}
