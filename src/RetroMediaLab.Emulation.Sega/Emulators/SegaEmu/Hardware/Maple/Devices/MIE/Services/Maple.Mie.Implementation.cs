using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;





namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl : MapleMie
{
    private const byte AllNodes = 0xff;

    internal readonly List<JvsIoBoard> IoBoards = [];

    private bool _crazyMode;

    private bool _hotd2p;

    private bool _derby;

    private readonly byte[,] _repeatRequests = new byte[JvsNodeCount, JvsCommandCapacity];

    private readonly byte[,] _receiveBuffer = new byte[JvsNodeCount, JvsReceiveCapacity];

    private readonly uint[] _receiveLength = new uint[JvsNodeCount];

    private readonly byte[] _eeprom = new byte[128];

    private Sh4SerialPipe? _serialPipe;


    public override MapleDeviceType DeviceType => MapleDeviceType.NaomiJamma;

    internal override void SetPipe(Sh4SerialPipe? pipe) => _serialPipe = pipe;

    internal override void UpdateStatus() { }


    public override void Dispose()
    {
        if (ReferenceEquals(Machine.Arcade.Eeprom, _eeprom))
            Machine.Arcade.Eeprom = null;
        base.Dispose();
    }

}
