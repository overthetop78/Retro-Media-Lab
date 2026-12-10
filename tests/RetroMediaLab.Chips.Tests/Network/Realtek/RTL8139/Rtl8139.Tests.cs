using System.Buffers.Binary;
using System.IO;
using System.IO.Hashing;
using RetroMediaLab.Chips.Controllers.Sega.GAPS;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Tests.Network.Realtek;

public sealed class Rtl8139Tests
{
    [Fact]
    public void MulticastCrcMatchesBitwiseOracle()
    {
        Assert.Equal(uint.MaxValue, Rtl8139.NetCrc32([]));
        Span<byte> mac = stackalloc byte[6];
        for (int i = 0; i < 65536; i++)
        {
            mac[0]=(byte)i;mac[1]=(byte)(i>>8);mac[2]=94;mac[3]=(byte)(i*13);mac[4]=(byte)(i>>3);mac[5]=(byte)(i*7);
            Assert.Equal(Oracle(mac),Rtl8139.NetCrc32(mac));
        }
        var random = new Random(8139);
        var packet = new byte[1514];
        for (int length=0;length<=packet.Length;length++)
        {
            random.NextBytes(packet.AsSpan(0,length));
            Assert.Equal(Oracle(packet.AsSpan(0,length)),Rtl8139.NetCrc32(packet.AsSpan(0,length)));
        }
    }

    private static uint Oracle(ReadOnlySpan<byte> bytes)
    {
        uint crc=uint.MaxValue;
        foreach(byte value in bytes)
        {
            byte current=value;
            for(int bit=0;bit<8;bit++)
            {
                uint carry=(crc>>31)^(uint)(current&1);crc<<=1;current>>=1;
                if(carry!=0)crc=(crc^0x04c11db6)|carry;
            }
        }
        return crc;
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(5)] [InlineData(7)]
    public void InvalidMacDoesNotRegisterAnEvent(int length)
    {
        var bus=new Bus();
        Assert.Throws<ArgumentException>(()=>new Rtl8139(new byte[length],bus));
        Assert.Equal(0,bus.Registered);
    }

    [Fact]
    public void NullBusIsRejectedBeforeInitialization() =>
        Assert.Throws<ArgumentNullException>(()=>new Rtl8139(new byte[6],null!));

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void ShortReceiveDoesNotChangeState(int length)
    {
        var bus=new Bus();using var chip=new Rtl8139(new byte[]{2,4,6,8,10,12},bus);
        Enable(chip);byte[] before=Save(chip,bus);int interrupts=bus.Interrupts;
        Assert.Equal((nint)(-1),chip.Receive(new byte[length]));
        Assert.Equal(before,Save(chip,bus));Assert.Equal(interrupts,bus.Interrupts);
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void ShortLoopbackStillCompletesTransmitWithoutReceive(int length)
    {
        var bus=new Bus();using var chip=new Rtl8139(new byte[]{2,4,6,8,10,12},bus);
        Enable(chip);chip.WritePort(0x40,0x60000,4);chip.WritePort(0x20,0x2000,4);
        chip.WritePort(0x10,(uint)length,4);
        Assert.Equal(0,bus.Frames);Assert.Equal(0ul,chip.ReadPort(0x3a,2));
        Assert.Equal(4ul,chip.ReadPort(0x3e,2)&5ul);
    }

    [Fact]
    public void LoopbackPreservesPayloadFcsAndInterruptAcknowledgment()
    {
        var bus=new Bus();using var chip=new Rtl8139(new byte[]{2,4,6,8,10,12},bus);
        Enable(chip);chip.WritePort(0x40,0x60000,4);chip.WritePort(0x20,0x2000,4);
        byte[] frame=Enumerable.Range(0,96).Select(i=>(byte)(i*13)).ToArray();frame.AsSpan(0,6).Fill(255);
        bus.Memory.WriteDma(0x2000,frame);chip.WritePort(0x10,96,4);
        byte[] received=new byte[104];bus.Memory.ReadDma(0,received);
        Assert.Equal(100u,BinaryPrimitives.ReadUInt32LittleEndian(received)>>16);
        Assert.Equal(frame,received.AsSpan(4,96).ToArray());
        Assert.Equal(Crc32.HashToUInt32(frame),BinaryPrimitives.ReadUInt32LittleEndian(received.AsSpan(100)));
        Assert.Equal(0,bus.Frames);Assert.Equal(5ul,chip.ReadPort(0x3e,2)&5ul);Assert.Equal(1,bus.Level);
        chip.WritePort(0x3e,5,2);Assert.Equal(0,bus.Level);
    }

    [Fact]
    public void ContextRestoresPendingReceiveAndContinuationExactly()
    {
        var bus=new Bus();using var chip=new Rtl8139(new byte[]{2,4,6,8,10,12},bus);
        Enable(chip);byte[] frame=new byte[96];frame.AsSpan(0,6).Fill(255);
        chip.Receive(frame);byte[] checkpoint=Save(chip,bus);
        chip.Receive(frame);byte[] continuous=Save(chip,bus);
        for(int repeat=0;repeat<3;repeat++)
        {
            using var input=new MemoryStream(checkpoint,false);using var reader=new BinaryReader(input);
            bus.Memory.Deserialize(reader);Assert.True(chip.Deserialize(reader,1000));Assert.Equal(input.Length,input.Position);
            Assert.Equal(checkpoint,Save(chip,bus));chip.Receive(frame);Assert.Equal(continuous,Save(chip,bus));
        }
    }

    [Fact]
    public void PciWritesReachTheDeviceAndRespectIdentityAndBarMasks()
    {
        var bus = new Bus(); using var chip = new Rtl8139(new byte[]{2,4,6,8,10,12}, bus);
        chip.Reset(); bus.Memory.Attach(chip);
        Assert.Equal(0x813910ecu, bus.Memory.ReadMem(0x1600, 4));
        bus.Memory.WriteMem(0x1600, uint.MaxValue, 4);
        Assert.Equal(0x813910ecu, bus.Memory.ReadMem(0x1600, 4));
        bus.Memory.WriteMem(0x1604, ushort.MaxValue, 2);
        Assert.Equal(0x0347u, bus.Memory.ReadMem(0x1604, 2));
        bus.Memory.WriteMem(0x1610, uint.MaxValue, 4);
        bus.Memory.WriteMem(0x1614, uint.MaxValue, 4);
        Assert.Equal(0xffffff01u, bus.Memory.ReadMem(0x1610, 4));
        Assert.Equal(0xffffff00u, bus.Memory.ReadMem(0x1614, 4));
        var state = (Rtl8139State)typeof(Rtl8139).GetField("_state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(chip)!;
        state.Pci.Config[7] = 0xff;
        chip.WritePciConfiguration(7, 0xf9, 1);
        Assert.Equal(6, state.Pci.Config[7]);
    }

    [Fact]
    public void TimerUsesVirtualClockAndRestoresItsPendingDeadline()
    {
        var bus = new Bus { NowNanoseconds = 3000 }; using var chip = new Rtl8139(new byte[]{2,4,6,8,10,12}, bus);
        chip.Reset(); Assert.Equal(-1, bus.Pending[2]);
        bus.NowNanoseconds += 60; Assert.Equal(2ul, chip.ReadPort(0x48, 4));
        chip.WritePort(0x48, 123, 4); Assert.Equal(0ul, chip.ReadPort(0x48, 4));
        chip.WritePort(0x3c, 0x4000, 2); chip.WritePort(0x54, 3, 4);
        Assert.Equal(18, bus.Pending[2]);
        byte[] checkpoint = Save(chip, bus);
        bus.NowNanoseconds += 90; bus.Fire(2);
        Assert.Equal(0x4000ul, chip.ReadPort(0x3e, 2) & 0x4000); Assert.Equal(1, bus.Level);
        chip.WritePort(0x3e, 0x4000, 2); Assert.Equal(0, bus.Level);
        bus.NowNanoseconds = 3060;
        using(var input = new MemoryStream(checkpoint, false)) using(var reader = new BinaryReader(input))
        {bus.Memory.Deserialize(reader);chip.Deserialize(reader,1000);Assert.Equal(input.Length,input.Position);}
        Assert.Equal(18, bus.Pending[2]); Assert.Equal(checkpoint, Save(chip,bus));
        bus.NowNanoseconds += 90; bus.Fire(2);
        Assert.Equal(0x4000ul, chip.ReadPort(0x3e, 2) & 0x4000);
        byte[] pendingIrq = Save(chip,bus);
        chip.WritePort(0x3e,0x4000,2); Assert.Equal(0,bus.Level);
        using(var input=new MemoryStream(pendingIrq,false))using(var reader=new BinaryReader(input))
        {bus.Memory.Deserialize(reader);chip.Deserialize(reader,1000);}
        Assert.Equal(1,bus.Level);
        chip.WritePort(0x54, 0, 4); Assert.Equal(-1, bus.Pending[2]);
    }

    [Fact]
    public void TimerHaltPreservesFractionalPhaseAndCounterWraps()
    {
        var bus = new Bus(); using var chip = new Rtl8139(new byte[]{2,4,6,8,10,12}, bus); chip.Reset();
        bus.NowNanoseconds = 35; chip.WritePort(0x5b, (byte)'H', 1);
        bus.NowNanoseconds += 900; Assert.Equal(1ul, chip.ReadPort(0x48,4));
        chip.WritePort(0x5b,(byte)'R',1); bus.NowNanoseconds += 25;
        Assert.Equal(2ul, chip.ReadPort(0x48,4));
        chip.WritePort(0x48,0,4); bus.NowNanoseconds += 30L * uint.MaxValue;
        Assert.Equal((ulong)uint.MaxValue, chip.ReadPort(0x48,4));
        bus.NowNanoseconds += 30; Assert.Equal(0ul, chip.ReadPort(0x48,4));
    }

    private static int EepromBit(Rtl8139 chip, int bit)
    {
        chip.WritePort(0x50, (uint)(0x88 | bit << 1), 1);
        chip.WritePort(0x50, (uint)(0x8c | bit << 1), 1);
        return (int)(chip.ReadPort(0x50,1)&1);
    }
    private static void EepromBegin(Rtl8139 chip, byte command)
    {
        chip.WritePort(0x50,0x80,1); EepromBit(chip,1);
        for(int bit=7;bit>=0;bit--) EepromBit(chip,(command>>bit)&1);
    }
    private static void EepromWrite(Rtl8139 chip, byte command, ushort value)
    {
        EepromBegin(chip,command);
        for(int bit=15;bit>=0;bit--) EepromBit(chip,(value>>bit)&1);
        chip.WritePort(0x50,0x80,1);
    }
    private static ushort EepromReadWord(Rtl8139 chip)
    {
        ushort value=0; for(int i=0;i<16;i++)value=(ushort)((value<<1)|EepromBit(chip,0)); return value;
    }

    [Fact]
    public void EepromProtectsWritesAndSupportsSequentialReadEraseAndBulkCommands()
    {
        var bus = new Bus(); using var chip = new Rtl8139(new byte[]{2,4,6,8,10,12},bus); chip.Reset();
        EepromWrite(chip,0x40|20,0xabcd); EepromBegin(chip,0x80|20); Assert.Equal((ushort)0,EepromReadWord(chip));
        EepromBegin(chip,0x30); EepromWrite(chip,0x40|20,0xabcd); EepromWrite(chip,0x40|21,0x1234);
        EepromBegin(chip,0x80|20); Assert.Equal((ushort)0xabcd,EepromReadWord(chip)); Assert.Equal((ushort)0x1234,EepromReadWord(chip));
        EepromBegin(chip,0x00); EepromWrite(chip,0x40|20,0x5555); EepromBegin(chip,0x80|20); Assert.Equal((ushort)0xabcd,EepromReadWord(chip));
        EepromBegin(chip,0x30); EepromBegin(chip,0xc0|20); EepromBegin(chip,0x80|20); Assert.Equal(ushort.MaxValue,EepromReadWord(chip));
        EepromWrite(chip,0x10,0x55aa); EepromBegin(chip,0x80|63); Assert.Equal((ushort)0x55aa,EepromReadWord(chip)); Assert.Equal((ushort)0x55aa,EepromReadWord(chip));
        EepromBegin(chip,0x20); EepromBegin(chip,0x80|25); Assert.Equal(ushort.MaxValue,EepromReadWord(chip));
    }

    [Fact]
    public void EepromRestoresMidWriteAndAutoloadsMac()
    {
        var bus = new Bus(); using var chip = new Rtl8139(new byte[]{2,4,6,8,10,12},bus); chip.Reset();
        EepromBegin(chip,0x30); EepromBegin(chip,0x40|7);
        for(int bit=15;bit>=8;bit--)EepromBit(chip,(0x2210>>bit)&1);
        byte[] saved=Save(chip,bus);
        for(int i=0;i<3;i++)
        {
            using(var input=new MemoryStream(saved,false))using(var reader=new BinaryReader(input)){bus.Memory.Deserialize(reader);chip.Deserialize(reader,1000);}
            for(int bit=7;bit>=0;bit--)EepromBit(chip,(0x2210>>bit)&1);
            EepromBegin(chip,0x80|7);Assert.Equal((ushort)0x2210,EepromReadWord(chip));
        }
        chip.WritePort(0x50,0x40,1);
        Assert.Equal(0x10ul,chip.ReadPort(0,1)); Assert.Equal(0x22ul,chip.ReadPort(1,1));
    }

    private static void Enable(Rtl8139 chip)
    {
        chip.Reset();chip.WritePort(0x37,12,1);chip.WritePort(0x44,15,4);chip.WritePort(0x38,0xfff0,2);chip.WritePort(0x3c,5,2);
    }
    private static byte[] Save(Rtl8139 chip,Bus bus)
    {
        using var output=new MemoryStream();using(var writer=new BinaryWriter(output,System.Text.Encoding.UTF8,true)){bus.Memory.Serialize(writer);chip.Serialize(writer);}return output.ToArray();
    }
    private sealed class Bus : IRtl8139Bus
    {
        public long NowNanoseconds { get; set; }
        public int NanosecondsToCycles(long delay) => (int)Math.Min(int.MaxValue, (delay + 4) / 5);
        internal readonly Gaps Memory=new(()=>{},_=>{});
        internal int Registered,Frames,Level,Interrupts;
        public void ValidatePciBar(int region,ulong size){}
        public void ReadDma(ulong a,Span<byte> d)=>Memory.ReadDma(a,d);
        public void WriteDma(ulong a,ReadOnlySpan<byte> d)=>Memory.WriteDma(a,d);
        public void SetInterrupt(int level){Level=level;Interrupts++;}
        public void SendFrame(ReadOnlySpan<byte> frame)=>Frames++;
        internal readonly Dictionary<int,Func<int>> Callbacks = new();
        internal readonly Dictionary<int,int> Pending = new();
        public int RegisterEvent(Func<int> cb){int id=++Registered;Callbacks[id]=cb;return id;}
        public void RequestEvent(int id,int cycles)=>Pending[id]=cycles;
        internal int Fire(int id){int delay=Callbacks[id]();Pending[id]=delay;return delay;}
        public void UnregisterEvent(int id){}
        public void CaptureEvent(BinaryWriter w,int id)=>w.Write(id);
        public void RestoreEvent(BinaryReader r,int id)=>Assert.Equal(id,r.ReadInt32());
    }
}
