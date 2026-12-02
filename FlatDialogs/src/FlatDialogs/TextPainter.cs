using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FlatDialogs
{
    /// <summary>글자 출력 방식.</summary>
    public enum TextRenderMode
    {
        /// <summary>GDI(TextRenderer). Windows 기본 컨트롤과 같은 선명한 ClearType. 기본값.</summary>
        Gdi,
        /// <summary>GDI+(Graphics.DrawString). 시스템이 ClearType이면 ClearTypeGridFit 사용.</summary>
        GdiPlus
    }

    /// <summary>
    /// 측정과 그리기를 한 방식으로 통일하는 글자 도우미.
    /// GDI 모드에서는 시스템 글꼴 다듬기 설정(ClearType 켜짐/꺼짐)을 그대로 따릅니다.
    /// </summary>
    internal static class TextPainter
    {
        public static TextRenderMode Mode { get; set; } = TextRenderMode.Gdi;

        private const TextFormatFlags WrapFlags =
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping |
            TextFormatFlags.PreserveGraphicsTranslateTransform;

        private const TextFormatFlags CenterFlags =
            TextFormatFlags.SingleLine | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping |
            TextFormatFlags.PreserveGraphicsTranslateTransform;

        /// <summary>시스템 글꼴 다듬기가 ClearType인지 여부.</summary>
        private static bool SystemClearType =>
            SystemInformation.IsFontSmoothingEnabled && SystemInformation.FontSmoothingType == 2;

        /// <summary>GDI+ 모드에서 쓸 렌더링 힌트.</summary>
        public static void Prepare(Graphics g)
        {
            if (Mode == TextRenderMode.GdiPlus)
                g.TextRenderingHint = SystemClearType
                    ? TextRenderingHint.ClearTypeGridFit
                    : TextRenderingHint.AntiAliasGridFit;
        }

        /// <summary>주어진 폭에서 줄바꿈했을 때의 크기.</summary>
        public static SizeF Measure(Graphics g, string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return new SizeF(width, 0);

            if (Mode == TextRenderMode.Gdi)
            {
                var sz = TextRenderer.MeasureText(g, text, font, new Size(width, int.MaxValue), WrapFlags);
                return new SizeF(Math.Min(sz.Width, width), sz.Height);
            }

            Prepare(g);
            using (var sf = WrapFormat())
                return g.MeasureString(text, font, width, sf);
        }

        /// <summary>한 줄 글자 폭 (버튼 폭 계산용).</summary>
        public static float MeasureLine(Graphics g, string text, Font font)
        {
            if (Mode == TextRenderMode.Gdi)
                return TextRenderer.MeasureText(g, text ?? string.Empty, font, new Size(int.MaxValue, int.MaxValue), CenterFlags).Width;

            Prepare(g);
            return g.MeasureString(text ?? string.Empty, font).Width;
        }

        /// <summary>왼쪽 정렬, 줄바꿈 글자.</summary>
        public static void DrawWrapped(Graphics g, string text, Font font, RectangleF bounds, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;

            if (Mode == TextRenderMode.Gdi)
            {
                TextRenderer.DrawText(g, text, font, Rectangle.Round(bounds), Opaque(color), WrapFlags);
                return;
            }

            Prepare(g);
            using (var sf = WrapFormat())
            using (var b = new SolidBrush(color))
                g.DrawString(text, font, b, bounds, sf);
        }

        /// <summary>가운데 정렬 한 줄 글자 (버튼).</summary>
        public static void DrawCentered(Graphics g, string text, Font font, RectangleF bounds, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;

            if (Mode == TextRenderMode.Gdi)
            {
                TextRenderer.DrawText(g, text, font, Rectangle.Round(bounds), Opaque(color), CenterFlags);
                return;
            }

            Prepare(g);
            using (var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            using (var b = new SolidBrush(color))
                g.DrawString(text, font, b, bounds, sf);
        }

        private static StringFormat WrapFormat() =>
            new StringFormat(StringFormat.GenericDefault) { Trimming = StringTrimming.None };

        // GDI는 글자색 알파를 무시하므로 불투명 색만 넘김
        private static Color Opaque(Color c) => c.A == 255 ? c : Color.FromArgb(255, c);
    }
}
