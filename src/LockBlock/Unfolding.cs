using System.Windows;
using System.Windows.Media;
using BusyGarden.Motion;
using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>
/// What is seen while an update is being installed, the table IN in docs/motion.md: the lantern is made anew rib by rib,
/// the berry flies in and lights up. Then it sways and shines until the program opens.
/// </summary>
internal static class Unfolding
{
    private const double Whole = 1.42, Up = .04; // The place of the lantern in a sign, as in LanternPainter.Sign.
    private const double Glimmer = .4; // The berry on the ground is alive: something is going on.

    internal static InstallMovie Movie()
    {
        var flower = Theme.Current!.Flower;
        var (lantern, painter) = (Lantern.Of(flower)!, new LanternPainter());
        return new((canvas, box, share) => Grow(canvas, box, painter, lantern, Now(), share))
        {
            Ready = (canvas, box, moment) => painter.Sign(canvas, box, lantern, new(Wait(moment)), Now()),
        };

        // The theme may change after the page has got the movie.
        LanternPainter.Colors Now() => new(ColorOf("SignFirst"), ColorOf("SignSecond"), ColorOf("Hero"), ColorOf("Ink"), flower.Lantern!);
        static Color ColorOf(string name) => ((SolidColorBrush)Application.Current.Resources[name]).Color;
    }

    private static void Grow(DrawingContext canvas, Rect box, LanternPainter painter, Lantern lantern, LanternPainter.Colors colors, double share)
    {
        var (size, pose) = (Math.Min(box.Width, box.Height), Pose(share));
        var unit = size / 2 / Whole;
        var picture = lantern.Draw(pose, size);
        // The glow of a berry on the ground would be cut by the edge of the window.
        painter.Draw(canvas, new Point(box.X + box.Width / 2, box.Y + box.Height / 2 - Up * unit), unit, picture with { Lines = Lines(picture.Lines, share), Calm = 1 - pose.Berry }, colors, pose.Light);
    }

    /// <summary>The husk opens for the berry, takes it and closes; the light is the last.</summary>
    internal static LanternPose Pose(double share) => new(
        .8 * Part(share, .66, .76) * (1 - Part(share, .88, .96)),
        1 - Part(share, .74, .88),
        Glimmer + (1 - Glimmer) * Part(share, .88, 1));

    /// <summary>From the calm lantern and back to it: the wind first, then the light runs along the ribs.</summary>
    internal static LanternPose Wait(double moment)
    {
        var (first, half) = (moment < .5, moment * 2 % 1);
        return LanternPose.Lit with { Turn = first ? LanternTurn.Sway : LanternTurn.Glow, Seconds = half * 2, Strength = Part(half, 0, .25) * (1 - Part(half, .75, 1)) };
    }

    /// <summary>First the stem, then the ribs from left to right, each from the stem down, and the paper between them after.</summary>
    internal static IReadOnlyList<LanternLine> Lines(IReadOnlyList<LanternLine> all, double share)
    {
        var shown = new List<LanternLine>();
        for (var i = 0; i < all.Count; i++)
        {
            var line = all[i];
            var side = Math.Clamp((line.Points[line.Points.Length / 2].X + .8) / 1.6, 0, 1); // 0 at the left, 1 at the right.
            var rib = line.Widths[0] > line.Widths[^1]; // Only a rib gets thinner.
            var from = i == all.Count - 1 ? 0 : rib ? .06 + .36 * side : .2 + .36 * side;
            if (Cut(line, Part(share, from, from + (i == all.Count - 1 ? .08 : .12))) is { } part) shown.Add(part);
        }
        return shown;
    }

    /// <summary>The beginning of a line; null when there is nothing of it yet.</summary>
    internal static LanternLine? Cut(LanternLine line, double part)
    {
        if (part <= 0) return null;
        if (part >= 1) return line;
        var (whole, rest) = ((int)(part * line.Lit.Length), part * line.Lit.Length % 1);
        var points = line.Points[..((whole + 1) * line.Step + 1)];
        var from = points[whole * line.Step];
        for (var i = whole * line.Step + 1; i < points.Length; i++) points[i] = (from.X + (points[i].X - from.X) * rest, from.Y + (points[i].Y - from.Y) * rest);
        return line with { Points = points, Lit = line.Lit[..(whole + 1)], Widths = line.Widths.Length == 1 ? line.Widths : line.Widths[..(whole + 1)] };
    }

    private static double Part(double share, double from, double to) => RaySignShape.Smooth(Math.Clamp((share - from) / (to - from), 0, 1));
}
