using System.Drawing;
using System.Drawing.Drawing2D;

namespace FlatDialogs
{
    internal static class Shapes
    {
        /// <summary>모서리별 반지름을 지정한 둥근 사각형 경로.</summary>
        public static GraphicsPath RoundRect(RectangleF r, float tl, float tr, float br, float bl)
        {
            var p = new GraphicsPath();
            if (tl > 0) p.AddArc(r.Left, r.Top, tl * 2, tl * 2, 180, 90); else p.AddLine(r.Left, r.Top, r.Left, r.Top);
            if (tr > 0) p.AddArc(r.Right - tr * 2, r.Top, tr * 2, tr * 2, 270, 90); else p.AddLine(r.Right, r.Top, r.Right, r.Top);
            if (br > 0) p.AddArc(r.Right - br * 2, r.Bottom - br * 2, br * 2, br * 2, 0, 90); else p.AddLine(r.Right, r.Bottom, r.Right, r.Bottom);
            if (bl > 0) p.AddArc(r.Left, r.Bottom - bl * 2, bl * 2, bl * 2, 90, 90); else p.AddLine(r.Left, r.Bottom, r.Left, r.Bottom);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius) =>
            RoundRect(r, radius, radius, radius, radius);

        public static Color Lerp(Color a, Color b, float t)
        {
            if (t < 0) t = 0; else if (t > 1) t = 1;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
