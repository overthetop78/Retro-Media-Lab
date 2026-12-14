using System.IO;
using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;

public sealed partial class ScdCdcBindingTests
{
    [Fact]
    public void DocumentedRevisionsSelectTheActualControllerProfile()
    {
        foreach (var sample in new[]
        {
            (ModelConstants.MegaCd, MegaCdHardwareRevisions.OriginalId, Lc8951Profile.Lc8951),
            (ModelConstants.MegaCdSecond, MegaCdHardwareRevisions.FunaiId, Lc8951Profile.Lc89515),
            (ModelConstants.MegaCdSecond, MegaCdHardwareRevisions.SonyId, Lc8951Profile.Lc89515)
        })
        {
            var configuration = new MachineConfiguration(sample.Item1, CoreConstants.Id,
                new Dictionary<string, string> { [SettingsConstants.MegaCdRevision] = sample.Item2 });
            Assert.Equal(sample.Item3, configuration.MegaCdRevision.Profile);
            using var machine = Create(configuration.MegaCdRevision.Profile);
            Assert.Equal(sample.Item3, machine.DataController.Profile);
            machine.DataController.Reset(); machine.DataController.WriteRegister(14, 0x10);
            Assert.Equal(sample.Item3 == Lc8951Profile.Lc89515, machine.DataController.BitClockInverted);
            byte[] state = new byte[Lc8951.ContextSize]; machine.DataController.SaveContext(state);
            using var other = Create(sample.Item3 == Lc8951Profile.Lc8951 ? Lc8951Profile.Lc89515 : Lc8951Profile.Lc8951);
            Assert.False(other.DataController.CanLoadContext(state));
        }
        Assert.Throws<ArgumentException>(() => MegaCdHardwareRevisions.Resolve(MegaCdHardwareRevisions.SonyId, false));
    }

    [Fact]
    public void DestinationsAndContextIdentifiersRemainCompatible()
    {
        using var machine = Create();
        var chip = machine.DataController;
        chip.Initialize();
        var bus = (ILc8951Bus)machine;
        foreach (var route in new (byte destination, byte programControl, byte wordControl, byte index)[]
        {
            (4, 0, 0, 1), (5, 0, 0, 2), (5, 2, 0, 6),
            (7, 0, 5, 3), (7, 0, 4, 4), (7, 0, 0, 5), (7, 0, 1, 7)
        })
        {
            chip.Reset();
            machine.Registers[2].High = route.destination;
            machine.Registers[0].Low = route.programControl;
            machine.Registers[1].Low = route.wordControl;
            chip.WriteRegister(1, 2);
            chip.WriteRegister(2, 31);
            chip.WriteRegister(6, 0);
            byte[] state = new byte[Lc8951.ContextSize];
            chip.SaveContext(state);
            Assert.Equal(route.index, state[Lc8951.LegacyContextSize - 1]);
            chip.ActiveDma = null;
            chip.HaltedDma = null;
            chip.LoadContext(state);
            Assert.Equal(route.index, bus.CaptureTransfer(chip.ActiveDma, chip.HaltedDma));
            byte[] restored = new byte[state.Length];
            chip.SaveContext(restored);
            Assert.Equal(state, restored);
        }
    }

    [Fact]
    public void HostPrefetchCompletionAndReadyFlagKeepTheirOrder()
    {
        using var machine = Create();
        var chip = machine.DataController;
        chip.Initialize(); chip.Reset();
        new byte[] { 0x12, 0x34, 0x56, 0x78 }.CopyTo(chip.Ram);
        machine.Registers[2].High = 2;
        machine.Registers[0x32 >> 1].Low = 0x20;
        chip.WriteRegister(1, 0x42);
        chip.WriteRegister(2, 3);
        chip.WriteRegister(6, 0);
        Assert.Equal(0x1234, machine.Registers[4].Word);
        Assert.Equal(2, chip.DataAddress.Word);
        Assert.Equal(0x42, machine.Registers[2].High);
        Assert.Equal(0x1234, machine.ReadCdcHost(0x42));
        Assert.Equal(0x5678, machine.Registers[4].Word);
        Assert.Equal(4, chip.DataAddress.Word);
        Assert.Equal(0xc2, machine.Registers[2].High);
        Assert.Equal(0x20, machine.PendingInterrupts);
        Assert.Equal(0x5678, machine.ReadCdcHost(0x42));
        Assert.Equal(0x82, machine.Registers[2].High);
        Assert.Equal(4, chip.DataAddress.Word);
    }

    private static Scd Create(Lc8951Profile profile = Lc8951Profile.Lc8951) => new(new Host(), new CartridgeAddressSpace(), new BandLimitedBuffer(4096),
        new BandLimitedBuffer(4096), _ => null, CancellationToken.None, profile);

    private sealed class Host : IScdHost
    {
        private Cpu68000State _state;
        public ref Cpu68000State MainState => ref _state;
        public double MasterClock => 53203424;
        public void RunMain(uint cycles) { }
        public uint ReadMainBus8(uint address) => 0xff;
        public uint ReadMainBus16(uint address) => 0xffff;
        public void WriteMainUnused8(uint address, uint data) { }
        public void WriteMainUnused16(uint address, uint data) { }
        public uint ReadZ80Unused(uint address) => 0xff;
        public void WriteZ80Unused(uint address, uint data) { }
        public void InitializeCdCartridge() { }
        public int MdCartridgeContextSize => 0;
        public int SaveMdCartridgeContext(Span<byte> state) => 0;
        public int LoadMdCartridgeContext(ReadOnlySpan<byte> state) => 0;
        public bool MegaSdEnabled => false;
        public void UpdateMegaSdCdda(uint samples) { }
        public void SynchronizeSubCpu() { }
        public void DetectMainPolling(uint mask) { }
        public void SynchronizeMainPolling(uint mask) { }
    }
}
