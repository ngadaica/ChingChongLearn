using System.IO;
using NAudio.Wave;
using System.Windows.Threading;

namespace ChingchongLearn;

sealed class SoundService : IDisposable
{
    readonly MediaPlayer player = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(6) };
    WaveInEvent? input;
    MemoryStream? sample;
    WaveOutEvent? output;
    Action? onEnd;
    public bool Recording => input != null;
    public bool HasClip => sample?.Length > 0;
    public SoundService()
    {
        timer.Tick += (_, _) => End();
        player.MediaFailed += (_, _) => MessageBox.Show("Không phát được mẫu. Hãy kiểm tra thiết bị âm thanh.", "Hanzi Quest");
    }
    public void Play(string hanzi, bool slow)
    {
        Stop();
        player.Open(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", hanzi + ".mp3")));
        player.SpeedRatio = slow ? .72 : 1;
        player.Play();
    }
    public void Record(Action finished)
    {
        Stop();
        try
        {
            if (WaveInEvent.DeviceCount == 0) throw new InvalidOperationException();
            var bytes = new MemoryStream();
            sample = bytes;
            var mic = new WaveInEvent { WaveFormat = new(16000, 16, 1), BufferMilliseconds = 50 };
            input = mic;
            mic.DataAvailable += (_, e) => { lock (bytes) bytes.Write(e.Buffer, 0, e.BytesRecorded); };
            onEnd = finished;
            mic.StartRecording();
            timer.Start();
        }
        catch
        {
            End();
            MessageBox.Show("Không mở được micro. Kiểm tra kết nối và quyền micro của ứng dụng máy tính trong Windows.", "Hanzi Quest");
        }
    }
    public void End()
    {
        timer.Stop();
        if (input == null) return;
        var mic = input;
        input = null;
        mic.StopRecording();
        mic.Dispose();
        onEnd?.Invoke();
        onEnd = null;
    }
    public void Replay()
    {
        Stop();
        if (sample == null) return;
        try
        {
            byte[] bytes;
            lock (sample) bytes = sample.ToArray();
            output = new();
            output.Init(new RawSourceWaveStream(new MemoryStream(bytes), new WaveFormat(16000, 16, 1)));
            output.Play();
        }
        catch { MessageBox.Show("Không phát được đoạn thu. Hãy kiểm tra loa.", "Hanzi Quest"); }
    }
    public void Stop() { End(); player.Stop(); output?.Dispose(); output = null; }
    public void Dispose() { Stop(); player.Close(); sample?.Dispose(); }
}
