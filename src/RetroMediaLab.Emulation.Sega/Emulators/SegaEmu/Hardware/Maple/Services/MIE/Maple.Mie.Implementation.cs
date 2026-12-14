using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl : MapleMie
{
    private const byte AllNodes = 0xff;

    internal readonly List<JvsIoBoard> IoBoards = [];

    private bool _crazyMode;

    private bool _hotd2p;

    private bool _derby;

    private readonly byte[,] _repeatRequests = new byte[32, 256];

    private readonly byte[,] _receiveBuffer = new byte[32, 258];

    private readonly uint[] _receiveLength = new uint[32];

    private readonly byte[] _eeprom = new byte[128];

    private Sh4SerialPipe? _serialPipe;


    public override MapleDeviceType DeviceType => MapleDeviceType.NaomiJamma;

    internal override void SetPipe(Sh4SerialPipe? pipe) => _serialPipe = pipe;

    internal override void UpdateStatus() { }


    public override void Dispose()
    {
        Eeprom = null;
        base.Dispose();
    }

}
