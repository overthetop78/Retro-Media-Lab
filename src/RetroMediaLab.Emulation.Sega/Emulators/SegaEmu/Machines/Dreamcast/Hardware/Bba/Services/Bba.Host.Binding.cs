using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
    internal sealed class BbaHostBinding : IBbaHost
    {
        public long NowNanoseconds => checked((long)Sh4Machine.GetClockCycles() * 5);
        public int NanosecondsToCycles(long delay) => (int)Math.Min(Sh4Machine.MainClock, delay / 5 + (delay % 5 == 0 ? 0 : 1));
        public bool Enabled => DreamcastNetwork.BroadbandAdapterEnabled;
        public bool IsSupported => Sh4Machine.Platform.IsConsole || Sh4Machine.Platform.System == Sh4PlatformSystem.Atomiswave;
        public INetworkSession? Transport => DreamcastNetwork.Transport;
        public int Register(int tag, Func<int, int, int, nint, int> callback) => Sh4Machine.RegisterPeripheralEvent(tag, (a, b, c, d) => callback(a, b, c, d));
        public void Request(int id, int cycles) => Sh4Machine.RequestPeripheralEvent(id, cycles);
        public void Unregister(int id) => Sh4Machine.UnregisterPeripheralEvent(id);
        public void Serialize(BinaryWriter writer, int id) => Sh4Machine.CapturePeripheralEvent(writer, id);
        public void Deserialize(BinaryReader reader, int id) => Sh4Machine.RestorePeripheralEvent(reader, id);
        public void SetPciInterrupt(bool asserted)
        {
            DreamcastNetwork.PciInterruptChanged?.Invoke(asserted);
        }
        public void ValidatePciBar(int region, ulong size)
        {
            Sh4Machine.Verify(region >= 0);
            Sh4Machine.Verify(region < 7);
            Sh4Machine.Verify(size != 0 && (size & (size - 1)) == 0);
        }
    }

