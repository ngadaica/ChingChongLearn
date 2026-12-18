using ChingchongLearn;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using NAudio.Wave;

static class Checks
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
    static IEnumerable<Button> Buttons(DependencyObject parent)
    {
        if (parent is Button b) yield return b;
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
            foreach (var button in Buttons(child)) yield return button;
    }
    static void Click(DependencyObject root, string name)
    {
        var button = Buttons(root).FirstOrDefault(b => b.IsEnabled && b.Visibility == Visibility.Visible &&
            (AutomationProperties.GetName(b) == name || b.Content is TextBlock t && t.Text == name || b.Content as string == name));
        Require(button != null, "Missing button " + name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static void CheckMedia(StudyViewModel vm)
    {
        var root = AppContext.BaseDirectory;
        var audio = Directory.GetFiles(Path.Combine(root, "Assets", "Audio"), "*.mp3");
        foreach (var file in audio)
        {
            using var stream = new Mp3FileReader(file);
            Require(stream.TotalTime.TotalMilliseconds > 100 && stream.Read(new byte[8192], 0, 8192) > 0, file);
        }
        var files = audio.Select(f=>Path.GetFileNameWithoutExtension(f)).ToHashSet();
        var words = vm.All.Select(s=>vm.Word(s).Hanzi).ToArray();
        foreach (var word in words.Concat(vm.Lessons.Select(l => l.Phrase)))
            Require(files.Contains(word), word);
        var chat = JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Data","dialogue.json")));
        foreach(var scene in chat.RootElement.EnumerateArray())
            foreach(var line in scene.GetProperty("Options").EnumerateArray().Append(scene.GetProperty("Line")))
                Require(files.Contains(line.GetString()), line.GetString());
        var characters = string.Concat(words).Distinct().ToList();
        foreach (var c in characters)
        {
            using var glyph = JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Data","Strokes",c+".json")));
            var strokes = glyph.RootElement.GetProperty("strokes");
            Require(strokes.GetArrayLength() == glyph.RootElement.GetProperty("medians").GetArrayLength(), c.ToString());
            foreach(var path in strokes.EnumerateArray()) Geometry.Parse(path.GetString());
        }
        Console.WriteLine($"{files.Count} audio clips, {words.Length} words, {characters.Count} characters");
    }
    [STAThread]
    static void Main()
    {
        var app = new App();
        var path = Directory.CreateTempSubdirectory("StudyChecks-").FullName;
        var win = new MainWindow(path);
        var vm = (StudyViewModel)win.DataContext;
        vm.P.Autoplay = false;
        CheckMedia(vm);
        foreach (var l in vm.Lessons)
        {
            Click(win, "Trang chủ");
            Click(win, "Bắt đầu học");
            var session = vm.P.Pending[l.Id];
            while (vm.P.Pending.ContainsKey(l.Id))
            {
                var step = session.Current;
                var word = vm.Word(step);
                if (step.Mode == Mode.Intro) { Click(win.Page, "Khám phá từ mới"); continue; }
                if (step.Mode == Mode.Card) { Click(win.Page, "Tiếp tục"); continue; }
                if (step.Mode == Mode.Example) { Click(win.Page, "Thử sức"); continue; }
                if (l.Id == 1 && step.Mode == Mode.Listen && session.Errors == 0)
                {
                    var other = l.Words.First(x=>x!=word);
                    Click(win.Page, other.Pinyin+"   ·   "+other.Meaning);
                    using var store = new ProfileStore(path);
                    var restored = new StudyViewModel(store);
                    var resumed = restored.P.Pending[1];
                    Require(resumed.Graded == false && resumed.Current == step && resumed.Steps.Last() == step, "resume failed");
                    Require(restored.Due.Count() == 1 && restored.P.Xp == 5, "incorrect grading");
                    Click(win, "Trang chủ");
                    Click(win, "Học tiếp");
                }
                else if (step.Mode == Mode.Order)
                {
                    foreach (var part in l.Parts) Click(win.Page, part);
                    Click(win.Page, "Kiểm tra");
                }
                else
                {
                    Click(win.Page, step.Mode switch {
                        Mode.Concept => l.Options[0], Mode.Recall => word.Hanzi, Mode.Meaning => word.Meaning,
                        Mode.Listen => word.Pinyin+"   ·   "+word.Meaning, Mode.Tone => word.Pinyin,
                        _ => throw new Exception("Unknown step")
                    });
                    Require(session.Graded == true, "correct answer rejected");
                }
                Click(win.Page, session.Cursor+1 == session.Steps.Count ? "Xem kết quả" : "Tiếp tục");
            }
            Require(vm.P.Done.Contains(l.Id), "not complete");
        }
        using var check = new ProfileStore(path);
        var profile = check.Load();
        Require(profile.Done.Count == 20 && profile.Pending.Count == 0 && profile.Words.Count == 89, "save");
        Require(profile.Words.Values.Sum(m=>m.Mistakes) == 1 && !vm.Due.Any(), "retry");
        Require(profile.Xp == 20*20+(89+20*3)*5, "xp");
        var now = DateTime.Now;
        var card = new Memory();
        card.Answer(false, now);
        card.Answer(true, now);
        Require(card.Due == now.AddMinutes(10), "short review");
        card.Answer(true, card.Due);
        Require(card.Due == now.AddMinutes(10).AddDays(1), "long review");
        Console.WriteLine($"Passed {profile.Done.Count} lessons, retry, schedule, save and resume, {profile.Xp} XP.");
        win.Close();
    }
}
