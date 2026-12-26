using System.Runtime.InteropServices;

namespace ColorPicker.App.Services;

internal sealed class SingleInstanceService : IDisposable
{
    private const string DefaultInstanceId = "ColorPicker.App";
    private const int AsfwAny = -1;

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activationEvent;
    private readonly RegisteredWaitHandle _registeredWait;
    private bool _disposed;

    private SingleInstanceService(
        Mutex mutex,
        EventWaitHandle activationEvent,
        RegisteredWaitHandle registeredWait)
    {
        _mutex = mutex;
        _activationEvent = activationEvent;
        _registeredWait = registeredWait;
    }

    internal static SingleInstanceService? TryAcquire(
        Action activationHandler,
        string instanceId = DefaultInstanceId)
    {
        ArgumentNullException.ThrowIfNull(activationHandler);
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);

        var mutex = new Mutex(initiallyOwned: true, $@"Local\{instanceId}.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            try
            {
                mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }

            mutex.Dispose();
            SignalExistingInstance(instanceId);
            return null;
        }

        var activationEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            $@"Local\{instanceId}.Activation");
        var registeredWait = ThreadPool.RegisterWaitForSingleObject(
            activationEvent,
            (_, _) => activationHandler(),
            state: null,
            millisecondsTimeOutInterval: Timeout.Infinite,
            executeOnlyOnce: false);
        return new SingleInstanceService(mutex, activationEvent, registeredWait);
    }

    private static void SignalExistingInstance(string instanceId)
    {
        AllowSetForegroundWindow(AsfwAny);
        try
        {
            using var activationEvent = EventWaitHandle.OpenExisting($@"Local\{instanceId}.Activation");
            activationEvent.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _registeredWait.Unregister(null);
        _activationEvent.Dispose();
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
        }

        _mutex.Dispose();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processId);
}
