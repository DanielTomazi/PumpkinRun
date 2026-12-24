using System.Globalization;

namespace PumpkinRun.Game;

public sealed record Skin(string Id, string Name, int Price, double Hue = 0, double Saturation = 1, double Brightness = 1)
{
    public string CssFilter => string.Create(CultureInfo.InvariantCulture,
        $"hue-rotate({Hue}deg) saturate({Saturation}) brightness({Brightness})");
}

public sealed record Upgrade(string Id, string Name, string Description, int[] Prices);

/// <summary>Catálogo da loja: visuais e melhorias permanentes compradas com doces.</summary>
public static class Shop
{
    public static readonly Skin[] Skins =
    [
        new("classica", "Clássica", 0),
        new("fantasma", "Fantasma", 150, 0, .12, 1.25),
        new("toxica", "Tóxica", 250, 65, 1.3, 1),
        new("infernal", "Infernal", 400, -38, 1.5, .9),
        new("cosmica", "Cósmica", 600, 225, 1.4, 1.05),
        new("dourada", "Dourada", 1000, 6, .85, 1.45)
    ];

    public static readonly Upgrade[] Upgrades =
    [
        new("vida", "Casca grossa", "Começa com 1 coração a mais por nível.", [120, 350]),
        new("municao", "Bolso de sementes", "Começa com 3 sementes a mais por nível.", [60, 140, 280]),
        new("poder", "Magia duradoura", "Poderes duram 20% a mais por nível.", [80, 160, 300, 500]),
        new("furia", "Fúria ancestral", "A Fúria dura 1 segundo a mais por nível.", [100, 220, 450])
    ];

    public static Skin FindSkin(string id) => Array.Find(Skins, s => s.Id == id) ?? Skins[0];
}
