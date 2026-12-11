using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private enum FlashState
    {
        Read,
        SoftwareDataProtection,
        Command,
        Identification,
        IdentificationSoftwareDataProtection,
        IdentificationCommand,
        WriteBuffer,
        WriteArray
    }

    private byte FlashCs0ReadByte(uint address, Func<uint, byte> readRomByte)
    {
        bool odd = (address & 1) != 0;
        ref FlashState state = ref (odd ? ref _flashState1 : ref _flashState0);
        ref byte register = ref (odd ? ref _flashRegister1 : ref _flashRegister0);

        switch (state)
        {
            case FlashState.Identification:
            case FlashState.IdentificationSoftwareDataProtection:
            case FlashState.IdentificationCommand:
                return (address & 2) != 0 ? _deviceId : _vendorId;
            case FlashState.WriteArray:
                register ^= 0x02;
                goto case FlashState.WriteBuffer;
            case FlashState.WriteBuffer:
                return register;
            case FlashState.SoftwareDataProtection:
            case FlashState.Command:
                state = FlashState.Read;
                goto case FlashState.Read;
            case FlashState.Read:
            default:
                return readRomByte(address);
        }
    }

    private ushort FlashCs0ReadWord(uint address, Func<uint, byte> readRomByte) =>
        (ushort)((FlashCs0ReadByte(address, readRomByte) << 8) | FlashCs0ReadByte(address + 1, readRomByte));

    private uint FlashCs0ReadLong(uint address, Func<uint, byte> readRomByte) =>
        ((uint)FlashCs0ReadWord(address, readRomByte) << 16) | FlashCs0ReadWord(address + 2, readRomByte);

    private void FlashCs0WriteByte(uint address, byte value, Action<uint, byte> writeRomByte)
    {
        bool odd = (address & 1) != 0;
        ref FlashState state = ref (odd ? ref _flashState1 : ref _flashState0);
        byte[] buffer = odd ? _flashBuffer1 : _flashBuffer0;

        switch (state)
        {
            case FlashState.Read:
                if ((address & 0xFFFE) == 0xAAAA && value == 0xAA)
                    state = FlashState.SoftwareDataProtection;
                return;
            case FlashState.WriteBuffer:
                buffer[(address >> 1) & 0x7F] = value;
                if (((address >> 1) & 0x7F) == 0x7F)
                {
                    uint lane = address & 1;
                    address &= 0xFFFFFF00;
                    for (uint index = 0; index <= 127; index++)
                        writeRomByte(address + index * 2 + lane, buffer[index]);
                    state = FlashState.Read;
                }
                return;
            case FlashState.SoftwareDataProtection:
                state = (address & 0xFFFE) == 0x5554 && value == 0x55
                    ? FlashState.Command
                    : FlashState.Read;
                return;
            case FlashState.Identification:
                state = (address & 0xFFFE) == 0xAAAA && value == 0xAA
                    ? FlashState.IdentificationSoftwareDataProtection
                    : FlashState.Identification;
                return;
            case FlashState.IdentificationSoftwareDataProtection:
                state = (address & 0xFFFE) == 0x5554 && value == 0x55
                    ? FlashState.Read
                    : FlashState.Identification;
                return;
            case FlashState.IdentificationCommand:
                state = (address & 0xFFFE) == 0xAAAA && value == 0xF0
                    ? FlashState.Read
                    : FlashState.Identification;
                return;
            case FlashState.Command:
                if ((address & 0xFFFE) != 0xAAAA)
                {
                    state = FlashState.Read;
                    return;
                }

                switch (value)
                {
                    case 0xA0:
                        state = FlashState.WriteBuffer;
                        return;
                    case 0x90:
                        state = FlashState.Identification;
                        return;
                    default:
                        state = FlashState.Read;
                        return;
                }
            default:
                break;
        }
    }

    private void FlashCs0WriteWord(uint address, ushort value, Action<uint, byte> writeRomByte)
    {
        FlashCs0WriteByte(address, (byte)(value >> 8), writeRomByte);
        FlashCs0WriteByte(address + 1, (byte)(value & 0xFF), writeRomByte);
    }

    private void FlashCs0WriteLong(uint address, uint value, Action<uint, byte> writeRomByte)
    {
        FlashCs0WriteWord(address, (ushort)(value >> 16), writeRomByte);
        FlashCs0WriteWord(address + 2, (ushort)(value & 0xFFFF), writeRomByte);
    }

    private byte ReadFlashRomByte(uint address) => ReadByteWordSwapped(_rom, address);
    private void WriteFlashRomByte(uint address, byte value) => WriteByteWordSwapped(_rom, address, value);

}
