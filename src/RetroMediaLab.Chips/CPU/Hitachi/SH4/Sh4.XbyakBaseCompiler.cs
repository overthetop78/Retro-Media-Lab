using System.Buffers.Binary;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4ShilOperation;
using static X64.Register;
using static X64.Width;

#if !SH4_DYNAREC_NONE
internal abstract unsafe class Sh4XbyakBaseCompiler
{
    protected Sh4XbyakBaseCompiler(Sh4Context context, Sh4CodeBuffer codeBuffer, bool archX64 = true)
        : this(context, codeBuffer, codeBuffer.Current, archX64)
    {
    }

    protected Sh4XbyakBaseCompiler(Sh4Context context, Sh4CodeBuffer codeBuffer, nuint writableCode, bool archX64)
    {
        Context = context;
        CodeBuffer = codeBuffer;
        WritableCode = writableCode;
        ArchX64 = archX64;
        Emitter = new X64.Emitter();
    }

    protected Sh4Context Context { get; }
    protected Sh4CodeBuffer CodeBuffer { get; }
    protected nuint WritableCode { get; }
    protected bool ArchX64 { get; }
    private bool AllocateFloat64 => ArchX64 && OperatingSystem.IsWindows();
    protected X64.Emitter Emitter { get; }
    protected abstract Sh4SsaRegisterAllocator Allocator { get; }

    private void GenerateBinaryOperation(Sh4ShilOpcode operation, X64.Arithmetic instruction)
    {
        X64.Register destination = MapRegister(operation.Destination);
        Sh4ShilParameter right = operation.Source2;
        if (Allocator.MapGeneral(operation.Destination) != Allocator.MapGeneral(operation.Source1))
        {
            if (operation.Source2.IsRegister && Allocator.MapGeneral(operation.Destination) == Allocator.MapGeneral(operation.Source2))
            {
                if (operation.Operation == shop_sub)
                {
                    Emitter.Unary(X64.Unary.Negate, destination, Dword);
                    Emitter.Binary(X64.Arithmetic.Add, MapRegister(operation.Source1), destination, Dword);
                    return;
                }
                right = operation.Source1;
            }
            else
            {
                Emitter.Move(MapRegister(operation.Source1), destination, Dword);
            }
        }

        if (operation.Source2.IsImmediate)
        {
            Emitter.MoveImmediate(operation.Source2.Immediate, Rcx, Dword);
            Emitter.Binary(instruction, Rcx, destination, Dword);
        }
        else
        {
            Emitter.Binary(instruction, MapRegister(right), destination, Dword);
        }
    }

    private void GenerateBinaryFloatOperation(Sh4ShilOpcode operation, byte instruction)
    {
        int destination = MapXRegister(operation.Destination);
        Sh4ShilParameter right = operation.Source2;
        if (Allocator.MapFloat(operation.Destination) != Allocator.MapFloat(operation.Source1))
        {
            if (operation.Source2.IsRegister && Allocator.MapFloat(operation.Destination) == Allocator.MapFloat(operation.Source2))
            {
                if (operation.Operation is shop_fsub or shop_fdiv)
                {
                    MoveFloatRegister(0, MapXRegister(operation.Source2));
                    MoveFloatRegister(destination, MapXRegister(operation.Source1));
                    EmitSseRegister(0xF3, instruction, destination, 0);
                    return;
                }
                right = operation.Source1;
            }
            else
            {
                MoveFloatRegister(destination, MapXRegister(operation.Source1));
            }
        }

        if (operation.Source2.IsImmediate)
        {
            Emitter.MoveImmediate(operation.Source2.Immediate, Rax, Dword);
            MoveGeneralToFloat(0, Rax);
            EmitSseRegister(0xF3, instruction, destination, 0);
        }
        else
        {
            EmitSseRegister(0xF3, instruction, destination, MapXRegister(right));
        }
    }

    protected bool GenerateBaseOpcode(Sh4ShilOpcode operation)
    {
        Sh4ShilParameter destinationParameter = operation.Destination;
        Sh4ShilParameter firstParameter = operation.Source1;
        Sh4ShilParameter secondParameter = operation.Source2;
        switch (operation.Operation)
        {
            case shop_jcond:
            case shop_jdyn:
            {
                X64.Register destination = MapRegister(destinationParameter);
                if (firstParameter.IsImmediate)
                {
                    if (secondParameter.IsImmediate)
                        Emitter.MoveImmediate(unchecked(firstParameter.Immediate + secondParameter.Immediate), destination, Dword);
                    else
                    {
                        Emitter.MoveImmediate(firstParameter.Immediate, destination, Dword);
                        Sh4HostRuntime.Verify(secondParameter.IsNull);
                    }
                }
                else
                {
                    X64.Register source = MapRegister(firstParameter);
                    if (source != destination)
                        Emitter.Move(source, destination, Dword);
                    if (secondParameter.IsImmediate)
                        Emitter.BinaryImmediate(X64.Arithmetic.Add, unchecked((int)secondParameter.Immediate), destination, Dword);
                }
                break;
            }
            case shop_mov32:
                Sh4HostRuntime.Verify(destinationParameter.IsRegister);
                Sh4HostRuntime.Verify(firstParameter.IsRegister || firstParameter.IsImmediate);
                if (Allocator.IsFloatAllocated(destinationParameter))
                    ShilParameterToHostRegister(firstParameter, MapXRegister(destinationParameter));
                else
                    ShilParameterToHostRegister(firstParameter, MapRegister(destinationParameter));
                break;
            case shop_swaplb:
                CopyFirstOperand(destinationParameter, firstParameter);
                Emitter.Shift(X64.Shift.RotateRight, 8, MapRegister(destinationParameter), Word);
                break;
            case shop_neg:
                CopyFirstOperand(destinationParameter, firstParameter);
                Emitter.Unary(X64.Unary.Negate, MapRegister(destinationParameter), Dword);
                break;
            case shop_not:
                CopyFirstOperand(destinationParameter, firstParameter);
                Emitter.Unary(X64.Unary.Complement, MapRegister(destinationParameter), Dword);
                break;
            case shop_and:
                GenerateBinaryOperation(operation, X64.Arithmetic.And);
                break;
            case shop_or:
                GenerateBinaryOperation(operation, X64.Arithmetic.Or);
                break;
            case shop_xor:
                GenerateBinaryOperation(operation, X64.Arithmetic.Xor);
                break;
            case shop_add:
                GenerateBinaryOperation(operation, X64.Arithmetic.Add);
                break;
            case shop_sub:
                GenerateBinaryOperation(operation, X64.Arithmetic.Subtract);
                break;
            case shop_shl:
                GenerateShift(operation, X64.Shift.Left);
                break;
            case shop_shr:
                GenerateShift(operation, X64.Shift.Right);
                break;
            case shop_sar:
                GenerateShift(operation, X64.Shift.ArithmeticRight);
                break;
            case shop_ror:
                GenerateShift(operation, X64.Shift.RotateRight);
                break;
            case shop_adc:
            {
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, 1, MapRegister(operation.Source3), Dword);
                X64.Register destination = MapRegister(operation.Destination);
                X64.Register right = default;
                if (operation.Source2.IsRegister)
                {
                    right = MapRegister(operation.Source2);
                    if (Allocator.MapGeneral(operation.Destination) == Allocator.MapGeneral(operation.Source2))
                    {
                        Emitter.Move(right, Rcx, Dword);
                        right = Rcx;
                    }
                }
                if (operation.Source1.IsImmediate)
                    Emitter.MoveImmediate(operation.Source1.Immediate, destination, Dword);
                else if (Allocator.MapGeneral(operation.Destination) != Allocator.MapGeneral(operation.Source1))
                    Emitter.Move(MapRegister(operation.Source1), destination, Dword);
                Emitter.Append([0xF5]);
                if (operation.Source2.IsRegister)
                    Emitter.Binary(X64.Arithmetic.AddCarry, right, destination, Dword);
                else
                    Emitter.BinaryImmediate(X64.Arithmetic.AddCarry, unchecked((int)operation.Source2.Immediate), destination, Dword);
                EmitCarryFlag(MapRegister(operation.Destination2), X64.Condition.Carry);
                break;
            }
            case shop_rocr:
            case shop_rocl:
            {
                X64.Register destination = MapRegister(destinationParameter);
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, 1, MapRegister(secondParameter), Dword);
                if (firstParameter.IsImmediate)
                    Emitter.MoveImmediate(firstParameter.Immediate, destination, Dword);
                else if (Allocator.MapGeneral(destinationParameter) != Allocator.MapGeneral(firstParameter))
                    Emitter.Move(MapRegister(firstParameter), destination, Dword);
                Emitter.Append([0xF5]);
                Emitter.Shift(operation.Operation == shop_rocr ? X64.Shift.RotateCarryRight : X64.Shift.RotateCarryLeft,
                    1, destination, Dword);
                Emitter.SetCondition(X64.Condition.Carry, Rax);
                Emitter.MoveExtend(Rax, MapRegister(operation.Destination2), Byte, Dword, signed: false);
                break;
            }
            case shop_shld:
            case shop_shad:
            {
                if (operation.Source2.IsRegister)
                    Emitter.Move(MapRegister(operation.Source2), Rcx, Dword);
                else
                    Emitter.MoveImmediate(operation.Source2.Immediate, Rcx, Dword);
                X64.Register destination = MapRegister(operation.Destination);
                if (operation.Source1.IsImmediate)
                    Emitter.MoveImmediate(operation.Source1.Immediate, destination, Dword);
                else if (Allocator.MapGeneral(operation.Destination) != Allocator.MapGeneral(operation.Source1))
                    Emitter.Move(MapRegister(operation.Source1), destination, Dword);

                Emitter.BinaryImmediate(X64.Arithmetic.Compare, 0, Rcx, Dword);
                int negative = Emitter.ReserveShortJump(X64.Condition.Sign);
                Emitter.ShiftByCl(X64.Shift.Left, destination, Dword);
                int exitAfterLeft = Emitter.ReserveShortJump();

                Emitter.PatchShortJump(negative, Emitter.Position);
                Emitter.TestImmediate(0x1F, Rcx, Dword);
                int nonZero = Emitter.ReserveShortJump(X64.Condition.NotZero);
                bool logical = operation.Operation == shop_shld;
                if (logical)
                    Emitter.Binary(X64.Arithmetic.Xor, destination, destination, Dword);
                else
                    Emitter.Shift(X64.Shift.ArithmeticRight, 31, destination, Dword);
                int exitAfterZero = Emitter.ReserveShortJump();

                Emitter.PatchShortJump(nonZero, Emitter.Position);
                Emitter.Unary(X64.Unary.Negate, Rcx, Dword);
                Emitter.ShiftByCl(logical ? X64.Shift.Right : X64.Shift.ArithmeticRight, destination, Dword);
                Emitter.PatchShortJump(exitAfterLeft, Emitter.Position);
                Emitter.PatchShortJump(exitAfterZero, Emitter.Position);
                break;
            }
            case shop_test:
            case shop_seteq:
            case shop_setge:
            case shop_setgt:
            case shop_setae:
            case shop_setab:
            {
                X64.Register first = MapRegister(operation.Source1);
                Sh4ShilParameter second = operation.Source2;
                if (operation.Operation == shop_test)
                {
                    if (second.IsImmediate)
                        Emitter.TestImmediate(unchecked((int)second.Immediate), first, Dword);
                    else
                        Emitter.Test(MapRegister(second), first, Dword);
                }
                else if (second.IsImmediate)
                {
                    Emitter.BinaryImmediate(X64.Arithmetic.Compare, unchecked((int)second.Immediate), first, Dword);
                }
                else
                {
                    Emitter.Binary(X64.Arithmetic.Compare, MapRegister(second), first, Dword);
                }

                switch (operation.Operation)
                {
                    case shop_test:
                    case shop_seteq:
                        Emitter.SetCondition(X64.Condition.Zero, Rax);
                        break;
                    case shop_setge:
                        Emitter.SetCondition(X64.Condition.GreaterOrEqual, Rax);
                        break;
                    case shop_setgt:
                        Emitter.SetCondition(X64.Condition.Greater, Rax);
                        break;
                    case shop_setae:
                        Emitter.SetCondition(X64.Condition.NoCarry, Rax);
                        break;
                    case shop_setab:
                        Emitter.SetCondition(X64.Condition.Above, Rax);
                        break;
                    default:
                        Sh4HostRuntime.Die("invalid case");
                        break;
                }
                Emitter.MoveExtend(Rax, MapRegister(operation.Destination), Byte, Dword, signed: false);
                break;
            }
            case shop_setpeq:
            {
                Emitter.Move(MapRegister(operation.Source1), Rcx, Dword);
                if (operation.Source2.IsInteger32)
                    Emitter.Binary(X64.Arithmetic.Xor, MapRegister(operation.Source2), Rcx, Dword);
                else
                    Emitter.BinaryImmediate(X64.Arithmetic.Xor, unchecked((int)operation.Source2.Immediate), Rcx, Dword);
                X64.Register destination = MapRegister(operation.Destination);
                Emitter.MoveImmediate(1, destination, Dword);
                Emitter.TestImmediate(unchecked((int)0xFF000000), Rcx, Dword);
                int highMatch = Emitter.ReserveShortJump(X64.Condition.Zero);
                Emitter.TestImmediate(0x00FF0000, Rcx, Dword);
                int highMiddleMatch = Emitter.ReserveShortJump(X64.Condition.Zero);
                Emitter.TestImmediate(0x0000FF00, Rcx, Dword);
                int lowMiddleMatch = Emitter.ReserveShortJump(X64.Condition.Zero);
                Emitter.Binary(X64.Arithmetic.Xor, destination, destination, Dword);
                Emitter.Test(Rcx, Rcx, Byte);
                EmitCarryFlag(destination, X64.Condition.Zero);
                Emitter.PatchShortJump(highMatch, Emitter.Position);
                Emitter.PatchShortJump(highMiddleMatch, Emitter.Position);
                Emitter.PatchShortJump(lowMiddleMatch, Emitter.Position);
                break;
            }
            case shop_mul_u16:
                Emitter.MoveExtend(MapRegister(firstParameter), Rax, Word, Dword, signed: false);
                if (secondParameter.IsRegister)
                    Emitter.MoveExtend(MapRegister(secondParameter), Rcx, Word, Dword, signed: false);
                else
                    Emitter.MoveImmediate(secondParameter.Immediate & 0xFFFF, Rcx, Dword);
                Emitter.Unary(X64.Unary.Multiply, Rcx, Dword);
                Emitter.Move(Rax, MapRegister(destinationParameter), Dword);
                break;

            case shop_mul_s16:
                Emitter.MoveExtend(MapRegister(firstParameter), Rax, Word, Dword, signed: true);
                if (secondParameter.IsRegister)
                    Emitter.MoveExtend(MapRegister(secondParameter), Rcx, Word, Dword, signed: true);
                else
                    Emitter.MoveImmediate(unchecked((short)secondParameter.Immediate), Rcx, Dword);
                Emitter.Unary(X64.Unary.Multiply, Rcx, Dword);
                Emitter.Move(Rax, MapRegister(destinationParameter), Dword);
                break;

            case shop_mul_i32:
                Emitter.Move(MapRegister(firstParameter), Rax, Dword);
                if (secondParameter.IsRegister)
                {
                    Emitter.Unary(X64.Unary.Multiply, MapRegister(secondParameter), Dword);
                }
                else
                {
                    Emitter.MoveImmediate(secondParameter.Immediate, Rcx, Dword);
                    Emitter.Unary(X64.Unary.Multiply, Rcx, Dword);
                }
                Emitter.Move(Rax, MapRegister(destinationParameter), Dword);
                break;

            case shop_mul_u64:
                Emitter.Move(MapRegister(firstParameter), Rax, Dword);
                if (secondParameter.IsRegister)
                    Emitter.Move(MapRegister(secondParameter), Rdx, Dword);
                else
                    Emitter.MoveImmediate(secondParameter.Immediate, Rdx, Dword);
                if (ArchX64)
                {
#if !XBYAK32
                    Emitter.Unary(X64.Unary.Multiply, Rdx, Qword);
                    Emitter.Move(Rax, MapRegister(destinationParameter), Dword);
                    Emitter.Shift(X64.Shift.Right, 32, Rax, Qword);
                    Emitter.Move(Rax, MapRegister(operation.Destination2), Dword);
#endif
                }
                else
                {
                    Emitter.Unary(X64.Unary.Multiply, Rdx, Dword);
                    Emitter.Move(Rax, MapRegister(destinationParameter), Dword);
                    Emitter.Move(Rdx, MapRegister(operation.Destination2), Dword);
                }
                break;
            case shop_ext_s8:
                Emitter.Move(MapRegister(firstParameter), Rax, Dword);
                Emitter.MoveExtend(Rax, MapRegister(destinationParameter), Byte, Dword, signed: true);
                break;
            case shop_ext_s16:
                Emitter.MoveExtend(MapRegister(firstParameter), MapRegister(destinationParameter), Word, Dword, signed: true);
                break;
            case shop_xtrct:
            {
                X64.Register destination = MapRegister(operation.Destination);
                X64.Register first = Rcx;
                if (operation.Source1.IsRegister)
                    first = MapRegister(operation.Source1);
                else
                    Emitter.MoveImmediate(operation.Source1.Immediate, first, Dword);
                X64.Register second = Rax;
                if (operation.Source2.IsRegister)
                    second = MapRegister(operation.Source2);
                else
                    Emitter.MoveImmediate(operation.Source2.Immediate, second, Dword);
                if (first == second)
                {
                    if (destination != first)
                        Emitter.Move(first, destination, Dword);
                    Emitter.Shift(X64.Shift.RotateRight, 16, destination, Dword);
                    break;
                }
                if (destination == second)
                {
                    Emitter.Shift(X64.Shift.Left, 16, destination, Dword);
                    Emitter.Move(first, Rax, Dword);
                    Emitter.Shift(X64.Shift.Right, 16, Rax, Dword);
                    Emitter.Binary(X64.Arithmetic.Or, Rax, destination, Dword);
                    break;
                }
                else if (destination != first)
                {
                    Emitter.Move(first, destination, Dword);
                }
                Emitter.Shift(X64.Shift.Right, 16, destination, Dword);
                Emitter.Move(second, Rax, Dword);
                Emitter.Shift(X64.Shift.Left, 16, Rax, Dword);
                Emitter.Binary(X64.Arithmetic.Or, Rax, destination, Dword);
                break;
            }
            case shop_fadd:
                GenerateBinaryFloatOperation(operation, 0x58);
                break;
            case shop_fsub:
                GenerateBinaryFloatOperation(operation, 0x5C);
                break;
            case shop_fmul:
                GenerateBinaryFloatOperation(operation, 0x59);
                break;
            case shop_fdiv:
                GenerateBinaryFloatOperation(operation, 0x5E);
                break;
            case shop_fabs:
                MoveFloatToGeneral(Rax, MapXRegister(firstParameter));
                Emitter.BinaryImmediate(X64.Arithmetic.And, 0x7FFFFFFF, Rax, Dword);
                MoveGeneralToFloat(MapXRegister(destinationParameter), Rax);
                break;

            case shop_fneg:
                MoveFloatToGeneral(Rax, MapXRegister(firstParameter));
                Emitter.BinaryImmediate(X64.Arithmetic.Xor, unchecked((int)0x80000000), Rax, Dword);
                MoveGeneralToFloat(MapXRegister(destinationParameter), Rax);
                break;
            case shop_fsqrt:
                EmitSseRegister(0xF3, 0x51, MapXRegister(destinationParameter), MapXRegister(firstParameter));
                break;
            case shop_fmac:
            {
                int first = MapXRegister(operation.Source1);
                int second = MapXRegister(operation.Source2);
                int third = MapXRegister(operation.Source3);
                int destination = MapXRegister(operation.Destination);
                if (destination == second)
                {
                    MoveFloatRegister(1, second);
                    second = 1;
                }
                if (destination == third)
                {
                    MoveFloatRegister(2, third);
                    third = 2;
                }
                if (operation.Source1.IsImmediate)
                {
                    Emitter.MoveImmediate(operation.Source1.Immediate, Rax, Dword);
                    MoveGeneralToFloat(destination, Rax);
                }
                else if (destination != first)
                {
                    MoveFloatRegister(destination, first);
                }
                MoveFloatRegister(0, second);
                EmitSseRegister(0xF3, 0x59, 0, third);
                EmitSseRegister(0xF3, 0x58, destination, 0);
                break;
            }
            case shop_fsrra:
            {
                EmitSseRegister(0xF3, 0x51, 0, MapXRegister(operation.Source1));
                if (ArchX64)
                {
                    Emitter.MoveImmediate(0x3F800000, Rax, Dword);
                    MoveGeneralToFloat(MapXRegister(operation.Destination), Rax);
                }
                else
                {
                    fixed (float* address = Rom.One)
                        EmitAbsoluteSse(0x10, MapXRegister(operation.Destination), (uint)address);
                }
                EmitSseRegister(0xF3, 0x5E, MapXRegister(operation.Destination), 0);
                break;
            }
            case shop_fsetgt:
            case shop_fseteq:
            {
                EmitSseRegister(0, 0x2E, MapXRegister(operation.Source1), MapXRegister(operation.Source2));
                if (operation.Operation == shop_fsetgt)
                {
                    Emitter.SetCondition(X64.Condition.Above, Rax);
                }
                else
                {
#if __FAST_MATH__
                    Emitter.SetCondition(X64.Condition.Zero, Rax);
#else
                    Emitter.MoveImmediate(0, Rdx, Dword);
                    Emitter.SetCondition(X64.Condition.NoParity, Rax);
                    Emitter.Append([0x0F, 0x45, 0xC2]);
#endif
                }
                Emitter.MoveExtend(Rax, MapRegister(operation.Destination), Byte, Dword, signed: false);
                break;
            }
            case shop_fsca:
            {
                if (operation.Source1.IsImmediate)
                    Emitter.MoveImmediate(operation.Source1.Immediate & 0xFFFF, Rax, Dword);
                else
                    Emitter.MoveExtend(MapRegister(operation.Source1), Rax, Word, Dword, signed: false);

                Sh4ShilParameter destination = operation.Destination;
                float* table = (float*)Sh4FscaTable.NativeAddress;
                if (ArchX64)
                {
#if !XBYAK32
                    Emitter.MoveImmediate((long)table, Rcx, Qword);
                    Emitter.LoadIndexed(Rcx, Rax, 3, 0, Rcx, Qword);
                    if (!AllocateFloat64)
                    {
                        Emitter.MoveImmediate((long)destination.GetRegisterPointer(Context), Rdx, Qword);
                        Emitter.Store(Rcx, Rdx, 0, Qword);
                    }
                    else
                    {
                        MoveGeneralToFloat(MapXRegister(destination, 0), Rcx);
                        Emitter.Shift(X64.Shift.Right, 32, Rcx, Qword);
                        MoveGeneralToFloat(MapXRegister(destination, 1), Rcx);
                    }
#endif
                }
                else
                {
                    if (AllocateFloat64)
                    {
                        EmitAbsoluteSse(0x10, MapXRegister(destination, 0), (uint)table, indexed: true);
                        EmitAbsoluteSse(0x10, MapXRegister(destination, 1), (uint)(table + 1), indexed: true);
                    }
                    else
                    {
                        Sh4HostRuntime.Verify(!Allocator.IsAllocated(destination));
                        EmitAbsoluteInteger(0x8B, Rcx, (uint)table, indexed: true);
                        EmitAbsoluteInteger(0x8B, Rdx, (uint)(table + 1), indexed: true);
                        EmitAbsoluteInteger(0x89, Rcx, (uint)destination.GetRegisterPointer(Context));
                        EmitAbsoluteInteger(0x89, Rdx, (uint)(destination.GetRegisterPointer(Context) + 1));
                    }
                }
                break;
            }
            case shop_cvt_f2i_t:
            {
                X64.Register destination = MapRegister(operation.Destination);
                EmitSseRegister(0xF3, 0x2C, (int)Rdx, MapXRegister(operation.Source1));
                Emitter.MoveImmediate(0x7FFFFFFF, destination, Dword);
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, 0x7FFFFF80, Rdx, Dword);
                int aboveMax = Emitter.ReserveShortJump(X64.Condition.Greater);
                Emitter.Move(Rdx, destination, Dword);
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, unchecked((int)0x80000000), destination, Dword);
                int regular = Emitter.ReserveShortJump(X64.Condition.NotZero);
                Emitter.Binary(X64.Arithmetic.Xor, Rax, Rax, Dword);
                EmitSseRegister(0x66, 0xEF, 0, 0);
                EmitSseRegister(0, 0x2E, MapXRegister(operation.Source1), 0);
                Emitter.SetCondition(X64.Condition.Carry, Rax);
                Emitter.BinaryImmediate(X64.Arithmetic.Add, 0x7FFFFFFF, Rax, Dword);
                Emitter.Move(Rax, destination, Dword);
                Emitter.PatchShortJump(aboveMax, Emitter.Position);
                Emitter.PatchShortJump(regular, Emitter.Position);
                break;
            }
            case shop_cvt_i2f_n:
            case shop_cvt_i2f_z:
                EmitSseRegister(0xF3, 0x2A, MapXRegister(destinationParameter), (int)MapRegister(firstParameter));
                break;
            default:
                return false;
        }
        return true;
    }

    private void CopyFirstOperand(Sh4ShilParameter result, Sh4ShilParameter first)
    {
        if (Allocator.MapGeneral(result) != Allocator.MapGeneral(first))
            Emitter.Move(MapRegister(first), MapRegister(result), Dword);
    }

    private void GenerateShift(Sh4ShilOpcode operation, X64.Shift shift)
    {
        CopyFirstOperand(operation.Destination, operation.Source1);
        if (operation.Source2.IsImmediate)
            Emitter.Shift(shift, (byte)operation.Source2.Immediate, MapRegister(operation.Destination), Dword);
        else
            Sh4HostRuntime.Die("Unsupported operand");
    }

    private void EmitCarryFlag(X64.Register destination, X64.Condition condition)
    {
        if ((int)destination >= 4 && !ArchX64)
        {
            Emitter.SetCondition(condition, Rax);
            Emitter.MoveExtend(Rax, destination, Byte, Dword, signed: false);
        }
        else
        {
            Emitter.SetCondition(condition, destination);
        }
    }

    private static class Rom
    {
        internal static readonly float[] One = CreateOne();

        private static float[] CreateOne()
        {
            float[] value = GC.AllocateUninitializedArray<float>(1, pinned: true);
            value[0] = 1;
            return value;
        }

    }

    protected void EmitSseRegister(byte prefix, byte opcode, int destination, int source, bool wide = false)
    {
        EmitSsePrefix(prefix, destination, source, wide);
        Emitter.Append([0x0F, opcode, (byte)(0xC0 | (destination & 7) << 3 | (source & 7))]);
    }

    private void EmitSsePrefix(byte prefix, int reg, int rm, bool wide = false)
    {
        if (prefix != 0)
            Emitter.Append([prefix]);
        int rex = 0x40 | (wide ? 8 : 0) | (reg >> 3 << 2) | (rm >> 3);
        if (rex != 0x40)
            Emitter.Append([(byte)rex]);
    }

    protected int GeneratePrecisionConversion(uint opcode)
    {
        bool narrow = (opcode & 0xff) == 0xbd;
        X64.Register cpu = ArchX64 ? R15 : Rcx;
        if (!ArchX64)
            Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
        int fpscr = (int)Sh4ContextLayout.Fpscr;
        int fpul = (int)Sh4ContextLayout.Fpul;
        int high = (int)Sh4ContextLayout.FloatingRegisters + (int)((opcode >> 8) & 14) * 4;
        Emitter.TestMemoryImmediate(1 << 19, cpu, fpscr, Dword);
        int illegal = Emitter.ReserveJump(X64.Condition.Zero);
        int enabled = -1;
        if (narrow)
        {
            Emitter.TestMemoryImmediate(7 << 7, cpu, fpscr, Dword);
            enabled = Emitter.ReserveJump(X64.Condition.NotZero);
        }
        int exponentMask = narrow ? 0x7ff00000 : 0x7f800000;
        Emitter.Load(cpu, narrow ? high : fpul, Rax, Dword);
        MoveGeneralToFloat(0, Rax);
        Emitter.BinaryImmediate(X64.Arithmetic.And, exponentMask, Rax, Dword);
        int tiny = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, exponentMask, Rax, Dword);
        int nonfinite = Emitter.ReserveJump(X64.Condition.Zero);
        if (narrow)
        {
            Emitter.Load(cpu, high + 4, Rax, Dword);
            MoveGeneralToFloat(1, Rax);
            EmitSseRegister(0x66, 0x62, 1, 0);
            EmitScalarInstructionWithStatus(0xf2, 0x5a, 1); // CVTSD2SS
            if (!ArchX64)
                Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
            MoveFloatToGeneral(Rax, 0);
            Emitter.Store(Rax, cpu, fpul, Dword);
        }
        else
        {
            EmitSseRegister(0xf3, 0x5a, 0, 0); // CVTSS2SD is exact for every normal binary32.
            Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), cpu, fpscr, Dword);
            MoveFloatToGeneral(Rax, 0);
            Emitter.Store(Rax, cpu, high + 4, Dword);
            EmitSseRegister(0, 0xc6, 0, 0);
            Emitter.Append([0x55]);
            MoveFloatToGeneral(Rax, 0);
            Emitter.Store(Rax, cpu, high, Dword);
        }
        int done = Emitter.ReserveJump();
        Emitter.PatchJump(illegal, Emitter.Position);
        Emitter.PatchJump(tiny, Emitter.Position);
        Emitter.PatchJump(nonfinite, Emitter.Position);
        if (narrow)
            Emitter.PatchJump(enabled, Emitter.Position);
        return done;
    }

    protected int GenerateTypedFloating(Sh4ShilOpcode operation)
    {
        bool fused = operation.Operation == shop_fmac;
        if (fused && (!Fma.IsSupported || Sh4Configuration.RollbackEnabled))
            return -1;
        bool wide = operation.DoublePrecision;
        bool compare = operation.Operation is shop_fseteq or shop_fsetgt;
        bool toInteger = operation.Operation == shop_cvt_f2i_t;
        bool fromInteger = operation.Operation is shop_cvt_i2f_n or shop_cvt_i2f_z;
        bool squareRoot = operation.Operation == shop_fsqrt;
        bool reciprocalRoot = operation.Operation == shop_fsrra;
        X64.Register cpu = ArchX64 ? R15 : Rcx;
        if (!ArchX64)
            Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
        var exceptional = new List<int>();
        if (!compare && !toInteger)
        {
            Emitter.TestMemoryImmediate((reciprocalRoot ? 1 : 7) << 7, cpu, (int)Sh4ContextLayout.Fpscr, Dword);
            exceptional.Add(Emitter.ReserveJump(X64.Condition.NotZero));
        }
        if (fromInteger)
        {
            Emitter.Move(MapRegister(operation.Source1), Rdx, Dword);
            // Conversion is exact in double precision; single precision publishes I.
            if (wide)
            {
                EmitSseRegister(0xf2, 0x2a, 0, (int)Rdx);
                ClearFloatingCause();
            }
            else
            {
                Emitter.Move(Rdx, Rcx, Dword);
                EmitScalarInstructionWithStatus(0xf3, 0x2a, (int)Rcx);
            }
        }
        else
        {
            LoadTypedFloatingOperand(operation.Source1, 0);
            GuardTypedFloatingOperand(0, wide, exceptional, allowZero: !reciprocalRoot);
            if (!squareRoot && !reciprocalRoot && !toInteger)
            {
                LoadTypedFloatingOperand(operation.Source2, 1);
                GuardTypedFloatingOperand(1, wide, exceptional, allowZero: operation.Operation != shop_fdiv);
            }
            if (fused)
            {
                LoadTypedFloatingOperand(operation.Source3, 2);
                GuardTypedFloatingOperand(2, false, exceptional);
            }
            if (compare)
            {
                EmitSseRegister(wide ? (byte)0x66 : (byte)0, 0x2e, 0, 1);
                Emitter.SetCondition(operation.Operation == shop_fsetgt ? X64.Condition.Above : X64.Condition.Zero, Rax);
                Emitter.MoveExtend(Rax, MapRegister(operation.Destination), Byte, Dword, signed: false);
                ClearFloatingCause();
            }
            else if (toInteger)
            {
                if (!ArchX64)
                    Emitter.Push(Rax);
                Emitter.StoreMxcsr(Rsp, 0);
                EmitSseRegister(wide ? (byte)0xf2 : (byte)0xf3, 0x2c, (int)Rax, 0);
                Emitter.LoadMxcsr(Rsp, 0);
                if (!ArchX64)
                    Emitter.Pop(Rdx);
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, int.MinValue, Rax, Dword);
                exceptional.Add(Emitter.ReserveJump(X64.Condition.Zero));
                Emitter.Move(Rax, MapRegister(operation.Destination), Dword);
                ClearFloatingCause();
            }
            else
            {
                if (squareRoot || reciprocalRoot)
                {
                    // Sign is in the high word for PR=1.
                    ReadTypedFloatingHighWord(0, wide);
                    Emitter.Test(Rax, Rax, Dword);
                    exceptional.Add(Emitter.ReserveJump(X64.Condition.Sign));
                }
                if (reciprocalRoot)
                {
                    EmitSseRegister(0xf3, 0x51, 1, 0);
                    Emitter.MoveImmediate(0x3f800000, Rax, Dword);
                    MoveGeneralToFloat(0, Rax);
                    EmitSseRegister(0xf3, 0x5e, 0, 1);
                    ClearFloatingCause();
                    X64.Register statusBase = ArchX64 ? R15 : Rcx;
                    Emitter.BinaryMemoryImmediate(X64.Arithmetic.Or, (1 << 12) | (1 << 2), statusBase,
                        (int)Sh4ContextLayout.Fpscr, Dword);
                }
                else if (fused)
                    EmitScalarInstructionWithStatus(0xf3, 0, 0, fused: true);
                else
                    EmitScalarWithStatus(wide, squareRoot, operation.GuestOpcode);
            }
        }
        if (!compare && !toInteger)
            StoreTypedFloatingResult(operation.Destination);
        int done = Emitter.ReserveJump();
        foreach (int jump in exceptional)
            Emitter.PatchJump(jump, Emitter.Position);
        return done;
    }

    private void ClearFloatingCause()
    {
        X64.Register cpu = ArchX64 ? R15 : Rcx;
        if (!ArchX64)
            Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), cpu, (int)Sh4ContextLayout.Fpscr, Dword);
    }

    private void LoadTypedFloatingOperand(Sh4ShilParameter source, int scratch)
    {
        if (Allocator.IsFloatAllocated(source))
        {
            MoveFloatRegister(scratch, MapXRegister(source, source.IsFloat64 ? 1 : 0));
            if (source.IsFloat64)
                EmitSseRegister(0x66, 0x62, scratch, MapXRegister(source, 0));
        }
        else
        {
            // The x86 allocator has no paired allocation. Preserve high-word-first layout.
            Emitter.MoveImmediate((long)(Context.NativeAddress + source.GetRegisterOffset()), Rcx, ArchX64 ? Qword : Dword);
            EmitSseMemory(0x10, scratch, Rcx, 0, source.IsFloat64 ? (byte)0xf2 : (byte)0xf3);
            if (source.IsFloat64)
            {
                EmitSseRegister(0x66, 0x70, scratch, scratch);
                Emitter.Append([0xb1]);
            }
        }
    }

    private void ReadTypedFloatingHighWord(int scratch, bool wide)
    {
        if (wide)
        {
            EmitSseRegister(0x66, 0x70, scratch, scratch);
            Emitter.Append([0xb1]);
        }
        MoveFloatToGeneral(Rax, scratch);
        if (wide)
        {
            EmitSseRegister(0x66, 0x70, scratch, scratch);
            Emitter.Append([0xb1]);
        }
    }

    private void GuardTypedFloatingOperand(int scratch, bool wide, List<int> exceptional, bool allowZero = true)
    {
        ReadTypedFloatingHighWord(scratch, wide);
        int mask = wide ? 0x7ff00000 : 0x7f800000;
        Emitter.BinaryImmediate(X64.Arithmetic.And, mask, Rax, Dword);
        int zero = -1;
        if (allowZero)
        {
            int normal = Emitter.ReserveJump(X64.Condition.NotZero);
            ReadTypedFloatingHighWord(scratch, wide);
            Emitter.BinaryImmediate(X64.Arithmetic.And, int.MaxValue, Rax, Dword);
            if (wide)
            {
                MoveFloatToGeneral(Rdx, scratch);
                Emitter.Binary(X64.Arithmetic.Or, Rdx, Rax, Dword);
            }
            exceptional.Add(Emitter.ReserveJump(X64.Condition.NotZero));
            zero = Emitter.ReserveJump();
            Emitter.PatchJump(normal, Emitter.Position);
        }
        else
            exceptional.Add(Emitter.ReserveJump(X64.Condition.Zero));
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, mask, Rax, Dword);
        exceptional.Add(Emitter.ReserveJump(X64.Condition.Zero));
        if (zero >= 0)
            Emitter.PatchJump(zero, Emitter.Position);
    }

    private void StoreTypedFloatingResult(Sh4ShilParameter destination)
    {
        if (Allocator.IsFloatAllocated(destination))
        {
            MoveFloatRegister(MapXRegister(destination, destination.IsFloat64 ? 1 : 0), 0);
            if (destination.IsFloat64)
            {
                EmitSseRegister(0x66, 0x70, 0, 0);
                Emitter.Append([0x55]);
                MoveFloatRegister(MapXRegister(destination, 0), 0);
            }
        }
        else
        {
            Emitter.MoveImmediate((long)(Context.NativeAddress + destination.GetRegisterOffset()), Rcx, ArchX64 ? Qword : Dword);
            StoreFloat(0, Rcx, destination.IsFloat64 ? 4 : 0);
            if (destination.IsFloat64)
            {
                EmitSseRegister(0x66, 0x70, 0, 0);
                Emitter.Append([0x55]);
                StoreFloat(0, Rcx, 0);
            }
        }
    }

    protected int GenerateTruncateToInteger(uint opcode)
    {
        X64.Register cpu = ArchX64 ? R15 : Rcx;
        if (!ArchX64)
        {
            Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
            Emitter.Push(Rax);
        }
        Emitter.StoreMxcsr(Rsp, 0);
        int n = (int)((opcode >> 8) & 15);
        int file = (int)Sh4ContextLayout.FloatingRegisters;
        int fpscr = (int)Sh4ContextLayout.Fpscr;
        Emitter.TestMemoryImmediate(1 << 19, cpu, fpscr, Dword);
        int wide = Emitter.ReserveJump(X64.Condition.NotZero);
        Emitter.Load(cpu, file + n * 4, Rax, Dword);
        MoveGeneralToFloat(0, Rax);
        EmitSseRegister(0xf3, 0x2c, (int)Rax, 0);
        int converted = Emitter.ReserveJump();
        Emitter.PatchJump(wide, Emitter.Position);
        int high = file + (n & ~1) * 4;
        Emitter.Load(cpu, high + 4, Rax, Dword);
        MoveGeneralToFloat(0, Rax);
        Emitter.Load(cpu, high, Rax, Dword);
        MoveGeneralToFloat(1, Rax);
        EmitSseRegister(0x66, 0x62, 0, 1);
        EmitSseRegister(0xf2, 0x2c, (int)Rax, 0);
        Emitter.PatchJump(converted, Emitter.Position);
        Emitter.LoadMxcsr(Rsp, 0);
        if (!ArchX64)
            Emitter.Pop(Rdx);
        // SSE uses INT_MIN both for a valid result and for every invalid conversion.
        Emitter.BinaryImmediate(X64.Arithmetic.Compare, int.MinValue, Rax, Dword);
        int ambiguous = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), cpu, fpscr, Dword);
        Emitter.Store(Rax, cpu, (int)Sh4ContextLayout.Fpul, Dword);
        int done = Emitter.ReserveJump();
        Emitter.PatchJump(ambiguous, Emitter.Position);
        return done;
    }

    protected int GenerateIntegerConversion(uint opcode)
    {
        X64.Register cpu = ArchX64 ? R15 : Rcx;
        if (!ArchX64)
            Emitter.MoveImmediate((long)Context.NativeAddress, cpu, Dword);
        int fpscr = (int)Sh4ContextLayout.Fpscr;
        int n = (int)((opcode >> 8) & 15);
        int file = (int)Sh4ContextLayout.FloatingRegisters;
        Emitter.TestMemoryImmediate(1 << 7, cpu, fpscr, Dword);
        int enabled = Emitter.ReserveJump(X64.Condition.NotZero);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), cpu, fpscr, Dword);
        Emitter.Load(cpu, (int)Sh4ContextLayout.Fpul, Rdx, Dword);
        Emitter.TestMemoryImmediate(1 << 19, cpu, fpscr, Dword);
        int wide = Emitter.ReserveJump(X64.Condition.NotZero);

        if (!ArchX64)
            Emitter.Push(Rax);
        Emitter.StoreMxcsr(Rsp, 0);
        EmitSseRegister(0xf3, 0x2a, 0, (int)Rdx); // CVTSI2SS
        EmitSseRegister(0xf3, 0x2c, (int)Rax, 0); // CVTTSS2SI
        Emitter.LoadMxcsr(Rsp, 0);
        // CVTTSS2SI returns INT_MIN for +2^31, which differs from every positive input.
        Emitter.Binary(X64.Arithmetic.Compare, Rdx, Rax, Dword);
        if (!ArchX64)
            Emitter.Pop(Rdx);
        int exact = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Or, (1 << 12) | (1 << 2), cpu, fpscr, Dword);
        Emitter.PatchJump(exact, Emitter.Position);
        MoveFloatToGeneral(Rax, 0);
        Emitter.Store(Rax, cpu, file + n * 4, Dword);
        int singleDone = Emitter.ReserveJump();

        Emitter.PatchJump(wide, Emitter.Position);
        EmitSseRegister(0xf2, 0x2a, 0, (int)Rdx); // CVTSI2SD is exact for every Int32.
        int destination = file + (n & ~1) * 4;
        MoveFloatToGeneral(Rax, 0);
        Emitter.Store(Rax, cpu, destination + 4, Dword);
        EmitSseRegister(0, 0xc6, 0, 0);
        Emitter.Append([0x55]);
        MoveFloatToGeneral(Rax, 0);
        Emitter.Store(Rax, cpu, destination, Dword);
        Emitter.PatchJump(singleDone, Emitter.Position);
        int done = Emitter.ReserveJump();
        Emitter.PatchJump(enabled, Emitter.Position);
        return done;
    }

    protected void EmitScalarWithStatus(bool wide, bool squareRoot, uint opcode)
    {
        byte instruction = (opcode & 15) switch
        {
            0 => 0x58, // ADD
            1 => 0x5c, // SUB
            2 => 0x59, // MUL
            3 => 0x5e, // DIV
            _ when squareRoot => 0x51,
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        EmitScalarInstructionWithStatus(wide ? (byte)0xf2 : (byte)0xf3, instruction, squareRoot ? 0 : 1);
    }

    private void EmitScalarInstructionWithStatus(byte prefix, byte instruction, int source, bool fused = false)
    {
        if (ArchX64 && OperatingSystem.IsWindows())
        {
            // Windows x64 makes MXCSR[0:5] volatile. Preserve every control bit,
            // clear only status before this operation and publish its own causes.
            Emitter.StoreMxcsr(Rsp, 0);
            Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~0x3f, Rsp, 0, Dword);
            Emitter.LoadMxcsr(Rsp, 0);
            if (fused)
                Emitter.FusedMultiplyAdd231ScalarSingle(0, 1, 2);
            else
                EmitSseRegister(prefix, instruction, 0, source);
            Emitter.StoreMxcsr(Rsp, 0);
            Emitter.Load(Rsp, 0, Rdx, Dword);
        }
        else
        {
            // The x64 block prologue reserves at least eight bytes. No call uses this space here.
            if (!ArchX64)
            {
                Emitter.Push(Rax);
                Emitter.Push(Rax);
            }
            Emitter.StoreMxcsr(Rsp, 0);
            Emitter.Load(Rsp, 0, Rax, Dword);
            Emitter.BinaryImmediate(X64.Arithmetic.And, ~0x3f, Rax, Dword);
            Emitter.Store(Rax, Rsp, 4, Dword);
            Emitter.LoadMxcsr(Rsp, 4);
            if (fused)
                Emitter.FusedMultiplyAdd231ScalarSingle(0, 1, 2);
            else
                EmitSseRegister(prefix, instruction, 0, source);
            Emitter.StoreMxcsr(Rsp, 4);
            Emitter.Load(Rsp, 4, Rdx, Dword);
            Emitter.LoadMxcsr(Rsp, 0);
            if (!ArchX64)
            {
                Emitter.Pop(Rax);
                Emitter.Pop(Rax);
            }
        }

        X64.Register statusBase = ArchX64 ? R15 : Rcx;
        int offset = ArchX64 ? (int)Sh4ContextLayout.Fpscr : 0;
        if (!ArchX64)
            Emitter.MoveImmediate((long)(Context.NativeAddress + Sh4ContextLayout.Fpscr), Rcx, Dword);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.And, ~(0x3f << 12), statusBase, offset, Dword);
        // Normal inputs can only raise precision, underflow, or overflow.
        Emitter.BinaryImmediate(X64.Arithmetic.And, 0x38, Rdx, Dword);
        int exact = Emitter.ReserveJump(X64.Condition.Zero);
        EmitArithmeticFlag(5, Sh4FpuCause.Inexact, statusBase, offset);
        EmitArithmeticFlag(4, Sh4FpuCause.Underflow, statusBase, offset);
        EmitArithmeticFlag(3, Sh4FpuCause.Overflow, statusBase, offset);
        Emitter.PatchJump(exact, Emitter.Position);
    }

    private void EmitArithmeticFlag(int hostBit, Sh4FpuCause cause, X64.Register statusBase, int offset)
    {
        Emitter.Move(Rdx, Rax, Dword);
        Emitter.BinaryImmediate(X64.Arithmetic.And, 1 << hostBit, Rax, Dword);
        int clear = Emitter.ReserveJump(X64.Condition.Zero);
        Emitter.BinaryMemoryImmediate(X64.Arithmetic.Or, ((int)cause << 12) | ((int)cause << 2), statusBase, offset, Dword);
        Emitter.PatchJump(clear, Emitter.Position);
    }

    protected void MoveFloatRegister(int target, int source) => EmitSseRegister(0xF3, 0x10, target, source);
    protected void MoveGeneralToFloat(int target, X64.Register source) => EmitSseRegister(0x66, 0x6E, target, (int)source);
    protected void MoveFloatToGeneral(X64.Register target, int source) => EmitSseRegister(0x66, 0x7E, source, (int)target);
    protected void LoadFloat(int target, X64.Register address, int offset) => EmitSseMemory(0x10, target, address, offset);
    protected void StoreFloat(int source, X64.Register address, int offset) => EmitSseMemory(0x11, source, address, offset);

    private void EmitSseMemory(byte opcode, int xmm, X64.Register address, int offset, byte prefix = 0xf3)
    {
        int register = (int)address;
        EmitSsePrefix(prefix, xmm, register);
        int rm = register & 7;
        int displacementMode = offset == 0 && rm != 5
            ? 0
            : offset is >= sbyte.MinValue and <= sbyte.MaxValue ? 1 : 2;
        Emitter.Append([0x0F, opcode, (byte)(displacementMode << 6 | (xmm & 7) << 3 | rm)]);
        if (rm == 4)
            Emitter.Append([0x24]);
        if (displacementMode == 1)
            Emitter.Append([unchecked((byte)offset)]);
        else if (displacementMode == 2)
            EmitUInt32(unchecked((uint)offset));
    }

    private void EmitAbsoluteInteger(byte opcode, X64.Register register, uint address, bool indexed = false)
    {
        Emitter.Append([opcode]);
        EmitAbsoluteAddress((int)register, address, indexed);
    }

    private void EmitAbsoluteSse(byte opcode, int xmm, uint address, bool indexed = false)
    {
        Emitter.Append([0xF3, 0x0F, opcode]);
        EmitAbsoluteAddress(xmm, address, indexed);
    }

    private void EmitAbsoluteAddress(int register, uint address, bool indexed)
    {
        Emitter.Append([(byte)((register & 7) << 3 | (indexed ? 4 : 5))]);
        if (indexed)
            Emitter.Append([0xC5]);
        EmitUInt32(address);
    }

    private void EmitUInt32(uint value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        Emitter.Append(bytes);
    }

    private readonly record struct HostRegister(X64.Register Integer, X64.Width Width, int Float, bool IsFloat);

    protected void ShilParameterToHostRegister(Sh4ShilParameter parameter, X64.Register target, X64.Width width = Dword) =>
        ShilParameterToHostRegister(parameter, new HostRegister(target, width, 0, false));

    protected void ShilParameterToHostRegister(Sh4ShilParameter parameter, int xmm) =>
        ShilParameterToHostRegister(parameter, new HostRegister(default, default, xmm, true));

    private void ShilParameterToHostRegister(Sh4ShilParameter parameter, HostRegister target)
    {
        if (parameter.IsImmediate)
        {
            if (!target.IsFloat)
            {
                Emitter.MoveImmediate(parameter.Immediate, target.Integer, target.Width);
            }
            else
            {
                Emitter.MoveImmediate(parameter.Immediate, Rax, Dword);
                MoveGeneralToFloat(target.Float, Rax);
            }
        }
        else if (parameter.IsRegister)
        {
            if (Allocator.IsFloatAllocated(parameter))
            {
                if (parameter.IsFloat32 || parameter.IsFloat64)
                {
                    int source = MapXRegister(parameter, 0);
                    if (!target.IsFloat)
                        MoveFloatToGeneral(target.Integer, source);
                    else if (target.Float != source)
                        MoveFloatRegister(target.Float, source);
#if !XBYAK32
                    if (ArchX64 && parameter.IsFloat64)
                    {
                        source = MapXRegister(parameter, 1);
                        Sh4HostRuntime.Verify(target.IsFloat || target.Integer != Rax || target.Width != Qword);
                        MoveFloatToGeneral(Rax, source);
                        Emitter.Shift(X64.Shift.Left, 32, Rax, Qword);
                        if (target.IsFloat || target.Width != Qword)
                            throw new X64.EmitterException("bad combination");
                        Emitter.Binary(X64.Arithmetic.Or, Rax, target.Integer, Qword);
                    }
#endif
                }
                else
                {
                    Sh4HostRuntime.Verify(!target.IsFloat);
                    if (ArchX64)
                    {
#if !XBYAK32
                        Emitter.MoveImmediate((long)parameter.GetRegisterPointer(Context), Rax, Qword);
                        Emitter.Load(Rax, 0, target.Integer, Dword);
#endif
                    }
                    else
                    {
                        EmitAbsoluteInteger(0x8B, target.Integer, (uint)parameter.GetRegisterPointer(Context));
                    }
                }
            }
            else if (Allocator.IsGeneralAllocated(parameter))
            {
                X64.Register source = MapRegister(parameter);
                if (target.IsFloat)
                    MoveGeneralToFloat(target.Float, source);
                else if (target.Integer != source || target.Width != Dword)
                    Emitter.Move(source, target.Integer, Dword);
            }
            else
            {
                if (ArchX64)
                {
#if !XBYAK32
                    Emitter.MoveImmediate((long)parameter.GetRegisterPointer(Context), Rax, Qword);
                    if (!target.IsFloat)
                        Emitter.Load(Rax, 0, target.Integer, Dword);
                    else
                        LoadFloat(target.Float, Rax, 0);
#endif
                }
                else
                {
                    if (!target.IsFloat)
                        EmitAbsoluteInteger(0x8B, target.Integer, (uint)parameter.GetRegisterPointer(Context));
                    else
                        EmitAbsoluteSse(0x10, target.Float, (uint)parameter.GetRegisterPointer(Context));
                }
            }
        }
        else
        {
            Sh4HostRuntime.Verify(parameter.IsNull);
        }
    }

    protected void HostRegisterToShilParameter(Sh4ShilParameter parameter, X64.Register source, X64.Width width = Dword) =>
        HostRegisterToShilParameter(parameter, new HostRegister(source, width, 0, false));

    protected void HostRegisterToShilParameter(Sh4ShilParameter parameter, int xmm) =>
        HostRegisterToShilParameter(parameter, new HostRegister(default, default, xmm, true));

    private void HostRegisterToShilParameter(Sh4ShilParameter parameter, HostRegister source)
    {
        if (Allocator.IsGeneralAllocated(parameter))
        {
            X64.Register target = MapRegister(parameter);
            if (!source.IsFloat)
                Emitter.Move(source.Integer, target, Dword);
            else
                MoveFloatToGeneral(target, source.Float);
        }
        else if (Allocator.IsFloatAllocated(parameter))
        {
            int target = MapXRegister(parameter, 0);
            if (!source.IsFloat)
                MoveGeneralToFloat(target, source.Integer);
            else if (source.Float != target)
                MoveFloatRegister(target, source.Float);
#if !XBYAK32
            if (ArchX64 && parameter.IsFloat64)
            {
                target = MapXRegister(parameter, 1);
                if (source.IsFloat)
                    throw new X64.EmitterException("bad combination");
                Emitter.Shift(X64.Shift.Right, 32, source.Integer, source.Width);
                MoveGeneralToFloat(target, source.Integer);
            }
#endif
        }
        else
        {
            if (ArchX64)
            {
#if !XBYAK32
                Emitter.MoveImmediate((long)parameter.GetRegisterPointer(Context), Rax, Qword);
                if (!source.IsFloat)
                    Emitter.Store(source.Integer, Rax, 0, Dword);
                else
                    StoreFloat(source.Float, Rax, 0);
#endif
            }
            else
            {
                if (!source.IsFloat)
                    EmitAbsoluteInteger(0x89, source.Integer, (uint)parameter.GetRegisterPointer(Context));
                else
                    EmitAbsoluteSse(0x11, source.Float, (uint)parameter.GetRegisterPointer(Context));
            }
        }
    }

    protected abstract X64.Register MapRegister(Sh4ShilParameter parameter);

    protected abstract int MapXRegister(Sh4ShilParameter parameter, int index = 0);
}
#endif
