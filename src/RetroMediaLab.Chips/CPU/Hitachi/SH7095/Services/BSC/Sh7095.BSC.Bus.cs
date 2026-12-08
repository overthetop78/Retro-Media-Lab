using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly ISh7095ExternalBus? _physicalBus;
    private Sh7095BscTransaction _busTransaction;
    private bool _processingPhysicalBus, _resumePhysicalTransfer, _physicalReplyPending;
    private byte _pendingBusReset;
    private int _previousBusArea = -1;
    private bool _previousBusWrite;
    private ulong _previousBusEnd;

    private static bool IsPhysicalAddress(uint address) => address < 0x08000000 || address is >= 0x20000000 and < 0x28000000;

    private uint ReadPhysicalBus(uint address, int size, Sh7095BusCycleType type)
    {
        uint generation = _signalGeneration;
        try
        {
            if (ResumePhysicalTransfer(address, size, type)) _resumePhysicalTransfer = false;
            else { WaitForPhysicalBusIdle(generation); _physicalReplyPending = true; BeginPhysicalBusTransfer(address, size, type, 0); }
            while (_busTransaction.Completed < size) AdvanceToPhysicalBusEvent(generation);
            uint data = _busTransaction.Data0;
            if (_busTransaction.LittleEndian)
                data = size == 2 ? BinaryPrimitives.ReverseEndianness((ushort)data) : size == 4 ? BinaryPrimitives.ReverseEndianness(data) : data;
            return data;
        }
        finally
        {
            if (generation == _signalGeneration) { _physicalReplyPending = false; SchedulePeripheralEvent(); }
        }
    }

    private void WritePhysicalBus(uint address, int size, uint data)
    {
        uint generation = _signalGeneration;
        try
        {
            if (ResumePhysicalTransfer(address, size, Sh7095BusCycleType.DataWrite)) _resumePhysicalTransfer = false;
            else { WaitForPhysicalBusIdle(generation); _physicalReplyPending = true; BeginPhysicalBusTransfer(address, size, Sh7095BusCycleType.DataWrite, data); }
            while (_busTransaction.Completed < size) AdvanceToPhysicalBusEvent(generation);
        }
        finally
        {
            if (generation == _signalGeneration) { _physicalReplyPending = false; SchedulePeripheralEvent(); }
        }
    }

    private bool ResumePhysicalTransfer(uint address, int size, Sh7095BusCycleType type)
    {
        if (!_resumePhysicalTransfer) return false;
        if (_busTransaction.Address != (address & 0x07ffffff) || _busTransaction.Length != size || _busTransaction.Type != type)
            throw new InvalidOperationException("Resume the restored physical operand before starting a different host transfer.");
        return true;
    }

    private void BeginPhysicalBusTransfer(uint address, int size, Sh7095BusCycleType type, uint data)
    {
        if (_busTransaction.Phase != Sh7095BscPhase.Idle) throw new InvalidOperationException("The physical bus is already executing a transaction.");
        if (size is not (1 or 2 or 4 or 16)) throw new ArgumentOutOfRangeException(nameof(size));
        uint physical = address & 0x07ffffff;
        int area = (int)(physical >> 25);
        ushort bcr1 = (ushort)Io32(0x1e0), mcr = (ushort)Io32(0x1ec);
        Sh7095BscMemory memory = DecodeBusMemory(area, bcr1);
        int width = DecodeBusWidth(area, memory, (ushort)Io32(0x1e4), mcr, _physicalBus!.Area0Width);
        bool write = type is Sh7095BusCycleType.DataWrite or Sh7095BusCycleType.DmaWrite or Sh7095BusCycleType.DmaSingleWrite;
        bool little = area == 2 && (bcr1 & 0x1000) != 0;
        if (write && little) data = size == 2 ? BinaryPrimitives.ReverseEndianness((ushort)data) : size == 4 ? BinaryPrimitives.ReverseEndianness(data) : data;
        _busTransaction = new()
        {
            Phase = Sh7095BscPhase.AwaitingBus, Memory = memory, Type = type,
            Address = physical, Area = (byte)area, Width = (byte)width, Length = (byte)size,
            Bcr1 = bcr1, Wcr = (ushort)Io32(0x1e8), Mcr = mcr, Data0 = data,
            Write = write, LittleEndian = little, StartedAt = Ticks, NextEvent = Ticks
        };
        SchedulePeripheralEvent();
    }

    private uint CurrentPhysicalAddress
    {
        get
        {
            ref var t = ref _busTransaction;
            uint address = t.Address + t.Completed;
            return t.Length == 16 && t.Type is Sh7095BusCycleType.DataRead or Sh7095BusCycleType.InstructionFetch
                ? (t.Address & ~15u) | (address & 15u) : address;
        }
    }

    private Sh7095BusCycle CurrentPhysicalBeat()
    {
        ref var t = ref _busTransaction;
        bool single = t.Type is Sh7095BusCycleType.DmaSingleRead or Sh7095BusCycleType.DmaSingleWrite;
        return new(CurrentPhysicalAddress, t.Width, t.Type, t.BeatData, t.BeatStartedAt, t.ByteEnable, (byte)(1 << t.Area),
            single ? _dmaTransaction.Channel : -1, single && (_dmaTransaction.Control & 0x80) != 0);
    }

    private void StartPhysicalBeat()
    {
        ref var t = ref _busTransaction;
        int offset = (int)((t.Address + t.Completed) & (uint)(t.Width - 1));
        t.BeatBytes = (byte)Math.Min(t.Length - t.Completed, t.Width - offset);
        t.ByteEnable = (byte)(((1 << t.BeatBytes) - 1) << offset);
        t.BeatData = 0;
        if (t.Write)
        {
            int sourceShift = (t.Length - t.Completed - t.BeatBytes) * 8;
            uint mask = t.BeatBytes == 4 ? uint.MaxValue : (1u << (t.BeatBytes * 8)) - 1;
            t.BeatData = ((t.Data0 >> sourceShift) & mask) << ((t.Width - offset - t.BeatBytes) * 8);
        }
        t.BeatStartedAt = Ticks;
        int clocks = PhysicalBeatClocks();
        Sh7095BusCycle beat = CurrentPhysicalBeat();
        bool externalWait = t.Memory is Sh7095BscMemory.Ordinary or Sh7095BscMemory.BurstRom
            ? OrdinarySoftwareWaits(t.Area, t.Bcr1, t.Wcr) != 0
            : t.Memory is Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram && DramCasClocks(t.Wcr) > 1;
        if (t.Width == 1 && t.Length == 2) externalWait = false; // 7.4.2: no external WAIT on an 8-bit bus word access.
        int additional = externalWait ? _physicalBus!.AdditionalWaitStates(in beat) : 0;
        if (additional < 0) throw new InvalidOperationException("An external WAIT duration cannot be negative.");
        t.Phase = Sh7095BscPhase.Transferring;
        t.NextEvent = Ticks + (ulong)clocks + (uint)additional;
        StartDackBeat();
    }

    private int PhysicalBeatClocks()
    {
        ref var t = ref _busTransaction;
        if (t.Memory is Sh7095BscMemory.Ordinary or Sh7095BscMemory.BurstRom)
        {
            int waits = OrdinarySoftwareWaits(t.Area, t.Bcr1, t.Wcr);
            bool nibble = !t.Write && t.Memory == Sh7095BscMemory.BurstRom && t.Width < 4
                && (t.Address + t.Completed & 3) != 0 && t.Completed != 0;
            return 2 + waits - (nibble && waits != 0 ? 1 : 0);
        }
        if (t.Memory is Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram) return DramCasClocks(t.Wcr) + 1;
        if (t.Memory == Sh7095BscMemory.Sdram)
            return !t.Write && t.Completed == 0 ? SdramCasLatency(t.Area, t.Wcr) + 1 : 1;
        throw new InvalidOperationException("Unknown physical memory mode.");
    }

    private void CompletePhysicalBeat()
    {
        // Unobserved half-clock edges have no effect on a whole-clock transfer.
        if (_dackReleaseAt != 0 && _dackReleaseAt <= Ticks) EndDackBeat(false);
        Sh7095BusCycle beat = CurrentPhysicalBeat();
        uint generation = _signalGeneration;
        Sh7095BusResponse response = _physicalBus!.Transfer(in beat);
        if (generation != _signalGeneration) return;
        ref var t = ref _busTransaction;
        if (!t.Write || t.Type == Sh7095BusCycleType.DmaSingleWrite)
        {
            int offset = (int)((t.Address + t.Completed) & (uint)(t.Width - 1));
            for (int i = 0; i < t.BeatBytes; i++)
            {
                byte data = (byte)(response.Data >> ((t.Width - offset - i - 1) * 8));
                int word = (t.Completed + i) >> 2;
                switch (word)
                {
                    case 0: t.Data0 = (t.Data0 << 8) | data; break;
                    case 1: t.Data1 = (t.Data1 << 8) | data; break;
                    case 2: t.Data2 = (t.Data2 << 8) | data; break;
                    case 3: t.Data3 = (t.Data3 << 8) | data; break;
                }
            }
        }
        t.Completed += t.BeatBytes;
        t.Aborted |= DmaBusCycleDisabled(t.Type);
        bool more = t.Completed < t.Length && !t.Aborted;
        // A canceled cache-fill/16-byte DMA request finishes its current longword (7.11.1).
        if (_pendingBusReset != 0 && (t.Completed & 3) == 0) more = false;
        if (t.Memory == Sh7095BscMemory.Sdram)
        {
            if (t.Write) CompleteSdramWriteBeat();
            else if (!more) { CompleteSdramReadOperand(); return; }
        }
        else if (t.Memory is Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram) CompleteDramBeat(more);
        if (more)
        {
            if (t.Memory == Sh7095BscMemory.Sdram && !t.Write) StartPhysicalBeat();
            else StartPhysicalMemoryAccess();
            return;
        }
        FinishPhysicalBusTransfer();
    }

    private void FinishPhysicalBusTransfer()
    {
        _previousBusArea = _busTransaction.Area; _previousBusWrite = _busTransaction.Write; _previousBusEnd = Ticks;
        _busTransaction.Phase = Sh7095BscPhase.Idle; _busTransaction.NextEvent = ulong.MaxValue;
    }
}
