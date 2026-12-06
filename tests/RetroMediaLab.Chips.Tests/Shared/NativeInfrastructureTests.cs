using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.Tests.Shared;

public sealed class NativeInfrastructureTests
{
    [Fact]
    public void X64ZeroDisplacementsUseTheShortestValidBaseAndSibEncoding()
    {
        for (int baseNumber = 0; baseNumber < 16; baseNumber++)
        foreach (bool indexed in new[] { false, true })
        foreach (int displacement in new[] { 0, -128, 127, 128, -129 })
        {
            var emitter = new X64.Emitter();
            if (indexed) emitter.LoadIndexed((X64.Register)baseNumber, X64.Register.Rcx, 2, displacement, X64.Register.Rax, X64.Width.Dword);
            else emitter.Load((X64.Register)baseNumber, displacement, X64.Register.Rax, X64.Width.Dword);
            var expected = new List<byte>();
            if (baseNumber >= 8) expected.Add(0x41);
            expected.Add(0x8b);
            int b = baseNumber & 7;
            int mode = displacement == 0 && b != 5 ? 0 : displacement >= -128 && displacement <= 127 ? 1 : 2;
            expected.Add((byte)((mode << 6) | (indexed ? 4 : b)));
            if (indexed) expected.Add((byte)(0x88 | b));
            else if (b == 4) expected.Add(0x24);
            if (mode == 1) expected.Add(unchecked((byte)displacement));
            else if (mode == 2)
            {
                byte[] encoded = new byte[4];
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(encoded, displacement);
                expected.AddRange(encoded);
            }
            Assert.Equal(expected, emitter.ToArray());
        }
    }

    [Fact]
    public unsafe void X64CompactMemoryAccessExecutesWithTheSameResult()
    {
        if (!OperatingSystem.IsWindows() || Native.Platform.Architecture != Native.Architecture.X64) return;
        var emitter = new X64.Emitter();
        emitter.Load(X64.Register.Rcx, 0, X64.Register.Rax, X64.Width.Dword);
        emitter.BinaryLoad(X64.Arithmetic.Add, X64.Register.Rcx, 4, X64.Register.Rax, X64.Width.Dword);
        emitter.Store(X64.Register.Rax, X64.Register.Rcx, 0, X64.Width.Dword);
        emitter.Return();
        X64.CodeBuffer? memory = null;
        try
        {
            memory = X64.CodeBuffer.Create(emitter.ToArray());
            int* values = stackalloc int[2] { 17, 29 };
            Assert.Equal(46u, memory.Execute((nint)values, (nint)values));
            Assert.Equal(46, values[0]);
            Assert.Equal(29, values[1]);
        }
        finally { memory?.Dispose(); }
    }

    [Fact]
    public void ArrayPointerUnitStepsPreserveCheckedBoundsAndNegativeTemporaryPositions()
    {
        Assert.Throws<OverflowException>(static () =>
        {
            var p = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<byte>(Span<byte>.Empty, int.MaxValue);
            p++;
        });
        Assert.Throws<OverflowException>(static () =>
        {
            var p = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<byte>(Span<byte>.Empty, int.MinValue);
            p--;
        });
        var pointer = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<int>(new[] { 17, 29 });
        pointer--;
        pointer++;
        Assert.Equal(17, pointer[0]);
        pointer++;
        Assert.Equal(29, pointer[0]);
        pointer--;
        Assert.Equal(17, pointer[0]);
    }

    [Fact]
    public void X64FailedUnwindRemovalRemainsOwnedAndCanBeRetried()
    {
        if (!OperatingSystem.IsWindows() || Native.Platform.Architecture != Native.Architecture.X64) return;
        X64.CodeBuffer? buffer = null;
        nint table = 0;
        nint address = 0;
        bool tableRemoved = false;
        try
        {
            int pending = X64.CodeBuffer.PendingReleaseCount;
            buffer = X64.CodeBuffer.Create([0xc3], [1, 0, 0, 0]);
            address = buffer.DangerousGetHandle();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            table = (nint)typeof(X64.CodeBuffer).GetField("_functionTable", flags)!.GetValue(buffer)!;
            var allocation = (Native.ExecutableMemory)typeof(X64.CodeBuffer).GetField("_allocation", flags)!.GetValue(buffer)!;
            Assert.True(Windows.Unwind.Unregister(table));
            tableRemoved = true;
            buffer.Dispose();
            Assert.Equal(pending + 1, X64.CodeBuffer.PendingReleaseCount);
            Assert.Equal(0, X64.CodeBuffer.RetryPendingReleases());
            Assert.False(allocation.IsClosed);
            Windows.Unwind.Register(table, address);
            tableRemoved = false;
            Assert.Equal(1, X64.CodeBuffer.RetryPendingReleases());
            Assert.True(allocation.IsClosed);
            Assert.Equal(pending, X64.CodeBuffer.PendingReleaseCount);
        }
        finally
        {
            if (tableRemoved) Windows.Unwind.Register(table, address);
            buffer?.Dispose();
            X64.CodeBuffer.RetryPendingReleases();
        }
    }

    [Fact]
    public void Arm64StackAdjustmentsCoverAllAlignedUshortSizesAndValidatePairs()
    {
        for (int size = 0; size <= ushort.MaxValue; size += 16)
        foreach (bool subtract in new[] { false, true })
        {
            var emitter = new Arm64.Emitter();
            if (subtract) emitter.AllocateStack((ushort)size);
            else emitter.ReleaseStack((ushort)size);
            byte[] code = emitter.ToArray();
            Assert.InRange(code.Length, 4, 8);
            int total = 0;
            for (int offset = 0; offset < code.Length; offset += 4)
            {
                uint instruction = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(offset, 4));
                Assert.Equal(subtract ? 0xd10003ffu : 0x910003ffu, instruction & ~0x007ffc00u);
                total += (int)((instruction >> 10) & 4095) << ((instruction & 0x00400000) != 0 ? 12 : 0);
            }
            Assert.Equal(size, total);
        }
        var invalid = new Arm64.Emitter();
        Assert.Throws<ArgumentException>(() => invalid.AllocateStack(1));
        Assert.Throws<ArgumentException>(() => invalid.ReleaseStack(17));
        Assert.Throws<ArgumentException>(() => invalid.PopPair(Arm64.Register.X0, Arm64.Register.X0));
        Assert.Throws<ArgumentException>(() => invalid.PopPair(Arm64.Register.Zero, Arm64.Register.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => invalid.PushPair(Arm64.Register.Sp, Arm64.Register.X0));
        Assert.Throws<ArgumentOutOfRangeException>(() => invalid.PopPair(Arm64.Register.X0, Arm64.Register.Sp));
        Assert.Throws<ArgumentOutOfRangeException>(() => invalid.PushPair((Arm64.Register)255, Arm64.Register.X0));
        Assert.Equal(0, invalid.Position);
        invalid.PushPair(Arm64.Register.X0, Arm64.Register.X0);
        invalid.PopPair(Arm64.Register.X0, Arm64.Register.X1);
        Assert.Equal(new byte[] { 0xe0, 0x03, 0xbf, 0xa9, 0xe0, 0x07, 0xc1, 0xa8 }, invalid.ToArray());
    }

    [Fact]
    public void X64IndexedExtensionsEncodeEverySupportedWidth()
    {
        foreach (X64.Width source in Enum.GetValues<X64.Width>())
        foreach (X64.Width destination in Enum.GetValues<X64.Width>())
        foreach (bool signed in new[] { false, true })
        {
            var emitter = new X64.Emitter();
            if (source >= destination)
            {
                Assert.Throws<ArgumentException>(() => emitter.LoadExtendIndexed(X64.Register.Rax, X64.Register.Rcx, 4, 0, X64.Register.Rdx, source, destination, signed));
                Assert.Equal(0, emitter.Position);
                continue;
            }
            emitter.LoadExtendIndexed(X64.Register.Rax, X64.Register.Rcx, 4, 0, X64.Register.Rdx, source, destination, signed);
            var expected = new List<byte>();
            if (destination == X64.Width.Word) expected.Add(0x66);
            if (destination == X64.Width.Qword && (source != X64.Width.Dword || signed)) expected.Add(0x48);
            if (source == X64.Width.Dword) expected.Add(signed ? (byte)0x63 : (byte)0x8b);
            else
            {
                expected.Add(0x0f);
                expected.Add((byte)((signed ? 0xbe : 0xb6) | (source == X64.Width.Word ? 1 : 0)));
            }
            expected.AddRange(new byte[] { 0x14, 0x88 });
            Assert.Equal(expected, emitter.ToArray());
        }
        var invalid = new X64.Emitter();
        Assert.Throws<ArgumentException>(() => invalid.LoadExtendIndexed(X64.Register.Rax, X64.Register.Rcx, 1, 0, X64.Register.Rdx, X64.Width.Byte, (X64.Width)255, true));
        Assert.Equal(0, invalid.Position);
    }

    [Fact]
    public void X64RelativeAddressesValidateTheFinalEncodedDisplacement()
    {
        if (!Environment.Is64BitProcess) return;
        nuint start = unchecked((nuint)0x100000000UL);
        foreach (bool call in new[] { true, false })
        foreach (X64.Condition? condition in new X64.Condition?[] { null, X64.Condition.Zero })
        {
            if (call && condition.HasValue) continue;
            int length = call || condition is null ? 5 : 6;
            foreach (long relative in new[] { (long)int.MinValue, int.MaxValue })
            {
                var emitter = new X64.Emitter();
                emitter.Append([0x90]);
                nuint target = (nuint)((long)start + 1 + length + relative);
                if (call) emitter.CallRelativeAddress(start, target);
                else emitter.JumpRelativeAddress(start, target, condition);
                byte[] bytes = emitter.ToArray();
                Assert.Equal(length + 1, bytes.Length);
                Assert.Equal(relative, (long)System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(bytes.Length - 4)));
            }
            foreach (long relative in new[] { (long)int.MinValue - 1, (long)int.MaxValue + 1 })
            {
                var emitter = new X64.Emitter();
                nuint target = (nuint)((long)start + length + relative);
                Assert.Throws<X64.EmitterException>(() =>
                {
                    if (call) emitter.CallRelativeAddress(start, target);
                    else emitter.JumpRelativeAddress(start, target, condition);
                });
                Assert.Equal(0, emitter.Position);
            }
        }
        foreach (X64.Condition? condition in new X64.Condition?[] { null, X64.Condition.Zero })
        foreach (int relative in new[] { -128, 127 })
        {
            var emitter = new X64.Emitter();
            emitter.JumpRelativeAddress(start, (nuint)((long)start + 2 + relative), condition);
            Assert.Equal(new byte[] { condition is null ? (byte)0xeb : (byte)0x74, unchecked((byte)relative) }, emitter.ToArray());
        }
    }

    [Fact]
    public void CodeBufferGrowsAndWritesLittleEndianWithoutExposingUnusedCapacity()
    {
        var buffer = new Native.CodeBuffer(1);
        buffer.WriteByte(0xaa);
        buffer.WriteUInt16(0x1234);
        buffer.WriteUInt32(0x12345678);
        buffer.WriteUInt64(0x0102030405060708);
        buffer.Append([0xfe, 0xff]);
        Assert.Equal(17, buffer.Length);
        Assert.Equal(new byte[] { 0xaa, 0x34, 0x12, 0x78, 0x56, 0x34, 0x12, 8, 7, 6, 5, 4, 3, 2, 1, 0xfe, 0xff }, buffer.ToArray());
        buffer.PatchUInt32(3, 0xaabbccdd);
        Assert.Equal(new byte[] { 0xdd, 0xcc, 0xbb, 0xaa }, buffer.WrittenSpan.Slice(3, 4).ToArray());
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.PatchUInt32(14, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.PatchUInt32(-1, 0));
        Assert.Equal(17, buffer.Length);
    }

    [Fact]
    public void CodeBufferAppendSupportsItsOwnWrittenSpanAcrossGrowth()
    {
        var buffer = new Native.CodeBuffer(2);
        buffer.Append([1, 2]);
        buffer.Append(buffer.WrittenSpan);
        Assert.Equal(new byte[] { 1, 2, 1, 2 }, buffer.ToArray());
    }

    [Fact]
    public void PlatformSelectsTheProcessAbi()
    {
        string? expected = Environment.GetEnvironmentVariable("RML_NATIVE_TEST_ARCH");
        if (expected is not null) Assert.Equal(expected, Native.Platform.Architecture.ToString());
        if (OperatingSystem.IsWindows() && Environment.Is64BitProcess
            && System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X64)
        {
            Assert.Equal(Native.Architecture.X64, Native.Platform.Architecture);
            Assert.Equal(Native.CallingConvention.WindowsX64, Native.Platform.CallingConvention);
        }
    }
    [Fact]
    public unsafe void ExecutableMemoryPublishesOnceAndDefersReleaseDuringExecutionLease()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()) return;
        Native.ExecutableMemory? memory = null;
        bool borrowed = false;
        try
        {
            memory = Native.ExecutableMemory.Allocate(16);
            Assert.False(memory.IsExecutable);
            Assert.Throws<ArgumentOutOfRangeException>(() => memory.Write(16, [1]));
            // Return 42 on both x86 variants; ARM64 has its own instruction sequence.
            byte[] code = Native.Platform.Architecture == Native.Architecture.Arm64
                ? [0x40, 0x05, 0x80, 0x52, 0xc0, 0x03, 0x5f, 0xd6]
                : [0xb8, 42, 0, 0, 0, 0xc3];
            memory.Write(0, code);
            memory.Publish();
            memory.Publish();
            Assert.True(memory.IsExecutable);
            Assert.Throws<InvalidOperationException>(() => memory.Write(0, [0]));
            memory.DangerousAddRef(ref borrowed);
            nint entry = memory.Address;
            memory.Dispose();
            Assert.Equal(42, ((delegate* unmanaged[Cdecl]<int>)entry)());
        }
        finally
        {
            if (borrowed) memory!.DangerousRelease();
            memory?.Dispose();
        }
        Assert.True(memory!.IsClosed);
        Assert.Throws<ObjectDisposedException>(() => memory.Write(0, [0]));
    }

    [Fact]
    public void X64AppendPreservesBytesPositionsAndJumpFixups()
    {
        var emitter = new X64.Emitter();
        int jump = emitter.ReserveJump();
        emitter.Append([0x90, 0x90]);
        emitter.Append([]);
        emitter.PatchJump(jump, emitter.Position);
        emitter.Return();
        Assert.Equal(8, emitter.Position);
        Assert.Equal(new byte[] { 0xe9, 2, 0, 0, 0, 0x90, 0x90, 0xc3 }, emitter.ToArray());
    }

    [Fact]
    public void X86EncodesArithmeticMemoryStackSimdAndForwardLabels()
    {
        var e = new X86.Emitter();
        e.MoveImmediate(0x12345678, X86.Register.Eax);
        e.Binary(X86.Arithmetic.Add, X86.Register.Ecx, X86.Register.Eax);
        e.Load(X86.Register.Esp, 4, X86.Register.Edx);
        e.Store(X86.Register.Eax, X86.Register.Ebp, 0);
        e.LoadIndexed(X86.Register.Ebx, X86.Register.Esi, 4, 8, X86.Register.Edi);
        e.Push(X86.Register.Ebx); e.Pop(X86.Register.Ebx);
        e.AddSingle(1, 0); e.MultiplySingle(2, 0, scalar: false);
        e.LoadX87Single(X86.Register.Esp, 4);
        var end = e.CreateLabel(); e.Jump(end, X86.Condition.Zero);
        Assert.Throws<InvalidOperationException>(() => e.ToArray());
        e.Move(X86.Register.Eax, X86.Register.Edx); e.Mark(end); e.Return(8);
        Assert.Equal(new byte[] {
            0xb8,0x78,0x56,0x34,0x12, 0x01,0xc8, 0x8b,0x54,0x24,0x04,
            0x89,0x45,0x00, 0x8b,0x7c,0xb3,0x08, 0x53,0x5b,
            0xf3,0x0f,0x58,0xc1, 0x0f,0x59,0xc2, 0xd9,0x44,0x24,0x04,
            0x0f,0x84,0x02,0,0,0, 0x89,0xc2, 0xc2,0x08,0
        }, e.ToArray());
        Assert.Throws<ArgumentException>(() => e.Mark(end));
        Assert.Throws<ArgumentException>(() => new X86.Emitter().Jump(end));
    }

    [Fact]
    public void Arm64EncodesIntegerMemoryFloatingVectorAndStackInstructions()
    {
        var e = new Arm64.Emitter();
        e.MoveImmediate(42, Arm64.Register.X0, wide: false);
        e.Add(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X2);
        e.Subtract(Arm64.Register.X3, Arm64.Register.X4, Arm64.Register.X5, wide: false);
        e.And(Arm64.Register.X6, Arm64.Register.X7, Arm64.Register.X8);
        e.Load(Arm64.Register.Sp, 16, Arm64.Register.X9);
        e.Store(Arm64.Register.X9, Arm64.Register.X10, -8);
        e.AddSingle(1, 2, 0); e.MultiplyPackedSingle(1, 2, 0);
        e.LoadSingle(Arm64.Register.X1, 16, 0, packed: true);
        e.PushPair(Arm64.Register.X29, Arm64.Register.X30);
        e.PopPair(Arm64.Register.X29, Arm64.Register.X30); e.Return();
        uint[] expected = [0x52800540,0x8b010002,0x4b040065,0x8a0700c8,
            0xf9400be9,0xf81f8149,0x1e222820,0x6e22dc20,0x3dc00420,
            0xa9bf7bfd,0xa8c17bfd,0xd65f03c0];
        Assert.Equal(expected.Length * 4, e.Position);
        byte[] code = e.ToArray();
        for (int j = 0; j < expected.Length; j++)
            Assert.Equal(expected[j], System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(j * 4, 4)));
        Assert.Throws<ArgumentException>(() => e.AllocateStack(8));
        Assert.Throws<ArgumentOutOfRangeException>(() => e.Load(Arm64.Register.X0, 32768, Arm64.Register.X1));
    }

    [Fact]
    public void Arm64LabelsUseTheBranchInstructionAddressAndValidateOwnership()
    {
        var e = new Arm64.Emitter(); var start = e.CreateLabel(); var end = e.CreateLabel();
        e.Mark(start); e.Jump(end, Arm64.Condition.Equal);
        Assert.Throws<InvalidOperationException>(() => e.ToArray());
        e.MoveImmediate(42, Arm64.Register.X0, wide: false); e.Mark(end);
        e.Jump(start); e.Return();
        Assert.Equal(new byte[] { 0x40,0,0,0x54, 0x40,5,0x80,0x52, 0xfe,0xff,0xff,0x17, 0xc0,3,0x5f,0xd6 }, e.ToArray());
        Assert.Throws<ArgumentException>(() => e.Mark(start));
        Assert.Throws<ArgumentException>(() => new Arm64.Emitter().Jump(end));
    }

    [Fact]
    public void NativeAbisDescribeScalarArgumentsPreservationAndAlignedCalls()
    {
        Assert.Equal(1, Windows.X64.Abi.IntegerArgument(0).Register);
        Assert.Equal(9, Windows.X64.Abi.IntegerArgument(3).Register);
        Assert.Equal(40, Windows.X64.Abi.IntegerArgument(4).StackOffset);
        Assert.Equal(40, Windows.X64.Abi.CallStackBytes(0, 0));
        Assert.True(Windows.X64.Abi.IsPreserved(6));
        Assert.Equal(7, Linux.X64.Abi.IntegerArgument(0).Register);
        Assert.Equal(8, Linux.X64.Abi.IntegerArgument(6).StackOffset);
        Assert.False(Linux.X64.Abi.IsPreserved(6));
        Assert.Equal(4, Windows.X86.Abi.IntegerArgument(0).StackOffset);
        Assert.True(Windows.X86.Stdcall.CalleePopsArguments);
        Assert.False(Windows.X86.Abi.CalleePopsArguments);
        Assert.Equal(16, Linux.X86.Abi.StackAlignment);
        foreach (var abi in new[] { Windows.Arm64.Abi, Linux.Arm64.Abi })
        {
            Assert.Equal(7, abi.IntegerArgument(7).Register);
            Assert.Equal(0, abi.IntegerArgument(8).StackOffset);
            Assert.Equal(64, abi.PreservedVectorBits);
            Assert.Equal(30, abi.LinkRegister);
            Assert.True(abi.IsPreserved(19));
        }
        foreach (var abi in new[] { Windows.X86.Abi, Windows.X64.Abi, Windows.Arm64.Abi, Linux.X86.Abi, Linux.X64.Abi, Linux.Arm64.Abi })
            for (int used = 0; used < 64; used += abi.PointerBytes)
                for (int arguments = 0; arguments < 10; arguments++)
                    Assert.Equal(0, (abi.ReturnAddressBytes - used - abi.CallStackBytes(arguments, used)) & (abi.StackAlignment - 1));
    }

    [Fact]
    public void X64ScalarAndPackedSseEncodeExtendedRegisters()
    {
        var e = new X64.Emitter(); e.AddSingle(9, 8); e.MultiplySingle(2, 1, scalar: false);
        Assert.Equal(new byte[] { 0xf3,0x45,0x0f,0x58,0xc1,0x0f,0x59,0xca }, e.ToArray());
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    private static int DoubleArgument(int value) => value * 2;

    [Fact]
    public unsafe void X86ExecutesStackArgumentsAndManagedCallbackOnX86()
    {
        if (Native.Platform.Architecture != Native.Architecture.X86) return;
        var e = new X86.Emitter();
        e.Push(X86.Register.Ebx);
        e.Load(X86.Register.Esp, 8, X86.Register.Ebx);
        e.Move(X86.Register.Ebx, X86.Register.Eax);
        e.Push(X86.Register.Eax);
        e.MoveImmediate((uint)(delegate* unmanaged[Cdecl]<int, int>)&DoubleArgument, X86.Register.Eax);
        e.CallRegister(X86.Register.Eax); e.ReleaseStack(4);
        e.Load(X86.Register.Esp, 12, X86.Register.Edx);
        e.Binary(X86.Arithmetic.Add, X86.Register.Edx, X86.Register.Eax);
        e.Pop(X86.Register.Ebx); e.Return();
        Native.ExecutableMemory? memory = null; bool borrowed = false;
        try
        {
            memory = Native.ExecutableMemory.Allocate(e.Position);
            memory.Write(0, e.WrittenSpan); memory.Publish(); memory.DangerousAddRef(ref borrowed);
            Assert.Equal(17, ((delegate* unmanaged[Cdecl]<int,int,int>)memory.Address)(6,5));
        }
        finally { if (borrowed) memory!.DangerousRelease(); memory?.Dispose(); }
    }

    [Fact]
    public unsafe void X64ExecutesManagedCallbackWithAlignedShadowSpace()
    {
        if (!OperatingSystem.IsWindows() || Native.Platform.Architecture != Native.Architecture.X64) return;
        var e = new X64.Emitter();
        e.AllocateStack(40);
        e.MoveImmediate((long)(delegate* unmanaged[Cdecl]<int,int>)&DoubleArgument, X64.Register.Rax, X64.Width.Qword);
        e.CallRegister(X64.Register.Rax); e.ReleaseStack(40); e.Return();
        X64.CodeBuffer? memory = null; bool borrowed = false;
        try
        {
            memory = X64.CodeBuffer.Create(e.ToArray(), [1,4,1,0,4,0x42,0,0]);
            memory.DangerousAddRef(ref borrowed);
            Assert.Equal(12, ((delegate* unmanaged[Cdecl]<int,int>)memory.DangerousGetHandle())(6));
        }
        finally { if (borrowed) memory!.DangerousRelease(); memory?.Dispose(); }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct DwarfBases { internal nint Text, Data, Function; }

    [System.Runtime.InteropServices.DllImport("libgcc_s.so.1", EntryPoint = "_Unwind_Find_FDE")]
    private static extern nint FindDwarfFrame(nint pc, out DwarfBases bases);

    [Fact]
    public unsafe void LinuxDwarfRegistrationOwnsTheFrameAndUnregistersBeforeRelease()
    {
        if (!OperatingSystem.IsLinux() || Native.Platform.Architecture != Native.Architecture.X64) return;
        Native.ExecutableMemory? code = null;
        Linux.Unwind? registration = null;
        bool borrowed = false;
        try
        {
            code = Native.ExecutableMemory.Allocate(6);
            code.Write(0, [0xb8,42,0,0,0,0xc3]); code.Publish();
            // DWARF CIE v1, absolute FDE address, CFA=RSP+8, RIP at CFA-8.
            var frame = new byte[52];
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(frame, 20);
            new byte[] { 1,0,1,0x78,16,0x0c,7,8,0x90,1 }.CopyTo(frame,8);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(24),20);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(28),28);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(32),unchecked((ulong)code.Address));
            System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(40),6);
            Assert.Throws<ArgumentException>(() => Linux.Unwind.Register(code, [1,0,0,0]));
            registration = Linux.Unwind.Register(code, frame);
            Assert.Equal(registration.DangerousGetHandle() + 24, FindDwarfFrame(code.Address, out var bases));
            Assert.Equal(code.Address, bases.Function);
            code.DangerousAddRef(ref borrowed);
            nint entry = code.Address;
            code.Dispose();
            Assert.Equal(42, ((delegate* unmanaged[Cdecl]<int>)entry)());
            registration.Dispose(); registration = null;
            Assert.Equal(0, FindDwarfFrame(entry, out _));
        }
        finally
        {
            registration?.Dispose();
            if (borrowed) code!.DangerousRelease();
            code?.Dispose();
        }
    }

    [Fact]
    public void ArrayPointerPreservesViewsCopiesAndRejectsWrappingIndices()
    {
        var values = new uint[] { 10,20,30,40 };
        var pointer = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<uint>(values);
        var copy = pointer + 2;
        Assert.Equal(30u, copy[0]); Assert.Equal(10u, pointer[0]);
        Assert.Equal(20u, copy[-1]); copy[0] = 31;
        Assert.Equal(31u, values[2]);
        Assert.Equal(2, copy - pointer); Assert.True(pointer < copy);
        Assert.True((copy - 2).Same(pointer));
        bool rejected = false;
        try { _ = pointer[0x40000000]; } catch (OverflowException) { rejected = true; }
        Assert.True(rejected);
        rejected = false;
        try { _ = pointer[-1]; } catch (ArgumentOutOfRangeException) { rejected = true; }
        Assert.True(rejected);
        rejected = false;
        try { _ = pointer + 0x40000000; } catch (OverflowException) { rejected = true; }
        Assert.True(rejected);
        byte[] bytes = [1,2,3,4];
        var byteView = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<byte>(bytes,1);
        Assert.Equal(bytes.AsMemory(1), byteView.Memory);
        Assert.Equal(3, byteView.Bytes(3).Length);
        Assert.Equal((ushort)0x0302, byteView.Cast<ushort>()[0]);
    }

    [Fact]
    public void ArrayPointerRejectsRawViewsOfManagedReferences()
    {
        bool rejected = false;
        try { var pointer = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<object>(new object[1]); }
        catch (InvalidOperationException) { rejected = true; }
        Assert.True(rejected);
    }

    [Fact]
    public void BytePageMapSharesMemoryAndNotifiesOnlyChangedMappings()
    {
        var pages = new Memory<byte>[2]; int changes = 0;
        var map = new RetroMediaLab.Chips.Common.Memory.BytePageMap(pages, () => changes++);
        byte[] bytes = [1,2,3,4];
        map[0] = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<byte>(bytes,1);
        Assert.Equal(bytes.AsMemory(1),pages[0]); Assert.Equal(1,changes);
        map[0] = new RetroMediaLab.Chips.Common.Memory.ArrayPointer<byte>(bytes,1);
        Assert.Equal(1,changes); map[0][0]=42; Assert.Equal(42,bytes[1]);
        map[0] = default; Assert.True(pages[0].IsEmpty); Assert.Equal(2,changes);
    }

    [Fact]
    public void Register16HasTwoBytesAndPreservesTheOtherHalf()
    {
        Assert.Equal(2,System.Runtime.InteropServices.Marshal.SizeOf<RetroMediaLab.Chips.Common.Registers.Register16>());
        RetroMediaLab.Chips.Common.Registers.Register16 register = (ushort)0xabcd;
        Assert.Equal(0xcd,register.Low); Assert.Equal(0xab,register.High);
        register.Low=0x12; Assert.Equal((ushort)0xab12,register.Word);
        register.High=0x34; Assert.Equal((ushort)0x3412,(ushort)register);
    }

}
