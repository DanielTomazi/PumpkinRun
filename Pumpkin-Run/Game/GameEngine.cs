namespace PumpkinRun.Game;

/// <summary>
/// Regras do jogo. Não conhece o navegador: recebe tempo e controles, e expõe eventos e comandos de desenho.
/// Este arquivo cuida do ciclo da partida e do jogador. As outras partes ficam em World, Boss e Render.
/// </summary>
public sealed partial class GameEngine
{
    private const double Gravity = 2400;
    private const double JumpSpeed = 860;
    private const double DoubleJumpSpeed = 760;
    private const double PixelsPerMeter = 40;
    private const double ComboWindow = 4;
    public const int ReviveCost = 60;

    private readonly Random _random;
    private readonly Spawner _spawner;
    private double _phaseTime;
    private double _time;
    private int _lastCount;

    public GameEngine(SaveData save, Random? random = null)
    {
        Save = save;
        _random = random ?? new Random();
        _spawner = new Spawner(this, _random);
        Missions = new MissionBoard(save, _random);
        Missions.Completed += mission =>
        {
            ShowBanner("Missão cumprida!", $"{mission.Description}: +{mission.Reward} doces");
            Play(Sfx.Mission);
        };
        Missions.Fill();
    }

    public event Action<Sfx>? Sound;
    public event Action<int>? Rumble;
    public event Action? PhaseChanged;

    public SaveData Save { get; }
    public MissionBoard Missions { get; }
    public Phase Phase { get; private set; } = Phase.Menu;

    // Câmera
    public double ViewWidth { get; private set; } = 1100;
    public double ViewHeight { get; private set; } = 620;
    public double GroundY { get; private set; } = 556;
    public double PlayerX { get; private set; } = 150;

    // Partida
    public double Meters { get; private set; }
    public double Score { get; private set; }
    public int CandiesCollected { get; private set; }
    public int Kills { get; private set; }
    public int BestCombo { get; private set; }
    public int BossesDefeated { get; private set; }
    public bool NewRecord { get; private set; }
    public bool NewDistanceRecord { get; private set; }
    public bool CanRevive { get; private set; }
    public double Speed { get; private set; }
    public int CountdownNumber => Math.Max(0, 3 - (int)(_phaseTime / .7));

    // Jogador
    public int Lives { get; private set; }
    public int MaxLives => 3 + Save.Level("vida");
    public int Ammo { get; private set; }
    public double RageMeter { get; private set; }
    public double RageTime { get; private set; }
    public double RageDuration => 6 + Save.Level("furia");
    public bool Raging => RageTime > 0;
    public int Combo { get; private set; }
    public int Multiplier => Math.Min(5, 1 + Combo / 3);
    public double PowerDuration => 9 * (1 + .2 * Save.Level("poder"));
    public double[] PowerTime { get; } = new double[4];
    public string Banner { get; private set; } = "";
    public string BannerDetail { get; private set; } = "";

    /// <summary>Altura dos pés em relação ao chão.</summary>
    public double PlayerY { get; private set; }
    public bool Sliding => _slideTime > 0;
    public bool Grounded { get; private set; } = true;
    public bool Invulnerable => _invulnerable > 0 || Raging;

    private double _velocityY, _slideTime, _slideAge, _invulnerable, _shootCooldown, _jumpBuffer, _coyote;
    private double _comboTime, _bannerTime, _shake, _spin;
    private bool _jumpHeld, _slideHeld, _reviveUsed;
    private int _jumpsLeft;
    private Biome _biome = Biome.All[0];

    private double PlayerHalfWidth => Raging ? 42 : Sliding ? 24 : 17;
    private double PlayerHeight => Raging ? (Sliding ? 85 : 145) : Sliding ? 50 : 84;

    public bool Has(Power power) => PowerTime[(int)power] > 0;

    /* ---------- Ciclo da partida ---------- */

    public void StartRun()
    {
        ClearWorld();
        _spawner.Reset();
        Missions.StartRun();
        Meters = Score = RageMeter = RageTime = 0;
        CandiesCollected = Kills = BestCombo = BossesDefeated = Combo = 0;
        NewRecord = NewDistanceRecord = CanRevive = _reviveUsed = false;
        Lives = MaxLives;
        Ammo = 5 + 3 * Save.Level("municao");
        Array.Clear(PowerTime);
        ResetPlayer();
        _biome = Biome.All[0];
        _bannerTime = 0;
        Banner = "";
        Save.TotalRuns++;
        BeginCountdown();
    }

    public void Pause()
    {
        if (Phase is Phase.Playing or Phase.Countdown) SetPhase(Phase.Paused);
    }

    public void Resume()
    {
        if (Phase == Phase.Paused) BeginCountdown();
    }

    public void GoToMenu()
    {
        // Sair no meio da corrida também conta os doces e o recorde.
        if (Phase == Phase.Paused) FinishRun();
        ClearWorld();
        ResetPlayer();
        _biome = Biome.All[0];
        SetPhase(Phase.Menu);
    }

    /// <summary>Uma vez por partida, gasta doces para continuar de onde parou.</summary>
    public bool Revive()
    {
        if (Phase != Phase.GameOver || !CanRevive || Save.Candies < ReviveCost) return false;
        Save.Candies -= ReviveCost;
        _reviveUsed = true;
        CanRevive = false;
        Lives = Math.Min(2, MaxLives);
        ClearThreats();
        ResetPlayer();
        BeginCountdown();
        _invulnerable = 3;
        return true;
    }

    private void BeginCountdown()
    {
        _lastCount = 4;
        _jumpHeld = _slideHeld = false;
        SetPhase(Phase.Countdown);
    }

    private void SetPhase(Phase phase)
    {
        Phase = phase;
        _phaseTime = 0;
        PhaseChanged?.Invoke();
    }

    private void ResetPlayer()
    {
        PlayerY = _velocityY = _slideTime = _invulnerable = _shootCooldown = _jumpBuffer = _comboTime = _shake = _spin = 0;
        Grounded = true;
        _jumpsLeft = 2;
        Combo = 0;
    }

    private RunRecord? _record;

    private void FinishRun()
    {
        // Após reviver, a mesma corrida atualiza o registro em vez de criar outro.
        if (_record is not null && _reviveUsed) Save.Records.Remove(_record);
        var score = (int)Score;
        var meters = (int)Meters;
        NewRecord |= score > Save.BestScore;
        NewDistanceRecord |= meters > Save.BestMeters;
        Save.BestScore = Math.Max(Save.BestScore, score);
        Save.BestMeters = Math.Max(Save.BestMeters, meters);
        _record = new RunRecord { Score = score, Meters = meters, Date = DateTime.Now.ToString("dd/MM/yyyy"), Difficulty = Save.Difficulty };
        if (score > 0) Save.AddRecord(_record);
    }

    /* ---------- Controles ---------- */

    public void Input(string action, bool down)
    {
        switch (action)
        {
            case "jump":
                _jumpHeld = down;
                if (Phase != Phase.Playing) break;
                if (down) _jumpBuffer = .13;
                else if (_velocityY > 380) _velocityY = 380;
                break;
            case "slide":
                _slideHeld = down;
                if (down && Phase == Phase.Playing) StartSlide();
                break;
            case "shoot" when down:
                Shoot();
                break;
            case "rage" when down:
                StartRage();
                break;
            case "pause" when down:
                if (Phase == Phase.Paused) Resume();
                else Pause();
                break;
            case "hidden":
                Pause();
                break;
        }
    }

    private void Jump()
    {
        if (Grounded || _coyote > 0)
        {
            _velocityY = JumpSpeed;
            _jumpsLeft = 1;
            Play(Sfx.Jump);
        }
        else if (_jumpsLeft > 0)
        {
            _velocityY = DoubleJumpSpeed;
            _jumpsLeft--;
            _spin = Math.Tau;
            Play(Sfx.DoubleJump);
            Burst(PlayerX, PlayerY, 8, 0xfff1d6, 160);
        }
        else return;

        // Toque rápido já solto gera um pulo mais baixo.
        if (!_jumpHeld) _velocityY *= .8;
        _slideTime = 0;
        _jumpBuffer = _coyote = 0;
        Grounded = false;
    }

    private void StartSlide()
    {
        if (!Grounded)
        {
            _velocityY = Math.Min(_velocityY, -1250);
            return;
        }
        if (Sliding) return;
        if (PlayerY > 1)
        {
            // Em cima de uma plataforma, o comando desce para o chão.
            Grounded = false;
            PlayerY -= 14;
            _velocityY = -500;
            return;
        }
        _slideTime = .62;
        _slideAge = 0;
        Missions.Add(Goal.Slides);
        Play(Sfx.Slide);
    }

    private void Shoot()
    {
        if (Phase != Phase.Playing || _shootCooldown > 0) return;
        if (Ammo <= 0 && !Raging)
        {
            Play(Sfx.Empty);
            return;
        }
        if (!Raging) Ammo--;
        _shootCooldown = Raging ? .16 : .26;
        Spawn(new Entity(Kind.Seed, PlayerX + 20, PlayerY + (Raging ? 60 : Sliding ? 18 : 38), 32, 18));
        Play(Sfx.Shoot);
    }

    private void StartRage()
    {
        if (Phase != Phase.Playing || RageMeter < 100 || Raging) return;
        RageMeter = 0;
        RageTime = RageDuration;
        _shake = .4;
        ShowBanner("FÚRIA DA ABÓBORA!", "Esmague tudo pelo caminho");
        Play(Sfx.Rage);
        Rumble?.Invoke(80);
        Burst(PlayerX, PlayerY + 40, 30, 0xff7a1a, 420);
    }

    /* ---------- Atualização ---------- */

    public void Resize(double width, double height)
    {
        if (width < 1 || height < 1) return;
        var aspect = width / height;
        ViewHeight = Math.Clamp(height, 420, 620);
        ViewWidth = ViewHeight * aspect;
        if (ViewWidth < 620)
        {
            ViewWidth = 620;
            ViewHeight = ViewWidth / aspect;
        }
        // Em pé, o chão sobe para sobrar espaço para os polegares.
        GroundY = ViewHeight - (aspect < .9 ? ViewHeight * .24 : ViewHeight < 500 ? 52 : 64);
        PlayerX = Math.Clamp(ViewWidth * .15, 84, 190);
    }

    public void Update(double dt)
    {
        _phaseTime += dt;
        _time += dt;
        switch (Phase)
        {
            case Phase.Menu:
                Speed = 70;
                Scroll(dt);
                UpdateEffects(dt);
                break;
            case Phase.Countdown:
                Speed = 0;
                UpdateCountdown();
                break;
            case Phase.Playing:
                UpdatePlaying(dt);
                break;
            case Phase.Dying:
                Speed = 0;
                _velocityY -= Gravity * dt;
                PlayerY += _velocityY * dt;
                _spin += dt * 9;
                UpdateEffects(dt);
                if (_phaseTime > 1.1)
                {
                    FinishRun();
                    CanRevive = !_reviveUsed;
                    SetPhase(Phase.GameOver);
                }
                break;
        }
    }

    private void UpdateCountdown()
    {
        if (CountdownNumber != _lastCount)
        {
            _lastCount = CountdownNumber;
            Play(CountdownNumber > 0 ? Sfx.Count : Sfx.Go);
        }
        if (_phaseTime > 2.5) SetPhase(Phase.Playing);
    }

    private void UpdatePlaying(double dt)
    {
        for (var i = 0; i < PowerTime.Length; i++)
            if (i != (int)Power.Shield) PowerTime[i] = Math.Max(0, PowerTime[i] - dt);

        if (_bannerTime > 0 && (_bannerTime -= dt) <= 0) Banner = "";
        if (Raging && (RageTime -= dt) <= 0)
        {
            RageTime = 0;
            _invulnerable = 1.2;
        }
        _invulnerable = Math.Max(0, _invulnerable - dt);
        _shootCooldown = Math.Max(0, _shootCooldown - dt);
        if (Combo > 0 && (_comboTime -= dt) <= 0) Combo = 0;

        // A câmera lenta afeta o mundo, mas não o jogador.
        var worldDt = Has(Power.Slow) ? dt * .55 : dt;
        Speed = BaseSpeed();
        var distance = Speed * worldDt / PixelsPerMeter;
        Meters += distance;
        Score += distance * (Has(Power.Double) ? 2 : 1);
        Missions.Reach(Goal.Distance, (int)Meters);

        var biome = Biome.At(Meters);
        if (biome != _biome)
        {
            _biome = biome;
            ShowBanner(biome.Name, $"{(int)Meters} metros");
        }

        Scroll(worldDt);
        _spawner.Update(worldDt);
        UpdatePlayer(dt);
        UpdateEntities(worldDt, dt);
        UpdateEffects(dt);
    }

    /// <summary>Velocidade do cenário: cresce rápido no início e estabiliza aos poucos.</summary>
    private double BaseSpeed()
    {
        var factor = Save.Difficulty switch { Difficulty.Facil => .85, Difficulty.Pesadelo => 1.2, _ => 1 };
        var screen = Math.Clamp(ViewWidth / 1000, .78, 1.05);
        return (350 + 400 * (1 - Math.Exp(-Meters / 1700))) * factor * screen * (Raging ? 1.2 : 1);
    }

    private void UpdatePlayer(double dt)
    {
        _jumpBuffer -= dt;
        _coyote -= dt;
        if (_jumpBuffer > 0) Jump();

        if (Sliding)
        {
            _slideAge += dt;
            _slideTime -= dt;
            // Segurar o comando prolonga a escorregada até um limite.
            if (_slideHeld && _slideAge < 1.1) _slideTime = Math.Max(_slideTime, .05);
        }

        if (Grounded && PlayerY > 0 && !OnPlatform())
        {
            Grounded = false;
            _coyote = .1;
            _jumpsLeft = 1;
        }

        if (!Grounded)
        {
            var previous = PlayerY;
            _velocityY -= Gravity * dt;
            PlayerY += _velocityY * dt;
            _spin = Math.Max(0, _spin - dt * 15);

            var floor = _velocityY <= 0 ? LandingHeight(previous) : 0;
            if (PlayerY <= floor)
            {
                PlayerY = floor;
                _velocityY = _spin = 0;
                Grounded = true;
                _jumpsLeft = 2;
                Burst(PlayerX, PlayerY, 5, 0x9a86b8, 110);
                if (_slideHeld && floor == 0) StartSlide();
            }
        }
    }

    private void TakeHit(Entity? source)
    {
        if (Invulnerable || Phase != Phase.Playing) return;
        if (source is { Kind: not Kind.Boss }) source.Dead = true;
        _shake = .35;

        if (Has(Power.Shield))
        {
            PowerTime[(int)Power.Shield] = 0;
            _invulnerable = 1;
            Play(Sfx.ShieldBreak);
            Burst(PlayerX, PlayerY + 40, 18, 0x4ab8ff, 320);
            return;
        }

        Lives--;
        Combo = 0;
        _invulnerable = 1.6;
        Rumble?.Invoke(120);
        Burst(PlayerX, PlayerY + 40, 20, 0xff7a1a, 340);
        if (Lives > 0)
        {
            Play(Sfx.Hit);
            return;
        }

        _velocityY = 700;
        _slideTime = 0;
        Play(Sfx.GameOver);
        SetPhase(Phase.Dying);
    }

    private void AddCombo(double x, double y, int points)
    {
        Combo++;
        _comboTime = ComboWindow;
        BestCombo = Math.Max(BestCombo, Combo);
        Missions.Reach(Goal.Combo, Combo);
        AddScore(points, x, y);
    }

    private void AddScore(int points, double x, double y)
    {
        var total = points * Multiplier * (Has(Power.Double) ? 2 : 1);
        Score += total;
        Float($"+{total}", x, y, 0xffe08a, 24);
    }

    private void ShowBanner(string title, string detail = "")
    {
        Banner = title;
        BannerDetail = detail;
        _bannerTime = 2.4;
    }

    private void Play(Sfx sound) => Sound?.Invoke(sound);
}
