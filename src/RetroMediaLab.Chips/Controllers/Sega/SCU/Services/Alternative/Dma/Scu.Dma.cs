using RetroMediaLab.Chips.Controllers.Sega.SMPC;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.SCU.ScuRegisters;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;


internal sealed partial class Scu
{

    public void ExecuteDma(ref DmaConfiguration dc)
    {

        const uint maxTransferByteNumber = 0x100000;
        const byte addressAdd0 = 0;
        const byte addressAdd2 = 2;
        const byte addressAdd4 = 4;
        const byte addressAdd8 = 8;
        const byte addressAdd16 = 16;
        const byte addressAdd32 = 32;
        const byte addressAdd64 = 64;
        const byte addressAdd128 = 128;

        switch (dc.Mode)
        {
            case ScuRegisters.Dxmd.DmaMode.Direct:
            {
                uint writeAddress = dc.WriteAddress;
                uint readAddress = dc.ReadAddress;
                var readAddressAdd = (byte)((dc.ReadAddValue == ScuRegisters.Dxad.ReadAddressAddValue.Add4) ? 4 : 0);
                byte writeAddressAdd = 0;

                switch (dc.WriteAddValue)
                {
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add0: writeAddressAdd = addressAdd0; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add2: writeAddressAdd = addressAdd2; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add4: writeAddressAdd = addressAdd4; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add8: writeAddressAdd = addressAdd8; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add16: writeAddressAdd = addressAdd16; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add32: writeAddressAdd = addressAdd32; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add64: writeAddressAdd = addressAdd64; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add128: writeAddressAdd = addressAdd128; break;
                }

                uint byteCounter = 0;
                uint wordCounter = 0;
                uint longCounter = 0;
                uint data = 0;
                uint readOffset = 0;

                switch (GetDmaBus(dc.WriteAddress))
                {
                    case DmaBus.ABus:
                    {

                        switch (GetScuRegion(readAddress))
                        {
                            case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                            case ScuRegion.ABusCs2: break;
                            default: readAddressAdd = 4; break;
                        }

                        switch (GetScuRegion(writeAddress))
                        {
                            case ScuRegion.Rom:
                            case ScuRegion.Smpc:
                            case ScuRegion.BackupRam:
                            case ScuRegion.WorkRamL:
                            case ScuRegion.Minit:
                            case ScuRegion.Sinit:
                            case ScuRegion.ABusCs0:
                            case ScuRegion.ABusCs1:
                            case ScuRegion.ABusDummy: writeAddressAdd = 4; break;

                            default:
                                if (writeAddressAdd != 0) { writeAddressAdd = 4; }
                                break;
                        }

                        while (byteCounter < dc.TransferByteNumber)
                        {
                            data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                               + longCounter * readAddressAdd);
                            _connections.WriteByte(writeAddress + readOffset + longCounter * writeAddressAdd, (byte)data);

                            ++readOffset;

                            if (readOffset == 4)
                            {
                                readOffset = 0;
                                ++longCounter;
                            }
                            ++byteCounter;
                        }
                        break;
                    }
                    case DmaBus.BBus:
                    {

                        switch (GetScuRegion(readAddress))
                        {
                            case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                            case ScuRegion.ABusCs2: break;
                            default: readAddressAdd = 4; break;
                        }

                        uint writeOffset = 0;

                        if ((readAddressAdd == 4) && (writeAddressAdd == 2))
                        {
                            _connections.BurstCopy(readAddress, writeAddress, dc.TransferByteNumber);
                        }
                        else
                        {
                            while (byteCounter < dc.TransferByteNumber)
                            {
                                data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                                   + longCounter * readAddressAdd);
                                _connections.WriteByte(writeAddress + writeOffset + wordCounter * writeAddressAdd, (byte)data);

                                ++readOffset;
                                ++writeOffset;

                                if (readOffset == 4)
                                {
                                    readOffset = 0;
                                    ++longCounter;
                                }
                                if (writeOffset == 2)
                                {
                                    writeOffset = 0;
                                    ++wordCounter;
                                }
                                ++byteCounter;
                            }
                        }
                        break;
                    }
                    case DmaBus.CpuBus:
                    {

                        switch (GetScuRegion(readAddress))
                        {
                            case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                            case ScuRegion.ABusCs2: break;
                            default: readAddressAdd = 4; break;
                        }
                        writeAddressAdd = 4;

                        while (byteCounter < dc.TransferByteNumber)
                        {
                            data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                               + longCounter * readAddressAdd);
                            _connections.WriteByte(writeAddress + readOffset + longCounter * writeAddressAdd, (byte)data);

                            ++readOffset;

                            if (readOffset == 4)
                            {
                                readOffset = 0;
                                ++longCounter;
                            }

                            ++byteCounter;
                        }
                        break;
                    }
                    case DmaBus.DspBus:
                    {

                        Trace.TraceWarning("SCU DSP-bus transfer is unimplemented");

                        break;
                    }
                    default: break;
                }

                if (dc.ReadAddressUpdate == ScuRegisters.Dxmd.ReadAddressUpdate.Update) { dc.ReadAddress += longCounter * readAddressAdd; }

                if (dc.WriteAddressUpdate == ScuRegisters.Dxmd.WriteAddressUpdate.Update)
                {
                    dc.WriteAddress += wordCounter * writeAddressAdd;
                }

                SendDmaEndInterrupt(dc.Level);
                ResetDmaEnable(ref dc);

                break;
            }
            case ScuRegisters.Dxmd.DmaMode.Indirect:
            {
                const byte storageBufferSize = 0xC;
                uint executeAddressStorageBuffer = dc.WriteAddress;

                var readAddressAdd = (byte)((dc.ReadAddValue == ScuRegisters.Dxad.ReadAddressAddValue.Add4) ? 4 : 0);
                byte writeAddressAdd = 0;
                switch (dc.WriteAddValue)
                {
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add0: writeAddressAdd = addressAdd0; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add2: writeAddressAdd = addressAdd2; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add4: writeAddressAdd = addressAdd4; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add8: writeAddressAdd = addressAdd8; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add16: writeAddressAdd = addressAdd16; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add32: writeAddressAdd = addressAdd32; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add64: writeAddressAdd = addressAdd64; break;
                    case ScuRegisters.Dxad.WriteAddressAddValue.Add128: writeAddressAdd = addressAdd128; break;
                }

                uint writeAddress = 0;
                uint readAddress = 0;
                uint count = 0;

                bool isTransferDone = false;
                while (!isTransferDone)
                {
                    readAddress  = _connections.ReadLong(executeAddressStorageBuffer + 8);
                    writeAddress = _connections.ReadLong(executeAddressStorageBuffer + 4);
                    count         = _connections.ReadLong(executeAddressStorageBuffer);
                    if (count == 0) { count = maxTransferByteNumber; }

                    uint byteCounter = 0;
                    uint wordCounter = 0;
                    uint longCounter = 0;
                    uint data = 0;
                    uint readOffset = 0;

                    var writeBus = GetDmaBus(dc.WriteAddress);
                    switch (writeBus)
                    {
                        case DmaBus.ABus:
                        {

                            switch (GetScuRegion(readAddress))
                            {
                                case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                                case ScuRegion.ABusCs2: break;
                                default: readAddressAdd = 4; break;
                            }

                            switch (GetScuRegion(writeAddress))
                            {
                                case ScuRegion.Rom:
                                case ScuRegion.Smpc:
                                case ScuRegion.BackupRam:
                                case ScuRegion.WorkRamL:
                                case ScuRegion.Minit:
                                case ScuRegion.Sinit:
                                case ScuRegion.ABusCs0:
                                case ScuRegion.ABusCs1:
                                case ScuRegion.ABusDummy: writeAddressAdd = 4; break;

                                default:
                                    if (writeAddressAdd != 0) { writeAddressAdd = 4; }
                                    break;
                            }

                            while (byteCounter < count)
                            {
                                data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                                   + longCounter * readAddressAdd);
                                _connections.WriteByte(writeAddress + readOffset + longCounter * writeAddressAdd, (byte)data);

                                ++readOffset;

                                if (readOffset == 4)
                                {
                                    readOffset = 0;
                                    ++longCounter;
                                }
                                ++byteCounter;
                            }
                            break;
                        }
                        case DmaBus.BBus:
                        {

                            switch (GetScuRegion(readAddress))
                            {
                                case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                                case ScuRegion.ABusCs2: break;
                                default: readAddressAdd = 4; break;
                            }

                            uint writeOffset = 0;

                            while (byteCounter < count)
                            {
                                data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                                   + longCounter * readAddressAdd);
                                _connections.WriteByte(writeAddress + writeOffset + wordCounter * writeAddressAdd, (byte)data);

                                ++readOffset;
                                ++writeOffset;

                                if (readOffset == 4)
                                {
                                    readOffset = 0;
                                    ++longCounter;
                                }
                                if (writeOffset == 2)
                                {
                                    writeOffset = 0;
                                    ++wordCounter;
                                }
                                ++byteCounter;
                            }
                            break;
                        }
                        case DmaBus.CpuBus:
                        {

                            switch (GetScuRegion(readAddress))
                            {
                                case ScuRegion.Unknown: Trace.TraceWarning($"Unknown SCU region: {readAddress:X}"); break;
                                case ScuRegion.ABusCs2: break;
                                default: readAddressAdd = 4; break;
                            }
                            writeAddressAdd = 4;

                            while (byteCounter < count)
                            {
                                data = _connections.ReadByte((readAddress & 0x7FFFFFFFu) + readOffset
                                                                   + longCounter * readAddressAdd);
                                _connections.WriteByte(writeAddress + readOffset + longCounter * writeAddressAdd, (byte)data);

                                ++readOffset;

                                if (readOffset == 4)
                                {
                                    readOffset = 0;
                                    ++longCounter;
                                }

                                ++byteCounter;
                            }
                            break;
                        }
                        case DmaBus.DspBus:
                        {

                            Trace.TraceWarning("SCU DSP-bus transfer is unimplemented");

                            break;
                        }
                        default: break;
                    }

                    if ((readAddress & IndirectDmaEndCode) > 0) { isTransferDone = true; }
                    executeAddressStorageBuffer += storageBufferSize;
                }

                if (dc.WriteAddressUpdate == ScuRegisters.Dxmd.WriteAddressUpdate.Update)
                {
                    DmaUpdateWriteAddress(dc.Level, executeAddressStorageBuffer);
                }

                SendDmaEndInterrupt(dc.Level);
                ResetDmaEnable(ref dc);

                break;
            }
            default: break;
        }

    }

    private DmaConfiguration ConfigureDmaTransfer(DmaLevel level)
    {
        var dc = new DmaConfiguration();
        dc.Level = level;
        switch (level)
        {
            case DmaLevel.Level0:
                InitializeDmaReadAddress(ref dc, _regs.d0r);
                InitializeDmaWriteAddress(ref dc, _regs.d0w);
                InitializeDmaTransferByteNumber(ref dc);
                InitializeDmaAddressAdd(ref dc, _regs.d0ad);
                InitializeDmaEnable(ref dc, _regs.d0en);
                InitializeDmaMode(ref dc, _regs.d0md);
                break;
            case DmaLevel.Level1:
                InitializeDmaReadAddress(ref dc, _regs.d1r);
                InitializeDmaWriteAddress(ref dc, _regs.d1w);
                InitializeDmaTransferByteNumber(ref dc);
                InitializeDmaAddressAdd(ref dc, _regs.d1ad);
                InitializeDmaEnable(ref dc, _regs.d1en);
                InitializeDmaMode(ref dc, _regs.d1md);
                break;
            case DmaLevel.Level2:
                InitializeDmaReadAddress(ref dc, _regs.d2r);
                InitializeDmaWriteAddress(ref dc, _regs.d2w);
                InitializeDmaTransferByteNumber(ref dc);
                InitializeDmaAddressAdd(ref dc, _regs.d2ad);
                InitializeDmaEnable(ref dc, _regs.d2en);
                InitializeDmaMode(ref dc, _regs.d2md);
                break;
            default: break;
        }
        return dc;
    }

    private static void InitializeDmaMode(ref DmaConfiguration dc, uint reg)
    {
        dc.Mode               = ScuRegisters.Dxmd.GetDxmod(reg);
        dc.ReadAddressUpdate    = ScuRegisters.Dxmd.GetDxrup(reg);
        dc.WriteAddressUpdate   = ScuRegisters.Dxmd.GetDxwup(reg);
        dc.StartingFactorSelect = ScuRegisters.Dxmd.GetDxft(reg);
    }

    private static void InitializeDmaEnable(ref DmaConfiguration dc, uint reg)
    {
        dc.Enable   = ScuRegisters.Dxen.GetDxen(reg);
        dc.Starting = ScuRegisters.Dxen.GetDxgo(reg);
    }

    private static void InitializeDmaAddressAdd(ref DmaConfiguration dc, uint reg)
    {
        dc.ReadAddValue  = ScuRegisters.Dxad.GetDxra(reg);
        dc.WriteAddValue = ScuRegisters.Dxad.GetDxwa(reg);
    }

    private void InitializeDmaTransferByteNumber(ref DmaConfiguration dc)
    {
        switch (dc.Level)
        {
            case DmaLevel.Level0: dc.TransferByteNumber = ScuRegisters.D0c.GetTbn(_regs.d0c); break;
            case DmaLevel.Level1: dc.TransferByteNumber = ScuRegisters.D1c.GetTbn(_regs.d1c); break;
            case DmaLevel.Level2: dc.TransferByteNumber = ScuRegisters.D2c.GetTbn(_regs.d2c); break;
            default: break;
        }
    }

    private static void InitializeDmaWriteAddress(ref DmaConfiguration dc, uint reg)
    {
        dc.WriteAddress = ScuRegisters.Dxw.GetWa(reg);
    }

    private static void InitializeDmaReadAddress(ref DmaConfiguration dc, uint reg)
    {
        dc.ReadAddress = ScuRegisters.Dxr.GetRa(reg);
    }

    private void AddDmaToQueue(DmaConfiguration dc)
    {
        var config = dc;

        switch (config.StartingFactorSelect)
        {
            case ScuRegisters.Dxmd.StartingFactorSelect.DmaStartFactor: config.Status = DmaStatus.Queued; break;
            default: config.Status = DmaStatus.WaitingStartFactor; break;
        }
        _dmaQueue.Add(config);
    }

    private void ActivateDma()
    {

        DmaSort();

        if (_dmaQueue[0].Status == DmaStatus.Active) { return; }

        foreach (ref DmaConfiguration dc in CollectionsMarshal.AsSpan(_dmaQueue))
        {
            if (dc.Status == DmaStatus.Queued)
            {
                ExecuteDma(ref dc);
                if (dc.Enable == ScuRegisters.Dxen.DmaEnable.Enabled)
                {
                    dc.Status = DmaStatus.WaitingStartFactor;
                }
                else
                {
                    dc.Status = DmaStatus.Finished;
                }
            }
        }
    }

    private static DmaBus GetDmaBus(uint address)
    {
        uint a = address & 0xFFFFFFF;

        switch (GetScuRegion(a))
        {
            case ScuRegion.WorkRamH:
            case ScuRegion.WorkRamL:
            case ScuRegion.BackupRam:
            case ScuRegion.Rom:
            case ScuRegion.Smpc:
            {
                return DmaBus.CpuBus;
            }
            case ScuRegion.ABusCs0:
            case ScuRegion.ABusCs1:
            case ScuRegion.ABusDummy:
            case ScuRegion.ABusCs2:
            {
                return DmaBus.ABus;
            }
            case ScuRegion.Vdp1:
            case ScuRegion.Vdp2:
            case ScuRegion.Sound:
            {
                return DmaBus.BBus;
            }
            default:

                return DmaBus.UnknownBus;
        }
    }

    private static ScuRegion GetScuRegion(uint address)
    {
        uint a = address & 0xFFFFFFF;

        const uint romStart = 0;
        const uint romEnd = 0x80000;
        if ((a >= romStart) && (a < romEnd)) { return ScuRegion.Rom; }

        const uint smpcStart = 0x100000;
        const uint smpcEnd = 0x100080;
        if ((a >= smpcStart) && (a < smpcEnd)) { return ScuRegion.Smpc; }

        const uint backupRamStart = 0x180000;
        const uint backupRamEnd = 0x190000;
        if ((a >= backupRamStart) && (a < backupRamEnd)) { return ScuRegion.BackupRam; }

        const uint workramLStart = 0x200000;
        const uint workramLEnd = 0x300000;
        if ((a >= workramLStart) && (a < workramLEnd)) { return ScuRegion.WorkRamL; }

        const uint minitStart = 0x1000000;
        const uint minitEnd = 0x1000004;
        if ((a >= minitStart) && (a < minitEnd)) { return ScuRegion.Minit; }

        const uint sinitStart = 0x1800000;
        const uint sinitEnd = 0x1800004;
        if ((a >= sinitStart) && (a < sinitEnd)) { return ScuRegion.Sinit; }

        const uint aBusCs0Start = 0x2000000;
        const uint aBusCs0End = 0x4000000;
        if ((a >= aBusCs0Start) && (a < aBusCs0End)) { return ScuRegion.ABusCs0; }

        const uint aBusCs1Start = 0x4000000;
        const uint aBusCs1End = 0x5000000;
        if ((a >= aBusCs1Start) && (a < aBusCs1End)) { return ScuRegion.ABusCs1; }

        const uint aBusDummyStart = 0x5000000;
        const uint aBusDummyEnd = 0x5800000;
        if ((a >= aBusDummyStart) && (a < aBusDummyEnd)) { return ScuRegion.ABusDummy; }

        const uint aBusCs2Start = 0x5800000;
        const uint aBusCs2End = 0x5900000;
        if ((a >= aBusCs2Start) && (a < aBusCs2End)) { return ScuRegion.ABusCs2; }

        const uint soundStart = 0x5A00000;
        const uint soundEnd = 0x5B00EE4;
        if ((a >= soundStart) && (a < soundEnd)) { return ScuRegion.Sound; }

        const uint vdp1StartArea1 = 0x5C00000;
        const uint vdp1EndArea1 = 0x5CC0000;
        if ((a >= vdp1StartArea1) && (a < vdp1EndArea1)) { return ScuRegion.Vdp1; }

        const uint vdp1StartArea2 = 0x5D00000;
        const uint vdp1EndArea2 = 0x5D00018;
        if ((a >= vdp1StartArea2) && (a < vdp1EndArea2)) { return ScuRegion.Vdp1; }

        const uint vdp2StartArea1 = 0x5E00000;
        const uint vdp2EndArea1 = 0x5E80000;
        if ((a >= vdp2StartArea1) && (a < vdp2EndArea1)) { return ScuRegion.Vdp2; }

        const uint vdp2StartArea2 = 0x5F00000;
        const uint vdp2EndArea2 = 0x5F01000;
        if ((a >= vdp2StartArea2) && (a < vdp2EndArea2)) { return ScuRegion.Vdp2; }

        const uint vdp2StartArea3 = 0x5F80000;
        const uint vdp2EndArea3 = 0x5F80120;
        if ((a >= vdp2StartArea3) && (a < vdp2EndArea3)) { return ScuRegion.Vdp2; }

        const uint scuRegsStart = 0x5FE0000;
        const uint scuRegsEnd = 0x5FE00D0;
        if ((a >= scuRegsStart) && (a < scuRegsEnd)) { return ScuRegion.ScuRegister; }

        const uint workramHStart = 0x6000000;
        const uint workramHEnd = 0x6100000;
        if ((a >= workramHStart) && (a < workramHEnd)) { return ScuRegion.WorkRamH; }

        return ScuRegion.Unknown;
    }

    private void DmaTest()
    {
        var dc = new DmaConfiguration();
        dc.Status = DmaStatus.Finished;
        _dmaQueue.Add(dc);
        dc.Status = DmaStatus.Queued;
        _dmaQueue.Add(dc);
        dc.StartingFactorSelect = ScuRegisters.Dxmd.StartingFactorSelect.HBlankIn;
        dc.Status             = DmaStatus.WaitingStartFactor;
        _dmaQueue.Add(dc);
        dc.StartingFactorSelect = ScuRegisters.Dxmd.StartingFactorSelect.HBlankIn;
        _dmaQueue.Add(dc);
        dc.StartingFactorSelect = ScuRegisters.Dxmd.StartingFactorSelect.VBlankOut;
        _dmaQueue.Add(dc);

        SendStartFactor(ScuRegisters.Dxmd.StartingFactorSelect.HBlankIn);
    }

    private void ResetDmaEnable(ref DmaConfiguration dc)
    {
        if (dc.Enable == ScuRegisters.Dxen.DmaEnable.Enabled && dc.StartingFactorSelect == ScuRegisters.Dxmd.StartingFactorSelect.DmaStartFactor)
        {
            dc.Enable = ScuRegisters.Dxen.DmaEnable.Disabled;
        }
    }

    private void DmaUpdateWriteAddress(DmaLevel l, uint data)
    {
        switch (l)
        {
            case DmaLevel.Level0: _regs.d0w = data; break;
            case DmaLevel.Level1: _regs.d1w = data; break;
            case DmaLevel.Level2: _regs.d2w = data; break;
            case DmaLevel.LevelUnknown: break;
        }
    }

    private void DmaSort()
    {
        _dmaQueue.Sort(static (first, second) => first.Status.CompareTo(second.Status));
    }
}
