using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
#if OPTIMIZED_DMA
    private static readonly byte[] DmaMemoryType = InitializeDmaMemoryType();

    private static byte[] InitializeDmaMemoryType()
    {
        var memoryType = new byte[0x20000000 >> 19];
        memoryType[0x00200000 >> 19] = 0x24;
        memoryType[0x00280000 >> 19] = 0x24;
        memoryType[0x05A00000 >> 19] = 0x22;
        memoryType[0x05A80000 >> 19] = 0x22;
        memoryType[0x05C00000 >> 19] = 0x12;
        memoryType[0x05E00000 >> 19] = 0x12;
        memoryType[0x05E80000 >> 19] = 0x12;
        memoryType[0x05F00000 >> 19] = 0x23;
        memoryType.AsSpan((0x06000000 >> 19), 0x02000000 >> 19).Fill(0x24);
        return memoryType;
    }

    private Span<byte> DmaMemoryPointer(uint address) =>
        DmaMemory is { } memory ? memory.GetBuffer(address, DmaMemoryType[(address & 0x1FF80000) >> 19]) : default;

#endif

    private void DoDma(uint readAddress, uint readAdd, uint writeAddress, uint writeAdd, uint transferSize)
    {
        if (readAdd == 0)
        {
#if OPTIMIZED_DMA
            if (readAddress == 0x25818000 && writeAdd == 4 && DmaMemory is { } memory && memory.TryCopyCd(writeAddress, transferSize))
            {
                _writeNotify(writeAddress, transferSize);
                return;
            }
#endif

            bool constantSource = ((readAddress & 0x1FF00000) == 0x00200000)
                                        || ((readAddress & 0x1E000000) == 0x06000000)
                                        || ((readAddress & 0x1FF00000) == 0x05A00000)
                                        || ((readAddress & 0x1DF00000) == 0x05C00000);

            if ((writeAddress & 0x1FFFFFFF) >= 0x5A00000
                    && (writeAddress & 0x1FFFFFFF) < 0x5FF0000)
                    {

                if (constantSource)
                {
                    uint counter = 0;
                    uint val;
                    if ((readAddress & 2) != 0)
                    {
                        val = (uint)_masterMemory.MappedMemoryReadWordNocache(readAddress) << 16
                                | _masterMemory.MappedMemoryReadWordNocache(readAddress + 2);
                    }
                    else
                    {
                        val = _masterMemory.MappedMemoryReadLongNocache(readAddress);
                    }
                    while (counter < transferSize)
                    {
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, (ushort)(val >> 16));
                        writeAddress += writeAdd;
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, unchecked((ushort)val));
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }
                else
                {
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        uint tmp = _masterMemory.MappedMemoryReadLongNocache(readAddress);
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, (ushort)(tmp >> 16));
                        writeAddress += writeAdd;
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, unchecked((ushort)tmp));
                        writeAddress += writeAdd;
                        readAddress += readAdd;
                        counter += 4;
                    }
                }
            }
            else
            {

                uint start = writeAddress;
                if (constantSource)
                {
                    uint val = _masterMemory.MappedMemoryReadLongNocache(readAddress);
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        _masterMemory.MappedMemoryWriteLongNocache(writeAddress, val);
                        readAddress += readAdd;
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }
                else
                {
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        _masterMemory.MappedMemoryWriteLongNocache(writeAddress,
                                                        _masterMemory.MappedMemoryReadLongNocache(readAddress));
                        readAddress += readAdd;
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }

                _writeNotify(start, writeAddress - start);
            }

        }

        else
        {
#if OPTIMIZED_DMA
            int sourceType = DmaMemoryType[(readAddress & 0x1FF80000) >> 19];
            int destinationType = DmaMemoryType[(writeAddress & 0x1FF80000) >> 19];
            if (writeAdd == ((destinationType & 2) != 0 ? 2u : 4u))
            {
                ReadOnlySpan<byte> source = DmaMemoryPointer(readAddress);
                Span<byte> destination = DmaMemoryPointer(writeAddress);
                if (transferSize <= (uint)source.Length && transferSize <= (uint)destination.Length)
                {
                    source = source[..(int)transferSize];
                    destination = destination[..(int)transferSize];
                    if (!BitConverter.IsLittleEndian)
                    {
                        if ((sourceType & 0x30) != 0 && (destinationType & 0x30) != 0)
                        {
                            source.CopyTo(destination);
                            if (destinationType == 0x24)
                                _writeNotify(writeAddress, transferSize);
                            else if (destinationType == 0x22)
                                DmaMemory!.NotifySoundRamWrite(writeAddress & 0x7FFFF, transferSize);
                            return;
                        }
                    }
                    else if ((sourceType & destinationType & 0x10) != 0)
                    {
                        source.CopyTo(destination);
                        return;
                    }
                    else if ((sourceType & destinationType & 0x20) != 0)
                    {
                        source.CopyTo(destination);
                        if (destinationType == 0x24)
                            _writeNotify(writeAddress, transferSize);
                        else if (destinationType == 0x22)
                            DmaMemory!.NotifySoundRamWrite(writeAddress & 0x7FFFF, transferSize);
                        return;
                    }
                    else if ((sourceType | destinationType) >> 4 == 3)
                    {
                        if (((readAddress | writeAddress) & 2) != 0)
                        {
                            if ((transferSize & 1) == 0)
                            {
                                ReadOnlySpan<ushort> source16 = MemoryMarshal.Cast<byte, ushort>(source);
                                Span<ushort> destination16 = MemoryMarshal.Cast<byte, ushort>(destination);
                                int index = 0;
                                for (; index + 3 < source16.Length; index += 4)
                                {
                                    ushort val0 = BinaryPrimitives.ReverseEndianness(source16[index]);
                                    ushort val1 = BinaryPrimitives.ReverseEndianness(source16[index + 1]);
                                    ushort val2 = BinaryPrimitives.ReverseEndianness(source16[index + 2]);
                                    ushort val3 = BinaryPrimitives.ReverseEndianness(source16[index + 3]);
                                    destination16[index] = val0;
                                    destination16[index + 1] = val1;
                                    destination16[index + 2] = val2;
                                    destination16[index + 3] = val3;
                                }
                                for (; index < source16.Length; index++)
                                    destination16[index] = BinaryPrimitives.ReverseEndianness(source16[index]);
                                return;
                            }
                        }
                        else if ((transferSize & 3) == 0)
                        {
                            ReadOnlySpan<uint> source32 = MemoryMarshal.Cast<byte, uint>(source);
                            Span<uint> destination32 = MemoryMarshal.Cast<byte, uint>(destination);
                            int index = 0;
                            for (; index + 3 < source32.Length; index += 4)
                            {
                                uint val0 = ByteSwap16(source32[index]);
                                uint val1 = ByteSwap16(source32[index + 1]);
                                uint val2 = ByteSwap16(source32[index + 2]);
                                uint val3 = ByteSwap16(source32[index + 3]);
                                destination32[index] = val0;
                                destination32[index + 1] = val1;
                                destination32[index + 2] = val2;
                                destination32[index + 3] = val3;
                            }
                            for (; index < source32.Length; index++)
                                destination32[index] = ByteSwap16(source32[index]);
                            return;
                        }
                    }
                }
            }
#endif

            if ((writeAddress & 0x1FFFFFFF) >= 0x5A00000
                    && (writeAddress & 0x1FFFFFFF) < 0x5FF0000)
                    {

                uint counter = 0;
                if ((readAddress & 2) != 0)
                {
                    ushort tmp = _masterMemory.MappedMemoryReadWordNocache(readAddress);
                    _masterMemory.MappedMemoryWriteWordNocache(writeAddress, tmp);
                    writeAddress += writeAdd;
                    readAddress += 2;
                    counter += 2;
                }
                if (transferSize >= 3)

              {
                    while (counter < transferSize - 2)
                    {
                        uint tmp = _masterMemory.MappedMemoryReadLongNocache(readAddress);
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, (ushort)(tmp >> 16));
                        writeAddress += writeAdd;
                        _masterMemory.MappedMemoryWriteWordNocache(writeAddress, unchecked((ushort)tmp));
                        writeAddress += writeAdd;
                        readAddress += 4;
                        counter += 4;
                    }
                }
                if (counter < transferSize)
                {
                    ushort tmp = _masterMemory.MappedMemoryReadWordNocache(readAddress);
                    _masterMemory.MappedMemoryWriteWordNocache(writeAddress, tmp);
                    writeAddress += writeAdd;
                    readAddress += 2;
                    counter += 2;
                }
            }
            else
            {
                uint counter = 0;
                uint start = writeAddress;
                while (counter < transferSize)
                {
                    _masterMemory.MappedMemoryWriteLongNocache(writeAddress, _masterMemory.MappedMemoryReadLongNocache(readAddress));
                    readAddress += 4;
                    writeAddress += writeAdd;
                    counter += 4;
                }

                _writeNotify(start, writeAddress - start);
            }

        }
    }

#if OPTIMIZED_DMA
    private static uint ByteSwap16(uint value) =>
        ((value >> 8) & 0x00FF00FF) | ((value & 0x00FF00FF) << 8);

#endif

    private const int DmaStatusFinished = 0;
    private const int DmaStatusWaitingFactor = 1;
    private const int DmaStatusQueued = 2;
    private const int DmaStatusActive = 3;
    private const int DmaTransferAToB = 1;
    private const int DmaTransferCpuToB = 2;
    private const int DmaTransferAToCpu = 3;
    private const int DmaTransferBToCpu = 4;
    private const int DmaTransferCpuToA = 5;
    private const int DmaTransferBToA = 6;
    private const int DspCpuBus = 1;
    private const int DspBBus = 2;
    private const int DspABus = 3;

    private struct QueuedDma
    {
        public uint ReadAddress;
        public uint WriteAddress;
        public uint Count;
        public uint OriginalCount;
        public int CountMod4;
        public int Status;
        public int SecondWord;
        public uint Buffer;
        public uint ReadAdd;
        public int AddSetting;
        public uint WriteAdd;
        public int BusType;
        public int IsIndirect;
        public int ReadAddrUpdate;
        public int WriteAddrUpdate;
        public int StartingFactor;
        public int Level;
        public uint IndirectAddress;
        public int IsLastIndirect;
        public int IsDsp;
        public int DspDmaType;
        public int DspBank;
        public int DspAdd;
        public uint DspAddress;
        public byte ProgramRamCounter;
        public byte DspAddSetting;
        public uint DspOrigCount;
        public byte Ct;
        public int NumWritten;
        public int DspBus;
    }

    private readonly QueuedDma[] _dmaQueue = new QueuedDma[16];

    private static uint GetWriteAddValue(uint regVal)

  {
        switch (regVal & 0x7)

      {
        case 0:
            return 0;
        case 1:
            return 2;
        case 2:
            return 4;
        case 3:
            return 8;
        case 4:
            return 16;
        case 5:
            return 32;
        case 6:
            return 64;
        case 7:
            return 128;
        }

        return 0;
    }

    private bool ScuActiveDmaExists()

  {
        int i = 0;
        for (i = 0; i < 16; i++)

      {
            if (_dmaQueue[i].Status == DmaStatusActive)
                return true;
        }

        return false;
    }

    private void DmaFinish(ref QueuedDma dma)

  {
        dma = default;

        dma.Status = DmaStatusFinished;

        ScuSortDma();
        if (!ScuActiveDmaExists() && _dmaQueue[0].Status == DmaStatusQueued)
            _dmaQueue[0].Status = DmaStatusActive;
    }

    private void DmaFinished(ref QueuedDma dma)

  {
        if (dma.BusType == DmaTransferAToB)
            _registers.DSTA &= ~0x300000u;


        switch (dma.Level)

      {
        case 0:
            _registers.DSTA &= ~(1u << 4);
            SendLevel0DmaEnd();
            break;
        case 1:
            _registers.DSTA &= ~(1u << 8);
            SendLevel1DmaEnd();
            break;
        case 2:
            _registers.DSTA &= ~(1u << 12);
            SendLevel2DmaEnd();
            break;
        }

        DmaFinish(ref dma);
    }

    private void DmaReadIndirect(ref QueuedDma dma)
    {
        uint source = _masterMemory.MappedMemoryReadLongNocache(dma.IndirectAddress + 8);
        dma.OriginalCount = dma.Count = _masterMemory.MappedMemoryReadLongNocache(dma.IndirectAddress);
        dma.WriteAddress = _masterMemory.MappedMemoryReadLongNocache(dma.IndirectAddress + 4);
        dma.ReadAddress = source & 0x7FFFFFFF;
        dma.SecondWord = 0;
        if ((source & 0x80000000) != 0)
            dma.IsLastIndirect = 1;
    }

    private void CheckDmaFinished(ref QueuedDma dma)

  {
        if (dma.Count == 0)

      {
            if (dma.IsIndirect != 0)

          {
                if (dma.IsLastIndirect != 0)

              {
                    dma.Status = DmaStatusFinished;
                    DmaFinished(ref dma);
                }
                else
                {
                    DmaReadIndirect(ref dma);
                    dma.BusType = GetBusType(dma.ReadAddress, dma.WriteAddress);
                    dma.IndirectAddress += 12;
                }
            }
            else

          {
                DmaFinished(ref dma);
            }
        }
    }

    private static void GetWriteAddB(ref QueuedDma dma)

  {
        switch (dma.AddSetting)

      {
        case 0:
            break;
        case 1:
                dma.WriteAddress += 2;
            break;
        case 2:
                dma.WriteAddress += 4;
            break;
        case 3:
                dma.WriteAddress += 8;
            break;
        case 4:
                dma.WriteAddress += 16;
            break;
        case 5:
                dma.WriteAddress += 32;
            break;
        case 6:
                dma.WriteAddress += 64;
            break;
        case 7:
                dma.WriteAddress += 128;
            break;
        }
    }

    private static void GetWriteAddAToCpu(ref QueuedDma dma)

  {
        switch (dma.AddSetting)

      {
        case 0:
            break;
        case 1:
            if ((dma.NumWritten % 8) == 0)
                dma.WriteAddress += 4;
            break;
        case 2:
            dma.WriteAddress += 4;
            break;
        case 3:
            dma.WriteAddress += 8;
            break;
        case 4:
            dma.WriteAddress += 16;
            break;
        case 5:
            dma.WriteAddress += 32;
            break;
        case 6:
            dma.WriteAddress += 64;
            break;
        case 7:
            dma.WriteAddress += 128;
            break;
        }
    }

    private void DoWritesB(ref QueuedDma dma)

  {
        if (dma.SecondWord == 0)

      {
            dma.Buffer = _masterMemory.MappedMemoryReadLongNocache(dma.ReadAddress);
            _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));
            dma.SecondWord = 1;
            dma.Count -= 2;
            dma.NumWritten += 2;
            GetWriteAddB(ref dma);
        }
        else

      {
            _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, unchecked((ushort)(dma.Buffer & 0xffff)));
            dma.ReadAddress += dma.ReadAdd;
            dma.Count -= 2;
            dma.NumWritten += 2;
            dma.SecondWord = 0;
            GetWriteAddB(ref dma);
        }
    }

    private void ScuDmaTickToB(ref QueuedDma dma)

  {
        if (_masterMemory.CheckWait(dma.ReadAddress, 2))
            return;

        if (dma.CountMod4 == 0)

      {
            DoWritesB(ref dma);
        }
        else if (dma.CountMod4 == 1)

      {

            if ((dma.OriginalCount >= 0x5 )
                && (dma.AddSetting >= 2 ) && dma.Count == 1)

          {
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xff)));
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress + 2, 0x90);
                dma.Count = 0;
            }
            else if (dma.Count == 1 && dma.OriginalCount > 1 && dma.AddSetting == 0)

          {
                _ = _masterMemory.MappedMemoryReadByteNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress + 2, 0x90);
                dma.Count = 0;
            }
            else if (dma.Count == 1)

          {
                byte value = _masterMemory.MappedMemoryReadByteNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, value);
                dma.Count = 0;
            }
            else

          {
                DoWritesB(ref dma);
            }
        }
        else if (dma.CountMod4 == 2)

      {
            if (dma.Count == 2)

          {
                ushort word = _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, word);
                dma.Count = 0;
            }
            else
                DoWritesB(ref dma);
        }
        else if (dma.CountMod4 == 3)

      {
            if (dma.Count == 3 && dma.OriginalCount > 3)

          {
                dma.Buffer = _masterMemory.MappedMemoryReadLongNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));

                GetWriteAddB(ref dma);

                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xFF)));
                dma.Count = 0;
            }
            else if (dma.Count == 3)

          {
                dma.Buffer = _masterMemory.MappedMemoryReadLongNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));

                GetWriteAddB(ref dma);

                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xFF)));
                dma.Count = 0;
            }
            else

          {
                DoWritesB(ref dma);
            }
        }

        CheckDmaFinished(ref dma);
    }

    private void DoWritesAToCpu(ref QueuedDma dma)

  {
        if (dma.SecondWord == 0)

      {
            dma.Buffer = (uint)_masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress) << 16;
            dma.SecondWord = 1;
            dma.Count -= 2;
            dma.NumWritten += 2;
        }
        else

      {
            dma.Buffer |= _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress + 2);
            _masterMemory.MappedMemoryWriteLongNocache(dma.WriteAddress, dma.Buffer);
            dma.ReadAddress += dma.ReadAdd;
            dma.Count -= 2;
            dma.NumWritten += 2;
            dma.SecondWord = 0;
            GetWriteAddAToCpu(ref dma);
        }
    }

    private void ScuDmaTickAToCpu(ref QueuedDma dma)

  {
        if (_masterMemory.CheckWait(dma.ReadAddress, 2))
            return;

        if (dma.CountMod4 == 0)

      {
            DoWritesAToCpu(ref dma);
        }
        else if (dma.CountMod4 == 1)

      {
            if (dma.Count == 1)

          {
                byte value = _masterMemory.MappedMemoryReadByteNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, value);
                dma.Count = 0;
            }
            else

          {
                DoWritesAToCpu(ref dma);
            }
        }
        else if (dma.CountMod4 == 2)

      {
            if (dma.Count == 2)

          {
                ushort word = _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, word);
                dma.Count = 0;
            }
            else  DoWritesAToCpu(ref dma);
        }
        else if (dma.CountMod4 == 3)

      {
            if (dma.Count == 3)

          {
                dma.Buffer = (uint)_masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress) << 16;
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));
                dma.Buffer |= _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress + 2);

                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress + 2, unchecked((byte)((dma.Buffer >> 8) & 0xFF)));
                dma.Count = 0;
            }
            else

          {
                DoWritesAToCpu(ref dma);
            }
        }

        CheckDmaFinished(ref dma);
    }

    private void SwapDmaQueue(int i, int j)

  {
        QueuedDma temp = _dmaQueue[i];
        _dmaQueue[i] = _dmaQueue[j];
        _dmaQueue[j] = temp;
    }

    private void ScuSortDma()

  {
        int i = 0;

        for (i = 0; i < 16; i++)

      {
            int j = 0;
            for (j = 0; j < 16; j++)

          {
                if (_dmaQueue[i].Status > _dmaQueue[j].Status)

              {
                    SwapDmaQueue(i, j);
                }
            }
        }
    }

    private void ScuDmaTick32(ref QueuedDma dma)

  {
        uint srcValue = 0;

        if (_masterMemory.CheckWait(dma.ReadAddress, 2))
            return;

        srcValue = _masterMemory.MappedMemoryReadLongNocache(dma.ReadAddress);
        _masterMemory.MappedMemoryWriteLongNocache(dma.WriteAddress, srcValue);

        dma.ReadAddress += dma.ReadAdd;
        dma.WriteAddress += dma.WriteAdd;
        dma.Count = unchecked(dma.Count - 4);

        CheckDmaFinished(ref dma);
    }

    private static bool IsABus(uint addr)

  {
        addr &= 0xFFFFFFF;

        if (addr >= 0x2000000 && addr <= 0x58FFFFF)
            return true;

        return false;
    }

    private static bool IsBBus(uint addr)

  {
        addr &= 0xFFFFFFF;

        if (addr >= 0x5A00000 && addr <= 0x5F8011F)
            return true;

        return false;
    }

    private static bool IsCpuBus(uint addr)

  {
        addr &= 0xFFFFFFF;

        if (IsABus(addr))
            return false;
        if (IsBBus(addr))
            return false;

        return true;
    }

    private static int GetBusType(uint src, uint dst)
    {
        bool srcTypeA = IsABus(src);
        bool srcTypeB = IsBBus(src);
        bool srcTypeCpu = (!srcTypeA) && (!srcTypeB);

        bool dstTypeA = IsABus(dst);
        bool dstTypeB = IsBBus(dst);
        bool dstTypeCpu = (!dstTypeA) && (!dstTypeB);

        if (srcTypeA && dstTypeB)
            return DmaTransferAToB;

        if (srcTypeCpu && dstTypeB)
            return DmaTransferCpuToB;

        if (srcTypeA && dstTypeCpu)
            return DmaTransferAToCpu;

        if (srcTypeB && dstTypeCpu)
            return DmaTransferBToCpu;

        if (srcTypeCpu && dstTypeA)
            return DmaTransferCpuToA;

        if (srcTypeB && dstTypeA)
            return DmaTransferBToA;

        return 0;
    }

    private void ScuDmaSortActivate(ref QueuedDma dma)
    {
        ScuSortDma();

        ref QueuedDma next = ref _dmaQueue[0];
        if (ScuActiveDmaExists() || next.Status != DmaStatusQueued)
            return;

        next.Status = DmaStatusActive;
        if (next.Level <= 2)
            _registers.DSTA |= 0x10u << (next.Level * 4);
        if (dma.BusType == DmaTransferAToB)
            _registers.DSTA |= 0x300000;
    }

    private void ScuEnqueueDma(ref QueuedDma dma, uint readReg, uint writeReg, uint countReg, uint addReg, uint modeReg, int level)

  {
        dma = default;

        dma.ReadAddress = readReg;
        dma.WriteAddress = writeReg;
        dma.IndirectAddress = writeReg;
        dma.AddSetting = (int)(addReg & 0x7);
        dma.WriteAdd = GetWriteAddValue(addReg & 0x7);
        dma.IsIndirect = (int)((modeReg >> 24) & 1);
        dma.ReadAddrUpdate = (int)((modeReg >> 16) & 1);
        dma.WriteAddrUpdate = (int)((modeReg >> 8) & 1);
        dma.StartingFactor = (int)(modeReg & 7);
        dma.OriginalCount = dma.Count = countReg;
        dma.Level = level;

        if (dma.IsIndirect != 0)
            DmaReadIndirect(ref dma);

        dma.CountMod4 = (int)(dma.Count % 4);
        dma.Status = dma.StartingFactor == 7 ? DmaStatusQueued : DmaStatusWaitingFactor;
        if (((addReg >> 8) & 1) != 0)
            dma.ReadAdd = 4;

        dma.BusType = GetBusType(dma.ReadAddress, dma.WriteAddress);

        if (dma.IsIndirect == 0)

      {
            if (dma.Level > 0)
            {
                dma.Count &= 0xFFF;

                if (dma.Count == 0)
                    dma.Count = 0x1000;
            }
            else
            {
                if (dma.Count == 0)
                    dma.Count = 0x100000;
            }
        }

        ScuDmaSortActivate(ref dma);
    }

    private void ScuInsertDma(uint readReg, uint writeReg, uint countReg, uint addReg, uint modeReg, int level)
    {
        int i = 0;
        for (i = 0; i < 16; i++)

      {
            if (_dmaQueue[i].Status == DmaStatusFinished)

          {
                ScuEnqueueDma(ref _dmaQueue[i], readReg, writeReg, countReg, addReg, modeReg, level);
                break;
            }
        }

        ScuSortDma();
    }

    private void AdjustRa0Wa0(ref QueuedDma dma)

  {
        DspRegisters sc = _dsp;

        bool isABus = ((dma.DspAddress & 0x0F000000) >= 0x02000000 &&
            (dma.DspAddress & 0x0FF00000) <= 0x05800000);

        bool isCBus = (dma.DspAddress & 0x0F000000) == 0x06000000;

        if (dma.DspDmaType == 1 || dma.DspDmaType == 3)

      {
            switch (dma.DspAddSetting)

          {
            case 0:
            case 1:
            case 4:
            case 5:
                sc.RA0 += 1;
                break;
            case 2:
            case 3:
            case 6:
            case 7:
                sc.RA0 += dma.DspOrigCount;
                break;
            default:
                break;
            }
        }
        else if (dma.DspDmaType == 2 || dma.DspDmaType == 4)

      {
            if (isCBus || isABus)

          {
                switch (dma.DspAddSetting)

              {
                case 0:
                    sc.WA0 += 1;
                    break;
                case 1:
                    if (dma.DspOrigCount == 1 || dma.DspOrigCount == 2)
                        sc.WA0 += 1;
                    else
                        sc.WA0 += (dma.DspOrigCount >> 1) + 1;
                    break;
                case 2:
                    sc.WA0 += dma.DspOrigCount;
                    break;
                case 3:
                    sc.WA0 += (dma.DspOrigCount * 2) - 1;
                    break;
                case 4:
                    sc.WA0 += (dma.DspOrigCount * 4) - 3;
                    break;
                case 5:
                    sc.WA0 += (dma.DspOrigCount * 8) - 7;
                    break;
                case 6:
                    sc.WA0 += (dma.DspOrigCount * 16) - 15;
                    break;
                case 7:
                    sc.WA0 += (dma.DspOrigCount * 32) - 31;
                    break;
                default:
                    break;
                }
            }
            else

          {

                switch (dma.DspAddSetting)

              {
                case 0:
                    sc.WA0 += 1;
                    break;
                case 1:
                    sc.WA0 += dma.DspOrigCount;
                    break;
                case 2:
                    sc.WA0 += (dma.DspOrigCount * 2) - 1;
                    break;
                case 3:
                    sc.WA0 += (dma.DspOrigCount * 4) - 3;
                    break;
                case 4:
                    sc.WA0 += (dma.DspOrigCount * 8) - 7;
                    break;
                case 5:
                    sc.WA0 += (dma.DspOrigCount * 16) - 15;
                    break;
                case 6:
                    sc.WA0 += (dma.DspOrigCount * 32) - 31;
                    break;
                case 7:
                    sc.WA0 += (dma.DspOrigCount * 64) - 63;
                    break;
                default:
                    break;
                }
            }
        }
    }

    private void ScuDmaTickDsp(ref QueuedDma dma)

  {
        DspRegisters sc = _dsp;

        if (dma.DspDmaType == 1)

      {
            if (_masterMemory.CheckWait(dma.DspAddress, 2))
                return;

            sc.MD[dma.DspBank, dma.Ct] = _masterMemory.MappedMemoryReadLongNocache(dma.DspAddress);
            dma.Ct++;
            dma.Ct &= 0x3F;

            if (dma.DspBus == DspCpuBus || dma.DspBus == DspABus)

          {
                switch (dma.DspAddSetting)

              {
                case 0:
                case 1:
                case 4:
                case 5:
                    break;
                case 2:
                case 3:
                case 6:
                case 7:
                    dma.DspAddress += 4;
                    break;
                default:
                    break;
                }
            }
            else
                dma.DspAddress += 4;

            dma.Count--;
        }
        else if (dma.DspDmaType == 2 || dma.DspDmaType == 4)

      {
            if (dma.DspBus == DspABus || dma.DspBus == DspCpuBus)

          {
                uint value = sc.MD[dma.DspBank, dma.Ct];
                _masterMemory.MappedMemoryWriteLongNocache(dma.DspAddress, value);

                switch (dma.DspAddSetting)

              {
                case 0:
                    break;
                case 1:
                    if ((dma.NumWritten & 1) != 0)
                        dma.DspAddress += 4;

                    dma.NumWritten++;
                    break;
                case 2:
                    dma.DspAddress += 4;
                    break;
                case 3:
                    dma.DspAddress += 8;
                    break;
                case 4:
                    dma.DspAddress += 16;
                    break;
                case 5:
                    dma.DspAddress += 32;
                    break;
                case 6:
                    dma.DspAddress += 64;
                    break;
                case 7:
                    dma.DspAddress += 128;
                    break;
                default:
                    break;
                }
            }
            else

          {
                uint value = sc.MD[dma.DspBank, dma.Ct];
                _masterMemory.MappedMemoryWriteWordNocache(dma.DspAddress, (ushort)(value >> 16));
                dma.DspAddress += (uint)(dma.DspAdd << 1);
                _masterMemory.MappedMemoryWriteWordNocache(dma.DspAddress, unchecked((ushort)value));
                dma.DspAddress += (uint)(dma.DspAdd << 1);
            }

            dma.Ct++;
            dma.Ct &= 0x3F;
            dma.Count--;
        }
        else if (dma.DspDmaType == 3)

      {
            if (dma.DspBank > 3)
            {
                sc.ProgramRam[dma.ProgramRamCounter] = _masterMemory.MappedMemoryReadLongNocache(dma.DspAddress);
                dma.ProgramRamCounter = unchecked((byte)(dma.ProgramRamCounter + 1));
                dma.DspAddress += (uint)dma.DspAdd << 1;
                dma.Count--;
            }
            else

          {
                if (_masterMemory.CheckWait(dma.DspAddress, 2))
                    return;

                sc.MD[dma.DspBank, dma.Ct] = _masterMemory.MappedMemoryReadLongNocache(dma.DspAddress);
                dma.Ct++;
                dma.Ct &= 0x3F;

                if (dma.DspBus == DspCpuBus || dma.DspBus == DspABus)

              {
                    switch (dma.DspAddSetting)

                  {
                    case 0:
                    case 1:
                    case 4:
                    case 5:
                        break;
                    case 2:
                    case 3:
                    case 6:
                    case 7:
                        dma.DspAddress += 4;
                        break;
                    default:
                        break;
                    }
                }
                else
                    dma.DspAddress += (uint)(dma.DspAdd);

                dma.Count--;
            }
        }

        CheckDspDmaFinished(ref dma);
    }

    private void CheckDspDmaFinished(ref QueuedDma dma)
    {
        if (dma.Count != 0)
            return;

        _registers.DSTA &= ~1u;
        _registers.DSTA &= ~0x700000u;
        _dsp.ProgControlPort.T0 = 0;
        DmaFinish(ref dma);
    }

    private static void GetWriteAddFromB(ref QueuedDma dma)

  {
        switch (dma.AddSetting)

      {
        case 0:
            break;
        case 1:
            if ((dma.NumWritten % 8) == 0)
                dma.WriteAddress += 4;
            break;
        case 2:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 4;
            break;
        case 3:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 8;
            break;
        case 4:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 16;
            break;
        case 5:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 32;
            break;
        case 6:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 64;
            break;
        case 7:
            if ((dma.NumWritten % 4) == 0)
                dma.WriteAddress += 128;
            break;
        }
    }

    private void DoWriteFromB(ref QueuedDma dma)

  {
        if (dma.SecondWord == 0)

      {
            dma.Buffer = (uint)_masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress) << 16;
            dma.SecondWord = 1;
            dma.Count -= 2;
            dma.NumWritten += 2;
        }
        else

      {
            dma.Buffer |= _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress + 2);
            _masterMemory.MappedMemoryWriteLongNocache(dma.WriteAddress, dma.Buffer);
            dma.ReadAddress += 4;
            dma.Count -= 2;
            dma.NumWritten += 2;
            dma.SecondWord = 0;

            GetWriteAddAToCpu(ref dma);
        }
    }

    private void ScuDmaTickFromB(ref QueuedDma dma)

  {
        if (_masterMemory.CheckWait(dma.ReadAddress, 1))
            return;

        if (dma.CountMod4 == 0)

      {
            DoWriteFromB(ref dma);
        }
        else if (dma.CountMod4 == 1)

      {
            if (dma.Count == 1)

          {
                byte value = _masterMemory.MappedMemoryReadByteNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress, value);
                dma.Count = 0;
            }
            else

          {
                DoWriteFromB(ref dma);
            }
        }
        else if (dma.CountMod4 == 2)

      {
            if (dma.Count == 2)

          {
                ushort word = _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, word);
                dma.Count = 0;
            }
            else
                DoWriteFromB(ref dma);
        }
        else if (dma.CountMod4 == 3)

      {
            if (dma.Count == 3)

          {
                byte value;
                ushort word = _masterMemory.MappedMemoryReadWordNocache(dma.ReadAddress);
                _masterMemory.MappedMemoryWriteWordNocache(dma.WriteAddress, word);

                value = _masterMemory.MappedMemoryReadByteNocache(dma.ReadAddress + 2);
                _masterMemory.MappedMemoryWriteByteNocache(dma.WriteAddress + 2, value);
                dma.Count = 0;
            }
            else

          {
                DoWriteFromB(ref dma);
            }
        }

        CheckDmaFinished(ref dma);
    }

    private void ScuDmaTick(ref QueuedDma dma)

  {
        if (dma.IsDsp != 0)
            ScuDmaTickDsp(ref dma);

        else if (dma.BusType == DmaTransferCpuToB || dma.BusType == DmaTransferAToB)
            ScuDmaTickToB(ref dma);

        else if (dma.BusType == DmaTransferAToCpu || dma.BusType == DmaTransferCpuToA)
            ScuDmaTickAToCpu(ref dma);

        else if (dma.BusType == DmaTransferBToCpu || dma.BusType == DmaTransferBToA)
            ScuDmaTickFromB(ref dma);
        else

            ScuDmaTick32(ref dma);
    }

    private void ScuDmaTickAll(uint cycles)
    {
        for (uint i = 0; i < cycles; i++)
        {
            if (_dmaQueue[0].Status == DmaStatusActive)
                ScuDmaTick(ref _dmaQueue[0]);
        }
    }

    private void ScuDma(DmaInfo dma)

  {
        byte readAdd, writeAdd;

        if ((dma.AddValue & 0x100) != 0)
            readAdd = 4;
        else
            readAdd = 0;

        switch (dma.AddValue & 0x7)
        {
            case 0x0:
                writeAdd = 0;
                break;
            case 0x1:
                writeAdd = 2;
                break;
            case 0x2:
                writeAdd = 4;
                break;
            case 0x3:
                writeAdd = 8;
                break;
            case 0x4:
                writeAdd = 16;
                break;
            case 0x5:
                writeAdd = 32;
                break;
            case 0x6:
                writeAdd = 64;
                break;
            case 0x7:
                writeAdd = 128;
                break;
            default:
                writeAdd = 0;
                break;
        }

        if ((dma.ModeAddressUpdate & 0x1000000) != 0)
        {
            while (true)
            {
                uint transferSize = _masterMemory.MappedMemoryReadLongNocache(dma.WriteAddress);
                uint writeAddress = _masterMemory.MappedMemoryReadLongNocache(dma.WriteAddress + 4);
                uint readAddress = _masterMemory.MappedMemoryReadLongNocache(dma.WriteAddress + 8);

                DoDma(readAddress & 0x7FFFFFFF, readAdd, writeAddress, writeAdd, transferSize);

                if ((readAddress & 0x80000000) != 0)
                    break;

                dma.WriteAddress += 12;
            }

            switch (dma.Mode)
            {
                case 0:
                    SendLevel0DmaEnd();
                    break;
                case 1:
                    SendLevel1DmaEnd();
                    break;
                case 2:
                    SendLevel2DmaEnd();
                    break;
            }
        }
        else
        {

            if (dma.Mode > 0)
            {
                dma.TransferNumber &= 0xFFF;

                if (dma.TransferNumber == 0)
                    dma.TransferNumber = 0x1000;
            }
            else
            {
                if (dma.TransferNumber == 0)
                    dma.TransferNumber = 0x100000;
            }

            DoDma(dma.ReadAddress, readAdd, dma.WriteAddress, writeAdd, dma.TransferNumber);

            switch (dma.Mode)
            {
                case 0:
                    SendLevel0DmaEnd();
                    break;
                case 1:
                    SendLevel1DmaEnd();
                    break;
                case 2:
                    SendLevel2DmaEnd();
                    break;
            }
        }
    }

}
