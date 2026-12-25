using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

internal static class Baseline
{
    public static ScenePath Straight(DesignSettings settings, Frame frame, double y)
    {
        var path = new PathBuilder(settings).MoveTo(frame.X, y).LineTo(frame.Right, y);
        return new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
    }

    /// <summary>Grundkreis aus kubischen Bögen von höchstens 45 Grad.</summary>
    public static ScenePath Circular(DesignSettings settings, RadialLayout layout, double startAngle)
    {
        var segments = (int)Math.Ceiling(layout.SweepRadians / (Math.PI / 4));
        var step = layout.SweepRadians / segments;
        var handle = 4.0 / 3 * Math.Tan(step / 4) * layout.BaseRadius;
        var path = new PathBuilder(settings);
        var from = PointAt(startAngle);
        path.MoveTo(from.X, from.Y);

        for (var i = 0; i < segments; i++)
        {
            var angle = startAngle + i * step;
            var next = angle + step;
            var to = PointAt(next);
            path.CurveTo(
                from.X - handle * Math.Sin(angle), from.Y + handle * Math.Cos(angle),
                to.X + handle * Math.Sin(next), to.Y - handle * Math.Cos(next),
                to.X, to.Y);
            from = to;
        }

        return new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);

        Point PointAt(double angle)
        {
            return new Point(
                layout.CenterX + layout.BaseRadius * Math.Cos(angle),
                layout.CenterY + layout.BaseRadius * Math.Sin(angle));
        }
    }
}
