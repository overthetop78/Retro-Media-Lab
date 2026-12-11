using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

internal static class Lc8951SectorFixture
{
    internal const int SectorBytes = 2352, ClockHz = 88_200, BlockTicks = 1176;
    internal const int DecoderStateBytes = 32, ErasureBytes = 2048;
    internal const int DecoderContextStart = Lc8951.ContextSize - DecoderStateBytes - SectorBytes - ErasureBytes;

    internal sealed class Bus : ILc8951Bus
    {
        public int Cycle, Interrupts, Reads;
        public byte[] Sector = [];
        public Action? OnInterrupt;
        public int CurrentCycle => Cycle;
        public int ClockFrequency { get; set; } = ClockHz;
        public void RequestInterrupt() { Interrupts++; OnInterrupt?.Invoke(); }
        public void ResetHostInterface() { }
        public void StartTransfer(bool restarted) { }
        public void CompleteTransfer(int cycle, bool dma) { }
        public void ReadSector(Span<byte> destination, Span<byte> subheader) => throw new InvalidOperationException();
        public bool ReadRawSector(Memory<byte> destination) { Reads++; Sector.AsSpan().CopyTo(destination.Span); return true; }
        public byte CaptureTransfer(Action<uint>? active, Action<uint>? suspended) => 0;
        public void RestoreTransfer(byte index, out Action<uint>? active, out Action<uint>? suspended) => active = suspended = null;
    }

    internal sealed class Rig
    {
        internal readonly Bus Bus = new();
        internal readonly Lc8951 Chip;
        private bool _serial, _left;
        internal Rig(int profile = 0, int format = 1, byte control0 = 0xa7, byte? control1 = null, int clockFrequency = ClockHz)
        {
            Bus.ClockFrequency = clockFrequency;
            Bus.Sector = Sector(format);
            Chip = new(Bus, (Lc8951Profile)profile);
            Chip.Reset();
            Chip.WriteRegister(1, 0x20);
            Chip.WriteRegister(10, control0);
            Chip.WriteRegister(11, control1 ?? (format == 1 ? (byte)0xd0 : format == 2 ? (byte)0xd8 : (byte)0xdc));
        }
        internal void Input() => Chip.UpdateDecoder(BinaryPrimitives.ReadUInt32LittleEndian(Bus.Sector.AsSpan(12)));
        internal void Finish() { Bus.Cycle += BlockTicks; Chip.AdvanceDecoder(Bus.Cycle); }
        internal byte[] Output()
        {
            int start = ((Chip.ReadRegister(8) | (Chip.ReadRegister(9) << 8)) - 12) & 0x3fff;
            byte[] result = new byte[SectorBytes];
            for (int i = 0; i < result.Length; i++) result[i] = Chip.Ram.Span[(start + i) & 0x3fff];
            return result;
        }
        internal byte[] Save() { byte[] result = new byte[Lc8951.ContextSize]; Chip.SaveContext(result); return result; }
        internal void Transmit(byte[] raw, params int[] erasures)
        {
            if (!_serial) { Chip.ConfigureSerial(false, true); _serial = true; }
            for (int i = 0; i < raw.Length; i += 2)
            {
                _left = !_left;
                Bus.Cycle++;
                ushort word = (ushort)(raw[i] | (raw[i + 1] << 8));
                Chip.SetSerialLines(true, _left, false);
                for (int bit = 0; bit < 16; bit++)
                {
                    bool error = (bit == 4 && erasures.Contains(i)) || (bit == 12 && erasures.Contains(i + 1));
                    bool data = (word & (1 << bit)) != 0;
                    Chip.SetSerialLines(true, _left, data, error);
                    Chip.SetSerialLines(false, _left, data, error);
                }
            }
        }
    }
    static byte Mul(int a,int b)
    {
        int result=0;
        while(b!=0){if((b&1)!=0)result^=a;b>>=1;a<<=1;if((a&256)!=0)a^=0x11d;}
        return (byte)result;
    }
    static byte Div(byte a,byte b)
    {
        for(int i=0;i<256;i++)if(Mul(i,b)==a)return (byte)i;
        throw new Exception("Independent division failed");
    }
    static (byte,byte) Parity(ReadOnlySpan<byte> data)
    {
        byte a=0,b=0;
        foreach(byte value in data){a=Mul(a^value,2);b^=value;}
        byte first=Div((byte)(Mul(a,2)^b),3);
        return (first,(byte)(first^b));
    }
    static uint Crc(ReadOnlySpan<byte> data)
    {
        uint result=0;
        foreach(byte value in data){result^=value;for(int bit=0;bit<8;bit++)result=(result>>1)^((result&1)!=0?0xd8018001u:0u);}
        return result;
    }
    internal static byte[] Sector(int format)
    {
        byte[] raw=new byte[2352];for(int i=0;i<raw.Length;i++)raw[i]=(byte)(i*13+(i>>8));
        raw.AsSpan(0,12).Fill(0xff);raw[0]=raw[11]=0;raw[12]=0;raw[13]=2;raw[14]=0;raw[15]=format==1?(byte)1:(byte)2;
        if(format!=1){raw[16]=1;raw[17]=2;raw[18]=format==3?(byte)0x28:(byte)8;raw[19]=4;raw.AsSpan(16,4).CopyTo(raw.AsSpan(20,4));}
        int start=format==1?0:16,offset=format==1?2064:format==2?2072:2348;
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(offset),Crc(raw.AsSpan(start,offset-start)));
        if(format==3)return raw;
        if(format==1)raw.AsSpan(2068,8).Clear();
        byte[] header=raw.AsSpan(12,4).ToArray();if(format!=1)raw.AsSpan(12,4).Clear();
        Encode(raw,86,24,2,86,2076);Encode(raw,52,43,86,88,2248);
        header.CopyTo(raw,12);return raw;
    }
    static void Encode(byte[] raw,int majorCount,int minorCount,int multiplier,int increment,int output)
    {
        byte[] word=new byte[minorCount];int size=majorCount*minorCount;
        for(int major=0;major<majorCount;major++)
        {
            int index=(major>>1)*multiplier+(major&1);
            for(int minor=0;minor<minorCount;minor++){word[minor]=raw[12+index];index+=increment;if(index>=size)index-=size;}
            var parity=Parity(word);raw[output+major]=parity.Item1;raw[output+majorCount+major]=parity.Item2;
        }
    }
}
