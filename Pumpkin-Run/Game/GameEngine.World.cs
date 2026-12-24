namespace PumpkinRun.Game;

/// <summary>Inimigos, itens, colisões e efeitos.</summary>
public sealed partial class GameEngine
{
    private readonly List<Entity> _entities = [];
    private readonly List<Entity> _incoming = [];
    private readonly List<Particle> _particles = [];
    private readonly List<FloatingText> _texts = [];
    private double _scroll;

    public IReadOnlyList<Entity> Entities => _entities;

    public bool HasThreats => _entities.Exists(e => e.IsEnemy);

    /// <summary>Entidades entram na lista só no fim do passo, para não alterar a coleção durante a leitura.</summary>
    public void Spawn(Entity entity) => _incoming.Add(entity);

    private void ClearWorld()
    {
        _entities.Clear();
        _incoming.Clear();
        _particles.Clear();
        _texts.Clear();
        Boss = null;
    }

    private void ClearThreats()
    {
        _entities.RemoveAll(e => e.IsEnemy && e.Kind != Kind.Boss && e.X < ViewWidth);
    }

    private void Scroll(double dt) => _scroll += Speed * dt;

    private void UpdateEntities(double dt, double realDt)
    {
        _entities.AddRange(_incoming);
        _incoming.Clear();

        foreach (var e in _entities)
        {
            if (e.Dead) continue;
            e.Age += dt;
            e.Flash = Math.Max(0, e.Flash - realDt);
            Move(e, dt, realDt);
            if (e.Right < -80) e.Dead = true;
        }

        foreach (var e in _entities)
        {
            if (e.Dead) continue;
            if (e.Kind == Kind.Seed) HitWithSeed(e);
            else if (e.IsItem) Collect(e);
            else if (e.IsEnemy) Touch(e);
            if (Phase != Phase.Playing) break;
        }
        _entities.RemoveAll(e => e.Dead);
    }

    private void Move(Entity e, double dt, double realDt)
    {
        switch (e.Kind)
        {
            case Kind.Seed:
                e.X += 980 * realDt;
                if (e.X > ViewWidth + 40) e.Dead = true;
                return;
            case Kind.Boss:
                UpdateBoss(e, dt);
                return;
            case Kind.Archer when e.State < 2 && e.X < ViewWidth - 75:
                AimAndShoot(e, dt);
                return;
        }

        e.X += (e.Vx - Speed) * dt;
        switch (e.Kind)
        {
            case Kind.Bat:
                e.Y = e.BaseY + Math.Sin(e.Age * 4) * 36;
                break;
            case Kind.Ghost:
                e.Y = e.BaseY + Math.Sin(e.Age * 2.4) * 14;
                break;
            case Kind.Ninja:
                e.Y = e.BaseY + Math.Sin(e.Age * 5) * 3;
                break;
            case Kind.Diver:
                // Mergulha conforme se aproxima e chega rente ao chão.
                e.Y = 4 + (e.BaseY - 4) * Math.Clamp((e.X - PlayerX - 130) / 380, 0, 1);
                break;
            case Kind.Candy when Has(Power.Magnet) || Raging:
                var dx = PlayerX - e.CenterX;
                var dy = PlayerY + 40 - e.CenterY;
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance is < 300 and > 1)
                {
                    var pull = Math.Min(distance, (700 + Speed) * realDt);
                    e.X += dx / distance * pull;
                    e.Y += dy / distance * pull;
                }
                break;
        }
    }

    /// <summary>O arqueiro para na borda da tela, avisa, dispara e depois segue com o cenário.</summary>
    private void AimAndShoot(Entity e, double dt)
    {
        e.Timer += dt;
        if (e.State == 0 && e.Timer > .55)
        {
            e.State = 1;
            FireBolt(e.X, 24);
        }
        if (e.Timer > 1.15) e.State = 2;
    }

    private void FireBolt(double x, double y)
    {
        Spawn(new Entity(Kind.Bolt, x - 40, y, 54, 14) { Vx = -300 });
        Play(Sfx.Bolt);
    }

    private void Touch(Entity e)
    {
        var left = PlayerX - PlayerHalfWidth;
        var right = PlayerX + PlayerHalfWidth;
        var top = PlayerY + PlayerHeight;

        if (!e.Passed && e.X < right && e.Right > left)
            e.ClosestGap = Math.Min(e.ClosestGap, Math.Max(PlayerY - e.Top, e.Y - top));

        if (!e.Passed && e.Right < left)
        {
            e.Passed = true;
            if (e.ClosestGap is >= 0 and < 12 && !Invulnerable)
            {
                Missions.Add(Goal.NearMisses);
                AddCombo(PlayerX + 50, PlayerY + 125, 15);
                Float("Por um triz!", PlayerX + 50, PlayerY + 155, 0x9ff0ff, 20);
                Play(Sfx.NearMiss);
            }
        }

        // A área do pisão é um pouco maior que a do dano, a favor do jogador.
        if (e.CanStomp && _velocityY < 0 && !Raging && PlayerY > e.Y + e.Height * .45
            && e.Overlaps(left - 12, PlayerY, right + 12, top))
        {
            Defeat(e, 25);
            Missions.Add(Goal.Stomps);
            Play(Sfx.Stomp);
            _velocityY = _jumpHeld ? 800 : 620;
            _jumpsLeft = 1;
            return;
        }

        if (!e.Overlaps(left, PlayerY, right, top)) return;
        if (Raging && e.Kind != Kind.Boss)
        {
            Defeat(e, 20);
            _shake = Math.Max(_shake, .15);
            Play(Sfx.Kill);
            return;
        }
        TakeHit(e);
    }

    private void HitWithSeed(Entity seed)
    {
        foreach (var target in _entities)
        {
            if (target.Dead || !target.CanShoot || target.X > ViewWidth) continue;
            if (!target.Overlaps(seed.X, seed.Y, seed.Right, seed.Top)) continue;
            seed.Dead = true;
            if (target.Kind == Kind.Boss)
            {
                DamageBoss(target);
                return;
            }
            Defeat(target, 20);
            Missions.Add(Goal.Shots);
            Play(Sfx.Kill);
            return;
        }
    }

    private void Defeat(Entity e, int points)
    {
        e.Dead = true;
        Kills++;
        if (!Raging) RageMeter = Math.Min(100, RageMeter + 8);
        AddCombo(e.CenterX, e.Top + 10, points);
        Burst(e.CenterX, e.CenterY, 16, _biome.Accent, 300);
    }

    private void Collect(Entity e)
    {
        const double reach = 14;
        if (!e.Overlaps(PlayerX - PlayerHalfWidth - reach, PlayerY - reach, PlayerX + PlayerHalfWidth + reach, PlayerY + PlayerHeight + reach)) return;
        e.Dead = true;

        if (e.Kind == Kind.Candy)
        {
            var amount = Has(Power.Double) ? 2 : 1;
            CandiesCollected += amount;
            Save.Candies += amount;
            Score += 5 * amount;
            if (!Raging) RageMeter = Math.Min(100, RageMeter + 2.5);
            Missions.Add(Goal.Candies, amount);
            Play(Sfx.Candy);
            Burst(e.CenterX, e.CenterY, 4, 0xffcf3f, 130);
            return;
        }

        Play(Sfx.Item);
        Burst(e.CenterX, e.CenterY, 14, 0xffffff, 240);
        switch (e.Kind)
        {
            case Kind.SeedPack:
                Ammo += 5;
                Float("+5 sementes", e.CenterX, e.Top + 20, 0xffe9a8, 22);
                return;
            case Kind.Heart:
                Lives = Math.Min(MaxLives, Lives + 1);
                Float("+1 vida", e.CenterX, e.Top + 20, 0xff8a80, 22);
                return;
        }

        var power = (Power)(e.Kind - Kind.Shield);
        PowerTime[(int)power] = PowerDuration;
        Missions.Add(Goal.Powers);
        Float(power switch
        {
            Power.Shield => "Escudo!",
            Power.Magnet => "Ímã de doces!",
            Power.Double => "Pontos em dobro!",
            _ => "Câmera lenta!"
        }, e.CenterX + 30, e.Top + 20, 0xffffff, 24);
    }

    /* ---------- Plataformas ---------- */

    private bool OnPlatform() => _entities.Exists(e => e.Kind == Kind.Platform && Math.Abs(e.Top - PlayerY) < 1 && UnderFeet(e));

    private bool UnderFeet(Entity e) => e.X < PlayerX + 16 && e.Right > PlayerX - 16;

    private double LandingHeight(double previous)
    {
        double floor = 0;
        foreach (var e in _entities)
            if (e.Kind == Kind.Platform && UnderFeet(e) && previous >= e.Top - 1 && PlayerY <= e.Top)
                floor = Math.Max(floor, e.Top);
        return floor;
    }

    /* ---------- Efeitos ---------- */

    private void Burst(double x, double y, int count, int color, double force)
    {
        if (_particles.Count > 260) return;
        for (var i = 0; i < count; i++)
        {
            var angle = _random.NextDouble() * Math.Tau;
            var speed = force * (.3 + _random.NextDouble() * .7);
            var life = .35 + _random.NextDouble() * .4;
            _particles.Add(new Particle
            {
                X = x, Y = y,
                Vx = Math.Cos(angle) * speed,
                Vy = Math.Sin(angle) * speed + force * .3,
                Gravity = 700,
                Life = life, MaxLife = life,
                Size = 2.5 + _random.NextDouble() * 4,
                Color = color
            });
        }
    }

    private void Float(string text, double x, double y, int color, double size) =>
        _texts.Add(new FloatingText(text, Math.Clamp(x, 60, ViewWidth - 60), y, color, size));

    private void UpdateEffects(double dt)
    {
        _shake = Math.Max(0, _shake - dt);
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _particles[i] = _particles[^1];
                _particles.RemoveAt(_particles.Count - 1);
                continue;
            }
            p.Vy -= p.Gravity * dt;
            p.X += (p.Vx - Speed * .4) * dt;
            p.Y += p.Vy * dt;
            _particles[i] = p;
        }
        foreach (var text in _texts)
        {
            text.Life -= dt * 1.1;
            text.Y += 55 * dt;
        }
        _texts.RemoveAll(t => t.Life <= 0);
    }
}
