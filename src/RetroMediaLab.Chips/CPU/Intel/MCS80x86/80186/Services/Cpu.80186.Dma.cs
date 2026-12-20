using Interrupt80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using Dma80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Dma80186Constants;
using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed class DmaChannel
    {
        public int Source;
        public int Destination;
        public ushort Count;
        public ushort Control;
        public bool Request;
    }

    private readonly DmaChannel[] _dma = [new(), new()];
    private bool _dmaBusReleased;
    private int _lastDmaChannel = Dma80186Constants.ChannelCount - 1;

    public void SetDmaRequest(int channel, bool asserted) => _dma[channel].Request = asserted;

    private void ResetDma()
    {
        foreach (var channel in _dma)
        {
            channel.Source = channel.Destination = 0;
            channel.Count = channel.Control = 0;
        }
        _lastDmaChannel = Dma80186Constants.ChannelCount - 1;
        _dmaBusReleased = false;
    }

    private static bool DecodeDmaRegister(int offset, out int channel, out int register)
    {
        offset -= Dma80186Constants.RegisterBase;
        channel = offset / Dma80186Constants.ChannelStride;
        register = offset % Dma80186Constants.ChannelStride;
        return offset >= 0 && channel < Dma80186Constants.ChannelCount && register < Dma80186Constants.RegisterBytes;
    }

    private ushort ReadDmaRegister(int channel, int register)
    {
        var dma = _dma[channel];
        return register switch
        {
            Dma80186Constants.SourceLow => (ushort)dma.Source,
            Dma80186Constants.SourceHigh => (ushort)(dma.Source >> Dma80186Constants.HighAddressShift),
            Dma80186Constants.DestinationLow => (ushort)dma.Destination,
            Dma80186Constants.DestinationHigh => (ushort)(dma.Destination >> Dma80186Constants.HighAddressShift),
            Dma80186Constants.Count => dma.Count,
            Dma80186Constants.Control => dma.Control,
            _ => 0
        };
    }

    private void WriteDmaRegister(int channel, int register, ushort value)
    {
        var dma = _dma[channel];
        switch (register)
        {
            case Dma80186Constants.SourceLow:
                dma.Source = (dma.Source & ~Dma80186Constants.LowAddressMask) | value;
                break;
            case Dma80186Constants.SourceHigh:
                dma.Source = (dma.Source & Dma80186Constants.LowAddressMask) | (value & Dma80186Constants.HighAddressMask) << Dma80186Constants.HighAddressShift;
                break;
            case Dma80186Constants.DestinationLow:
                dma.Destination = (dma.Destination & ~Dma80186Constants.LowAddressMask) | value;
                break;
            case Dma80186Constants.DestinationHigh:
                dma.Destination = (dma.Destination & Dma80186Constants.LowAddressMask) | (value & Dma80186Constants.HighAddressMask) << Dma80186Constants.HighAddressShift;
                break;
            case Dma80186Constants.Count:
                dma.Count = value;
                break;
            case Dma80186Constants.Control:
                if ((value & Dma80186Constants.ChangeStart) == 0)
                    value = (ushort)((value & ~Dma80186Constants.Started) | (dma.Control & Dma80186Constants.Started));
                dma.Control = (ushort)(value & ~Dma80186Constants.ChangeStart);
                if (((_dma[0].Control | _dma[1].Control) & Dma80186Constants.TimerRequest) == 0) _timerDmaRequest = false;
                break;
        }
    }

    private bool DmaReady(int channel)
    {
        var dma = _dma[channel];
        if ((dma.Control & Dma80186Constants.Started) == 0) return false;
        var synchronization = dma.Control & Dma80186Constants.Synchronization;
        if (synchronization == Dma80186Constants.Synchronization) return false;
        if ((dma.Control & Dma80186Constants.TimerRequest) != 0) return _timerDmaRequest || synchronization != 0 && dma.Request;
        return synchronization == 0 || dma.Request;
    }

    /// <summary>Un transfert par pas pour rendre la main à l'hôte même pendant un bloc non synchronisé.</summary>
    private bool TransferDma()
    {
        if (_dmaBusReleased)
        {
            _dmaBusReleased = false;
            return false;
        }
        if (!SlaveInterruptMode && (_interruptStatus & Interrupt80186Constants.DmaHalt) != 0) return false;
        var ready0 = DmaReady(0);
        var ready1 = DmaReady(1);
        if (!ready0 && !ready1) return false;
        var selected = ready0 ? 0 : 1;
        if (ready0 && ready1)
        {
            var priority0 = (_dma[0].Control & Dma80186Constants.Priority) != 0;
            var priority1 = (_dma[1].Control & Dma80186Constants.Priority) != 0;
            selected = priority0 == priority1 ? 1 - _lastDmaChannel : priority0 ? 0 : 1;
        }
        var dma = _dma[selected];
        if ((dma.Control & Dma80186Constants.TimerRequest) != 0) _timerDmaRequest = false;
        var word = (dma.Control & Dma80186Constants.Word) != 0;
        var width = word ? 2 : 1;
        var sourceMemory = (dma.Control & Dma80186Constants.SourceMemory) != 0;
        var destinationMemory = (dma.Control & Dma80186Constants.DestinationMemory) != 0;
        var value = ReadDmaOperand(dma.Source, sourceMemory, word);
        WriteDmaOperand(dma.Destination, destinationMemory, word, value);
        dma.Source = AdvanceDmaAddress(dma.Source, dma.Control & Dma80186Constants.SourceDirection, Dma80186Constants.SourceIncrement, Dma80186Constants.SourceDecrement, width);
        dma.Destination = AdvanceDmaAddress(dma.Destination, dma.Control & Dma80186Constants.DestinationDirection, Dma80186Constants.DestinationIncrement, Dma80186Constants.DestinationDecrement, width);
        dma.Count--;
        if (dma.Count == 0)
        {
            if ((dma.Control & Dma80186Constants.InterruptOnZero) != 0) _interruptRequest |= InterruptSourceMask(Interrupt80186Constants.FirstDmaSource + selected);
            if ((dma.Control & Dma80186Constants.TerminateOnZero) != 0 || (dma.Control & Dma80186Constants.Synchronization) == 0)
                dma.Control &= unchecked((ushort)~Dma80186Constants.Started);
        }
        _lastDmaChannel = selected;
        _dmaBusReleased = (dma.Control & Dma80186Constants.Synchronization) == Dma80186Constants.DestinationSynchronization;
        Cycles += Dma80186Constants.TransferCycles + _busPenalty + (_dmaBusReleased ? Dma80186Constants.DestinationReleaseCycles : 0);
        return true;
    }

    private static int AdvanceDmaAddress(int address, int direction, int increment, int decrement, int width) =>
        (address + (direction == increment ? width : direction == decrement ? -width : 0)) & AddressMask;

    private ushort ReadDmaOperand(int address, bool memory, bool word) => memory
        ? word ? ReadMemoryWord(address) : ReadMemoryByte(address)
        : word ? ReadIoWord((ushort)address) : ReadIoByte((ushort)address);

    private void WriteDmaOperand(int address, bool memory, bool word, ushort value)
    {
        if (memory)
        {
            if (word) WriteMemoryWord(address, value); else WriteMemoryByte(address, (byte)value);
        }
        else
        {
            if (word) WriteIoWord((ushort)address, value); else WriteIoByte((ushort)address, (byte)value);
        }
    }
}
