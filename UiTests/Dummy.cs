using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ScreenshotSorter;
public unsafe class Dummy : DispatchProxy
{
    public static Dictionary<string, Delegate?> Events = new();
    public static CancellationTokenSource Shutdown = new(), Unloading = new();
    public static object? Config;
    public static string CacheDirectory = "";
    public static int SaveCount, CatalogReads, CommandReads, InstallerOpens;
    public static string Executed = "";
    public static int Executions;
    public static Dictionary<string, IReadOnlyCommandInfo> Commands = new() { ["/example"] = new CommandInfo((command, args) => { Executions++; Executed = command + (args.Length > 0 ? " " + args : ""); }) { HelpMessage = "/example stop - Stop the task\n/example start <name> - Start a task" } };
    public static List<ImFontPtr> Fonts = [];
    public static List<GCHandle> Pins = [];
    public ImFontPtr Font;
    public string Id = "";
    static IExposedPlugin Exposed(string id)
    {
        var value = DispatchProxy.Create<IExposedPlugin, Dummy>(); ((Dummy)(object)value).Id = id; return value;
    }
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.Name.StartsWith("add_")) { var key = method.Name[4..]; Events[key] = Delegate.Combine(Events.GetValueOrDefault(key), (Delegate)args![0]!); return null; }
        if (method.Name.StartsWith("remove_")) { var key = method.Name[7..]; Events[key] = Delegate.Remove(Events.GetValueOrDefault(key), (Delegate)args![0]!); return null; }
        switch (method.Name)
        {
            case "get_GameShuttingDownToken": return Shutdown.Token;
            case "OpenPluginInstallerTo": InstallerOpens++; return true;
            case "get_DalamudUnloadingToken": return Unloading.Token;
            case "GetPluginConfig": return Config;
            case "get_ConfigFile": return new FileInfo(Path.Combine(CacheDirectory, "ScreenshotSorter.json"));
            case "GetPluginConfigDirectory": return CacheDirectory;
            case "get_AssemblyLocation": return new FileInfo(typeof(Plugin).Assembly.Location);
            case "GetFromFile": return DispatchProxy.Create(method.ReturnType, typeof(Dummy));
            case "get_InstalledPlugins": CatalogReads++; return new[] { Exposed("ExampleTools"), Exposed("StoppedTools"), Exposed("ScreenshotSorter") };
            case "GetPlugin": return Exposed((Assembly)args![0]! == typeof(Plugin).Assembly ? "ScreenshotSorter" : "ExampleTools");
            case "get_InternalName": return Id;
            case "get_Version": return new Version(1,0,0,0);
            case "get_Name": return Id == "ExampleTools" ? "Example Tools" : Id == "StoppedTools" ? "Stopped Tools" : "Command Atlas";
            case "get_IsLoaded": return Id != "StoppedTools";
            case "get_Manifest": var manifest = DispatchProxy.Create(method.ReturnType, typeof(Dummy)); ((Dummy)manifest).Id = Id; return manifest;
            case "get_Description": return Id == "ScreenshotSorter" ? "Browse and copy commands grouped by plugin." : "Example plugin description / プラグインの説明";
            case "get_Commands": CommandReads++; return new ReadOnlyDictionary<string, IReadOnlyCommandInfo>(Commands);
            case "ProcessCommand": var split = ((string)args![0]!).Split(' ', 2); if (!Commands.TryGetValue(split[0], out var info)) return false; info.Handler(split[0], split.Length > 1 ? split[1] : ""); return true;
            case "SavePluginConfig": SaveCount++; return null;
            case "AddHandler": return Commands.TryAdd((string)args![0]!, (CommandInfo)args[1]!);
            case "RemoveHandler": return Commands.Remove((string)args![0]!);
            case "get_UiBuilder": case "get_FontAtlas": return DispatchProxy.Create(method.ReturnType, typeof(Dummy));
            case "get_BuildStep": return FontAtlasBuildStep.PreBuild;
            case "NewDelegateFontHandle":
                var toolkit = DispatchProxy.Create<IFontAtlasBuildToolkitPreBuild, Dummy>();
                ((FontAtlasBuildStepDelegate)args![0]!)(toolkit);
                var handle = DispatchProxy.Create<IFontHandle, Dummy>(); ((Dummy)(object)handle).Font = Fonts.Last(); return handle;
            case "AddDalamudAssetFont":
                var safe = (SafeFontConfig)args![1]!;
                var pin = GCHandle.Alloc(safe.GlyphRanges, GCHandleType.Pinned); Pins.Add(pin);
                var native = ImGui.ImFontConfig();
                native.FontDataOwnedByAtlas = true; native.OversampleH = 2; native.OversampleV = 1; native.RasterizerMultiply = 1; native.GlyphMaxAdvanceX = float.MaxValue; native.FontNo = safe.FontNo;
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher/dalamudAssets/dev/UIRes/NotoSansCJK-Regular.ttc");
                var font = ImGui.GetIO().Fonts.AddFontFromFileTTF(path, safe.SizePx, native, (ushort*)pin.AddrOfPinnedObject());
                native.Destroy(); Fonts.Add(font); return font;
            case "Push": ImGui.PushFont(Font); return new PopFont();
        }
        return method.ReturnType == typeof(void) ? null : method.ReturnType.IsValueType ? Activator.CreateInstance(method.ReturnType) : null;
    }
    private sealed class PopFont : IDisposable { public void Dispose() => ImGui.PopFont(); }
}
