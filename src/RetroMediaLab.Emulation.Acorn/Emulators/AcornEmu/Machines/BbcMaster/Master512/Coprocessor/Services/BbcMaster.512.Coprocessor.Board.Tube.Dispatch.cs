using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;

internal sealed partial class Master512Board
{
    private sealed class TubeRequest(bool read, int register, byte value) : IDisposable
    {
        internal readonly bool Read = read;
        internal readonly int Register = register;
        internal readonly byte Value = value;
        internal readonly ManualResetEventSlim Completed = new(false);
        internal byte Result;
        internal ExceptionDispatchInfo? Failure;
        public void Dispose() => Completed.Dispose();
    }

    private ConcurrentQueue<TubeRequest>? _tubeRequests;
    private AutoResetEvent? _tubeActivity;
    private int _tubeOwnerThread;

    internal void EnableTubeOwnerDispatch()
    {
        if (_tubeActivity is not null) return;
        _tubeOwnerThread = Environment.CurrentManagedThreadId;
        _tubeRequests = new();
        _tubeActivity = new(false);
    }

    internal void DisableTubeOwnerDispatch()
    {
        _tubeActivity?.Dispose();
        _tubeActivity = null;
        _tubeRequests = null;
    }

    internal void SignalTubeActivity() => _tubeActivity?.Set();
    internal void WaitTubeActivity() => _tubeActivity!.WaitOne();

    internal void ProcessTubeRequests()
    {
        if (_tubeRequests is null) return;
        if (Environment.CurrentManagedThreadId != _tubeOwnerThread)
            throw new InvalidOperationException();
        while (_tubeRequests.TryDequeue(out var request))
        {
            try
            {
                if (request.Read) request.Result = _tube.ParasiteRead(request.Register);
                else _tube.ParasiteWrite(request.Register, request.Value);
            }
            catch (Exception error) { request.Failure = ExceptionDispatchInfo.Capture(error); }
            finally { request.Completed.Set(); }
        }
    }

    private byte ReadTube(int register)
    {
        if (_tubeActivity is null || Environment.CurrentManagedThreadId == _tubeOwnerThread)
            return _tube.ParasiteRead(register);
        using var request = new TubeRequest(true, register, 0);
        _tubeRequests!.Enqueue(request);
        _tubeActivity.Set();
        request.Completed.Wait();
        request.Failure?.Throw();
        ApplyPendingSignals();
        return request.Result;
    }

    private void WriteTube(int register, byte value)
    {
        if (_tubeActivity is null || Environment.CurrentManagedThreadId == _tubeOwnerThread)
        {
            _tube.ParasiteWrite(register, value);
            return;
        }
        using var request = new TubeRequest(false, register, value);
        _tubeRequests!.Enqueue(request);
        _tubeActivity.Set();
        request.Completed.Wait();
        request.Failure?.Throw();
        ApplyPendingSignals();
    }
}
