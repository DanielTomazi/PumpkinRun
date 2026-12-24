using System.Runtime.Versioning;
using PumpkinRun.Game;

namespace PumpkinRun.Interop;

/// <summary>Efeitos sonoros sintetizados na hora, sem arquivos de áudio extras.</summary>
[SupportedOSPlatform("browser")]
public static class SoundPlayer
{
    private readonly record struct Note(string Wave, double From, double To, double Duration, double Volume, double Delay = 0);

    private static readonly Dictionary<Sfx, Note[]> Sounds = new()
    {
        [Sfx.Jump] = [new("square", 260, 520, .14, .12)],
        [Sfx.DoubleJump] = [new("square", 380, 820, .16, .12)],
        [Sfx.Slide] = [new("noise", 1800, 300, .28, .22)],
        [Sfx.Shoot] = [new("triangle", 900, 260, .11, .3)],
        [Sfx.Empty] = [new("square", 140, 110, .08, .1)],
        [Sfx.Candy] = [new("sine", 880, 1320, .09, .2)],
        [Sfx.Item] = [new("triangle", 520, 540, .09, .3), new("triangle", 780, 800, .1, .3, .08), new("triangle", 1040, 1060, .16, .3, .16)],
        [Sfx.Stomp] = [new("sine", 240, 70, .16, .5), new("noise", 900, 200, .1, .2)],
        [Sfx.Kill] = [new("sawtooth", 420, 90, .16, .16), new("noise", 1400, 200, .12, .2)],
        [Sfx.Hit] = [new("sawtooth", 220, 60, .32, .3), new("noise", 700, 100, .25, .35)],
        [Sfx.ShieldBreak] = [new("triangle", 1400, 300, .3, .3), new("noise", 5000, 800, .22, .2)],
        [Sfx.Rage] = [new("sawtooth", 90, 420, .6, .28), new("noise", 300, 2600, .6, .25)],
        [Sfx.BossIn] = [new("sawtooth", 110, 104, .4, .3), new("sawtooth", 92, 88, .4, .3, .42), new("sawtooth", 78, 60, .8, .35, .84)],
        [Sfx.BossHit] = [new("square", 200, 130, .09, .2)],
        [Sfx.BossOut] = [new("noise", 1600, 80, .9, .5), new("square", 523, 523, .14, .14, .3), new("square", 659, 659, .14, .14, .45), new("square", 784, 784, .3, .14, .6)],
        [Sfx.Mission] = [new("triangle", 660, 660, .12, .3), new("triangle", 880, 880, .25, .3, .12)],
        [Sfx.Count] = [new("square", 440, 440, .1, .12)],
        [Sfx.Go] = [new("square", 880, 880, .28, .13)],
        [Sfx.GameOver] = [new("triangle", 440, 420, .2, .35), new("triangle", 330, 315, .2, .35, .2), new("triangle", 220, 110, .6, .4, .4)],
        [Sfx.NearMiss] = [new("sine", 1200, 1700, .1, .16)],
        [Sfx.Buy] = [new("triangle", 700, 720, .08, .3), new("triangle", 1050, 1080, .18, .3, .09)],
        [Sfx.Bolt] = [new("noise", 3000, 700, .14, .2), new("triangle", 500, 200, .1, .15)]
    };

    public static void Play(Sfx sound)
    {
        foreach (var n in Sounds[sound]) Browser.Tone(n.Wave, n.From, n.To, n.Duration, n.Volume, n.Delay);
    }
}
