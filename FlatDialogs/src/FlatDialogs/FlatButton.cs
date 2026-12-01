using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FlatDialogs
{
    /// <summary>
    /// 그라데이션 입체 버튼. 일반(회색) / 강조(종류 색) / 닫기(✕) 세 가지 모양.
    /// 글자는 GDI+로 그려 Pretendard 개인 글꼴도 표시됩니다.
    /// </summary>
    [ToolboxItem(false)]
    public class FlatButton : Control, IButtonControl
    {
        public enum ButtonStyle { Normal, Primary, Close }

        private bool _hover, _pressed, _isDefault;
        private float _scale = 1f;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public DialogResult DialogResult { get; set; }
        public ButtonStyle Style { get; set; }
        public KindColors Accent { get; set; } = Palette.Of(DialogKind.Info);

        /// <summary>DPI 배율 (96dpi = 1.0).</summary>
        public float UiScale
        {
            get => _scale;
            set { _scale = value; Invalidate(); }
        }

        public void NotifyDefault(bool value)
        {
            if (_isDefault == value) return;
            _isDefault = value;
            Invalidate();
        }

        public void PerformClick()
        {
            if (CanSelect) OnClick(EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            var form = FindForm();
            if (form != null && DialogResult != DialogResult.None)
                form.DialogResult = DialogResult;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _pressed = true; Focus(); Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { _pressed = true; Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { PerformClick(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && _pressed)
            {
                _pressed = false;
                Invalidate();
                PerformClick();
                e.Handled = true;
            }
            base.OnKeyUp(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { _pressed = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            if (Style == ButtonStyle.Close)
            {
                PaintClose(g);
                return;
            }

            float s = _scale;
            float press = _pressed ? 1f * s : 0f;
            var rect = new RectangleF(1f * s, 0.5f * s + press, Width - 2f * s, Height - 2.5f * s);
            float radius = 7f * s;
            bool primary = Style == ButtonStyle.Primary;

            // 바닥 그림자 (눌렸을 때는 생략)
            if (!_pressed)
            {
                using (var sp = Shapes.RoundRect(new RectangleF(rect.X, rect.Y + 1.5f * s, rect.Width, rect.Height), radius))
                using (var sb = new SolidBrush(Color.FromArgb(primary ? 55 : 32, 0, 0, 0)))
                    g.FillPath(sb, sp);
            }

            using (var path = Shapes.RoundRect(rect, radius))
            {
                Color top, bottom, border;
                if (primary)
                {
                    top = Accent.Top; bottom = Accent.Bottom; border = Accent.Bottom;
                    if (_hover) { top = Shapes.Lerp(top, Color.White, 0.10f); bottom = Shapes.Lerp(bottom, Color.White, 0.08f); }
                    if (_pressed) { var t = top; top = bottom; bottom = t; }
                }
                else
                {
                    top = Palette.ButtonTop;
                    bottom = _hover ? Palette.ButtonHoverBottom : Palette.ButtonBottom;
                    border = Palette.ButtonBorder;
                    if (_pressed) { top = Palette.ButtonHoverBottom; bottom = Palette.ButtonTop; }
                }

                using (var lg = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
                    g.FillPath(lg, path);

                // 위쪽 안쪽 하이라이트
                if (!_pressed)
                {
                    using (var hl = new Pen(Color.FromArgb(primary ? 90 : 255, 255, 255, 255), 1f * s))
                    {
                        float y = rect.Top + 1.2f * s;
                        g.DrawLine(hl, rect.Left + radius * 0.8f, y, rect.Right - radius * 0.8f, y);
                    }
                }

                using (var bp = new Pen(border, 1f * s))
                    g.DrawPath(bp, path);

                // 포커스 / 기본 버튼 표시
                if (Focused && ShowFocusCues || (_isDefault && !primary))
                {
                    var fr = RectangleF.Inflate(rect, 2.5f * s, 2.5f * s);
                    fr.Intersect(new RectangleF(0, 0, Width - 0.5f, Height - 0.5f));
                    using (var fp = Shapes.RoundRect(fr, radius + 2f * s))
                    using (var pen = new Pen(Color.FromArgb(150, Accent.Bottom), 1.5f * s))
                        g.DrawPath(pen, fp);
                }

                // 글자
                var textColor = primary ? Accent.OnAccent : Palette.ButtonText;
                using (var font = FontProvider.Create(13.5f * s, primary ? FontStyle.Bold : FontStyle.Regular))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    if (primary)
                    {
                        // 글자 엠보스: 흰 글자는 아래로 어두운 그림자, 노랑 위 어두운 글자는 밝은 그림자
                        var embossColor = Accent.OnAccent.GetBrightness() > 0.5f
                            ? Color.FromArgb(60, 0, 0, 0) : Color.FromArgb(100, 255, 255, 255);
                        using (var eb = new SolidBrush(embossColor))
                            g.DrawString(Text, font, eb, new RectangleF(rect.X, rect.Y + 1f * s, rect.Width, rect.Height), sf);
                    }
                    using (var tb = new SolidBrush(textColor))
                        g.DrawString(Text, font, tb, rect, sf);
                }
            }
        }

        private void PaintClose(Graphics g)
        {
            float s = _scale;
            var rect = new RectangleF(0, 0, Width - 1, Height - 1);
            if (_hover || _pressed || (Focused && ShowFocusCues))
            {
                using (var bg = Shapes.RoundRect(rect, 6f * s))
                using (var b = new SolidBrush(Color.FromArgb(_pressed ? 30 : 18, 0, 0, 0)))
                    g.FillPath(b, bg);
            }

            float c = 4.5f * s;
            float cx = Width / 2f, cy = Height / 2f;
            var color = _hover ? Palette.Title : Palette.CloseGlyph;
            using (var pen = new Pen(color, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, cx - c, cy - c, cx + c, cy + c);
                g.DrawLine(pen, cx + c, cy - c, cx - c, cy + c);
            }
        }
    }
}
