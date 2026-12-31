using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Roxyz0501.Dalamud.CommonUi;

namespace ScreenshotSorter;

public sealed class Plugin : IDalamudPlugin
{
    // Screenshot routing has no external plugin dependencies.
    private static readonly PluginDependency[] Dependencies = [];
    private const string Command = "/screenshotsorter";
    private readonly StandardPluginCommands commandsTab = new(
        new PluginCommand(Command, new InfoText(
            Loc.Get("en", "Command"), Loc.Get("ja", "Command"), Loc.Get("de", "Command"),
            Loc.Get("fr", "Command"), Loc.Get("ko", "Command"), Loc.Get("zh-Hans", "Command"),
            Loc.Get("zh-Hant", "Command"))));
    private readonly StandardPluginInfo info = new(Dependencies);
    private readonly IDalamudPluginInterface pi;
    private readonly ICommandManager commands;
    private readonly IFramework framework;
    private readonly IClientState client;
    private readonly IGameGui gui;
    private readonly IGameInteropProvider interop;
    private readonly IPluginLog log;
    private readonly ConfigurationStore settings;
    private readonly LocalizedFonts fonts;
    private readonly MoveQueue moves;
    private readonly CancellationTokenRegistration shutdown, unloading;
    private readonly object lifecycleGate = new();
    private ScreenShotObserver? observer;
    private bool open, disposed, stopping;
    private string destination, status = "Ready", lastFile = "";
    private int moved;

    public Plugin(IDalamudPluginInterface pi, ICommandManager commands, IFramework framework, IClientState client,
        IGameGui gui, IGameInteropProvider interop, IGameLifecycle lifecycle, IPluginLog log)
    {
        this.pi = pi; this.commands = commands; this.framework = framework; this.client = client;
        this.gui = gui; this.interop = interop; this.log = log;
        settings = new(pi.ConfigFile.FullName, (key, ex) => log.Warning(ex, "Screenshot Sorter: {Status}", key));
        Dalamud.Game.ClientLanguage? language;
        try { language = client.ClientLanguage; } catch { language = null; }
        var resolved = Loc.Resolve(settings.Value.Language, language, pi.UiLanguage);
        if (settings.Value.Language != resolved) settings.Edit(c => c.Language = resolved);
        destination = settings.Value.Destination;
        fonts = new(pi.UiBuilder.FontAtlas, Loc.Codes.Select(commandsTab.GetFontText));
        moves = new(ex => log.Warning(ex, "Screenshot Sorter move stopped; original retained"));
        commands.AddHandler(Command, new CommandInfo((_, _) => Open()) { HelpMessage = T("Command") });
        pi.UiBuilder.Draw += Draw; pi.UiBuilder.OpenMainUi += Open; pi.UiBuilder.OpenConfigUi += Open;
        framework.Update += Update; client.Logout += Logout;
        shutdown = lifecycle.GameShuttingDownToken.Register(Stop);
        unloading = lifecycle.DalamudUnloadingToken.Register(Stop);
        if (settings.Value.Enabled) StartObserver();
    }
    private string T(string key) => Loc.Get(settings.Value.Language, key);
    private void Open() => open = true;
    private void Logout(int _, int __) => settings.Flush();
    private void StartObserver()
    {
        if (observer is not null || stopping) return;
        try
        {
            Paths.NormalizeDestination(settings.Value.Destination);
            observer = new(interop, client, gui, () => (settings.Value.Enabled, settings.Value.Destination),
                request => { if (!moves.Enqueue(request)) status = "QueueFull"; }, key => status = key, log);
            status = "Ready";
        }
        catch (Exception ex) { status = "StartFailed"; log.Warning(ex, "Screenshot Sorter observer unavailable"); }
    }
    private void Update(IFramework _)
    {
        if (disposed || stopping) return;
        observer?.Poll(); settings.Tick();
        while (moves.TryResult(out var result)) { status = result!.Status; lastFile = result.File; if (result.Status == "Moved") moved++; }
    }
    private void Draw()
    {
        if (!open || disposed) return;
        using var font = fonts.Push(settings.Value.Language);
        ImGui.SetNextWindowSize(new Vector2(770, 500), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Screenshot Sorter###ScreenshotSorter", ref open))
        {
            if (ImGui.BeginTabBar("Tabs"))
            {
                StandardPluginTabs.DrawStandardTrailingTabs(T("Settings"), "Settings", DrawSettings, T("Language"), DrawLanguage,
                    T("Support"), () => StandardPluginTabs.DrawSupportContent(T("SupportHeading"), T("SupportBody"), T("Recipient"), T("SupportButton")),
                    StandardPluginInfo.Title(settings.Value.Language ?? "en"), Dependencies.Length > 0 ? DrawInfo : null,
                    commandsLabel: StandardPluginCommands.Title(settings.Value.Language ?? "en"),
                    drawCommands: DrawCommands);
                ImGui.EndTabBar();
            }
        }
        ImGui.End();
    }
    private void DrawCommands() => commandsTab.Draw(settings.Value.Language ?? "en");
    private void DrawInfo() => info.Draw(pi, settings.Value.Language ?? "en");
    private void DrawSettings()
    {
        ImGui.TextWrapped(T("Explanation")); ImGui.Spacing();
        ImGui.TextWrapped(T("Destination")); ImGui.SetNextItemWidth(-1);
        ImGui.InputText("###Destination", ref destination, 2048);
        ImGui.TextWrapped(T("PathHelp"));
        if (ImGui.Button(T("Apply") + "###Apply"))
        {
            try
            {
                var normalized = Paths.NormalizeDestination(destination); settings.Edit(c => c.Destination = normalized); destination = normalized;
                if (settings.Value.Enabled && observer is null) StartObserver(); else status = "Ready";
            }
            catch { status = "InvalidPath"; }
        }
        var enabled = settings.Value.Enabled;
        if (ImGui.Checkbox(T("Enabled") + "###Enabled", ref enabled))
        {
            try
            {
                if (enabled) { var normalized = Paths.NormalizeDestination(destination); settings.Edit(c => c.Destination = normalized); destination = normalized; }
                settings.Edit(c => c.Enabled = enabled);
                if (enabled) StartObserver(); else { observer?.Dispose(); observer = null; status = "Disabled"; }
            }
            catch { status = "InvalidPath"; }
        }
        ImGui.Separator();
        ImGui.TextWrapped(T("Status") + ": " + T(moves.Stopped ? "MoveFailed" : !settings.Value.Enabled && status == "Ready" ? "Disabled" : status));
        ImGui.TextWrapped(T("Count") + ": " + moved);
        if (lastFile.Length != 0) ImGui.TextWrapped(lastFile);
        if (settings.Notice.Length != 0) ImGui.TextWrapped(T(settings.Notice));
        if (ImGui.Button(T("Resume") + "###Resume"))
        {
            settings.Retry(); moves.Resume(); observer?.Dispose(); observer = null;
            if (settings.Value.Enabled) StartObserver();
        }
        ImGui.TextWrapped(T("ResumeHelp")); ImGui.Spacing(); ImGui.TextWrapped(T("Scope"));
    }
    private void DrawLanguage()
    {
        var changed = StandardPluginTabs.DrawLanguageSelector(T("Language"), T("LanguageHelp"), settings.Value.Language ?? "en");
        if (changed is not null) settings.Edit(c => c.Language = changed);
    }
    private void Stop()
    {
        lock (lifecycleGate)
        {
            if (stopping) return; stopping = true;
            observer?.Dispose(); observer = null; moves.Dispose(); settings.Flush();
        }
    }
    public void Dispose()
    {
        if (disposed) return;
        pi.UiBuilder.Draw -= Draw; pi.UiBuilder.OpenMainUi -= Open; pi.UiBuilder.OpenConfigUi -= Open;
        framework.Update -= Update; client.Logout -= Logout; commands.RemoveHandler(Command);
        shutdown.Dispose(); unloading.Dispose(); Stop(); settings.Dispose(); fonts.Dispose(); disposed = true;
    }
}
