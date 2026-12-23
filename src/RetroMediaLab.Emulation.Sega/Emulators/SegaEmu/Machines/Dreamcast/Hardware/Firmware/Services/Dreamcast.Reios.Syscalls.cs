using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastReios
{
    private void SysSystem()
    {
        Span<uint> r = Context.Registers;
        uint command = r[7];
        switch (command)
        {
            case 0:
            {
                Debug.WriteLine("reios_sys_system: SYSINFO_INIT");
                Span<byte> data = stackalloc byte[24];
                data.Clear();
                for (uint i = 0; i < 8; i++)
                    data[(int)i] = _flashRom.Read8(0x1a056 + i);
                for (uint i = 0; i < 5; i++)
                    data[8 + (int)i] = _flashRom.Read8(0x1a000 + i);
                data.CopyTo(new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000068, 24), 24));
                r[0] = 0;
                break;
            }
            case 2:
                Debug.WriteLine("reios_sys_system: SYSINFO_ICON");
                r[0] = r[4] > 9 ? uint.MaxValue : 704;
                break;
            case 3:
                Debug.WriteLine("reios_sys_system: SYSINFO_ID");
                r[0] = 0x8c000068;
                break;
            default:
                Debug.WriteLine($"{nameof(SysSystem)}: {command}");
                r[0] = uint.MaxValue;
                break;
        }
    }

    private void SysFont()
    {
        Span<uint> r = Context.Registers;
        uint command = r[1];
        switch (command)
        {
            case 0:
                Debug.WriteLine("FONTROM_ADDRESS");
                r[0] = FontTableAddress;
                break;
            case 1:
                Debug.WriteLine("FONTROM_LOCK");
                r[0] = 0;
                break;
            case 2:
                Debug.WriteLine("FONTROM_UNLOCK");
                r[0] = 0;
                break;
            default:
                Debug.WriteLine($"{nameof(SysFont)}: {command:x}");
                break;
        }
    }

    private void SysFlashRom()
    {
        Span<uint> r = Context.Registers;
        uint command = r[7];
        switch (command)
        {
            case 0:
            {
                uint partition = r[4];
                uint destination = r[5];
                Debug.WriteLine($"{nameof(SysFlashRom)}:{command} {partition} {destination:x8}");
                if (partition < DreamcastFirmwareFlash.PartitionCount)
                {
                    _flashRom.GetPartitionInfo((int)partition, out int offset, out int size);
                    Context.WriteMemory32(destination, (uint)offset);
                    Context.WriteMemory32(destination + 4, (uint)size);
                    r[0] = 0;
                }
                else
                    r[0] = uint.MaxValue;
                break;
            }
            case 1:
            {
                uint offset = r[4];
                uint destination = r[5];
                uint size = r[6];
                Debug.WriteLine($"{nameof(SysFlashRom)}:{command} {offset:x} {destination:x8} {size:x}");
                if ((ulong)offset + size > (uint)_flashRom.Data.Length)
                {
                    r[0] = uint.MaxValue;
                    break;
                }
                for (uint i = 0; i < size; i++)
                    Context.WriteMemory8(destination++, _flashRom.Read8(offset + i));
                r[0] = size;
                break;
            }
            case 2:
            {
                uint offset = r[4];
                uint source = r[5];
                uint size = r[6];
                Debug.WriteLine($"{nameof(SysFlashRom)}:{command} {offset:x} {source:x8} {size:x}");
                if (!_flashRom.CanProgram(offset, size))
                {
                    r[0] = uint.MaxValue;
                    break;
                }
                for (uint i = 0; i < size; i++)
                    _flashRom.Data[(int)(offset + i)] &= Context.ReadMemory8(source + i);
                if (size != 0)
                    _owner.NvMemory.MarkFlashModified();
                r[0] = size;
                break;
            }
            case 3:
            {
                uint offset = r[4];
                Debug.WriteLine($"{nameof(SysFlashRom)}:{command} {offset:x}");
                bool found = false;
                for (int partition = 0; partition < DreamcastFirmwareFlash.PartitionCount; partition++)
                {
                    _flashRom.GetPartitionInfo(partition, out int partitionOffset, out int size);
                    if (offset == (uint)partitionOffset && _flashRom.CanProgram(offset, (uint)size))
                    {
                        found = true;
                        _flashRom.Data.Slice((int)offset, size).Fill(0xff);
                        _owner.NvMemory.MarkFlashModified();
                    }
                }
                r[0] = found ? 0 : uint.MaxValue;
                break;
            }
            default:
                Debug.WriteLine($"{nameof(SysFlashRom)}:{command}");
                break;
        }
    }

    private void SysMisc()
    {
        Span<uint> r = Context.Registers;
        Debug.WriteLine($"{nameof(SysMisc)}: {r[7]:X8} {r[4]:X8} {r[5]:X8} {r[6]:X8}");
        switch (r[4])
        {
            case 0:
                _owner.Holly.SetGdRomDmaStartAddress(0xc010000 + _bootSectors * 2048);
                _owner.Holly.SetLevel2NormalInterruptMask(0);
                r[0] = 0xc0bebc;
                _owner.Holly.GraphicsSetBorderColor(r[0]);
                break;
            case 1:
                Debug.WriteLine("SYS_MISC 1");
                if (_owner.GdRom.Media.IsLoaded())
                {
                    Context.ProgramCounter = 0xa0000000;
                    Sh4HostNotifications.Notify(ErrorMessages.RebootToBios(), 5000);
                }
                else
                    throw new DreamcastException(ErrorMessages.RebootToBios());
                break;
            case 2:
            {
                GdRomDiscType discType = _owner.GdRom.Media.GetDiscType();
                if (discType is GdRomDiscType.NoDisk or GdRomDiscType.Open)
                    r[0] = uint.MaxValue;
                else
                {
                    r[0] = 0;
                    _owner.GdRom.Media.ReadSector(Context.AddressSpace.GetWritableMemoryPointer(0x8c008100, 7 * 2048), _baseFad, 7, 2048);
                }
                break;
            }
            case 3:
                Debug.WriteLine("SYS_MISC 3");
                break;
            default:
                Debug.WriteLine($"{nameof(SysMisc)}: {r[4]}");
                break;
        }
    }

}
