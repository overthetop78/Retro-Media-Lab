using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Contracts;

internal readonly record struct Z80DecodedInstruction(
    Z80InstructionFamily Family, byte Group, byte Register, byte Source, byte Pair, byte RestartVector);
