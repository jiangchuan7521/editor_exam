using System.Media;
using System.Text;

namespace EditorExam;

public class QuizControl : UserControl
{
    public enum QuizMode { Daily, WrongBook }

    private readonly QuizMode _mode;
    private readonly List<Question> _questions;
    private readonly Action _onExit;
    private readonly Action _onOpenWrongBook;

    private readonly Label _lblProgress = new();
    private readonly Label _lblScore = new();
    private readonly ThinBar _bar = new();
    private readonly FlowLayoutPanel _body = new();

    private int _index;
    private int _answered;
    private int _correct;
    private int _streak;
    private bool _locked;
    private bool _finished;
    private CardPanel? _explainCard;
    private readonly List<Question> _sessionWrong = new();

    private static readonly string[] Praises =
    {
        "答对了，稳！", "漂亮，继续保持！", "这道题拿下了！", "编校功底很扎实！", "思路很清晰！"
    };

    public QuizControl(QuizMode mode, List<Question> questions, Action onExit, Action onOpenWrongBook)
    {
        _mode = mode;
        _questions = questions;
        _onExit = onExit;
        _onOpenWrongBook = onOpenWrongBook;

        Dock = DockStyle.Fill;
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, Height = 86, BackColor = Theme.Bg };
        root.Controls.Add(header, 0, 0);

        var lblTitle = new Label
        {
            Text = mode == QuizMode.Daily ? "今日练习" : "错题练习",
            Font = Theme.F(16, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(24, 14)
        };
        header.Controls.Add(lblTitle);

        _lblProgress.AutoSize = true;
        _lblProgress.Font = Theme.F(9.5f);
        _lblProgress.ForeColor = Theme.SubText;
        _lblProgress.Location = new Point(26, 52);
        header.Controls.Add(_lblProgress);

        _lblScore.AutoSize = true;
        _lblScore.Font = Theme.F(9.5f);
        _lblScore.ForeColor = Theme.SubText;
        _lblScore.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblScore.Location = new Point(header.Width - 260, 52);
        header.Controls.Add(_lblScore);
        header.Resize += (_, _) => _lblScore.Left = header.Width - _lblScore.Width - 120;

        _bar.Height = 6;
        _bar.Width = 220;
        _bar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _bar.Location = new Point(header.Width - 240, 60);
        header.Controls.Add(_bar);
        header.Resize += (_, _) => _bar.Left = header.Width - _bar.Width - 24;

        var btnQuit = new RoundButton
        {
            Text = "结束",
            Size = new Size(64, 32),
            Radius = 8,
            Fill = Color.White,
            LineColor = Theme.Border,
            Font = Theme.F(9.5f),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        btnQuit.Location = new Point(header.Width - 92, 16);
        btnQuit.Click += (_, _) => _onExit();
        header.Controls.Add(btnQuit);
        header.Resize += (_, _) => btnQuit.Left = header.Width - btnQuit.Width - 24;

        _body.Dock = DockStyle.Fill;
        _body.AutoScroll = true;
        _body.FlowDirection = FlowDirection.TopDown;
        _body.WrapContents = false;
        _body.BackColor = Theme.Bg;
        _body.Padding = new Padding(24, 6, 12, 24);
        _body.Resize += (_, _) => ResizeCards();
        root.Controls.Add(_body, 0, 1);

        if (mode == QuizMode.Daily)
        {
            var rec = Store.GetTodayRecord();
            int start = questions.FindIndex(q => !rec.AnsweredIds.Contains(q.Id));
            _index = start < 0 ? 0 : start;
        }

        ShowQuestion();
    }

    private CardPanel NewCard()
    {
        var card = new CardPanel
        {
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(28),
            Width = Math.Max(600, _body.ClientSize.Width - 60)
        };
        return card;
    }

    private void ResizeCards()
    {
        int w = Math.Max(600, _body.ClientSize.Width - 60);
        foreach (Control c in _body.Controls) c.Width = w;
    }

    private static int MeasureTextHeight(string text, Font font, int width)
    {
        var size = TextRenderer.MeasureText(text, font, new Size(Math.Max(80, width), 10000),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        return size.Height;
    }

    private void ShowQuestion()
    {
        _locked = false;
        _body.SuspendLayout();
        _body.Controls.Clear();
        _explainCard = null;

        var q = _questions[_index];
        var card = NewCard();
        _body.Controls.Add(card);

        int pad = 28;
        int inner = card.Width - pad * 2;
        int y = 24;

        var lblIndex = new Label
        {
            Text = $"第 {_index + 1} / {_questions.Count} 题 · 单选",
            Font = Theme.F(9.5f),
            ForeColor = Theme.Accent,
            AutoSize = true,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblIndex);
        y += 30;

        var lblStem = new Label
        {
            Text = q.Stem,
            Font = Theme.F(14.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = false,
            Width = inner,
            Height = MeasureTextHeight(q.Stem, Theme.F(14.5f, FontStyle.Bold), inner) + 8,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblStem);
        y += lblStem.Height + 18;

        var optionButtons = new List<RoundButton>();
        for (int i = 0; i < q.Options.Count; i++)
        {
            string text = $"{(char)('A' + i)}.　{q.Options[i]}";
            var btn = new RoundButton
            {
                Text = text,
                Width = inner,
                Radius = 10,
                Fill = Color.FromArgb(250, 247, 242),
                HoverFill = Color.FromArgb(244, 238, 230),
                PressFill = Color.FromArgb(238, 230, 220),
                LineColor = Theme.Border,
                TextColor = Theme.Text,
                LeftAlign = true,
                PaddingLeft = 18,
                Font = Theme.F(11.5f),
                WrapText = true,
                Height = Math.Max(50, MeasureTextHeight(text, Theme.F(11.5f), inner - 36) + 24)
            };
            btn.Location = new Point(pad, y);
            int choice = i;
            btn.Click += (_, _) => Answer(choice, optionButtons);
            card.Controls.Add(btn);
            optionButtons.Add(btn);
            y += btn.Height + 10;
        }

        card.Height = y + pad - 10;
        _body.ResumeLayout();
        _body.ScrollControlIntoView(card);

        _lblProgress.Text = $"进度 {_index + 1} / {_questions.Count}";
        _lblScore.Text = $"答对 {_correct}　连对 {_streak}";
        _bar.Max = _questions.Count;
        _bar.Value = _index + (_locked ? 1 : 0);
    }

    private void Answer(int choice, List<RoundButton> buttons)
    {
        if (_locked || _finished) return;
        _locked = true;
        var q = _questions[_index];
        bool correct = choice == q.Answer;
        var outcome = Store.RecordAnswer(q, correct);

        _answered++;
        if (correct)
        {
            _correct++;
            _streak++;
            SystemSounds.Asterisk.Play();
        }
        else
        {
            _streak = 0;
            _sessionWrong.Add(q);
            SystemSounds.Hand.Play();
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            var b = buttons[i];
            b.Enabled = false;
            b.Cursor = Cursors.Default;
            if (i == q.Answer)
            {
                b.Fill = Theme.Green;
                b.HoverFill = Theme.Green;
                b.PressFill = Theme.Green;
                b.LineColor = Theme.Green;
                b.TextColor = Color.White;
            }
            else if (i == choice)
            {
                b.Fill = Theme.Red;
                b.HoverFill = Theme.Red;
                b.PressFill = Theme.Red;
                b.LineColor = Theme.Red;
                b.TextColor = Color.White;
            }
            else
            {
                b.Fill = Color.FromArgb(248, 245, 240);
                b.HoverFill = b.Fill;
                b.PressFill = b.Fill;
                b.LineColor = Theme.Border;
                b.TextColor = Theme.SubText;
            }
            b.Invalidate();
        }

        ShowExplanation(q, choice, correct, outcome);
        _lblScore.Text = $"答对 {_correct}　连对 {_streak}";
        _bar.Value = _index + 1;

        if (correct)
        {
            string praise = Praises[Math.Abs((q.Id.GetHashCode() + _correct) % Praises.Length)];
            string extra = _streak >= 2 ? $"　连对 {_streak} 题！" : "";
            ShowBanner($"✓ 答对了　{praise}{extra}", Theme.Green);
        }
        else
        {
            ShowBanner($"✗ 答错了　正确答案是 {(char)('A' + q.Answer)}", Theme.Red);
        }
    }

    private void ShowExplanation(Question q, int choice, bool correct, AnswerOutcome outcome)
    {
        var card = NewCard();
        int pad = 28;
        int inner = card.Width - pad * 2;
        int y = 22;

        var lblResult = new Label
        {
            Text = correct ? "✓ 回答正确" : $"✗ 回答错误　正确答案：{(char)('A' + q.Answer)}",
            Font = Theme.F(13, FontStyle.Bold),
            ForeColor = correct ? Theme.Green : Theme.Red,
            AutoSize = true,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblResult);
        y += 36;

        var lblExpTitle = new Label
        {
            Text = "解析",
            Font = Theme.F(10.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblExpTitle);
        y += 28;

        var lblExp = new Label
        {
            Text = q.Explanation,
            Font = Theme.F(10.5f),
            ForeColor = Color.FromArgb(78, 70, 62),
            AutoSize = false,
            Width = inner,
            Height = MeasureTextHeight(q.Explanation, Theme.F(10.5f), inner) + 10,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblExp);
        y += lblExp.Height + 14;

        var sb = new StringBuilder();
        sb.Append($"本题出处：本书第 {q.SourcePage} 页");
        if (outcome.WrongTotal > 0) sb.Append($"　累计答错 {outcome.WrongTotal} 次");
        if (outcome.InWrongBook) sb.Append("　已在错题库");
        if (outcome.RemovedFromWrongBook) sb.Append("　连续答对 2 次，已移出错题库（累计答错次数永久保留）");

        var lblStat = new Label
        {
            Text = sb.ToString(),
            Font = Theme.F(9.5f),
            ForeColor = outcome.InWrongBook ? Theme.Accent : Theme.SubText,
            AutoSize = false,
            Width = inner,
            Height = 26,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblStat);
        y += 44;

        var btnNext = new RoundButton
        {
            Text = _index + 1 >= _questions.Count ? "查看结果" : "下一题 →",
            Size = new Size(150, 44),
            Radius = 10,
            Fill = Theme.Accent,
            HoverFill = Theme.AccentDark,
            PressFill = Theme.AccentDark,
            TextColor = Color.White,
            Font = Theme.F(11, FontStyle.Bold),
            Location = new Point(pad, y)
        };
        btnNext.Click += (_, _) => Next();
        card.Controls.Add(btnNext);

        card.Height = y + btnNext.Height + pad;
        _explainCard = card;
        _body.Controls.Add(card);
        _body.ResumeLayout();
        _body.ScrollControlIntoView(card);
    }

    private void Next()
    {
        if (_index + 1 >= _questions.Count)
        {
            ShowResult();
            return;
        }
        _index++;
        ShowQuestion();
        _body.VerticalScroll.Value = 0;
    }

    private void ShowResult()
    {
        _finished = true;
        _bar.Value = _bar.Max;
        _body.SuspendLayout();
        _body.Controls.Clear();

        var card = NewCard();
        int pad = 36;
        int inner = card.Width - pad * 2;
        int y = 40;

        double rate = _answered == 0 ? 0 : _correct * 100.0 / _answered;
        string title = _mode == QuizMode.Daily ? "今日练习完成" : "错题练习完成";
        string comment = rate >= 90 ? "优秀！编校基本功非常扎实。"
            : rate >= 70 ? "不错！保持这个状态，继续积累。"
            : "还有提升空间，错题已收录，记得及时复习。";

        var lblTitle = new Label
        {
            Text = title,
            Font = Theme.F(20, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblTitle);
        y += 56;

        var lblRate = new Label
        {
            Text = $"{rate:0}%",
            Font = Theme.F(46, FontStyle.Bold),
            ForeColor = rate >= 90 ? Theme.Green : (rate >= 60 ? Theme.Accent : Theme.Red),
            AutoSize = true,
            Location = new Point(pad, y)
        };
        card.Controls.Add(lblRate);

        var lblDetail = new Label
        {
            Text = $"答对 {_correct} / {_answered} 题\n{comment}",
            Font = Theme.F(11.5f),
            ForeColor = Theme.SubText,
            AutoSize = false,
            Width = inner - 220,
            Height = 66,
            Location = new Point(pad + 190, y + 12)
        };
        card.Controls.Add(lblDetail);
        y += 110;

        if (_sessionWrong.Count > 0)
        {
            var lblWrongTitle = new Label
            {
                Text = "本次答错的题目",
                Font = Theme.F(11, FontStyle.Bold),
                ForeColor = Theme.Text,
                AutoSize = true,
                Location = new Point(pad, y)
            };
            card.Controls.Add(lblWrongTitle);
            y += 32;

            foreach (var q in _sessionWrong)
            {
                string stem = q.Stem.Replace("\n", " ");
                if (stem.Length > 52) stem = stem.Substring(0, 52) + "…";
                var lbl = new Label
                {
                    Text = $"· {stem}（正确答案：{(char)('A' + q.Answer)}）",
                    Font = Theme.F(10),
                    ForeColor = Color.FromArgb(90, 80, 72),
                    AutoSize = false,
                    Width = inner,
                    Height = 24,
                    Location = new Point(pad + 6, y)
                };
                card.Controls.Add(lbl);
                y += 26;
            }
            y += 8;
        }

        var btnHome = new RoundButton
        {
            Text = _mode == QuizMode.Daily ? "返回首页" : "返回错题库",
            Size = new Size(130, 44),
            Radius = 10,
            Fill = Theme.Accent,
            HoverFill = Theme.AccentDark,
            PressFill = Theme.AccentDark,
            TextColor = Color.White,
            Font = Theme.F(10.5f, FontStyle.Bold),
            Location = new Point(pad, y)
        };
        btnHome.Click += (_, _) => _onExit();
        card.Controls.Add(btnHome);

        if (_mode == QuizMode.Daily)
        {
            var btnWrong = new RoundButton
            {
                Text = "去错题库复习",
                Size = new Size(140, 44),
                Radius = 10,
                Fill = Color.White,
                LineColor = Theme.Border,
                Font = Theme.F(10.5f),
                Location = new Point(pad + 146, y)
            };
            btnWrong.Click += (_, _) => _onOpenWrongBook();
            card.Controls.Add(btnWrong);
        }

        card.Height = y + 90;
        _body.Controls.Add(card);
        _body.ResumeLayout();
        _lblProgress.Text = $"已完成 {_answered} / {_questions.Count}";
    }

    private void ShowBanner(string text, Color color)
    {
        var banner = new CardPanel
        {
            Text = "",
            Size = new Size(Math.Min(560, Width - 80), 54),
            Radius = 12,
            Fill = color,
            ShowBorder = false,
            BackColor = Theme.Bg
        };
        var lbl = new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = Theme.F(11.5f, FontStyle.Bold),
            BackColor = Color.Transparent
        };
        banner.Controls.Add(lbl);
        int targetTop = 96;
        banner.Left = (Width - banner.Width) / 2;
        banner.Top = -70;
        Controls.Add(banner);
        banner.BringToFront();

        int phase = 0;
        int ticks = 0;
        var timer = new System.Windows.Forms.Timer { Interval = 15 };
        timer.Tick += (_, _) =>
        {
            if (IsDisposed || banner.IsDisposed)
            {
                timer.Stop();
                timer.Dispose();
                return;
            }
            ticks++;
            if (phase == 0)
            {
                banner.Top += 9;
                if (banner.Top >= targetTop)
                {
                    banner.Top = targetTop;
                    phase = 1;
                    ticks = 0;
                }
            }
            else if (phase == 1)
            {
                if (ticks > 80)
                {
                    phase = 2;
                    ticks = 0;
                }
            }
            else
            {
                banner.Top -= 9;
                if (banner.Top < -70)
                {
                    timer.Stop();
                    timer.Dispose();
                    Controls.Remove(banner);
                    banner.Dispose();
                }
            }
        };
        timer.Start();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_finished) return base.ProcessCmdKey(ref msg, keyData);
        if (!_locked)
        {
            int idx = -1;
            if (keyData >= Keys.A && keyData <= Keys.D) idx = keyData - Keys.A;
            if (keyData >= Keys.NumPad1 && keyData <= Keys.NumPad4) idx = keyData - Keys.NumPad1;
            if (keyData >= Keys.D1 && keyData <= Keys.D4) idx = keyData - Keys.D1;
            if (idx >= 0)
            {
                var card = _body.Controls.Count > 0 ? _body.Controls[0] : null;
                if (card != null)
                {
                    var buttons = card.Controls.OfType<RoundButton>().ToList();
                    if (idx < buttons.Count) Answer(idx, buttons);
                }
                return true;
            }
        }
        else if (keyData == Keys.Enter || keyData == Keys.Space)
        {
            Next();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
