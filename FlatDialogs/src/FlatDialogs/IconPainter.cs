using System.Drawing;
using System.Drawing.Drawing2D;

namespace FlatDialogs
{
    /// <summary>
    /// 종류별 아이콘을 벡터로 그립니다 (48x48 좌표계 기준, DPI와 무관하게 선명).
    /// 시안 A: 컬러 탭 위에 흰 도형 + 진한 색 기호.
    /// </summary>
    internal static class IconPainter
    {
        public static void Draw(Graphics g, DialogKind kind, RectangleF bounds, Color shapeColor, Color symbolColor)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(bounds.X, bounds.Y);
            g.ScaleTransform(bounds.Width / 48f, bounds.Height / 48f);

            // 아래쪽으로 떨어지는 작은 그림자
            using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
            {
                g.TranslateTransform(0, 1.6f);
                FillShape(g, kind, shadow);
                g.TranslateTransform(0, -1.6f);
            }

            using (var shape = new SolidBrush(shapeColor))
                FillShape(g, kind, shape);

            using (var sym = new SolidBrush(symbolColor))
            using (var pen = new Pen(symbolColor) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (kind)
                {
                    case DialogKind.Info:
                        g.FillEllipse(sym, 21f, 11.5f, 6f, 6f);
                        using (var bar = Shapes.RoundRect(new RectangleF(21.2f, 20f, 5.6f, 16f), 2.8f)) g.FillPath(sym, bar);
                        break;

                    case DialogKind.Question:
                        pen.Width = 4.4f;
                        using (var q = new GraphicsPath())
                        {
                            // 중심 (24,18.5), 반지름 6.5인 호 + 아래로 내려오는 곡선
                            q.AddArc(17.5f, 12f, 13f, 13f, 180f, 243.4f);
                            q.AddBezier(26.9f, 24.3f, 25.0f, 25.3f, 24.0f, 26.4f, 24.0f, 28.5f);
                            q.AddLine(24.0f, 28.5f, 24.0f, 29.5f);
                            g.DrawPath(pen, q);
                        }
                        g.FillEllipse(sym, 21.2f, 32.7f, 5.6f, 5.6f);
                        break;

                    case DialogKind.Error:
                        pen.Width = 4.6f;
                        g.DrawLine(pen, 17f, 17f, 31f, 31f);
                        g.DrawLine(pen, 31f, 17f, 17f, 31f);
                        break;

                    case DialogKind.Warning:
                        using (var bar = Shapes.RoundRect(new RectangleF(21.4f, 15f, 5.2f, 14f), 2.6f)) g.FillPath(sym, bar);
                        g.FillEllipse(sym, 21.1f, 31.1f, 5.8f, 5.8f);
                        break;
                }
            }

            g.Restore(state);
        }

        private static void FillShape(Graphics g, DialogKind kind, Brush brush)
        {
            if (kind == DialogKind.Warning)
            {
                // 둥근 꼭짓점 삼각형: 채우고 같은 색 둥근 선으로 한 번 더 그림
                var pts = new[] { new PointF(24f, 7.5f), new PointF(42.5f, 39.5f), new PointF(5.5f, 39.5f) };
                g.FillPolygon(brush, pts);
                using (var pen = new Pen(brush, 4f) { LineJoin = LineJoin.Round })
                    g.DrawPolygon(pen, pts);
            }
            else
            {
                g.FillEllipse(brush, 4f, 4f, 40f, 40f);
            }
        }
    }
}
