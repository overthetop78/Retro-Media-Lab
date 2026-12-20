using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private bool ServiceInterrupt()
    {
        var fast = _firqSampled;
        var irq = _irqSampled;
        var nmi = _nmiPending && _stackInitialized;
        if (_sync && (irq || fast || _nmiPending))
        {
            _sync = false;
            SetBusStatus(false, false);
            // BA falls before the dead bus-reacquisition cycle, even for a masked request.
            ClockBusCycle();
            if (_resetLatched) throw new ResetAcceptedException();
        }
        if (nmi)
        {
            _nmiPending = false;
            Interrupt(Cpu6809Constants.NmiVector, false, Cpu6809Constants.IrqMask | Cpu6809Constants.FirqMask);
            return true;
        }
        if (fast && !IsSet(Cpu6809Constants.FirqMask)) { Interrupt(Cpu6809Constants.FirqVector, true, Cpu6809Constants.IrqMask | Cpu6809Constants.FirqMask); return true; }
        if (irq && !IsSet(Cpu6809Constants.IrqMask)) { Interrupt(Cpu6809Constants.IrqVector, false, Cpu6809Constants.IrqMask); return true; }
        return false;
    }

    private void Interrupt(ushort vector, bool fast, byte masks)
    {
        var start = _processorCycles;
        var waiting = _cwai;
        if (!waiting)
        {
            Read(PC);
            Read(PC);
            Idle();
            Flag(Cpu6809Constants.EntireState, !fast);
            PushRegisters(fast ? (byte)0x81 : byte.MaxValue, false);
        }

        _cwai = _sync = false;
        CC |= masks;
        Idle();
        PC = ReadVector(vector);
        Pad(start, waiting ? 4 : fast ? 10 : 19);
    }

    private int SoftwareInterrupt(int page)
    {
        Read(PC);
        Idle();
        Flag(Cpu6809Constants.EntireState, true);
        PushRegisters(byte.MaxValue, false);
        if (page == 0) CC |= Cpu6809Constants.IrqMask | Cpu6809Constants.FirqMask;
        Idle();
        PC = ReadVector(page == 0x10 ? Cpu6809Constants.SwiTwoVector : page == 0x11 ? Cpu6809Constants.SwiThreeVector : Cpu6809Constants.SwiVector);
        return page == 0 ? 19 : 20;
    }

    private int ReturnInterrupt()
    {
        Read(PC);
        PullRegisters(0x01, false);
        var entire = IsSet(Cpu6809Constants.EntireState);
        PullRegisters(entire ? (byte)0xfe : (byte)0x80, false);
        Read(S);
        return entire ? 15 : 6;
    }
}
