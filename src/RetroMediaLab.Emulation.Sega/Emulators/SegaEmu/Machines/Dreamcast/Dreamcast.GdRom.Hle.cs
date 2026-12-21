using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastGdRomHleContracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastGdRomHle
{
    private readonly DreamcastEmulator _owner;
    internal DreamcastGdRomHle(DreamcastEmulator owner) => _owner = owner;
    private sealed class State
    {
        internal uint LastRequestId = uint.MaxValue;
        internal uint NextRequestId = 2;
        internal ReturnValue Status = ReturnValue.GDC_OK;
        internal Command Command = Command.GDCC_NONE;
        internal readonly uint[] Params = new uint[4];
        internal readonly uint[] Result = new uint[4];
        internal uint CurrentSector;
        internal uint MultiReadSector;
        internal uint MultiReadOffset;
        internal uint MultiReadCount;
        internal uint MultiReadTotal;
        internal uint MultiCallback;
        internal uint MultiCallbackArg;
        internal bool DmaTransferEnded;
        internal ulong TransferEndTime;

        internal void Serialize(BinaryWriter writer)
        {
            writer.Write(LastRequestId);
            writer.Write(NextRequestId);
            writer.Write((int)Status);
            writer.Write((uint)Command);
            foreach (uint value in Params)
                writer.Write(value);
            foreach (uint value in Result)
                writer.Write(value);
            writer.Write(CurrentSector);
            writer.Write(MultiReadSector);
            writer.Write(MultiReadOffset);
            writer.Write(MultiReadCount);
            writer.Write(MultiReadTotal);
            writer.Write(MultiCallback);
            writer.Write(MultiCallbackArg);
            writer.Write(DmaTransferEnded);
            writer.Write(TransferEndTime);
        }

        internal void Deserialize(BinaryReader reader)
        {
            LastRequestId = reader.ReadUInt32();
            NextRequestId = reader.ReadUInt32();
            Status = (ReturnValue)reader.ReadInt32();
            Command = (Command)reader.ReadUInt32();
            for (int i = 0; i < Params.Length; i++)
                Params[i] = reader.ReadUInt32();
            for (int i = 0; i < Result.Length; i++)
                Result[i] = reader.ReadUInt32();
            CurrentSector = reader.ReadUInt32();
            MultiReadSector = reader.ReadUInt32();
            MultiReadOffset = reader.ReadUInt32();
            MultiReadCount = reader.ReadUInt32();
            MultiReadTotal = reader.ReadUInt32();
            MultiCallback = reader.ReadUInt32();
            MultiCallbackArg = reader.ReadUInt32();
            DmaTransferEnded = reader.ReadBoolean();
            TransferEndTime = reader.ReadUInt64();
        }
    }

    private State _state = new();
    private int _schedulerId = -1;
    private Sh4FirmwareContext Context => _owner.Sh4.FirmwareContext;
    private Sh4FirmwareMemory AddressSpace => Context.AddressSpace;

    private int GetGdRomTicks()
    {
        uint length = _state.MultiReadCount * 2048;
        return length > 10240 ? 1000000 : (int)(length * 2);
    }

    private int SchedulerCallback(int tag, int cycles, int jitter, nint argument)
    {
        uint sectors = Math.Min(_state.MultiReadCount, 5u);
        ReadSectors(_state.MultiReadOffset, _state.MultiReadSector, sectors, false);
        _state.MultiReadCount -= sectors;
        _state.MultiReadSector += sectors;
        _state.CurrentSector = _state.MultiReadSector;
        _state.MultiReadOffset += sectors * 2048;
        if (_state.MultiReadCount == 0)
        {
            _state.Result[3] = (uint)Wait.GDC_WAIT_INTERNAL;
            _owner.DriveFirmware.DriveStatus = GdRomFirmware.DriveStandby;
            _state.Status = ReturnValue.GDC_COMPLETE;
            _state.DmaTransferEnded = true;
            _owner.Holly.RaiseGdRomDmaInterrupt();
        }
        _state.Result[2] = (_state.MultiReadTotal - _state.MultiReadCount) * 2048;
        return GetGdRomTicks();
    }

    internal void Init()
    {
        if (_schedulerId == -1)
            _schedulerId = Context.RegisterTimer(0, SchedulerCallback);
    }

    internal void Serialize(BinaryWriter writer)
    {
        _state.Serialize(writer);
        Context.SerializeTimer(writer, _schedulerId);
    }

    internal void Deserialize(BinaryReader reader, int version)
    {
        _state.Deserialize(reader);
        if (version >= 849)
            Context.DeserializeTimer(reader, _schedulerId);
    }

    internal partial void Reset() => _state = new State();

    internal void Term()
    {
        if (_schedulerId != -1)
            Context.UnregisterTimer(_schedulerId);
        _schedulerId = -1;
    }

    private void ReadSession() =>
        Debug.WriteLine($"GDROM_HLE_ReadSES: doing nothing w/ {_state.Params[0]}, {_state.Params[1]}, {_state.Params[2]}, {_state.Params[3]}");

    private void ReadToc()
    {
        uint area = _state.Params[0];
        uint destination = _state.Params[1];
        Debug.WriteLine($"GDROM READ TOC : {area:X} {destination:X}");
        if (area == 1 && _owner.GdRom.Media.GetDiscType() != GdRomDiscType.GdRom)
        {
            _state.Status = ReturnValue.GDC_OK;
            return;
        }

        uint* toc = stackalloc uint[102];
        _owner.GdRom.Media.GetToc(toc, (int)area);
        for (int i = 0; i < 102; i++)
            toc[i] = BinaryPrimitives.ReverseEndianness(toc[i]);
        if (!Context.MmuEnabled)
        {
            byte* pointer = AddressSpace.GetWritableMemoryPointer(destination, 408);
            if (pointer != null)
            {
                Buffer.MemoryCopy(toc, pointer, 408, 408);
                return;
            }
        }
        for (int i = 0; i < 102; i++, destination += 4)
            Context.WriteMemory32(destination, toc[i]);
    }

    private void ReadSectors(uint address, uint sector, uint count, bool virtualAddress)
    {
        _state.CurrentSector = unchecked(sector + count - 1);
        if (!virtualAddress || !Context.MmuEnabled)
        {
            byte* pointer = AddressSpace.GetWritableMemoryPointer(address, count * 2048);
            if (pointer != null)
            {
                _owner.GdRom.Media.ReadSector(pointer, sector, count, 2048);
                return;
            }
        }

        uint* buffer = stackalloc uint[512];
        while (count > 0)
        {
            _owner.GdRom.Media.ReadSector((byte*)buffer, sector, 1, 2048);
            for (int i = 0; i < 512; i++)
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

    private void ReadPioSectors(uint address, uint sector, uint count)
    {
        _state.TransferEndTime = 0;
        ReadSectors(address, sector, count, true);
    }

    private void ReadDma()
    {
        uint fad = _state.Params[0] & 0xffffff;
        uint sectors = _state.Params[1];
        uint buffer = _state.Params[2];
        Debug.WriteLine($"GDROM: DMA READ Sector={fad}, Num={sectors}, Buffer={buffer:x8}, zero={_state.Params[3]:x}");
        _state.CurrentSector = fad;
        _state.MultiReadSector = fad;
        _state.MultiReadOffset = buffer;
        _state.MultiReadCount = sectors;
        _state.MultiReadTotal = sectors;
        Context.RequestTimer(_schedulerId, GetGdRomTicks());
        _state.Result[2] = 0;
        _state.Result[3] = 0;
    }

    private void ReadPio()
    {
        uint fad = _state.Params[0] & 0xffffff;
        uint sectors = _state.Params[1];
        uint buffer = _state.Params[2];
        Debug.WriteLine($"GDROM: PIO READ Sector={fad}, Num={sectors}, Buffer={buffer:x8}, SeekAhead={_state.Params[3]:x}");
        ReadPioSectors(buffer, fad, sectors);
        _state.Result[2] = sectors * 2048;
        _state.Result[3] = 0;
    }

    private void GetSubcode()
    {
        uint format = _state.Params[0];
        uint size = _state.Params[1];
        uint destination = _state.Params[2];
        Debug.WriteLine($"GDROM: GETSCD format {format:x} size {size:x} dest {destination:x8}");
        if (_owner.DriveFirmware.SenseAsc != 0)
        {
            _state.Status = ReturnValue.GDC_ERR;
            _state.Result[0] = (uint)_owner.DriveFirmware.SenseKey;
            _state.Result[1] = (uint)(_owner.DriveFirmware.SenseAsc | (_owner.DriveFirmware.SenseAscq << 8));
            _state.Result[2] = 0x18;
            _state.Result[3] = 0;
            _owner.DriveFirmware.SenseKey = 0;
            _owner.DriveFirmware.SenseAsc = 0;
            _owner.DriveFirmware.SenseAscq = 0;
            return;
        }
        if (_owner.DriveFirmware.DriveStatus != GdRomFirmware.DriveBusy
            && _owner.GdRom.Media.GetDiscType() is GdRomDiscType.Open or GdRomDiscType.NoDisk)
        {
            _state.Status = ReturnValue.GDC_ERR;
            _state.Result[0] = 2;
            _state.Result[1] = 0x3a;
            _state.Result[2] = 0;
            _state.Result[3] = 0;
            return;
        }
        if (_owner.DriveFirmware.Audio.Status == GdRomFirmware.AudioStatus.Playing)
            _state.CurrentSector = _owner.DriveFirmware.Audio.CurrentFad;
        byte* subcode = stackalloc byte[100];
        _owner.DriveFirmware.GetSubcode(format, _state.CurrentSector, subcode);
        Sh4Machine.Verify(subcode[3] == size);
        if (!Context.MmuEnabled && AddressSpace.GetWritableMemoryPointer(destination, size) is var pointer && pointer != null)
            Buffer.MemoryCopy(subcode, pointer, size, size);
        else
            for (uint i = 0; i < size; i++)
                Context.WriteMemory8(destination++, subcode[i]);
        _state.Result[2] = size;
    }

    private void MultiTransfer(bool dma)
    {
        uint destination = _state.Params[0];
        uint size = Math.Min(_state.Params[1], _state.MultiReadCount);
        byte* buffer = stackalloc byte[2048];
        while (size > 0)
        {
            _owner.GdRom.Media.ReadSector(buffer, _state.MultiReadSector, 1, 2048);
            while (size > 0)
            {
                int remaining = (int)(2048 - _state.MultiReadOffset);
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
                if (_state.MultiReadOffset >= 2048)
                {
                    Sh4Machine.Verify(_state.MultiReadOffset == 2048);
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
            _state.Result[2] = 2048;
            _state.Result[3] = (uint)(_state.MultiReadCount > 0 ? Wait.GDC_WAIT_IRQ : Wait.GDC_WAIT_INTERNAL);
            _state.DmaTransferEnded = true;
            if (_state.MultiReadCount == 0)
                _state.Status = ReturnValue.GDC_COMPLETE;
            _owner.Holly.RaiseGdRomDmaInterrupt();
        }
    }

    internal readonly uint[] SecMode = new uint[4];

    private void ExecuteCommand(Command command)
    {
        var cdda = _owner.DriveFirmware.Audio;
        var hardware = _owner.DriveFirmware.Hardware;
        switch (command)
        {
            case Command.GDCC_GETTOC:
                Debug.WriteLine("GDROM: *FIXME* CMD GETTOC");
                break;
            case Command.GDCC_GETTOC2:
                ReadToc();
                break;
            case Command.GDCC_REQ_SES:
                ReadSession();
                break;
            case Command.GDCC_INIT:
                Debug.WriteLine("GDROM: CMD INIT");
                _state.MultiCallback = 0;
                _state.MultiReadCount = 0;
                cdda.Status = GdRomFirmware.AudioStatus.NoInfo;
                break;
            case Command.GDCC_PIOREAD:
                ReadPio();
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePaused;
                cdda.Status = GdRomFirmware.AudioStatus.NoInfo;
                break;
            case Command.GDCC_DMAREAD:
                cdda.Status = GdRomFirmware.AudioStatus.NoInfo;
                if (_state.MultiReadCount == 0)
                    ReadDma();
                return;
            case Command.GDCC_PLAY2:
                cdda.StartFad = _state.Params[0] & 0xffffff;
                cdda.EndFad = _state.Params[1] & 0xffffff;
                cdda.Repeats = _state.Params[2];
                Debug.WriteLine($"GDROM: CMD PLAYSEC from {cdda.StartFad} to {cdda.EndFad} repeats {cdda.Repeats}");
                cdda.Status = GdRomFirmware.AudioStatus.Playing;
                cdda.CurrentFad = cdda.StartFad;
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePlaying;
                break;
            case Command.GDCC_RELEASE:
                Debug.WriteLine("GDROM: CMD RELEASE");
                if (cdda.Status == GdRomFirmware.AudioStatus.Paused)
                    cdda.Status = GdRomFirmware.AudioStatus.Playing;
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePlaying;
                break;
            case Command.GDCC_STOP:
                Debug.WriteLine("GDROM: CMD STOP");
                cdda.Status = GdRomFirmware.AudioStatus.NoInfo;
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DriveStandby;
                break;
            case Command.GDCC_SEEK:
                Debug.WriteLine("GDROM: CMD SEEK");
                cdda.CurrentFad = cdda.StartFad = _state.Params[0] & 0xffffff;
                cdda.Status = GdRomFirmware.AudioStatus.Paused;
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePaused;
                break;
            case Command.GDCC_PLAY:
                if (_owner.GdRom.Media.GetDiscType() != GdRomDiscType.Open && _owner.GdRom.Media.GetDiscType() != GdRomDiscType.NoDisk)
                {
                    uint firstTrack = _state.Params[0];
                    uint lastTrack = _state.Params[1];
                    cdda.Repeats = _state.Params[2];
                    uint start = cdda.StartFad;
                    uint end = cdda.EndFad;
                    if (firstTrack == lastTrack)
                        _owner.GdRom.Media.GetTrack(firstTrack, ref start, ref end);
                    else
                    {
                        uint unused = 0;
                        _owner.GdRom.Media.GetTrack(firstTrack, ref start, ref unused);
                        _owner.GdRom.Media.GetTrack(lastTrack, ref unused, ref end);
                    }
                    cdda.StartFad = start;
                    cdda.EndFad = end;
                    Debug.WriteLine($"GDROM: CMD PLAY first_track {firstTrack:x} last_track {lastTrack:x} repeats {cdda.Repeats:x} start_fad {start:x} end_fad {end:x}");
                    cdda.Status = GdRomFirmware.AudioStatus.Playing;
                    cdda.CurrentFad = cdda.StartFad;
                    _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePlaying;
                }
                else
                {
                    _state.Status = ReturnValue.GDC_ERR;
                    cdda.Status = GdRomFirmware.AudioStatus.NoInfo;
                    _owner.DriveFirmware.DriveStatus = GdRomFirmware.DriveStandby;
                }
                break;
            case Command.GDCC_PAUSE:
                Debug.WriteLine("GDROM: CMD PAUSE");
                if (cdda.Status == GdRomFirmware.AudioStatus.Playing)
                    cdda.Status = GdRomFirmware.AudioStatus.Paused;
                _owner.DriveFirmware.DriveStatus = GdRomFirmware.DrivePaused;
                break;
            case Command.GDCC_DMA_READ_REQ:
            {
                uint sector = _state.Params[0] & 0xffffff;
                uint count = _state.Params[1];
                Debug.WriteLine($"GDROM: CMD READ Sector={sector}, Num={count}");
                _state.Status = ReturnValue.GDC_CONTINUE;
                _state.MultiReadSector = sector;
                _state.MultiReadCount = count * 2048;
                _state.MultiReadTotal = _state.MultiReadCount;
                _state.MultiReadOffset = 0;
                _state.Result[2] = 2048;
                _state.Result[3] = (uint)(count > 0 ? Wait.GDC_WAIT_IRQ : Wait.GDC_WAIT_INTERNAL);
                break;
            }
            case Command.GDCC_GETSCD:
                GetSubcode();
                break;
            case Command.GDCC_REQ_MODE:
            {
                uint destination = _state.Params[0];
                Debug.WriteLine($"GDROM: REQ_MODE dest:{destination:x}");
                Context.WriteMemory32(destination, hardware.Speed);
                Context.WriteMemory32(destination + 4, (uint)((hardware.StandbyHigh << 8) | hardware.StandbyLow));
                Context.WriteMemory32(destination + 8, (uint)(hardware.ReadFlags & GdRomFirmware.HardwareInfo.ReadFlagsMask));
                Context.WriteMemory32(destination + 12, hardware.ReadRetry);
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_SET_MODE:
            {
                uint speed = _state.Params[0];
                uint standby = _state.Params[1];
                uint readFlags = _state.Params[2];
                uint readRetry = _state.Params[3];
                Debug.WriteLine($"GDROM: SET_MODE speed {speed:x} standby {standby:x} read_flags {readFlags:x} read_retry {readRetry:x}");
                hardware.Speed = (byte)speed;
                hardware.StandbyHigh = (byte)((standby & 0xff00) >> 8);
                hardware.StandbyLow = (byte)(standby & 0xff);
                hardware.ReadFlags = (byte)readFlags;
                hardware.ReadRetry = (byte)readRetry;
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_GET_VERSION:
            {
                uint destination = _state.Params[0];
                Debug.WriteLine($"GDROM: GDCC_GET_VERSION dest {destination:x}");
                ReadOnlySpan<byte> version = "GDC Version 1.10 1999-03-31\u0002"u8;
                foreach (byte value in version)
                    Context.WriteMemory8(destination++, value);
                break;
            }
            case Command.GDCC_REQ_STAT:
            {
                uint dst0 = _state.Params[0];
                uint dst1 = _state.Params[1];
                uint dst2 = _state.Params[2];
                uint dst3 = _state.Params[3];
                Debug.WriteLine($"GDROM: GDCC_REQ_STAT dst0={dst0:x8} dst1={dst1:x8} dst2={dst2:x8} dst3={dst3:x8}");
                Context.WriteMemory32(dst0, (cdda.Repeats << 8) |
                    (_owner.DriveFirmware.DriveStatus == GdRomFirmware.DriveStandby ? GdRomFirmware.DrivePaused : _owner.DriveFirmware.DriveStatus));
                uint fad = cdda.Status is GdRomFirmware.AudioStatus.Paused or GdRomFirmware.AudioStatus.Playing
                    ? cdda.CurrentFad : _state.CurrentSector;
                uint track = _owner.GdRom.Media.GetTrackNumber(fad, out _);
                Context.WriteMemory32(dst1, track);
                _owner.GdRom.Media.GetTrackAdrAndControl(track, out byte adr, out byte control);
                uint output = ((uint)adr << 28) | ((uint)control << 24) | (fad & 0xffffff);
                Context.WriteMemory32(dst2, output);
                Context.WriteMemory32(dst3, 1);
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_MULTI_DMAREAD:
            case Command.GDCC_MULTI_PIOREAD:
            {
                uint sector = _state.Params[0] & 0xffffff;
                uint count = _state.Params[1];
                bool dma = command == Command.GDCC_MULTI_DMAREAD;
                Debug.WriteLine($"GDROM: MULTI_{(dma ? "DMA" : "PIO")}READ Sector={sector}, Num={count} SeekAhead={_state.Params[2]}");
                _state.Status = ReturnValue.GDC_CONTINUE;
                _state.MultiReadSector = sector;
                _state.MultiReadCount = count * 2048;
                _state.MultiReadTotal = _state.MultiReadCount;
                _state.MultiReadOffset = 0;
                _state.Result[2] = 0;
                _state.Result[3] = 0;
                break;
            }
            case Command.GDCC_REQ_DMA_TRANS:
            case Command.GDCC_REQ_PIO_TRANS:
            {
                uint destination = _state.Params[0];
                uint size = _state.Params[1];
                bool dma = command == Command.GDCC_REQ_DMA_TRANS;
                Debug.WriteLine($"GDROM: REQ_{(dma ? "DMA" : "PIO")}_TRANS dest {destination:x} size {size:x}");
                MultiTransfer(dma);
                break;
            }
            default:
                Debug.WriteLine($"GDROM: Unknown GDROM CC:{(uint)command:X}");
                break;
        }
        if (_state.Status == ReturnValue.GDC_BUSY)
            _state.Status = ReturnValue.GDC_COMPLETE;
        _state.Command = Command.GDCC_NONE;
    }

    internal partial void Op()
    {
        Span<uint> r = Context.Registers;
        if (r[6] == SyscallGdRom)
        {
            switch ((EntryPoint)r[7])
            {
                case EntryPoint.GDROM_REQ_CMD:
                    Debug.WriteLine($"GDROM: HLE REQ_CMD CC:{r[4]:X}  param ptr: {r[5]:X} bios status {(int)_state.Status}");
                    if (_state.Status != ReturnValue.GDC_OK)
                    {
                        r[0] = 0;
                    }
                    else
                    {
                        for (uint i = 0; i < 4; i++)
                        {
                            try
                            {
                                _state.Params[i] = r[5] == 0 ? 0 : Context.ReadMemory32(r[5] + i * 4);
                            }
                            catch (Exception exception) when (Sh4Machine.IsInstructionException(exception))
                            {
                                _state.Params[i] = 0;
                            }
                        }
                        Array.Clear(_state.Result);
                        if (_state.NextRequestId is uint.MaxValue or 0)
                            _state.NextRequestId = 1;
                        _state.LastRequestId = r[0] = _state.NextRequestId++;
                        _state.Status = ReturnValue.GDC_BUSY;
                        _state.Command = (Command)r[4];
                        _state.MultiReadCount = 0;
                    }
                    break;
                case EntryPoint.GDROM_GET_CMD_STAT:
                    try
                    {
                        Context.WriteMemory32(r[5], _state.Result[0]);
                        Context.WriteMemory32(r[5] + 4, _state.Result[1]);
                        Context.WriteMemory32(r[5] + 8, _state.Result[2]);
                        Context.WriteMemory32(r[5] + 12, _state.Result[3]);
                    }
                    catch (Exception exception) when (Sh4Machine.IsInstructionException(exception))
                    {
                    }
                    if (_state.Status is ReturnValue.GDC_OK or ReturnValue.GDC_BUSY)
                        r[0] = unchecked((uint)_state.Status);
                    else if (r[4] != _state.LastRequestId)
                        r[0] = (uint)ReturnValue.GDC_OK;
                    else
                    {
                        r[0] = _state.Status == ReturnValue.GDC_CONTINUE && _state.Command == Command.GDCC_REQ_PIO_TRANS
                            ? (uint)ReturnValue.GDC_BUSY : unchecked((uint)_state.Status);
                        if (_state.Status == ReturnValue.GDC_CONTINUE && _state.MultiReadCount == 0)
                        {
                            _state.Status = ReturnValue.GDC_COMPLETE;
                            _state.Result[3] = 0;
                        }
                        else if (_state.Status != ReturnValue.GDC_CONTINUE)
                        {
                            _state.Status = ReturnValue.GDC_OK;
                            _state.LastRequestId = uint.MaxValue;
                        }
                    }
                    Debug.WriteLine($"GDROM: HLE GET_CMD_STAT REQID:{r[4]:X}  param ptr: {r[5]:X} -> {r[0]:X} : {_state.Result[0]:x} {_state.Result[1]:x} {_state.Result[2]:x} {_state.Result[3]:x}");
                    break;
                case EntryPoint.GDROM_EXEC_SERVER:
                    Debug.WriteLine("GDROM: HLE EXEC_SERVER");
                    if (_state.Status == ReturnValue.GDC_BUSY
                        || (_state.Status == ReturnValue.GDC_CONTINUE && _state.Command == Command.GDCC_REQ_PIO_TRANS))
                        ExecuteCommand(_state.Command);
                    break;
                case EntryPoint.GDROM_INIT_SYSTEM:
                    Debug.WriteLine("GDROM: HLE INIT_SYSTEM");
                    _state = new State();
                    break;
                case EntryPoint.GDROM_RESET:
                    Debug.WriteLine("GDROM: HLE RESET");
                    _state.LastRequestId = uint.MaxValue;
                    _state.Status = ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_GET_DRV_STAT:
                {
                    DriveStatus status;
                    GdRomDiscType discType;
                    uint sectorStatus = _owner.DriveFirmware.DriveStatus;
                    if (sectorStatus == GdRomFirmware.DriveBusy)
                    {
                        status = DriveStatus.GD_STAT_BUSY;
                        discType = 0;
                    }
                    else
                    {
                        discType = _owner.GdRom.Media.GetDiscType();
                        switch (discType)
                        {
                            case GdRomDiscType.Open:
                                status = DriveStatus.GD_STAT_OPEN;
                                discType = 0;
                                break;
                            case GdRomDiscType.NoDisk:
                                status = DriveStatus.GD_STAT_NODISC;
                                discType = 0;
                                break;
                            default:
                                status = _state.Status == ReturnValue.GDC_CONTINUE || sectorStatus == GdRomFirmware.DrivePlaying
                                    ? DriveStatus.GD_STAT_PLAY : DriveStatus.GD_STAT_PAUSE;
                                if (_owner.Reios.IpMetadata.IsGdRom())
                                    discType = GdRomDiscType.GdRom;
                                break;
                        }
                    }
                    Context.WriteMemory32(r[4], (uint)status);
                    Context.WriteMemory32(r[4] + 4, (uint)discType);
                    Debug.WriteLine($"GDROM: HLE GET_DRV_STAT r4:{r[4]:X} -> {(uint)status:x} {(uint)discType:x}");
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                }
                case EntryPoint.GDROM_READ_ABORT:
                    Debug.WriteLine($"GDROM: HLE GDROM_ABORT_COMMAND req id{r[4]:x}");
                    if (r[4] == _state.LastRequestId
                        && _state.Status is ReturnValue.GDC_CONTINUE or ReturnValue.GDC_BUSY or ReturnValue.GDC_COMPLETE)
                    {
                        r[0] = (uint)ReturnValue.GDC_OK;
                        _state.MultiReadCount = 0;
                        _state.TransferEndTime = 0;
                    }
                    else
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    break;
                case EntryPoint.GDROM_CHANGE_DATA_TYPE:
                    Debug.WriteLine($"GDROM: HLE CHANGE_DATA_TYPE PTR_r4:{r[4]:X}");
                    for (uint i = 0; i < SecMode.Length; i++)
                    {
                        SecMode[i] = Context.ReadMemory32(r[4] + (i << 2));
                        Debug.WriteLine($"{SecMode[i]:X8}");
                    }
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_G1_DMA_END:
                    Debug.WriteLine($"GDROM: G1_DMA_END callback {r[4]:x} arg {r[5]:x}");
                    _state.MultiCallback = r[4];
                    _state.MultiCallbackArg = r[5];
                    r[0] = (uint)ReturnValue.GDC_OK;
                    if (_state.MultiCallback != 0 && _state.DmaTransferEnded)
                    {
                        r[4] = _state.MultiCallbackArg;
                        Context.ProgramCounter = _state.MultiCallback;
                        _state.DmaTransferEnded = false;
                    }
                    _owner.Holly.ClearGdRomDmaInterrupt();
                    break;
                case EntryPoint.GDROM_REQ_DMA_TRANS:
                    _state.Params[0] = Context.ReadMemory32(r[5]);
                    _state.Params[1] = Context.ReadMemory32(r[5] + 4);
                    Debug.WriteLine($"GDROM: REQ_DMA_TRANS req_id {r[4]:x} dest {_state.Params[0]:x} size {_state.Params[1]:x}");
                    if (_state.Status != ReturnValue.GDC_CONTINUE || _state.Params[1] > _state.MultiReadCount || _state.Params[1] == 0)
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    else
                    {
                        MultiTransfer(true);
                        r[0] = (uint)ReturnValue.GDC_OK;
                    }
                    break;
                case EntryPoint.GDROM_REQ_PIO_TRANS:
                    _state.Params[0] = Context.ReadMemory32(r[5]);
                    _state.Params[1] = Context.ReadMemory32(r[5] + 4);
                    Debug.WriteLine($"GDROM: REQ_PIO_TRANS req_id {r[4]:x} dest {_state.Params[0]:x} size {_state.Params[1]:x}");
                    if (_state.Status != ReturnValue.GDC_CONTINUE || _state.Params[1] > _state.MultiReadCount)
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    else
                    {
                        _state.Command = Command.GDCC_REQ_PIO_TRANS;
                        r[0] = (uint)ReturnValue.GDC_OK;
                    }
                    break;
                case EntryPoint.GDROM_CHECK_DMA_TRANS:
                {
                    uint lengthAddress = r[5];
                    Debug.WriteLine($"GDROM: CHECK_DMA_TRANS req_id {r[4]:x} len_addr {lengthAddress:x} -> {_state.MultiReadCount:x}");
                    Context.WriteMemory32(lengthAddress, _state.MultiReadCount);
                    r[0] = (uint)(_state.Status == ReturnValue.GDC_CONTINUE ? ReturnValue.GDC_OK : ReturnValue.GDC_BUSY);
                    break;
                }
                case EntryPoint.GDROM_SET_PIO_CALLBACK:
                    Debug.WriteLine($"GDROM: SET_PIO_CALLBACK callback {r[4]:x} arg {r[5]:x}");
                    _state.MultiCallback = r[4];
                    _state.MultiCallbackArg = r[5];
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_CHECK_PIO_TRANS:
                {
                    uint lengthAddress = r[5];
                    Debug.WriteLine($"GDROM: CHECK_PIO_TRANS req_id {r[4]:x} len_addr {lengthAddress:x} -> {_state.MultiReadCount:x}");
                    if (_state.Status == ReturnValue.GDC_CONTINUE)
                    {
                        Context.WriteMemory32(lengthAddress, _state.MultiReadCount);
                        r[0] = (uint)ReturnValue.GDC_OK;
                    }
                    else
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    break;
                }
                default:
                    Debug.WriteLine($"GDROM: Unknown SYSCALL: {r[7]:X}");
                    break;
            }
        }
        else
        {
            switch ((MiscCommand)r[7])
            {
                case MiscCommand.MISC_INIT:
                    Debug.WriteLine("GDROM: MISC_INIT not implemented");
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case MiscCommand.MISC_SETVECTOR:
                    Debug.WriteLine("GDROM: MISC_SETVECTOR not implemented");
                    break;
                default:
                    Debug.WriteLine($"GDROM: Unknown MISC command {r[7]:x}");
                    break;
            }
        }
    }
}

internal sealed partial class DreamcastReios
{
    internal partial void Init() => _owner.GdRomHle.Init();
    internal partial void Term() => _owner.GdRomHle.Term();
    internal partial void Serialize(BinaryWriter writer) => _owner.GdRomHle.Serialize(writer);
    internal partial void Deserialize(BinaryReader reader, int version) => _owner.GdRomHle.Deserialize(reader, version);
}
