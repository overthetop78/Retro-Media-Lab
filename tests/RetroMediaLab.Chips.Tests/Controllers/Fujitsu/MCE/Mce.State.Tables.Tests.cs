using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Chips.Tests.Shared.Controllers;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega;

public sealed class MceStateTablesTests
{
    [Theory]
    [InlineData("CellAddressTable", 65536, "62AE0DF66D539268617A8801CE9017B83FD09137F28484AB0BB2EACDD3DDF87D")]
    [InlineData("PixelPriorityTable", 262144, "68C86A4144279CB0942D9EDA73EC023FCCB313866AB233DCECB58876B715D139")]
    [InlineData("StampPixelTable", 512, "F7FC7C427F5D1F61B9CC2703D53A4D29114FD65456C03D2E549E99B290B0A59C")]
    [InlineData("StampCellTable", 256, "10C0ABEC877AEA850D9A791EE0F163D4AE6E0DA33E87EED079B26FFA8E18BAF8")]
    public void CompleteTablesMatchOriginalImplementation(string name, int length, string expected)
    {
        object table = typeof(Mce).GetField(name, BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        byte[] bytes = table is ushort[] words ? MemoryMarshal.AsBytes(words.AsSpan()).ToArray() : (byte[])table;
        Assert.Equal(length, bytes.Length);
        Assert.Equal(expected, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    [Fact]
    public void InstancesOwnAllMutableHardwareState()
    {
        var first = new MegaCdChipBus().Controller;
        var second = new MegaCdChipBus().Controller;
        Assert.NotSame(first.Registers, second.Registers);
        Assert.NotSame(first.ProgramRam, second.ProgramRam);
        Assert.NotSame(first.WordRam1M, second.WordRam1M);
        Assert.NotSame(first.WordRam2M, second.WordRam2M);
        first.Registers[1].Word = 0x1234;
        first.ProgramRam[0] = first.WordRam1M[0] = first.WordRam2M[0] = 0x5a;
        first.PendingInterrupts = 0xfe; first.PendingDmna = 1; first.Timer = 100;
        first.Stopwatch = 999; first.ElapsedCycles = 1000;
        Assert.Equal(0, second.Registers[1].Word);
        Assert.Equal(0, second.ProgramRam[0]); Assert.Equal(0, second.WordRam1M[0]); Assert.Equal(0, second.WordRam2M[0]);
        Assert.Equal(0, second.PendingInterrupts); Assert.Equal(0, second.PendingDmna);
        Assert.Equal(0, second.Timer); Assert.Equal(0, second.Stopwatch); Assert.Equal(0u, second.ElapsedCycles);
    }

    [Fact]
    public void GraphicsContextAndResetPreserveTheOriginal28Bytes()
    {
        var chip = new MegaCdChipBus().Controller;
        byte[] context = new byte[28];
        for (int i = 0; i < context.Length; i++) context[i] = (byte)(i * 3);
        context[13] = 4;
        BinaryPrimitives.WriteUInt32LittleEndian(context.AsSpan(20), 0x12348);
        BinaryPrimitives.WriteUInt32LittleEndian(context.AsSpan(24), 0x20000);
        Assert.Equal(28, chip.LoadContext(context));
        byte[] actual = new byte[28]; chip.SaveContext(actual); Assert.Equal(context, actual);
        chip.Reset(); Array.Clear(context, 0, 4);
        chip.SaveContext(actual); Assert.Equal(context, actual);
        chip.Initialize(); chip.SaveContext(actual); Assert.All(actual, value => Assert.Equal(0, value));
    }

    [Fact]
    public void ModeConversionIsLosslessAndKeepsAlternatingBanks()
    {
        var chip = new MegaCdChipBus().Controller;
        for (int i = 0; i < chip.WordRam2M.Length; i++) chip.WordRam2M[i] = (byte)(i * 13 + (i >> 8));
        byte[] expected = (byte[])chip.WordRam2M.Clone();
        chip.SwitchWordRam(4);
        for (int i = 0; i < 65536; i++)
        {
            Assert.Equal(expected.AsSpan(i * 4, 2).ToArray(), chip.WordRam[0].Span.Slice(i * 2, 2).ToArray());
            Assert.Equal(expected.AsSpan(i * 4 + 2, 2).ToArray(), chip.WordRam[1].Span.Slice(i * 2, 2).ToArray());
        }
        Array.Clear(chip.WordRam2M); chip.SwitchWordRam(0);
        Assert.Equal(expected, chip.WordRam2M);
    }

    [Fact]
    public void ProgramRamProtectionAndDmaKeepWrappingAndByteOrder()
    {
        var bus = new MegaCdChipBus(); var chip = bus.Controller;
        chip.Registers[1].High = 1;
        chip.WriteProgramWord(0, 0x1234); Assert.Equal(0, chip.ProgramRam[0]);
        chip.WriteProgramWord(512, 0x1234); Assert.Equal((ushort)0x1234, MemoryMarshal.Cast<byte, ushort>(chip.ProgramRam.AsSpan(512, 2))[0]);
        bus.CdcDataAddress.Word = 0x3ffe; chip.Registers[5].Word = 0xffff;
        bus.CdcBytes[0x3ffe] = 0x12; bus.CdcBytes[0x3fff] = 0x34;
        bus.CdcBytes[0] = 0x56; bus.CdcBytes[1] = 0x78;
        chip.DmaProgramRam(4);
        Assert.Equal((ushort)0x1234, MemoryMarshal.Cast<byte, ushort>(chip.ProgramRam.AsSpan(0x7fff8, 2))[0]);
        Assert.Equal((ushort)0x5678, MemoryMarshal.Cast<byte, ushort>(chip.ProgramRam.AsSpan(0x7fffa, 2))[0]);
        Assert.Equal(0x4002, bus.CdcDataAddress.Word);
    }

    [Fact]
    public void TimerPublicationAcknowledgeAndStopwatchKeepTheirBoundaries()
    {
        var bus = new MegaCdChipBus(); var chip = bus.Controller;
        chip.WriteSubWord(0x8000 | 0x32, 8);
        chip.WriteSubWord(0x8000 | 0x30, 1);
        Assert.Equal(3072, chip.Timer);
        chip.AdvanceTimer(3071); Assert.Equal(0, chip.PendingInterrupts);
        chip.AdvanceTimer(1); Assert.Equal(8, chip.PendingInterrupts); Assert.Equal(4u, bus.Interrupts[^1]);
        chip.AcknowledgeInterrupt(3); Assert.Equal(0, chip.PendingInterrupts);
        Assert.Equal(0u, bus.Interrupts[^1]);
        chip.Stopwatch = 0; chip.RebaseStopwatch(3072);
        Assert.Equal(2, chip.Registers[6].Word); Assert.Equal(0, chip.Stopwatch);
    }

    [Fact]
    public void MainAndSubCommunicationPortsKeepTheirOwnershipAndMasks()
    {
        var chip = new MegaCdChipBus().Controller;
        chip.WriteMainByte(14, 0xab);
        Assert.Equal(0xabu, chip.ReadSubByte(0x8000 | 14));
        chip.WriteSubWord(0x8000 | 0x20, 0x1234);
        Assert.Equal(0x1234u, chip.ReadMainWord(0x20));
        chip.WriteMainWord(0x20, 0xffff);
        Assert.Equal(0x1234u, chip.ReadMainWord(0x20));
        chip.WriteSubWord(0x8000 | 0x10, 0xffff);
        Assert.Equal(0u, chip.ReadSubWord(0x8000 | 0x10));
        chip.Registers[1].Word = 0xffff;
        Assert.Equal(0xffc7u, chip.ReadMainWord(2));
        Assert.Equal(0xff1fu, chip.ReadSubWord(0x8000 | 2));
    }

    [Fact]
    public void MainInterruptIsPublishedAndAcknowledgedThroughTheSameRegisters()
    {
        var bus = new MegaCdChipBus(); var chip = bus.Controller;
        chip.Registers[0x32 >> 1].Low = 4;
        chip.WriteMainWord(0, 0x101);
        Assert.Equal(4, chip.PendingInterrupts);
        Assert.Equal(1, chip.Registers[0].High & 1);
        Assert.Equal(2u, bus.Interrupts[^1]);
        chip.AcknowledgeInterrupt(2);
        Assert.Equal(0, chip.PendingInterrupts);
        Assert.Equal(0, chip.Registers[0].High & 1);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void CellAndDotAccessesPreservePhysicalByteLanes(int bank)
    {
        var chip = new MegaCdChipBus().Controller;
        foreach (uint address in new uint[] { 0, 2, 0x7ffc, 0xfffc, 0x17ffc, 0x1fffc })
        {
            if (bank == 0)
            {
                chip.WriteCell0Word(address, 0xabcd);
                Assert.Equal(0xabcdu, chip.ReadCell0Word(address));
                Assert.Equal(0xabu, chip.ReadCell0Byte(address));
                Assert.Equal(0xcdu, chip.ReadCell0Byte(address + 1));
                chip.WriteCell0Byte(address, 0x12);
                Assert.Equal(0x12cdu, chip.ReadCell0Word(address));
            }
            else
            {
                chip.WriteCell1Word(address, 0xabcd);
                Assert.Equal(0xabcdu, chip.ReadCell1Word(address));
                Assert.Equal(0xabu, chip.ReadCell1Byte(address));
                Assert.Equal(0xcdu, chip.ReadCell1Byte(address + 1));
                chip.WriteCell1Byte(address, 0x12);
                Assert.Equal(0x12cdu, chip.ReadCell1Word(address));
            }
        }
        chip.WordRam[bank].Span[1] = 0xab;
        Assert.Equal(0xau, bank == 0 ? chip.ReadDot0Byte(0) : chip.ReadDot1Byte(0));
        Assert.Equal(0xbu, bank == 0 ? chip.ReadDot0Byte(1) : chip.ReadDot1Byte(1));
        Assert.Equal(0xa0bu, bank == 0 ? chip.ReadDot0Word(0) : chip.ReadDot1Word(0));
    }
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(255)]
    public void ConstructionRejectsUnknownMceRevisions(int revision)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Mce(new MegaCdChipBus(), (MceRevision)revision));
        Assert.Equal("revision", exception.ParamName);
    }
}
