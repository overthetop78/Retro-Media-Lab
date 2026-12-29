using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;

namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services;

public sealed partial class M58710S
{
    private readonly IM58710SBus _bus;
    private byte _a, _b, _c, _d, _e, _h, _l, _flags, _enableDelay, _interruptInstruction;
    private ushort _pc, _sp;
    private bool _halted, _interruptEnabled, _interruptLine;
    private ushort Bc { get => (ushort)(_b << 8 | _c); set { _b = (byte)(value >> 8); _c = (byte)value; } }
    private ushort De { get => (ushort)(_d << 8 | _e); set { _d = (byte)(value >> 8); _e = (byte)value; } }
    private ushort Hl { get => (ushort)(_h << 8 | _l); set { _h = (byte)(value >> 8); _l = (byte)value; } }
}
