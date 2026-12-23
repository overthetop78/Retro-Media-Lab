using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed class DreamcastFlashSettingsTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(65535, 65535, false)]
    [InlineData(1234, 5678, true)]
    public void SystemFlashRecognizesConfiguredPreferences(int timeLow, int timeHigh, bool configured)
    {
        var flash = new DreamcastFlashChip(128 * 1024);
        flash.Data.Fill(0xff);
        flash.Validate();
        Assert.False(flash.HasSystemSettings());
        var settings = new DreamcastFlashSystemConfiguration
        {
            TimeLow = (ushort)timeLow, TimeHigh = (ushort)timeHigh,
            Language = 1, Mono = 0, AutoStart = 1
        };
        Assert.Equal(1, flash.WriteBlock(DreamcastFlashChip.UserPartition,
            DreamcastFlashChip.UserSystemConfiguration, in settings));
        Assert.Equal(configured, flash.HasSystemSettings());
        if (configured)
        {
            DreamcastFlashSystemConfiguration restored = default;
            Assert.Equal(1, flash.ReadBlock(DreamcastFlashChip.UserPartition,
                DreamcastFlashChip.UserSystemConfiguration, ref restored));
            Assert.Equal((ushort)timeLow, restored.TimeLow);
            Assert.Equal((ushort)timeHigh, restored.TimeHigh);
        }
        flash.ResetUserSettings();
        Assert.False(flash.HasSystemSettings());
    }

    [Fact]
    public void SystemFlashTracksGuestProgrammingWithoutSavingCommandBytes()
    {
        var flash = new DreamcastFlashChip(128 * 1024);
        flash.Data.Fill(0xff);
        flash.MarkSaved();
        flash.Write(0x555, 0xaa, 1);
        flash.Write(0x2aa, 0x55, 1);
        flash.Write(0x555, 0xa0, 1);
        Assert.False(flash.IsModified);
        flash.Write(0x1c100, 0x42, 1);
        Assert.True(flash.IsModified);
        Assert.Equal((byte)0x42, flash.Read8(0x1c100));
        flash.MarkSaved();
        Assert.False(flash.IsModified);
    }

}
