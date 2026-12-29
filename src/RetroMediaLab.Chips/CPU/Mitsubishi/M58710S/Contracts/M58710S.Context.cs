namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Contracts;

/// <summary>État architectural du processeur, sans référence au bus ou à une machine.</summary>
public readonly record struct M58710SContext(byte A, byte B, byte C, byte D, byte E, byte H, byte L, byte Flags,
    ushort ProgramCounter, ushort StackPointer, bool Halted, bool InterruptEnabled,
    byte EnableDelay, bool InterruptLine, byte InterruptInstruction);
