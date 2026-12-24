using System.Text;

namespace PumpkinRun.Game;

/// <summary>
/// Acumula os comandos de desenho de um quadro em um único vetor de números.
/// Assim o C# cruza a fronteira com o navegador só uma vez por quadro.
/// </summary>
public sealed class DrawList
{
    private double[] _data = new double[4096];
    private int _count;
    private int _labelCount;
    private readonly StringBuilder _labels = new();

    public Span<double> Commands => _data.AsSpan(0, _count);
    public string Labels => _labels.ToString();

    public void Clear()
    {
        _count = 0;
        _labelCount = 0;
        _labels.Clear();
    }

    public void Camera(double width, double height, double x, double y) => Push([0, width, height, x, y]);

    public void Image(Sprite sprite, double x, double y, double w, double h, int frame = 0, bool flip = false, double rotation = 0, double alpha = 1, bool flash = false) =>
        Push([1, (int)sprite, frame, x, y, w, h, flip ? 1 : 0, rotation, alpha, flash ? 1 : 0]);

    public void Rect(double x, double y, double w, double h, int color, double alpha = 1) => Push([2, x, y, w, h, color, alpha]);

    public void Circle(double x, double y, double radius, int color, double alpha = 1) => Push([3, x, y, radius, color, alpha]);

    public void Glow(double x, double y, double radius, int color, double alpha = 1) => Push([4, x, y, radius, color, alpha]);

    public void Text(string text, double x, double y, double size, int color, double alpha = 1)
    {
        if (_labelCount > 0) _labels.Append('\n');
        _labels.Append(text);
        Push([5, _labelCount++, x, y, size, color, alpha]);
    }

    private void Push(ReadOnlySpan<double> values)
    {
        if (_count + values.Length > _data.Length) Array.Resize(ref _data, _data.Length * 2);
        values.CopyTo(_data.AsSpan(_count));
        _count += values.Length;
    }
}
