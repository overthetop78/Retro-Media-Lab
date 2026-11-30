using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Compilation.X64;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4BlockEndType;
using static Sh4ShilOperation;
using static X64Register;
using static X64Width;

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4X64BlockCompiler
{
    internal void PreloadRegister(Sh4Register register, X64Register host)
    {
        Emitter.Load(R15, (int)Sh4Shil.GetRegisterOffset(register), host, Dword);
    }

    internal void WriteBackRegister(Sh4Register register, X64Register host)
    {
        Emitter.Store(host, R15, (int)Sh4Shil.GetRegisterOffset(register), Dword);
    }

    internal void PreloadFloat(Sh4Register register, int host)
    {
        LoadFloat(host, R15, (int)Sh4Shil.GetRegisterOffset(register));
    }

    internal void WriteBackFloat(Sh4Register register, int host)
    {
        StoreFloat(host, R15, (int)Sh4Shil.GetRegisterOffset(register));
    }

    private void SaveXmmRegisters()
    {
        if (OperatingSystem.IsWindows() || _currentOperation == -1)
            return;
        fixed (float* save = Sh4X64Recompiler.XmmSave)
        {
            if (_allocator.IsMapped(8, _currentOperation)) Emitter.StoreXmmDwordRipRelative(8, ExecutableStart, (nuint)(save + 0));
            if (_allocator.IsMapped(9, _currentOperation)) Emitter.StoreXmmDwordRipRelative(9, ExecutableStart, (nuint)(save + 1));
            if (_allocator.IsMapped(10, _currentOperation)) Emitter.StoreXmmDwordRipRelative(10, ExecutableStart, (nuint)(save + 2));
            if (_allocator.IsMapped(11, _currentOperation)) Emitter.StoreXmmDwordRipRelative(11, ExecutableStart, (nuint)(save + 3));
        }
    }

    private void RestoreXmmRegisters()
    {
        if (OperatingSystem.IsWindows() || _currentOperation == -1)
            return;
        fixed (float* save = Sh4X64Recompiler.XmmSave)
        {
            if (_allocator.IsMapped(8, _currentOperation)) Emitter.LoadXmmDwordRipRelative(8, ExecutableStart, (nuint)(save + 0));
            if (_allocator.IsMapped(9, _currentOperation)) Emitter.LoadXmmDwordRipRelative(9, ExecutableStart, (nuint)(save + 1));
            if (_allocator.IsMapped(10, _currentOperation)) Emitter.LoadXmmDwordRipRelative(10, ExecutableStart, (nuint)(save + 2));
            if (_allocator.IsMapped(11, _currentOperation)) Emitter.LoadXmmDwordRipRelative(11, ExecutableStart, (nuint)(save + 3));
        }
    }

    private void GenerateCall(nuint function, bool skipFloats = false)
    {
        if (!skipFloats)
            SaveXmmRegisters();
        Call(function);
        if (!skipFloats)
            RestoreXmmRegisters();
    }
}
#endif
