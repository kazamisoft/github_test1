using System;
using System.Drawing;
using System.Windows.Forms;
using FlatDialogs;

namespace FlatDialogsDemo
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Label _result = new Label { AutoSize = true, Margin = new Padding(4, 12, 4, 4) };

        public MainForm()
        {
            Text = "FlatDialogs 데모 (시안 A)";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(420, 300);
            BackColor = Color.FromArgb(230, 232, 235);

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(20),
                WrapContents = false
            };

            panel.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "글꼴: " + FontProvider.Family.Name + (FontProvider.IsPretendard ? "" : "  (Pretendard 없음 → 대체 글꼴)"),
                Margin = new Padding(4, 0, 4, 12)
            });

            panel.Controls.Add(MakeButton("Info", () =>
                FlatDialog.Info(this, "저장 완료", "설정이 장치에 저장되었습니다. 다음 부팅부터 적용됩니다.")));

            panel.Controls.Add(MakeButton("Question", () =>
                FlatDialog.Question(this, "변경 사항 적용", "펌웨어 설정을 지금 적용할까요? 적용 중 장치가 재시작됩니다.")));

            panel.Controls.Add(MakeButton("Error", () =>
                FlatDialog.Error(this, "연결 실패",
                    "COM3 포트에 연결할 수 없습니다. 케이블과 드라이버 상태를 확인하세요. (코드 0x80070005)",
                    DialogButtons.RetryCancel)));

            panel.Controls.Add(MakeButton("Warning", () =>
                FlatDialog.Warning(this, "저장 공간 부족",
                    "로그 디스크 여유 공간이 5% 미만입니다. 계속하면 오래된 로그가 삭제됩니다.")));

            panel.Controls.Add(MakeButton("긴 메시지 (YesNoCancel)", () =>
                FlatDialog.Show(this, DialogKind.Question, "업데이트 설치",
                    "새 펌웨어 v2.4.1을 설치할까요?\r\n\r\n- 부트로더 갱신 포함\r\n- 설치 중 전원을 끄지 마세요\r\n- 약 3분 소요\r\n\r\n'아니요'를 누르면 다음 재시작 때 다시 묻습니다.",
                    DialogButtons.YesNoCancel)));

            panel.Controls.Add(_result);
            Controls.Add(panel);
        }

        private Button MakeButton(string text, Func<DialogResult> show)
        {
            var b = new Button { Text = text, Width = 240, Height = 34 };
            b.Click += (s, e) => _result.Text = "결과: " + show();
            return b;
        }
    }
}
