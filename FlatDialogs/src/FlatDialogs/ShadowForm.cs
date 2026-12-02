using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using static FlatDialogs.NativeMethods;

namespace FlatDialogs
{
    /// <summary>
    /// 다이얼로그 바로 뒤에 붙는 반투명 그림자 창 (32bpp 픽셀 단위 알파, UpdateLayeredWindow).
    /// 본 폼에 레이어드 윈도우를 쓰면 자식 컨트롤이 그려지지 않으므로 그림자를 별도 창으로 분리합니다.
    /// Region으로 모서리를 자른 경우(Windows 10) 계단 현상을 가리기 위해 가장자리를 안티앨리어싱으로 한 번 더 그립니다.
    /// </summary>
    internal sealed class ShadowForm : Form
    {
        private readonly Form _target;
        private readonly float _scale;
        private readonly float _radius;
        private readonly bool _smoothEdges;
        private int _blur, _offsetY;

        public ShadowForm(Form target, float scale, float radius, bool smoothEdges)
        {
            _target = target;
            _scale = scale;
            _radius = radius;
            _smoothEdges = smoothEdges;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;

            _target.LocationChanged += OnTargetMoved;
            _target.SizeChanged += OnTargetResized;
            _target.Activated += OnTargetMoved;
            _target.VisibleChanged += OnTargetVisibleChanged;
            _target.FormClosed += OnTargetClosed;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        /// <summary>그림자를 그리고 표시합니다. 대상 폼이 화면에 나타난 뒤(Shown) 호출하세요.</summary>
        public void Attach()
        {
            Render();
            Show();
            SyncPosition();
        }

        private void OnTargetMoved(object sender, EventArgs e) => SyncPosition();

        private void OnTargetResized(object sender, EventArgs e)
        {
            if (!IsHandleCreated) return;
            Render();
            SyncPosition();
        }

        private void OnTargetVisibleChanged(object sender, EventArgs e)
        {
            if (!IsHandleCreated) return;
            Visible = _target.Visible;
            SyncPosition();
        }

        private void OnTargetClosed(object sender, FormClosedEventArgs e)
        {
            _target.LocationChanged -= OnTargetMoved;
            _target.SizeChanged -= OnTargetResized;
            _target.Activated -= OnTargetMoved;
            _target.VisibleChanged -= OnTargetVisibleChanged;
            _target.FormClosed -= OnTargetClosed;
            Close();
            Dispose();
        }

        /// <summary>위치를 맞추고 Z 순서를 대상 폼 바로 아래로 둡니다.</summary>
        private void SyncPosition()
        {
            if (!IsHandleCreated || !_target.IsHandleCreated) return;
            SetWindowPos(Handle, _target.Handle,
                _target.Left - _blur, _target.Top - _blur, 0, 0,
                SWP_NOSIZE | SWP_NOACTIVATE);
        }

        private void Render()
        {
            _blur = (int)Math.Ceiling(18 * _scale);
            _offsetY = (int)Math.Round(6 * _scale);

            int w = _target.Width + _blur * 2;
            int h = _target.Height + _blur * 2 + _offsetY;
            Size = new Size(w, h);

            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    // 1) 부드러운 그림자: 바깥에서 안쪽으로 옅은 둥근 사각형을 겹쳐 쌓아 블러 근사
                    var core = new RectangleF(_blur, _blur + _offsetY, _target.Width, _target.Height);
                    const int maxAlpha = 95;
                    for (int i = _blur; i >= 1; i--)
                    {
                        float t = 1f - (float)i / _blur;            // 0(바깥) → 1(안쪽)
                        int a = (int)(maxAlpha * t * t / _blur * 3.2f);
                        if (a <= 0) continue;
                        var r = RectangleF.Inflate(core, i * 0.9f, i * 0.9f);
                        using (var p = Shapes.RoundRect(r, _radius + i))
                        using (var b = new SolidBrush(Color.FromArgb(Math.Min(a, 255), 0, 0, 0)))
                            g.FillPath(b, p);
                    }

                    // 접지 그림자(가까운 진한 그림자)
                    using (var p = Shapes.RoundRect(new RectangleF(_blur, _blur + 2 * _scale, _target.Width, _target.Height), _radius))
                    using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                        g.FillPath(b, p);

                    // 2) Region 가장자리 계단 현상 보정: 다이얼로그 화면을 안티앨리어싱 경로로 다시 그림
                    if (_smoothEdges)
                    {
                        using (var snap = new Bitmap(_target.Width, _target.Height, PixelFormat.Format32bppArgb))
                        {
                            _target.DrawToBitmap(snap, new Rectangle(0, 0, _target.Width, _target.Height));
                            using (var tb = new TextureBrush(snap, WrapMode.Clamp))
                            using (var p = Shapes.RoundRect(new RectangleF(_blur, _blur, _target.Width, _target.Height), _radius))
                            {
                                tb.TranslateTransform(_blur, _blur);
                                g.FillPath(tb, p);
                            }
                        }
                    }
                }

                ApplyBitmap(bmp);
            }
        }

        private void ApplyBitmap(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = SelectObject(memDc, hBitmap);

                var size = new SIZE(bmp.Width, bmp.Height);
                var src = new POINT(0, 0);
                var dst = new POINT(_target.Left - _blur, _target.Top - _blur);
                var blend = new BLENDFUNCTION
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = AC_SRC_ALPHA
                };
                UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    SelectObject(memDc, oldBitmap);
                    DeleteObject(hBitmap);
                }
                DeleteDC(memDc);
            }
        }
    }
}
