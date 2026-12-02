using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using EagleEye.App.Services;
using EagleEye.Core;

namespace EagleEye.App.Controls;

/// <summary>
/// Agent Talon's corner. Idle: a two-step bounce, and a new line every 30 to 60 seconds. <see cref="Say"/> pops the
/// bubble in with a few hard steps and types the text. With Windows animations turned off, nothing moves.
/// </summary>
public partial class TalonCorner : UserControl
{
    private static readonly double[] PopSteps = { 0.55, 0.85, 1.06, 1.0 };

    /// <summary>Talon's head is this many sprite pixels from the sprite's right edge: the bubble tail points there.</summary>
    private const int HeadFromRight = 24;

    private readonly DispatcherTimer _bounce = new() { Interval = TimeSpan.FromMilliseconds(480) };
    private readonly DispatcherTimer _pop = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly DispatcherTimer _type = new() { Interval = TimeSpan.FromMilliseconds(24) };
    private readonly DispatcherTimer _idle = new();
    private readonly DispatcherTimer _fly = new() { Interval = TimeSpan.FromMilliseconds(110) };
    private double _flyTime;
    private readonly Random _random = new();
    private string _text = "";
    private int _shown;
    private int _popStep;
    private bool _up;

    public TalonCorner()
    {
        InitializeComponent();
        _bounce.Tick += (_, _) => { _up = !_up; Bob.Y = _up ? -Sprite.Scale : 0; };
        _pop.Tick += OnPopTick;
        _type.Tick += OnTypeTick;
        _idle.Tick += (_, _) => SayIdle();
        _fly.Tick += OnFlyTick;
        Loaded += (_, _) =>
        {
            if (Animate) _bounce.Start();
            RestartIdle();
            PlaceTail();
        };
        Unloaded += (_, _) => { _bounce.Stop(); _pop.Stop(); _type.Stop(); _idle.Stop(); _fly.Stop(); };
    }

    /// <summary>
    /// While a scan runs, I take off and patrol like a spy plane: I lift up, glide left and back, and bank into
    /// each turn, in whole pixel steps. Off again when the scan ends.
    /// </summary>
    public bool Flying
    {
        get => _fly.IsEnabled;
        set
        {
            if (value == _fly.IsEnabled || !Animate) return;
            if (value)
            {
                _bounce.Stop();
                _flyTime = 0;
                _fly.Start();
            }
            else
            {
                _fly.Stop();
                Bank.Angle = 0;
                Bob.X = 0;
                Bob.Y = 0;
                _bounce.Start();
            }
        }
    }

    private void OnFlyTick(object? sender, EventArgs e)
    {
        _flyTime += 0.11;
        var s = Sprite.Scale;
        Bob.X = -Math.Round((1 - Math.Cos(_flyTime * 0.9)) * 6) * s;          // glide left and back, inside my column
        Bob.Y = -Math.Round(3 + Math.Sin(_flyTime * 2.2)) * s;                // up in the air, with a light bob
        Bank.Angle = Math.Round(-Math.Sin(_flyTime * 0.9) * 3) * 3;           // bank into the turns, in 3-degree steps
    }

    private static bool Animate => SystemParameters.ClientAreaAnimation;

    /// <summary>
    /// Family rule: the full body is about 1/4 of the window's inner height, kept between 180 and 300 pixels,
    /// at the largest whole pixel scale that fits.
    /// </summary>
    public static double ScaleFor(double windowHeight)
    {
        var target = Math.Clamp(windowHeight / 4, 180, 300);
        var scale = Math.Floor(target / TalonSprite.Rows);
        if (scale * TalonSprite.Rows < 180) scale = Math.Ceiling(180.0 / TalonSprite.Rows);
        return Math.Max(1, scale);
    }

    public void FitTo(double windowHeight)
    {
        var scale = ScaleFor(windowHeight);
        if (scale == Sprite.Scale) return;
        Sprite.Scale = scale;
        PlaceTail();
    }

    private void PlaceTail() => Tail.Margin = new Thickness(0, -3, 8 + HeadFromRight * Sprite.Scale - 9, 0);

    /// <summary>Shows a new line in the bubble (in capital letters, like all of Talon's lines).</summary>
    public void Say(string text, bool instantly = false)
    {
        _pop.Stop();
        _type.Stop();
        _text = text.ToUpperInvariant();
        SizeText.Text = _text;
        Bubble.Visibility = Visibility.Visible;
        RestartIdle();

        if (instantly || !Animate)
        {
            BubbleScale.ScaleX = BubbleScale.ScaleY = 1;
            BubbleText.Text = _text;
            return;
        }
        _shown = 0;
        BubbleText.Text = "";
        _popStep = 0;
        BubbleScale.ScaleX = BubbleScale.ScaleY = PopSteps[0];
        _pop.Start();
    }

    private void SayIdle()
    {
        var holiday = TalonLines.ForHoliday(HolidayCostume.Current);
        var lines = holiday.Count > 0 && _random.Next(2) == 0 ? holiday : TalonLines.Idle;
        Say(lines[_random.Next(lines.Count)]);
    }

    private void RestartIdle()
    {
        _idle.Stop();
        _idle.Interval = TimeSpan.FromSeconds(_random.Next(30, 61));
        _idle.Start();
    }

    private void OnPopTick(object? sender, EventArgs e)
    {
        _popStep++;
        if (_popStep >= PopSteps.Length)
        {
            _pop.Stop();
            _type.Start();
            return;
        }
        BubbleScale.ScaleX = BubbleScale.ScaleY = PopSteps[_popStep];
    }

    private void OnTypeTick(object? sender, EventArgs e)
    {
        _shown = Math.Min(_text.Length, _shown + 2);
        BubbleText.Text = _text[.._shown];
        if (_shown >= _text.Length) _type.Stop();
    }
}
