using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
    internal sealed class BbaHostBinding(DreamcastEmulator owner, DreamcastNetwork network) : IBbaHost
    {
        public long NowNanoseconds => checked((long)owner.Sh4.GetClockCycles() * 5);
        public int NanosecondsToCycles(long delay) => (int)Math.Min(Sh4Machine.MainClock, delay / 5 + (delay % 5 == 0 ? 0 : 1));
        public bool Enabled => network.BroadbandAdapterEnabled;
        public bool IsSupported => owner.Sh4.Platform.IsConsole || owner.Sh4.Platform.System == Sh4PlatformSystem.Atomiswave;
        public INetworkSession? Transport => network.Transport;
        public int Register(int tag, Func<int, int, int, nint, int> callback) => owner.Sh4.RegisterPeripheralEvent(tag, (a, b, c, d) => callback(a, b, c, d));
        public void Request(int id, int cycles) => owner.Sh4.RequestPeripheralEvent(id, cycles);
        public void Unregister(int id) => owner.Sh4.UnregisterPeripheralEvent(id);
        public void Serialize(BinaryWriter writer, int id) => owner.Sh4.CapturePeripheralEvent(writer, id);
        public void Deserialize(BinaryReader reader, int id) => owner.Sh4.RestorePeripheralEvent(reader, id);
        public void SetPciInterrupt(bool asserted)
        {
            network.PciInterruptChanged?.Invoke(asserted);
        }
        public void ValidatePciBar(int region, ulong size)
        {
            Sh4Machine.Verify(region >= 0);
            Sh4Machine.Verify(region < 7);
            Sh4Machine.Verify(size != 0 && (size & (size - 1)) == 0);
        }
    }

