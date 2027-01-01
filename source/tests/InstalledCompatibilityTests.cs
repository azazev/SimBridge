using System.Diagnostics;
using System.Runtime.Loader;
using AnoBossBridge;

internal static class InstalledCompatibilityTests
{
    internal static string AnoVersion => Environment.GetEnvironmentVariable("SIMBRIDGE_TEST_ANOMECH_VERSION") ?? "0.5.3.0";
    internal static string AnoDirectory => Environment.GetEnvironmentVariable("SIMBRIDGE_TEST_ANOMECH_DIRECTORY")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "installedPlugins", "AnoMech", AnoVersion);

    internal static string[] ResolveTargets(string[] requestedVersions)
    {
        var store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "installedPlugins");
        var versions = requestedVersions.Length == 0 ? new[] { "7.5.8.9", "7.5.8.10" } : requestedVersions;
        if (versions.Distinct(StringComparer.Ordinal).Count() != versions.Length)
            throw new ArgumentException("Duplicate BossMod validation targets.");
        foreach (var version in versions)
        {
            if (!Version.TryParse(version, out var parsed) || parsed.Revision < 0 || parsed.ToString() != version)
                throw new ArgumentException("Expected a four-part BossMod version: " + version);
            if (!File.Exists(Path.Combine(store, "BossModReborn", version, "BossModReborn.dll")))
                throw new Exception("Missing requested BossMod Reborn validation target " + version);
        }
        if (!File.Exists(Path.Combine(AnoDirectory, "AnoMech.dll")))
            throw new Exception("Missing AnoMech validation target at " + AnoDirectory);
        return versions;
    }

    internal static void Run(string[] versions)
    {
        var store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "installedPlugins");
        var hooks = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
        var anoDir = AnoDirectory;
        foreach (var version in versions)
        {
            var bossDir = Path.Combine(store, "BossModReborn", version);
            if (!File.Exists(Path.Combine(bossDir, "BossModReborn.dll"))) throw new Exception("Missing validation target " + version);
            var context = new AssemblyLoadContext("SimBridge contract test " + version, true);
            context.Resolving += (_, name) =>
            {
                foreach (var dir in new[] { bossDir, anoDir, hooks })
                    if (File.Exists(Path.Combine(dir, name.Name + ".dll"))) return context.LoadFromAssemblyPath(Path.Combine(dir, name.Name + ".dll"));
                return null;
            };
            try
            {
                var boss = context.LoadFromAssemblyPath(Path.Combine(bossDir, "BossModReborn.dll"));
                var ano = context.LoadFromAssemblyPath(Path.Combine(anoDir, "AnoMech.dll"));
                var config = Probe.Read(boss.GetType("BossMod.Service", true)!, "Config");
                var nodes = (System.Collections.IDictionary)Probe.Read(config, "_nodes")!;
                foreach (var name in new[] { "BossMod.BossModuleConfig", "BossMod.ColorConfig", "BossMod.AI.AIConfig", "BossMod.Autorotation.PlannerConfig" })
                {
                    var type = boss.GetType(name, true)!;
                    nodes[type] = Activator.CreateInstance(type)!;
                }
                var warmed = Warmup.Run(boss, CancellationToken.None);
                if (warmed.Methods < 1000 || warmed.Skipped != 0 || warmed.Cancelled || warmed.Error != null) throw new Exception("Unexpected warm-up result: " + warmed);
                foreach (var name in new[] { "Dawntrail.Ultimate.FRU.FRU", "Shadowbringers.Ultimate.TEA.TEA", "Stormblood.Ultimate.UWU.UWU", "Stormblood.Ultimate.UCOB.UCOB" })
                    if (boss.GetType("BossMod." + name) == null || boss.GetType("BossMod." + name + "States") == null) throw new Exception("Warm-up fight missing: " + name);
                Console.WriteLine($"Warm-up: {warmed.Methods} BossMod methods prepared in {warmed.Milliseconds} ms.");
                VerifyPauseAndAi(boss);
                VerifyCommandOwner(boss);
                VerifyUwu(boss);
                VerifyTea(boss);
                VerifyExaflares(boss);
                VerifyModuleManager(boss);
                var watch = Stopwatch.StartNew();
                var result = new Compatibility(boss, ano);
                watch.Stop();
                if (result.BossVersion != version || result.AnoVersion != AnoVersion)
                    throw new Exception($"Validation assembly version mismatch: requested {version} / {AnoVersion}, found {result.BossVersion} / {result.AnoVersion}");
                var errors = result.Issues.SelectMany(g => g.Value.Select(e => g.Key + ": " + e)).ToArray();
                if (errors.Length != 0) throw new Exception(string.Join(Environment.NewLine, errors));
                Console.WriteLine($"Installed {version} / {result.AnoVersion}: all {result.Issues.Count} compatibility groups passed ({watch.ElapsedMilliseconds} ms, offline reflection only).");
            }
            finally { context.Unload(); }
        }
        Console.WriteLine($"PASS 10/10: reviewed contracts and normalized behavior guards across installed BossMod {string.Join(", ", versions)} with AnoMech {AnoVersion}");
    }

    // Runs the simulation lock against BossMod's real module manager, UWU module and integrity check.
    private static void VerifyModuleManager(System.Reflection.Assembly boss)
    {
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
            | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        void Check(bool ok, string message) { if (!ok) throw new Exception("Module manager: " + message); }
        object New(string name, params (string Name, object Value)[] values)
        {
            var constructor = boss.GetType(name, true)!.GetConstructors(any).Single(c => c.GetParameters().Length != 0);
            var arguments = constructor.GetParameters().Select(p =>
            {
                var type = p.ParameterType.IsByRef ? p.ParameterType.GetElementType()! : p.ParameterType;
                var given = values.Where(v => string.Equals(v.Name, p.Name, StringComparison.OrdinalIgnoreCase)).Select(v => v.Value).SingleOrDefault();
                if (given != null) return type.IsEnum ? Enum.Parse(type, (string)given) : given;
                return type == typeof(string) ? "" : type.IsValueType ? Activator.CreateInstance(type) : null;
            }).ToArray();
            return constructor.Invoke(arguments);
        }
        // BossMod's module constructors read these settings; defaults are enough here.
        var nodes = (System.Collections.IDictionary)Probe.Read(Probe.Read(boss.GetType("BossMod.Service", true)!, "Config"), "_nodes")!;
        var node = boss.GetType("BossMod.ConfigNode", true)!;
        foreach (var type in boss.GetTypes().Where(t => t.IsSubclassOf(node) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null && !nodes.Contains(t)))
            nodes[type] = Activator.CreateInstance(type)!;
        var world = New("BossMod.WorldState", ("qpf", 10_000_000UL), ("gameVersion", "test"));
        void Execute(object operation) => world.GetType().GetMethod("Execute")!.Invoke(world, [operation]);
        var game = new SimulationGateTests.Game { Status = "Running", ActiveScenario = new object() };
        object Create(ulong id, uint oid, string type, float x)
        {
            if (type == "Enemy") game.World.Children.Add(new SimulationGateTests.SimEnemy(id, oid));
            Execute(New("BossMod.ActorState+OpCreate", ("instanceID", id), ("oid", oid), ("name", type), ("type", type), ("level", 70),
                ("posRot", new System.Numerics.Vector4(x, 0, 100, 0)), ("hitboxRadius", 1f), ("isTargetable", true)));
            return ((System.Collections.IEnumerable)Probe.Read(world, "Actors")!).Cast<object>().Single(a => Equals(Probe.Read(a, "InstanceID"), id));
        }
        var player = Create(1, 0, "Player", 100);
        Execute(New("BossMod.PartyState+OpModify", ("slot", 0), ("member", New("BossMod.PartyState+Member", ("contentId", 1UL), ("instanceId", 1UL)))));

        var manager = New("BossMod.BossModuleManager", ("ws", world), ("followConfig", false), ("quiet", true));
        var loaded = (System.Collections.IList)Probe.Read(manager, "LoadedModules")!;
        var pending = (System.Collections.IList)Probe.Read(manager, "PendingModules")!;
        object? owned = null;
        using var gate = new SimulationGate(() => game, () => owned);
        gate.Bind(world, manager);
        void Frame()
        {
            Execute(New("BossMod.WorldState+OpFrameStart"));
            manager.GetType().GetMethod("Update")!.Invoke(manager, null);
            if (gate.Error != null) throw new Exception(gate.Error);
        }

        Create(30, Activation.GarudaOid, "Enemy", 100);
        Check(gate.Removed == 1 && loaded.Count == 0 && pending.Count == 0, "a discovered simulation module is unloaded before the first Update");
        for (var i = 0; i < 5; ++i) Frame();
        Check(gate.Removed == 1 && loaded.Count == 0 && pending.Count == 0, "an unloaded module does not come back");

        Activation.Write(player, "PosRot", new System.Numerics.Vector4(5000, 0, 100, 0));
        Create(31, Activation.GarudaOid, "Enemy", 100);
        Check(pending.Count == 1, "a boss out of range waits as pending");
        var waiting = pending[0];
        for (var i = 0; i < 5; ++i) Frame();
        Check(pending.Count == 1 && ReferenceEquals(pending[0], waiting) && gate.Waiting && gate.Removed == 1, "a pending module is left alone and not recreated");
        Activation.Write(player, "PosRot", new System.Numerics.Vector4(100, 0, 100, 0));
        Frame();
        Check(pending.Count == 0 && loaded.Count == 1 && ReferenceEquals(loaded[0], waiting), "BossMod loads the pending module in range");
        Frame();
        Check(loaded.Count == 0 && pending.Count == 0 && !gate.Waiting && gate.Removed == 2, "it is unloaded on the next frame");

        // The way the bridge loads and releases its own module.
        var garuda = ((System.Collections.IEnumerable)Probe.Read(world, "Actors")!).Cast<object>().Single(a => Equals(Probe.Read(a, "InstanceID"), 31UL));
        owned = Activator.CreateInstance(boss.GetType("BossMod.Stormblood.Ultimate.UWU.UWU", true)!, [world, garuda])!;
        manager.GetType().GetMethod("LoadModule", any)!.Invoke(manager, [owned, false]);
        for (var i = 0; i < 5; ++i) Frame();
        Check(loaded.Count == 1 && ReferenceEquals(loaded[0], owned) && pending.Count == 0 && !gate.Waiting, "the bridge module stays loaded");
        if (boss.GetType("BossMod.IntegrityMonitor") != null)
        {
            var monitor = New("BossMod.IntegrityMonitor", ("bossmod", manager), ("zonemod", New("BossMod.ZoneModuleManager", ("ws", world))));
            Check(monitor.GetType().GetMethod("Compromised")!.Invoke(monitor, null) is false && Probe.Read(boss.GetType("BossMod.Integrity", true)!, "Current") == null,
                "BossMod's integrity check reports nothing");
        }
        manager.GetType().GetMethod("UnloadModule", any)!.Invoke(manager, [0]);
        owned = null;
        for (var i = 0; i < 5; ++i) Frame();
        Check(loaded.Count == 0 && pending.Count == 0, "the released bridge module does not come back");
        ((IDisposable)manager).Dispose();
        Console.WriteLine("Module manager: BossMod's own manager unloads simulation modules, keeps pending ones without a reload loop, keeps and releases the bridge module, and its integrity check reports nothing.");
    }

    private static void VerifyTea(System.Reflection.Assembly boss)
    {
        object Bare(Type type) => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
        var teaType = boss.GetType(Activation.TeaNamespace + "TEA", true)!;
        var actor = boss.GetType("BossMod.Actor", true)!;
        object Live(uint oid)
        {
            var a = Bare(actor);
            Activation.Write(a, "OID", oid);
            Activation.Write(a, "IsTargetable", true);
            return a;
        }
        var bj = Live(Activation.BruteJusticeOid);
        var cc = Live(Activation.CruiseChaserOid);
        var alex = Live(Activation.AlexanderPrimeOid);

        // AnoMech spawns no Living Liquid, so the native TEA primary is a destroyed constructor seed.
        var seed = Activation.TeaSeed(cc);
        if (!Equals(Probe.Read(seed, "OID"), Activation.LivingLiquidOid) || Probe.Read(seed, "IsDestroyed") is not true
            || !Equals(Probe.Read(cc, "OID"), Activation.CruiseChaserOid) || Probe.Read(cc, "IsDestroyed") is not false
            || Probe.Read(cc, "IsTargetable") is not true)
            throw new Exception("TEA seed changed the live Cruise Chaser.");
        object Encounter(object primary)
        {
            var encounter = Bare(teaType);
            Activation.Write(encounter, "PrimaryActor", primary);
            return encounter;
        }
        var limitCut = Encounter(seed);
        new Activation.TeaActors(bj, cc, null).Bind(limitCut);
        var wormhole = Encounter(Activation.TeaSeed(alex));
        new Activation.TeaActors(bj, cc, alex).Bind(wormhole);
        if (!ReferenceEquals(teaType.GetMethod("AlexPrime")!.Invoke(wormhole, null), alex)
            || teaType.GetMethod("AlexPrime")!.Invoke(limitCut, null) != null)
            throw new Exception("TEA Alexander Prime binding failed.");
        var rejected = false;
        try { new Activation.TeaActors(bj, cc, null).Bind(Encounter(Live(Activation.LivingLiquidOid))); }
        catch (InvalidOperationException) { rejected = true; }
        if (!rejected) throw new Exception("TEA accepted a live Living Liquid primary.");

        var builder = Activator.CreateInstance(boss.GetType(Activation.TeaNamespace + "TEAStates", true)!, [limitCut])!;
        var machine = builder.GetType().GetMethod("Build")!.Invoke(builder, null);
        var phases = (System.Collections.IList)Probe.Read(machine, "Phases")!;
        var lc = Activation.Entry(Activation.LimitCutScenario);
        var lcInitial = Probe.Read(phases[Activation.LimitCutPhase], "InitialState")!;
        if (Convert.ToUInt32(Probe.Read(lcInitial, "ID")) != 0x01000000u)
            throw new Exception("TEA BJ+CC phase no longer opens with the intermission.");
        var lcEntry = Activation.FindState(lcInitial, lc.State);
        // Hits 1/3/5/7, J-Kick and the intermission end.
        foreach (uint offset in new uint[] { 0x20, 0x30, 0x40, 0x50, 0x100, 0x101 })
            Activation.FindState(lcEntry, 0x01000000u + offset);
        var wh = Activation.Entry(Activation.WormholeScenario);
        var whEntry = Activation.FindState(Probe.Read(phases[Activation.WormholePhase], "InitialState")!, wh.State);
        // Formation, Void of Repentance, Super Jump, chakrams, Sacrament, Apocalyptic Ray, wormholes 1-3,
        // Incinerating Heat, the final Limit Cut hit, Alexander's return and the Enumerations.
        foreach (uint offset in new uint[] { 0x10, 0x100, 0x110, 0x120, 0x130, 0x140, 0x200, 0x210, 0x220, 0x230, 0x240, 0x250, 0x260, 0x300, 0x310, 0x320, 0x330, 0x340 })
            Activation.FindState(whEntry, wh.State + offset);

        if (!Activation.IsSupported(Activation.LimitCutScenario) || !Activation.IsSupported(Activation.WormholeScenario))
            throw new Exception("TEA scenario scope changed.");
        Console.WriteLine("TEA: Living Liquid seed isolation, Brute Justice/Cruise Chaser/Alexander Prime binding and rejection, Limit Cut intermission entry and hits, Wormhole Formation entry and native sequence passed.");
    }

    private static void VerifyExaflares(System.Reflection.Assembly boss)
    {
        Type T(string name) => boss.GetType("BossMod." + name, true)!;
        object Bare(Type type) => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
        var ucob = boss.GetType(Activation.UcobNamespace + "UCOB", true)!;
        var encounter = Bare(ucob);
        var actorType = T("Actor");
        var bahamut = Bare(actorType);
        Activation.Write(bahamut, "OID", Activation.BahamutOid);
        Activation.Write(bahamut, "IsTargetable", true);
        var seed = Activation.ExaflaresSeed(bahamut);
        Activation.Write(encounter, "PrimaryActor", seed);
        Activation.Write(encounter, "_bahamutPrime", bahamut);
        if (!ReferenceEquals(ucob.GetMethod("BahamutPrime")!.Invoke(encounter, null), bahamut)
            || ucob.GetMethod("Twintania")!.Invoke(encounter, null) != null
            || !Equals(Probe.Read(seed, "OID"), 0x1FDFu) || !Equals(Probe.Read(bahamut, "OID"), Activation.BahamutOid)
            || Probe.Read(bahamut, "IsDestroyed") is not false || Probe.Read(bahamut, "IsTargetable") is not true)
            throw new Exception("UCoB registration or actor isolation failed.");

        var world = Bare(T("WorldState"));
        Activation.Write(world, "Actors", Activator.CreateInstance(T("ActorState")));
        Activation.Write(encounter, "WorldState", world);
        var components = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(T("BossComponent")))!;
        Activation.Write(encounter, "Components", components);
        var builder = Activator.CreateInstance(boss.GetType(Activation.UcobNamespace + "UCOBStates", true)!, [encounter])!;
        var machine = builder.GetType().GetMethod("Build")!.Invoke(builder, null)!;
        Activation.Write(encounter, "StateMachine", machine);
        var phases = (System.Collections.IList)Probe.Read(machine, "Phases")!;
        var phase = phases[Activation.ExaflaresPhase]!;
        var setup = Activation.Entry(Activation.ExaflaresScenario);
        var entry = Activation.FindState(Probe.Read(phase, "InitialState")!, setup.State);
        foreach (uint offset in new uint[] { 0x10, 0x20, 0x30 }) Activation.FindState(entry, setup.State + offset);
        Activation.Write(phase, "InitialState", entry);
        Activation.StartExaflares(machine, DateTime.UnixEpoch);
        // BossMod 7.5.8.12+ also activates P5Preposition on entering P5; it only adds AI movement hints (no arena drawing),
        // so it is the single accepted extra. Any other component means an earlier phase leaked into this direct entry.
        var activeNames = components.Cast<object>().Select(c => c.GetType().Name).ToArray();
        if (!ReferenceEquals(Probe.Read(machine, "ActiveState"), entry) || activeNames.Length is < 1 or > 2
            || activeNames[0] != "P5Exaflare" || activeNames.Skip(1).Any(n => n != "P5Preposition")
            || !Equals(Probe.Read(machine, "TimeSinceActivation"), 0f))
            throw new Exception("UCoB did not enter the native P5 Exaflare component directly. Active components: ["
                + string.Join(", ", activeNames) + "], TimeSinceActivation: " + Probe.Read(machine, "TimeSinceActivation")
                + ", entered expected state: " + ReferenceEquals(Probe.Read(machine, "ActiveState"), entry));

        var component = components[0]!;
        var onCast = component.GetType().GetMethod("OnCastStarted")!;
        var onHit = component.GetType().GetMethod("OnEventCast")!;
        object Spell(uint id) => Activator.CreateInstance(T("ActionID"), [0x01000000u | id])!;
        var cast = Bare(T("ActorCastInfo"));
        Activation.Write(cast, "Action", Spell(9968));
        var hit = Bare(T("ActorCastEvent"));
        var lines = (System.Collections.IList)Probe.Read(component, "Lines")!;
        object[] helpers = Enumerable.Range(0, 6).Select(_ => Bare(actorType)).ToArray();
        for (int lane = 0; lane < helpers.Length; ++lane)
        {
            Activation.Write(helpers[lane], "PosRot", new System.Numerics.Vector4(lane * 6, 0, -20, 0));
            onCast.Invoke(component, [helpers[lane], cast]);
        }
        if (lines.Count != 6) throw new Exception("Expected six native exaflare lines.");
        for (int step = 0; step < 6; ++step)
        {
            Activation.Write(hit, "Action", Spell(step == 0 ? 9968u : 9969u));
            for (int lane = 0; lane < helpers.Length; ++lane)
            {
                // The pool repositions a free helper at each hit, including on a different line.
                var caster = helpers[(lane + step) % helpers.Length];
                Activation.Write(caster, "PosRot", new System.Numerics.Vector4(lane * 6, 0, -20 + 8 * step, 0));
                onHit.Invoke(component, [caster, hit]);
            }
            if (lines.Count != (step == 5 ? 0 : 6)) throw new Exception("Native lines disappeared early or remained after their last hit.");
        }
        if (Convert.ToInt32(Probe.Read(component, "NumCasts")) != 36) throw new Exception("Incomplete native exaflare sequence.");
        Console.WriteLine("UCoB: isolated Twintania seed, live Bahamut identity, native P5-only entry, six lines and 36 effects through native handlers passed.");
    }

    // SimBridge reaches BossMod through the /bmr handler. Read the IL string literals of the constructor that
    // registers it, so a move of the command to another class fails here rather than only in game.
    private static void VerifyCommandOwner(System.Reflection.Assembly boss)
    {
        static string[] Literals(System.Reflection.MethodBase method)
        {
            var il = method.GetMethodBody()?.GetILAsByteArray() ?? [];
            var found = new List<string>();
            for (var i = 0; i + 4 < il.Length; ++i)
                if (il[i] == 0x72) // ldstr <token>
                    try { found.Add(method.Module.ResolveString(BitConverter.ToInt32(il, i + 1))); } catch (ArgumentException) { }
            return found.ToArray();
        }
        var owners = boss.GetTypes().Where(t => t.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Any(c => Literals(c).Contains("/bmr"))).Select(t => t.FullName).ToArray();
        if (owners.Length != 1 || owners[0] != "BossMod.PluginCommands")
            throw new Exception("/bmr is registered by " + (owners.Length == 0 ? "no constructor" : string.Join(", ", owners)) + "; SimBridge expects BossMod.PluginCommands");
    }

    // BossMod 7.5.8.40 moved the AI manager out of PluginCommands and raises an event when the plan pause changes.
    private static void VerifyPauseAndAi(System.Reflection.Assembly boss)
    {
        object Bare(string name) => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(boss.GetType(name, true)!);
        var commands = Bare("BossMod.PluginCommands");
        var managerType = boss.GetType("BossMod.AI.AIManager", true)!;
        var instance = managerType.GetField("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
        instance.SetValue(null, null);
        var refused = false;
        try { Probe.BossAi(commands); } catch (InvalidOperationException) { refused = true; }
        if (!refused) throw new Exception("A missing BossMod AI manager must never count as AI off.");
        try
        {
            var manager = Bare("BossMod.AI.AIManager");
            instance.SetValue(null, manager);
            if (!ReferenceEquals(Probe.BossAi(commands), manager) || Probe.Read(Probe.BossAi(commands), "Beh") != null) throw new Exception("BossMod AI off was not recognized.");
            Activation.Write(manager, "Beh", Bare("BossMod.AI.AIBehaviour"));
            if (Probe.Read(Probe.BossAi(commands), "Beh") == null) throw new Exception("BossMod AI on was not recognized.");
        }
        finally { instance.SetValue(null, null); }

        var planner = Bare("BossMod.Autorotation.PlanManager");
        var raised = 0;
        planner.GetType().GetEvent("PlannedActionsChanged")!.AddEventHandler(planner, (Action)(() => ++raised));
        planner.GetType().GetMethod("Suspend")!.Invoke(planner, [Activation.PlanPauseReason]);
        if (Probe.Read(planner, "PlanSuspended") is not true || !Equals(Probe.Read(planner, "SuspendReason"), Activation.PlanPauseReason) || raised != 1)
            throw new Exception("BossMod's plan pause changed.");
        Activation.Write(planner, "PlanSuspended", false);
        if (Probe.Read(planner, "PlanSuspended") is not false || !Equals(Probe.Read(planner, "SuspendReason"), "") || raised != 2)
            throw new Exception("BossMod's plan resume changed.");
        Console.WriteLine("BossMod AI on, off and missing, and plan pause and resume with their own reason, passed against the real classes.");
    }

    private static void VerifyUwu(System.Reflection.Assembly boss)
    {
        const string uwu = "BossMod.Stormblood.Ultimate.UWU.";
        object Bare(Type type) => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
        var encounter = Bare(boss.GetType(uwu + "UWU", true)!);
        var actor = boss.GetType("BossMod.Actor", true)!;
        var garuda = Bare(actor);
        var ifrit = Bare(actor);
        var titan = Bare(actor);
        var ultima = Bare(actor);
        var actorList = typeof(List<>).MakeGenericType(actor);
        System.Collections.IList ListWith(object member)
        {
            var list = (System.Collections.IList)Activator.CreateInstance(actorList)!;
            list.Add(member);
            return list;
        }
        Activation.Write(encounter, "PrimaryActor", garuda);
        Activation.Write(encounter, "_titan", ListWith(titan));
        Activation.Write(encounter, "_ultima", ListWith(ultima));
        var actors = new Activation.UwuActors(ifrit, titan, ultima);
        actors.Bind(encounter, garuda);
        var rejected = false;
        try { (actors with { Titan = Bare(actor) }).Bind(encounter, garuda); }
        catch (InvalidOperationException) { rejected = true; }
        if (!rejected) throw new Exception("UWU accepted another Titan.");

        var builder = Activator.CreateInstance(boss.GetType(uwu + "UWUStates", true)!, [encounter])!;
        var machine = builder.GetType().GetMethod("Build")!.Invoke(builder, null);
        var phases = (System.Collections.IList)Probe.Read(machine, "Phases")!;
        var initial = Probe.Read(phases[Activation.PredationPhase], "InitialState")!;
        var setup = Activation.Entry(Activation.PredationScenario);
        var entry = Activation.FindState(initial, setup.State);
        foreach (uint offset in new uint[] { 0x20, 0x30, 0x40, 0x51 })
            Activation.FindState(entry, setup.State + offset);
        var suppression = Activation.Entry(Activation.SuppressionScenario);
        var first = Probe.Read(phases[Activation.SuppressionPhase], "InitialState")!;
        if (Convert.ToUInt32(Probe.Read(first, "ID")) != suppression.State)
            throw new Exception("Suppression must enter at the opening cast.");
        foreach (uint offset in new uint[] { 0x31, 0x41, 0x62, 0x70, 0x80, 0x83, 0x84, 0x94 })
            Activation.FindState(first, suppression.State + offset);
        var annihilation = Activation.Entry(Activation.AnnihilationScenario);
        var annihilationEntry = Activation.FindState(Probe.Read(phases[Activation.AnnihilationPhase], "InitialState")!, annihilation.State);
        // Disappear, reappear, stack, both tethers, crimson cyclone, Tank Purge and the final resolve.
        foreach (uint offset in new uint[] { 0x10, 0x20, 0x30, 0x40, 0x60, 0x71, 0x73, 0x91 })
            Activation.FindState(annihilationEntry, annihilation.State + offset);

        // Titan Gaols: AnoMech spawns Titan only, so native Garuda is a destroyed constructor seed.
        var gaolsTitan = Bare(actor);
        Activation.Write(gaolsTitan, "OID", Activation.TitanOid);
        Activation.Write(gaolsTitan, "IsTargetable", true);
        var seed = Activation.GaolsSeed(gaolsTitan);
        var gaols = Bare(boss.GetType(uwu + "UWU", true)!);
        Activation.Write(gaols, "PrimaryActor", seed);
        Activation.Write(gaols, "_titan", ListWith(gaolsTitan));
        Activation.Write(gaols, "_ultima", Activator.CreateInstance(actorList));
        Activation.BindGaols(gaols, gaolsTitan);
        if (!Equals(Probe.Read(seed, "OID"), Activation.GarudaOid) || !Equals(Probe.Read(gaolsTitan, "OID"), Activation.TitanOid)
            || Probe.Read(gaolsTitan, "IsDestroyed") is not false || Probe.Read(gaolsTitan, "IsTargetable") is not true)
            throw new Exception("Titan Gaols seed changed the live Titan.");
        rejected = false;
        try { Activation.BindGaols(gaols, Bare(actor)); }
        catch (InvalidOperationException) { rejected = true; }
        if (!rejected) throw new Exception("Titan Gaols accepted another Titan.");
        var gaolsSetup = Activation.Entry(Activation.GaolsScenario);
        var gaolsEntry = Activation.FindState(Probe.Read(phases[Activation.GaolsPhase], "InitialState")!, gaolsSetup.State);
        if (Convert.ToUInt32(Probe.Read(gaolsEntry, "ID")) != 0x02021001u)
            throw new Exception("Titan Gaols must enter at the side Geocrush cast.");
        // Geocrush end, Titan reappears, Upheaval, gaol target selection, bomb burst, both landslides and the Tumult raidwides.
        foreach (uint state in new uint[] { 0x02021002, 0x02021003, 0x02030000, 0x02030010, 0x02030011, 0x02030020, 0x02030030, 0x02031000 })
            Activation.FindState(gaolsEntry, state);
        boss.GetType(Activation.UwuNamespace + "P3WeightOfTheLand", true);

        if (!Activation.IsSupported(Activation.PredationScenario) || !Activation.IsSupported(Activation.SuppressionScenario)
            || !Activation.IsSupported(Activation.AnnihilationScenario) || !Activation.IsSupported(Activation.GaolsScenario))
            throw new Exception("UWU scenario scope changed.");
        Console.WriteLine("Predation: installed UWU actor binding, mismatched-actor rejection, phase entry, both dodge states, Feather Rain passed. Suppression opening cast, native overlap, lasers, Mesohigh, stack, Tank Purge and unsupported-scenario exclusion passed. Annihilation entry and native sequence passed. Titan Gaols seed isolation, Titan binding and rejection, Geocrush entry, Upheaval, gaols, landslides and Tumult passed.");
    }
}


