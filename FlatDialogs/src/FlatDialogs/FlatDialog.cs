using System.Windows.Forms;

namespace FlatDialogs
{
    /// <summary>
    /// MessageBox.Show 대체용 진입점.
    /// <code>
    /// if (FlatDialog.Question(this, "변경 사항 적용", "지금 적용할까요?") == DialogResult.Yes) { ... }
    /// </code>
    /// </summary>
    public static class FlatDialog
    {
        /// <summary>모든 다이얼로그에 그림자를 쓸지 여부 (기본 true).</summary>
        public static bool UseShadow { get; set; } = true;

        /// <summary>표시할 때 시스템 알림음을 낼지 여부 (기본 true).</summary>
        public static bool PlaySound { get; set; } = true;

        /// <summary>
        /// 글자 출력 방식. 기본값 Gdi는 Windows 기본 컨트롤과 같은 ClearType으로 그립니다.
        /// 시스템에서 ClearType을 꺼두었다면 두 방식 모두 회색 안티앨리어싱으로 나옵니다.
        /// </summary>
        public static TextRenderMode TextRendering
        {
            get => TextPainter.Mode;
            set => TextPainter.Mode = value;
        }

        public static DialogResult Show(IWin32Window owner, DialogKind kind, string title, string message,
            DialogButtons buttons = DialogButtons.OK)
        {
            using (var dlg = new FlatDialogForm(kind, title, message, buttons)
            {
                UseShadow = UseShadow,
                PlaySound = PlaySound,
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                TopMost = owner == null
            })
            {
                return owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
            }
        }

        public static DialogResult Show(DialogKind kind, string title, string message,
            DialogButtons buttons = DialogButtons.OK) =>
            Show(null, kind, title, message, buttons);

        public static DialogResult Info(IWin32Window owner, string title, string message) =>
            Show(owner, DialogKind.Info, title, message, DialogButtons.OK);

        public static DialogResult Question(IWin32Window owner, string title, string message,
            DialogButtons buttons = DialogButtons.YesNo) =>
            Show(owner, DialogKind.Question, title, message, buttons);

        public static DialogResult Error(IWin32Window owner, string title, string message,
            DialogButtons buttons = DialogButtons.OK) =>
            Show(owner, DialogKind.Error, title, message, buttons);

        public static DialogResult Warning(IWin32Window owner, string title, string message,
            DialogButtons buttons = DialogButtons.OKCancel) =>
            Show(owner, DialogKind.Warning, title, message, buttons);
    }
}
