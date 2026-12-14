using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu.Modem;
internal sealed class DreamcastModemTestHost : IDreamcastModemHost, IBbaHost, IDisposable
{
    private readonly Dictionary<int, Func<int>> _callbacks = [];
    private readonly Dictionary<int, int> _pending = [];
    private int _nextId;
    public int ClockFrequency => 200_000_000;
    public ulong NowTicks { get; set; } = 1;
    public string GameId { get; set; } = string.Empty;
    public TestSession Session { get; } = new();
    public INetworkSession NetworkSession => Session;
    public INetworkSession Transport => Session;
    public int RegistrationCount => _callbacks.Count;
    public bool Interrupt { get; private set; }
    public bool PciInterrupt { get; private set; }
    public bool Enabled => true;
    public bool IsSupported => true;
    public long NowNanoseconds => (long)NowTicks * 5;

    public int NanosecondsToCycles(long delay) => (int)((delay + 4) / 5);
    public List<(int Address, int Width)> UnsupportedAccesses { get; } = [];

    public int Register(Func<int> callback)
    {
        int id = ++_nextId;
        _callbacks.Add(id, callback);
        return id;
    }

    public int Register(int tag, Func<int, int, int, nint, int> callback) => Register(() => callback(tag, 0, 0, 0));
    public void Request(int id, int ticks)
    {
        if (ticks < 0)
            _pending.Remove(id);
        else
            _pending[id] = ticks;
    }

    public void Unregister(int id)
    {
        _callbacks.Remove(id);
        _pending.Remove(id);
    }

    public void CaptureTimer(BinaryWriter writer, int id) => writer.Write(_pending.GetValueOrDefault(id, -1));
    public void RestoreTimer(BinaryReader reader, int id)
    {
        int ticks = reader.ReadInt32();
        if (ticks >= 0)
            _pending[id] = ticks;
        else
            _pending.Remove(id);
    }

    public void Serialize(BinaryWriter writer, int id) => CaptureTimer(writer, id);
    public void Deserialize(BinaryReader reader, int id) => RestoreTimer(reader, id);
    public void SetInterrupt(bool asserted) => Interrupt = asserted;
    public void SetPciInterrupt(bool asserted) => PciInterrupt = asserted;
    public void ReportUnsupportedDspAccess(int address, int width) => UnsupportedAccesses.Add((address, width));
    public void ValidatePciBar(int region, ulong size)
    {
        Assert.InRange(region, 0, 6);
        Assert.NotEqual(0uL, size);
        Assert.Equal(0uL, size & (size - 1));
    }

    public void Step()
    {
        var next = _pending.MinBy(pair => pair.Value);
        foreach (int id in _pending.Keys.ToArray())
            _pending[id] -= next.Value;
        NowTicks += (ulong)next.Value;
        _pending.Remove(next.Key);
        int period = _callbacks[next.Key]();
        if (period > 0)
            Request(next.Key, period);
    }

    public void Dispose()
    {
        _pending.Clear();
        _callbacks.Clear();
        Session.Dispose();
    }

    internal sealed class TestSession : INetworkSession
    {
        public int Stops { get; private set; }

        public bool Start() => true;
        public void Stop() => Stops++;
        public void WriteModem(byte value)
        {
        }

        public int ReadModem() => -1;
        public int ModemAvailable() => 0;
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
        {
        }

        public void Dispose() => Stop();
    }
}
