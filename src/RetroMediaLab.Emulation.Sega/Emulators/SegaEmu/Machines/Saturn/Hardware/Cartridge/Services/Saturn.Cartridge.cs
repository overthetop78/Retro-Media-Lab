using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge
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
    private Func<uint, byte> _cs0ReadByte = DummyCs0ReadByte;
    private Action<uint, byte> _cs0WriteByte = DummyCs0WriteByte;
    private Func<uint, ushort> _cs0ReadWord = DummyCs0ReadWord;
    private Action<uint, ushort> _cs0WriteWord = DummyCs0WriteWord;
    private Func<uint, uint> _cs0ReadLong = DummyCs0ReadLong;
    private Action<uint, uint> _cs0WriteLong = DummyCs0WriteLong;
    private Func<uint, byte> _cs1ReadByte = DummyCs1ReadByte;
    private Action<uint, byte> _cs1WriteByte = DummyCs1WriteByte;
    private Func<uint, ushort> _cs1ReadWord = DummyCs1ReadWord;
    private Action<uint, ushort> _cs1WriteWord = DummyCs1WriteWord;
    private Func<uint, uint> _cs1ReadLong = DummyCs1ReadLong;
    private Action<uint, uint> _cs1WriteLong = DummyCs1WriteLong;
    private Func<uint, byte> _cs2ReadByte = DummyCs2ReadByte;
    private Action<uint, byte> _cs2WriteByte = DummyCs2WriteByte;
    private readonly SaturnCartridgeChipSelect _cs1;

    private readonly Action<byte[]> _formatBackupRam;

    public SaturnCartridge(Action<byte[]> formatBackupRam)
    {
        _formatBackupRam = formatBackupRam;
        _cs1 = new SaturnCartridgeChipSelect(
            () => _cartridgeId,
            (address) => _cs1ReadByte(address),
            (address) => _cs1ReadWord(address),
            (address) => _cs1ReadLong(address),
            (address, value) => _cs1WriteByte(address, value),
            (address, value) => _cs1WriteWord(address, value),
            (address, value) => _cs1WriteLong(address, value));
    }

    public byte CartridgeId => _cartridgeId;

}
