using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleContracts;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastGdRomHle
{
    private void RejectTransfer()
    {
        CancelTransferTimer();
        _state.Status = ReturnValue.GDC_ERR;
        _state.Command = Command.GDCC_NONE;
        _state.Result[0] = IllegalRequestError;
        _state.Result[1] = InvalidFieldError;
        _state.Result[2] = 0;
        _state.Result[3] = 0;
    }

    private bool ValidateSectorCount(uint count)
    {
        if (count <= MaximumTransferSectors)
            return true;
        RejectTransfer();
        return false;
    }

    private void ReadToc()
    {
        uint area = _state.Params[0];
        uint destination = _state.Params[1];
        Debug.WriteLine($"{nameof(Command.GDCC_GETTOC2)} [{area:X}, {destination:X}]");
        if (area == 1 && _owner.GdRom.Media.GetDiscType() != GdRomDiscType.GdRom)
        {
            _state.Status = ReturnValue.GDC_OK;
            return;
        }

        uint* toc = stackalloc uint[TocWords];
        _owner.GdRom.Media.GetToc(toc, (int)area);
        for (int i = 0; i < TocWords; i++)
            toc[i] = BinaryPrimitives.ReverseEndianness(toc[i]);
        if (!Context.MmuEnabled)
        {
            byte* pointer = AddressSpace.GetWritableMemoryPointer(destination, TocBytes);
            if (pointer != null)
            {
                Buffer.MemoryCopy(toc, pointer, TocBytes, TocBytes);
                return;
            }
        }
        for (int i = 0; i < TocWords; i++, destination += 4)
            Context.WriteMemory32(destination, toc[i]);
    }

    private void ReadSectors(uint address, uint sector, uint count, bool virtualAddress)
    {
        if (count == 0)
            return;
        _state.CurrentSector = unchecked(sector + count - 1);
        if (!virtualAddress || !Context.MmuEnabled)
        {
            byte* pointer = AddressSpace.GetWritableMemoryPointer(address, count * SectorBytes);
            if (pointer != null)
            {
                _owner.GdRom.Media.ReadSector(pointer, sector, count, SectorBytes);
                return;
            }
        }

        uint* buffer = stackalloc uint[SectorWords];
        while (count > 0)
        {
            _owner.GdRom.Media.ReadSector((byte*)buffer, sector, 1, SectorBytes);
            for (int i = 0; i < SectorWords; i++)
            {
                if (virtualAddress)
                    Context.WriteMemory32(address, buffer[i]);
                else
                    AddressSpace.Write32WithoutMmu(address, buffer[i]);
                address += 4;
            }
            sector++;
            count--;
        }
    }

    private void ReadDma()
    {
        uint fad = _state.Params[0] & 0xffffff;
        uint sectors = _state.Params[1];
        uint buffer = _state.Params[2];
        if (!ValidateSectorCount(sectors))
            return;
        Debug.WriteLine($"{nameof(Command.GDCC_DMAREAD)} [{fad}, {sectors}, {buffer:x8}, {_state.Params[3]:x}]");
        _state.CurrentSector = fad;
        _state.MultiReadSector = fad;
        _state.MultiReadOffset = buffer;
        _state.MultiReadCount = sectors;
        _state.MultiReadTotal = sectors;
        Context.RequestTimer(_schedulerId, GetDmaTransferDelay());
        _state.Result[2] = 0;
        _state.Result[3] = 0;
    }

    private void ReadPio()
    {
        uint fad = _state.Params[0] & 0xffffff;
        uint sectors = _state.Params[1];
        uint buffer = _state.Params[2];
        if (!ValidateSectorCount(sectors))
            return;
        Debug.WriteLine($"{nameof(Command.GDCC_PIOREAD)} [{fad}, {sectors}, {buffer:x8}, {_state.Params[3]:x}]");
        _state.TransferEndTime = 0;
        ReadSectors(buffer, fad, sectors, true);
        _state.Result[2] = sectors * SectorBytes;
        _state.Result[3] = 0;
    }

    private void GetSubcode()
    {
        uint format = _state.Params[0];
        uint size = _state.Params[1];
        uint destination = _state.Params[2];
        Debug.WriteLine($"{nameof(Command.GDCC_GETSCD)} [{format:x}, {size:x}, {destination:x8}]");
        if (_owner.GdRom.SenseAsc != 0)
        {
            _state.Status = ReturnValue.GDC_ERR;
            _state.Result[0] = (uint)_owner.GdRom.SenseKey;
            _state.Result[1] = (uint)(_owner.GdRom.SenseAsc | (_owner.GdRom.SenseAscq << 8));
            _state.Result[2] = 0x18;
            _state.Result[3] = 0;
            _owner.GdRom.SenseKey = 0;
            _owner.GdRom.SenseAsc = 0;
            _owner.GdRom.SenseAscq = 0;
            return;
        }
        if (_owner.GdRom.HleSectorNumber.Status != GdRom.GD_BUSY
            && _owner.GdRom.Media.GetDiscType() is GdRomDiscType.Open or GdRomDiscType.NoDisk)
        {
            _state.Status = ReturnValue.GDC_ERR;
            _state.Result[0] = 2;
            _state.Result[1] = 0x3a;
            _state.Result[2] = 0;
            _state.Result[3] = 0;
            return;
        }
        if (_owner.GdRom.HleCdda.Status == GdRom.CddaStatus.Playing)
            _state.CurrentSector = _owner.GdRom.HleCdda.CurrentAddress.Fad;
        byte* subcode = stackalloc byte[SubcodeBufferBytes];
        _owner.GdRom.GetSubcode(format, _state.CurrentSector, subcode);
        Sh4Machine.Verify(subcode[3] == size);
        if (!Context.MmuEnabled && AddressSpace.GetWritableMemoryPointer(destination, size) is var pointer && pointer != null)
            Buffer.MemoryCopy(subcode, pointer, size, size);
        else
            for (uint i = 0; i < size; i++)
                Context.WriteMemory8(destination++, subcode[i]);
        _state.Result[2] = size;
    }

    private bool MultiTransfer(bool dma)
    {
        uint destination = _state.Params[0];
        uint size = Math.Min(_state.Params[1], _state.MultiReadCount);
        if (size != 0 && _state.MultiReadOffset >= SectorBytes)
        {
            RejectTransfer();
            return false;
        }
        byte* buffer = stackalloc byte[SectorBytes];
        while (size > 0)
        {
            _owner.GdRom.Media.ReadSector(buffer, _state.MultiReadSector, 1, SectorBytes);
            uint chunk = Math.Min(size, (uint)SectorBytes - _state.MultiReadOffset);
            if (dma || !Context.MmuEnabled)
            {
                byte* target = AddressSpace.GetWritableMemoryPointer(destination, chunk);
                if (target != null)
                {
                    Buffer.MemoryCopy(buffer + _state.MultiReadOffset, target, chunk, chunk);
                    destination += chunk;
                    _state.MultiReadOffset += chunk;
                    _state.MultiReadCount -= chunk;
                    size -= chunk;
                    if (_state.MultiReadOffset == SectorBytes)
                    {
                        _state.MultiReadSector++;
                        _state.MultiReadOffset = 0;
                    }
                    continue;
                }
            }
            while (size > 0)
            {
                int remaining = (int)(SectorBytes - _state.MultiReadOffset);
                if (size >= 4 && remaining >= 4 && (destination & 3) == 0)
                {
                    uint value = *(uint*)(buffer + _state.MultiReadOffset);
                    if (dma)
                        AddressSpace.Write32WithoutMmu(destination, value);
                    else
                        Context.WriteMemory32(destination, value);
                    destination += 4;
                    _state.MultiReadOffset += 4;
                    _state.MultiReadCount -= 4;
                    size -= 4;
                }
                else if (size >= 2 && remaining >= 2 && (destination & 1) == 0)
                {
                    ushort value = *(ushort*)(buffer + _state.MultiReadOffset);
                    if (dma)
                        AddressSpace.Write16WithoutMmu(destination, value);
                    else
                        Context.WriteMemory16(destination, value);
                    destination += 2;
                    _state.MultiReadOffset += 2;
                    _state.MultiReadCount -= 2;
                    size -= 2;
                }
                else
                {
                    byte value = buffer[_state.MultiReadOffset];
                    if (dma)
                        AddressSpace.Write8WithoutMmu(destination, value);
                    else
                        Context.WriteMemory8(destination, value);
                    destination++;
                    _state.MultiReadOffset++;
                    _state.MultiReadCount--;
                    size--;
                }
                if (_state.MultiReadOffset >= SectorBytes)
                {
                    Sh4Machine.Verify(_state.MultiReadOffset == SectorBytes);
                    _state.MultiReadSector++;
                    _state.MultiReadOffset = 0;
                    break;
                }
            }
        }
        if (!dma)
        {
            _state.Result[2] = _state.MultiReadTotal - _state.MultiReadCount;
            _state.Result[3] = (uint)Wait.GDC_WAIT_INTERNAL;
            if (_state.MultiCallback != 0)
            {
                Context.Registers[4] = _state.MultiCallbackArg;
                Context.ProgramCounter = _state.MultiCallback;
            }
        }
        else
        {
            _state.Result[2] = SectorBytes;
            _state.Result[3] = (uint)(_state.MultiReadCount > 0 ? Wait.GDC_WAIT_IRQ : Wait.GDC_WAIT_INTERNAL);
            _state.DmaTransferEnded = true;
            if (_state.MultiReadCount == 0)
                _state.Status = ReturnValue.GDC_COMPLETE;
            _owner.Holly.RaiseGdRomDmaInterrupt();
        }
        return true;
    }
}
