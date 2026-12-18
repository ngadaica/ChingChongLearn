namespace ChingchongLearn;

public partial class MainWindow
{
    void Home()
    {
        Heading.Text = $"Xin chào, {P.Name}!";
        var current = vm.Next;
        var left = V();
        var right = V();
        var cols = Split(Gap(left, 0, 0, 22), right);
        cols.ColumnDefinitions[1].Width = new(0.44, GridUnitType.Star);
        cols.ColumnDefinitions[1].MinWidth = 267;
        Page.Children.Add(cols);

        var label = Box(T($"{current.Level.ToUpper()}   •   BÀI {current.Number:00}", 12, "006F58", true), "CCFFFFFF", 0, 10, false);
        label.Padding = new(11, 5, 11, 5);
        var title = HeadingText(current.Title, 30, "103B35");
        var heroInfo = H(I(K.Clock, 16, "315C53"), Gap(T("5 phút", 14, "315C53", true), 6, 0, 15),
            I(K.BookOpen, 16, "315C53"), Gap(T($"{current.Words.Length} từ mới", 14, "315C53", true), 6));
        var heroText = V(label, Gap(title, 0, 9, 0, 7), heroInfo,
            Gap(Primary(P.Pending.ContainsKey(current.Id) ? "Học tiếp" : P.Done.Contains(current.Id) ? "Học lại" : "Bắt đầu học", () => Start(current)), 0, 22));
        heroText.HorizontalAlignment = HorizontalAlignment.Left;
        heroText.VerticalAlignment = VerticalAlignment.Center;
        foreach (FrameworkElement e in heroText.Children) e.HorizontalAlignment = HorizontalAlignment.Left;
        var overlay = Box(heroText, "Soft", 26, 21, false);
        var hero = Box(overlay, "Soft", 0, 21, false);
        hero.Background = new ImageBrush(panorama) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right };
        hero.SizeChanged += (_, e) =>
        {
            var w = e.NewSize.Width;
            hero.MinHeight = Math.Max(228, w / 3.05);
            heroText.MaxWidth = w * .57;
            title.FontSize = w < 570 ? 23 : 30;
            overlay.Padding = new(w < 570 ? 18 : 28, 18, 12, 18);
            overlay.Background = new LinearGradientBrush(new GradientStopCollection{
                new(Hex("E0F5EB").Color,0),new(Hex("C5E0F5EB").Color,w<630?.42:.28),new(Hex("00E0F5EB").Color,w<630?.62:.55)}, 0);
            ((ImageBrush)hero.Background).Stretch = Stretch.UniformToFill;
        };
        left.Children.Add(hero);
        left.Children.Add(Gap(HeadingText("Luyện tập nhanh"), 0, 24, 0, 13));
        var quick = new UniformGrid { Columns = 3 };
        void Quick(int art, string text, string bg, string fg, Action click, int i)
        {
            var b = Btn(V(Center(Art(art, 56)), Gap(Center(T(text, 15, fg, true)), 0, 7)), click, bg, x: 4, y: 12);
            quick.Children.Add(Gap(b, i == 0 ? 0 : 6, 0, i == 2 ? 0 : 6));
        }
        Quick(5, "Luyện nghe", "EEE9FF", "55399A", () => Game(0), 0);
        Quick(11, "Ghép thẻ", "DDF5F0", "136959", Pairs, 1);
        Quick(7, "Luyện viết", "FFF0D7", "8E4D17", () => Go(4), 2);
        left.Children.Add(quick);
        left.Children.Add(Gap(Split(HeadingText("Lộ trình của bạn"), Btn(H(T("Xem tất cả", 14, "Accent", true), Gap(I(K.ArrowRight, 16, "Accent"), 7)), () => Go(1), x: 6, y: 7)), 0, 17, 0, 9));
        var start = Math.Min(current.Id - 1, vm.Lessons.Length - 3);
        foreach (var l in vm.Lessons.Skip(start).Take(3)) left.Children.Add(LessonRow(l));
        var d = vm.Today;
        var tasks = V(H(Gap(Art(9, 32), 0, 0, 9), HeadingText("Nhiệm vụ hôm nay", 18)));
        void Mission(string text, int count, int goal, string color)
        {
            var label = Split(T(text, 14, "Sub", true), T(count >= goal ? "✓" : $"{count}/{goal}", 14, "Accent", true));
            tasks.Children.Add(Gap(label, 0, 19, 0, 8));
            tasks.Children.Add(Bar((double)count / goal, color));
        }
        Mission("Hoàn thành 1 bài", d.Lessons, 1, "17B593");
        Mission("Trả lời đúng 10 câu", d.Answers, 10, "FFB84A");
        Mission("Chơi 1 trò chơi", d.Games, 1, "A68AF3");
        right.Children.Add(Box(tasks));
        var daily = vm.All.ElementAt((DateTime.Today.DayOfYear + 1) % vm.All.Count());
        var w = vm.Word(daily);
        var word = V(Split(HeadingText("Từ của ngày", 18), Star(w)), Center(HeadingText(w.Hanzi, 44)),
            Center(T(w.Pinyin, 19, "Accent", true)), Gap(Center(T(w.Meaning, 16, "Sub")), 0, 5, 0, 13), Center(Play(w.Hanzi)));
        var scene = new Grid();
        var flower = Art(14, 88);
        flower.HorizontalAlignment = HorizontalAlignment.Left;
        flower.VerticalAlignment = VerticalAlignment.Bottom;
        flower.Opacity = .85;
        scene.Children.Add(Gap(flower, -20, 0, 0, -16));
        scene.Children.Add(word);
        right.Children.Add(Gap(Box(scene), 0, 18));
        int due = vm.Due.Count();
        right.Children.Add(Gap(Box(V(Split(HeadingText("Góc ôn tập", 18), Art(4, 42)),
            Gap(T(due > 0 ? $"{due} từ đang chờ bạn ôn lại." : P.Words.Count > 0 ? "Bạn đã ôn xong các từ đến hạn." : "Hoàn thành bài đầu tiên để tạo bộ từ ôn tập.", 14, "Sub"), 0, 6, 0, 14),
            Btn("Mở ôn tập", () => Go(2), "Soft", "Accent"))), 0, 18));
    }

    Button LessonRow(Lesson l)
    {
        var done = P.Done.Contains(l.Id);
        bool focus = vm.Next.Id == l.Id;
        var block = V(T($"{l.Level}   •   Bài {l.Number:00}", 13, focus ? "Accent" : "Sub", true), Gap(T(l.Title, 17, "Ink", true), 0, 2));
        if (P.Pending.TryGetValue(l.Id, out var s)) block.Children.Add(Gap(Bar((double)s.Cursor / s.Steps.Count, height: 5), 0, 7));
        var end = Box(I(done ? K.Check : focus ? K.Play : K.ChevronRight, 18, focus ? "FFFFFF" : done ? "Accent" : "Sub"), focus ? "008569" : done ? "Soft" : "Ground", 10, 25, false);
        end.VerticalAlignment = VerticalAlignment.Center;
        var row = Split(Split(Gap(Art(l.Art, 47), 0, 0, 16), block, true), Gap(end, 15));
        var b = Btn(row, () => Start(l), "Paper", x: 17, y: 12, line: true);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        if (focus) b.BorderBrush = B("17AE8A");
        return Gap(b, 0, 0, 0, 10);
    }
    void Road()
    {
        foreach (var group in vm.Lessons.GroupBy(l => l.Level))
        {
            int done = group.Count(l => P.Done.Contains(l.Id));
            Page.Children.Add(Gap(Box(V(Split(HeadingText(group.Key == "Nhập môn" ? "Cấp 0  ·  Học viện tân thủ" : "HSK 1  ·  Giao tiếp khởi đầu"),
                T($"{done} / {group.Count()} bài", 15, "Accent", true)), Gap(Bar((double)done / group.Count()), 0, 12)), "Soft", 18, 15, false), 0, 0, 0, 14));
            foreach (var l in group) Page.Children.Add(LessonRow(l));
        }
    }
    Button Star(Word word)
    {
        bool active = P.Stars.Contains(word.Hanzi);
        var b = Tool(active ? K.BookmarkCheck : K.Bookmark, "Lưu vào sổ từ", () => { }, "Paper", active ? "Accent" : "Sub");
        b.Click += (_, _) =>
        {
            active = !active;
            if (active) P.Stars.Add(word.Hanzi); else P.Stars.Remove(word.Hanzi);
            b.Content = I(active ? K.BookmarkCheck : K.Bookmark);
            b.Foreground = B(active ? "Accent" : "Sub");
            vm.Save();
        };
        return b;
    }
}



