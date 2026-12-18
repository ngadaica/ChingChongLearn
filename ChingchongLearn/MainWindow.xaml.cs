global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Controls.Primitives;
global using System.Windows.Media;
global using System.Windows.Media.Animation;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using K = MahApps.Metro.IconPacks.PackIconLucideKind;
using MahApps.Metro.IconPacks;
using System.Windows.Automation;
using System.Windows.Data;
using System.IO;

namespace ChingchongLearn;

public partial class MainWindow : Window
{
    readonly ProfileStore store;
    readonly StudyViewModel vm;
    Profile P => vm.P;
    readonly SoundService sound = new();
    readonly BitmapImage atlas = new(new Uri("pack://application:,,,/HanziQuest;component/Assets/Stickers.png"));
    readonly BitmapImage panorama = new(new Uri("pack://application:,,,/HanziQuest;component/Assets/Journey.png"));
    readonly Dictionary<int, ImageSource> sprites = new();
    int tab;
    bool narrow;
    Action? leavePage;
    readonly (string title, K icon)[] tabs = [
        ("Trang chủ", K.House), ("Lộ trình", K.Map), ("Ôn tập", K.Layers),
        ("Trò chơi", K.Gamepad2), ("Luyện viết", K.Brush), ("Từ điển", K.BookOpen),
        ("Thành tích", K.Trophy), ("Cài đặt", K.Settings)];
    public MainWindow() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HanziQuest")) { }
    internal MainWindow(string path)
    {
        InitializeComponent();
        store = new(path);
        vm = new(store);
        DataContext = vm;
        Theme();
        Icon = Sprite(0);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        LayoutFor(Width);
        SizeChanged += (_, e) => LayoutFor(e.NewSize.Width);
        Closed += (_, _) => { leavePage?.Invoke(); sound.Dispose(); store.Dispose(); };
        Go(0);
    }
    void LayoutFor(double width)
    {
        narrow = width < 1180;
        Rail.Width = new(narrow ? 207 : 223);
        Workspace.Margin = new(narrow ? 17 : 32, 0, narrow ? 14 : 28, 0);
    }
    static SolidColorBrush Hex(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + color));
        brush.Freeze();
        return brush;
    }
    void Theme()
    {
        foreach (var (name, light, dark) in new[] {
            ("Ground","F5F8F7","101E22"),("Paper","FFFFFF","192D31"),("Ink","193339","EDF9F8"),
            ("Sub","586F77","B2C8CE"),("Line","DFE9E6","314A50"),("Accent","007D66","60E1BA"),
            ("Soft","DCF6EE","194A42"),("Red","B53E37","FF9991"),("Blush","FFF0EC","4B2A2C") })
            Resources[name] = Hex(P.Dark ? dark : light);
    }
    Brush B(string color) => Resources[color] as Brush ?? Hex(color);
    ImageSource Sprite(int i)
    {
        if (sprites.TryGetValue(i, out var value)) return value;
        var w = atlas.PixelWidth / 4;
        var h = atlas.PixelHeight / 4;
        var rect = new Int32Rect(i % 4 * w, i / 4 * h, w, h);
        if (i == 8) rect.Height += 5;
        if (i >= 12) { rect.Y += 5; rect.Height -= 5; }
        var crop = new CroppedBitmap(atlas, rect);
        crop.Freeze();
        return sprites[i] = crop;
    }
    Image Art(int i, double size)
    {
        var img = new Image { Source = Sprite(i), Width = size, Height = size, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        return img;
    }
    PackIconLucide I(K kind, double size = 19, string? color = null)
    {
        var icon = new PackIconLucide { Kind = kind, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        if (color != null) icon.Foreground = B(color);
        return icon;
    }
    TextBlock T(string text, double size = 15, string color = "Ink", bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = B(color),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.Wrap
    };
    TextBlock HeadingText(string text, double size = 21, string color = "Ink")
    {
        var t = T(text, size, color); t.FontWeight = FontWeights.Bold; return t;
    }
    static E Gap<E>(E e, double left = 0, double top = 0, double right = 0, double bottom = 0) where E : FrameworkElement
    { e.Margin = new(left, top, right, bottom); return e; }
    static E Center<E>(E e) where E : FrameworkElement
    { e.HorizontalAlignment = HorizontalAlignment.Center; if (e is TextBlock t) t.TextAlignment = TextAlignment.Center; return e; }
    static StackPanel V(params UIElement[] items)
    {
        var p = new StackPanel(); foreach (var i in items) p.Children.Add(i); return p;
    }
    static StackPanel H(params UIElement[] items)
    {
        var p = V(items); p.Orientation = Orientation.Horizontal; p.VerticalAlignment = VerticalAlignment.Center; return p;
    }
    static Grid Split(UIElement a, UIElement b, bool fixLeft = false)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new() { Width = fixLeft ? GridLength.Auto : new(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new() { Width = fixLeft ? new(1, GridUnitType.Star) : GridLength.Auto });
        Grid.SetColumn(b, 1);
        g.Children.Add(a); g.Children.Add(b);
        return g;
    }
    Border Box(UIElement child, string color = "Paper", double pad = 20, double radius = 18, bool line = true) => new()
    {
        Child = child,
        Background = B(color),
        Padding = new(pad),
        CornerRadius = new(radius),
        BorderBrush = B("Line"),
        BorderThickness = new(line ? 1 : 0)
    };
    Button Btn(object content, Action click, string color = "Transparent", string fg = "Ink", double x = 14, double y = 10, bool line = false)
    {
        var b = new Button
        {
            Content = content,
            Background = color == "Transparent" ? Brushes.Transparent : B(color),
            Foreground = B(fg),
            Padding = new(x, y, x, y),
            BorderThickness = new(line ? 1 : 0)
        };
        b.Click += (_, _) => click();
        return b;
    }
    Button Primary(string text, Action action, K icon = K.ArrowRight)
    {
        var b = Btn(H(T(text, 16, "FFFFFF", true), Gap(I(icon, 18), 12)), action, "008569", "FFFFFF", 21, 12);
        AutomationProperties.SetName(b, text);
        return b;
    }
    Button Tool(K icon, string label, Action click, string bg = "Soft", string color = "Accent")
    {
        var b = Btn(I(icon), click, bg, color, 10, 10);
        b.ToolTip = label;
        AutomationProperties.SetName(b, label);
        return b;
    }
    Border Bar(double value, string color = "13B88A", double height = 8)
    {
        var g = new Grid();
        value = Math.Clamp(value, 0, 1);
        g.ColumnDefinitions.Add(new() { Width = new(value, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new() { Width = new(1 - value, GridUnitType.Star) });
        g.Children.Add(new Border { Background = B(color), CornerRadius = new(10) });
        var track = Box(g, "Line", 0, 10, false);
        track.Height = height;
        return track;
    }
    Button NavButton(int index)
    {
        bool active = tab == index;
        var (label, icon) = tabs[index];
        var b = Btn(H(Gap(I(icon, 21), 0, 0, 14), labelText()), () => Go(index),
            active ? "Soft" : "Transparent", active ? "Accent" : "Sub", 15, 13);
        TextBlock labelText() => T(label, 16, active ? "Accent" : "Sub", true);
        AutomationProperties.SetName(b, label);
        b.HorizontalContentAlignment = HorizontalAlignment.Left;
        return Gap(b, 0, 2, 0, 2);
    }
    void Shell()
    {
        Brand.Children.Clear(); Nav.Children.Clear(); Stats.Children.Clear(); Foot.Children.Clear();
        Brand.Children.Add(Gap(Btn(H(Art(0, 41), Gap(HeadingText("Hanzi", 21, "Accent"), 7), HeadingText("Quest", 21)), () => Go(0), x: 0, y: 5), 0, 1, 0, 24));
        for (int i = 0; i < 7; i++)
        {
            if (i == 4) Nav.Children.Add(Gap(Box(new Grid(), "Line", 0, 0, false), 10, 16, 10, 16));
            Nav.Children.Add(NavButton(i));
        }
        ((Border)Nav.Children[4]).Height = 1;
        Foot.Children.Add(NavButton(7));
        void Stat(int art, string prop, string tip)
        {
            var t = T("", 15, "Ink", true);
            t.SetBinding(TextBlock.TextProperty, new Binding(prop));
            var pill = Btn(H(Art(art, 25), Gap(t, 6)), () => Go(6), "Paper", x: 12, y: 7, line: true);
            pill.ToolTip = tip;
            Stats.Children.Add(Gap(pill, 10));
        }
        Stat(1, "DayLabel", "Chuỗi ngày luyện tập");
        Stat(2, "XpLabel", "Điểm kinh nghiệm");
        Stat(3, "LevelLabel", "Cấp nhân vật • 100 XP mỗi cấp");
    }
    void Clear(string title)
    {
        leavePage?.Invoke(); leavePage = null;
        sound.Stop();
        Heading.Text = title;
        Page.Children.Clear(); Page.MaxWidth = double.PositiveInfinity;
        Scroll.ScrollToTop();
        Page.BeginAnimation(OpacityProperty, new DoubleAnimation(.63, 1, TimeSpan.FromMilliseconds(150)));
    }
    void Go(int index)
    {
        tab = index;
        Clear(tabs[index].title);
        Shell();
        switch (index)
        {
            case 0: Home(); break;
            case 1: Road(); break;
            case 2: Review(); break;
            case 3: Games(); break;
            case 4: Writing(); break;
            case 5: DictionaryPage(); break;
            case 6: ProgressPage(); break;
            case 7: Preferences(); break;
        }
    }
}




