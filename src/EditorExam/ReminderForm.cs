using System.Diagnostics;

namespace EditorExam;

public class ReminderForm : Form
{
    private readonly System.Windows.Forms.Timer _snoozeTimer = new() { Interval = 10 * 60 * 1000 };
    private Label _lblBody = null!;

    public ReminderForm()
    {
        Text = "每日练习提醒 · 编校每日练";
        Icon = AppIcon.Load();
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        TopMost = true;
        ShowInTaskbar = true;
        BackColor = Theme.Bg;
        ClientSize = new Size(470, 330);
        DoubleBuffered = true;

        Store.State.LastReminderDate = Store.TodayKey;
        Store.Save();

        var banner = new Panel { Location = new Point(0, 0), Size = new Size(ClientSize.Width, 92), BackColor = Theme.Accent };
        Controls.Add(banner);

        var lblTitle = new Label
        {
            Text = "每日编校练习",
            Font = Theme.F(17, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(28, 20),
            BackColor = Color.Transparent
        };
        banner.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "一天 20 题，稳步提升编校能力",
            Font = Theme.F(10),
            ForeColor = Color.FromArgb(255, 226, 222),
            AutoSize = true,
            Location = new Point(30, 54),
            BackColor = Color.Transparent
        };
        banner.Controls.Add(lblSub);

        _lblBody = new Label
        {
            Font = Theme.F(11.5f),
            ForeColor = Theme.Text,
            AutoSize = false,
            Location = new Point(30, 112),
            Size = new Size(ClientSize.Width - 60, 78)
        };
        Controls.Add(_lblBody);
        RefreshBody();

        var btnStart = new RoundButton
        {
            Text = "开始今日练习",
            Size = new Size(170, 46),
            Fill = Theme.Accent,
            HoverFill = Theme.AccentDark,
            PressFill = Theme.AccentDark,
            TextColor = Color.White,
            Font = Theme.F(11, FontStyle.Bold),
            Location = new Point(30, 210)
        };
        btnStart.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo(Store.ExePath) { UseShellExecute = true });
            }
            catch
            {
                // 启动失败时保留提醒窗口
            }
            Close();
        };
        Controls.Add(btnStart);

        var btnSnooze = new RoundButton
        {
            Text = "10 分钟后再提醒",
            Size = new Size(160, 46),
            Fill = Color.White,
            LineColor = Theme.Border,
            Font = Theme.F(10.5f),
            Location = new Point(212, 210)
        };
        btnSnooze.Click += (_, _) =>
        {
            Hide();
            _snoozeTimer.Start();
        };
        Controls.Add(btnSnooze);

        var btnClose = new RoundButton
        {
            Text = "关闭",
            Size = new Size(70, 46),
            Fill = Color.White,
            LineColor = Theme.Border,
            Font = Theme.F(10.5f),
            Location = new Point(ClientSize.Width - 100, 210)
        };
        btnClose.Click += (_, _) => Close();
        Controls.Add(btnClose);

        var lblTip = new Label
        {
            Text = "提醒时间可在「设置」中修改",
            Font = Theme.F(8.5f),
            ForeColor = Theme.SubText,
            AutoSize = true,
            Location = new Point(32, 278)
        };
        Controls.Add(lblTip);

        _snoozeTimer.Tick += (_, _) =>
        {
            _snoozeTimer.Stop();
            RefreshBody();
            Show();
            Activate();
        };
    }

    private void RefreshBody()
    {
        try
        {
            var rec = Store.GetTodayRecord();
            int total = rec.QuestionIds.Count;
            int done = rec.AnsweredIds.Count;
            int remain = Math.Max(0, total - done);
            string text;
            if (total == 0)
            {
                text = "静，今天的练习已经开始，点击下方按钮进入。";
            }
            else if (remain == 0)
            {
                text = $"静，今天的 {total} 道题已经全部完成，正确率 {rec.Correct * 100 / Math.Max(1, total)}%。\n可以到错题库里复习一下。";
            }
            else
            {
                text = $"静，今天的练习还有 {remain} 道题没有完成（已完成 {done} / {total}）。\n每天 20 题，坚持就是进步。";
            }
            _lblBody.Text = text;
        }
        catch
        {
            _lblBody.Text = "静，今天的编校知识练习开始了。";
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _snoozeTimer.Stop();
        _snoozeTimer.Dispose();
        base.OnFormClosed(e);
    }
}
