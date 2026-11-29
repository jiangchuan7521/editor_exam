using System.Text.Json;

namespace EditorExam;

public class Question
{
    public string Id { get; set; } = "";
    public string SectionId { get; set; } = "";
    public string Stem { get; set; } = "";
    public List<string> Options { get; set; } = new();
    public int Answer { get; set; }
    public string Explanation { get; set; } = "";
    public int SourcePage { get; set; }
}

public class SectionInfo
{
    public string Id { get; set; } = "";
    public int No { get; set; }
    public string Title { get; set; } = "";
    public int PageStart { get; set; }
    public int PageEnd { get; set; }
}

public class ChapterInfo
{
    public int No { get; set; }
    public string Title { get; set; } = "";
    public int PageStart { get; set; }
    public int PageEnd { get; set; }
    public List<SectionInfo> Sections { get; set; } = new();
}

public class QuestionBank
{
    public string Book { get; set; } = "";
    public string Version { get; set; } = "";
    public string Source { get; set; } = "";
    public List<ChapterInfo> Chapters { get; set; } = new();
    public List<Question> Questions { get; set; } = new();
}

public class Settings
{
    public bool ReminderEnabled { get; set; } = true;
    public string ReminderTime { get; set; } = "09:00";
    public bool AutoStart { get; set; } = true;
    public int DailyCount { get; set; } = 20;
}

public class QuestionStat
{
    public int WrongTotal { get; set; }
    public int CorrectTotal { get; set; }
    public int ConsecutiveCorrect { get; set; }
    public bool InWrongBook { get; set; }
    public string LastAnsweredAt { get; set; } = "";
}

public class DailyRecord
{
    public string Date { get; set; } = "";
    public List<string> QuestionIds { get; set; } = new();
    public List<string> AnsweredIds { get; set; } = new();
    public int Correct { get; set; }
    public bool Finished { get; set; }
}

public class AccountState
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public Dictionary<string, QuestionStat> Stats { get; set; } = new();
    public Dictionary<string, DailyRecord> Daily { get; set; } = new();
}

public class AppState
{
    public int Version { get; set; } = 1;
    public Settings Settings { get; set; } = new();
    public string CurrentAccount { get; set; } = AccountIds.JingId;
    public string LastReminderDate { get; set; } = "";
    public Dictionary<string, AccountState> Accounts { get; set; } = new();
}

public static class AccountIds
{
    public const string JingId = "jing";

    public static AccountState CreateJing()
    {
        return new AccountState { Id = JingId, Name = "静" };
    }
}

public static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
}
