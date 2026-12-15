using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;

public sealed partial class SaturnCdTransferTests
{
    private static SaturnMachine ResetWiringView(Scu scu, SaturnCdBlock block, Ygr019a? chip)
    {
        // Borrow these live components solely to exercise the actual reset-wiring method.
        // No CPUs, video surface, firmware or worker threads are created by this view.
        var machine = (SaturnMachine)RuntimeHelpers.GetUninitializedObject(typeof(SaturnMachine));
        Put(machine, "<Scu>k__BackingField", scu);
        Put(machine, "<CdBlock>k__BackingField", block);
        Put(machine, "_ygr", chip!);
        return machine;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndependentScuResetResynchronizesOnlyTheSelectedCdSource(bool lle)
    {
        var f = new Fixture();
        Scu? scu = null;
        try
        {
            scu = new Scu(new InterruptScuBus(), false);
            scu.Reset();
            var connections = Get<SaturnCdBlock.Connections>(f.Block, "_connections");
            Put(f.Block, "_connections", connections with { SetInterruptLine = scu.SetCdInterruptLine });
            f.Area.Reg.Hirq = 1;
            f.Area.Reg.HirqMask = 1;
            var chip = new Ygr019a(() => { }, () => { }, scu.SetCdInterruptLine);
            var machine = ResetWiringView(scu, f.Block, lle ? chip : null);
            Call(machine, "ResetScu");
            Assert.Equal(lle ? 0u : 0x10000u, scu.ReadLong(0xA4) & 0x10000);
            if (lle)
            {
                chip.LocalWriteWord(0x1E, 1);
                chip.HostWriteWord(0x0C, 1);
                Call(machine, "ResetScu");
                Assert.Equal(0x10000u, scu.ReadLong(0xA4) & 0x10000);
            }
        }
        finally { try { scu?.Dispose(); } finally { f.Dispose(); } }
    }

    [Fact]
    public void ResettingYgrBeforeScuDoesNotRepublishOldHostFlags()
    {
        var f = new Fixture();
        Scu? scu = null;
        try
        {
            scu = new Scu(new InterruptScuBus(), false);
            scu.Reset();
            var chip = new Ygr019a(() => { }, () => { }, scu.SetCdInterruptLine);
            var machine = ResetWiringView(scu, f.Block, chip);
            chip.LocalWriteWord(0x1E, 1);
            chip.HostWriteWord(0x0C, 1);
            Assert.Equal(0x10000u, scu.ReadLong(0xA4) & 0x10000);
            chip.Reset();
            Call(machine, "ResetScu");
            Assert.Equal(0u, scu.ReadLong(0xA4) & 0x10000);
            Assert.Equal(0, chip.HostReadWord(8));
            Assert.Equal(0, chip.HostReadWord(0x0C));
        }
        finally { try { scu?.Dispose(); } finally { f.Dispose(); } }
    }
}
