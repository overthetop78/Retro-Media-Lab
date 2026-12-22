using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private bool _batchActive;

    internal void BeginBatch()
    {
        if (_batchActive || _executing)
            throw new InvalidOperationException(PortableStateError);
        _batchActive = true;
    }

    internal void EndBatch()
    {
        try { _portable?.EndBatch(); }
        finally { _batchActive = false; }
    }

    private PortableFrontend? _portable;
    private bool _useDynarec = true;
    private volatile bool _executing;
    private volatile bool _termRequested;
    private int _executionThread;

    internal bool UseDynarec
    {
        get => _useDynarec;
        set
        {
            if (_executing) throw new InvalidOperationException(PortableStateError);
            if (value) _ = Dynarec.HostTarget.Current;
            if (value && !_useDynarec) State.Dirty = true;
            _useDynarec = value;
            if (!value) ClosePortableFrontend();
        }
    }

    private void ClosePortableFrontend()
    {
        PortableFrontend? frontend = Interlocked.Exchange(ref _portable, null);
        if (frontend is null) return;
        try { frontend.EndBatch(); }
        finally { frontend.Dispose(); }
    }

    internal void ReleaseExecutionResources()
    {
        if (_executing) throw new InvalidOperationException(PortableStateError);
        _portable?.Dispose();
        _portable = null;
    }
    private void RecInit() => _termRequested = false;
    private void RecTerm()
    {
        _termRequested = true;
        try { _portable?.RequestStop(); }
        catch (ObjectDisposedException) when (_termRequested) { }
        if (_executing)
        {
            if (Environment.CurrentManagedThreadId == _executionThread) return;
            var wait = new SpinWait();
            while (_executing) wait.SpinOnce();
        }
        ClosePortableFrontend();
    }
    private void InvalidateProgram() => _portable?.Invalidate();
    private void RunDynarecStep()
    {
        PortableFrontend frontend = _portable ??= new PortableFrontend(this);
        if (_batchActive) frontend.PrepareBatch();
        frontend.Execute();
    }
}
