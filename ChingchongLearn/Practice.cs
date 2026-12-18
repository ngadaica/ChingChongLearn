using System.Globalization;
using System.Text;
using System.Windows.Threading;

namespace ChingchongLearn;
public partial class MainWindow
{
    Button Tile(int art, string label, string note, Action action)
    {
        var inner = Split(Split(Gap(Art(art, 60), 0, 0, 20), V(HeadingText(label, 18), Gap(T(note, 15, "Sub"), 0, 4)), true), Gap(I(K.ChevronRight, 20, "Accent"), 10));
        var b = Btn(inner, action, "Paper", x: 20, y: 18, line: true);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        return Gap(b, 0, 0, 0, 12);
    }
    void Games()
    {
        Page.Children.Add(Tile(0, "Một ngày cùng Gấu Trúc", "Hội thoại 8 lượt từ lúc làm quen tới khi tạm biệt. Có gợi ý dịch.", () => Conversation()));
        Page.Children.Add(Tile(5, "Đôi tai tinh tường", "Nghe và đoán từ. Có thể nghe chậm bất cứ lúc nào.", () => Game(0)));
        Page.Children.Add(Tile(11, "Ghép thẻ", "Tìm bốn cặp chữ Hán và nghĩa tiếng Việt.", Pairs));
        Page.Children.Add(Tile(6, "Bậc thầy thanh điệu", "Cùng một âm ma, bạn có phân biệt được cả bốn thanh?", () => Game(1)));
        Page.Children.Add(Tile(4, "Xếp chữ thành câu", "Ghép các từ thành câu theo nghĩa tiếng Việt.", () => Game(2)));
    }
    IEnumerable<Step> Pool() => vm.Seen.Concat(vm.All.Take(4)).Distinct().OrderBy(_ => Random.Shared.Next());
    void Game(int game)
    {
        var steps = game switch
        {
            1 => vm.All.Where(s => s.LessonId == 2).OrderBy(_ => Random.Shared.Next()).Select(s => s with { Mode = Mode.Tone }),
            2 => vm.Lessons.Where(l => P.Done.Count == 0 ? l.Id <= 3 : P.Done.Contains(l.Id)).OrderBy(_ => Random.Shared.Next()).Take(5).Select(l => new Step(l.Id, Mode.Order)),
            _ => Pool().Take(8)
        };
        Study(new Session { Id = -game - 1, Steps = steps.ToList() });
    }
    void Pairs()
    {
        Clear("Ghép thẻ");
        Page.MaxWidth = 800;
        var status = T("Chọn một chữ Hán rồi tìm nghĩa tương ứng.", 17, "Sub", true);
        Page.Children.Add(Gap(Split(status, Tool(K.RotateCcw, "Trộn bộ thẻ mới", Pairs)), 0, 0, 0, 16));
        var board = new UniformGrid { Columns = 2 };
        Page.Children.Add(board);
        var steps = Pool().DistinctBy(s => vm.Word(s).Meaning).Take(4).ToArray();
        var session = new Session { Id = -4 };
        (Button button, Step step, int side)? first = null;
        bool waiting = false;
        void Pick(Button b, Step s, int side)
        {
            if (waiting) return;
            if (first == null || first.Value.side == side)
            {
                if (first != null) first.Value.button.Background = B("Paper");
                first = (b, s, side);
                b.Background = B("Soft");
                if (side == 0) sound.Play(vm.Word(s).Hanzi, P.Slow);
                return;
            }
            var a = first.Value;
            first = null;
            var selected = side == 0 ? s : a.step;
            var w = vm.Word(selected);
            bool right = s == a.step;
            session.Steps.Add(selected with { Mode = Mode.Recall });
            session.Cursor = session.Steps.Count - 1;
            vm.Grade(session, right);
            status.Text = $"{w.Hanzi}   ·   {w.Pinyin}   ·   {w.Meaning}      " + (right ? "+5 XP" : "Thử lại nhé!");
            status.Foreground = B(right ? "Accent" : "Red");
            b.Background = a.button.Background = B(right ? "Soft" : "Blush");
            sound.Play(w.Hanzi, P.Slow);
            if (right)
            {
                a.button.IsEnabled = b.IsEnabled = false;
                if (session.Correct == 4)
                {
                    vm.Finish(session);
                    Page.Children.Add(Gap(Center(HeadingText($"Đã ghép đủ 4 cặp!    +{session.Earned} XP")), 0, 18));
                    Page.Children.Add(Gap(Center(Primary("Chơi tiếp", Pairs)), 0, 15));
                }
            }
            else
            {
                waiting = true;
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
                t.Tick += (_, _) => { t.Stop(); waiting = false; b.Background = a.button.Background = B("Paper"); };
                t.Start();
            }
        }
        var shuffled = steps.OrderBy(_ => Random.Shared.Next()).ToArray();
        if (shuffled.SequenceEqual(steps)) Array.Reverse(shuffled);
        for (int i = 0; i < 4; i++)
            foreach (int side in new[] { 0, 1 })
            {
                var s = side == 0 ? steps[i] : shuffled[i];
                var w = vm.Word(s);
                Button b = null!;
                b = Btn(Center(T(side == 0 ? w.Hanzi : w.Meaning, side == 0 ? 28 : 19, "Ink", true)), () => Pick(b, s, side), "Paper", y: 22, line: true);
                board.Children.Add(Gap(b, 6, 6, 6, 6));
            }
    }
    void Review()
    {
        var due = vm.Due.OrderBy(s => P.Words[vm.Word(s).Hanzi].Due).ToList();
        var saved = vm.All.Where(s => P.Stars.Contains(vm.Word(s).Hanzi)).ToList();
        var hard = vm.Seen.Where(s => P.Words[vm.Word(s).Hanzi].Mistakes > 0).ToList();
        void Set(int art, string title, List<Step> list)
        {
            var btn = Tile(art, title, $"{list.Count} từ   •   Tối đa 10 từ mỗi lượt", () =>
            {
                Study(new Session { Steps = list.Take(10).Select((s, i) => s with { Mode = i % 2 == 0 ? Mode.Recall : Mode.Listen }).ToList() });
            });
            btn.IsEnabled = list.Count > 0;
            Page.Children.Add(btn);
        }
        if (!vm.Seen.Any()) Page.Children.Add(Tile(0, "Bắt đầu học", "Trả lời câu hỏi từ vựng trong bài để tạo lịch ôn cá nhân.", () => Start(vm.Next)));
        else if (due.Count == 0) Page.Children.Add(Gap(Box(T("Bạn đã ôn hết! Lượt tiếp theo vào " + P.Words.Values.Min(m => m.Due).ToString("HH:mm  dd/MM") + ".", 16, "Accent", true), "Soft"), 0, 0, 0, 16));
        Set(9, "Đến hạn ôn", due);
        Set(11, "Các từ từng nhầm", hard.OrderByDescending(s => P.Words[vm.Word(s).Hanzi].Mistakes).ToList());
        Set(2, "Từ đã lưu", saved.OrderBy(_ => Random.Shared.Next()).ToList());
        Set(4, "Ôn tự do", vm.Seen.OrderBy(_ => Random.Shared.Next()).ToList());
    }
    static string Fold(string s) => string.Concat(s.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD)
        .Where(c => !char.IsWhiteSpace(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    void DictionaryPage()
    {
        var search = new TextBox { MaxLength = 60 };
        var rows = V();
        var count = T("", 14, "Sub");
        bool saved = false;
        var filter = Btn("Đã lưu", () => { }, "Paper", "Accent", line: true);
        Page.Children.Add(Gap(T("Tìm theo chữ Hán, Pinyin hoặc nghĩa tiếng Việt", 16, "Sub"), 0, 0, 0, 9));
        Page.Children.Add(Split(search, Gap(filter, 10)));
        Page.Children.Add(Gap(count, 0, 12, 0, 12));
        Page.Children.Add(rows);
        void Refresh()
        {
            rows.Children.Clear();
            var q = Fold(search.Text);
            foreach (var s in vm.All)
            {
                var w = vm.Word(s);
                if (saved && !P.Stars.Contains(w.Hanzi)) continue;
                if (!new[] { w.Hanzi, w.Meaning, w.Pinyin }.Any(t => Fold(t).Contains(q))) continue;
                var text = V(T(w.Hanzi + "   " + w.Pinyin, 19, "Ink", true), T(w.Meaning, 14, "Sub"));
                var star = Star(w);
                star.Click += (_, _) => { if (saved) Refresh(); };
                rows.Children.Add(Gap(Box(Split(text, H(Play(w.Hanzi), Gap(Tool(K.Brush, "Tập viết", () => Writing(w.Hanzi[0].ToString())), 8, 0, 6), star)), pad: 12, radius: 12), 0, 0, 0, 7));
            }
            count.Text = rows.Children.Count == 0 ? "Chưa tìm thấy từ phù hợp." : $"{rows.Children.Count} mục từ";
        }
        filter.Click += (_, _) => { saved = !saved; filter.Background = B(saved ? "Soft" : "Paper"); Refresh(); };
        search.TextChanged += (_, _) => Refresh();
        Refresh();
    }
    void ProgressPage()
    {
        Page.Children.Add(Box(V(Split(HeadingText(vm.LevelLabel), T(vm.XpLabel, 19, "Accent", true)),
            Gap(Bar(P.Xp % 100 / 100.0), 0, 14, 0, 12), T($"Còn {100 - P.Xp % 100} XP để lên cấp   •   {P.Done.Count}/{vm.Lessons.Length} bài hoàn thành   •   {P.Words.Count} từ đã luyện", 15, "Sub"))));
        Page.Children.Add(Gap(HeadingText("Huy hiệu hành trình"), 0, 24, 0, 12));
        void Badge(int art, string name, int value, int goal, string unit)
        {
            var badge = Box(Split(Gap(Art(art, 55), 0, 0, 16), V(Split(HeadingText(name, 17), T(value >= goal ? "Đã đạt" : $"{value}/{goal} {unit}", 15, "Accent", true)),
                Gap(Bar((double)value / goal), 0, 10)), true), pad: 16);
            Page.Children.Add(Gap(badge, 0, 0, 0, 10));
        }
        Badge(12, "Mầm trúc đầu tiên", P.Done.Count, 1, "bài");
        Badge(1, "Chăm chỉ", P.Streak, 7, "ngày liên tiếp");
        Badge(7, "Bút pháp", P.Written.Count, 10, "chữ");
        Badge(10, "Cao thủ", P.Days.Values.Sum(d => d.Games), 5, "trò chơi");
        Badge(13, "Tốt nghiệp nhập môn", P.Done.Count(i => i <= 12), 12, "bài");
    }
    void Preferences()
    {
        var name = new TextBox { Text = P.Name, MaxLength = 20 };
        Page.MaxWidth = 780;
        var info = T("Tên hiển thị", 16, "Sub", true);
        Page.Children.Add(Gap(info, 0, 0, 0, 10));
        Page.Children.Add(Gap(Split(name, Gap(Btn("Lưu tên", () => { P.Name = string.IsNullOrWhiteSpace(name.Text) ? "bạn" : name.Text.Trim(); vm.Save(); info.Text = "Đã lưu tên hiển thị"; }, "Soft", "Accent"), 12)), 0, 0, 0, 22));
        void Toggle(string title, bool on, Action change)
        {
            Page.Children.Add(Gap(Box(Split(T(title, 16, "Ink", true), Btn(on ? "Đang bật" : "Đang tắt", () =>
            {
                change(); vm.Save(); Theme(); Go(7);
            }, on ? "Soft" : "Ground", on ? "Accent" : "Sub", 22)), pad: 16), 0, 0, 0, 12));
        }
        Toggle("Giao diện tối", P.Dark, () => P.Dark = !P.Dark);
        Toggle("Tự phát âm khi mở thẻ và bài nghe", P.Autoplay, () => P.Autoplay = !P.Autoplay);
        Toggle("Ưu tiên tốc độ đọc chậm", P.Slow, () => P.Slow = !P.Slow);
        Toggle("Hiện Pinyin trên thẻ từ", P.Pinyin, () => P.Pinyin = !P.Pinyin);
        Page.Children.Add(Gap(T("Tiến độ được lưu trên máy trong %LocalAppData%\\HanziQuest. Bản thu chỉ dùng để bạn tự nghe và so sánh, không gửi lên mạng.", 14, "Sub"), 0, 12));
    }
}


