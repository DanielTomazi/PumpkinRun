namespace PumpkinRun.Game;

/// <summary>
/// Escolhe os padrões de inimigos. Tudo é agendado pelo instante em que chega ao jogador,
/// então um inimigo rápido e um obstáculo parado nunca se sobrepõem de forma injusta.
/// </summary>
public sealed class Spawner(GameEngine game, Random random)
{
    private const double FirstBoss = 700;
    private readonly record struct Pattern(double MinMeters, double Weight, double Duration, Action Build);

    private double _next;
    private double _nextPower;
    private double _nextBoss;
    private int _lastPattern;
    private Pattern[]? _patterns;

    public int BossCount { get; private set; }

    public void Reset()
    {
        _next = .4;
        _nextPower = 11;
        _nextBoss = FirstBoss;
        _lastPattern = -1;
        BossCount = 0;
    }

    public void BossDefeated()
    {
        _nextBoss = game.Meters + 900;
        _next = 2.6;
    }

    public void Update(double dt)
    {
        if (game.Boss is not null) return;
        _next -= dt;
        _nextPower -= dt;
        if (_next > 0) return;

        if (game.Meters >= _nextBoss)
        {
            // Espera a tela esvaziar antes de trazer o chefão.
            if (game.HasThreats) return;
            BossCount++;
            game.SpawnBoss(BossCount);
            return;
        }

        if (_nextPower <= 0)
        {
            _nextPower = 13 + random.NextDouble() * 7;
            var powers = new[] { Kind.Shield, Kind.Magnet, Kind.Double, Kind.Slow };
            var kind = random.NextDouble() < .16 && game.Lives < game.MaxLives ? Kind.Heart : powers[random.Next(powers.Length)];
            Item(kind, 0, 95);
            _next = .7;
            return;
        }

        var pattern = Choose();
        pattern.Build();
        var duration = pattern.Duration;
        if (random.NextDouble() < (game.Ammo < 4 ? .4 : .14))
        {
            duration += .5;
            Item(Kind.SeedPack, duration, random.NextDouble() < .5 ? 30 : 110);
        }
        var pressure = Math.Min(1, game.Meters / 2200);
        var rest = game.Save.Difficulty switch { Difficulty.Facil => 1.2, Difficulty.Pesadelo => .85, _ => 1 };
        _next = duration + (1.2 - .4 * pressure + random.NextDouble() * .55) * rest;
    }

    private Pattern Choose()
    {
        _patterns ??= CreatePatterns();
        double total = 0;
        for (var i = 0; i < _patterns.Length; i++)
            if (i != _lastPattern && game.Meters >= _patterns[i].MinMeters) total += _patterns[i].Weight;

        var roll = random.NextDouble() * total;
        for (var i = 0; i < _patterns.Length; i++)
        {
            if (i == _lastPattern || game.Meters < _patterns[i].MinMeters) continue;
            roll -= _patterns[i].Weight;
            if (roll > 0) continue;
            _lastPattern = i;
            return _patterns[i];
        }
        return _patterns[0];
    }

    private Pattern[] CreatePatterns() =>
    [
        new(0, 3, 0, () => { Enemy(Kind.Hunter, 0); Arc(0); }),
        new(0, 3, 0, () => { Enemy(Kind.Ninja, 0); Line(-.2, 4, 12); }),
        new(0, 3, 0, () => { Enemy(Kind.Tomb, 0); Arc(0); }),
        new(0, 1.2, .6, () => { Line(0, 5, 14); Line(.3, 5, 120); }),
        new(60, 2.4, .95, () => { Enemy(Kind.Tomb, 0); Arc(0); Enemy(Kind.Tomb, .95); }),
        new(100, 2.6, 1.1, Rooftop),
        new(150, 2.6, .95, () => { Enemy(Kind.Hunter, 0); Enemy(Kind.Ninja, .95); Line(.8, 4, 12); }),
        new(150, 2.4, .9, () => { Enemy(Kind.Bat, 0); Enemy(Kind.Bat, .9); }),
        new(280, 2.4, 2.6, () => Enemy(Kind.Archer, 0)),
        new(380, 2.2, .85, () => { Enemy(Kind.Tomb, 0); Enemy(Kind.Ghost, .85); Line(.7, 4, 12); }),
        new(500, 2.4, .3, () => { Enemy(Kind.Diver, 0); Arc(0); }),
        new(650, 2, 1.8, () => { Enemy(Kind.Tomb, 0); Enemy(Kind.Ninja, .9); Enemy(Kind.Tomb, 1.8); }),
        new(850, 2, 1.6, () => { Enemy(Kind.Hunter, 0); Enemy(Kind.Hunter, .8); Enemy(Kind.Hunter, 1.6); Arc(.8); }),
        new(1000, 1.8, 1.9, () => { Enemy(Kind.Bat, 0); Enemy(Kind.Diver, .95); Enemy(Kind.Ghost, 1.9); }),
        new(1200, 1.6, 2.7, () => { Enemy(Kind.Ninja, 0); Enemy(Kind.Hunter, .9); Enemy(Kind.Ninja, 1.8); Enemy(Kind.Tomb, 2.7); })
    ];

    /// <summary>Plataforma com doces em cima e caçador embaixo: escolha entre risco e recompensa.</summary>
    private void Rooftop()
    {
        var width = Math.Clamp(game.Speed * .75, 230, 460);
        var x = ArrivalX(0, 0);
        game.Spawn(new Entity(Kind.Platform, x, 112, width, 18));
        for (var i = 0; i < 6; i++) game.Spawn(Candy(x + width * (i + .5) / 6 - 14, 146));
        Enemy(Kind.Hunter, .7);
    }

    private double ArrivalX(double offset, double ownSpeed)
    {
        // Tempo para algo parado percorrer a tela a partir da borda direita.
        var lead = (game.ViewWidth + 90 - game.PlayerX) / game.Speed;
        return game.PlayerX + (lead + offset) * (game.Speed + ownSpeed);
    }

    private void Enemy(Kind kind, double offset)
    {
        var (y, width, height, speed) = kind switch
        {
            Kind.Hunter => (0.0, 42.0, 84.0, 90 + random.NextDouble() * 50),
            Kind.Archer => (0, 42, 84, 0),
            Kind.Ninja => (66, 62, 76, 80),
            Kind.Diver => (230, 62, 70, 60),
            Kind.Bat => (95, 50, 32, 70),
            Kind.Ghost => (98, 50, 64, 40),
            _ => (0, 40, 62, 0)
        };
        game.Spawn(new Entity(kind, ArrivalX(offset, speed) - width / 2, y, width, height)
        {
            Vx = -speed,
            Age = random.NextDouble() * 3
        });
    }

    private void Item(Kind kind, double offset, double y) => game.Spawn(new Entity(kind, ArrivalX(offset, 0) - 19, y, 38, 38));

    private void Line(double offset, int count, double y)
    {
        for (var i = 0; i < count; i++) game.Spawn(Candy(ArrivalX(offset + i * .11, 0) - 14, y));
    }

    /// <summary>Doces na curva exata do pulo, mostrando a hora certa de saltar.</summary>
    private void Arc(double offset)
    {
        for (var i = -2; i <= 2; i++)
        {
            var t = i * .12;
            game.Spawn(Candy(ArrivalX(offset + t, 0) - 14, 180 - 1200 * t * t));
        }
    }

    private static Entity Candy(double x, double y) => new(Kind.Candy, x, y, 28, 28);
}
