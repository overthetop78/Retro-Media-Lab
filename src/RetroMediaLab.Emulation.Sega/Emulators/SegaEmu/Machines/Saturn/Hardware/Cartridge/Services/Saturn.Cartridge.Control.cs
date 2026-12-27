using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory.SaturnMemoryImage;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge
{

    public bool Initialize(CartridgeType type, Stream? image)
    {
        _type = type;
        _cartridgeId = 0xFF;
        _rom = [];
        _dram = [];
        _backupRam = [];

        _cs0ReadByte = DummyCs0ReadByte;
        _cs0WriteByte = DummyCs0WriteByte;
        _cs0ReadWord = DummyCs0ReadWord;
        _cs0WriteWord = DummyCs0WriteWord;
        _cs0ReadLong = DummyCs0ReadLong;
        _cs0WriteLong = DummyCs0WriteLong;
        _cs1ReadByte = DummyCs1ReadByte;
        _cs1WriteByte = DummyCs1WriteByte;
        _cs1ReadWord = DummyCs1ReadWord;
        _cs1WriteWord = DummyCs1WriteWord;
        _cs1ReadLong = DummyCs1ReadLong;
        _cs1WriteLong = DummyCs1WriteLong;
        _cs2ReadByte = DummyCs2ReadByte;
        _cs2WriteByte = DummyCs2WriteByte;

        switch (type)
        {
            case CartridgeType.ActionReplay:
                _rom = new byte[0x40000];
                _dram = new byte[0x400000];
                _cartridgeId = 0x5C;
                if (!Load(_rom, SaturnMemoryImageLayout.WordSwapped, image))
                    return false;

                _vendorId = 0x1F;
                _deviceId = 0xD5;
                _flashState0 = FlashState.Read;
                _flashState1 = FlashState.Read;
                _cs0ReadByte = AR4MCs0ReadByte;
                _cs0WriteByte = AR4MCs0WriteByte;
                _cs0ReadWord = AR4MCs0ReadWord;
                _cs0WriteWord = AR4MCs0WriteWord;
                _cs0ReadLong = AR4MCs0ReadLong;
                _cs0WriteLong = AR4MCs0WriteLong;
                break;
            case CartridgeType.BackupRam4Mbit:
                _backupRam = new byte[0x100000];
                _cartridgeId = 0x21;
                if (!Load(_backupRam, SaturnMemoryImageLayout.Linear, image))
                    _formatBackupRam(_backupRam);

                _cs1ReadByte = BUP4MBITCs1ReadByte;
                _cs1WriteByte = BUP4MBITCs1WriteByte;
                _cs1ReadWord = BUP4MBITCs1ReadWord;
                _cs1WriteWord = BUP4MBITCs1WriteWord;
                _cs1ReadLong = BUP4MBITCs1ReadLong;
                _cs1WriteLong = BUP4MBITCs1WriteLong;
                break;
            case CartridgeType.BackupRam8Mbit:
                _backupRam = new byte[0x200000];
                _cartridgeId = 0x22;
                if (!Load(_backupRam, SaturnMemoryImageLayout.Linear, image))
                    _formatBackupRam(_backupRam);

                _cs1ReadByte = BUP8MBITCs1ReadByte;
                _cs1WriteByte = BUP8MBITCs1WriteByte;
                _cs1ReadWord = BUP8MBITCs1ReadWord;
                _cs1WriteWord = BUP8MBITCs1WriteWord;
                _cs1ReadLong = BUP8MBITCs1ReadLong;
                _cs1WriteLong = BUP8MBITCs1WriteLong;
                break;
            case CartridgeType.BackupRam16Mbit:
                _backupRam = new byte[0x400000];
                _cartridgeId = 0x23;
                if (!Load(_backupRam, SaturnMemoryImageLayout.Linear, image))
                    _formatBackupRam(_backupRam);

                _cs1ReadByte = BUP16MBITCs1ReadByte;
                _cs1WriteByte = BUP16MBITCs1WriteByte;
                _cs1ReadWord = BUP16MBITCs1ReadWord;
                _cs1WriteWord = BUP16MBITCs1WriteWord;
                _cs1ReadLong = BUP16MBITCs1ReadLong;
                _cs1WriteLong = BUP16MBITCs1WriteLong;
                break;
            case CartridgeType.BackupRam32Mbit:
                _backupRam = new byte[0x800000];
                _cartridgeId = 0x24;
                if (!Load(_backupRam, SaturnMemoryImageLayout.Linear, image))
                    _formatBackupRam(_backupRam);

                _cs1ReadByte = BUP32MBITCs1ReadByte;
                _cs1WriteByte = BUP32MBITCs1WriteByte;
                _cs1ReadWord = BUP32MBITCs1ReadWord;
                _cs1WriteWord = BUP32MBITCs1WriteWord;
                _cs1ReadLong = BUP32MBITCs1ReadLong;
                _cs1WriteLong = BUP32MBITCs1WriteLong;
                break;
            case CartridgeType.Dram8Mbit:
                _dram = new byte[0x100000];
                _cartridgeId = 0x5A;
                _cs0ReadByte = DRAM8MBITCs0ReadByte;
                _cs0WriteByte = DRAM8MBITCs0WriteByte;
                _cs0ReadWord = DRAM8MBITCs0ReadWord;
                _cs0WriteWord = DRAM8MBITCs0WriteWord;
                _cs0ReadLong = DRAM8MBITCs0ReadLong;
                _cs0WriteLong = DRAM8MBITCs0WriteLong;
                break;
            case CartridgeType.Dram32Mbit:
                _dram = new byte[0x400000];
                _cartridgeId = 0x5C;
                _cs0ReadByte = DRAM32MBITCs0ReadByte;
                _cs0WriteByte = DRAM32MBITCs0WriteByte;
                _cs0ReadWord = DRAM32MBITCs0ReadWord;
                _cs0WriteWord = DRAM32MBITCs0WriteWord;
                _cs0ReadLong = DRAM32MBITCs0ReadLong;
                _cs0WriteLong = DRAM32MBITCs0WriteLong;
                break;
            case CartridgeType.Netlink:
                return false;
            case CartridgeType.Rom16Mbit:
                _rom = new byte[0x200000];
                if (!Load(_rom, SaturnMemoryImageLayout.Linear, image))
                    return false;

                _cs0ReadByte = ROM16MBITCs0ReadByte;
                _cs0WriteByte = ROM16MBITCs0WriteByte;
                _cs0ReadWord = ROM16MBITCs0ReadWord;
                _cs0WriteWord = ROM16MBITCs0WriteWord;
                _cs0ReadLong = ROM16MBITCs0ReadLong;
                _cs0WriteLong = ROM16MBITCs0WriteLong;
                break;
            case CartridgeType.JapaneseModem:
                _cs0ReadByte = SaturnJapaneseModem.Cs0ReadByte;
                _cs0ReadWord = SaturnJapaneseModem.Cs0ReadWord;
                _cs0ReadLong = SaturnJapaneseModem.Cs0ReadLong;

                _cs1ReadByte = SaturnJapaneseModem.Cs1ReadByte;
                _cs1ReadWord = SaturnJapaneseModem.Cs1ReadWord;
                _cs1ReadLong = SaturnJapaneseModem.Cs1ReadLong;
                _cs1WriteByte = SaturnJapaneseModem.Cs1WriteByte;
                _cs1WriteWord = SaturnJapaneseModem.Cs1WriteWord;
                _cs1WriteLong = SaturnJapaneseModem.Cs1WriteLong;

                _cs2ReadByte = SaturnJapaneseModem.Cs2ReadByte;
                _cs2WriteByte = SaturnJapaneseModem.Cs2WriteByte;
                break;
            case CartridgeType.UsbDevelopment:
                _rom = new byte[0x40000];
                _dram = new byte[0x400000];
                _cartridgeId = 0;
                if (!Load(_rom, SaturnMemoryImageLayout.WordSwapped, image))
                    return false;

                _vendorId = 0xBF;
                _deviceId = 0xB5;
                _flashState0 = FlashState.Read;
                _flashState1 = FlashState.Read;
                _cs0ReadByte = AR4MCs0ReadByte;
                _cs0WriteByte = AR4MCs0WriteByte;
                _cs0ReadWord = AR4MCs0ReadWord;
                _cs0WriteWord = AR4MCs0WriteWord;
                _cs0ReadLong = AR4MCs0ReadLong;
                _cs0WriteLong = AR4MCs0WriteLong;
                break;
        }

        return true;
    }

    public bool Flush(Stream? image)
    {
        if (_type == CartridgeType.ActionReplay && _rom.Length != 0)
            return Save(_rom, SaturnMemoryImageLayout.WordSwapped, image);

        if (_backupRam.Length != 0)
            return Save(_backupRam, SaturnMemoryImageLayout.Linear, image);

        return true;
    }

}
