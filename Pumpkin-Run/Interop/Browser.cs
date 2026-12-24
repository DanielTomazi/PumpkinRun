using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace PumpkinRun.Interop;

/// <summary>Ponte entre o C# e as APIs do navegador (canvas, áudio, teclado e armazenamento).</summary>
[SupportedOSPlatform("browser")]
public static partial class Browser
{
    private const string Module = "engine";

    public static Task LoadAsync() => JSHost.ImportAsync(Module, "../js/engine.js");

    [JSImport("loadSprite", Module)]
    [return: JSMarshalAs<JSType.Promise<JSType.Void>>]
    internal static partial Task LoadSpriteAsync(int id, string url, int frames, double hue, double saturation, double brightness);

    [JSImport("start", Module)]
    internal static partial void Start(
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Action<double, double, double> onFrame,
        [JSMarshalAs<JSType.Function<JSType.String, JSType.Boolean>>] Action<string, bool> onInput);

    [JSImport("draw", Module)]
    internal static partial void Draw([JSMarshalAs<JSType.MemoryView>] Span<double> commands, string labels);

    [JSImport("tone", Module)]
    internal static partial void Tone(string wave, double from, double to, double duration, double volume, double delay);

    [JSImport("setMusic", Module)]
    internal static partial void SetMusic(string track);

    [JSImport("setVolume", Module)]
    internal static partial void SetVolume(double music, double effects);

    [JSImport("vibrate", Module)]
    internal static partial void Vibrate(int milliseconds);

    [JSImport("load", Module)]
    internal static partial string? Load(string key);

    [JSImport("save", Module)]
    internal static partial void Save(string key, string value);

    [JSImport("isTouch", Module)]
    internal static partial bool IsTouch();

    [JSImport("goFullscreen", Module)]
    internal static partial void GoFullscreen(bool toggle);
}
