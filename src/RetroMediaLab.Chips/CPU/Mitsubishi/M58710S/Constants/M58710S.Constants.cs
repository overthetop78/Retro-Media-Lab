namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Constants;

internal static class M58710SConstants
{
    internal const byte Carry = 0x01, Reserved = 0x02, Parity = 0x04, AuxiliaryCarry = 0x10, Zero = 0x40, Sign = 0x80;
    internal const byte FlagMask = Carry | Reserved | Parity | AuxiliaryCarry | Zero | Sign;
    internal const int InterruptCycles = 11, HaltCycles = 4, ConditionalCycles = 6;
}
