namespace EditorExam;

public enum PageKey { Home, Daily, Wrong, Chapters, Settings }

public class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    private readonly Panel _sidebar = new() { Dock = DockStyle.Fill, BackColor = Theme.Sidebar };
    private readonly Dictionary<PageKey, RoundButton> _navButtons = new();
    private readonly System.Windows.Forms.Timer _reminderTimer = new() { Interval = 15000 };
    private readonly System.Windows.Forms.Timer _launchTimer = new() { Interval = 1600 };
    private readonly NotifyIcon _tray = new();
    private Control? _currentPage;
    private ReminderForm? _reminderForm;
    private bool _reallyExit;

    public MainForm(bool startMinimized)
    {
        Text = "编校每日练 " + Program.AppVersion;
        Icon = AppIcon.Load();
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        ClientSize = new Size(1180, 720);
        MinimumSize = new Size(980, 640);
        DoubleBuffered = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);
        root.Controls.Add(_sidebar, 0, 0);
        root.Controls.Add(_content, 1, 0);

        BuildSidebar();
        BuildTray();

        _reminderTimer.Tick += (_, _) => CheckReminder(false);
        _reminderTimer.Start();
        _launchTimer.Tick += (_, _) => { _launchTimer.Stop(); CheckReminder(true); };

        Navigate(PageKey.Home);
        if (startMinimized) WindowState = FormWindowState.Minimized;
    }

    private void BuildSidebar()
    {
        var lblLogo = new Label
        {
            Text = "编校每日练",
            Font = Theme.F(16, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(22, 26),
            BackColor = Color.Transparent
        };
        _sidebar.Controls.Add(lblLogo);

        var lblLogoSub = new Label
        {
            Text = "EDITOR  EXAM",
            Font = Theme.F(7.5f),
            ForeColor = Color.FromArgb(150, 140, 130),
            AutoSize = true,
            Location = new Point(24, 60),
            BackColor = Color.Transparent
        };
        _sidebar.Controls.Add(lblLogoSub);

        var items = new (PageKey key, string text)[]
        {
            (PageKey.Home, "首页"),
            (PageKey.Daily, "每日练习"),
            (PageKey.Wrong, "错题库"),
            (PageKey.Chapters, "章节进度"),
            (PageKey.Settings, "设置")
        };

        int y = 112;
        foreach (var (key, text) in items)
        {
            var btn = new RoundButton
            {
                Text = text,
                Size = new Size(192, 44),
                Location = new Point(20, y),
                Radius = 10,
                Fill = Theme.Sidebar,
                HoverFill = Theme.SidebarHover,
                PressFill = Theme.SidebarHover,
                TextColor = Color.FromArgb(214, 206, 198),
                Font = Theme.F(10.5f),
                LeftAlign = true,
                PaddingLeft = 20,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            btn.Click += (_, _) => Navigate(key);
            _sidebar.Controls.Add(btn);
            _navButtons[key] = btn;
            y += 52;
        }

        var accountPanel = new Panel { Height = 92, BackColor = Theme.Sidebar, Width = 232 };
        accountPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        accountPanel.Location = new Point(0, _sidebar.Height - 160);
        _sidebar.Controls.Add(accountPanel);
        _sidebar.Resize += (_, _) => accountPanel.Top = _sidebar.Height - 160;

        var avatar = new AvatarCircle { Initial = "静", Size = new Size(42, 42), Location = new Point(22, 6) };
        accountPanel.Controls.Add(avatar);

        var lblName = new Label
        {
            Text = "静",
            Font = Theme.F(11, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(76, 8),
            BackColor = Color.Transparent
        };
        accountPanel.Controls.Add(lblName);

        var lblAccount = new Label
        {
            Text = "当前账户 · 免密登录",
            Font = Theme.F(8.5f),
            ForeColor = Color.FromArgb(150, 140, 130),
            AutoSize = true,
            Location = new Point(76, 30),
            BackColor = Color.Transparent
        };
        accountPanel.Controls.Add(lblAccount);

        var divider = new Panel
        {
            Height = 1,
            Width = 192,
            Left = 20,
            Top = accountPanel.Height - 30,
            BackColor = Color.FromArgb(62, 56, 50)
        };
        accountPanel.Controls.Add(divider);

        var lblVersion = new Label
        {
            Text = Program.AppVersion + " · 本地数据",
            Font = Theme.F(8),
            ForeColor = Color.FromArgb(120, 112, 104),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(232, 34),
            Location = new Point(0, _sidebar.Height - 34),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BackColor = Color.Transparent
        };
        _sidebar.Controls.Add(lblVersion);
        _sidebar.Resize += (_, _) => lblVersion.Top = _sidebar.Height - 34;
    }

    private void BuildTray()
    {
        _tray.Icon = AppIcon.Load();
        _tray.Text = "编校每日练";
        _tray.Visible = true;

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开编校每日练", null, (_, _) => RestoreFromTray());
        menu.Items.Add("开始今日练习", null, (_, _) =>
        {
            RestoreFromTray();
            Navigate(PageKey.Daily);
        });
        menu.Items.Add("显示每日提醒", null, (_, _) => ShowReminder());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) =>
        {
            _reallyExit = true;
            Close();
        });
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => RestoreFromTray();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    public void Navigate(PageKey key)
    {
        foreach (var pair in _navButtons)
        {
            pair.Value.Selected = pair.Key == key;
            pair.Value.Invalidate();
        }

        _content.SuspendLayout();
        if (_currentPage != null)
        {
            _content.Controls.Remove(_currentPage);
            _currentPage.Dispose();
        }

        Control page = key switch
        {
            PageKey.Daily => new DailyPage(this),
            PageKey.Wrong => new WrongPage(this),
            PageKey.Chapters => new ChaptersPage(this),
            PageKey.Settings => new SettingsPage(this),
            _ => new HomePage(this)
        };
        page.Dock = DockStyle.Fill;
        _content.Controls.Add(page);
        _currentPage = page;
        _content.ResumeLayout();
    }

    public void ShowReminder()
    {
        if (_reminderForm != null && !_reminderForm.IsDisposed)
        {
            _reminderForm.Activate();
            return;
        }
        Store.State.LastReminderDate = Store.TodayKey;
        Store.Save();
        _reminderForm = new ReminderForm();
        _reminderForm.FormClosed += (_, _) => _reminderForm = null;
        _reminderForm.Show();
        _reminderForm.Activate();
    }

    private void CheckReminder(bool atLaunch)
    {
        var s = Store.State.Settings;
        if (!s.ReminderEnabled) return;
        if (Store.State.LastReminderDate == Store.TodayKey) return;
        var now = DateTime.Now;
        if (now.Hour >= 22) return;
        if (string.CompareOrdinal(now.ToString("HH:mm"), s.ReminderTime) < 0) return;
        ShowReminder();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Store.ApplyAutoStart();
        _launchTimer.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_reallyExit && e.CloseReason == CloseReason.UserClosing)
        {
            // 直接退出，但保持托盘与任务计划数据一致
            _reallyExit = true;
        }
        _reminderTimer.Stop();
        _reminderTimer.Dispose();
        _launchTimer.Stop();
        _launchTimer.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.OnFormClosing(e);
    }
}
