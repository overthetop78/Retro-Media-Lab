using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private static PortableFrontend? _portable;
    private static bool _useDynarec = true;
    private static volatile bool _executing;
    private static volatile bool _termRequested;
    private static int _executionThread;

    internal static bool UseDynarec
    {
        get => _useDynarec;
        set
        {
            if (_executing) throw new InvalidOperationException(PortableStateError);
            if (value && !Native.Platform.IsSupported)
                throw new PlatformNotSupportedException(PortableStateError);
            if (value && !_useDynarec) State.Dirty = true;
            _useDynarec = value;
            if (!value) ClosePortableFrontend();
        }
    }

    private static void ClosePortableFrontend()
    {
        PortableFrontend? frontend = Interlocked.Exchange(ref _portable, null);
        frontend?.Dispose();
    }
    private static void RecInit() => _termRequested = false;
    private static void RecTerm()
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
    private static void InvalidateProgram() => _portable?.Invalidate();
    private static void RunDynarecStep()
    {
        _portable ??= new PortableFrontend();
        _portable.Execute();
    }
}
