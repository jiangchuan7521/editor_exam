using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace EditorExamSetup;

internal static class Program
{
    public const string AppDisplayName = "编校每日练";
    public const string AppExeName = "EditorExam.exe";

    public static string InstallDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs", "EditorExam");

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            Installer.Uninstall();
            return;
        }

        bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
        if (silent)
        {
            var result = Installer.Install(out string message);
            Environment.ExitCode = result ? 0 : 1;
            if (!result)
            {
                try
                {
                    File.AppendAllText(Path.Combine(Path.GetTempPath(), "EditorExamSetup.log"),
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
                }
                catch { }
            }
            return;
        }

        Application.Run(new SetupForm());
    }
}

internal static class Installer
{
    public static bool IsInstalled => File.Exists(Path.Combine(Program.InstallDir, Program.AppExeName));

    public static bool Install(out string message)
    {
        try
        {
            Directory.CreateDirectory(Program.InstallDir);

            foreach (var p in Process.GetProcessesByName("EditorExam"))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }

            string target = Path.Combine(Program.InstallDir, Program.AppExeName);
            var asm = Assembly.GetExecutingAssembly();
            using (var src = asm.GetManifestResourceStream("EditorExamSetup.payload.exe"))
            {
                if (src == null)
                {
                    message = "安装包缺少内置程序文件。";
                    return false;
                }
                using var dst = File.Create(target);
                src.CopyTo(dst);
            }

            Icon? icon = LoadIcon();
            if (icon != null)
            {
                try
                {
                    using var fs = File.Create(Path.Combine(Program.InstallDir, "app.ico"));
                    icon.Save(fs);
                }
                catch { }
            }

            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Program.AppDisplayName + ".lnk"), target);
            string programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs));
            Directory.CreateDirectory(programs);
            CreateShortcut(Path.Combine(programs, Program.AppDisplayName + ".lnk"), target);

            var psi = new ProcessStartInfo(target, "--install")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                p?.WaitForExit(15000);
            }

            message = "安装完成：" + target;
            return true;
        }
        catch (Exception ex)
        {
            message = "安装失败：" + ex.Message;
            return false;
        }
    }

    public static void Uninstall()
    {
        foreach (var p in Process.GetProcessesByName("EditorExam"))
        {
            try { p.Kill(); p.WaitForExit(3000); } catch { }
        }

        string target = Path.Combine(Program.InstallDir, Program.AppExeName);
        try
        {
            if (File.Exists(target))
            {
                var psi = new ProcessStartInfo(target, "--uninstall") { UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi);
                p?.WaitForExit(10000);
            }
        }
        catch { }

        TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Program.AppDisplayName + ".lnk"));
        TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Program.AppDisplayName + ".lnk"));
        try { Directory.Delete(Program.InstallDir, true); } catch { }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    public static void Launch()
    {
        string target = Path.Combine(Program.InstallDir, Program.AppExeName);
        if (File.Exists(target))
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    public static Icon? LoadIcon()
    {
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("EditorExamSetup.app.ico");
            if (s != null) return new Icon(s);
        }
        catch { }
        return null;
    }

    private static void CreateShortcut(string lnkPath, string target)
    {
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return;
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic sc = shell.CreateShortcut(lnkPath);
            sc.TargetPath = target;
            sc.WorkingDirectory = Path.GetDirectoryName(target);
            sc.IconLocation = target + ",0";
            sc.Description = "图书编校质量每日练习";
            sc.Save();
            Marshal.ReleaseComObject(sc);
            Marshal.ReleaseComObject(shell);
        }
        catch { }
    }
}

public class SetupForm : Form
{
    private readonly Label _status;
    private readonly RoundButton _install;

    public SetupForm()
    {
        Text = "编校每日练 安装程序";
        Icon = Installer.LoadIcon();
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(520, 330);
        BackColor = Color.FromArgb(247, 244, 238);
        Font = new Font("Microsoft YaHei UI", 9.5f);

        var bar = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.FromArgb(178, 58, 48) };
        Controls.Add(bar);

        var title = new Label
        {
            Text = "编校每日练  v1.0",
            Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(42, 38, 34),
            AutoSize = true,
            Location = new Point(30, 34)
        };
        Controls.Add(title);

        var sub = new Label
        {
            Text = "《图书编校质量差错案例》每日知识测试 · 免密进入 · 错题库复习",
            Font = new Font("Microsoft YaHei UI", 9.5f),
            ForeColor = Color.FromArgb(120, 110, 100),
            AutoSize = true,
            Location = new Point(32, 82)
        };
        Controls.Add(sub);

        var pathLabel = new Label
        {
            Text = "安装位置：" + Program.InstallDir,
            Font = new Font("Microsoft YaHei UI", 9f),
            ForeColor = Color.FromArgb(120, 110, 100),
            AutoSize = false,
            Size = new Size(458, 40),
            Location = new Point(32, 122)
        };
        Controls.Add(pathLabel);

        _install = new RoundButton
        {
            Text = Installer.IsInstalled ? "重新安装并启动" : "立即安装",
            Size = new Size(180, 44),
            Location = new Point(32, 186),
            Fill = Color.FromArgb(178, 58, 48),
            HoverFill = Color.FromArgb(150, 44, 36),
            PressFill = Color.FromArgb(150, 44, 36),
            TextColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold)
        };
        _install.Click += (_, _) => DoInstall();
        Controls.Add(_install);

        var cancel = new RoundButton
        {
            Text = "取消",
            Size = new Size(100, 44),
            Location = new Point(226, 186),
            Fill = Color.White,
            HoverFill = Color.FromArgb(250, 246, 240),
            PressFill = Color.FromArgb(242, 236, 228),
            LineColor = Color.FromArgb(226, 218, 208),
            TextColor = Color.FromArgb(42, 38, 34)
        };
        cancel.Click += (_, _) => Close();
        Controls.Add(cancel);

        _status = new Label
        {
            Text = "安装后将创建桌面快捷方式，并注册每天 9:00 的练习提醒。",
            Font = new Font("Microsoft YaHei UI", 9f),
            ForeColor = Color.FromArgb(120, 110, 100),
            AutoSize = false,
            Size = new Size(458, 40),
            Location = new Point(32, 250)
        };
        Controls.Add(_status);
    }

    private void DoInstall()
    {
        _install.Enabled = false;
        _status.Text = "正在安装，请稍候…";
        Application.DoEvents();

        bool ok = Installer.Install(out string message);
        if (!ok)
        {
            _status.ForeColor = Color.FromArgb(178, 58, 48);
            _status.Text = message;
            _install.Enabled = true;
            return;
        }

        _status.ForeColor = Color.FromArgb(30, 132, 73);
        _status.Text = "安装完成，正在启动…";
        Application.DoEvents();
        Installer.Launch();
        DialogResult = DialogResult.OK;
        Close();
    }
}

public class RoundButton : Button
{
    public int Radius { get; set; } = 10;
    public Color Fill { get; set; } = Color.White;
    public Color HoverFill { get; set; } = Color.White;
    public Color PressFill { get; set; } = Color.White;
    public Color LineColor { get; set; } = Color.Transparent;

    private bool _hover;
    private bool _press;

    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _press = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);

        var color = !Enabled ? Color.FromArgb(206, 198, 190) : (_press ? PressFill : (_hover ? HoverFill : Fill));
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Round(rect, Radius))
        using (var b = new SolidBrush(color))
            g.FillPath(b, path);
        if (LineColor.A > 0)
        {
            using var path = Round(rect, Radius);
            using var p = new Pen(LineColor);
            g.DrawPath(p, path);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    public Color TextColor { get; set; } = Color.Black;

    private static System.Drawing.Drawing2D.GraphicsPath Round(Rectangle r, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        int d = Math.Max(2, radius * 2);
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
