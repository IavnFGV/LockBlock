using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace LockBlock;

internal static class TrayIconFactory
{
    internal static Icon Create(bool enabled)
    {
        using var bitmap = new Bitmap(32, 32);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            Color color = enabled ? Color.FromArgb(35, 170, 90) : Color.FromArgb(115, 115, 115);
            using var fill = new SolidBrush(color);
            using var stroke = new Pen(Color.White, 2.2f);

            graphics.FillEllipse(fill, 1, 1, 30, 30);
            graphics.DrawArc(stroke, 10, 6, 12, 13, 180, -180);
            graphics.DrawRectangle(stroke, 8, 14, 16, 11);

            if (enabled)
            {
                using var slash = new Pen(Color.FromArgb(235, 55, 55), 3.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                graphics.DrawLine(slash, 7, 25, 25, 7);
            }
        }

        IntPtr iconHandle = bitmap.GetHicon();
        try
        {
            using Icon temporary = Icon.FromHandle(iconHandle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr iconHandle);
}
