using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoBossBridge;

// The SimBridge window. It only shows SimBridge's own state and queues actions; it never touches BossMod.
public sealed partial class Plugin
{
    private const string VersionText = "0.9.9.1";
    private enum Tab { Main, Advanced, About }
    private static readonly Vector4 ReadyColor = new(0.45f, 0.85f, 0.5f, 1), PausedColor = new(1, 0.7f, 0.3f, 1);
    private static readonly Dictionary<string, string> Links = new()
    {
        ["open-bug-report"] = "https://github.com/azazev/SimBridge/issues/new/choose",
        ["open-repository"] = "https://github.com/azazev/SimBridge",
        ["open-changelog"] = "https://github.com/azazev/SimBridge/blob/main/CHANGELOG.md",
        ["open-kofi"] = "https://ko-fi.com/azazev"
    };
    private Tab tab;
    private string? statusPath, statusError, linkError;

    private void DrawWindow()
    {
        if (!windowOpen) return;
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.SetNextWindowSize(new Vector2(640, 460) * scale, ImGuiCond.FirstUseEver);
        // The ID after ### also names the saved size. It changed in 0.9.8 so the new default size applies to everyone.
        var visible = ImGui.Begin($"SimBridge v{VersionText}###SimBridge", ref windowOpen);
        try
        {
            if (!visible) return;
            Child("tabs", new Vector2(120 * scale, 0), true, () =>
            {
                foreach (var item in Enum.GetValues<Tab>())
                    if (ImGui.Selectable(item.ToString(), tab == item)) tab = item;
            });
            ImGui.SameLine();
            Child("content", Vector2.Zero, false, tab switch
            {
                Tab.Advanced => DrawAdvanced,
                Tab.About => DrawAbout,
                _ => DrawMain
            });
        }
        finally { ImGui.End(); }
    }

    private static void Child(string id, Vector2 size, bool border, Action draw)
    {
        // Like Begin/End, EndChild is required even when BeginChild returns false.
        var visible = ImGui.BeginChild(id, size, border);
        try { if (visible) draw(); }
        finally { ImGui.EndChild(); }
    }

    private void DrawMain()
    {
        var enabled = activation.Enabled;
        if (ImGui.Checkbox("Enable bridge", ref enabled)) actions.Enqueue(enabled ? "enable" : "disable");
        ImGui.TextWrapped("Remembers your choice on restart. Start a fresh AnoMech run after enabling.");
        ImGui.Separator();
        var unknown = activation.Enabled ? "Not checked yet" : "Not checked while disabled";
        Row("Status", activation.Status);
        Row("BossMod Reborn", activation.BossVersion ?? unknown);
        Row("AnoMech", activation.AnoVersion ?? unknown);
        ImGui.Separator();
        var rows = activation.Simulations;
        ImGui.TextWrapped(Summary(rows));
        if (activation.PausedMessage is { } paused) ImGui.TextWrapped(paused);
        ImGui.Spacing();
        foreach (var fight in rows.GroupBy(r => r.Fight)) DrawFight(fight.Key, fight.ToArray());
    }

    private static void Row(string label, string value)
    {
        ImGui.TextUnformatted(label);
        ImGui.SameLine(130 * ImGuiHelpers.GlobalScale);
        ImGui.TextWrapped(value);
    }

    private static string Summary(IReadOnlyList<SimulationRow> rows)
    {
        if (rows.All(r => r.State == SimulationState.Off)) return "Simulations: off while the bridge is disabled";
        if (rows.All(r => r.State == SimulationState.Waiting)) return "Simulations: waiting for the compatibility check";
        return "Simulations: " + Count(rows);
    }

    private static string Count(IReadOnlyList<SimulationRow> rows)
    {
        if (rows.All(r => r.State is SimulationState.Off or SimulationState.Waiting)) return rows[0].State.ToString();
        var paused = rows.Count(r => r.State == SimulationState.Paused);
        return $"{rows.Count - paused} of {rows.Count} ready" + (paused == 0 ? "" : $", {paused} paused");
    }

    private static void DrawFight(string name, IReadOnlyList<SimulationRow> rows)
    {
        // Closed by default so the list stays short; the header already says how many are ready. A fight with a
        // paused simulation opens by itself once, unless the player already opened or closed it.
        if (rows.Any(r => r.State == SimulationState.Paused)) ImGui.SetNextItemOpen(true, ImGuiCond.Once);
        if (!ImGui.CollapsingHeader($"{name} - {Count(rows)}###{name}")) return;
        if (!ImGui.BeginTable(name, 2)) return;
        try
        {
            ImGui.TableSetupColumn("name", ImGuiTableColumnFlags.WidthFixed, 230 * ImGuiHelpers.GlobalScale);
            ImGui.TableSetupColumn("state", ImGuiTableColumnFlags.WidthStretch);
            foreach (var row in rows)
            {
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(row.Name);
                ImGui.TableNextColumn();
                // The state is always written out; color is only extra.
                if (row.State == SimulationState.Ready) ImGui.TextColored(ReadyColor, "Ready");
                else if (row.State == SimulationState.Paused) ImGui.TextColored(PausedColor, "Paused");
                else ImGui.TextDisabled(row.State.ToString());
            }
        }
        finally { ImGui.EndTable(); }
    }

    private void DrawAdvanced()
    {
        var showTools = devMode;
        if (ImGui.Checkbox("Dev mode", ref showTools)) actions.Enqueue(showTools ? "dev-on" : "dev-off");
        ImGui.TextWrapped("Shows the status and recording tools for bug reports. You don't need this to play.");
        if (!showTools) return;
        ImGui.Separator();
        ImGui.TextDisabled("Status");
        if (ImGui.Button("Save status file")) actions.Enqueue("status");
        ImGui.TextWrapped("Same as /simbridge status.");
        if (statusPath != null) ImGui.TextWrapped($"Status file:\n{statusPath}");
        if (statusError != null) ImGui.TextWrapped(statusError);
        ImGui.Separator();
        ImGui.TextDisabled("Diagnostics");
        if (ImGui.Button(output == null ? "Start diagnostics" : "Stop diagnostics"))
            actions.Enqueue(output == null ? "start" : "stop");
        ImGui.TextWrapped(output == null ? "Diagnostics stopped." : $"Recording: {samples} samples (up to 5 minutes).");
        if (lastPath != null) ImGui.TextWrapped($"Diagnostics file:\n{lastPath}");
        ImGui.Separator();
        if (ImGui.Button("Open diagnostics folder")) actions.Enqueue("folder");
        if (folderError != null) ImGui.TextWrapped(folderError);
    }

    private void DrawAbout()
    {
        ImGui.TextUnformatted($"SimBridge v{VersionText}");
        ImGui.TextUnformatted("Developed by azazev");
        ImGui.TextWrapped("Shows BossMod Reborn's guidance inside supported AnoMech simulations.");
        ImGui.TextWrapped("Experimental and independent: not an official part of AnoMech or BossMod Reborn.");
        ImGui.Separator();
        ImGui.TextDisabled("Report a problem");
        ImGui.TextWrapped("The form asks for a status file. Type /simbridge status, or turn on Dev mode in Advanced. Review the file before sharing it.");
        LinkButton("Report a bug", "open-bug-report");
        ImGui.Separator();
        ImGui.TextDisabled("Links");
        LinkButton("Repository", "open-repository");
        ImGui.SameLine();
        LinkButton("Changelog", "open-changelog");
        ImGui.Separator();
        ImGui.TextDisabled("Support development");
        ImGui.TextWrapped("Thank you for using SimBridge! I hope it helps your practice.");
        ImGui.TextWrapped("If you'd like to support its development, a Ko-fi is always appreciated. It's completely optional, and every feature stays free for everyone.");
        LinkButton("Ko-fi", "open-kofi");
        if (linkError != null) ImGui.TextWrapped(linkError);
    }

    private void LinkButton(string label, string action)
    {
        if (ImGui.Button(label)) actions.Enqueue(action);
    }

    private void OpenLink(string address)
    {
        try
        {
            open(address);
            linkError = null;
        }
        catch (Exception e)
        {
            linkError = $"Could not open {address}: {e.GetBaseException().Message}";
            chat.PrintError($"[SimBridge] {linkError}");
        }
    }

    // A file error here must not stop the bridge.
    private void SaveStatus()
    {
        try
        {
            using var snapshot = new Probe(FindPlugin);
            var path = NewPath("json");
            File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(Capture(snapshot),
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            statusPath = path;
            statusError = null;
            Say($"Bridge: {activation.Status}. Snapshot: {path}");
        }
        catch (Exception e)
        {
            statusError = $"Could not save the status file: {e.GetBaseException().Message}";
            chat.PrintError($"[SimBridge] {statusError}");
        }
    }
}
