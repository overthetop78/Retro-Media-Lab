using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public interface ICddBus
{
    Register16[] Registers { get; }

    byte PendingInterrupts { get; set; }

    void UpdateSubIrq(uint mask);
    void UpdateDecoder(uint header);
    bool MegaSdEnabled { get; }

    void UpdateMegaSdCdda(uint samples);
}
