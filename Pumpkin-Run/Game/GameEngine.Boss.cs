namespace PumpkinRun.Game;

/// <summary>Batalhas contra chefões, que alternam entre o Caçador-Chefe e o Mestre Ninja.</summary>
public sealed partial class GameEngine
{
    private enum Attack { None, Low, High, Bomb, Combo }

    private Attack _attack;
    private double _attackTime;
    private double _supplyTime;
    private bool _supplyHigh;
    private bool _followUp;

    public Entity? Boss { get; private set; }
    public string BossName => Boss is { Alternate: true } ? "Mestre Ninja" : "Caçador-Chefe";

    /// <summary>Altura do próximo disparo, usada para desenhar o aviso ao jogador.</summary>
    private double? WarningHeight => _attack switch
    {
        Attack.Low or Attack.Bomb => 30,
        Attack.High => 82,
        Attack.Combo => _followUp ? 82 : 30,
        _ => null
    };

    public void SpawnBoss(int number)
    {
        var ninja = number % 2 == 0;
        var hp = 7 + number * 3 + (Save.Difficulty == Difficulty.Pesadelo ? 3 : 0);
        Boss = new Entity(Kind.Boss, ViewWidth + 60, 0, 96, 185) { Hp = hp, MaxHp = hp, Alternate = ninja };
        _attack = Attack.None;
        _attackTime = 2;
        _supplyTime = 1.5;
        Ammo = Math.Max(Ammo, 5);
        Spawn(Boss);
        ShowBanner(BossName, "Atire sementes para derrotar o chefão!");
        Play(Sfx.BossIn);
        _shake = .5;
    }

    private void UpdateBoss(Entity boss, double dt)
    {
        var target = ViewWidth - boss.Width - 45;
        boss.X += (target - boss.X) * Math.Min(1, dt * 2.5);
        boss.Y = boss.Alternate ? 22 + Math.Sin(boss.Age * 2) * 20 : 0;

        // Munição constante, em alturas alternadas, para a luta nunca travar.
        if ((_supplyTime -= dt) <= 0)
        {
            _supplyTime = 4.6;
            _supplyHigh = !_supplyHigh;
            Spawn(new Entity(Kind.SeedPack, ViewWidth + 20, _supplyHigh ? 105 : 25, 38, 38));
        }

        _attackTime -= dt;
        if (_attackTime > 0) return;

        if (_attack == Attack.None)
        {
            _attack = (Attack)_random.Next(1, Meters > 1200 ? 5 : 4);
            _followUp = false;
            _attackTime = .6;
            return;
        }

        if (_attack == Attack.Bomb)
        {
            Spawn(new Entity(Kind.Bomb, boss.X - 30, 0, 42, 42) { Vx = -90 });
            Play(Sfx.Bolt);
        }
        else FireBolt(boss.X, WarningHeight!.Value - 6);

        if (_attack == Attack.Combo && !_followUp)
        {
            _followUp = true;
            _attackTime = .85;
            return;
        }
        _attack = Attack.None;
        var rage = 1 - (double)boss.Hp / boss.MaxHp;
        _attackTime = 1.15 - .45 * rage;
    }

    private void DamageBoss(Entity boss)
    {
        boss.Hp--;
        boss.Flash = .09;
        AddScore(10, boss.CenterX, boss.Top);
        Burst(boss.X, boss.CenterY, 7, 0xffe9a8, 260);
        if (boss.Hp > 0)
        {
            Play(Sfx.BossHit);
            return;
        }

        boss.Dead = true;
        Boss = null;
        Kills++;
        BossesDefeated++;
        Save.BossesDefeated++;
        Missions.Add(Goal.Bosses);
        foreach (var e in _entities)
            if (e.IsEnemy) e.Dead = true;

        AddCombo(boss.CenterX, boss.Top, 300);
        for (var i = 0; i < 24; i++)
            Spawn(new Entity(Kind.Candy, boss.X + 40 + i % 12 * 40, 16 + i / 12 * 65, 28, 28));
        Spawn(new Entity(Kind.Heart, boss.X + 560, 60, 38, 38));

        Burst(boss.CenterX, boss.CenterY, 60, 0xffa31a, 560);
        _shake = .7;
        ShowBanner("Chefão derrotado!", "Recolha a recompensa");
        Play(Sfx.BossOut);
        Rumble?.Invoke(200);
        _spawner.BossDefeated();
    }
}
