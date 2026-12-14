using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Chips.Network.Rockwell.R6785;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu.Modem;
public sealed class DreamcastModemTests
{
    [Fact]
    public void RestoringAnInactiveModemDoesNotStopTheSharedBbaTransport()
    {
        using var host = new DreamcastModemTestHost();
        using var modem = new DreamcastModem(host);
        modem.Initialize();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);
        modem.CaptureContext(writer);
        stream.Position = 0;
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
        Assert.True(host.Session.Start());
        int stops = host.Session.Stops;
        modem.RestoreContext(reader);
        Assert.Equal(stops, host.Session.Stops);
    }

    [Theory]
    [InlineData(DreamcastModemRevisions.R678517Id, R6785Revision.R6785_17)]
    [InlineData(DreamcastModemRevisions.R678518Id, R6785Revision.R6785_18)]
    [InlineData(DreamcastModemRevisions.R678519Id, R6785Revision.R6785_19)]
    public void ExplicitSelectionReachesTheAssembledModem(string id, R6785Revision expected)
    {
        using var host = new DreamcastModemTestHost();
        using var modem = new DreamcastModem(host, DreamcastModemRevisions.Resolve(id));
        Assert.Equal(expected, modem.Chip.Revision);
        Assert.Throws<ArgumentOutOfRangeException>(() => DreamcastModemRevisions.Resolve("unknown"));
        modem.Initialize();
        modem.Write(0x600480, 0, 1);
        modem.Write(0x600480, 1, 1);
        host.Step();
        host.Step();
        modem.Write(0x60047c, 0x10, 1);
        modem.Write(0x600470, 0xe4, 1);
        modem.Write(0x600474, 0x82, 1);
        Assert.True(host.Interrupt);
        modem.Write(0x60047c, 0x10, 1);
        Assert.False(host.Interrupt);
    }

    [Fact]
    public void G2IdentityResetAndNativeRegistersRemainSeparated()
    {
        using var host = new DreamcastModemTestHost();
        using var modem = new DreamcastModem(host);
        modem.Initialize();
        Assert.Equal(1, host.RegistrationCount);
        Assert.Equal(2u, modem.Read(0x600000, 1));
        Assert.Equal(0x10u, modem.Read(0x600004, 1));
        Assert.Equal(0x10u, modem.Read(0x6003fc, 1));
        modem.Write(0x600000, 0xff, 1);
        Assert.Equal(2u, modem.Read(0x600000, 1));
        modem.Write(0x600480, 0, 1);
        modem.Write(0x600480, 0x80, 1);
        Assert.Equal(R6785OperatingState.DspTest, modem.Chip.OperatingState);
        Assert.Equal(0x80u, modem.Read(0x600480, 1));
        Assert.Equal(0xeau, modem.Read(0x600474, 1));
        host.Step();
        Assert.Equal(10_000_001uL, host.NowTicks);
        Assert.Equal(0xf0u, modem.Read(0x60046c, 1));
        Assert.Equal(0x80u, modem.Read(0x600480, 1));
        host.Step();
        Assert.Equal(0u, modem.Read(0x600480, 1));
        Assert.Equal(0x76u, modem.Read(0x600448, 1));
        Assert.Equal(0u, modem.Read(0x600484, 1));
        modem.Terminate();
        Assert.Equal(0, host.RegistrationCount);
    }

    [Fact]
    public void BoardContextRestoresResetByteAndPendingSelfTest()
    {
        using var host = new DreamcastModemTestHost();
        using var modem = new DreamcastModem(host);
        using var otherHost = new DreamcastModemTestHost();
        using var other = new DreamcastModem(otherHost);
        modem.Initialize();
        other.Initialize();
        modem.Write(0x600480, 0, 1);
        modem.Write(0x600480, 7, 1);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);
        modem.CaptureContext(writer);
        stream.Position = 0;
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
        other.RestoreContext(reader);
        Assert.Equal(stream.Length, stream.Position);
        Assert.Equal(modem.Read(0x600480, 1), other.Read(0x600480, 1));
        for (int step = 0; step < 2; step++)
        {
            host.Step();
            otherHost.Step();
            for (uint register = 0; register <= 32; register++)
                Assert.Equal(modem.Read(0x600400 + register * 4, 1), other.Read(0x600400 + register * 4, 1));
        }
    }

    [Theory]
    [InlineData("HDR-0113", true)]
    [InlineData("HDR-0091", true)]
    [InlineData("OTHER", false)]
    public void GameConfigurationOverrideRemainsInTheDreamcastBoard(string gameId, bool expected)
    {
        using var host = new DreamcastModemTestHost
        {
            GameId = gameId
        };
        using var modem = new DreamcastModem(host);
        Assert.Equal(expected, modem.TryGetConnectionConfiguration(out byte configuration));
        if (expected)
            Assert.Equal(0xce, configuration);
    }

    [Fact]
    public void BbaUsesTheMovedHostAndKeepsMacAndContextIndependent()
    {
        using var host = new DreamcastModemTestHost();
        using var otherHost = new DreamcastModemTestHost();
        var bba = new Bba(host);
        var other = new Bba(otherHost);
        try
        {
            bba.ConfigureMacAddress(new byte[] { 2, 1, 2, 3, 4, 5 });
            other.ConfigureMacAddress(new byte[] { 4, 5, 6, 7, 8, 9 });
            bba.Reset(true);
            other.Reset(true);
            bba.WriteMem(0x1418, 1, 1);
            other.WriteMem(0x1418, 1, 1);
            Assert.Equal(0x53504147u, bba.ReadMem(0x1400, 4));
            Assert.Equal(2u, bba.ReadMem(0x1700, 1));
            Assert.Equal(4u, other.ReadMem(0x1700, 1));
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);
            bba.Serialize(writer);
            stream.Position = 0;
            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
            other.Deserialize(reader, int.MaxValue);
            Assert.Equal(stream.Length, stream.Position);
            Assert.Equal(2u, other.ReadMem(0x1700, 1));
        }
        finally
        {
            try
            {
                bba.Term();
            }
            finally
            {
                other.Term();
            }
        }

        Assert.Equal(0, host.RegistrationCount);
        Assert.Equal(0, otherHost.RegistrationCount);
    }

    [Theory]
    [InlineData(811)]
    [InlineData(859)]
    public void LegacyDreamcastStateVersionIsRejectedBeforeRestoringHardware(int version)
    {
        byte[] bytes = BitConverter.GetBytes(version);
        Assert.Throws<RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastStateException>(() =>
        {
            using var state = new RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastStateDeserializer(bytes);
        });
    }
}
