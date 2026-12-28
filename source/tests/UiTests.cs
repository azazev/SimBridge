// Offline host/ImGui doubles exercise the actual Plugin controller, not native rendering.
using System.Reflection;
using System.Text.Json;
using AnoBossBridge;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

internal static class UiTests
{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static T Field<T>(Plugin p, string name) => (T)typeof(Plugin).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(p)!;
    private static void Set(Plugin p, string name, object value) => typeof(Plugin).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(p, value);
    private static bool Shows(string text) => ImGui.Texts.Any(t => t.Contains(text, StringComparison.Ordinal));
    private static void Open(Host host, string tab)
    {
        ImGui.Select = tab; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(ImGui.Selected == tab, "Tab opens: " + tab);
    }

    private static void CheckMain(Host host, Activation activation)
    {
        Check(ImGui.Selected == "Main" && ImGui.Tabs.SequenceEqual(["Main", "Advanced", "About"]), "Three tabs, Main first");
        Check(Shows("Simulations: 2 of 2 ready") && Shows("Fight A - 1 of 1 ready###Fight A") && Shows("Fight B - 1 of 1 ready###Fight B") && !Shows("First") && !Shows("Second")
            && Shows("1.2.3.4") && Shows("5.6.7.8"), "Main shows versions and each fight closed with its count");
        ImGui.Expand = "Fight A"; host.UiBuilder.Frame();
        Check(Shows("First") && !Shows("Second") && ImGui.Texts.Count(t => t == "Ready") == 1, "Opening a fight shows only its simulations");
        activation.States[1] = SimulationState.Paused; activation.PausedMessage = "Paused until SimBridge is updated for BossMod Reborn 9.9.9.9."; host.UiBuilder.Frame();
        Check(Shows("Simulations: 1 of 2 ready, 1 paused") && Shows(activation.PausedMessage) && ImGui.Texts.Contains("Paused") && ImGui.Texts.Contains("Ready")
            && Shows("Fight B - 0 of 1 ready, 1 paused###Fight B") && Shows("Second"), "A fight with a paused simulation opens by itself and is explained");
        ImGui.Expand = "Fight B"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(!Shows("Second") && Shows("Fight B - 0 of 1 ready, 1 paused###Fight B"), "A paused fight can be closed and stays closed");
        ImGui.Expand = "Fight B"; host.UiBuilder.Frame();
        activation.States = [SimulationState.Waiting, SimulationState.Waiting]; activation.PausedMessage = null; activation.Versions = false; host.UiBuilder.Frame();
        Check(Shows("Simulations: waiting for the compatibility check") && ImGui.Texts.Count(t => t == "Not checked yet") == 2 && ImGui.Texts.Count(t => t == "Waiting") == 2 && Shows("Fight A - Waiting###Fight A"), "A running check is shown as waiting");
        activation.Dispose(); activation.States = [SimulationState.Off, SimulationState.Off]; host.UiBuilder.Frame();
        Check(Shows("Simulations: off while the bridge is disabled") && ImGui.Texts.Count(t => t == "Not checked while disabled") == 2 && ImGui.Texts.Count(t => t == "Off") == 2 && Shows("Fight A - Off###Fight A"), "A disabled bridge shows everything off");
        activation.Enable(); activation.States = [SimulationState.Ready, SimulationState.Ready]; activation.Versions = true; host.UiBuilder.Frame();
    }

    private static void CheckAbout(Host host, Activation activation, Chat chat)
    {
        Open(host, "About");
        Check(Shows("SimBridge v0.9.9.1") && Shows("Developed by azazev") && Shows("not an official part") && Shows("Thank you for using SimBridge!") && Shows("completely optional"), "About shows version, author and support text");
        foreach (var (button, address) in new[] { ("Report a bug", "https://github.com/azazev/SimBridge/issues/new/choose"), ("Repository", "https://github.com/azazev/SimBridge"),
            ("Changelog", "https://github.com/azazev/SimBridge/blob/main/CHANGELOG.md"), ("Ko-fi", "https://ko-fi.com/azazev") })
        {
            ImGui.Press = button; host.UiBuilder.Frame(); host.UiBuilder.Frame();
            Check(host.OpenedFolder == address, "Link opens: " + button);
        }
        host.ThrowOpen = true; ImGui.Press = "Ko-fi"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(activation.Enabled && chat.Errors.Count == 1 && Shows("Could not open https://ko-fi.com/azazev"), "A link error is shown without stopping the bridge");
        host.ThrowOpen = false; host.OpenedFolder = null; ImGui.Press = "Ko-fi"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(!Shows("Could not open"), "Opening a link again clears the error");
        chat.Errors.Clear();
    }

    public static void Main()
    {
        var host = new Host();
        var commands = new FakeCommands();
        var chat = new Chat();
        var client = new FakeClient();
        var p = new Plugin(host, commands, chat, client, territory => territory == 2, host.OpenFolder);
        host.UiBuilder.Frame();
        var activation = Field<Activation>(p, "activation");
        Check(activation.Enabled && !Field<bool>(p, "windowOpen") && !Directory.Exists(Path.Combine(host.ConfigDirectory.FullName, "diagnostics")), "Default startup is armed, window closed, recording off");
        const string notice = "[SimBridge] Ready for supported simulations.";
        client.Enter(2); client.SignIn(); host.UiBuilder.Frame();
        Check(chat.Messages.Count == 0, "Login into an inn stays quiet (territory arrives first)");
        client.Enter(1); client.Enter(2); client.Enter(2); host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(chat.Messages.SequenceEqual([notice]), "One notice per real inn entry even with duplicate events");
        client.SignOut(); client.SignIn(); client.Enter(2); host.UiBuilder.Frame();
        Check(chat.Messages.Count == 1, "Login into an inn stays quiet (login arrives first)");
        client.Enter(1); client.Enter(2); activation.DependenciesReady = false; host.UiBuilder.Frame();
        activation.DependenciesReady = true; host.UiBuilder.Frame();
        Check(chat.Messages.Count == 1, "Late dependency recovery inside an inn stays quiet");
        client.Enter(1); client.Enter(2); host.UiBuilder.Frame();
        Check(chat.Messages.SequenceEqual([notice, notice]), "Re-entry can notify again");
        activation.DependenciesReady = false; activation.PausedNotice = "Paused until SimBridge is updated for BossMod Reborn 9.9.9.9.";
        client.Enter(1); client.Enter(2); host.UiBuilder.Frame();
        Check(chat.Messages.Count == 3 && chat.Messages[2] == "[SimBridge] " + activation.PausedNotice, "A paused bridge explains itself on inn entry");
        activation.DependenciesReady = true; activation.PausedNotice = null; chat.Messages.RemoveAt(2);
        Check(host.UiBuilder.Subscribers == 3, "Both Dalamud callbacks and Draw registered");
        Check(commands.Commands.ContainsKey("/simbridge") && !commands.Commands.ContainsKey("/anobridge"), "Only renamed command registered");
        host.UiBuilder.Main(); host.UiBuilder.Frame();
        Check(Field<bool>(p, "windowOpen"), "Main callback opens window");
        Check(ImGui.Title == "SimBridge v0.9.9.1###SimBridge" && !Field<bool>(p, "devMode") && ImGui.Buttons.Count == 0, "New title and diagnostics hidden by default");
        CheckMain(host, activation);
        CheckAbout(host, activation, chat);
        ImGui.Close = true; host.UiBuilder.Frame();
        Check(!Field<bool>(p, "windowOpen") && activation.Enabled, "Closing window keeps bridge armed");
        host.UiBuilder.Config(); host.UiBuilder.Frame();
        Check(Field<bool>(p, "windowOpen"), "Config callback opens same window");
        Open(host, "Main");
        ImGui.Toggle = "Enable bridge"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        client.Enter(1); client.Enter(2); host.UiBuilder.Frame();
        Check(chat.Messages.Count(x => x == notice) == 2, "Disabled bridge stays quiet on entry");
        Check(!activation.Enabled && host.Saved?.Enabled == false, "Toggle disables and persists");
        p.Dispose();
        Check(client.Subscribers == 0 && host.UiBuilder.Subscribers == 0 && commands.Commands.Count == 0, "Dispose unregisters all callbacks and command");
        p = new Plugin(host, commands, chat, client, territory => territory == 2, host.OpenFolder); host.UiBuilder.Frame();
        activation = Field<Activation>(p, "activation");
        Check(!activation.Enabled, "Reload respects disabled preference");
        commands.Send(""); host.UiBuilder.Frame();
        Check(Field<bool>(p, "windowOpen") && !Directory.Exists(Path.Combine(host.ConfigDirectory.FullName, "diagnostics")), "Bare command opens UI without creating a snapshot");
        commands.Send("enable"); host.UiBuilder.Frame();
        Check(activation.Enabled && host.Saved?.Enabled == true, "Command enable persists and updates same state");
        Check(!Shows("Dev mode"), "Main does not show the developer controls");
        Open(host, "Advanced");
        Check(Shows("Dev mode") && Shows("You don't need this to play") && ImGui.Buttons.Count == 0, "Advanced hides its tools until Dev mode is on");
        ImGui.Toggle = "Dev mode"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(Shows("Diagnostics stopped.") && !Shows("Diagnostics file:") && !Shows("Status file:"), "Dev mode starts without old file names");
        Check(ImGui.Buttons.Contains("Save status file") && Field<bool>(p, "devMode") && ImGui.Buttons.Contains("Start diagnostics") && ImGui.Buttons.Contains("Open diagnostics folder"), "Dev mode reveals both controls");
        ImGui.Press = "Open diagnostics folder"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(host.OpenedFolder == Path.Combine(host.ConfigDirectory.FullName, "diagnostics") && Directory.Exists(host.OpenedFolder), "Folder button creates and opens exact diagnostics directory before first log");
        Check(Field<StreamWriter?>(p, "output") == null && activation.Enabled, "Opening folder does not start diagnostics or disable bridge");
        ImGui.Press = "Start diagnostics"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        var path = Field<string>(p, "lastPath");
        Check(File.Exists(path) && Field<int>(p, "samples") == 1, "Diagnostics button starts a recording");
        Check(Shows("Recording: 1 samples (up to 5 minutes).") && Shows(path), "Recording progress and file are shown");
        ImGui.Press = "Stop diagnostics"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(Field<StreamWriter?>(p, "output") == null && activation.Enabled, "Stopping diagnostics leaves bridge enabled");
        using (var json = JsonDocument.Parse(File.ReadLines(path).First()))
            Check(json.RootElement.GetProperty("Bridge").GetProperty("Version").GetString() == "0.9.9.1", "Recorded version updated");
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        var statusFiles = Directory.GetFiles(Path.GetDirectoryName(path)!, "*.json").Length;
        ImGui.Press = "Save status file"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        var saved = Field<string>(p, "statusPath");
        Check(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.json").Length == statusFiles + 1 && File.Exists(saved) && Shows(saved) && Field<string>(p, "lastPath") == path
            && chat.Messages[^1].EndsWith("Snapshot: " + saved), "Status button saves the same file as the command and keeps the recording path");
        File.Delete(saved);
        Open(host, "Main");
        commands.Send("start"); host.UiBuilder.Frame();
        Check(ImGui.Selected == "Advanced", "Start selects the tab that shows the recording");
        path = Field<string>(p, "lastPath");
        ImGui.Toggle = "Dev mode"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(!Field<bool>(p, "devMode") && Field<StreamWriter?>(p, "output") == null && ImGui.Buttons.Count == 0 && activation.Enabled, "Dev mode off stops recording, hides controls and leaves bridge enabled");
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        commands.Send("start"); host.UiBuilder.Frame();
        Check(Field<bool>(p, "devMode") && Field<bool>(p, "windowOpen"), "Explicit start command reveals diagnostics");
        host.ThrowOpen = true;
        ImGui.Press = "Open diagnostics folder"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(activation.Enabled && Field<StreamWriter?>(p, "output") != null && Field<string?>(p, "folderError") != null && chat.Errors.Count == 1, "Explorer failure reports error without stopping bridge or recording");
        host.ThrowOpen = false;
        ImGui.Press = "Open diagnostics folder"; host.UiBuilder.Frame(); host.UiBuilder.Frame();
        Check(Field<string?>(p, "folderError") == null, "Folder retry clears error");
        chat.Errors.Clear(); commands.Send("stop"); host.UiBuilder.Frame();
        p.Dispose(); p = new Plugin(host, commands, chat, client, territory => territory == 2, host.OpenFolder); host.UiBuilder.Frame();
        activation = Field<Activation>(p, "activation");
        Check(activation.Enabled && !Field<bool>(p, "devMode") && Field<StreamWriter?>(p, "output") == null, "Reload preserves enabled preference but resets dev mode and recording");
        var blocked = host.ConfigDirectory; var errors = chat.Errors.Count;
        host.ConfigDirectory = new DirectoryInfo(Path.Combine(path, "not-a-folder"));
        commands.Send("status"); host.UiBuilder.Frame();
        Check(activation.Enabled && chat.Errors.Count == errors + 1 && Field<string?>(p, "statusError") != null, "A status file error is reported without stopping the bridge");
        host.ConfigDirectory = blocked; chat.Errors.Clear();
        commands.Send("status"); host.UiBuilder.Frame();
        Check(Field<string?>(p, "statusError") == null, "Saving again clears the error");
        Check(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.json").Length == 1, "Explicit status still produces JSON");
        commands.Send("start"); host.UiBuilder.Frame();
        Set(p, "nextSample", 0L); Set(p, "recordingEnds", 0L); host.UiBuilder.Frame();
        Check(Field<StreamWriter?>(p, "output") == null && Field<bool>(p, "windowOpen"), "Time limit stops recording while UI stays usable");
        commands.Send("start"); host.UiBuilder.Frame();
        Set(p, "samples", 599); Set(p, "nextSample", 0L); host.UiBuilder.Frame();
        Check(Field<StreamWriter?>(p, "output") == null, "600-sample limit retained");
        commands.Send("start"); host.UiBuilder.Frame();
        Probe.ThrowCapture = true;
        Set(p, "nextSample", 0L); host.UiBuilder.Frame();
        var degradedPath = Field<string>(p, "lastPath");
        using (var degraded = new StreamReader(new FileStream(degradedPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
            Check(activation.Enabled && Field<StreamWriter?>(p, "output") != null && degraded.ReadToEnd().Contains("DiagnosticError"),
                "Diagnostic interface failure preserves bridge status and recording");
        Probe.ThrowCapture = false;
        commands.Send("start"); Open(host, "Main"); ImGui.ThrowDraw = true; host.UiBuilder.Frame(); ImGui.ThrowDraw = false;
        Check(activation.Enabled && !Field<bool>(p, "windowOpen") && chat.Errors.Count == 1, "A drawing error closes the window and leaves the bridge running");
        chat.Errors.Clear();
        activation.ThrowOnTick = true; host.UiBuilder.Frame();
        Check(!activation.Enabled && Field<StreamWriter?>(p, "output") == null && chat.Errors.Count == 1, "Runtime error disables bridge and closes recording");
        activation.ThrowOnTick = false;
        p.Dispose();
        host.ThrowLoad = true;
        p = new Plugin(host, commands, chat, client, territory => territory == 2, host.OpenFolder); host.UiBuilder.Frame();
        Check(!Field<Activation>(p, "activation").Enabled && chat.Errors.Count == 2, "Unreadable config starts disabled with an error");
        p.Dispose(); host.ThrowLoad = false;
        p = new Plugin(host, commands, chat, client, territory => territory == 2, host.OpenFolder); host.UiBuilder.Frame();
        commands.Send("start"); host.UiBuilder.Frame();
        path = Field<string>(p, "lastPath"); p.Dispose();
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        Check(host.UiBuilder.Subscribers == 0 && commands.Commands.Count == 0, "Unload closes recording and detaches UI");
        Check(ImGui.Begins == ImGui.Ends && ImGui.Children == ImGui.ChildEnds && ImGui.Tables == ImGui.TableEnds && ImGui.Tables > 0,
            "ImGui windows, children and tables balanced including closed/collapsed windows and errors");
        Console.WriteLine("PASS 8/10: SimBridge command/title, Main/Advanced/About tabs, simulation states, links, saved settings, Dev mode visibility/stop/reload, folder creation/failure recovery, diagnostics limits and cleanup (offline host)");
    }
}

internal sealed class Host : IDalamudPluginInterface
{
    public UiBuilder UiBuilder { get; } = new();
    public DirectoryInfo ConfigDirectory { get; set; } = new(Path.Combine(Path.GetTempPath(), "AnoBossBridge-ui-tests-" + Guid.NewGuid().ToString("N")));
    public Plugin.Configuration? Saved;
    public bool ThrowLoad;
    public bool ThrowOpen;
    public string? OpenedFolder;
    public void OpenFolder(string path) { if (ThrowOpen) throw new IOException("test Explorer error"); OpenedFolder = path; }
    public object? GetPluginConfig() => ThrowLoad ? throw new IOException("test config error") : Saved == null ? null : JsonSerializer.Deserialize<Plugin.Configuration>(JsonSerializer.Serialize(Saved));
    public void SavePluginConfig(Dalamud.Configuration.IPluginConfiguration config) => Saved = JsonSerializer.Deserialize<Plugin.Configuration>(JsonSerializer.Serialize((Plugin.Configuration)config));
}
internal sealed class FakeClient : IClientState
{
    public bool IsLoggedIn { get; private set; }
    public uint TerritoryType { get; private set; }
    public event Action? Login;
    public event Action<int, int>? Logout;
    public event Action<uint>? TerritoryChanged;
    public int Subscribers => (Login?.GetInvocationList().Length ?? 0) + (Logout?.GetInvocationList().Length ?? 0)
        + (TerritoryChanged?.GetInvocationList().Length ?? 0);
    public void SignIn() { IsLoggedIn = true; Login?.Invoke(); }
    public void SignOut() { IsLoggedIn = false; Logout?.Invoke(0, 0); }
    public void Enter(uint territory) { TerritoryType = territory; TerritoryChanged?.Invoke(territory); }
}
internal sealed class FakeCommands : ICommandManager
{
    public Dictionary<string, CommandInfo> Commands { get; } = new();
    public bool AddHandler(string command, CommandInfo info) => Commands.TryAdd(command, info);
    public void RemoveHandler(string command) => Commands.Remove(command);
    public void Send(string args) => Commands["/simbridge"].Handler("/simbridge", args);
}
internal sealed class Chat : IChatGui
{
    public List<string> Errors { get; } = [];
    public List<string> Messages { get; } = [];
    public void Print(string text) => Messages.Add(text);
    public void PrintError(string text) => Errors.Add(text);
}
namespace Dalamud.Configuration { public interface IPluginConfiguration { int Version { get; set; } } }
namespace Dalamud.Plugin
{
    public interface IDalamudPlugin : IDisposable { }
    public interface IDalamudPluginInterface
    {
        UiBuilder UiBuilder { get; }
        DirectoryInfo ConfigDirectory { get; }
        object? GetPluginConfig();
        void SavePluginConfig(Dalamud.Configuration.IPluginConfiguration config);
    }
    public sealed class UiBuilder
    {
        public bool DisableAutomaticUiHide { get; set; }
        public event Action? Draw;
        public event Action? OpenMainUi;
        public event Action? OpenConfigUi;
        public int Subscribers => (Draw?.GetInvocationList().Length ?? 0) + (OpenMainUi?.GetInvocationList().Length ?? 0) + (OpenConfigUi?.GetInvocationList().Length ?? 0);
        public void Frame() { ImGui.Buttons.Clear(); ImGui.Texts.Clear(); ImGui.Tabs.Clear(); Draw?.Invoke(); }
        public void Main() => OpenMainUi?.Invoke();
        public void Config() => OpenConfigUi?.Invoke();
    }
}
namespace Dalamud.Plugin.Services
{
    public interface IClientState
    {
        bool IsLoggedIn { get; }
        uint TerritoryType { get; }
        event Action? Login;
        event Action<int, int>? Logout;
        event Action<uint>? TerritoryChanged;
    }
    public interface IDataManager { Sheet<T> GetExcelSheet<T>() where T : struct; }
    public sealed class Sheet<T> where T : struct { public T? GetRowOrDefault(uint id) => null; }
    public interface ICommandManager
    {
        Dictionary<string, CommandInfo> Commands { get; }
        bool AddHandler(string command, CommandInfo info);
        void RemoveHandler(string command);
    }
    public interface IChatGui { void Print(string text); void PrintError(string text); }
}
namespace Lumina.Excel.Sheets
{
    public readonly struct TerritoryType { public IntendedUse TerritoryIntendedUse => default; }
    public readonly struct IntendedUse { public uint RowId => 0; }
}
namespace Dalamud.Game.Command
{
    public sealed class CommandInfo(Action<string, string> handler)
    {
        public Action<string, string> Handler { get; } = handler;
        public string HelpMessage { get; set; } = "";
    }
}
namespace Dalamud.Bindings.ImGui
{
    public enum ImGuiCond { FirstUseEver, Once }
    [Flags] public enum ImGuiTableFlags { None }
    [Flags] public enum ImGuiTableColumnFlags { None, WidthStretch, WidthFixed }
    public static class ImGui
    {
        public static bool Close;
        public static string? Toggle, Title;
        public static string? Press;
        public static List<string> Buttons { get; } = [];
        public static int Begins, Ends, Children, ChildEnds, Tables, TableEnds;
        public static List<string> Texts { get; } = [];
        public static List<string> Tabs { get; } = [];
        public static string? Select, Selected;
        public static bool ThrowDraw;
        public static void SetNextWindowSize(System.Numerics.Vector2 size, ImGuiCond condition) { }
        public static bool Begin(string name, ref bool open) { Title = name; ++Begins; if (Close) { open = false; Close = false; return false; } return true; }
        public static void End() => ++Ends;
        public static bool Checkbox(string label, ref bool value) { Texts.Add(label); if (Toggle != label) return false; Toggle = null; value = !value; return true; }
        public static bool Button(string label) { Buttons.Add(label); if (Press != label) return false; Press = null; return true; }
        public static bool BeginChild(string id, System.Numerics.Vector2 size, bool border) { ++Children; return true; }
        public static void EndChild() => ++ChildEnds;
        public static bool BeginTable(string id, int columns, ImGuiTableFlags flags = ImGuiTableFlags.None) { ++Tables; return true; }
        public static void EndTable() => ++TableEnds;
        // Like ImGui: Once only applies until the header has a stored state; a click toggles and stores it.
        private static readonly Dictionary<string, bool> headers = [];
        private static bool? nextOpen;
        public static string? Expand;
        public static void SetNextItemOpen(bool open, ImGuiCond cond) => nextOpen = open;
        public static bool CollapsingHeader(string label)
        {
            Texts.Add(label);
            var id = label[(label.IndexOf("###") + 3)..];
            if (nextOpen is { } open) headers.TryAdd(id, open);
            nextOpen = null;
            if (Expand == id) { headers[id] = !headers.GetValueOrDefault(id); Expand = null; }
            return headers.GetValueOrDefault(id);
        }
        public static void TableSetupColumn(string label, ImGuiTableColumnFlags flags = ImGuiTableColumnFlags.None, float width = 0) { }
        public static bool TableNextColumn() => ThrowDraw ? throw new InvalidOperationException("test drawing error") : true;
        public static bool Selectable(string label, bool selected) { Tabs.Add(label); if (selected) Selected = label; if (Select != label) return false; Select = null; return true; }
        public static void SameLine(float offset = 0) { }
        public static void Spacing() { }
        public static void TextUnformatted(string text) => Texts.Add(text);
        public static void TextDisabled(string text) => Texts.Add(text);
        public static void TextColored(System.Numerics.Vector4 color, string text) => Texts.Add(text);
        public static void TextWrapped(string text) => Texts.Add(text);
        public static void Separator() { }
    }
}
namespace Dalamud.Interface.Utility { public static class ImGuiHelpers { public static float GlobalScale => 1; } }
namespace AnoBossBridge
{
    internal enum SimulationState { Off, Waiting, Ready, Paused }
    internal sealed record SimulationRow(string Fight, string Name, SimulationState State);
    internal sealed class Activation : IDisposable
    {
        public Activation(Func<string, object?> find, Action<string> say) { }
        public bool Enabled { get; private set; }
        public bool DependenciesReady = true;
        public bool ReadyForSimulations => Enabled && DependenciesReady;
        public string? PausedNotice;
        public string? InnNotice => !Enabled ? null : DependenciesReady ? "Ready for supported simulations." : PausedNotice;
        public bool ThrowOnTick;
        public string Status => Enabled ? "Armed" : "Disabled";
        public object? RoleDiagnostics => null; public object? ExaflaresDiagnostics => null;
        public bool Versions = true;
        public string? BossVersion => Versions ? "1.2.3.4" : null;
        public string? AnoVersion => Versions ? "5.6.7.8" : null;
        public string? PausedMessage;
        public SimulationState[] States = [SimulationState.Ready, SimulationState.Ready];
        public IReadOnlyList<SimulationRow> Simulations => [new("Fight A", "First", States[0]), new("Fight B", "Second", States[1])];
        public object? WarmupDiagnostics => null; public object? ConnectDiagnostics => null;
        public object? LockDiagnostics => null; public object? CompatibilityDiagnostics => null;
        public void Enable() => Enabled = true;
        public void Tick() { if (ThrowOnTick) throw new InvalidOperationException("test runtime error"); }
        public void Dispose() => Enabled = false;
    }
    internal sealed class Probe : IDisposable
    {
        public static bool ThrowCapture;
        public Probe(Func<string, object?> find) { }
        public object Capture(object bridge) => ThrowCapture ? throw new MissingMemberException("Injected diagnostic interface change") : new { Bridge = bridge };
        public void Dispose() { }
    }
}




