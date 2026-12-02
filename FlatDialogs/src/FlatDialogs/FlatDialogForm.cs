using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;
using static FlatDialogs.NativeMethods;

namespace FlatDialogs
{
    /// <summary>
    /// 시안 A "컬러 탭 카드" 다이얼로그.
    /// 프레임리스 + 둥근 모서리 + 회색 그라데이션 바탕 + 왼쪽 컬러 탭(꼭지, 광택) + 그림자.
    /// 직접 쓰기보다 <see cref="FlatDialog"/>의 정적 메서드를 사용하세요.
    /// </summary>
    public sealed class FlatDialogForm : Form
    {
        // 96dpi 기준 레이아웃 값 (px)
        private const float MinWidth = 560f;    // 기본(최소) 폭
        private const float MaxWidth = 820f;    // 긴 글이면 이 폭까지 넓어지고 그 다음은 줄바꿈
        private const float TabWidth = 46f;
        private const float PadLeft = 24f;      // 탭 오른쪽 끝에서 본문까지
        private const float PadTop = 18f;
        private const float PadRight = 40f;     // 닫기 버튼 자리
        private const float PadEdge = 20f;      // 메시지/버튼 오른쪽 여백
        private const float PadBottom = 12f;     // 버튼 아래 여백 (Windows 대화상자 기준 약 11px)
        private const float ButtonEdge = 12f;    // 버튼 오른쪽 여백 (아래 여백과 같게)
        private const float CornerRadius = 14f;
        private const float NotchTop = 22f;
        private const float NotchSize = 8f;
        private const float IconSize = 28f;
        private const float ButtonHeight = 32f;
        private const float ButtonMinWidth = 84f;
        private const float ButtonGap = 8f;
        private const float ButtonTopGap = 20f; // 본문과 버튼 줄 사이 최소 간격
        private const float MinHeight = 140f;

        private readonly DialogKind _kind;
        private readonly KindColors _colors;
        private readonly string _title;
        private readonly string _message;
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly FlatButton _close;

        private Font _labelFont, _titleFont, _messageFont;
        private RectangleF _labelRect, _titleRect, _messageRect;
        private float _scale = 1f;
        private bool _dwmRounded;
        private ShadowForm _shadow;

        public FlatDialogForm(DialogKind kind, string title, string message, DialogButtons buttons)
        {
            _kind = kind;
            _colors = Palette.Of(kind);
            _title = title ?? string.Empty;
            _message = message ?? string.Empty;

            Text = _title;                      // 작업 표시줄/Alt+Tab, 화면 낭독기용
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None; // DPI는 직접 계산
            ShowInTaskbar = false;
            KeyPreview = true;
            BackColor = Palette.BodyBottom;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);

            foreach (var spec in ButtonSpecs(buttons))
            {
                var b = new FlatButton
                {
                    Text = spec.Text,
                    DialogResult = spec.Result,
                    Style = _buttons.Count == 0 ? FlatButton.ButtonStyle.Primary : FlatButton.ButtonStyle.Normal,
                    Accent = _colors,
                    TabIndex = _buttons.Count
                };
                _buttons.Add(b);
                Controls.Add(b);
            }

            AcceptButton = _buttons[0];
            CancelButton = FindCancel(_buttons);

            _close = new FlatButton
            {
                Style = FlatButton.ButtonStyle.Close,
                DialogResult = ((FlatButton)CancelButton).DialogResult,
                Accent = _colors,
                TabStop = false,
                AccessibleName = DialogStrings.Cancel
            };
            Controls.Add(_close);
        }

        /// <summary>그림자 창 사용 여부 (기본 true).</summary>
        public bool UseShadow { get; set; } = true;

        /// <summary>표시할 때 시스템 알림음 재생 여부 (기본 true).</summary>
        public bool PlaySound { get; set; } = true;

        // ------------------------------------------------------------------ 창 생성 / DPI

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Windows 11: DWM 둥근 모서리(안티앨리어싱). 실패하면 Windows 10 이하 → Region 사용
            _dwmRounded = TrySetDwmAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);
            if (_dwmRounded)
            {
                var c = Palette.DwmBorder;
                TrySetDwmAttribute(Handle, DWMWA_BORDER_COLOR, c.R | (c.G << 8) | (c.B << 16));
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            // WM_CREATE(OnHandleCreated) 안에서 크기를 정하면 WinForms가 기본 테두리/제목줄 크기를
            // 더해 창이 39px 커지고 버튼이 아래에서 떠 버림 → 창이 다 만들어진 뒤 배치
            Relayout();
            base.OnLoad(e);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            Relayout();
        }

        private void Relayout()
        {
            _scale = DeviceDpi / 96f;
            float s = _scale;

            _labelFont?.Dispose(); _titleFont?.Dispose(); _messageFont?.Dispose();
            _labelFont = FontProvider.Create(14f * s, FontStyle.Bold);
            _titleFont = FontProvider.Create(15.5f * s, FontStyle.Bold);
            _messageFont = FontProvider.Create(14f * s, FontStyle.Regular);

            float left = (TabWidth + PadLeft) * s;
            float y = PadTop * s;
            int width, height;

            using (var g = CreateGraphics())
            {
                // 폭: 가장 긴 줄이 들어가도록 MinWidth~MaxWidth 사이에서 결정
                float longest = TextPainter.MeasureLine(g, _title, _titleFont) + (PadRight - PadEdge) * s;
                foreach (var line in _message.Replace("\r\n", "\n").Split('\n'))
                    longest = Math.Max(longest, TextPainter.MeasureLine(g, line, _messageFont));
                width = (int)Math.Round(Math.Min(Math.Max(left + longest + PadEdge * s + 2f * s, MinWidth * s), MaxWidth * s));

                float textWidth = width - left - PadRight * s;
                var labelSize = TextPainter.Measure(g, DialogStrings.LabelOf(_kind), _labelFont, (int)textWidth);
                _labelRect = new RectangleF(left, y, textWidth, labelSize.Height);
                y += labelSize.Height + 1f * s;

                var titleSize = TextPainter.Measure(g, _title, _titleFont, (int)textWidth);
                _titleRect = new RectangleF(left, y, textWidth, titleSize.Height);
                y += titleSize.Height + 4f * s;

                // 메시지는 닫기 버튼 아래이므로 오른쪽 여백을 좁힘
                float msgWidth = width - left - PadEdge * s;
                var msgSize = TextPainter.Measure(g, _message, _messageFont, (int)msgWidth);
                _messageRect = new RectangleF(left, y, msgWidth, msgSize.Height);
                y += msgSize.Height;

                // 버튼: 오른쪽 아래 고정, 첫 번째(강조) 버튼이 가장 왼쪽
                float bh = ButtonHeight * s;
                height = (int)Math.Ceiling(Math.Max(y + (ButtonTopGap + ButtonHeight + PadBottom) * s, MinHeight * s));
                float by = height - PadBottom * s - bh;
                float x = width - ButtonEdge * s;
                var widths = new float[_buttons.Count];
                using (var bf = FontProvider.Create(13.5f * s, FontStyle.Bold))
                {
                    for (int i = 0; i < _buttons.Count; i++)
                        widths[i] = Math.Max(ButtonMinWidth * s, TextPainter.MeasureLine(g, _buttons[i].Text, bf) + 28f * s);
                }
                for (int i = _buttons.Count - 1; i >= 0; i--)
                {
                    x -= widths[i];
                    var b = _buttons[i];
                    b.UiScale = s;
                    b.Bounds = Rectangle.Round(new RectangleF(x, by, widths[i], bh + 3f * s));
                    x -= ButtonGap * s;
                }
            }

            // 테두리 없는 창이므로 창 크기 = 클라이언트 크기 (ClientSize는 테두리 보정이 끼어들 수 있음)
            Size = new Size(width, height);

            int cs = (int)Math.Round(24f * s);
            _close.UiScale = s;
            _close.Bounds = new Rectangle(width - cs - (int)(10 * s), (int)(8 * s), cs, cs);

            UpdateRegion();
            Invalidate();
        }

        private void UpdateRegion()
        {
            if (_dwmRounded) { Region = null; return; }
            using (var path = Shapes.RoundRect(new RectangleF(0, 0, Width, Height), CornerRadius * _scale))
                Region = new Region(path);
        }

        // ------------------------------------------------------------------ 표시 / 그림자

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (PlaySound) SoundOf(_kind)?.Play();

            if (UseShadow)
            {
                float radius = (_dwmRounded ? 8f : CornerRadius) * _scale;
                _shadow = new ShadowForm(this, _scale, radius, smoothEdges: !_dwmRounded);
                _shadow.Attach();
            }

            AcceptButton?.NotifyDefault(true);
            ((Control)AcceptButton)?.Focus();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _labelFont?.Dispose(); _titleFont?.Dispose(); _messageFont?.Dispose();
        }

        // ------------------------------------------------------------------ 입력

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            // 프레임리스 창 드래그: 제목줄을 잡은 것처럼 처리
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // Ctrl+C: 표준 MessageBox처럼 내용 복사
            if (e.Control && e.KeyCode == Keys.C)
            {
                try { Clipboard.SetText($"{DialogStrings.LabelOf(_kind)}\r\n{_title}\r\n\r\n{_message}"); }
                catch (System.Runtime.InteropServices.ExternalException) { }
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        // ------------------------------------------------------------------ 그리기

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // 배경은 OnPaint에서 한 번에 그림 (깜빡임 방지)
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float s = _scale;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var client = new RectangleF(0, 0, ClientSize.Width, ClientSize.Height);
            float radius = _dwmRounded ? 0f : CornerRadius * s;   // Win11은 DWM이 자름

            // 1) 회색 그라데이션 바탕
            using (var bg = new LinearGradientBrush(client, Palette.BodyTop, Palette.BodyBottom, LinearGradientMode.Vertical))
                g.FillRectangle(bg, client);

            // 2) 왼쪽 컬러 탭
            float tabW = TabWidth * s;
            var tab = new RectangleF(0, 0, tabW, client.Height);
            using (var tabPath = Shapes.RoundRect(tab, radius, 0, 0, radius))
            using (var tabBrush = new LinearGradientBrush(new RectangleF(0, 0, tabW, client.Height), _colors.Top, _colors.Bottom, 60f))
            {
                g.FillPath(tabBrush, tabPath);

                // 광택: 위쪽 절반에 흰색 반투명
                var gloss = new RectangleF(0, 0, tabW, client.Height * 0.5f);
                using (var gp = Shapes.RoundRect(gloss, radius, 0, 0, 0))
                using (var gb = new LinearGradientBrush(new RectangleF(0, -1, tabW, gloss.Height + 2),
                           Color.FromArgb(72, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillPath(gb, gp);

                // 위 하이라이트 선 / 오른쪽 경계 음영
                using (var hl = new Pen(Color.FromArgb(115, 255, 255, 255), 1f * s))
                    g.DrawLine(hl, radius, 0.5f * s, tabW, 0.5f * s);
                using (var edge = new Pen(Color.FromArgb(34, 0, 0, 0), 1f * s))
                    g.DrawLine(edge, tabW - 0.5f * s, 0, tabW - 0.5f * s, client.Height);

                // 3) 오른쪽을 가리키는 꼭지 (그림자 → 본체)
                float ny = NotchTop * s, n = NotchSize * s;
                var notch = new[]
                {
                    new PointF(tabW - 1f * s, ny),
                    new PointF(tabW + n, ny + n),
                    new PointF(tabW - 1f * s, ny + n * 2)
                };
                var notchShadow = Array.ConvertAll(notch, p => new PointF(p.X + 1.5f * s, p.Y + 1.5f * s));
                using (var ns = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                    g.FillPolygon(ns, notchShadow);
                var notchColor = Shapes.Lerp(_colors.Top, _colors.Bottom, (ny + n) / client.Height * 0.85f);
                using (var nb = new SolidBrush(notchColor))
                    g.FillPolygon(nb, notch);
            }

            // 4) 아이콘 (탭 중앙, 흰 도형 + 진한 기호)
            float icon = IconSize * s;
            var iconRect = new RectangleF((tabW - icon) / 2f, (client.Height - icon) / 2f, icon, icon);
            IconPainter.Draw(g, _kind, iconRect, Color.White, _colors.Bottom);

            // 5) 글자
            TextPainter.DrawWrapped(g, DialogStrings.LabelOf(_kind), _labelFont, _labelRect, _colors.Label);
            TextPainter.DrawWrapped(g, _title, _titleFont, _titleRect, Palette.Title);
            TextPainter.DrawWrapped(g, _message, _messageFont, _messageRect, Palette.Message);

            // 6) 테두리 + 안쪽 위 하이라이트
            if (!_dwmRounded)
            {
                var br = new RectangleF(0.5f, 0.5f, client.Width - 1f, client.Height - 1f);
                using (var bp = Shapes.RoundRect(br, radius - 0.5f))
                using (var pen = new Pen(Palette.Border, 1f))
                    g.DrawPath(pen, bp);
            }
            using (var hl = new Pen(Color.FromArgb(220, 255, 255, 255), 1f))
                g.DrawLine(hl, tabW + 1, 1.5f, client.Width - Math.Max(radius, 2f), 1.5f);
        }

        // ------------------------------------------------------------------ 도우미

        private struct ButtonSpec
        {
            public string Text;
            public DialogResult Result;
            public ButtonSpec(string text, DialogResult result) { Text = text; Result = result; }
        }

        private static IEnumerable<ButtonSpec> ButtonSpecs(DialogButtons buttons)
        {
            switch (buttons)
            {
                case DialogButtons.OKCancel:
                    return new[] { new ButtonSpec(DialogStrings.OK, DialogResult.OK), new ButtonSpec(DialogStrings.Cancel, DialogResult.Cancel) };
                case DialogButtons.YesNo:
                    return new[] { new ButtonSpec(DialogStrings.Yes, DialogResult.Yes), new ButtonSpec(DialogStrings.No, DialogResult.No) };
                case DialogButtons.YesNoCancel:
                    return new[] { new ButtonSpec(DialogStrings.Yes, DialogResult.Yes), new ButtonSpec(DialogStrings.No, DialogResult.No), new ButtonSpec(DialogStrings.Cancel, DialogResult.Cancel) };
                case DialogButtons.RetryCancel:
                    return new[] { new ButtonSpec(DialogStrings.Retry, DialogResult.Retry), new ButtonSpec(DialogStrings.Cancel, DialogResult.Cancel) };
                default:
                    return new[] { new ButtonSpec(DialogStrings.OK, DialogResult.OK) };
            }
        }

        /// <summary>Esc/닫기(✕)에 대응할 버튼: Cancel → No → 마지막 버튼.</summary>
        private static FlatButton FindCancel(List<FlatButton> list)
        {
            var cancel = list.Find(b => b.DialogResult == DialogResult.Cancel)
                         ?? list.Find(b => b.DialogResult == DialogResult.No);
            return cancel ?? list[list.Count - 1];
        }

        private static SystemSound SoundOf(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Question: return SystemSounds.Question;
                case DialogKind.Error: return SystemSounds.Hand;
                case DialogKind.Warning: return SystemSounds.Exclamation;
                default: return SystemSounds.Asterisk;
            }
        }
    }
}
