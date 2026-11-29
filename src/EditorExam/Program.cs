using System.Drawing;
using System.Reflection;

namespace EditorExam;

internal static class Program
{
    public const string AppVersion = "v1.1.0";

    [STAThread]
    private static void Main(string[] args)
    {
        try
        {
            Run(args);
        }
        catch (Exception ex)
        {
            try
            {
                Store.EnsureDataDir();
                File.AppendAllText(Path.Combine(Store.DataDir, "error.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex}{Environment.NewLine}");
            }
            catch { }
            MessageBox.Show("程序启动失败：" + ex.Message, "编校每日练",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Run(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            try
            {
                Store.EnsureDataDir();
                File.AppendAllText(Path.Combine(Store.DataDir, "error.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} UI {e.Exception}{Environment.NewLine}");
            }
            catch { }
            MessageBox.Show("程序出现异常：" + e.Exception.Message, "编校每日练",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "";

        if (arg == "--install")
        {
            RunInstall();
            return;
        }
        if (arg == "--uninstall")
        {
            Store.RemoveSystemIntegration();
            return;
        }
        if (arg == "--remind")
        {
            Application.Run(new ReminderForm());
            return;
        }

        bool tray = arg == "--tray";
        bool created;
        using var mutex = new Mutex(true, "EditorExam_Main_Instance", out created);
        if (!created)
        {
            if (!tray)
                MessageBox.Show("编校每日练已经在运行。", "编校每日练",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Store.EnsureDataDir();
        if (!File.Exists(Store.StatePath)) Store.Save();

        if (!tray)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK)
            {
                return;
            }
        }

        Application.Run(new MainForm(tray));
    }

    private static void RunInstall()
    {
        try
        {
            Store.EnsureDataDir();
            _ = Store.Bank;
            Store.Save();
            Store.ApplyAutoStart();
            Store.ApplyReminderTask();
            File.AppendAllText(Path.Combine(Store.DataDir, "install.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} installed, exe={Store.ExePath}{Environment.NewLine}");
        }
        catch (Exception ex)
        {
            File.AppendAllText(Path.Combine(Store.DataDir, "install.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} install error: {ex.Message}{Environment.NewLine}");
        }
    }
}

internal static class AppIcon
{
    private static Icon? _icon;

    public static Icon Load()
    {
        if (_icon != null) return _icon;
        try
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EditorExam.app.ico");
            if (stream != null)
            {
                _icon = new Icon(stream);
                return _icon;
            }
        }
        catch
        {
            // 使用系统默认图标
        }
        try
        {
            _icon = Icon.ExtractAssociatedIcon(Store.ExePath) ?? SystemIcons.Application;
        }
        catch
        {
            _icon = SystemIcons.Application;
        }
        return _icon;
    }
}
