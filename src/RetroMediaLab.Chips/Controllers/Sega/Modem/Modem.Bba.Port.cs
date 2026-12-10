using System.IO;
using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

public interface IModemBbaNetworkService : IDisposable
{
    bool Start();
    void Stop();
    void WriteModem(byte value);
    int ReadModem();
    int ModemAvailable();
    void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}

public static class ModemBbaPort
{
    private static IBbaPeripheral? _broadband;
    public static IBbaHost BroadbandHost { get; } = new BroadbandHostBinding();
    public static void BindBroadbandAdapter(IBbaPeripheral peripheral) => _broadband = peripheral;
    public static uint ReadBroadbandMemory(uint address, uint size) => _broadband?.ReadMem(address, size) ?? uint.MaxValue;
    public static void WriteBroadbandMemory(uint address, uint data, uint size) => _broadband?.WriteMem(address, data, size);
    public static void TerminateBroadbandAdapter() => _broadband?.Term();

    internal static IModemBbaNetworkService? Transport { get; private set; }

    public static void BindTransport(IModemBbaNetworkService? transport) => Transport = transport;
    public static bool BroadbandAdapterEnabled
    {
        get => Sh4Configuration.EmulateBba;
        set => Sh4Configuration.EmulateBba = value;
    }

    public static void ReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => TryReceiveBroadbandFrame(frame);
    public static int TryReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => _broadband?.ReceiveFrame(frame) ?? 0;
    public static void ConfigureBroadbandMacAddress(ReadOnlySpan<byte> address) => _broadband?.ConfigureMacAddress(address);
    public static void ResetBroadbandAdapter(bool hard) => _broadband?.Reset(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => _broadband?.Serialize(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => _broadband?.Deserialize(reader, version);
    public static void SerializeModem(BinaryWriter writer) => DreamcastModem.Serialize(writer);
    public static void DeserializeModem(BinaryReader reader, int version) => DreamcastModem.Deserialize(reader, version);
    private sealed class BroadbandHostBinding : IBbaHost
    {
        public long NowNanoseconds => checked((long)Sh4Machine.GetClockCycles() * 5);
        public int NanosecondsToCycles(long delay) => (int)Math.Min(Sh4Scheduler.MainClock, delay / 5 + (delay % 5 == 0 ? 0 : 1));
        public bool Enabled => BroadbandAdapterEnabled;
        public bool IsSupported => Sh4DreamcastRuntime.Platform.IsConsole || Sh4DreamcastRuntime.Platform.IsAtomiswave;
        public IModemBbaNetworkService? Transport => ModemBbaPort.Transport;
        public int Register(int tag, Func<int, int, int, nint, int> callback) => Sh4DreamcastRuntime.Scheduler.Register(tag, (a, b, c, d) => callback(a, b, c, d));
        public void Request(int id, int cycles) => Sh4DreamcastRuntime.Scheduler.Request(id, cycles);
        public void Unregister(int id) => Sh4DreamcastRuntime.Scheduler.Unregister(id);
        public void Serialize(BinaryWriter writer, int id) => Sh4DreamcastRuntime.Scheduler.Serialize(writer, id);
        public void Deserialize(BinaryReader reader, int id) => Sh4DreamcastRuntime.Scheduler.Deserialize(reader, id);
        public void SetPciInterrupt(bool asserted)
        {
            if (asserted) HollyInterruptController.RaiseInterrupt(HollyInterruptId.ExpPci);
            else HollyInterruptController.CancelInterrupt(HollyInterruptId.ExpPci);
        }
        public void ValidatePciBar(int region, ulong size)
        {
            Sh4HostRuntime.Verify(region >= 0);
            Sh4HostRuntime.Verify(region < 7);
            Sh4HostRuntime.Verify(size != 0 && (size & (size - 1)) == 0);
        }
    }
}
