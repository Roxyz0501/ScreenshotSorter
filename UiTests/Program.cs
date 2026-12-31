using System.Reflection;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Photo;
using FFXIVClientStructs.FFXIV.Client.System.File;
using ScreenshotSorter;
using Roxyz0501.Dalamud.CommonUi;

unsafe class Program
{
    private static string? copied;
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void CaptureCopy(void* user, byte* text) => copied = Marshal.PtrToStringUTF8((nint)text);

    static T Stub<T>() where T : class => DispatchProxy.Create<T, Dummy>();
    static void Main(string[] args)
    {
        var checks = 0;
        void Check(bool ok, string description) { checks++; if (!ok) throw new Exception(description); }
        var output = Path.GetFullPath(args[0]); Directory.CreateDirectory(output);
        Dummy.CacheDirectory = Path.Combine(output, "config-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Dummy.CacheDirectory);
        File.WriteAllText(Path.Combine(Dummy.CacheDirectory, "ScreenshotSorter.json"), "{\"Version\":1,\"Language\":\"ja\",\"Enabled\":false,\"Destination\":\"\"}");
        Check(Marshal.OffsetOf<ScreenShot>("ScreenShotLocation").ToInt32() == 0x78, "installed SDK screenshot path offset");
        Check(sizeof(FileAccessPath) == 0x210 && sizeof(ScreenShot) == 0x288, "installed SDK native sizes");
        var fake = (ScreenShot*)NativeMemory.AllocZeroed((nuint)sizeof(ScreenShot));
        try
        {
            ((FileAccessPath*)((byte*)fake + 0x78))->BufferString = "E:\\Example\\ffxiv_20261104.png";
            Check(ScreenShotObserver.ReadPath(fake) == "E:\\Example\\ffxiv_20261104.png", "native completed filename read");
        }
        finally { NativeMemory.Free(fake); }
        foreach (var code in Loc.Codes) Check(Loc.Resolve(code, Dalamud.Game.ClientLanguage.Japanese, "de") == code, "saved language retained");
        Check(Loc.Resolve(null, Dalamud.Game.ClientLanguage.Japanese, "de") == "ja", "game language priority");
        foreach (var pair in new[] { ("ja-JP","ja"), ("en-US","en"), ("de-DE","de"), ("fr-FR","fr"), ("ko-KR","ko"), ("zh-CN","zh-Hans"), ("zh-TW","zh-Hant"), ("zh-Hans-SG","zh-Hans"), ("zh_Hant_HK","zh-Hant") })
            Check(Loc.Normalize(pair.Item1) == pair.Item2, "language region " + pair.Item1);
        Check(Loc.Resolve(null, null, "zh") == "en", "ambiguous Chinese fallback");
        Check(Loc.Resolve("auto", null, "ko-KR") == "ko", "legacy auto migration");
        ImGui.CreateContext(); var io = ImGui.GetIO(); io.IniFilename = null; io.DisplaySize = new(1440, 900); io.DeltaTime = 1f / 60; io.ConfigInputTrickleEventQueue = false;
        using (var plugin = new Plugin(Stub<IDalamudPluginInterface>(), Stub<ICommandManager>(), Stub<IFramework>(), Stub<IClientState>(), Stub<IGameGui>(), Stub<IGameInteropProvider>(), Stub<IGameLifecycle>(), Stub<IPluginLog>()))
        {
            var type = typeof(Plugin);
            object? Invoke(string name, params object?[] values) => type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(plugin, values);
            var store = (ConfigurationStore)type.GetField("settings", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            if (args.Contains("--measure")) Measurements.Run(plugin, output);
            io.Handle->SetClipboardTextFn = (void*)(delegate* unmanaged[Cdecl]<void*, byte*, void>)&CaptureCopy;
            var commands = (StandardPluginCommands)type.GetField("commandsTab", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            var glyphText = Loc.FontText + string.Concat(Loc.Codes.Select(commands.GetFontText));
            io.Fonts.Build();
            foreach (var font in Dummy.Fonts) foreach (var c in glyphText.Distinct().Where(c => !char.IsControl(c))) Check(font.FindGlyphNoFallback(c) != null, "missing glyph " + c);
            var textures = new Dictionary<ulong, (nint, int, int)>();
            for (var i = 0; i < io.Fonts.Textures.Size; i++)
            {
                byte* pixels; int w = 0, h = 0, bpp = 0; io.Fonts.GetTexDataAsRGBA32(i, &pixels, &w, &h, &bpp);
                io.Fonts.SetTexID(i, new ImTextureID((ulong)i + 1)); textures[(ulong)i + 1] = ((nint)pixels, w, h);
            }
            void Frame() { ImGui.NewFrame(); Invoke("Draw"); ImGui.Render(); }
            void Click(float x, float y) { io.AddMousePosEvent(x, y); Frame(); io.AddMouseButtonEvent(0, true); Frame(); io.AddMouseButtonEvent(0, false); Frame(); }
            Dummy.Commands["/screenshotsorter"].Handler("/screenshotsorter", "");
            foreach (var code in Loc.Codes)
            {
                store.Value.Language = code; Frame(); Frame(); Check(ImGui.GetDrawData().TotalVtxCount > 0, "render " + code);
                Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, code + ".bmp"));
            }
            store.Value.Language = "ja"; Frame(); Frame();
            // Test actual settings buttons: invalid destination must not enable observation.
            Click(140, 267); Frame();
            Check(store.Value.Enabled == false, "invalid empty destination remains disabled");
            Check((string)type.GetField("status", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)! == "InvalidPath", "invalid destination feedback");
            Click(130, 103); Frame(); Frame(); Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "commands.bmp"));
            Check(copied == null, "opening the tab does not copy");
            foreach (var code in Loc.Codes)
            {
                store.Value.Language = code; Frame(); Frame();
                Check(commands.GetFontText(code).Contains(Loc.Get(code, "Command")), "localized description " + code);
                Check((string)typeof(StandardPluginCommands).GetField("layoutLanguage", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(commands)! == code, "selected commands tab " + code);
                Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "commands-" + code + ".bmp"));
            }
            store.Value.Language = "ja"; Frame(); Frame();
            Click(780, 150);
            Check(copied == "/screenshotsorter", "copy literal slash command to isolated clipboard");
            Click(190, 103); Frame(); Frame(); Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "language.bmp"));
            Click(240, 103); Frame(); Frame(); Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "support.bmp"));
            Click(82, 103); Frame();
            for (var i = 0; i < 120; i++) { Invoke("Update", Stub<IFramework>()); Frame(); }
            Check(Dummy.CatalogReads == 0, "zero dependencies never query installed plugins across settings/language/support frames");
            Check(Dummy.InstallerOpens == 0, "zero dependencies never open the installer");
            Check(store.Writes == 0, "viewing and idle update cause no writes");
            store.Edit(c => c.Language = "de"); Check(store.Writes == 0, "language save deferred");
            Dummy.Events["Logout"]!.DynamicInvoke(0, 0); Check(store.Writes == 1, "logout flush");
            Dummy.Shutdown.Cancel(); Dummy.Unloading.Cancel(); Check(store.Writes == 1, "shutdown flush deduplication");
        }
        Check(!Dummy.Commands.ContainsKey("/screenshotsorter"), "command cleanup");
        Check(Dummy.Events.Values.All(e => e is null), "event cleanup");
        ImGui.DestroyContext(); foreach (var pin in Dummy.Pins) pin.Free();
        Console.WriteLine($"{checks} native layout, localization, font, UI and lifecycle checks passed.");
    }
}
