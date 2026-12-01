using System.Windows;
using System.Windows.Media;
using EagleEye.App.Art;
using EagleEye.App.Services;
using EagleEye.Core;

namespace EagleEye.App.Controls;

/// <summary>
/// Agent Talon, full body, at a whole-number scale so the pixels stay sharp. Near a holiday he wears his costume.
/// The control's size is always the normal sprite's size; costume parts (a hat, a turkey) reach out over its edges.
/// </summary>
public sealed class TalonSprite : FrameworkElement
{
    public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register(
        nameof(Scale), typeof(double), typeof(TalonSprite),
        new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public double Scale { get => (double)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

    public static int Rows => TalonArt.Rows.Length;
    public static int Columns => TalonArt.Rows[0].Length;

    private sealed record Look(int OriginX, int OriginY, IReadOnlyList<(Brush Brush, Geometry Shape)> Layers);

    private static readonly Dictionary<Holiday, Look> Looks = new();

    public TalonSprite()
    {
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        Loaded += (_, _) => HolidayCostume.Changed += Redraw;
        Unloaded += (_, _) => HolidayCostume.Changed -= Redraw;
    }

    private void Redraw()
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    // A costume that reaches above his head (a tall hat) gets extra room on top,
    // so it does not run into the speech bubble.
    private static int HeadRoom => Math.Max(0, LookFor(HolidayCostume.Current).OriginY);

    protected override Size MeasureOverride(Size available) => new(Columns * Scale, (Rows + HeadRoom) * Scale);

    protected override void OnRender(DrawingContext dc)
    {
        var look = LookFor(HolidayCostume.Current);
        dc.PushTransform(new TransformGroup
        {
            Children = { new TranslateTransform(-look.OriginX, Math.Max(0, look.OriginY) - look.OriginY), new ScaleTransform(Scale, Scale) },
        });
        foreach (var (brush, shape) in look.Layers) dc.DrawGeometry(brush, null, shape);
        dc.Pop();
    }

    private static Look LookFor(Holiday holiday)
    {
        if (Looks.TryGetValue(holiday, out var look)) return look;
        var rows = holiday switch
        {
            Holiday.Halloween => TalonArt.Halloween,
            Holiday.Christmas => TalonArt.Christmas,
            Holiday.NewYear => TalonArt.NewYear,
            Holiday.Valentine => TalonArt.Valentine,
            Holiday.StPatrick => TalonArt.StPatrick,
            Holiday.Easter => TalonArt.Easter,
            Holiday.July4 => TalonArt.July4,
            Holiday.Thanksgiving => TalonArt.Thanksgiving,
            _ => TalonArt.Rows,
        };
        var (ox, oy) = holiday == Holiday.None ? (0, 0) : TalonArt.Origins[holiday.ToString()];
        look = new Look(ox, oy, BuildLayers(rows));
        Looks[holiday] = look;
        return look;
    }

    /// <summary>One geometry per color, with one rectangle per run of same-colored pixels in a row.</summary>
    private static List<(Brush, Geometry)> BuildLayers(string[] rows)
    {
        var shapes = new Dictionary<char, StreamGeometry>();
        var writers = new Dictionary<char, StreamGeometryContext>();
        for (var y = 0; y < rows.Length; y++)
        {
            var row = rows[y];
            for (var x = 0; x < row.Length;)
            {
                var c = row[x];
                var run = 1;
                while (x + run < row.Length && row[x + run] == c) run++;
                if (c != '.')
                {
                    if (!writers.TryGetValue(c, out var ctx))
                    {
                        var g = new StreamGeometry();
                        shapes[c] = g;
                        writers[c] = ctx = g.Open();
                    }
                    ctx.BeginFigure(new Point(x, y), true, true);
                    ctx.PolyLineTo(new[] { new Point(x + run, y), new Point(x + run, y + 1), new Point(x, y + 1) }, false, false);
                }
                x += run;
            }
        }
        var layers = new List<(Brush, Geometry)>();
        foreach (var (c, ctx) in writers)
        {
            ctx.Close();
            shapes[c].Freeze();
            var rgb = TalonArt.Colors[c];
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            layers.Add((brush, shapes[c]));
        }
        return layers;
    }
}
