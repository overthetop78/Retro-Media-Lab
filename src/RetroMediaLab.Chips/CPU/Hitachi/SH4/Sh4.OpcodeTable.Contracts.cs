namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal enum Sh4ExecutionUnit
{
    MT,
    EX,
    BR,
    LS,
    FE,
    CO,
}

[Flags]
internal enum Sh4OpcodeFlags : uint
{
    Normal = 0,
    ReadsPC = 1,
    WritesPC = 2,
    Delayslot = 4,
    WritesSR = 8,
    WritesFPSCR = 16,
    Invalid = 128,
    UsesFPU = 2048,
    FWritesFPSCR = UsesFPU | WritesFPSCR,
    ReadWritePC = ReadsPC | WritesPC,
    WritesSRRWPC = WritesSR | ReadsPC | WritesPC,
    Branch_dir = ReadWritePC,
    Branch_rel = ReadWritePC,
    Branch_dir_d = Delayslot | Branch_dir,
    Branch_rel_d = Delayslot | Branch_rel,
}

internal enum Sh4DecodeParameter
{
    PRM_PC_D8_x2,
    PRM_PC_D8_x4,
    PRM_ZERO,
    PRM_ONE,
    PRM_TWO,
    PRM_TWO_INV,
    PRM_ONE_F32,
    PRM_SIMM8,
    PRM_UIMM8,
    PRM_R0,
    PRM_RN,
    PRM_RM,
    PRM_FRN,
    PRM_FRN_SZ,
    PRM_FRM,
    PRM_FRM_SZ,
    PRM_FPN,
    PRM_FVN,
    PRM_FVM,
    PRM_XMTRX,
    PRM_FRM_FR0,
    PRM_FPUL,
    PRM_SR_T,
    PRM_SR_STATUS,
    PRM_SREG,
    PRM_CREG,
    PRM_RN_D4_x1,
    PRM_RN_D4_x2,
    PRM_RN_D4_x4,
    PRM_RN_R0,
    PRM_RM_R0,
    PRM_RM_D4_x1,
    PRM_RM_D4_x2,
    PRM_RM_D4_x4,
    PRM_GBR_D8_x1,
    PRM_GBR_D8_x2,
    PRM_GBR_D8_x4,
}

internal enum Sh4DecodeMode
{
    DM_ReadSRF,
    DM_BinaryOp,
    DM_UnaryOp,
    DM_ReadM,
    DM_WriteM,
    DM_fiprOp,
    DM_WriteTOp,
    DM_DT,
    DM_Shift,
    DM_Rot,
    DM_EXTOP,
    DM_MUL,
    DM_DIV0,
    DM_ADC,
    DM_NEGC,
}

internal sealed class Sh4OpcodeDescriptor(
    Action<Sh4Decoder, uint>? recompilerOpcode,
    Action<Sh4Interpreter, Sh4Context, uint>? interpreterOpcode,
    uint mask,
    uint value,
    Sh4OpcodeFlags flags,
    string? format,
    byte issueCycles,
    byte latencyCycles,
    Sh4ExecutionUnit unit,
    byte executionType,
    ulong decode,
    nuint nativeInterpreterOpcode)
{
    internal Action<Sh4Decoder, uint>? RecompilerOpcode { get; } = recompilerOpcode;
    internal readonly Action<Sh4Interpreter, Sh4Context, uint>? InterpreterOpcode = interpreterOpcode;
    internal nuint NativeInterpreterOpcode { get; } = nativeInterpreterOpcode;
    internal uint Mask { get; } = mask;
    internal uint Value { get; } = value;
    internal readonly byte IssueCycles = issueCycles;
    internal byte LatencyCycles { get; } = latencyCycles;
    internal readonly Sh4ExecutionUnit Unit = unit;
    internal readonly byte ExecutionType = executionType;
#if !SH4_STRICT_MODE
    internal readonly bool IsMemoryOperation = Sh4Cycles.IsMemoryExecutionType(executionType);
#endif
    internal ulong Decode { get; } = decode;

    internal bool SetsPc => (flags & Sh4OpcodeFlags.WritesPC) != 0;
    internal bool IsAlwaysIllegalInDelaySlot(ushort opcode) => (SetsPc && opcode != 0x001B)
        || (opcode & 0xF000) == 0xD000
        || (opcode & 0xF000) == 0x9000
        || (opcode & 0xFF00) == 0xC700
        || opcode is 0xFFFD or 0xFFFF;
    internal static bool IsPrivilegedOpcode(ushort opcode) => opcode is 0x001B or 0x002B or 0x0038
        || (opcode & 0xF0FF) is 0x0002 or 0x0022 or 0x0032 or 0x0042 or 0x003A or 0x00FA
            or 0x4003 or 0x4023 or 0x4033 or 0x4043 or 0x4032 or 0x40F2
            or 0x4007 or 0x4027 or 0x4037 or 0x4047 or 0x4036 or 0x40F6
            or 0x400E or 0x402E or 0x403E or 0x404E or 0x403A or 0x40FA
        || (opcode & 0xF08F) is 0x0082 or 0x4083 or 0x4087 or 0x408E;
    internal bool NeedPc => (flags & Sh4OpcodeFlags.ReadsPC) != 0;
    internal bool SetsSr => (flags & Sh4OpcodeFlags.WritesSR) != 0;
    internal bool SetsFpscr => (flags & Sh4OpcodeFlags.WritesFPSCR) != 0;
    internal readonly bool IsFloatingPoint = (flags & Sh4OpcodeFlags.UsesFPU) != 0;

    internal string Format { get; set; } = format!;

    internal string Disassemble(uint pc, ushort opcode, Sh4Context context) =>
        Sh4OpcodeTable.Disassemble(Format == "missing" ? $"?{opcode:X4}" : Format, pc, opcode, context);
}
