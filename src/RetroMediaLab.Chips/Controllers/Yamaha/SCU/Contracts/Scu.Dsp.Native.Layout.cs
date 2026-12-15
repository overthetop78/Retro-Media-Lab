using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private readonly record struct DspNativeField(int Offset, int Size, bool Signed = false);
    private static readonly DspNativeField[] DspNativeHardwareFields =
    [
        Field(nameof(DspHardwareState.AC), sizeof(long)), Field(nameof(DspHardwareState.P), sizeof(long)),
        Field(nameof(DspHardwareState.ALU), sizeof(long)), Field(nameof(DspHardwareState.Multiply), sizeof(long)),
        Field(nameof(DspHardwareState.RX), sizeof(int), true), Field(nameof(DspHardwareState.RY), sizeof(int), true),
        Field(nameof(DspHardwareState.RA0), sizeof(uint)), Field(nameof(DspHardwareState.WA0), sizeof(uint)),
        Field(nameof(DspHardwareState.PC), sizeof(byte)), Field(nameof(DspHardwareState.TOP), sizeof(byte)),
        Field(nameof(DspHardwareState.LOP), sizeof(ushort)), Field(nameof(DspHardwareState.ProgControlPort), sizeof(uint)),
        Field(nameof(DspHardwareState.JumpAddress), sizeof(uint)), Field(nameof(DspHardwareState.JumpDelayed), sizeof(byte)),
        Field(nameof(DspHardwareState.CT0), sizeof(byte)), Field(nameof(DspHardwareState.CT1), sizeof(byte)),
        Field(nameof(DspHardwareState.CT2), sizeof(byte)), Field(nameof(DspHardwareState.CT3), sizeof(byte))
    ];
    private static DspNativeField Field(string name, int size, bool signed = false)
        => new((int)Marshal.OffsetOf<DspHardwareState>(name), size, signed);
    private static bool IsDspHardwareSlot(int slot) => slot < (int)DspSlot.Md;
    private static int DspWorkOffset(int slot) => (slot - (int)DspSlot.Md) * sizeof(long);
    private static int DspWorkIndex(DspSlot slot) => (int)slot - (int)DspSlot.Md;
}
