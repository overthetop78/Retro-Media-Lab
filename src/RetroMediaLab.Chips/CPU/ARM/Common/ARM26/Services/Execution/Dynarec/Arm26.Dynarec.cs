using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26 : IDisposable
{
    private struct NativeEntry
    {
        internal uint Instruction;
        internal int Hits;
        internal nint Address;
    }

    private NativeEntry[]? _nativeEntries;
    private Arm26NativeCompiler.Lease? _nativeLease;
    private bool _nativeDisposed;

    // Ce mode est optionnel. Le contexte sérialisé reste celui du matériel invité.
    public bool UseDynarec
    {
        get => _nativeEntries is not null;
        set
        {
            if (value)
            {
                ObjectDisposedException.ThrowIf(_nativeDisposed, this);
                _nativeEntries ??= new NativeEntry[D.CacheEntries];
            }
            else
            {
                _nativeEntries = null;
                _blocks = null;
                _blockCompilationUnavailable = false;
                var lease = _nativeLease;
                _nativeLease = null;
                lease?.Dispose();
            }
        }
    }

    /// <summary>Releases native fragments; must not run concurrently with Step.</summary>
    public void Dispose()
    {
        try { UseDynarec = false; }
        finally { _nativeDisposed = true; }
    }

    public long NativeInstructions { get; private set; }

    private unsafe bool TryExecuteNative(uint instruction)
    {
        var key = instruction & ~C.ConditionMask;
        var index = (int)(unchecked(key * D.HashMultiplier) >> (C.WordBits - D.CacheBits));
        ref var entry = ref _nativeEntries![index];
        if (entry.Hits == 0 || entry.Instruction != key)
        {
            entry = new NativeEntry { Instruction = key, Hits = 1 };
            return false;
        }
        if (entry.Hits < D.CompileThreshold)
        {
            if (++entry.Hits < D.CompileThreshold) return false;
            entry.Address = Arm26NativeCompiler.GetOrCompile(key,
                _nativeLease ??= new Arm26NativeCompiler.Lease());
        }
        if (entry.Address == 0) return false;
        fixed (uint* registers = _registers)
            ((delegate* unmanaged[Cdecl, SuppressGCTransition]<uint*, void>)entry.Address)(registers);
        // Le pointeur natif n'est pas une racine GC : conserver la session jusqu'au retour.
        GC.KeepAlive(_nativeLease);
        NativeInstructions++;
        return true;
    }
}
