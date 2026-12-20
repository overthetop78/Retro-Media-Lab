using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
    internal sealed class BbaHostBinding : IBbaHost
    {
        public long NowNanoseconds => checked((long)DreamcastBoard.Instance.Sh4.GetClockCycles() * 5);
        public int NanosecondsToCycles(long delay) => (int)Math.Min(Sh4Machine.MainClock, delay / 5 + (delay % 5 == 0 ? 0 : 1));
        public bool Enabled => DreamcastNetwork.BroadbandAdapterEnabled;
        public bool IsSupported => DreamcastBoard.Instance.Sh4.Platform.IsConsole || DreamcastBoard.Instance.Sh4.Platform.System == Sh4PlatformSystem.Atomiswave;
        public INetworkSession? Transport => DreamcastNetwork.Transport;
        public int Register(int tag, Func<int, int, int, nint, int> callback) => DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(tag, (a, b, c, d) => callback(a, b, c, d));
        public void Request(int id, int cycles) => DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(id, cycles);
        public void Unregister(int id) => DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(id);
        public void Serialize(BinaryWriter writer, int id) => DreamcastBoard.Instance.Sh4.CapturePeripheralEvent(writer, id);
        public void Deserialize(BinaryReader reader, int id) => DreamcastBoard.Instance.Sh4.RestorePeripheralEvent(reader, id);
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

