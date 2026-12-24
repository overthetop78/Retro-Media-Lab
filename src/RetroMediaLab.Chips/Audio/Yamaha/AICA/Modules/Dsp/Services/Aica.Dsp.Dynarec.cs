using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    internal void BeginBatch()
    {
        if (_batchActive || _executing)
            throw new InvalidOperationException();
        _batchActive = true;
    }

    internal void EndBatch()
    {
        try { _portable?.EndBatch(); }
        finally { _batchActive = false; }
    }

    internal bool UseDynarec
    {
        get => _useDynarec;
        set
        {
            if (_executing) throw new InvalidOperationException();
            if (value) _ = Dynarec.HostTarget.Current;
            if (!value) ClosePortableFrontend();
            if (value && !_useDynarec) State.Dirty = true;
            _useDynarec = value;
        }
    }

    private void ClosePortableFrontend()
    {
        PortableFrontend? frontend = _portable;
        if (frontend is null) return;
        frontend.EnsureIdle();
        try { frontend.Dispose(); }
        finally { _portable = null; }
    }

    internal void ReleaseExecutionResources()
    {
        if (_executing) throw new InvalidOperationException();
        ClosePortableFrontend();
    }
    private void RequestExecutionTermination()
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
