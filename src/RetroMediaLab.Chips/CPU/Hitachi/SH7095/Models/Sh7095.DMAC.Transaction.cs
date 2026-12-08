using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

internal struct Sh7095DmaTransaction
{
    public Sh7095DmaPhase Phase;
    public byte Channel, Size, WordsRead, WordsWritten;
    public uint Source, Destination, Remaining, Control;
    public uint Data0, Data1, Data2, Data3;
    public ulong NextEvent;
}
