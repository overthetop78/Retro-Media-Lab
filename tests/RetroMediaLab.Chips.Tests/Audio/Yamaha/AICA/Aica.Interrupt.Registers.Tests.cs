using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using Xunit;

namespace RetroMediaLab.Chips.Tests.Audio.Yamaha.AICA;

public sealed unsafe class AicaInterruptRegisterTests
{
    [Theory]
    [InlineData(0x28A0u, 0x28A5u)]
    [InlineData(0x28B8u, 0x28BDu)]
    public void HighByteClearAcknowledgesSampleDoneWithoutClearingSoftwareInterrupt(uint pending, uint clear)
    {
        var core = new Aica();
        try
        {
            *(uint*)(core.Memory.Registers + pending) = 0x420;
            core.Port.WriteAicaRegister(clear, (byte)0x04);
            Assert.Equal(0x20u, *(uint*)(core.Memory.Registers + pending));
        }
        finally { core.Term(); }
    }

    [Theory]
    [InlineData(0x289Cu)]
    [InlineData(0x28B4u)]
    public void ByteEnableWritesPreserveTheOtherLaneAndIgnoreReservedBits(uint enable)
    {
        var core = new Aica();
        try
        {
            core.Port.WriteAicaRegister(enable, (ushort)0x20);
            core.Port.WriteAicaRegister(enable + 1, (byte)0xFF);
            Assert.Equal(0x720u, core.Port.ReadAicaRegister<uint>(enable));
            core.Port.WriteAicaRegister(enable, (byte)1);
            Assert.Equal(0x701u, core.Port.ReadAicaRegister<uint>(enable));
        }
        finally { core.Term(); }
    }

    [Theory]
    [InlineData(0x28A0u)]
    [InlineData(0x28B8u)]
    public void PendingHighByteCannotSetReadOnlySources(uint pending)
    {
        var core = new Aica();
        try
        {
            *(uint*)(core.Memory.Registers + pending) = 0x20;
            core.Port.WriteAicaRegister(pending + 1, (byte)0xFF);
            Assert.Equal(0x20u, *(uint*)(core.Memory.Registers + pending));
        }
        finally { core.Term(); }
    }

    [Theory]
    [InlineData(0, 0x2890u)]
    [InlineData(1, 0x2894u)]
    [InlineData(2, 0x2898u)]
    public void HighByteTimerModeWriteUpdatesItsDivider(int index, uint address)
    {
        var core = new Aica();
        try
        {
            var timer = core.Timers[index];
            timer.Init(core.Memory.Registers, (uint)index);
            core.Port.WriteAicaRegister(address + 1, (byte)7);
            Assert.Equal(128u, timer.SamplesPerTick);
            Assert.Equal(128, timer.SamplesUntilTick);
        }
        finally { core.Term(); }
    }
}
