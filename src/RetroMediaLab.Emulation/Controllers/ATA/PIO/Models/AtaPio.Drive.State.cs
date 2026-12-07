using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using S = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private sealed class Drive
    {
        public readonly byte[] Buffer = new byte[C.SectorBytes * C.MaximumMultiple];
        public IDiskSectors? Image;
        public IDriveSignals? Signals;
        public byte Error = C.DiagnosticPassed;
        public byte Features;
        public byte Count = 1;
        public byte Sector = 1;
        public byte CylinderLow;
        public byte CylinderHigh;
        public byte Head;
        public byte Status = C.IdleStatus;
        public int Heads;
        public int Sectors;
        public int Multiple;
        public int Track;
        public bool EightBit;
        public bool PreserveSettings;
        public bool Interrupt;
        public int ReadLatency = S.DefaultHardDiskLatencyMilliseconds;
        public int WriteLatency = S.DefaultHardDiskLatencyMilliseconds;
        public int Speed = S.DefaultSpeedPercent;
        public long Reads;
        public long Writes;
        public long Seeks;
    }
}
