namespace PumpkinRun.Game;

/// <summary>Transforma o estado do jogo em comandos de desenho.</summary>
public sealed partial class GameEngine
{
    private double _tintR, _tintG, _tintB, _tintA;

    public void Render(DrawList draw)
    {
        draw.Clear();
        double shakeX = 0, shakeY = 0;
        if (_shake > 0 && Save.ScreenShake)
        {
            shakeX = Math.Sin(_time * 71) * _shake * 14;
            shakeY = Math.Cos(_time * 83) * _shake * 14;
        }
        draw.Camera(ViewWidth, ViewHeight, shakeX, shakeY);
        DrawScenery(draw);

        foreach (var e in _entities)
            if (e.Kind == Kind.Platform) DrawEntity(draw, e);
        foreach (var e in _entities)
            if (e.Kind != Kind.Platform) DrawEntity(draw, e);
        if (Phase != Phase.Menu && Phase != Phase.GameOver) DrawPlayer(draw);
        DrawWarning(draw);

        foreach (var p in _particles) draw.Circle(p.X, GroundY - p.Y, p.Size * p.Life / p.MaxLife, p.Color, .9);
        DrawWeather(draw);
        foreach (var t in _texts) draw.Text(t.Text, t.X, GroundY - t.Y, t.Size, t.Color, Math.Min(1, t.Life * 2));

        if (Raging) draw.Rect(-20, -20, ViewWidth + 40, ViewHeight + 40, 0xff4a00, .08 + .04 * Math.Sin(_time * 12));
        else if (Has(Power.Slow)) draw.Rect(-20, -20, ViewWidth + 40, ViewHeight + 40, 0x8a6bff, .1);
    }

    private void DrawScenery(DrawList draw)
    {
        // Fundo original em repetição espelhada, para não mostrar emenda.
        var height = GroundY + 40;
        var width = height * 1366 / 720;
        var offset = _scroll * .12 % (width * 2);
        for (var i = 0; i < 6; i++)
        {
            var x = i * width - offset;
            if (x > ViewWidth + 20) break;
            if (x + width > -20) draw.Image(Sprite.Background, x - 1, -20, width + 2, height, flip: i % 2 == 1);
        }

        // Transição suave de cor entre os biomas.
        const double blend = .03;
        _tintR += (((_biome.Tint >> 16) & 255) - _tintR) * blend;
        _tintG += (((_biome.Tint >> 8) & 255) - _tintG) * blend;
        _tintB += ((_biome.Tint & 255) - _tintB) * blend;
        _tintA += (_biome.TintAlpha - _tintA) * blend;
        var tint = ((int)_tintR << 16) | ((int)_tintG << 8) | (int)_tintB;
        draw.Rect(-20, -20, ViewWidth + 40, ViewHeight + 40, tint, _tintA);

        // Silhuetas em um plano intermediário.
        const double spacing = 330;
        var middle = _scroll * .5;
        for (var i = (int)(middle / spacing) - 1; i * spacing - middle < ViewWidth + 60; i++)
        {
            var seed = Math.Abs(i * 7919 + 13);
            var prop = _biome.Props[seed % _biome.Props.Length];
            var (w, h) = prop switch
            {
                Sprite.Lamp => (90.0, 240.0),
                Sprite.Tree => (220, 280),
                Sprite.Pine => (160, 290),
                Sprite.Fence => (260, 90),
                _ => (110, 110)
            };
            var x = i * spacing - middle + seed % 90;
            draw.Image(prop, x, GroundY - h + 4, w, h, alpha: .92);
            if (prop == Sprite.Lamp) draw.Glow(x + 72, GroundY - h + 60, 80, 0xffc65c, .38);
        }

        const double tile = 240;
        for (var x = -(_scroll % tile) - tile; x < ViewWidth + 20; x += tile)
            draw.Image(Sprite.Ground, x, GroundY, tile + 1, 140);
        if (ViewHeight - GroundY > 139) draw.Rect(-20, GroundY + 139, ViewWidth + 40, ViewHeight, 0x211833);
        draw.Rect(-20, GroundY, ViewWidth + 40, ViewHeight, tint, _tintA * .7);
        draw.Rect(-20, GroundY, ViewWidth + 40, 3, _biome.Accent, .55);
    }

    private void DrawPlayer(DrawList draw)
    {
        // Pisca enquanto está invulnerável após um golpe.
        if (_invulnerable > 0 && !Raging && (int)(_time * 14) % 2 == 0) return;

        var scale = Raging ? 1.7 : 1;
        var feet = GroundY - PlayerY;
        var center = feet - 45 * scale;
        if (Raging) draw.Glow(PlayerX, center, 150, 0xff6a1a, .75);
        if (Has(Power.Magnet)) draw.Glow(PlayerX, center, 90, 0xff5a5a, .3);
        if (Has(Power.Shield)) draw.Glow(PlayerX, center, 92 * scale, 0x4ab8ff, .8 + .15 * Math.Sin(_time * 6));
        if (Phase != Phase.Dying)
        {
            var shadow = Math.Max(10, 26 * scale - PlayerY * .08);
            draw.Rect(PlayerX - shadow, GroundY + 3, shadow * 2, 5, 0x000000, .3);
        }

        if (Sliding)
        {
            draw.Image(Sprite.PlayerSlide, PlayerX - 44 * scale, feet - 88 * scale, 84 * scale, 90 * scale);
        }
        else if (!Grounded || Phase == Phase.Dying)
        {
            var frame = _velocityY > 300 ? 2 : _velocityY > -200 ? 4 : 6;
            draw.Image(Sprite.PlayerJump, PlayerX - 38 * scale, feet - 98 * scale, 76 * scale, 100 * scale, frame, rotation: -_spin);
        }
        else
        {
            var frame = Phase == Phase.Playing ? (int)(_scroll / 26) % 8 : 1;
            draw.Image(Sprite.PlayerRun, PlayerX - 38 * scale, feet - 96 * scale, 75 * scale, 99 * scale, frame);
        }

        if (Has(Power.Shield)) draw.Circle(PlayerX, center, 56 * scale, 0x9fdcff, .13);
    }

    private void DrawEntity(DrawList draw, Entity e)
    {
        if (e.X > ViewWidth + 120) return;
        var bottom = GroundY - e.Y;
        var top = GroundY - e.Top;
        var step = (int)(e.Age * 16) % 10;
        switch (e.Kind)
        {
            case Kind.Hunter:
                draw.Image(Sprite.Hunter, e.CenterX - 41, bottom - 97, 82, 100, step, flip: true);
                break;
            case Kind.Archer:
                draw.Image(Sprite.Archer, e.CenterX - 41, bottom - 97, 82, 100, step, flip: true);
                draw.Image(Sprite.Bolt, e.X - 26, bottom - 40, 50, 16);
                if (e.State == 0 && e.X < ViewWidth - 75) draw.Text("!", e.CenterX, top - 22, 40, 0xff5a4f);
                break;
            case Kind.Ninja:
                draw.Image(Sprite.Ninja, e.CenterX - 49, bottom - 88, 98, 100, step, flip: true);
                break;
            case Kind.Diver:
                draw.Glow(e.CenterX, GroundY - e.CenterY, 70, 0xff3a3a, .4);
                draw.Image(Sprite.Diver, e.CenterX - 49, bottom - 85, 98, 100, step, flip: true, rotation: e.Y > 10 && e.Y < e.BaseY - 5 ? -.35 : 0);
                break;
            case Kind.Bat:
                draw.Image(Sprite.Bat, e.CenterX - 45, GroundY - e.CenterY - 32, 90, 60, (int)(e.Age * 9) % 2);
                break;
            case Kind.Ghost:
                draw.Glow(e.CenterX, GroundY - e.CenterY, 75, 0x9fdcff, .4);
                draw.Image(Sprite.Ghost, e.CenterX - 38, top - 10, 76, 84, alpha: .72 + .2 * Math.Sin(e.Age * 5));
                break;
            case Kind.Tomb:
                draw.Image(Sprite.Tomb, e.CenterX - 30, bottom - 73, 60, 76);
                break;
            case Kind.Bolt:
                draw.Glow(e.X + 10, GroundY - e.CenterY, 36, 0xff5a4f, .5);
                draw.Image(Sprite.Bolt, e.X - 4, GroundY - e.CenterY - 10, 64, 20);
                break;
            case Kind.Bomb:
                draw.Image(Sprite.Bomb, e.CenterX - 28, bottom - 52, 56, 56, rotation: e.X / 26);
                break;
            case Kind.Boss:
                DrawBoss(draw, e);
                break;
            case Kind.Seed:
                draw.Glow(e.CenterX, GroundY - e.CenterY, 26, 0xffe9a8, .6);
                draw.Image(Sprite.Seed, e.X, top, 34, 20, rotation: e.X / 60);
                break;
            case Kind.Platform:
                draw.Image(Sprite.Platform, e.X, top - 2, e.Width, 34);
                break;
            default:
                DrawItem(draw, e, top);
                break;
        }
    }

    private void DrawBoss(DrawList draw, Entity e)
    {
        var bottom = GroundY - e.Y;
        var sprite = e.Alternate ? Sprite.Diver : Sprite.Hunter;
        draw.Glow(e.CenterX, GroundY - e.CenterY, 170, 0xff3a1a, .4);
        draw.Image(sprite, e.CenterX - 92, bottom - 212, 184, 220, (int)(e.Age * 12) % 10, flip: true, flash: e.Flash > 0);
    }

    private void DrawItem(DrawList draw, Entity e, double top)
    {
        var bob = Math.Sin(_time * 4 + e.X * .02) * 3;
        if (e.Kind == Kind.Candy)
        {
            draw.Image(Sprite.Candy, e.CenterX - 17, top - 3 + bob, 34, 34);
            return;
        }
        var sprite = e.Kind switch
        {
            Kind.SeedPack => Sprite.Seeds,
            Kind.Heart => Sprite.Heart,
            Kind.Shield => Sprite.Shield,
            Kind.Magnet => Sprite.Magnet,
            Kind.Double => Sprite.Double,
            _ => Sprite.Slow
        };
        draw.Glow(e.CenterX, top + 19, 46, 0xffffff, .4);
        draw.Image(sprite, e.CenterX - 23, top - 4 + bob, 46, 46);
    }

    /// <summary>Mostra a altura do próximo ataque do chefão.</summary>
    private void DrawWarning(DrawList draw)
    {
        if (Boss is null || WarningHeight is not { } height || Phase != Phase.Playing) return;
        var blink = .16 + .12 * Math.Sin(_time * 24);
        draw.Rect(0, GroundY - height - 12, Boss.X, 24, 0xff3a2a, blink);
        draw.Text(height < 60 ? "PULE!" : "ABAIXE!", Boss.X - 60, GroundY - height + 9, 24, 0xffffff);
    }

    /// <summary>Clima calculado por fórmula a partir do tempo, sem guardar estado por partícula.</summary>
    private void DrawWeather(DrawList draw)
    {
        const int count = 34;
        var width = ViewWidth + 80;
        for (var i = 0; i < count; i++)
        {
            var a = i * 137.5 % 97 / 97;
            var b = i * 61.8 % 89 / 89;
            double Wrap(double value, double size) => (value % size + size) % size;
            switch (_biome.Weather)
            {
                case Weather.Rain:
                    draw.Rect(Wrap(a * width - _time * 160 - _scroll * .6, width) - 40, Wrap(b * GroundY + _time * (900 + a * 300), GroundY), 2, 20, 0xa8d4ff, .35);
                    break;
                case Weather.Snow:
                    draw.Circle(Wrap(a * width - _scroll * .5 + Math.Sin(_time + i) * 25, width) - 40, Wrap(b * GroundY + _time * (50 + a * 60), GroundY), 1.5 + b * 2.5, 0xffffff, .75);
                    break;
                case Weather.Embers:
                    draw.Circle(Wrap(a * width - _scroll * .5 + Math.Sin(_time * 2 + i) * 18, width) - 40, GroundY - Wrap(b * GroundY + _time * (60 + a * 80), GroundY), 1.5 + b * 2, 0xff8a3a, .7);
                    break;
                case Weather.Fireflies when i < 18:
                    draw.Glow(Wrap(a * width - _scroll * .4 + Math.Sin(_time + i) * 40, width) - 40, GroundY * (.35 + b * .6) + Math.Cos(_time * 1.3 + i) * 22, 11, 0xb8ff7a, .45 + .4 * Math.Sin(_time * 3 + i));
                    break;
                case Weather.Leaves when i < 14:
                    var y = Wrap(b * GroundY + _time * (45 + a * 40), GroundY);
                    draw.Rect(Wrap(a * width - _scroll * .6 + Math.Sin(_time * 2 + i) * 30, width) - 40, y, 7, 4 + 2 * Math.Sin(_time * 5 + i), 0xd9782a, .65);
                    break;
            }
        }
    }
}
