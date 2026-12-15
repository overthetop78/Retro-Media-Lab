using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    [StructLayout(LayoutKind.Sequential, Pack = sizeof(long), Size = DspHardwareStateBytes)]
    private struct DspHardwareState
    {
        public DspValue AC;
        public DspValue P;
        public DspValue ALU;
        public long Multiply;
        public int RX;
        public int RY;
        public uint RA0;
        public uint WA0;
        public byte PC;
        public byte TOP;
        public ushort LOP;
        public ProgramControl ProgControlPort;
        public uint JumpAddress;
        public byte JumpDelayed;
        public byte CT0;
        public byte CT1;
        public byte CT2;
        public byte CT3;
        public byte DataRamPage;
        public byte DataRamReadAddress;
    }
}
