using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Services;
using Xunit;

namespace RetroMediaLab.LocalEmulationTests.Emulation;

public sealed class AcornEmuAtomVideoTests
{

    [Fact]
    public void ExistingVideoReceiverForwardsTheSameFieldSyncEdges()
    {
        var video = new AtomVideo(_ => 0, new byte[280]);
        var levels = new List<bool>();
        video.FrameSyncChanged = level =>
        {
            Assert.Equal(video.FrameSync, level);
            levels.Add(level);
        };
        while (!video.Tick()) { }
        Assert.Equal(new[] { false, true }, levels);
        Assert.Equal(1, video.Frame);
    }


    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(0x10)] [InlineData(0x30)]
    [InlineData(0x50)] [InlineData(0x70)] [InlineData(0x90)] [InlineData(0xb0)]
    [InlineData(0xd0)] [InlineData(0xf0)]
    public void ReceiverPreservesEveryPixelAndAccessAcrossPartialIntervalsAndControlChanges(int mode)
    {
        long unitReads = 0, groupedReads = 0;
        byte Read(int address) => (byte)(address * 17 | (mode == 1 ? 0x40 : 0));
        var unit = new AtomVideo(address => { unitReads++; return Read(address); }, new byte[280]);
        var grouped = new AtomVideo(address => { groupedReads++; return Read(address); }, new byte[280]);
        var unitSync = new List<bool>(); var groupedSync = new List<bool>();
        unit.FrameSyncChanged = unitSync.Add; grouped.FrameSyncChanged = groupedSync.Add;
        try
        {
            for (var part = 0; part < 11; part++)
            {
                unit.SetMode((byte)mode); grouped.SetMode((byte)mode);
                unit.SetColorSet((part & 1) != 0); grouped.SetColorSet((part & 1) != 0);
                var clocks = 11909 + part;
                for (var clock = 0; clock < clocks; clock++) unit.Tick();
                grouped.AdvanceClocks(clocks);
                Assert.Equal((unit.Frame, unit.FrameSync, unitReads), (grouped.Frame, grouped.FrameSync, groupedReads));
                Assert.Equal(unitSync, groupedSync);
                Assert.Equal(unit.CompletedFrame, grouped.CompletedFrame);
            }
            unit.Reset(); grouped.Reset();
            for (var clock = 0; clock < 228 * 262; clock++) unit.Tick();
            grouped.AdvanceClocks(228 * 262);
            Assert.Equal(unit.CompletedFrame, grouped.CompletedFrame);
        }
        finally { unit.FrameSyncChanged = grouped.FrameSyncChanged = null; }
    }

    [Fact]
    public void EmptyAndInvalidReceiverRequestsDoNotAdvance()
    {
        var video = new AtomVideo(_ => 0, new byte[280]);
        video.AdvanceClocks(0);
        Assert.Throws<ArgumentOutOfRangeException>(() => video.AdvanceClocks(-1));
        Assert.Equal(0, video.Frame);
    }

}
