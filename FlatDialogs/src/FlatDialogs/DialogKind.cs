namespace FlatDialogs
{
    /// <summary>다이얼로그 종류. 색상과 아이콘, 알림음이 결정됩니다.</summary>
    public enum DialogKind
    {
        Info,
        Question,
        Error,
        Warning
    }

    /// <summary>표시할 버튼 조합. 첫 번째 버튼이 기본(강조) 버튼입니다.</summary>
    public enum DialogButtons
    {
        OK,
        OKCancel,
        YesNo,
        YesNoCancel,
        RetryCancel
    }

    /// <summary>다이얼로그에 표시되는 고정 문구. 앱 시작 시 다국어로 바꿀 수 있습니다.</summary>
    public static class DialogStrings
    {
        public static string OK { get; set; } = "확인";
        public static string Cancel { get; set; } = "취소";
        public static string Yes { get; set; } = "예";
        public static string No { get; set; } = "아니요";
        public static string Retry { get; set; } = "다시 시도";

        public static string InfoLabel { get; set; } = "정보";
        public static string QuestionLabel { get; set; } = "확인";
        public static string ErrorLabel { get; set; } = "오류";
        public static string WarningLabel { get; set; } = "경고";

        internal static string LabelOf(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Question: return QuestionLabel;
                case DialogKind.Error: return ErrorLabel;
                case DialogKind.Warning: return WarningLabel;
                default: return InfoLabel;
            }
        }
    }
}
