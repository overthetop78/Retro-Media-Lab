using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal abstract unsafe partial class JvsIoBoard
{
    private static readonly bool[] OldCoinChute = new bool[4];

    private byte _nodeId;

    private readonly uint[] _currentMapping = new uint[32];

    private readonly uint[] _p1Mapping = new uint[32];

    private readonly uint[] _p2Mapping = new uint[32];

    private uint _digitalOutput;

    private readonly int[] _coinCount = new int[4];

    protected int PlayerCount;

    protected int DigitalInCount;

    protected int CoinInputCount;

    protected int AnalogCount;

    protected int EncoderCount;

    protected int LightGunCount;

    protected int OutputCount;

    protected bool InitInProgress;

    protected readonly MapleMieImpl Parent;

    protected readonly byte FirstPlayer;

    internal bool LightGunAsAnalog;


    protected JvsIoBoard(byte nodeId, MapleMieImpl parent, int firstPlayer = 0)
    {
        _nodeId = nodeId;
        Parent = parent;
        FirstPlayer = (byte)firstPlayer;
        InitMappings();
    }


    internal uint DigitalOutput => _digitalOutput;

    protected abstract string Id { get; }

}

internal abstract unsafe partial class JvsIoBoard
{
    private static short _rotX;

    private static short _rotY;

}
