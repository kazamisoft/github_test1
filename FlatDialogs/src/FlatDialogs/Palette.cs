using System.Drawing;

namespace FlatDialogs
{
    /// <summary>종류별 색상 세트 (시안 A).</summary>
    public readonly struct KindColors
    {
        public readonly Color Top;        // 그라데이션 위(밝은 색)
        public readonly Color Bottom;     // 그라데이션 아래(진한 색)
        public readonly Color OnAccent;   // 컬러 버튼 위 글자색
        public readonly Color Label;      // 종류 라벨 글자색

        public KindColors(Color top, Color bottom, Color onAccent, Color label)
        {
            Top = top; Bottom = bottom; OnAccent = onAccent; Label = label;
        }
    }

    internal static class Palette
    {
        public static readonly Color BodyTop = Color.FromArgb(253, 253, 254);
        public static readonly Color BodyBottom = Color.FromArgb(232, 234, 237);
        public static readonly Color Title = Color.FromArgb(27, 31, 36);
        public static readonly Color Message = Color.FromArgb(74, 82, 92);
        public static readonly Color Border = Color.FromArgb(31, 0, 0, 0);
        public static readonly Color DwmBorder = Color.FromArgb(200, 204, 210);

        public static readonly Color ButtonTop = Color.White;
        public static readonly Color ButtonBottom = Color.FromArgb(233, 236, 239);
        public static readonly Color ButtonHoverBottom = Color.FromArgb(223, 227, 232);
        public static readonly Color ButtonBorder = Color.FromArgb(185, 191, 199);
        public static readonly Color ButtonText = Color.FromArgb(42, 48, 56);
        public static readonly Color CloseGlyph = Color.FromArgb(122, 130, 140);

        public static KindColors Of(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Question:
                    return new KindColors(Color.FromArgb(0x4C, 0xAF, 0x50), Color.FromArgb(0x2E, 0x7D, 0x32), Color.White, Color.FromArgb(0x2E, 0x7D, 0x32));
                case DialogKind.Error:
                    return new KindColors(Color.FromArgb(0xEF, 0x53, 0x50), Color.FromArgb(0xC6, 0x28, 0x28), Color.White, Color.FromArgb(0xC6, 0x28, 0x28));
                case DialogKind.Warning:
                    return new KindColors(Color.FromArgb(0xFF, 0xC1, 0x07), Color.FromArgb(0xF2, 0x91, 0x00), Color.FromArgb(0x3A, 0x2A, 0x00), Color.FromArgb(0xB2, 0x6A, 0x00));
                default:
                    return new KindColors(Color.FromArgb(0x21, 0x96, 0xF3), Color.FromArgb(0x15, 0x65, 0xC0), Color.White, Color.FromArgb(0x15, 0x65, 0xC0));
            }
        }
    }
}
