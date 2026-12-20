using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    // These are the two loads which already honor A-bus readiness in the instruction core.
    // No operand, register, delay-slot state or device read is committed while waiting.
    private bool WaitForRead(ushort opcode)
    {
        int operation = opcode & 0xf00f;
        int bytes = operation == 0x6001 ? sizeof(ushort)
            : operation == 0x6002 ? sizeof(uint) : 0;
        return bytes != 0 && _readWaitBus!.ShouldWaitForRead(R[(opcode >> 4) & 15], bytes);
    }
}
