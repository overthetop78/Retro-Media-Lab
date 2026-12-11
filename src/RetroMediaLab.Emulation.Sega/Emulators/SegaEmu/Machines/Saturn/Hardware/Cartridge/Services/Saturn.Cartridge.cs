using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private byte _flashRegister0;
    private byte _flashRegister1;
    private byte _vendorId = 0x1F;
    private byte _deviceId = 0xD5;
    private FlashState _flashState0;
    private FlashState _flashState1;
    private readonly byte[] _flashBuffer0 = new byte[128];
    private readonly byte[] _flashBuffer1 = new byte[128];

    private byte[] _rom = [];
    private byte[] _dram = [];
    private byte[] _backupRam = [];

    private CartridgeType _type;
    private byte _cartridgeId = 0xFF;
    private Func<TSh2, uint, byte> _cs0ReadByte = DummyCs0ReadByte;
    private Action<TSh2, uint, byte> _cs0WriteByte = DummyCs0WriteByte;
    private Func<TSh2, uint, ushort> _cs0ReadWord = DummyCs0ReadWord;
    private Action<TSh2, uint, ushort> _cs0WriteWord = DummyCs0WriteWord;
    private Func<TSh2, uint, uint> _cs0ReadLong = DummyCs0ReadLong;
    private Action<TSh2, uint, uint> _cs0WriteLong = DummyCs0WriteLong;
    private Func<TSh2, uint, byte> _cs1ReadByte = DummyCs1ReadByte;
    private Action<TSh2, uint, byte> _cs1WriteByte = DummyCs1WriteByte;
    private Func<TSh2, uint, ushort> _cs1ReadWord = DummyCs1ReadWord;
    private Action<TSh2, uint, ushort> _cs1WriteWord = DummyCs1WriteWord;
    private Func<TSh2, uint, uint> _cs1ReadLong = DummyCs1ReadLong;
    private Action<TSh2, uint, uint> _cs1WriteLong = DummyCs1WriteLong;
    private Func<TSh2, uint, byte> _cs2ReadByte = DummyCs2ReadByte;
    private Action<TSh2, uint, byte> _cs2WriteByte = DummyCs2WriteByte;
    private readonly SaturnCartridgeChipSelect<TSh2> _cs1;

    private readonly Action<byte[]> _formatBackupRam;

    public SaturnCartridge(Action<byte[]> formatBackupRam)
    {
        _formatBackupRam = formatBackupRam;
        _cs1 = new SaturnCartridgeChipSelect<TSh2>(
            () => _cartridgeId,
            (sh, address) => _cs1ReadByte(sh, address),
            (sh, address) => _cs1ReadWord(sh, address),
            (sh, address) => _cs1ReadLong(sh, address),
            (sh, address, value) => _cs1WriteByte(sh, address, value),
            (sh, address, value) => _cs1WriteWord(sh, address, value),
            (sh, address, value) => _cs1WriteLong(sh, address, value));
    }

    public byte CartridgeId => _cartridgeId;

}
