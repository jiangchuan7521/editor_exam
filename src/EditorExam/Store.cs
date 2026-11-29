using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace EditorExam;

public class AnswerOutcome
{
    public int WrongTotal { get; set; }
    public int ConsecutiveCorrect { get; set; }
    public bool RemovedFromWrongBook { get; set; }
    public bool InWrongBook { get; set; }
}

public static class Store
{
    public const string AppName = "EditorExam";
    public const string TaskName = "EditorExam_DailyReminder";

    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EditorExam", "data");

    public static string StatePath => Path.Combine(DataDir, "state.json");
    public static string QuestionsPath => Path.Combine(DataDir, "questions.json");
    public static string BookPath => Path.Combine(DataDir, "book.json");

    public static string ExePath => Environment.ProcessPath ?? Application.ExecutablePath;

    private static QuestionBank? _bank;
    private static AppState? _state;

    public static QuestionBank Bank
    {
        get
        {
            if (_bank != null) return _bank;
            EnsureDataDir();
            var asm = Assembly.GetExecutingAssembly();

            // 内置题库：版本变化时自动升级到新版题库，不影响已有答题记录
            string embeddedJson;
            using (var res = asm.GetManifestResourceStream("EditorExam.questions.json")
                              ?? throw new FileNotFoundException("缺少内置题库资源 questions.json"))
            using (var sr = new StreamReader(res, Encoding.UTF8))
            {
                embeddedJson = sr.ReadToEnd();
            }
            var embedded = JsonSerializer.Deserialize<QuestionBank>(embeddedJson, Json.Options) ?? new QuestionBank();
            if (!File.Exists(QuestionsPath))
            {
                File.WriteAllText(QuestionsPath, embeddedJson);
                _bank = embedded;
            }
            else
            {
                var existing = JsonSerializer.Deserialize<QuestionBank>(File.ReadAllText(QuestionsPath), Json.Options);
                if (existing == null || !string.Equals(existing.Version, embedded.Version, StringComparison.Ordinal))
                {
                    File.WriteAllText(QuestionsPath, embeddedJson);
                    _bank = embedded;
                }
                else
                {
                    _bank = existing;
                }
            }

            // 结构化全书为只读参考资料，每次启动都以内置版本为准
            using (var bookRes = asm.GetManifestResourceStream("EditorExam.book.json"))
            {
                if (bookRes != null)
                {
                    using var bfs = File.Create(BookPath);
                    bookRes.CopyTo(bfs);
                }
            }
            return _bank;
        }
    }

    public static AppState State
    {
        get
        {
            if (_state != null) return _state;
            EnsureDataDir();
            if (File.Exists(StatePath))
            {
                try
                {
                    _state = JsonSerializer.Deserialize<AppState>(File.ReadAllText(StatePath), Json.Options);
                }
                catch
                {
                    _state = null;
                }
            }
            _state ??= new AppState();
            _state.Settings ??= new Settings();
            _state.Accounts ??= new Dictionary<string, AccountState>();
            if (!_state.Accounts.ContainsKey(AccountIds.JingId))
                _state.Accounts[AccountIds.JingId] = AccountIds.CreateJing();
            if (string.IsNullOrEmpty(_state.CurrentAccount) || !_state.Accounts.ContainsKey(_state.CurrentAccount))
                _state.CurrentAccount = AccountIds.JingId;
            var acc = _state.Accounts[_state.CurrentAccount];
            acc.Stats ??= new Dictionary<string, QuestionStat>();
            acc.Daily ??= new Dictionary<string, DailyRecord>();
            return _state;
        }
    }

    public static AccountState Account => State.Accounts[State.CurrentAccount];

    public static void Save()
    {
        EnsureDataDir();
        File.WriteAllText(StatePath, JsonSerializer.Serialize(State, Json.Options));
    }

    public static void EnsureDataDir() => Directory.CreateDirectory(DataDir);

    public static string TodayKey => DateTime.Now.ToString("yyyy-MM-dd");

    public static QuestionStat GetOrCreateStat(string questionId)
    {
        var acc = Account;
        if (!acc.Stats.TryGetValue(questionId, out var stat))
        {
            stat = new QuestionStat();
            acc.Stats[questionId] = stat;
        }
        return stat;
    }

    public static DailyRecord GetTodayRecord()
    {
        var acc = Account;
        if (!acc.Daily.TryGetValue(TodayKey, out var rec))
        {
            rec = new DailyRecord { Date = TodayKey };
            acc.Daily[TodayKey] = rec;
        }
        return rec;
    }

    public static List<Question> GetDailyQuestions()
    {
        var acc = Account;
        var rec = GetTodayRecord();
        int count = Math.Max(1, State.Settings.DailyCount);
        if (rec.QuestionIds.Count == 0)
        {
            var ordered = Bank.Questions
                .OrderBy(q => acc.Stats.TryGetValue(q.Id, out var s) ? s.CorrectTotal : 0)
                .ThenBy(q => acc.Stats.TryGetValue(q.Id, out var s2) && !string.IsNullOrEmpty(s2.LastAnsweredAt)
                    ? s2.LastAnsweredAt : "0000")
                .ThenBy(q => q.Id)
                .Take(count)
                .Select(q => q.Id)
                .ToList();
            rec.QuestionIds = ordered;
            Save();
        }
        var map = Bank.Questions.ToDictionary(q => q.Id);
        return rec.QuestionIds.Where(map.ContainsKey).Select(id => map[id]).ToList();
    }

    public static List<Question> GetWrongBookQuestions()
    {
        var acc = Account;
        return Bank.Questions
            .Where(q => acc.Stats.TryGetValue(q.Id, out var s) && s.InWrongBook)
            .OrderByDescending(q => acc.Stats[q.Id].WrongTotal)
            .ThenBy(q => q.Id)
            .Take(20)
            .ToList();
    }

    public static int WrongBookCount => Bank.Questions.Count(q =>
        Account.Stats.TryGetValue(q.Id, out var s) && s.InWrongBook);

    public static AnswerOutcome RecordAnswer(Question q, bool correct)
    {
        var stat = GetOrCreateStat(q.Id);
        var outcome = new AnswerOutcome();
        if (correct)
        {
            stat.CorrectTotal++;
            if (stat.InWrongBook)
            {
                stat.ConsecutiveCorrect++;
                if (stat.ConsecutiveCorrect >= 2)
                {
                    stat.InWrongBook = false;
                    outcome.RemovedFromWrongBook = true;
                }
            }
        }
        else
        {
            stat.WrongTotal++;
            stat.InWrongBook = true;
            stat.ConsecutiveCorrect = 0;
        }
        stat.LastAnsweredAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        outcome.WrongTotal = stat.WrongTotal;
        outcome.ConsecutiveCorrect = stat.ConsecutiveCorrect;
        outcome.InWrongBook = stat.InWrongBook;

        var rec = GetTodayRecord();
        if (rec.QuestionIds.Contains(q.Id) && !rec.AnsweredIds.Contains(q.Id))
        {
            rec.AnsweredIds.Add(q.Id);
            if (correct) rec.Correct++;
            rec.Finished = rec.QuestionIds.All(rec.AnsweredIds.Contains);
        }
        Save();
        return outcome;
    }

    public static (int total, int attempted, int mastered) SectionProgress(string sectionId)
    {
        var qs = Bank.Questions.Where(q => q.SectionId == sectionId).ToList();
        int attempted = qs.Count(q => Account.Stats.TryGetValue(q.Id, out var s) && !string.IsNullOrEmpty(s.LastAnsweredAt));
        int mastered = qs.Count(q => Account.Stats.TryGetValue(q.Id, out var s) && s.CorrectTotal > 0);
        return (qs.Count, attempted, mastered);
    }

    public static string RunHidden(string exe, params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi)!;
            string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
            return output.Trim();
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string ApplyReminderTask()
    {
        var s = State.Settings;
        string output;
        if (s.ReminderEnabled)
        {
            output = RunHidden("schtasks.exe", "/Create", "/TN", TaskName,
                "/TR", $"\"{ExePath}\" --remind", "/SC", "DAILY", "/ST", s.ReminderTime, "/F");
        }
        else
        {
            RunHidden("schtasks.exe", "/Delete", "/TN", TaskName, "/F");
            output = "已关闭提醒";
        }
        ApplyAutoStart();
        return output;
    }

    public static void ApplyAutoStart()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;
            if (State.Settings.AutoStart)
                key.SetValue(AppName, $"\"{ExePath}\" --tray");
            else
                key.DeleteValue(AppName, false);
        }
        catch
        {
            // 注册表写入失败不影响主功能
        }
    }

    public static void RemoveSystemIntegration()
    {
        RunHidden("schtasks.exe", "/Delete", "/TN", TaskName, "/F");
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            key?.DeleteValue(AppName, false);
        }
        catch { }
    }

    public static void OpenDataFolder()
    {
        EnsureDataDir();
        Process.Start(new ProcessStartInfo("explorer.exe", DataDir) { UseShellExecute = true });
    }

    public static List<string> ExportStructuredData(string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        var files = new List<string>();
        if (File.Exists(QuestionsPath))
        {
            var dest = Path.Combine(targetDir, "questions.json");
            File.Copy(QuestionsPath, dest, true);
            files.Add(dest);
        }
        if (File.Exists(BookPath))
        {
            var dest = Path.Combine(targetDir, "book.json");
            File.Copy(BookPath, dest, true);
            files.Add(dest);
        }
        return files;
    }

    public static List<string> ExportProgress(string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        var dest = Path.Combine(targetDir, $"progress_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.Copy(StatePath, dest, true);
        return new List<string> { dest };
    }
}
