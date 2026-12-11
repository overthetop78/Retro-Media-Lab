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
internal sealed unsafe partial class Sh4X64Recompiler
{
    internal enum MemorySize { S8, S16, S32, S64, Count }
    internal enum MemoryOperation { Read, Write, Count }
    internal enum MemoryType { Fast, StoreQueue, Slow, Count }

    internal static delegate* unmanaged<void> MainLoopEntry;
    internal static delegate* unmanaged<void> HandleExceptionEntry;
    internal static ulong JumpStack;
    internal static readonly nuint[,,] MemoryHandlers = new nuint[(int)MemoryType.Count, (int)MemorySize.Count, (int)MemoryOperation.Count];
    internal static nuint MemoryHandlerStart;
    internal static nuint MemoryHandlerEnd;
    internal static readonly Sh4UnwindInfo Unwinder = new();
    internal static readonly float[]? XmmSave = OperatingSystem.IsWindows() ? null : GC.AllocateArray<float>(4, pinned: true);

    [UnmanagedCallersOnly]
    internal static void BlockCheckFailed(uint pc) => Sh4RecompilerDriver.Current.OnBlockCheckFailed(pc);

}

internal sealed unsafe class Sh4X64RuntimeBlockInfo(Sh4BlockManager manager) : Sh4RuntimeBlockInfo(manager)
{
    public override uint Relink()
    {
        if (RelinkOffset == 0)
            return 0;

        nuint displacementAddress = Code + RelinkOffset;
        int displacement = Branch is { } target
            ? checked((int)((long)target.Code - (long)displacementAddress - sizeof(int)))
            : 0;
        Sh4VirtualMemory.SetJitExecutable(displacementAddress, sizeof(int), false);
        try
        {
            Unsafe.WriteUnaligned((void*)displacementAddress, displacement);
        }
        finally
        {
            Sh4VirtualMemory.SetJitExecutable(displacementAddress, sizeof(int), true);
        }
        return HostCodeSize - RelinkOffset;
    }
}

internal sealed unsafe partial class Sh4X64BlockCompiler : Sh4XbyakBaseCompiler
{
    private static readonly X64.Register[] CallRegisters = OperatingSystem.IsWindows()
        ? [Rcx, Rdx, R8, R9] : [Rdi, Rsi, Rdx, Rcx];
    private static readonly int[] CallFloatRegisters = [0, 1, 2, 3];
    private static readonly int StackAlignment = OperatingSystem.IsWindows() ? 0x28 : 8;

    private readonly Sh4X64RegisterAllocator _allocator;
    private int _currentOperation;
    protected override Sh4SsaRegisterAllocator Allocator => _allocator;
    protected override X64.Register MapRegister(Sh4ShilParameter parameter) => _allocator.MapRegister(parameter);
    protected override int MapXRegister(Sh4ShilParameter parameter, int index = 0) => _allocator.MapXRegister(parameter, index);
    private static bool AllocateFloatPairs => OperatingSystem.IsWindows();

    internal Sh4X64BlockCompiler(Sh4Context context, Sh4CodeBuffer codeBuffer)
        : this(context, codeBuffer, codeBuffer.Current) { }

    internal Sh4X64BlockCompiler(Sh4Context context, Sh4CodeBuffer codeBuffer, nuint codePointer)
        : base(context, codeBuffer, codePointer, archX64: true)
    {
        _allocator = new Sh4X64RegisterAllocator(this, context.Mmu);
    }

    internal void Compile(Sh4RuntimeBlockInfo block, bool forceChecks, bool optimize)
    {
        _currentOperation = -1;
        CheckBlock(forceChecks, block);
        Emitter.AllocateStack(StackAlignment);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Subtract, unchecked((int)block.GuestCycles), R15, (int)Sh4ContextLayout.CycleCounter, Dword);
        _allocator.Allocate(block);
        for (_currentOperation = 0; _currentOperation < block.Opcodes.Count; _currentOperation++)
        {
            Sh4ShilOpcode op = block.Opcodes[_currentOperation];
            _allocator.BeginOperation(op, _currentOperation);
            if (op.HasFpscrEffects)
                GenerateTypedFloatingOpcode(op, block);
            else switch (op.Operation)
            {
                case shop_guard_sr:
                {
                    Address(Rax, Context.NativeAddress + Sh4ContextLayout.SrStatus);
                    Emitter.TestMemoryImmediate(unchecked((int)op.Source3.Immediate), Rax, 0, Dword);
                    int enabled = Emitter.ReserveJump(op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
                        ? X64.Condition.NotZero : X64.Condition.Zero);
                    Move(CallRegisters[0], op.Source1.Immediate);
                    Move(CallRegisters[1], op.Source2.Immediate);
                    GenerateCall(Sh4Interrupts.RaiseExceptionEntry);
                    Emitter.ReleaseStack(StackAlignment);
                    Emitter.Return();
                    Emitter.PatchJump(enabled, Emitter.Position);
                    break;
                }
                case shop_ifb:
                {
                    uint instruction = op.Source3.Immediate;
                    bool floatingCompare = Sh4OpcodeTable.IsFloatingCompare(instruction);
                    int nativeEnd = floatingCompare ? GenerateNativeCompare(instruction)
                        : Sh4OpcodeTable.RequiresProtectedFallback(instruction) ? GenerateScalarArithmetic(instruction) : -1;
                    bool protectedFallback = Context.Mmu.Enabled || Sh4OpcodeTable.RequiresProtectedFallback(instruction);
                    if (protectedFallback)
                    {
                        Move(CallRegisters[2], unchecked(block.VirtualAddress + (uint)op.GuestOffset - (op.DelaySlot ? 1u : 0u)));
                    }
                    if (op.Source1.Immediate != 0)
                    {
                        Address(Rax, Context.NativeAddress + Sh4ContextLayout.Pc);
                        Store(Rax, op.Source2.Immediate);
                    }
                    Move(CallRegisters[1], op.Source3.Immediate);
                    Address(CallRegisters[0], Context.NativeAddress);
                    if (!protectedFallback)
                        GenerateCall(Sh4OpcodeTable.OpcodeDescriptors[op.Source3.Immediate].NativeInterpreterOpcode);
                    else
                    {
                        GenerateCall((nuint)(delegate* unmanaged<nint, uint, uint, int>)&Sh4X64Recompiler.InterpreterFallback);
                        Emitter.Test(Rax, Rax, Dword);
                        int succeeded = Emitter.ReserveJump(X64.Condition.Zero);
                        Emitter.ReleaseStack(StackAlignment);
                        Emitter.Return();
                        Emitter.PatchJump(succeeded, Emitter.Position);
                    }
                    if (nativeEnd >= 0)
                        Emitter.PatchJump(nativeEnd, Emitter.Position);
                    break;
                }
                case shop_mov64:
                {
                    Sh4HostRuntime.Verify(op.Destination.IsFloat64, "op.rd.is_r64f()");
                    Sh4HostRuntime.Verify(op.Source1.IsFloat64, "op.rs1.is_r64f()");
                    if (!AllocateFloatPairs)
                    {
                        Address(Rax, ParameterAddress(op.Source1));
                        Emitter.Load(Rax, 0, Rax, Qword);
                        Address(Rcx, ParameterAddress(op.Destination));
                        Emitter.Store(Rax, Rcx, 0, Qword);
                    }
                    else
                    {
                        int rd0 = _allocator.MapXRegister(op.Destination, 0);
                        int rs0 = _allocator.MapXRegister(op.Source1, 0);
                        int rd1 = _allocator.MapXRegister(op.Destination, 1);
                        int rs1 = _allocator.MapXRegister(op.Source1, 1);
                        if (rd0 == rs1)
                        {
                            MoveScalar(0, rd0);
                            MoveScalar(rd0, rs0);
                            MoveScalar(rd1, 0);
                        }
                        else
                        {
                            if (rd0 != rs0) MoveScalar(rd0, rs0);
                            if (rd1 != rs1) MoveScalar(rd1, rs1);
                        }
                    }
                    break;
                }
                case shop_readm:
                    if (!GenerateReadMemoryImmediate(op, block))
                    {
                        ShilParameterToHostRegister(op.Source1, CallRegisters[0]);
                        if (!op.Source3.IsNull)
                        {
                            if (op.Source3.IsImmediate)
                                Emitter.BinaryImmediate(X64.Arithmetic.Add, unchecked((int)op.Source3.Immediate), CallRegisters[0], Dword);
                            else if (_allocator.IsGeneralAllocated(op.Source3))
                                Emitter.Binary(X64.Arithmetic.Add, _allocator.MapRegister(op.Source3), CallRegisters[0], Dword);
                            else
                            {
                                Address(Rax, ParameterAddress(op.Source3));
                                Emitter.BinaryLoad(X64.Arithmetic.Add, Rax, 0, CallRegisters[0], Dword);
                            }
                        }
                        GenerateMmuLookup(block, op, 0);
                        int size = SizeIndex(op.Size);
                        GenerateCall(Sh4X64Recompiler.MemoryHandlers[(int)(optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow), size, 0], Context.Mmu.Enabled);
                        if (!AllocateFloatPairs && size == (int)Sh4X64Recompiler.MemorySize.S64)
                        {
                            Address(Rcx, ParameterAddress(op.Destination));
                            Emitter.Store(Rax, Rcx, 0, Qword);
                        }
                        else
                        {
                            Emitter.Move(Rax, Rcx, Qword);
                            HostRegisterToShilParameter(op.Destination, Rcx, Qword);
                        }
                    }
                    break;
                case shop_writem:
                    if (!GenerateWriteMemoryImmediate(op, block))
                    {
                        ShilParameterToHostRegister(op.Source1, CallRegisters[0]);
                        if (!op.Source3.IsNull)
                        {
                            if (op.Source3.IsImmediate)
                                Emitter.BinaryImmediate(X64.Arithmetic.Add, unchecked((int)op.Source3.Immediate), CallRegisters[0], Dword);
                            else if (_allocator.IsGeneralAllocated(op.Source3))
                                Emitter.Binary(X64.Arithmetic.Add, _allocator.MapRegister(op.Source3), CallRegisters[0], Dword);
                            else
                            {
                                Address(Rax, ParameterAddress(op.Source3));
                                Emitter.BinaryLoad(X64.Arithmetic.Add, Rax, 0, CallRegisters[0], Dword);
                            }
                        }
                        GenerateMmuLookup(block, op, 1);
                        if (!AllocateFloatPairs && op.Size == 8)
                        {
                            Address(Rax, ParameterAddress(op.Source2));
                            Emitter.Load(Rax, 0, CallRegisters[1], Qword);
                        }
                        else
                            ShilParameterToHostRegister(op.Source2, CallRegisters[1], Qword);
                        int size = SizeIndex(op.Size);
                        GenerateCall(Sh4X64Recompiler.MemoryHandlers[(int)(optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow), size, 1], Context.Mmu.Enabled);
                    }
                    break;
                case shop_jcond:
                case shop_jdyn:
                case shop_mov32:
                    GenerateBaseOpcode(op);
                    break;
#if !CANONICAL_TEST
                case shop_sync_sr:
                    GenerateCall(Sh4Context.UpdateSrEntry);
                    break;
                case shop_sync_fpscr:
                    Address(CallRegisters[0], Context.NativeAddress);
                    GenerateCall(Sh4Context.UpdateFpscrEntry);
                    break;
                case shop_negc:
                    GenerateNegc(op);
                    break;
                case shop_mul_s64:
                    GenerateSignedMultiply64(op);
                    break;
                case shop_pref:
                {
                    int noStoreQueue = -1;
                    if (op.Source1.IsImmediate)
                    {
                        if ((op.Source1.Immediate & 0xFC000000) != 0xE0000000)
                            break;
                        Move(CallRegisters[0], op.Source1.Immediate);
                    }
                    else
                    {
                        X64.Register rn;
                        if (_allocator.IsGeneralAllocated(op.Source1))
                            rn = _allocator.MapRegister(op.Source1);
                        else
                        {
                            Address(Rax, ParameterAddress(op.Source1));
                            Emitter.Load(Rax, 0, Rax, Dword);
                            rn = Rax;
                        }
                        Emitter.Move(rn, Rcx, Dword);
                        Emitter.Shift(X64.Shift.Right, 26, Rcx, Dword);
                        Emitter.BinaryImmediate(X64.Arithmetic.Compare, 0x38, Rcx, Dword);
                        noStoreQueue = Emitter.ReserveShortJump(X64.Condition.NotZero);
                        Emitter.Move(rn, CallRegisters[0], Dword);
                    }
                    Address(CallRegisters[1], Context.NativeAddress);
                    if (Context.Mmu.Enabled)
                    {
                        Move(CallRegisters[2], unchecked(block.VirtualAddress + (uint)op.GuestOffset - (op.DelaySlot ? 1u : 0u)));
                        GenerateCall((nuint)(delegate* unmanaged<uint, nint, uint, int>)&Sh4X64Recompiler.WriteStoreQueueWithMmu);
                        Emitter.Test(Rax, Rax, Dword);
                        int succeeded = Emitter.ReserveJump(X64.Condition.Zero);
                        Emitter.ReleaseStack(StackAlignment);
                        Emitter.Return();
                        Emitter.PatchJump(succeeded, Emitter.Position);
                    }
                    else
                    {
                        Address(Rax, Context.NativeAddress + Sh4ContextLayout.StoreQueueWriter);
                        SaveXmmRegisters();
                        Emitter.CallMemory(Rax, 0);
                        RestoreXmmRegisters();
                    }
                    if (noStoreQueue >= 0)
                        Emitter.PatchShortJump(noStoreQueue, Emitter.Position);
                    break;
                }
                case shop_frswap:
                    GenerateFrswap(op);
                    break;
                case shop_fmac:
                    GenerateFmac(op);
                    break;
#endif
                default:
#if !CANONICAL_TEST
                    if (!GenerateBaseOpcode(op))
#endif
                        Sh4ShilCanonical.Compile(Sh4RecompilerDriver.Current.NativeBackend, op);
                    break;
            }
            _allocator.EndOperation(op);
        }
        _allocator.Cleanup();
        _currentOperation = -1;

        Address(Rax, Context.NativeAddress + Sh4ContextLayout.Pc);
        switch (block.BlockType)
        {
            case BET_StaticJump:
            case BET_StaticCall:
                Store(Rax, block.BranchAddress);
                EmitStaticBlockChain(block);
                break;
            case BET_Cond_0:
            case BET_Cond_1:
                Store(Rax, block.NextAddress);
                if (block.HasConditionalJump)
                    Address(Rdx, Context.NativeAddress + Sh4ContextLayout.DynamicPc);
                else
                    Address(Rdx, Context.NativeAddress + Sh4ContextLayout.SrT);
                Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, (int)block.BlockType & 1, Rdx, 0, Dword);
                int notTaken = Emitter.ReserveShortJump(X64.Condition.NotZero);
                Store(Rax, block.BranchAddress);
                Emitter.PatchShortJump(notTaken, Emitter.Position);
                break;
            case BET_DynamicJump:
            case BET_DynamicCall:
            case BET_DynamicRet:
                Address(Rdx, Context.NativeAddress + Sh4ContextLayout.DynamicPc);
                Emitter.Load(Rdx, 0, Rdx, Dword);
                Emitter.Store(Rdx, Rax, 0, Dword);
                break;
            case BET_DynamicIntr:
            case BET_StaticIntr:
                if (block.BlockType == BET_DynamicIntr)
                {
                    Address(Rdx, Context.NativeAddress + Sh4ContextLayout.DynamicPc);
                    Emitter.Load(Rdx, 0, Rdx, Dword);
                    Emitter.Store(Rdx, Rax, 0, Dword);
                }
                else
                    Store(Rax, block.NextAddress);
                GenerateCall(Sh4Interrupts.UpdateEntry);
                break;
            default:
                Sh4HostRuntime.Die("Invalid block end type");
                break;
        }
        Emitter.ReleaseStack(StackAlignment);
        Emitter.Return();
        Ready();
        block.Code = WritableCode;
        block.HostCodeSize = (uint)Emitter.Position;
        CodeBuffer.Advance((uint)Emitter.Position);
        block.Branch?.AddRef(block);
    }

    private void EmitStaticBlockChain(Sh4RuntimeBlockInfo block)
    {
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, 0, R15, (int)Sh4ContextLayout.CycleCounter, Dword);
        int sliceEnded = Emitter.ReserveShortJump(X64.Condition.LessOrEqual);

        Address(Rax, Context.Mmu.EnabledAddress);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, 0, Rax, 0, Byte);
        int translate = Emitter.ReserveShortJump(X64.Condition.NotZero);

        uint target = block.BranchAddress;
        Emitter.ReleaseStack(StackAlignment);
        if (!block.Temporary && !Context.Mmu.Enabled)
        {
            Sh4RuntimeBlockInfo? successor = Sh4RecompilerDriver.Current.BlockManager.GetBlock(target);
            try
            {
                if (successor is { Temporary: false } && successor.VirtualAddress == target)
                {
                    int displacement = Emitter.ReserveJump();
                    Emitter.PatchJump(displacement, checked((int)((long)successor.Code - (long)WritableCode)));
                    block.RelinkOffset = (uint)displacement;
                    block.Branch = successor;
                }
            }
            finally
            {
                successor?.ReleaseReference();
            }
        }

        nuint slot = (target >> 1) & Sh4ContextLayout.FpcbMask;
        Address(Rax, Context.RecompilerControlBlock + slot * (nuint)sizeof(nuint));
        Emitter.Load(Rax, 0, Rax, Qword);
        Emitter.JumpRegister(Rax);

        Emitter.PatchShortJump(sliceEnded, Emitter.Position);
        Emitter.PatchShortJump(translate, Emitter.Position);
    }

    private readonly List<(Sh4CanonicalParameterType Type, Sh4ShilParameter Parameter)> _canonicalParameters = [];

    internal void CanonicalStart(Sh4ShilOpcode opcode) => _canonicalParameters.Clear();

    internal void CanonicalParameter(Sh4ShilOpcode opcode, Sh4ShilParameter parameter, Sh4CanonicalParameterType type)
    {
        switch (type)
        {
            case Sh4CanonicalParameterType.UInt32:
            case Sh4CanonicalParameterType.RegisterPointer:
            case Sh4CanonicalParameterType.Float32:
            case Sh4CanonicalParameterType.ContextPointer:
                _canonicalParameters.Add((type, parameter));
                break;
            case Sh4CanonicalParameterType.UInt64LowReturn:
            case Sh4CanonicalParameterType.UInt32Return:
                Emitter.Move(Rax, Rcx, Qword);
                HostRegisterToShilParameter(parameter, Rcx);
                break;
            case Sh4CanonicalParameterType.UInt64HighReturn:
                Emitter.Shift(X64.Shift.Right, 32, Rcx, Qword);
                HostRegisterToShilParameter(parameter, Rcx);
                break;
            case Sh4CanonicalParameterType.Float32Return:
                HostRegisterToShilParameter(parameter, 0);
                break;
        }
    }

    internal void CanonicalCall(Sh4ShilOpcode opcode, nuint function)
    {
        bool positionalArguments = OperatingSystem.IsWindows();
        int general = 0;
        int floatingPoint = 0;
        for (int i = _canonicalParameters.Count - 1, position = 0; i >= 0; i--, position++)
        {
            Sh4HostRuntime.Verify(positionalArguments ? position < 4 : floatingPoint < 4 && general < 4);
            var (type, parameter) = _canonicalParameters[i];
            switch (type)
            {
                case Sh4CanonicalParameterType.UInt32:
                    ShilParameterToHostRegister(parameter, CallRegisters[positionalArguments ? position : general++]);
                    break;
                case Sh4CanonicalParameterType.Float32:
                    ShilParameterToHostRegister(parameter, CallFloatRegisters[positionalArguments ? position : floatingPoint++]);
                    break;
                case Sh4CanonicalParameterType.RegisterPointer:
                    Sh4HostRuntime.Verify(parameter.IsRegister, "prm.is_reg()");
                    Address(CallRegisters[positionalArguments ? position : general++], ParameterAddress(parameter));
                    break;
                case Sh4CanonicalParameterType.ContextPointer:
                    Address(CallRegisters[positionalArguments ? position : general++], Context.NativeAddress);
                    break;
            }
        }
        GenerateCall(function);
        if (AllocateFloatPairs)
        {
            foreach (var (type, parameter) in _canonicalParameters)
            {
                if (type == Sh4CanonicalParameterType.RegisterPointer && parameter.Count == 2 && _allocator.IsFloatAllocated(parameter)
                    && (opcode.Destination.Register == parameter.Register || opcode.Destination2.Register == parameter.Register))
                {
                    Address(Rax, Context.NativeAddress + Sh4Shil.GetRegisterOffset(parameter.Register));
                    LoadFloat(_allocator.MapXRegister(parameter, 0), Rax, 0);
                    Address(Rax, Context.NativeAddress + Sh4Shil.GetRegisterOffset(parameter.Register + 1));
                    LoadFloat(_allocator.MapXRegister(parameter, 1), Rax, 0);
                }
            }
        }
    }

    private nuint ParameterAddress(Sh4ShilParameter parameter) => Context.NativeAddress + parameter.GetRegisterOffset();
    private nuint ExecutableStart => CodeBuffer.ToExecutable(WritableCode);
    private nuint ExecutableAddress => ExecutableStart + (uint)Emitter.Position;
    private void Address(X64.Register target, nuint value) => Emitter.MoveImmediate(unchecked((long)value), target, Qword);
    private void GenerateTypedFloatingOpcode(Sh4ShilOpcode operation, Sh4RuntimeBlockInfo block)
    {
        int done;
        if (operation.Operation is shop_fipr or shop_ftrv)
        {
            const int enables = 0xb80;
            Emitter.TestMemoryImmediate(enables, R15, (int)Sh4ContextLayout.Fpscr, Dword);
            int protectedPath = Emitter.ReserveJump(X64.Condition.NotZero);
            Sh4ShilCanonical.Compile(Sh4RecompilerDriver.Current.NativeBackend, operation);
            done = Emitter.ReserveJump();
            Emitter.PatchJump(protectedPath, Emitter.Position);
        }
        else
            done = GenerateTypedFloating(operation);
        // Earlier operations have published their architectural values. The native
        // fast path has not committed its destination on any exceptional branch.
        Address(Rax, Context.NativeAddress + Sh4ContextLayout.Pc);
        Store(Rax, block.VirtualAddress + (uint)operation.GuestOffset + 2);
        Move(CallRegisters[2], block.VirtualAddress + (uint)operation.GuestOffset - (operation.DelaySlot ? 1u : 0u));
        Move(CallRegisters[1], operation.GuestOpcode);
        Address(CallRegisters[0], Context.NativeAddress);
        GenerateCall((nuint)(delegate* unmanaged<nint, uint, uint, int>)&Sh4X64Recompiler.InterpreterFallback);
        Emitter.Test(Rax, Rax, Dword);
        int succeeded = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.ReleaseStack(StackAlignment);
        Emitter.Return();
        Emitter.PatchJump(succeeded, Emitter.Position);
        _allocator.ReloadAfterProtectedCall();
        if (done >= 0)
            Emitter.PatchJump(done, Emitter.Position);
    }

    private int GenerateScalarArithmetic(uint opcode)
    {
        if ((opcode & 0xf0ff) is 0xf07d or 0xf0ed || (opcode & 0xf00f) == 0xf00e || (opcode & 0xf3ff) == 0xf1fd)
            return -1;
        if ((opcode & 0xF0FF) == 0xF02D)
            return GenerateIntegerConversion(opcode);
        if ((opcode & 0xF0FF) == 0xF03D)
            return GenerateTruncateToInteger(opcode);
        if ((opcode & 0xF0FF) is 0xF0AD or 0xF0BD)
            return GeneratePrecisionConversion(opcode);
        bool squareRoot = (opcode & 0xF0FF) == 0xF06D;
        Emitter.TestMemoryImmediate((squareRoot ? 1 : 7) << 7, R15, (int)Sh4ContextLayout.Fpscr, Dword);
        int enabledException = Emitter.ReserveJump(X64.Condition.NotZero);
        Emitter.TestMemoryImmediate(1 << 19, R15, (int)Sh4ContextLayout.Fpscr, Dword);
        int doublePrecision = Emitter.ReserveJump(X64.Condition.NotZero);
        Span<int> exceptional = stackalloc int[squareRoot ? 6 : 8];
        EmitScalarArithmetic(opcode, false, squareRoot, exceptional[..(exceptional.Length / 2)]);
        int singleDone = Emitter.ReserveJump();
        Emitter.PatchJump(doublePrecision, Emitter.Position);
        EmitScalarArithmetic(opcode, true, squareRoot, exceptional[(exceptional.Length / 2)..]);
        Emitter.PatchJump(singleDone, Emitter.Position);
        int done = Emitter.ReserveJump();
        Emitter.PatchJump(enabledException, Emitter.Position);
        foreach (int jump in exceptional)
            Emitter.PatchJump(jump, Emitter.Position);
        return done;
    }

    private void EmitScalarArithmetic(uint opcode, bool wide, bool squareRoot, Span<int> exceptional)
    {
        int file = (int)Sh4ContextLayout.FloatingRegisters;
        var destination = file + (int)(((opcode >> 8) & (wide ? 14u : 15u)) * sizeof(uint));
        int mask = wide ? 0x7ff00000 : 0x7f800000;
        for (int operand = 0; operand < (squareRoot ? 1 : 2); operand++)
        {
            var address = operand == 0 ? destination : file + (int)(((opcode >> 4) & (wide ? 14u : 15u)) * sizeof(uint));
            if ((opcode & 15) <= 2)
            {
                var width = wide ? Qword : Dword;
                Emitter.Load(R15, address, Rax, width);
                if (wide)
                    Emitter.Shift(X64.Shift.RotateLeft, 32, Rax, Qword);
                var guard = GuardFiniteOperand(Rax, width);
                exceptional[operand * 2] = guard.Subnormal;
                exceptional[operand * 2 + 1] = guard.NonFinite;
                EmitSseRegister(0x66, 0x6e, operand, (int)Rax, wide);
                continue;
            }
            Emitter.Load(R15, address, Rax, Dword);
            if (squareRoot)
            {
                Emitter.Test(Rax, Rax, Dword);
                exceptional[2] = Emitter.ReserveJump(X64.Condition.Sign);
            }
            Emitter.BinaryImmediate(X64.Arithmetic.And, mask, Rax, Dword);
            exceptional[operand * 2] = Emitter.ReserveJump(X64.Condition.Zero);
            Emitter.BinaryImmediate(X64.Arithmetic.Compare, mask, Rax, Dword);
            exceptional[operand * 2 + 1] = Emitter.ReserveJump(X64.Condition.Zero);
            Emitter.Load(R15, address, Rax, wide ? Qword : Dword);
            if (wide)
                Emitter.Shift(X64.Shift.RotateLeft, 32, Rax, Qword);
            EmitSseRegister(0x66, 0x6e, operand, (int)Rax, wide);
        }
        EmitScalarWithStatus(wide, squareRoot, opcode);
        EmitSseRegister(0x66, 0x7e, 0, (int)Rax, wide);
        if (wide)
            Emitter.Shift(X64.Shift.RotateLeft, 32, Rax, Qword);
        Emitter.Store(Rax, R15, destination, wide ? Qword : Dword);
    }

    private int GenerateNativeCompare(uint opcode)
    {
        int fpscr = (int)Sh4ContextLayout.Fpscr;
        Emitter.TestMemoryImmediate(1 << 19, R15, fpscr, Dword);
        int doublePrecision = Emitter.ReserveJump(X64.Condition.NotZero);
        var singleFallback = EmitCompareOperands(opcode, Dword);
        int singleDone = Emitter.ReserveJump();

        Emitter.PatchJump(doublePrecision, Emitter.Position);
        var doubleFallback = EmitCompareOperands(opcode, Qword);
        Emitter.PatchJump(singleDone, Emitter.Position);
        Emitter.SetCondition((opcode & 1) != 0 ? X64.Condition.Above : X64.Condition.Zero, Rax);
        Emitter.MoveExtend(Rax, Rax, Byte, Dword, signed: false);
        Emitter.Store(Rax, R15, (int)Sh4ContextLayout.SrT, Dword);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), R15, fpscr, Dword);
        int done = Emitter.ReserveJump();

        foreach (int jump in new[] { singleFallback.LeftSubnormal, singleFallback.LeftNonFinite,
                     singleFallback.RightSubnormal, singleFallback.RightNonFinite,
                     doubleFallback.LeftSubnormal, doubleFallback.LeftNonFinite,
                     doubleFallback.RightSubnormal, doubleFallback.RightNonFinite })
            Emitter.PatchJump(jump, Emitter.Position);
        return done;
    }

    private (int LeftSubnormal, int LeftNonFinite, int RightSubnormal, int RightNonFinite)
        EmitCompareOperands(uint opcode, X64.Width width)
    {
        bool wide = width == Qword;
        int left = (int)Sh4ContextLayout.FloatingRegisters + (int)((opcode >> 8) & 15) * sizeof(uint);
        int right = (int)Sh4ContextLayout.FloatingRegisters + (int)((opcode >> 4) & 15) * sizeof(uint);
        if (wide)
        {
            left &= ~sizeof(uint);
            right &= ~sizeof(uint);
        }
        Emitter.Load(R15, left, Rax, width);
        Emitter.Load(R15, right, Rdx, width);
        if (wide)
        {
            // SH-4 numbers the high word first, unlike a little-endian host load.
            Emitter.Shift(X64.Shift.RotateLeft, 32, Rax, Qword);
            Emitter.Shift(X64.Shift.RotateLeft, 32, Rdx, Qword);
        }

        var leftFallback = GuardFiniteOperand(Rax, width);
        var rightFallback = GuardFiniteOperand(Rdx, width);
        EmitSseRegister(0x66, 0x6e, 0, (int)Rax, wide);
        EmitSseRegister(0x66, 0x6e, 1, (int)Rdx, wide);
        EmitSseRegister(wide ? (byte)0x66 : (byte)0, 0x2e, 0, 1);
        return (leftFallback.Subnormal, leftFallback.NonFinite, rightFallback.Subnormal, rightFallback.NonFinite);
    }

    private (int Subnormal, int NonFinite) GuardFiniteOperand(X64.Register source, X64.Width width)
    {
        Emitter.Move(source, Rcx, width);
        Emitter.Shift(X64.Shift.Left, 1, Rcx, width);
        int zero = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.Shift(X64.Shift.Right, width == Qword ? (byte)53 : (byte)24, Rcx, width);
        int subnormal = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, width == Qword ? 0x7ff : 0xff, Rcx, Dword);
        int nonFinite = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.PatchJump(zero, Emitter.Position);
        return (subnormal, nonFinite);
    }

    private void Move(X64.Register target, uint value) => Emitter.MoveImmediate(value, target, Dword);
    private void Store(X64.Register address, uint value) => Emitter.StoreImmediate(unchecked((int)value), address, 0, Dword);
    private void MoveScalar(int target, int source) => EmitSseRegister(0xF3, 0x10, target, source);
    private void Call(nuint target) => Emitter.CallRelativeAddress(ExecutableStart, target);
    private void Jump(nuint target) => Emitter.JumpRelativeAddress(ExecutableStart, target);
    private static int SizeIndex(uint size) => size == 1 ? 0 : size == 2 ? 1 : size == 4 ? 2 : 3;

    private void Ready()
    {
        byte[] bytes = Emitter.ToArray();
        bytes.AsSpan().CopyTo(new Span<byte>((void*)WritableCode, bytes.Length));
    }
}

internal sealed partial class Sh4X64RegisterAllocator
{
    protected override partial void Preload(Sh4Register guestRegister, int hostRegister) =>
        _compiler.PreloadRegister(guestRegister, (X64.Register)hostRegister);
    protected override partial void WriteBack(Sh4Register guestRegister, int hostRegister) =>
        _compiler.WriteBackRegister(guestRegister, (X64.Register)hostRegister);
    protected override partial void PreloadFloat(Sh4Register guestRegister, int hostRegister) =>
        _compiler.PreloadFloat(guestRegister, hostRegister);
    protected override partial void WriteBackFloat(Sh4Register guestRegister, int hostRegister) =>
        _compiler.WriteBackFloat(guestRegister, hostRegister);
}

internal sealed unsafe partial class Sh4X64Recompiler : Sh4NativeBackend
{
    internal override Sh4RuntimeBlockInfo AllocateBlock() => new Sh4X64RuntimeBlockInfo(Sh4RecompilerDriver.Current.BlockManager);

    internal static Sh4X64Recompiler Instance { get; private set; } = null!;

    private Sh4Context _context = null!;
    private Sh4CodeBuffer? _codeBuffer;
    private Sh4X64BlockCompiler? _compiler;

    private Sh4X64Recompiler() => Current = this;

    internal static void RegisterBackend()
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
            Instance = new Sh4X64Recompiler();
    }

    internal override void Compile(Sh4RuntimeBlockInfo block, bool blockCheck, bool optimize)
    {
        Sh4CodeBuffer codeBuffer = _codeBuffer!;
        nuint start = codeBuffer.Current;
        uint size = codeBuffer.FreeSpace;
        Sh4VirtualMemory.SetJitExecutable(start, size, false);
        _compiler = new Sh4X64BlockCompiler(_context, codeBuffer);
        try
        {
            _compiler.Compile(block, blockCheck, optimize);
        }
        catch (X64.EmitterException exception)
        {
            Trace.TraceError($"Fatal xbyak error: {exception.Message}");
        }
        _compiler = null;
        Sh4VirtualMemory.SetJitExecutable(start, size, true);
    }

    internal override void Initialize(Sh4Context context, Sh4CodeBuffer codeBuffer)
    {
        _context = context;
        _codeBuffer = codeBuffer;
    }

    internal override void MainLoop(nuint controlBlock)
    {
        Sh4HostRuntime.Verify(MainLoopEntry != null, "::mainloop != nullptr");
        try
        {
            MainLoopEntry();
        }
        catch (Sh4InstructionException exception)
        {
            Trace.TraceError($"SH4ThrownException in mainloop code {(uint)exception.Event:x}");
            throw new InvalidOperationException("Fatal: Unhandled SH4 exception");
        }
    }

    internal override void CanonicalStart(Sh4ShilOpcode opcode) => _compiler!.CanonicalStart(opcode);

    internal override void CanonicalParameter(Sh4ShilOpcode opcode, Sh4ShilParameter parameter, Sh4CanonicalParameterType type) =>
        _compiler!.CanonicalParameter(opcode, parameter, type);

    internal override void CanonicalCall(Sh4ShilOpcode opcode, nuint function) => _compiler!.CanonicalCall(opcode, function);

    internal override void CanonicalFinish(Sh4ShilOpcode opcode) { }

    internal override bool Rewrite(ref Sh4HostContext context, nuint faultAddress)
    {
        if (_codeBuffer is not { } codeBuffer)
            return false;
        nuint returnAddress = *(nuint*)context.StackPointer - 5;
        if (returnAddress < codeBuffer.WritableBase || returnAddress >= codeBuffer.WritableBase + Sh4CodeBuffer.FullSize)
            return false;
        Sh4VirtualMemory.SetJitExecutable(returnAddress, 16, false);
        var compiler = new Sh4X64BlockCompiler(_context, codeBuffer, returnAddress);
        bool result = false;
        try
        {
            result = compiler.RewriteMemoryAccess(ref context);
        }
        catch (X64.EmitterException exception)
        {
            Trace.TraceError($"Fatal xbyak error: {exception.Message}");
        }
        Sh4VirtualMemory.SetJitExecutable(returnAddress, 16, true);
        return result;
    }

    internal override void HandleException(ref Sh4HostContext context) => context.ProgramCounter = (nuint)HandleExceptionEntry;

    internal override void Reset()
    {
        Unwinder.Clear();
        Sh4CodeBuffer codeBuffer = _codeBuffer!;
        nuint start = codeBuffer.Current;
        if (MainLoopEntry != null && (nuint)MainLoopEntry != start)
            return;
        uint size = codeBuffer.FreeSpace;
        Sh4VirtualMemory.SetJitExecutable(start, size, false);
        var compiler = new Sh4X64BlockCompiler(_context, codeBuffer);
        try
        {
            compiler.GenerateMainLoop();
        }
        catch (X64.EmitterException exception)
        {
            Trace.TraceError($"Fatal xbyak error: {exception.Message}");
        }
        Sh4VirtualMemory.SetJitExecutable(start, size, true);
    }
}
#endif
