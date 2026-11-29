namespace EditorExam;

public class LoginForm : Form
{
    public LoginForm()
    {
        Text = "编校每日练";
        Icon = AppIcon.Load();
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Theme.Bg;
        ClientSize = new Size(520, 460);
        DoubleBuffered = true;

        var top = new Panel { Location = new Point(0, 0), Size = new Size(ClientSize.Width, 8), BackColor = Theme.Accent, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(top);

        var lblTitle = new Label
        {
            Text = "编校每日练",
            Font = Theme.F(25, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 38),
            Size = new Size(ClientSize.Width, 60)
        };
        Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "图书编校质量差错案例 · 每日知识测试",
            Font = Theme.F(10),
            ForeColor = Theme.SubText,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 100),
            Size = new Size(ClientSize.Width, 28)
        };
        Controls.Add(lblSub);

        var card = new CardPanel
        {
            Size = new Size(340, 238),
            Radius = 18,
            Fill = Color.White,
            Cursor = Cursors.Hand,
            Location = new Point((ClientSize.Width - 340) / 2, 156)
        };
        Controls.Add(card);

        var avatar = new AvatarCircle
        {
            Initial = "静",
            Size = new Size(84, 84),
            Location = new Point((card.Width - 84) / 2, 22),
            Cursor = Cursors.Hand
        };
        card.Controls.Add(avatar);

        var lblName = new Label
        {
            Text = "静",
            Font = Theme.F(17, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(card.Width, 34),
            Location = new Point(0, 112),
            Cursor = Cursors.Hand
        };
        card.Controls.Add(lblName);

        var lblHint = new Label
        {
            Text = "点击头像进入 · 无需密码",
            Font = Theme.F(10),
            ForeColor = Theme.SubText,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(card.Width, 26),
            Location = new Point(0, 146),
            Cursor = Cursors.Hand
        };
        card.Controls.Add(lblHint);

        var enter = new RoundButton
        {
            Text = "进入今日练习",
            Size = new Size(190, 42),
            Fill = Theme.Accent,
            HoverFill = Theme.AccentDark,
            PressFill = Theme.AccentDark,
            TextColor = Color.White,
            Font = Theme.F(10.5f, FontStyle.Bold),
            Location = new Point((card.Width - 190) / 2, 180)
        };
        enter.Click += (_, _) => CloseWithOk();
        card.Controls.Add(enter);
        AcceptButton = enter;

        void Enter(object? s, EventArgs e) => CloseWithOk();
        card.Click += Enter;
        avatar.Click += Enter;
        lblName.Click += Enter;
        lblHint.Click += Enter;

        var lblVersion = new Label
        {
            Text = $"{Program.AppVersion} · 第一章第一节题库已就绪",
            Font = Theme.F(9),
            ForeColor = Theme.SubText,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, ClientSize.Height - 42),
            Size = new Size(ClientSize.Width, 26)
        };
        Controls.Add(lblVersion);
    }

    private void CloseWithOk()
    {
        DialogResult = DialogResult.OK;
        Close();
    }
}
