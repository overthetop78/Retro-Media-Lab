using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4BlockEndType;
using static Sh4ShilOperation;
using static X64.Register;
using static X64.Width;

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4X64BlockCompiler
{
#if !SH4_STRICT_MODE
    private void EmitRecentInstructionTranslation(int lookupFpcb)
    {
        Emitter.Test(Rdx, Rdx, Dword);
        int differentRegion = Emitter.ReserveShortJump(X64.Condition.NotZero);
        Address(R10, Context.Mmu.RecentTranslationPointer);
        Emitter.Load(R10, 0, R11, Qword);
        Emitter.Test(R11, R11, Qword);
        int noRecentEntry = Emitter.ReserveShortJump(X64.Condition.Zero);

        Emitter.Move(Rax, R8, Dword);
        Emitter.BinaryLoad(X64.Arithmetic.And, R10, Sh4Mmu.RecentMaskOffset, R8, Dword);
        Emitter.BinaryLoad(X64.Arithmetic.Compare, R10, Sh4Mmu.RecentAddressOffset, R8, Dword);
        int differentPage = Emitter.ReserveShortJump(X64.Condition.NotZero);
        Emitter.Load(R11, sizeof(uint), Rdx, Dword);
        Emitter.TestImmediate(0x100, Rdx, Dword);
        int invalidEntry = Emitter.ReserveShortJump(X64.Condition.Zero);
        Emitter.TestImmediate(0x40, Rdx, Dword);
        int supervisorPage = Emitter.ReserveShortJump(X64.Condition.Zero);
        Emitter.TestImmediate(2, Rdx, Dword);
        int shared = Emitter.ReserveShortJump(X64.Condition.NotZero);
        Address(R9, Context.Mmu.PageTableEntryHighPointer);
        Emitter.Load(R9, 0, R9, Byte);
        Emitter.BinaryLoad(X64.Arithmetic.Compare, R11, 0, R9, Byte);
        int differentAsid = Emitter.ReserveShortJump(X64.Condition.NotZero);

        Emitter.PatchShortJump(shared, Emitter.Position);
        Emitter.BinaryImmediate(X64.Arithmetic.And, 0x1ffffc00, Rdx, Dword);
        Emitter.Binary(X64.Arithmetic.Xor, R8, Rax, Dword);
        Emitter.Binary(X64.Arithmetic.Or, Rdx, Rax, Dword);
        Jump(ExecutableStart + (uint)lookupFpcb);

        Emitter.PatchShortJump(differentRegion, Emitter.Position);
        Emitter.PatchShortJump(noRecentEntry, Emitter.Position);
        Emitter.PatchShortJump(differentPage, Emitter.Position);
        Emitter.PatchShortJump(differentAsid, Emitter.Position);
        Emitter.PatchShortJump(invalidEntry, Emitter.Position);
        Emitter.PatchShortJump(supervisorPage, Emitter.Position);
    }
#endif

    internal void GenerateMainLoop()
    {
        const int firstNonvolatileXmm = 6;
        const int lastNonvolatileXmm = 15;
        const int xmmBytes = 16;
        const int windowsShadowSpace = 32;
        bool windows = OperatingSystem.IsWindows();
        int mainStackSize = StackAlignment + (windows ? (lastNonvolatileXmm - firstNonvolatileXmm + 1) * xmmBytes : 0);
        Sh4UnwindInfo unwind = Sh4X64Recompiler.Unwinder;
        unwind.Start(WritableCode);
        Push(Rbx);
        Push(Rbp);
        if (OperatingSystem.IsWindows())
        {
            Push(Rdi);
            Push(Rsi);
        }
        Push(R12);
        Push(R13);
        Push(R14);
        Push(R15);
        Emitter.AllocateStack(mainStackSize);
        unwind.AllocateStack((uint)Emitter.Position, mainStackSize);
        if (windows)
            for (int register = firstNonvolatileXmm; register <= lastNonvolatileXmm; register++)
            {
                int offset = windowsShadowSpace + (register - firstNonvolatileXmm) * xmmBytes;
                Emitter.StoreAlignedPackedSingle(register, Rsp, offset, xmmBytes * 8);
                unwind.SaveExtendedRegister((uint)Emitter.Position, register, offset);
            }
        unwind.EndProlog((uint)Emitter.Position);
        Address(R15, Context.NativeAddress);
        fixed (ulong* stack = &Sh4X64Recompiler.JumpStack)
            Emitter.StoreRipRelative(Rsp, ExecutableStart, (nuint)stack, Qword);

        int runLoop = Emitter.Position;
        Emitter.Load(R15, (int)Sh4ContextLayout.CpuRunning, Rdx, Dword);
        Emitter.Test(Rdx, Rdx, Dword);
        int endRunLoop = Emitter.ReserveJump(X64.Condition.Zero);

        int sliceLoop = Emitter.Position;
        Address(Rdx, Context.Mmu.EnabledAddress);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, 0, Rdx, 0, Byte);
        int translate = Emitter.ReserveJump(X64.Condition.NotZero);

        Emitter.Load(R15, (int)Sh4ContextLayout.Pc, Rax, Dword);
#if !SH4_STRICT_MODE
        int lookupFpcb = Emitter.Position;
#endif
        Emitter.Shift(X64.Shift.Right, 1, Rax, Dword);
        Emitter.BinaryImmediate(X64.Arithmetic.And, Sh4ContextLayout.FpcbMask, Rax, Dword);
        Address(Rdx, Context.RecompilerControlBlock);
        Emitter.LoadIndexed(Rdx, Rax, 3, 0, Rax, Qword);

        int dispatch = Emitter.Position;
        Emitter.CallRegister(Rax);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, 0, R15, (int)Sh4ContextLayout.CycleCounter, Dword);
        Emitter.JumpRelativeAddress(ExecutableStart, ExecutableStart + (uint)sliceLoop, X64.Condition.Greater);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Add, Sh4Scheduler.TimeSlice, R15, (int)Sh4ContextLayout.CycleCounter, Dword);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, Sh4Scheduler.TimeSlice, R15, (int)Sh4ContextLayout.SchedulerNext, Dword);
        int schedulerDue = Emitter.ReserveJump(X64.Condition.Less);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, 0, R15, (int)Sh4ContextLayout.InterruptPending, Dword);
        int interruptPending = Emitter.ReserveJump(X64.Condition.NotZero);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Subtract, Sh4Scheduler.TimeSlice, R15, (int)Sh4ContextLayout.SchedulerNext, Dword);
        Jump(ExecutableStart + (uint)runLoop);

        Emitter.PatchJump(schedulerDue, Emitter.Position);
        Emitter.PatchJump(interruptPending, Emitter.Position);
        Call(Sh4RecompilerDriver.UpdateSystemInterruptsEntry);
        Jump(ExecutableStart + (uint)runLoop);

        Emitter.PatchJump(translate, Emitter.Position);
#if !SH4_STRICT_MODE
        Emitter.Load(R15, (int)Sh4ContextLayout.Pc, Rax, Dword);
        Emitter.Move(Rax, Rdx, Dword);
        Emitter.BinaryImmediate(X64.Arithmetic.And, unchecked((int)0xe0000001u), Rdx, Dword);
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, unchecked((int)0x80000000u), Rdx, Dword);
        int translatedRegion = Emitter.ReserveShortJump(X64.Condition.NotZero);
        Emitter.Load(R15, (int)Sh4ContextLayout.SrStatus, R9, Dword);
        Emitter.TestImmediate(0x40000000, R9, Dword);
        Emitter.JumpRelativeAddress(ExecutableStart, ExecutableStart + (uint)lookupFpcb, X64.Condition.NotZero);
        Emitter.PatchShortJump(translatedRegion, Emitter.Position);
        EmitRecentInstructionTranslation(lookupFpcb);
        Emitter.Move(Rax, CallRegisters[0], Dword);
#else
        Emitter.Load(R15, (int)Sh4ContextLayout.Pc, CallRegisters[0], Dword);
#endif
        Call(Sh4BlockManager.GetCodeByVirtualAddressEntry);
        Jump(ExecutableStart + (uint)dispatch);

        Emitter.PatchJump(endRunLoop, Emitter.Position);
        if (windows)
            for (int register = firstNonvolatileXmm; register <= lastNonvolatileXmm; register++)
                Emitter.LoadAlignedPackedSingle(register, Rsp, windowsShadowSpace + (register - firstNonvolatileXmm) * xmmBytes, xmmBytes * 8);
        Emitter.ReleaseStack(mainStackSize);
        Emitter.Pop(R15);
        Emitter.Pop(R14);
        Emitter.Pop(R13);
        Emitter.Pop(R12);
        if (OperatingSystem.IsWindows())
        {
            Emitter.Pop(Rsi);
            Emitter.Pop(Rdi);
        }
        Emitter.Pop(Rbp);
        Emitter.Pop(Rbx);
        Emitter.Return();
        nuint unwindSize = unwind.End((uint)Emitter.Position);
        Emitter.Append(new ReadOnlySpan<byte>((void*)(WritableCode + (uint)Emitter.Position), (int)unwindSize));

        unwind.Start(WritableCode + (uint)Emitter.Position);
        int startOffset = Emitter.Position;
        unwind.AllocateStack(0, StackAlignment);
        unwind.EndProlog(0);
        int handleException = Emitter.Position;
        fixed (ulong* stack = &Sh4X64Recompiler.JumpStack)
            Emitter.LoadRipRelative(ExecutableStart, (nuint)stack, Rsp, Qword);
        Address(R15, Context.NativeAddress);
        Jump(ExecutableStart + (uint)runLoop);
        GenerateMemoryHandlers();
        nuint exceptionEntry = ExecutableStart + (uint)handleException;

        unwindSize = unwind.End(CodeBuffer.FreeSpace - 128 - (uint)startOffset);
        Sh4HostRuntime.Verify(unwindSize <= 128, "unwindSize <= 128");
        Ready();
        Sh4X64Recompiler.MainLoopEntry = (delegate* unmanaged<void>)ExecutableStart;
        Sh4X64Recompiler.HandleExceptionEntry = (delegate* unmanaged<void>)exceptionEntry;
        CodeBuffer.Advance((uint)Emitter.Position);

        void Push(X64.Register register)
        {
            Emitter.Push(register);
            unwind.PushRegister((uint)Emitter.Position, (int)register);
        }
    }
}
#endif
