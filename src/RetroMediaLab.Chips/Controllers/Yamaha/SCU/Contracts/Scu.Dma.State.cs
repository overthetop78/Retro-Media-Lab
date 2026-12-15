using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private struct QueuedDma
    {
        public uint ReadAddress;
        public uint WriteAddress;
        public uint Count;
        public uint OriginalCount;
        public int CountMod4;
        public int Status;
        public int SecondWord;
        public uint Buffer;
        public uint ReadAdd;
        public int AddSetting;
        public uint WriteAdd;
        public int BusType;
        public int IsIndirect;
        public int ReadAddrUpdate;
        public int WriteAddrUpdate;
        public int StartingFactor;
        public int Level;
        public uint IndirectAddress;
        public int IsLastIndirect;
        public int IsDsp;
        public int DspDmaType;
        public int DspBank;
        public int DspAdd;
        public uint DspAddress;
        public byte ProgramRamCounter;
        public byte DspAddSetting;
        public uint DspOrigCount;
        public byte Ct;
        public int NumWritten;
        public int DspBus;
    }

    private readonly QueuedDma[] _dmaQueue = new QueuedDma[16];
    private struct DmaInfo
    {
        public int Mode;
        public uint ReadAddress;
        public uint WriteAddress;
        public uint TransferNumber;
        public uint AddValue;
        public uint ModeAddressUpdate;
    }
}
