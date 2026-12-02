using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace FlatDialogs
{
    /// <summary>
    /// Pretendard 글꼴을 찾아 제공합니다.
    /// 찾는 순서: ① PC에 설치된 Pretendard ② <see cref="FontDirectory"/>의 Pretendard*.ttf
    /// ③ 맑은 고딕 ④ 시스템 메시지박스 글꼴.
    /// </summary>
    /// <remarks>
    /// 앱과 함께 배포한 TTF는 두 곳에 등록합니다.
    /// GDI+용 PrivateFontCollection(Font 객체 생성)과 GDI용 AddFontResourceEx(FR_PRIVATE, TextRenderer의 ClearType 출력).
    /// 둘 다 이 프로세스 안에서만 보이며 PC에 설치되지 않습니다.
    /// GDI+는 CFF 기반 .otf를 읽지 못하므로 반드시 .ttf를 사용하세요.
    /// </remarks>
    public static class FontProvider
    {
        public const string PreferredFamily = "Pretendard";

        private static readonly object Sync = new object();
        private static PrivateFontCollection _private;
        private static FontFamily _family;

        /// <summary>Pretendard TTF를 찾을 폴더. 기본값은 실행 폴더\Fonts.</summary>
        public static string FontDirectory { get; set; } =
            Path.Combine(AppContext.BaseDirectory, "Fonts");

        /// <summary>실제로 사용 중인 글꼴 패밀리.</summary>
        public static FontFamily Family
        {
            get
            {
                lock (Sync)
                {
                    return _family ?? (_family = Resolve());
                }
            }
        }

        /// <summary>Pretendard를 찾았는지 여부 (대체 글꼴이면 false).</summary>
        public static bool IsPretendard =>
            Family.Name.StartsWith(PreferredFamily, StringComparison.OrdinalIgnoreCase);

        /// <summary>픽셀 단위 글꼴 생성. 요청한 스타일이 없으면 Regular로 대체합니다.</summary>
        public static Font Create(float pixelSize, FontStyle style)
        {
            var family = Family;
            if (!family.IsStyleAvailable(style))
                style = family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            return new Font(family, pixelSize, style, GraphicsUnit.Pixel);
        }

        private static FontFamily Resolve()
        {
            // ① 설치된 글꼴
            using (var installed = new InstalledFontCollection())
            {
                var hit = installed.Families.FirstOrDefault(f =>
                    string.Equals(f.Name, PreferredFamily, StringComparison.OrdinalIgnoreCase));
                if (hit != null) return new FontFamily(hit.Name);
            }

            // ② 앱과 함께 배포한 TTF
            try
            {
                if (Directory.Exists(FontDirectory))
                {
                    var files = Directory.GetFiles(FontDirectory, "Pretendard*.ttf");
                    if (files.Length > 0)
                    {
                        _private = new PrivateFontCollection();
                        foreach (var file in files)
                        {
                            _private.AddFontFile(file);                                   // GDI+
                            NativeMethods.AddFontResourceEx(file, NativeMethods.FR_PRIVATE, IntPtr.Zero); // GDI
                        }

                        var fam = _private.Families.FirstOrDefault(f =>
                                      string.Equals(f.Name, PreferredFamily, StringComparison.OrdinalIgnoreCase))
                                  ?? _private.Families.FirstOrDefault();
                        if (fam != null) return fam;
                    }
                }
            }
            catch (Exception)
            {
                // 손상된 글꼴 파일 등은 무시하고 대체 글꼴 사용
            }

            // ③ 맑은 고딕 → ④ 시스템 글꼴
            try { return new FontFamily("Malgun Gothic"); }
            catch (ArgumentException) { return SystemFonts.MessageBoxFont.FontFamily; }
        }
    }
}
