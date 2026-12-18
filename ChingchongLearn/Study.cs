using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Data.Sqlite;

namespace ChingchongLearn;

public record Word(string Hanzi, string Pinyin, string Meaning, string? Hint = null);
public record Lesson(int Id, string Title, int Art, string Goal, string Intro, string Translation,
    string Reading, string Tip, string Question, string[] Options, string[] Parts, Word[] Words)
{
    public string Phrase => string.Concat(Parts);
    public string Level => Id <= 12 ? "Nhập môn" : "HSK 1";
    public int Number => Id <= 12 ? Id : Id - 12;
}
public enum Mode { Intro, Card, Example, Concept, Listen, Meaning, Order, Tone, Recall }
public record Step(int LessonId, Mode Mode, int Index = 0);
public class Session
{
    public int Id { get; set; }
    public List<Step> Steps { get; set; } = [];
    public int Cursor { get; set; }
    public int Errors { get; set; }
    public int Correct { get; set; }
    public int Earned { get; set; }
    public bool? Graded { get; set; }
    public int Combo { get; set; }
    public Step Current => Steps[Cursor];

    public static Session Start(Lesson l)
    {
        var s = new Session { Id = l.Id };
        s.Steps.Add(new(l.Id, Mode.Intro));
        for (var i = 0; i < l.Words.Length; i++) s.Steps.Add(new(l.Id, Mode.Card, i));
        s.Steps.Add(new(l.Id, Mode.Example));
        s.Steps.Add(new(l.Id, Mode.Concept));
        foreach (var i in Enumerable.Range(0, l.Words.Length).OrderBy(_ => Random.Shared.Next()))
            s.Steps.Add(new(l.Id, l.Id == 2 ? Mode.Tone : l.Id <= 8 || i % 2 == 0 ? Mode.Listen : Mode.Meaning, i));
        s.Steps.Add(new(l.Id, Mode.Recall, Random.Shared.Next(l.Words.Length)));
        s.Steps.Add(new(l.Id, Mode.Order));
        return s;
    }
}
public class Memory
{
    public DateTime Due { get; set; }
    public int Stage { get; set; }
    public int Mistakes { get; set; }
    public bool Weak { get; set; }
    public void Answer(bool right, DateTime now)
    {
        if (!right)
        {
            Mistakes++;
            Stage = 0;
            Weak = true;
            Due = now.AddMinutes(10);
        }
        else if (Due <= now || Weak)
        {
            int[] days = [1, 3, 7, 14, 30, 60];
            // A quick correction still needs a delayed retrieval.
            if (Due <= now) Due = now.AddDays(days[Math.Min(Stage++, days.Length - 1)]);
            Weak = false;
        }
    }
}
public class Daily
{
    public int Lessons { get; set; }
    public int Answers { get; set; }
    public int Games { get; set; }
    public int Writes { get; set; }
    public int Xp { get; set; }
}
public class Profile
{
    public string Name { get; set; } = "bạn";
    public bool Autoplay { get; set; } = true;
    public bool Dark { get; set; }
    public bool Pinyin { get; set; } = true;
    public bool Slow { get; set; }
    public HashSet<int> Done { get; set; } = [];
    public Dictionary<int, Session> Pending { get; set; } = [];
    public int Last { get; set; }
    public HashSet<string> Stars { get; set; } = [];
    public Dictionary<string, Memory> Words { get; set; } = [];
    public Dictionary<DateOnly, Daily> Days { get; set; } = [];
    public HashSet<string> Written { get; set; } = [];
    public int Xp => Days.Values.Sum(d => d.Xp);
    public int Streak
    {
        get
        {
            var day = DateOnly.FromDateTime(DateTime.Today);
            if (!Days.ContainsKey(day)) day = day.AddDays(-1);
            int result = 0;
            while (Days.ContainsKey(day)) { result++; day = day.AddDays(-1); }
            return result;
        }
    }
}

public sealed class ProfileStore : IDisposable
{
    readonly SqliteConnection db;
    readonly JsonSerializerOptions options = new() { IgnoreReadOnlyProperties = true };
    public ProfileStore(string folder)
    {
        Directory.CreateDirectory(folder);
        db = new(new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "study.db") }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS profiles (id INTEGER PRIMARY KEY, data TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
    }
    public Profile Load()
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT data FROM profiles WHERE id=1";
        return cmd.ExecuteScalar() is string raw ? JsonSerializer.Deserialize<Profile>(raw, options)! : new();
    }
    public void Save(Profile profile)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO profiles(id,data) VALUES(1,$data)";
        cmd.Parameters.AddWithValue("$data", JsonSerializer.Serialize(profile, options));
        cmd.ExecuteNonQuery();
    }
    public void Dispose() => db.Dispose();
}

public sealed class StudyViewModel : ObservableObject
{
    readonly ProfileStore store;
    public Profile P { get; }
    public Lesson[] Lessons { get; } = JsonSerializer.Deserialize<Lesson[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "lessons.json")))!;
    public IEnumerable<Step> All => Lessons.SelectMany(l => l.Words.Select((_, i) => new Step(l.Id, Mode.Listen, i)));
    public Lesson Lesson(Step s) => Lessons[s.LessonId - 1];
    public Word Word(Step s) => Lesson(s).Words[s.Index];
    public Lesson Next => P.Pending.ContainsKey(P.Last) ? Lessons[P.Last - 1] :
        Lessons.FirstOrDefault(l => !P.Done.Contains(l.Id)) ?? Lessons[0];
    public IEnumerable<Step> Seen => All.Where(s => P.Words.ContainsKey(Word(s).Hanzi));
    public IEnumerable<Step> Due => Seen.Where(s => P.Words[Word(s).Hanzi].Due <= DateTime.Now || P.Words[Word(s).Hanzi].Weak);
    public string XpLabel => $"{P.Xp} XP";
    public string DayLabel => $"{P.Streak} ngày";
    public string LevelLabel => $"Cấp {1 + P.Xp / 100}";
    static DateOnly Date => DateOnly.FromDateTime(DateTime.Today);
    public Daily Today => P.Days.GetValueOrDefault(Date) ?? new();
    public StudyViewModel(ProfileStore store) { this.store = store; P = store.Load(); }
    public void Save()
    {
        store.Save(P);
        OnPropertyChanged(string.Empty);
    }
    public Daily Reward(int xp)
    {
        var d = P.Days[Date] = Today;
        d.Xp += xp;
        return d;
    }
    public void Grade(Session session, bool ok)
    {
        session.Graded = ok;
        var s = session.Current;
        if (s.Mode is Mode.Listen or Mode.Meaning or Mode.Tone or Mode.Recall)
        {
            var key = Word(s).Hanzi;
            var card = P.Words[key] = P.Words.GetValueOrDefault(key) ?? new();
            card.Answer(ok, DateTime.Now);
        }
        if (ok)
        {
            session.Correct++;
            session.Combo++;
            session.Earned += 5;
            Reward(5).Answers++;
        }
        else
        {
            session.Errors++;
            session.Combo = 0;
            session.Steps.Add(s);
        }
        Save();
    }
    public void Finish(Session session)
    {
        if (session.Id > 0)
        {
            P.Pending.Remove(session.Id);
            int bonus = P.Done.Add(session.Id) ? 20 : 0;
            session.Earned += bonus;
            Reward(bonus).Lessons++;
        }
        else if (session.Id < 0) Reward(0).Games++;
        Save();
    }
}


