using System.IO.Pipes;

namespace KeyTranslate.App;

internal sealed class SingleInstance : IDisposable
{
    private const string BaseName = "KeyTranslate.SingleInstance.v2";
    private static readonly string PipeName = $"{BaseName}.{Environment.UserName}";

    private readonly Mutex mutex;
    private readonly CancellationTokenSource stop = new();

    public static SingleInstance? Current { get; private set; }

    public event Action? ActivationRequested;

    private SingleInstance(Mutex mutex)
    {
        this.mutex = mutex;
        _ = ListenAsync(stop.Token);
    }

    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, $@"Local\{BaseName}", out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }
        return Current = new SingleInstance(mutex);
    }

    public static void SignalExistingInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(TimeSpan.FromSeconds(2));
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
        }
    }

    private async Task ListenAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(token);
                ActivationRequested?.Invoke();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException)
            {
                await Task.Delay(500, CancellationToken.None);
            }
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        stop.Dispose();
        try { mutex.ReleaseMutex(); } catch (ApplicationException) { }
        mutex.Dispose();
        Current = null;
    }
}
