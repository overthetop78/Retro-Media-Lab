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
        internal readonly Gaps Memory=new(()=>{},_=>{});
        internal int Registered,Frames,Level,Interrupts;
        public void ValidatePciBar(int region,ulong size){}
        public void ReadDma(ulong a,Span<byte> d)=>Memory.ReadDma(a,d);
        public void WriteDma(ulong a,ReadOnlySpan<byte> d)=>Memory.WriteDma(a,d);
        public void SetInterrupt(int level){Level=level;Interrupts++;}
        public void SendFrame(ReadOnlySpan<byte> frame)=>Frames++;
        public int RegisterEvent(Func<int> cb)=>++Registered;
        public void RequestEvent(int id,int cycles){}
        public void UnregisterEvent(int id){}
        public void CaptureEvent(BinaryWriter w,int id)=>w.Write(id);
        public void RestoreEvent(BinaryReader r,int id)=>Assert.Equal(id,r.ReadInt32());
    }
}
