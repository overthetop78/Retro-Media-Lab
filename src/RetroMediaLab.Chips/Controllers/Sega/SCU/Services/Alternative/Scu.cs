using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{
    internal sealed record Connections(
        Memory<byte> BackingRegisters,
        Func<uint, byte> ReadByte,
        Func<uint, uint> ReadLong,
        Action<uint, byte> WriteByte,
        Action<uint, uint, uint> BurstCopy,
        Action<ScuInterrupt> MasterInterrupt,
        Action<ScuInterrupt> SlaveInterrupt,
        Func<bool> IsSlaveOn,
        Func<bool> IsStv);

    private const uint ScuMemoryMask = 0xFF;
    private readonly Connections _connections;

    public Scu(Connections connections)
    {
        _connections = connections;
        InitializeRegisters();
    }
}
