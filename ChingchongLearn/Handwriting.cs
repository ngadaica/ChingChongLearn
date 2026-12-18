using System.IO;
using System.Text.Json;
using System.Windows.Shapes;
using System.Windows.Threading;
using ShapePath = System.Windows.Shapes.Path;

namespace ChingchongLearn;

public partial class MainWindow
{
    record Glyph(string[] strokes, int[][][] medians);
    static Point GridPoint(int[] p) => new(p[0] * .32, (900 - p[1]) * .32);
    static bool TraceMatches(PointCollection trace, int[][] median)
    {
        if (trace.Count < 2) return false;
        var template = median.Select(GridPoint).ToArray();
        static double Length(IList<Point> points) => points.Skip(1).Select((p, i) => (p - points[i]).Length).Sum();
        static Point At(IList<Point> points, double dist)
        {
            for (int j = 1; j < points.Count; j++)
            {
                var delta = points[j] - points[j - 1];
                if (delta.Length > 0 && dist <= delta.Length) return points[j - 1] + delta * (dist / delta.Length);
                dist -= delta.Length;
            }
            return points[^1];
        }
        double target = Length(template), actual = Length(trace);
        if (actual < .40 * target || actual > target * 2.1 + 8) return false;
        if (Vector.Multiply(trace[^1] - trace[0], template[^1] - template[0]) < 0) return false;
        return Enumerable.Range(0, 11).All(i => (At(trace, actual * i / 10) - At(template, target * i / 10)).Length < 38);
    }
    void Writing(string character = "人")
    {
        Clear("Luyện viết");
        Page.MaxWidth = 850;
        var glyph = JsonSerializer.Deserialize<Glyph>(File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "Strokes", character + ".json")))!;
        var steps = vm.All.Where(s => vm.Word(s).Hanzi.Contains(character)).ToArray();
        var word = vm.Word(steps.FirstOrDefault(s => vm.Word(s).Hanzi == character) ?? steps.First());
        var surface = new Canvas { Background = B("Paper"), Width = 327.68, Height = 327.68, ClipToBounds = true, Cursor = Cursors.Pen };
        var label = HeadingText("", 20);
        var note = T("", 16, "Sub");
        note.LineHeight = 25;
        int stroke = 0;
        Polyline? pen = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(780) };
        leavePage = timer.Stop;
        void Draw()
        {
            surface.Children.Clear();
            foreach (var (x, y, a, b) in new[] { (0, 0, 328, 328), (328, 0, 0, 328), (164, 0, 164, 328), (0, 164, 328, 164) })
                surface.Children.Add(new Line { X1 = x, Y1 = y, X2 = a, Y2 = b, Stroke = B("Line"), StrokeDashArray = new() { 5, 5 } });
            for (int i = 0; i < glyph.strokes.Length; i++)
            {
                var geo = Geometry.Parse(glyph.strokes[i]).Clone();
                geo.Transform = new MatrixTransform(.32, 0, 0, -.32, 0, 288);
                surface.Children.Add(new ShapePath { Data = geo, Fill = B(i < stroke ? "Ink" : i == stroke ? "78D8B9" : "Line") });
            }
            if (stroke < glyph.strokes.Length)
            {
                var dot = GridPoint(glyph.medians[stroke][0]);
                var start = new Ellipse { Width = 11, Height = 11, Fill = B("DD4930") };
                Canvas.SetLeft(start, dot.X - 5.5); Canvas.SetTop(start, dot.Y - 5.5);
                surface.Children.Add(start);
                label.Text = $"Nét {stroke + 1} / {glyph.strokes.Length}";
                note.Text = "Đặt bút tại chấm đỏ rồi tô theo nét xanh. Nhấc bút sau mỗi nét.";
            }
            else label.Text = "Đã đủ " + stroke + " nét";
        }
        void Reset() { timer.Stop(); stroke = 0; pen = null; Draw(); }
        timer.Tick += (_, _) =>
        {
            stroke++;
            Draw();
            if (stroke == glyph.strokes.Length) { timer.Stop(); note.Text = "Đã xem hết mẫu. Chọn Viết lại để tự thử nhé."; }
        };
        surface.MouseLeftButtonDown += (_, e) =>
        {
            if (timer.IsEnabled || stroke == glyph.strokes.Length) return;
            surface.CaptureMouse();
            pen = new() { Stroke = B("008569"), StrokeThickness = 9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            pen.Points.Add(e.GetPosition(surface));
            surface.Children.Add(pen);
        };
        surface.MouseMove += (_, e) => { if (pen != null) pen.Points.Add(e.GetPosition(surface)); };
        surface.MouseLeftButtonUp += (_, e) =>
        {
            if (pen == null) return;
            pen.Points.Add(e.GetPosition(surface));
            bool right = TraceMatches(pen.Points, glyph.medians[stroke]);
            pen = null;
            surface.ReleaseMouseCapture();
            if (right) stroke++;
            Draw();
            if (!right) note.Text = "Thử lại từ chấm đỏ, chú ý hướng và độ dài của nét.";
            else if (stroke == glyph.strokes.Length)
            {
                int xp = P.Written.Add(character) ? 10 : 2;
                vm.Reward(xp).Writes++;
                vm.Save();
                note.Text = $"Đẹp lắm! Bạn đã viết xong chữ {character}.   +{xp} XP";
            }
        };
        Draw();
        var guide = V(H(HeadingText(word.Hanzi, 26), Gap(T(word.Pinyin, 19, "Accent", true), 12, 0, 12), Play(word.Hanzi)),
            T(word.Meaning, 16, "Sub"), Gap(label, 0, 24, 0, 8), note,
            Gap(H(Btn("Xem mẫu", () => { Reset(); timer.Start(); }, "Soft", "Accent"), Gap(Btn("Viết lại", Reset, "Ground"), 10)), 0, 24));
        guide.VerticalAlignment = VerticalAlignment.Center;
        Page.Children.Add(Box(Split(Gap(Box(surface, "Paper", 0, 0), 0, 0, 28), guide, true)));
        Page.Children.Add(Gap(HeadingText("Chọn chữ để luyện", 19), 0, 22, 0, 12));
        var list = new WrapPanel();
        foreach (var c in ("一二三八十人木林森你好我" + string.Concat(vm.All.Select(s => vm.Word(s).Hanzi))).Distinct())
        {
            string key = c.ToString();
            list.Children.Add(Gap(Btn(T(key, 20, P.Written.Contains(key) ? "Accent" : "Ink"), () => Writing(key), key == character ? "Soft" : "Paper", line: true), 0, 0, 7, 8));
        }
        Page.Children.Add(list);
    }
}


