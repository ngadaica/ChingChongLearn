namespace ChingchongLearn;

public partial class MainWindow
{
    Button Play(string word) => Tool(K.Volume2, "Nghe mẫu", () => sound.Play(word, P.Slow));
    StackPanel Voice(string word)
    {
        var mic = Btn("Thu âm", () => { }, "Ground", "Sub");
        var replay = Btn("Nghe lại", sound.Replay, "Ground", "Sub");
        replay.IsEnabled = false;
        mic.ToolTip = "Thu tối đa 6 giây, chỉ giữ trong bộ nhớ";
        mic.Click += (_, _) =>
        {
            if (sound.Recording) { sound.End(); return; }
            replay.IsEnabled = false;
            mic.Content = "Dừng thu";
            sound.Record(() => { mic.Content = "Thu lại"; replay.IsEnabled = sound.HasClip; });
        };
        return Center(H(Play(word), Gap(Btn("Nghe chậm", () => sound.Play(word, true), "Soft", "Accent"), 8, 0, 8), mic, Gap(replay, 8)));
    }
    void Start(Lesson l)
    {
        P.Last = l.Id;
        if (!P.Pending.TryGetValue(l.Id, out var s)) P.Pending[l.Id] = s = Session.Start(l);
        vm.Save();
        Study(s);
    }
    void Study(Session s)
    {
        var step = s.Current;
        var l = vm.Lesson(step);
        var w = vm.Word(step);
        var title = s.Id switch { 0 => "Ôn tập", -1 => "Thử thách nghe", -2 => "Bậc thầy thanh điệu", -3 => "Ghép câu", _ => l.Title };
        Clear(title);
        Page.MaxWidth = 840;
        var top = Split(H(Tool(K.ArrowLeft, "Quay lại", () => Go(tab)), Gap(T(s.Id > 0 ? $"{l.Level}   •   Bài {l.Number:00}" : "Luyện tập", 15, "Sub", true), 12)),
            H(Art(1, 24), Gap(T($"Chuỗi {s.Combo}", 14, "Sub", true), 4, 0, 18), T($"{s.Cursor + 1} / {s.Steps.Count}", 16, "Accent", true)));
        Page.Children.Add(top);
        Page.Children.Add(Gap(Bar((double)(s.Cursor + (s.Graded == true ? 1 : 0)) / s.Steps.Count), 0, 14, 0, 22));
        var body = V();
        var sheet = Box(body, pad: 28);
        Page.Children.Add(sheet);
        void Add(UIElement e) => body.Children.Add(e);
        void Next()
        {
            s.Graded = null;
            if (++s.Cursor < s.Steps.Count) { vm.Save(); Study(s); }
            else { vm.Finish(s); Summary(s); }
        }
        void Auto(string text) { if (P.Autoplay) sound.Play(text, P.Slow); }
        void NextBtn(string name = "Tiếp tục") => Add(Gap(Center(Primary(name, Next)), 0, 24));
        void Hint(string tip) => Add(Gap(Box(Split(Gap(I(K.Lightbulb, 22, "Accent"), 0, 0, 12), T(tip, 16), true), "Soft", 17, 14, false), 0, 20));
        if (step.Mode == Mode.Intro)
        {
            Add(Center(Art(l.Art, 100)));
            Add(Gap(Center(HeadingText(l.Goal, 25)), 0, 14, 0, 20));
            var intro = T(l.Intro, 18); intro.LineHeight = 31;
            Add(intro);
            Add(Gap(Center(T("Trong bài này", 14, "Sub", true)), 0, 22, 0, 9));
            var words = Center(new WrapPanel());
            foreach (var v in l.Words) words.Children.Add(Gap(Box(T(v.Hanzi, 21, "Accent", true), "Soft", 12, 12, false), 4, 3, 4, 3));
            Add(words);
            NextBtn("Khám phá từ mới");
            return;
        }
        if (step.Mode is Mode.Card or Mode.Example)
        {
            bool example = step.Mode == Mode.Example;
            var zh = example ? l.Phrase : w.Hanzi;
            string py = example ? l.Reading : w.Pinyin;
            Add(example ? Center(T("CÂU MẪU", 14, "Accent", true)) : Split(T($"THẺ TỪ   {step.Index + 1} / {l.Words.Length}", 14, "Accent", true), Star(w)));
            var hanzi = HeadingText(zh, 32);
            hanzi.FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, SimSun, pack://application:,,,/HanziQuest;component/Assets/#Noto Sans CJK SC");
            hanzi.TextWrapping = TextWrapping.NoWrap;
            Add(Gap(Center(new Viewbox { Child = hanzi, Height = example ? 56 : 80 }), 0, 10, 0, 4));
            var pinyin = Center(T(P.Pinyin ? py : "Hiện Pinyin", 24, "Accent", true));
            Add(Center(Btn(pinyin, () => pinyin.Text = pinyin.Text == py ? "Hiện Pinyin" : py, x: 10, y: 3)));
            Add(Gap(Center(T(example ? l.Translation : w.Meaning, 21)), 0, 4, 0, 20));
            Add(Voice(zh));
            if (example) Hint(l.Tip);
            else if (l.Id == 2)
            {
                string[] tones = ["Thanh 1   ─   Giữ giọng cao và đều.", "Thanh 2   ↗   Đi từ giữa lên cao.", "Thanh 3   ↘ ↗   Hạ thấp rồi nâng lên khi đọc riêng.", "Thanh 4   ↘   Hạ giọng dứt khoát từ cao xuống thấp."];
                Hint(tones[step.Index]);
            }
            else Hint(l.Id == 1 ? new[] { "n + ǐ → nǐ. Hạ thấp giọng rồi nhấc lên khi đọc riêng.", "h + ǎo → hǎo. Đặt dấu thanh trên a của vần ao.", "Hai thanh 3 liền nhau, khi nói nghe như ní hǎo.", "wǒ mang thanh 3. Dùng 我 khi nói về bản thân." }[step.Index] : w.Hint ?? l.Intro);
            NextBtn(example ? "Thử sức" : "Tiếp tục");
            Auto(zh);
            return;
        }
        bool order = step.Mode == Mode.Order;
        bool listen = step.Mode is Mode.Listen or Mode.Tone;
        bool concept = step.Mode == Mode.Concept;
        var answer = step.Mode switch
        {
            Mode.Concept => l.Options[0],
            Mode.Order => l.Phrase,
            Mode.Meaning => w.Meaning,
            Mode.Tone => w.Pinyin,
            Mode.Recall => w.Hanzi,
            _ => w.Pinyin + "   ·   " + w.Meaning
        };
        var question = step.Mode switch
        {
            Mode.Concept => l.Question,
            Mode.Order => "Ghép câu theo đúng thứ tự",
            Mode.Meaning => "Chữ này có nghĩa gì?",
            Mode.Tone => "Bạn nghe thấy thanh nào?",
            Mode.Recall => "Chọn chữ Hán phù hợp",
            _ => "Bạn vừa nghe thấy gì?"
        };
        Add(Center(HeadingText(question, 23)));
        if (listen)
        {
            Add(Gap(Center(H(Play(w.Hanzi), Gap(Btn("Nghe chậm", () => sound.Play(w.Hanzi, true), "Soft", "Accent"), 9))), 0, 18));
            if (s.Graded == null) Auto(w.Hanzi);
        }
        else if (!concept) Add(Gap(Center(T(order ? l.Translation : step.Mode == Mode.Recall ? w.Meaning : w.Hanzi, order ? 20 : 29, "Accent", true)), 0, 15));
        var area = V(); Add(Gap(area, 0, 20));
        void Feedback(bool right)
        {
            area.IsEnabled = false;
            string info = concept ? answer + "  •  " + l.Intro : order ? l.Phrase + "  ·  " + l.Reading + "\n" + l.Tip :
                $"{w.Hanzi}   {w.Pinyin}   ·   {w.Meaning}";
            var msg = V(T(right ? "Chính xác!   +5 XP" : "Chưa đúng. Mình sẽ thử lại ở cuối lượt nhé.", 17, right ? "Accent" : "Red", true), Gap(T(info, 16), 0, 7));
            Add(Gap(Box(concept ? msg : Split(msg, Gap(Play(order ? l.Phrase : w.Hanzi), 10)), right ? "Soft" : "Blush", 17, 12, false), 0, 18));
            NextBtn(s.Cursor == s.Steps.Count - 1 ? "Xem kết quả" : "Tiếp tục");
        }
        void Grade(bool right)
        {
            if (s.Graded != null) return;
            vm.Grade(s, right);
            Feedback(right);
            Scroll.ScrollToBottom();
        }
        if (order)
        {
            var pool = Center(new WrapPanel());
            var line = Center(new WrapPanel { MinHeight = 52 });
            var tokens = new List<int>();
            var check = Primary("Kiểm tra", () => Grade(string.Concat(tokens.Select(i => l.Parts[i])) == answer), K.Check);
            var buttons = new Button[l.Parts.Length];
            void Update()
            {
                line.Children.Clear();
                foreach (int i in tokens)
                    line.Children.Add(Gap(Btn(T(l.Parts[i], 20), () => { tokens.Remove(i); buttons[i].Visibility = Visibility.Visible; Update(); }, "Soft"), 4, 2, 4, 2));
                check.IsEnabled = tokens.Count == l.Parts.Length;
            }
            var indices = Enumerable.Range(0, l.Parts.Length).OrderBy(_ => Random.Shared.Next()).ToArray();
            if (indices.SequenceEqual(indices.Order())) Array.Reverse(indices);
            foreach (int i in indices)
            {
                var b = Btn(T(l.Parts[i], 20), () => { tokens.Add(i); buttons[i].Visibility = Visibility.Collapsed; Update(); }, "Paper", line: true);
                buttons[i] = b; pool.Children.Add(Gap(b, 4, 2, 4, 2));
            }
            Update();
            area.Children.Add(Box(line, "Ground", 8, 12, false));
            area.Children.Add(Gap(Center(T("Chọn từng từ để ghép. Chọn lại để gỡ.", 14, "Sub")), 0, 9, 0, 12));
            area.Children.Add(pool);
            area.Children.Add(Gap(Center(check), 0, 16));
        }
        else
        {
            string Format(Word v) => step.Mode switch { Mode.Meaning => v.Meaning, Mode.Tone => v.Pinyin, Mode.Recall => v.Hanzi, _ => v.Pinyin + "   ·   " + v.Meaning };
            var choices = concept ? l.Options : l.Words.Select(Format).Where(x => x != answer).OrderBy(_ => Random.Shared.Next()).Take(3).Append(answer);
            var options = new UniformGrid { Columns = 2 };
            foreach (var choice in choices.OrderBy(_ => Random.Shared.Next()))
            {
                Button b = null!;
                b = Btn(Center(T(choice, 18, "Ink", true)), () =>
                {
                    b.Background = B(choice == answer ? "Soft" : "Blush");
                    b.BorderBrush = B(choice == answer ? "Accent" : "Red");
                    Grade(choice == answer);
                }, "Paper", y: 19, line: true);
                options.Children.Add(Gap(b, 6, 6, 6, 6));
            }
            area.Children.Add(options);
        }
        if (s.Graded is bool previous) Feedback(previous);
    }
    void Summary(Session s)
    {
        Clear("Kết quả");
        var box = V(Center(Art(15, 145)), Gap(Center(HeadingText(s.Errors == 0 ? "Tuyệt vời, đúng ngay từ đầu!" : "Bạn đã sửa hết các lỗi!", 25)), 0, 12, 0, 9),
            Center(T($"{s.Correct} câu đúng    •    {s.Errors} lần cần thử lại    •    +{s.Earned} XP", 17, "Accent", true)));
        if (s.Id > 0 && s.Id < vm.Lessons.Length)
            box.Children.Add(Gap(Center(Primary("Bài tiếp theo", () => Start(vm.Lessons[s.Id]))), 0, 25));
        box.Children.Add(Gap(Center(Btn("Quay lại", () => Go(tab), "Soft", "Accent")), 0, 14));
        Page.Children.Add(Box(box, pad: 32));
    }
}





