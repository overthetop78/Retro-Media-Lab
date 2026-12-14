using System.IO;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal interface IDreamcastModemHost
{
    int ClockFrequency { get; }

    ulong NowTicks { get; }

    string GameId { get; }

    INetworkSession? NetworkSession { get; }

    int Register(Func<int> callback);
    void Request(int id, int ticks);
    void Unregister(int id);
    void CaptureTimer(BinaryWriter writer, int id);
    void RestoreTimer(BinaryReader reader, int id);
    void SetInterrupt(bool asserted);
    void ReportUnsupportedDspAccess(int address, int width);
}
