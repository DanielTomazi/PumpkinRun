namespace PumpkinRun.Game;

public enum Phase { Menu, Countdown, Playing, Paused, Dying, GameOver }

public enum Difficulty { Facil, Normal, Pesadelo }

public enum Kind
{
    // Inimigos e obstáculos
    Hunter, Archer, Ninja, Diver, Bat, Ghost, Tomb, Boss,
    // Projéteis
    Bolt, Bomb, Seed,
    // Itens
    Candy, SeedPack, Heart, Shield, Magnet, Double, Slow,
    // Cenário
    Platform
}

public enum Power { Shield, Magnet, Double, Slow }

public enum Sfx { Jump, DoubleJump, Slide, Shoot, Empty, Candy, Item, Stomp, Kill, Hit, ShieldBreak, Rage, BossIn, BossHit, BossOut, Mission, Count, Go, GameOver, NearMiss, Buy, Bolt }

public enum Sprite
{
    PlayerRun, PlayerJump, PlayerSlide, Hunter, Archer, Ninja, Diver, Background, Ground,
    Candy, Seed, Seeds, Heart, Shield, Magnet, Double, Slow, Tomb, Bat, Ghost, Bolt, Bomb, Platform,
    Lamp, Tree, Pine, Fence, Grave
}

public readonly record struct SpriteInfo(Sprite Id, string File, int Frames = 1, double Hue = 0, double Saturation = 1, double Brightness = 1);

/// <summary>Lista de imagens usadas pelo canvas. Variações de cor são geradas ao carregar.</summary>
public static class SpriteCatalog
{
    public static readonly SpriteInfo[] World =
    [
        new(Sprite.Hunter, "hunter.png", 10),
        new(Sprite.Archer, "hunter.png", 10, Hue: 120),
        new(Sprite.Ninja, "ninja.png", 10),
        new(Sprite.Diver, "ninja.png", 10, Hue: 60, Saturation: 2.6, Brightness: 1.5),
        new(Sprite.Background, "background.png"),
        new(Sprite.Ground, "ground.svg"),
        new(Sprite.Candy, "candy.svg"),
        new(Sprite.Seed, "seed.svg"),
        new(Sprite.Seeds, "seeds.svg"),
        new(Sprite.Heart, "heart.svg"),
        new(Sprite.Shield, "shield.svg"),
        new(Sprite.Magnet, "magnet.svg"),
        new(Sprite.Double, "double.svg"),
        new(Sprite.Slow, "slow.svg"),
        new(Sprite.Tomb, "tomb.svg"),
        new(Sprite.Bat, "bat.svg", 2),
        new(Sprite.Ghost, "ghost.svg"),
        new(Sprite.Bolt, "bolt.svg"),
        new(Sprite.Bomb, "bomb.svg"),
        new(Sprite.Platform, "platform.svg"),
        new(Sprite.Lamp, "lamp.svg"),
        new(Sprite.Tree, "tree.svg"),
        new(Sprite.Pine, "pine.svg"),
        new(Sprite.Fence, "fence.svg"),
        new(Sprite.Grave, "grave.svg")
    ];

    public static SpriteInfo[] Player(Skin skin) =>
    [
        new(Sprite.PlayerRun, "player-run.png", 8, skin.Hue, skin.Saturation, skin.Brightness),
        new(Sprite.PlayerJump, "player-jump.png", 8, skin.Hue, skin.Saturation, skin.Brightness),
        new(Sprite.PlayerSlide, "player-slide.png", 1, skin.Hue, skin.Saturation, skin.Brightness)
    ];
}
