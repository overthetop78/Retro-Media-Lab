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
    internal bool RewriteMemoryAccess(ref Sh4HostContext context)
    {
        if (!Sh4RecompilerDriver.Current.AddressSpace.VirtualMemoryEnabled)
            return false;
        if (context.ProgramCounter < Sh4X64Recompiler.MemoryHandlerStart || context.ProgramCounter >= Sh4X64Recompiler.MemoryHandlerEnd)
            return false;

        nuint returnAddress = *(nuint*)context.StackPointer;
        nint displacement = *(int*)(returnAddress - sizeof(int));
        nuint callAddress = unchecked(returnAddress + (nuint)displacement);
        for (int size = 0; size < (int)Sh4X64Recompiler.MemorySize.Count; size++)
        {
            for (int operation = 0; operation < (int)Sh4X64Recompiler.MemoryOperation.Count; operation++)
            {
                if (Sh4X64Recompiler.MemoryHandlers[(int)Sh4X64Recompiler.MemoryType.Fast, size, operation] != callAddress)
                    continue;
                int start = Emitter.Position;
                uint memoryAddress = (uint)context.R9;
                if (operation == (int)Sh4X64Recompiler.MemoryOperation.Write && size >= (int)Sh4X64Recompiler.MemorySize.S32 && (memoryAddress >> 26) == 0x38)
                    Call(Sh4X64Recompiler.MemoryHandlers[(int)Sh4X64Recompiler.MemoryType.StoreQueue, size, operation]);
                else
                    Call(Sh4X64Recompiler.MemoryHandlers[(int)Sh4X64Recompiler.MemoryType.Slow, size, operation]);
                Sh4HostRuntime.Verify(Emitter.Position - start == 5, "getCurr() - start == 5");
                Ready();
                context.ProgramCounter = returnAddress - 5;
                context.StackPointer += 8;
                if (OperatingSystem.IsWindows())
                    context.Rcx = memoryAddress;
                else
                    context.Rdi = memoryAddress;
                return true;
            }
        }
        Trace.TraceError($"rewriteMemAccess code not found: host pc 0x{context.ProgramCounter:x}");
        Sh4HostRuntime.Die("Failed to match the code");
        return false;
    }

    private void GenerateMmuLookup(Sh4RuntimeBlockInfo block, Sh4ShilOpcode op, uint write)
    {
        if (!Context.Mmu.Enabled)
            return;

#if !SH4_STRICT_MODE
        Emitter.Move(CallRegisters[0], Rax, Dword);
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, unchecked((int)0xC0000000u), Rax, Dword);
        int highRegion = Emitter.ReserveShortJump(X64.Condition.NoCarry);
        Emitter.Shift(X64.Shift.Right, 12, Rax, Dword);
        nuint table = Context.Mmu.AddressLookupTablePointer;
        if ((ulong)table >> 32 != 0)
        {
            Address(R9, table);
            Emitter.LoadIndexed(R9, Rax, 2, 0, Rax, Dword);
        }
        else
            Emitter.LoadAbsoluteIndexed((uint)table, Rax, 4, Rax, Dword);
        Emitter.Test(Rax, Rax, Dword);
        int inCache = Emitter.ReserveShortJump(X64.Condition.NotZero);
        Emitter.PatchShortJump(highRegion, Emitter.Position);
#endif
        Move(CallRegisters[1], write);
        Move(CallRegisters[2], unchecked(block.VirtualAddress + (uint)op.GuestOffset - (op.DelaySlot ? 2u : 0u)));
        GenerateCall(Sh4Mmu.DynarecLookupEntry);
        Emitter.Test(Rax, Rax, Qword);
        Emitter.JumpRelativeAddress(ExecutableStart, (nuint)Sh4X64Recompiler.HandleExceptionEntry, X64.Condition.Sign);
        Emitter.Move(Rax, CallRegisters[0], Dword);
#if !SH4_STRICT_MODE
        int done = Emitter.ReserveShortJump();
        Emitter.PatchShortJump(inCache, Emitter.Position);
        Emitter.BinaryImmediate(X64.Arithmetic.And, 0xFFF, CallRegisters[0], Dword);
        Emitter.Binary(X64.Arithmetic.Or, Rax, CallRegisters[0], Dword);
        Emitter.PatchShortJump(done, Emitter.Position);
#endif
    }

    private bool GenerateReadMemoryImmediate(Sh4ShilOpcode op, Sh4RuntimeBlockInfo block)
    {
        if (!op.Source1.IsImmediate)
            return false;
        nuint pointer = 0;
        bool isRam = false;
        uint address = 0;
        if (!Sh4RecompilerDriver.Current.TryReadMemoryImmediate(op.Source1.Immediate, (int)op.Size, ref pointer, ref isRam, ref address, block))
            return false;

        if (isRam)
        {
            Address(Rax, pointer);
            switch (op.Size)
            {
                case 1:
                    if (_allocator.IsGeneralAllocated(op.Destination))
                        Emitter.LoadExtend(Rax, 0, _allocator.MapRegister(op.Destination), Byte, Dword, true);
                    else
                    {
                        Emitter.LoadExtend(Rax, 0, Rax, Byte, Dword, true);
                        Address(Rcx, ParameterAddress(op.Destination));
                        Emitter.Store(Rax, Rcx, 0, Dword);
                    }
                    break;
                case 2:
                    if (_allocator.IsGeneralAllocated(op.Destination))
                        Emitter.LoadExtend(Rax, 0, _allocator.MapRegister(op.Destination), Word, Dword, true);
                    else
                    {
                        Emitter.LoadExtend(Rax, 0, Rax, Word, Dword, true);
                        Address(Rcx, ParameterAddress(op.Destination));
                        Emitter.Store(Rax, Rcx, 0, Dword);
                    }
                    break;
                case 4:
                    if (_allocator.IsGeneralAllocated(op.Destination))
                        Emitter.Load(Rax, 0, _allocator.MapRegister(op.Destination), Dword);
                    else if (_allocator.IsFloatAllocated(op.Destination))
                        Emitter.LoadXmmDword(_allocator.MapXRegister(op.Destination), Rax, 0);
                    else
                    {
                        Emitter.Load(Rax, 0, Rax, Dword);
                        Address(Rcx, ParameterAddress(op.Destination));
                        Emitter.Store(Rax, Rcx, 0, Dword);
                    }
                    break;
                case 8:
                    if (!AllocateFloatPairs)
                    {
                        Emitter.Load(Rax, 0, Rcx, Qword);
                        Address(Rax, ParameterAddress(op.Destination));
                        Emitter.Store(Rcx, Rax, 0, Qword);
                    }
                    else
                    {
                        Emitter.LoadXmmDword(_allocator.MapXRegister(op.Destination, 0), Rax, 0);
                        Emitter.LoadXmmDword(_allocator.MapXRegister(op.Destination, 1), Rax, 4);
                    }
                    break;
                default:
                    Sh4HostRuntime.Die("Invalid immediate size");
                    break;
            }
        }
        else
        {
            if (op.Size == 8)
            {
                Move(CallRegisters[0], address);
                GenerateCall(pointer);
                if (!AllocateFloatPairs)
                {
                    Address(Rcx, ParameterAddress(op.Destination));
                    Emitter.Store(Rax, Rcx, 0, Dword);
                }
                else
                    MoveGeneralToFloat(_allocator.MapXRegister(op.Destination, 0), Rax);

                Move(CallRegisters[0], unchecked(address + 4));
                GenerateCall(pointer);
                if (!AllocateFloatPairs)
                {
                    Address(Rcx, ParameterAddress(op.Destination) + 4);
                    Emitter.Store(Rax, Rcx, 0, Dword);
                }
                else
                    MoveGeneralToFloat(_allocator.MapXRegister(op.Destination, 1), Rax);
            }
            else
            {
                Move(CallRegisters[0], address);
                switch (op.Size)
                {
                    case 1:
                        GenerateCall(pointer);
                        Emitter.MoveExtend(Rax, Rax, Byte, Dword, true);
                        break;
                    case 2:
                        GenerateCall(pointer);
                        Emitter.MoveExtend(Rax, Rax, Word, Dword, true);
                        break;
                    case 4:
                        GenerateCall(pointer);
                        break;
                    default:
                        Sh4HostRuntime.Die("Invalid immediate size");
                        break;
                }
                Emitter.Move(Rax, Rcx, Dword);
                HostRegisterToShilParameter(op.Destination, Rcx);
            }
        }
        return true;
    }

    private bool GenerateWriteMemoryImmediate(Sh4ShilOpcode op, Sh4RuntimeBlockInfo block)
    {
        if (!op.Source1.IsImmediate)
            return false;
        nuint pointer = 0;
        bool isRam = false;
        uint address = 0;
        if (!Sh4RecompilerDriver.Current.TryWriteMemoryImmediate(op.Source1.Immediate, (int)op.Size, ref pointer, ref isRam, ref address, block))
            return false;

        if (isRam)
        {
            Address(Rax, pointer);
            switch (op.Size)
            {
                case 1:
                    if (_allocator.IsGeneralAllocated(op.Source2))
                        Emitter.Store(_allocator.MapRegister(op.Source2), Rax, 0, Byte);
                    else if (op.Source2.IsImmediate)
                        Emitter.StoreImmediate((byte)op.Source2.Immediate, Rax, 0, Byte);
                    else
                    {
                        Address(Rcx, ParameterAddress(op.Source2));
                        Emitter.Load(Rcx, 0, Rcx, Byte);
                        Emitter.Store(Rcx, Rax, 0, Byte);
                    }
                    break;
                case 2:
                    if (_allocator.IsGeneralAllocated(op.Source2))
                        Emitter.Store(_allocator.MapRegister(op.Source2), Rax, 0, Word);
                    else if (op.Source2.IsImmediate)
                        Emitter.StoreImmediate((ushort)op.Source2.Immediate, Rax, 0, Word);
                    else
                    {
                        Address(Rcx, ParameterAddress(op.Source2));
                        Emitter.Load(Rcx, 0, Rcx, Word);
                        Emitter.Store(Rcx, Rax, 0, Word);
                    }
                    break;
                case 4:
                    if (_allocator.IsGeneralAllocated(op.Source2))
                        Emitter.Store(_allocator.MapRegister(op.Source2), Rax, 0, Dword);
                    else if (_allocator.IsFloatAllocated(op.Source2))
                        Emitter.StoreXmmDword(_allocator.MapXRegister(op.Source2), Rax, 0);
                    else if (op.Source2.IsImmediate)
                        Store(Rax, op.Source2.Immediate);
                    else
                    {
                        Address(Rcx, ParameterAddress(op.Source2));
                        Emitter.Load(Rcx, 0, Rcx, Dword);
                        Emitter.Store(Rcx, Rax, 0, Dword);
                    }
                    break;
                case 8:
                    if (!AllocateFloatPairs)
                    {
                        Address(Rcx, ParameterAddress(op.Source2));
                        Emitter.Load(Rcx, 0, Rcx, Qword);
                        Emitter.Store(Rcx, Rax, 0, Qword);
                    }
                    else
                    {
                        Emitter.StoreXmmDword(_allocator.MapXRegister(op.Source2, 0), Rax, 0);
                        Emitter.StoreXmmDword(_allocator.MapXRegister(op.Source2, 1), Rax, 4);
                    }
                    break;
                default:
                    Sh4HostRuntime.Die("Invalid immediate size");
                    break;
            }
        }
        else
        {
            Move(CallRegisters[0], address);
            ShilParameterToHostRegister(op.Source2, CallRegisters[1]);
            GenerateCall(pointer);
        }
        return true;
    }

    private byte* MemoryPointer(uint address, int size) =>
        Sh4RecompilerDriver.Current.AddressSpace.GetMemoryPointer(address, unchecked((uint)size));

    private void GenerateMemoryHandlers()
    {
        Sh4AddressSpace addressSpace = Sh4RecompilerDriver.Current.AddressSpace;
        Sh4HostRuntime.Verify(addressSpace.MemoryHandlersInitialized, "ReadMem8 != nullptr");
        Sh4X64Recompiler.MemoryHandlerStart = ExecutableAddress;
        Sh4X64Recompiler.MemoryType[] handlerOrder = OperatingSystem.IsWindows()
            ? [Sh4X64Recompiler.MemoryType.Slow, Sh4X64Recompiler.MemoryType.StoreQueue, Sh4X64Recompiler.MemoryType.Fast]
            : [Sh4X64Recompiler.MemoryType.Fast, Sh4X64Recompiler.MemoryType.StoreQueue, Sh4X64Recompiler.MemoryType.Slow];
        foreach (var memoryType in handlerOrder)
        {
            int type = (int)memoryType;
            for (int size = 0; size < (int)Sh4X64Recompiler.MemorySize.Count; size++)
            {
                for (int operation = 0; operation < (int)Sh4X64Recompiler.MemoryOperation.Count; operation++)
                {
                    Sh4X64Recompiler.MemoryHandlers[type, size, operation] = ExecutableAddress;
                    bool read = operation == (int)Sh4X64Recompiler.MemoryOperation.Read;
                    if (type == (int)Sh4X64Recompiler.MemoryType.Fast && addressSpace.VirtualMemoryEnabled)
                    {
                        Emitter.Move(CallRegisters[0], R9, Qword);
                        Emitter.BinaryImmediate(X64.Arithmetic.And, 0x1FFF_FFFF, CallRegisters[0], Dword);
                        if (OperatingSystem.IsWindows())
                        {
                            const int ramStart = 0x0C00_0000;
                            const int ramEnd = 0x1000_0000;
                            Emitter.Move(CallRegisters[0], Rax, Dword);
                            Emitter.BinaryImmediate(X64.Arithmetic.Subtract, ramStart, Rax, Dword);
                            Emitter.BinaryImmediate(X64.Arithmetic.Compare, ramEnd - ramStart - (1 << size) + 1, Rax, Dword);
                            int mapped = Emitter.ReserveShortJump(X64.Condition.Carry);
                            Emitter.Move(R9, CallRegisters[0], Dword);
                            var fallback = !read && size >= (int)Sh4X64Recompiler.MemorySize.S32
                                ? Sh4X64Recompiler.MemoryType.StoreQueue
                                : Sh4X64Recompiler.MemoryType.Slow;
                            Jump(Sh4X64Recompiler.MemoryHandlers[(int)fallback, size, operation]);
                            Emitter.PatchShortJump(mapped, Emitter.Position);
                        }
                        Address(Rax, addressSpace.RamBase);
                        switch ((Sh4X64Recompiler.MemorySize)size)
                        {
                            case Sh4X64Recompiler.MemorySize.S8:
                                if (read)
                                    Emitter.LoadExtendIndexed(Rax, CallRegisters[0], 1, 0, Rax, Byte, Dword, true);
                                else
                                    Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Byte);
                                break;
                            case Sh4X64Recompiler.MemorySize.S16:
                                if (read)
                                    Emitter.LoadExtendIndexed(Rax, CallRegisters[0], 1, 0, Rax, Word, Dword, true);
                                else
                                    Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Word);
                                break;
                            case Sh4X64Recompiler.MemorySize.S32:
                                if (read)
                                    Emitter.LoadIndexed(Rax, CallRegisters[0], 0, 0, Rax, Dword);
                                else
                                    Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Dword);
                                break;
                            case Sh4X64Recompiler.MemorySize.S64:
                                if (read)
                                    Emitter.LoadIndexed(Rax, CallRegisters[0], 0, 0, Rax, Qword);
                                else
                                    Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Qword);
                                break;
                        }
                    }
                    else if (type == (int)Sh4X64Recompiler.MemoryType.StoreQueue)
                    {
                        if (read || size < (int)Sh4X64Recompiler.MemorySize.S32)
                            continue;
                        Emitter.Move(CallRegisters[0], R9, Dword);
                        Emitter.Shift(X64.Shift.Right, 26, R9, Dword);
                        Emitter.BinaryImmediate(X64.Arithmetic.Compare, 0x38, R9, Dword);
                        int noStoreQueue = Emitter.ReserveShortJump(X64.Condition.NotZero);
                        Address(Rax, Context.NativeAddress + Sh4ContextLayout.StoreQueueBuffer);
                        Emitter.BinaryImmediate(X64.Arithmetic.And, 0x3F, CallRegisters[0], Dword);
                        if (size == (int)Sh4X64Recompiler.MemorySize.S32)
                            Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Dword);
                        else
                            Emitter.StoreIndexed(CallRegisters[1], Rax, CallRegisters[0], 0, 0, Qword);
                        Emitter.Return();
                        Emitter.PatchShortJump(noStoreQueue, Emitter.Position);
                        Jump(size == (int)Sh4X64Recompiler.MemorySize.S32
                            ? Sh4AddressSpace.Write32Entry
                            : Sh4AddressSpace.Write64Entry);
                        continue;
                    }
                    else
                    {
                        if (read)
                        {
                            switch ((Sh4X64Recompiler.MemorySize)size)
                            {
                                case Sh4X64Recompiler.MemorySize.S8:
                                    Emitter.AllocateStack(StackAlignment);
                                    Call(Sh4AddressSpace.Read8Entry);
                                    Emitter.MoveExtend(Rax, Rax, Byte, Dword, true);
                                    Emitter.ReleaseStack(StackAlignment);
                                    break;
                                case Sh4X64Recompiler.MemorySize.S16:
                                    Emitter.AllocateStack(StackAlignment);
                                    Call(Sh4AddressSpace.Read16Entry);
                                    Emitter.MoveExtend(Rax, Rax, Word, Dword, true);
                                    Emitter.ReleaseStack(StackAlignment);
                                    break;
                                case Sh4X64Recompiler.MemorySize.S32:
                                    Jump(Sh4AddressSpace.Read32Entry);
                                    continue;
                                case Sh4X64Recompiler.MemorySize.S64:
                                    Jump(Sh4AddressSpace.Read64Entry);
                                    continue;
                                default:
                                    Sh4HostRuntime.Die("1..8 bytes");
                                    break;
                            }
                        }
                        else
                        {
                            switch ((Sh4X64Recompiler.MemorySize)size)
                            {
                                case Sh4X64Recompiler.MemorySize.S8:
                                    Jump(Sh4AddressSpace.Write8Entry);
                                    continue;
                                case Sh4X64Recompiler.MemorySize.S16:
                                    Jump(Sh4AddressSpace.Write16Entry);
                                    continue;
                                case Sh4X64Recompiler.MemorySize.S32:
                                    Jump(Sh4AddressSpace.Write32Entry);
                                    continue;
                                case Sh4X64Recompiler.MemorySize.S64:
                                    Jump(Sh4AddressSpace.Write64Entry);
                                    continue;
                                default:
                                    Sh4HostRuntime.Die("1..8 bytes");
                                    break;
                            }
                        }
                    }
                    Emitter.Return();
                }
            }
        }
        Sh4X64Recompiler.MemoryHandlerEnd = ExecutableAddress;
    }
}
#endif
