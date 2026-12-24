namespace PumpkinRun.Game;

/// <summary>Qualquer objeto do mundo. X é a esquerda e Y é a altura da base em relação ao chão.</summary>
public sealed class Entity(Kind kind, double x, double y, double width, double height)
{
    public Kind Kind { get; } = kind;
    public double X = x;
    public double Y = y;
    public double Width = width;
    public double Height = height;
    /// <summary>Velocidade própria, somada ao deslocamento do cenário.</summary>
    public double Vx;
    public double Vy;
    public double BaseY = y;
    public double Age;
    public double Timer;
    public double Flash;
    public int Hp = 1;
    public int MaxHp = 1;
    public int State;
    public bool Alternate;
    public bool Dead;
    public double ClosestGap = double.MaxValue;
    public bool Passed;

    public double Right => X + Width;
    public double Top => Y + Height;
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;

    public bool IsEnemy => Kind <= Kind.Bomb;
    public bool IsItem => Kind is >= Kind.Candy and <= Kind.Slow;
    public bool CanStomp => Kind is Kind.Hunter or Kind.Archer or Kind.Ninja or Kind.Diver or Kind.Bat;
    public bool CanShoot => Kind is Kind.Hunter or Kind.Archer or Kind.Ninja or Kind.Diver or Kind.Bat or Kind.Ghost or Kind.Bomb or Kind.Boss;

    public bool Overlaps(double left, double bottom, double right, double top) =>
        X < right && Right > left && Y < top && Top > bottom;
}

public struct Particle
{
    public double X, Y, Vx, Vy, Gravity, Life, MaxLife, Size;
    public int Color;
}

public sealed class FloatingText(string text, double x, double y, int color, double size)
{
    public string Text { get; } = text;
    public double X { get; } = x;
    public double Y = y;
    public double Life = 1;
    public int Color { get; } = color;
    public double Size { get; } = size;
}
