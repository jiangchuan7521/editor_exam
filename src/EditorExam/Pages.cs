using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace EditorExam;

internal static class Ui
{
    public static Label Text(string text, float size, Color color, bool bold = false, int width = 0)
    {
        var lbl = new Label
        {
            Text = text,
            Font = Theme.F(size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color,
            AutoSize = width <= 0,
            BackColor = Color.Transparent
        };
        if (width > 0)
        {
            lbl.AutoSize = false;
            lbl.Width = width;
            lbl.Height = 24;
        }
        return lbl;
    }

    public static RoundButton Primary(string text, int width = 150)
        => new()
        {
            Text = text,
            Size = new Size(width, 44),
            Radius = 10,
            Fill = Theme.Accent,
            HoverFill = Theme.AccentDark,
            PressFill = Theme.AccentDark,
            TextColor = Color.White,
            Font = Theme.F(10.5f, FontStyle.Bold)
        };

    public static RoundButton Secondary(string text, int width = 130)
        => new()
        {
            Text = text,
            Size = new Size(width, 44),
            Radius = 10,
            Fill = Color.White,
            HoverFill = Color.FromArgb(250, 246, 240),
            PressFill = Color.FromArgb(242, 236, 228),
            LineColor = Theme.Border,
            TextColor = Theme.Text,
            Font = Theme.F(10.5f)
        };

    public static Panel Header(string title, string subtitle)
    {
        var panel = new Panel { Height = 82, BackColor = Theme.Bg, Width = 800 };
        var lblTitle = Text(title, 20, Theme.Text, true);
        lblTitle.Location = new Point(2, 4);
        panel.Controls.Add(lblTitle);
        var lblSub = Text(subtitle, 9.5f, Theme.SubText);
        lblSub.Location = new Point(4, 44);
        panel.Controls.Add(lblSub);
        return panel;
    }

    public static string Greeting()
    {
        int h = DateTime.Now.Hour;
        if (h < 6) return "夜深了";
        if (h < 11) return "早上好";
        if (h < 14) return "中午好";
        if (h < 18) return "下午好";
        return "晚上好";
    }

    public static string DateText()
    {
        string[] week = { "日", "一", "二", "三", "四", "五", "六" };
        return $"{DateTime.Now:yyyy年M月d日}　星期{week[(int)DateTime.Now.DayOfWeek]}";
    }
}

public class PageStack : FlowLayoutPanel
{
    public PageStack()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        BackColor = Theme.Bg;
        Padding = new Padding(32, 20, 24, 28);
    }

    public void AddCard(Control c)
    {
        c.Margin = new Padding(0, 0, 0, 16);
        Controls.Add(c);
        FixWidths();
    }

    public void FixWidths()
    {
        int w = Math.Max(600, ClientSize.Width - 64);
        foreach (Control c in Controls) c.Width = w;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        FixWidths();
    }
}

public class ProgressRow : Control
{
    private static readonly Font TitleFont = Theme.F(10.5f, FontStyle.Bold);
    private static readonly Font SubFont = Theme.F(9f);
    private bool _hover;

    public string Title { get; set; } = "";
    public string SubText { get; set; } = "";
    public int Value { get; set; }
    public int Max { get; set; }
    public Color BarColor { get; set; } = Theme.Accent;
    public bool ShowBar { get; set; } = true;
    public int Indent { get; set; }
    public Action? OnClickAction { get; set; }

    public ProgressRow()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 62;
        BackColor = Color.White;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e)
    {
        OnClickAction?.Invoke();
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);
        if (_hover && OnClickAction != null)
        {
            using var brush = new SolidBrush(Color.FromArgb(250, 246, 240));
            g.FillRectangle(brush, 0, 0, Width, Height);
        }

        int left = 14 + Indent;
        int rightPad = 8;
        TextRenderer.DrawText(g, Title, TitleFont,
            new Rectangle(left, 8, Math.Max(60, Width - left - 236), 24),
            Theme.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, SubText, SubFont,
            new Rectangle(Math.Max(left + 60, Width - 232), 10, 218, 22),
            Theme.SubText, TextFormatFlags.Right | TextFormatFlags.NoPrefix);

        if (ShowBar)
        {
            var track = new Rectangle(left, 38, Math.Max(40, Width - left - rightPad - 16), 8);
            using (var path = Theme.RoundRect(track, 4))
            using (var b = new SolidBrush(Color.FromArgb(238, 232, 223))) g.FillPath(b, path);
            if (Max > 0 && Value > 0)
            {
                int w = Math.Max(8, (int)Math.Round(track.Width * Math.Min(1.0, (double)Value / Max)));
                var bar = new Rectangle(track.X, track.Y, Math.Min(w, track.Width), track.Height);
                using var path = Theme.RoundRect(bar, 4);
                using var b = new SolidBrush(BarColor);
                g.FillPath(b, path);
            }
        }

        using var pen = new Pen(Color.FromArgb(240, 234, 225));
        g.DrawLine(pen, left, Height - 1, Width - rightPad, Height - 1);
    }
}

public class HomePage : UserControl
{
    private readonly MainForm _main;

    public HomePage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        var stack = new PageStack();
        Controls.Add(stack);

        var header = Ui.Header($"{Ui.Greeting()}，静", $"{Ui.DateText()}　·　每日 20 题，按章节推进");
        stack.AddCard(header);

        Store.GetDailyQuestions();
        stack.AddCard(BuildHero());
        stack.AddCard(BuildStats());
        stack.AddCard(BuildChapters());
    }

    private CardPanel BuildHero()
    {
        var hero = new CardPanel
        {
            Height = 192,
            Fill = Theme.Accent,
            ShowBorder = false,
            Radius = 16
        };

        var rec = Store.GetTodayRecord();
        int total = rec.QuestionIds.Count;
        int done = rec.AnsweredIds.Count;
        int rate = done == 0 ? 0 : rec.Correct * 100 / Math.Max(1, done);

        var lblTag = new Label
        {
            Text = "今日练习 · 第一章 第一节",
            Font = Theme.F(10),
            ForeColor = Color.FromArgb(255, 220, 215),
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(30, 26)
        };
        hero.Controls.Add(lblTag);

        var lblTitle = new Label
        {
            Text = total == 0 ? "准备开始" : (done >= total ? "今日已完成" : "继续今天的练习"),
            Font = Theme.F(22, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(28, 56)
        };
        hero.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = $"已完成 {done} / {total} 题　正确率 {rate}%　错题 {Store.WrongBookCount} 道待复习",
            Font = Theme.F(10),
            ForeColor = Color.FromArgb(255, 232, 228),
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(30, 108)
        };
        hero.Controls.Add(lblSub);

        var btn = new RoundButton
        {
            Text = done == 0 ? "开始今日练习 →" : (done >= total ? "再练一遍 →" : "继续练习 →"),
            Size = new Size(176, 46),
            Radius = 10,
            Fill = Color.White,
            HoverFill = Color.FromArgb(255, 244, 242),
            PressFill = Color.FromArgb(250, 232, 228),
            TextColor = Theme.Accent,
            Font = Theme.F(10.5f, FontStyle.Bold),
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
            Location = new Point(hero.Width - 206, hero.Height - 68)
        };
        btn.Click += (_, _) => _main.Navigate(PageKey.Daily);
        hero.Controls.Add(btn);
        hero.Resize += (_, _) => btn.Location = new Point(hero.Width - btn.Width - 30, hero.Height - btn.Height - 24);

        return hero;
    }

    private TableLayoutPanel BuildStats()
    {
        var row = new TableLayoutPanel
        {
            Height = 112,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Theme.Bg,
            Margin = new Padding(0, 0, 0, 16)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var rec = Store.GetTodayRecord();
        int done = rec.AnsweredIds.Count;
        int rate = done == 0 ? 0 : rec.Correct * 100 / Math.Max(1, done);
        int mastered = Store.Bank.Questions.Count(q =>
            Store.Account.Stats.TryGetValue(q.Id, out var s) && s.CorrectTotal > 0);

        row.Controls.Add(StatCard("今日进度", $"{done} / {Math.Max(done, rec.QuestionIds.Count)}", "题已作答", Theme.Accent, new Padding(0, 0, 12, 0)), 0, 0);
        row.Controls.Add(StatCard("今日正确率", $"{rate}%", $"答对 {rec.Correct} 题", Theme.Green, new Padding(6, 0, 6, 0)), 1, 0);
        row.Controls.Add(StatCard("错题待复习", $"{Store.WrongBookCount}", $"已掌握 {mastered} 题", Theme.Gold, new Padding(12, 0, 0, 0)), 2, 0);
        return row;
    }

    private static CardPanel StatCard(string title, string value, string sub, Color color, Padding margin)
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Margin = margin, Radius = 14 };
        var lblTitle = new Label
        {
            Text = title,
            Font = Theme.F(9.5f),
            ForeColor = Theme.SubText,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(20, 16)
        };
        card.Controls.Add(lblTitle);

        var lblValue = new Label
        {
            Text = value,
            Font = Theme.F(23, FontStyle.Bold),
            ForeColor = color,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(18, 40)
        };
        card.Controls.Add(lblValue);

        var lblSub = new Label
        {
            Text = sub,
            Font = Theme.F(8.5f),
            ForeColor = Theme.SubText,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(20, 82)
        };
        card.Controls.Add(lblSub);
        return card;
    }

    private CardPanel BuildChapters()
    {
        var card = new CardPanel { Radius = 16 };
        var lblTitle = new Label
        {
            Text = "章节进度",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        card.Controls.Add(lblTitle);

        var lblHint = new Label
        {
            Text = "第一章第一节题库已开放",
            Font = Theme.F(9),
            ForeColor = Theme.SubText,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(120, 24)
        };
        card.Controls.Add(lblHint);

        int y = 62;
        foreach (var chapter in Store.Bank.Chapters)
        {
            int total = 0, mastered = 0;
            foreach (var section in chapter.Sections)
            {
                var (t, _, m) = Store.SectionProgress(section.Id);
                total += t;
                mastered += m;
            }
            var row = new ProgressRow
            {
                Title = chapter.Title,
                SubText = total == 0 ? "题库建设中" : $"已掌握 {mastered} / {total} 题",
                Value = mastered,
                Max = Math.Max(1, total),
                BarColor = total == 0 ? Color.FromArgb(214, 206, 196) : Theme.Accent,
                ShowBar = true,
                Location = new Point(16, y),
                Width = 700
            };
            if (total > 0)
            {
                row.OnClickAction = () => _main.Navigate(PageKey.Daily);
                row.Cursor = Cursors.Hand;
            }
            card.Controls.Add(row);
            row.Left = 16;
            row.Width = card.Width - 32;
            card.Resize += (_, _) => row.Width = card.Width - 32;
            y += row.Height;
        }

        card.Height = y + 18;
        return card;
    }
}

public class DailyPage : UserControl
{
    private readonly MainForm _main;

    public DailyPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        Build();
    }

    private void Build()
    {
        Controls.Clear();
        var rec = Store.GetTodayRecord();
        if (rec.Finished && rec.AnsweredIds.Count > 0)
        {
            BuildDone(rec);
            return;
        }
        var questions = Store.GetDailyQuestions();
        var quiz = new QuizControl(QuizControl.QuizMode.Daily, questions,
            () => _main.Navigate(PageKey.Home),
            () => _main.Navigate(PageKey.Wrong));
        Controls.Add(quiz);
    }

    private void BuildDone(DailyRecord rec)
    {
        var stack = new PageStack();
        Controls.Add(stack);

        stack.AddCard(Ui.Header("今日练习", "今日已完成，明天继续保持"));

        var card = new CardPanel { Height = 260, Radius = 16 };
        int rate = rec.Correct * 100 / Math.Max(1, rec.AnsweredIds.Count);

        var lblTitle = new Label
        {
            Text = "✓ 今日 20 题已完成",
            Font = Theme.F(18, FontStyle.Bold),
            ForeColor = Theme.Green,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(30, 30)
        };
        card.Controls.Add(lblTitle);

        var lblDetail = new Label
        {
            Text = $"答对 {rec.Correct} / {rec.AnsweredIds.Count} 题　正确率 {rate}%\n错题已自动收入错题库，连续答对 2 次后移出。",
            Font = Theme.F(11),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Size = new Size(700, 60),
            Location = new Point(32, 76)
        };
        card.Controls.Add(lblDetail);

        var btnAgain = Ui.Primary("再练一遍", 140);
        btnAgain.Location = new Point(30, 160);
        btnAgain.Click += (_, _) =>
        {
            var questions = Store.GetDailyQuestions();
            Controls.Clear();
            Controls.Add(new QuizControl(QuizControl.QuizMode.Daily, questions,
                () => _main.Navigate(PageKey.Home),
                () => _main.Navigate(PageKey.Wrong)));
        };
        card.Controls.Add(btnAgain);

        var btnWrong = Ui.Secondary("去错题库", 130);
        btnWrong.Location = new Point(182, 160);
        btnWrong.Click += (_, _) => _main.Navigate(PageKey.Wrong);
        card.Controls.Add(btnWrong);

        stack.AddCard(card);
    }
}

public class WrongPage : UserControl
{
    private readonly MainForm _main;

    public WrongPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        Build();
    }

    private void Build()
    {
        Controls.Clear();
        var stack = new PageStack();
        Controls.Add(stack);

        stack.AddCard(Ui.Header("错题库", "错题连续答对 2 次后移出；累计答错次数永久保留"));

        var wrong = Store.GetWrongBookQuestions();
        if (wrong.Count == 0)
        {
            var empty = new CardPanel { Height = 220, Radius = 16 };
            var lbl = new Label
            {
                Text = "太棒了，目前没有待复习的错题。",
                Font = Theme.F(14, FontStyle.Bold),
                ForeColor = Theme.Green,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(32, 76)
            };
            empty.Controls.Add(lbl);
            var lbl2 = new Label
            {
                Text = "做错的题目会自动进入这里；连续答对 2 次即视为掌握，移出错题库。",
                Font = Theme.F(10),
                ForeColor = Theme.SubText,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(34, 112)
            };
            empty.Controls.Add(lbl2);
            stack.AddCard(empty);
            return;
        }

        var card = new CardPanel { Radius = 16 };
        var lblTitle = new Label
        {
            Text = $"待复习 {wrong.Count} 题",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        card.Controls.Add(lblTitle);

        var btnStart = Ui.Primary($"开始错题练习（{wrong.Count} 题）", 220);
        btnStart.Location = new Point(24, 56);
        btnStart.Click += (_, _) =>
        {
            Controls.Clear();
            Controls.Add(new QuizControl(QuizControl.QuizMode.WrongBook,
                Store.GetWrongBookQuestions(),
                Build,
                Build));
        };
        card.Controls.Add(btnStart);

        int y = 120;
        foreach (var q in wrong)
        {
            var stat = Store.Account.Stats.TryGetValue(q.Id, out var s) ? s : new QuestionStat();
            string stem = q.Stem.Replace("\n", " ");
            if (stem.Length > 46) stem = stem.Substring(0, 46) + "…";
            var row = new ProgressRow
            {
                Title = stem,
                SubText = $"累计答错 {stat.WrongTotal} 次　连对 {stat.ConsecutiveCorrect}/2",
                Value = stat.ConsecutiveCorrect,
                Max = 2,
                BarColor = Theme.Gold,
                Location = new Point(16, y),
                Width = card.Width - 32
            };
            card.Controls.Add(row);
            card.Resize += (_, _) => row.Width = card.Width - 32;
            y += row.Height;
        }

        card.Height = y + 20;
        stack.AddCard(card);
    }
}

public class ChaptersPage : UserControl
{
    public ChaptersPage(MainForm main)
    {
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        var stack = new PageStack();
        Controls.Add(stack);

        int totalAll = Store.Bank.Questions.Count;
        int masteredAll = Store.Bank.Questions.Count(q =>
            Store.Account.Stats.TryGetValue(q.Id, out var s) && s.CorrectTotal > 0);
        stack.AddCard(Ui.Header("章节进度", "按章节推进，已掌握题目数 / 该节题目总数"));

        var overview = new CardPanel { Height = 120, Radius = 16 };
        var lblOverview = new Label
        {
            Text = $"全书题库 {totalAll} 题　已掌握 {masteredAll} 题",
            Font = Theme.F(12, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 22)
        };
        overview.Controls.Add(lblOverview);

        var bar = new ThinBar
        {
            Value = masteredAll,
            Max = Math.Max(1, totalAll),
            Location = new Point(24, 62),
            Width = 600,
            Height = 10
        };
        overview.Controls.Add(bar);
        overview.Resize += (_, _) => bar.Width = overview.Width - 48;
        stack.AddCard(overview);

        foreach (var chapter in Store.Bank.Chapters)
        {
            var card = new CardPanel { Radius = 16 };
            int chTotal = 0, chMastered = 0;
            foreach (var sec in chapter.Sections)
            {
                var (t, _, m) = Store.SectionProgress(sec.Id);
                chTotal += t;
                chMastered += m;
            }

            var lbl = new Label
            {
                Text = chapter.Title,
                Font = Theme.F(12, FontStyle.Bold),
                ForeColor = Theme.Text,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(24, 18)
            };
            card.Controls.Add(lbl);

            var lblInfo = new Label
            {
                Text = chTotal == 0 ? "题库建设中" : $"已掌握 {chMastered} / {chTotal} 题",
                Font = Theme.F(9),
                ForeColor = chTotal == 0 ? Theme.SubText : Theme.Accent,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(340, 22)
            };
            card.Controls.Add(lblInfo);

            int y = 58;
            foreach (var sec in chapter.Sections)
            {
                var (t, _, m) = Store.SectionProgress(sec.Id);
                var row = new ProgressRow
                {
                    Title = sec.Title,
                    SubText = t == 0 ? "题库建设中" : $"已掌握 {m} / {t} 题",
                    Value = m,
                    Max = Math.Max(1, t),
                    BarColor = t == 0 ? Color.FromArgb(214, 206, 196) : Theme.Accent,
                    Indent = 22,
                    Location = new Point(16, y),
                    Width = card.Width - 32
                };
                card.Controls.Add(row);
                card.Resize += (_, _) => row.Width = card.Width - 32;
                y += row.Height;
            }

            card.Height = y + 14;
            stack.AddCard(card);
        }
    }
}

public class SettingsPage : UserControl
{
    private readonly MainForm _main;

    public SettingsPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        var stack = new PageStack();
        Controls.Add(stack);

        stack.AddCard(Ui.Header("设置", "每日提醒、开机启动与本地数据"));

        var s = Store.State.Settings;

        var reminderCard = new CardPanel { Height = 208, Radius = 16 };
        var lblR = new Label
        {
            Text = "每日练习提醒",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        reminderCard.Controls.Add(lblR);

        var chk = new CheckBox
        {
            Text = "启用每日提醒",
            Font = Theme.F(10.5f),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Checked = s.ReminderEnabled,
            Location = new Point(26, 64)
        };
        reminderCard.Controls.Add(chk);

        var lblTime = new Label
        {
            Text = "提醒时间",
            Font = Theme.F(10.5f),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(26, 106)
        };
        reminderCard.Controls.Add(lblTime);

        var dtp = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Font = Theme.F(11),
            Width = 100,
            Location = new Point(116, 102)
        };
        if (TimeSpan.TryParse(s.ReminderTime, out var ts))
            dtp.Value = DateTime.Today.Add(ts);
        reminderCard.Controls.Add(dtp);

        var lblStatus = new Label
        {
            Text = "到点后 Windows 弹出提醒，可在提醒窗口直接开始练习。",
            Font = Theme.F(9),
            ForeColor = Theme.SubText,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(240, 108)
        };
        reminderCard.Controls.Add(lblStatus);

        var btnSave = Ui.Primary("保存设置", 130);
        btnSave.Location = new Point(24, 148);
        btnSave.Click += (_, _) =>
        {
            s.ReminderEnabled = chk.Checked;
            s.ReminderTime = dtp.Value.ToString("HH:mm");
            Store.Save();
            Store.ApplyReminderTask();
            lblStatus.Text = $"已保存：每天 {s.ReminderTime} 提醒" + (chk.Checked ? "" : "（已关闭）");
            lblStatus.ForeColor = Theme.Green;
        };
        reminderCard.Controls.Add(btnSave);

        var btnTest = Ui.Secondary("测试提醒", 120);
        btnTest.Location = new Point(168, 148);
        btnTest.Click += (_, _) => new ReminderForm().Show();
        reminderCard.Controls.Add(btnTest);

        stack.AddCard(reminderCard);

        var startCard = new CardPanel { Height = 140, Radius = 16 };
        var lblS = new Label
        {
            Text = "开机启动",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        startCard.Controls.Add(lblS);

        var chkAuto = new CheckBox
        {
            Text = "开机时自动在后台运行（便于接收每日提醒）",
            Font = Theme.F(10.5f),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Checked = s.AutoStart,
            Location = new Point(26, 64)
        };
        startCard.Controls.Add(chkAuto);

        var btnAuto = Ui.Secondary("保存", 100);
        btnAuto.Location = new Point(26, 98);
        btnAuto.Click += (_, _) =>
        {
            s.AutoStart = chkAuto.Checked;
            Store.Save();
            Store.ApplyAutoStart();
            chkAuto.Text = chkAuto.Checked
                ? "开机时自动在后台运行（已启用）"
                : "开机时自动在后台运行（已关闭）";
        };
        startCard.Controls.Add(btnAuto);
        stack.AddCard(startCard);

        var dataCard = new CardPanel { Height = 240, Radius = 16 };
        var lblD = new Label
        {
            Text = "本地数据",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        dataCard.Controls.Add(lblD);

        var lblPath = new Label
        {
            Text = "数据目录：" + Store.DataDir,
            Font = Theme.F(9.5f),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Size = new Size(760, 24),
            BackColor = Color.Transparent,
            Location = new Point(26, 60)
        };
        dataCard.Controls.Add(lblPath);

        var lblD2 = new Label
        {
            Text = "book.json 为 PDF 永久结构化内容，questions.json 为题库，可随时导出用于写入数据库。",
            Font = Theme.F(9),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Size = new Size(760, 24),
            BackColor = Color.Transparent,
            Location = new Point(26, 86)
        };
        dataCard.Controls.Add(lblD2);

        var btnOpen = Ui.Secondary("打开数据目录", 150);
        btnOpen.Location = new Point(24, 124);
        btnOpen.Click += (_, _) => Store.OpenDataFolder();
        dataCard.Controls.Add(btnOpen);

        var btnExport = Ui.Secondary("导出结构化数据", 170);
        btnExport.Location = new Point(186, 124);
        btnExport.Click += (_, _) => ExportStructured();
        dataCard.Controls.Add(btnExport);

        var btnProgress = Ui.Secondary("导出学习记录", 150);
        btnProgress.Location = new Point(368, 124);
        btnProgress.Click += (_, _) => ExportProgress();
        dataCard.Controls.Add(btnProgress);

        var lblExport = new Label
        {
            Text = "提示：结构化数据包含全书目录、章节页码与原文；题库与学习记录分开保存。",
            Font = Theme.F(9),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Size = new Size(760, 24),
            BackColor = Color.Transparent,
            Location = new Point(26, 182)
        };
        dataCard.Controls.Add(lblExport);
        stack.AddCard(dataCard);

        var aboutCard = new CardPanel { Height = 190, Radius = 16 };
        var lblA = new Label
        {
            Text = "关于",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(24, 20)
        };
        aboutCard.Controls.Add(lblA);

        var lblAbout = new Label
        {
            Text = $"编校每日练 {Program.AppVersion}\n内容来源：《图书编校质量差错案例》（中央宣传部出版产品质量监督检测中心 组编）\n当前账户：静（免密）　题目：{Store.Bank.Questions.Count} 道　章节：{Store.Bank.Chapters.Count} 章\n错题连续答对 2 次移出错题库，累计答错次数永久保留。",
            Font = Theme.F(9.5f),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Size = new Size(760, 120),
            BackColor = Color.Transparent,
            Location = new Point(26, 58)
        };
        aboutCard.Controls.Add(lblAbout);
        stack.AddCard(aboutCard);
    }

    private void ExportStructured()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "选择导出 book.json / questions.json 的目标文件夹",
            UseDescriptionForTitle = true,
            SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            var files = Store.ExportStructuredData(dlg.SelectedPath);
            MessageBox.Show("已导出：\n" + string.Join("\n", files), "导出成功",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("导出失败：" + ex.Message, "导出失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportProgress()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "选择导出学习记录的目标文件夹",
            UseDescriptionForTitle = true,
            SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            var files = Store.ExportProgress(dlg.SelectedPath);
            MessageBox.Show("已导出：\n" + string.Join("\n", files), "导出成功",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("导出失败：" + ex.Message, "导出失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
