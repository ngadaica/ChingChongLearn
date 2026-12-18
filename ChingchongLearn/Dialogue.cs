using System.IO;
using System.Text.Json;

namespace ChingchongLearn;

public partial class MainWindow
{
    record DialogueTurn(string Scene, string Line, string Reading, string Translation, string Goal, string[] Options, string Note);
    readonly DialogueTurn[] chat = JsonSerializer.Deserialize<DialogueTurn[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "dialogue.json")))!;

    void Conversation(int index = 0, int errors = 0)
    {
        Clear("Một ngày cùng Gấu Trúc");
        Page.MaxWidth = 780;
        var d = chat[index];
        Page.Children.Add(Split(H(Tool(K.ArrowLeft, "Trở lại trò chơi", () => Go(3)), Gap(HeadingText(d.Scene, 20), 12)), T($"{index + 1} / {chat.Length}", 17, "Accent", true)));
        Page.Children.Add(Gap(Bar((double)index / chat.Length), 0, 13, 0, 22));
        var translate = T(d.Translation, 16, "Sub");
        translate.Visibility = Visibility.Collapsed;
        var bubble = V(Split(HeadingText(d.Line, 26), Play(d.Line)), T(d.Reading, 17, "Accent"), Gap(translate, 0, 8));
        var help = Btn("Dịch", () => translate.Visibility = translate.IsVisible ? Visibility.Collapsed : Visibility.Visible, "Ground", "Sub");
        Page.Children.Add(Split(Gap(Art(0, 83), 0, 0, 20), Box(Split(bubble, Gap(help, 9)), "Paper"), true));
        Page.Children.Add(Gap(HeadingText(d.Goal, 19), 0, 20, 0, 12));
        var list = V();
        Page.Children.Add(list);
        var guide = T("Chọn một câu để nghe và trả lời.", 15, "Sub");
        Page.Children.Add(Gap(guide, 0, 10, 0, 12));
        if (P.Autoplay) sound.Play(d.Line, P.Slow);
        foreach (var answer in d.Options.OrderBy(_ => Random.Shared.Next()))
        {
            Button b = null!;
            b = Btn(T(answer, 19, "Ink", true), () =>
            {
                sound.Play(answer, P.Slow);
                guide.Text = d.Note;
                if (answer != d.Options[0])
                {
                    errors++;
                    b.Background = B("Blush"); b.IsEnabled = false;
                    guide.Foreground = B("Red");
                    return;
                }
                b.Background = B("Soft");
                list.IsEnabled = false;
                guide.Foreground = B("Accent");
                guide.Text = "Đúng rồi!   +5 XP     " + d.Note;
                vm.Reward(5).Answers++;
                vm.Save();
                bool last = index == chat.Length - 1;
                Page.Children.Add(Center(Primary(last ? "Xem kết quả" : "Tiếp tục", () =>
                {
                    if (!last) Conversation(index + 1, errors);
                    else
                    {
                        var game = new Session { Id = -5, Correct = chat.Length, Errors = errors, Earned = 5 * chat.Length };
                        vm.Finish(game);
                        Summary(game);
                    }
                })));
                Scroll.ScrollToBottom();
            }, "Paper", line: true);
            list.Children.Add(Gap(b, 0, 0, 0, 9));
        }
    }
}
