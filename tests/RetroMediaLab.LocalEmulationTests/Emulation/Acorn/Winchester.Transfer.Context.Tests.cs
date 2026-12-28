using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using HostRegisters = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
namespace RetroMediaLab.Tests.Emulation;
public sealed partial class AcornEmuWinchesterStorageTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WinchesterContextResumesAnActiveReadAndHostHandshake(bool halfway)
    {
        using var image = new Image(256, 33);
        _ = SignalStorage(image);
        var bus = new Winchester(true);
        try
        {
            bus.Attach(0, image);
            byte[]? saved = null;
            int writes = 0, bytes = 0, skipped = 0;
            byte Read(int register)
            {
                if (halfway && register == HostRegisters.DataRegister &&
                    (bus.Read(HostRegisters.StatusRegister) & (byte)ScsiBusSignals.ControlData) == 0)
                {
                    if (bytes == 128 && saved is null) { saved = bus.SaveContext(); skipped = bytes; }
                    bytes++;
                }
                return bus.Read((ushort)register);
            }
            void Write(int register, byte value)
            {
                bus.Write((ushort)register, value);
                if (register == HostRegisters.DataRegister && ++writes == 7 && !halfway) saved = bus.SaveContext();
            }
            bool Busy() => (bus.Read(HostRegisters.StatusRegister) & (byte)ScsiBusSignals.Busy) != 0;
            var expected = HostCommand(Read, Write, bus.Tick, Busy, [8, 0, 0, 1, 1, 0]);
            var final = bus.SaveContext();
            Assert.NotNull(saved);
            Assert.True(bus.CanLoadContext(saved));
            bus.LoadContext(saved);
            Assert.Equal(saved, bus.SaveContext());
            var remaining = new List<byte>(); byte? status = null;
            while (Busy())
            {
                var state = WaitHostRequest(register => bus.Read((ushort)register), bus.Tick);
                var value = bus.Read(HostRegisters.DataRegister);
                if ((state & (byte)ScsiBusSignals.ControlData) == 0) remaining.Add(value);
                else if ((state & (byte)ScsiBusSignals.Message) == 0) status = value;
                else Assert.Equal(0, value);
                bus.Tick();
            }
            Assert.Equal(expected.Status, status);
            Assert.Equal(expected.Data.Skip(skipped), remaining);
            Assert.Equal(final, bus.SaveContext());
        }
        finally { bus.Reset(); }
    }
}
