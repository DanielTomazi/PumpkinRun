namespace PumpkinRun.Game;

public enum Weather { Leaves, Fireflies, Rain, Embers, Snow }

public sealed record Biome(string Name, int Tint, double TintAlpha, int Accent, Weather Weather, Sprite[] Props)
{
    public const double Length = 400;

    public static readonly Biome[] All =
    [
        new("Vila Assombrada", 0x2a1a44, .12, 0xffa31a, Weather.Leaves, [Sprite.Lamp, Sprite.Fence, Sprite.Lamp, Sprite.Tree]),
        new("Cemitério Esquecido", 0x0e4a3a, .38, 0x7ef0b0, Weather.Fireflies, [Sprite.Grave, Sprite.Fence, Sprite.Tree, Sprite.Grave]),
        new("Floresta da Tempestade", 0x12305c, .46, 0x7fc4ff, Weather.Rain, [Sprite.Pine, Sprite.Tree, Sprite.Pine]),
        new("Vale Infernal", 0x6a1408, .44, 0xff6a2a, Weather.Embers, [Sprite.Tree, Sprite.Grave, Sprite.Tree]),
        new("Pico Congelado", 0x5a86b0, .36, 0xe4f6ff, Weather.Snow, [Sprite.Pine, Sprite.Pine, Sprite.Lamp])
    ];

    public static Biome At(double meters) => All[(int)(meters / Length) % All.Length];
}
