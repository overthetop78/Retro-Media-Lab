using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private sealed class ScuRegisters
    {
        public uint D0R, D0W, D0C, D0AD, D0EN, D0MD;
        public uint D1R, D1W, D1C, D1AD, D1EN, D1MD;
        public uint D2R, D2W, D2C, D2AD, D2EN, D2MD;
        public uint DSTP, DSTA;
        public uint PPAF = 0;
        public uint PPD = 0;
        public uint PDA;
        public uint PDD = 0;
        public uint T0C, T1S, T1MD;
        public uint IMS, IST;
        public uint AIACK, ASR0, ASR1, AREF;
        public uint RSEL, VER;
        public uint Timer0;
        public uint Timer1;
        public readonly ScuInterrupt[] Interrupts = new ScuInterrupt[30];
        public uint NumberOfInterrupts;
    }
}
