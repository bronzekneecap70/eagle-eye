using System.IO;
using System.IO.Pipes;
using System.Text;

namespace EagleEye.App.Services;

/// <summary>
/// One Eagle Eye per user. A second start (for example from the right-click menu) hands its file to the
/// running copy through a local pipe and closes. The pipe is local to this PC and this user.
/// </summary>
public static class SingleInstance
{
    private static readonly string Name = "EagleEye-" + Convert.ToHexString(
        System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Environment.UserName)))[..12];
    private static Mutex? _mutex;

    /// <summary>True when this is the first copy. Otherwise the path (or an empty "show yourself") goes to the first copy.</summary>
    public static bool Claim(string? path)
    {
        _mutex = new Mutex(true, @"Local\" + Name, out var first);
        if (first) return true;
        if (Environment.GetCommandLineArgs().Contains(Updater.UpdatedArgument))
        {
            // Just updated: the old copy is closing. Wait for it to let go.
            try
            {
                if (_mutex.WaitOne(TimeSpan.FromSeconds(8))) return true;
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }
        try
        {
            // The first copy listens only after its window loads, so give it time (right-click on many files).
            using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out);
            pipe.Connect(15000);
            var bytes = Encoding.UTF8.GetBytes(path ?? "");
            pipe.Write(bytes);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException)
        {
            Log.Warn("app", $"Could not reach the running copy: {ex.GetType().Name}");
        }
        return false;
    }

    /// <summary>Lets a new copy take over (before an update starts it).</summary>
    public static void Release()
    {
        try { _mutex?.ReleaseMutex(); }
        catch (ApplicationException) { }
        _mutex?.Dispose();
        _mutex = null;
    }

    /// <summary>Waits for paths from later starts and passes each one (or "" for "show yourself") to <paramref name="received"/>.</summary>
    public static void Listen(Action<string> received)
    {
        var thread = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var pipe = new NamedPipeServerStream(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
                    pipe.WaitForConnection();
                    using var reader = new StreamReader(pipe, Encoding.UTF8);
                    received(reader.ReadToEnd());
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Log.Warn("app", $"Pipe error: {ex.GetType().Name}");
                    Thread.Sleep(500);
                }
            }
        }) { IsBackground = true, Name = "Second start listener" };
        thread.Start();
    }
}
