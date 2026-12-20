using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Interfaces;
using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

/// <summary>Registres et interruptions de l’ULA ; le CPU exécute lui-même le MOS Electron.</summary>
public sealed partial class ElectronUla : IElectronUla
{
    private readonly ElectronVideo _video;
    private readonly IElectronTapePins _tape;
    private byte _status;
    private byte _interrupts;
    private int _comms;
    private readonly ElectronCommsCounter _commsCounter = new();

    public ElectronUla(IElectronRamPins ram, IElectronTapePins tape)
        : this(new ElectronVideo(ram), tape)
    {
    }

    internal ElectronUla(ElectronVideo video, IElectronTapePins tape)
    {
        _video = video;
        _tape = tape;
        Reset(true);
    }

    public int RomPage { get; private set; }
    public bool Motor { get; private set; }
    public bool CapsLock { get; private set; }
    public bool Irq => (_status & _interrupts & ElectronUlaConstants.EnabledInterruptMask) != 0;
    public short SoundSample => _comms == ElectronUlaConstants.SoundMode ? (_commsCounter.SoundLevel ? (short)ElectronUlaConstants.SpeakerAmplitude : (short)-ElectronUlaConstants.SpeakerAmplitude) : (short)0;

    public void Reset(bool cold)
    {
        // BREAK drives the CPU reset output, not the ULA power-on input.
        if (!cold) return;
        _status = ElectronUlaConstants.PowerOnInterrupt;
        _interrupts = 0;
        RomPage = 0;
        _comms = ElectronUlaConstants.UnusedCommsMode;
        _commsCounter.Reset();
        Motor = CapsLock = false;
        ResetSerial();
        ResetBus(cold);
    }

    public byte Read(int register)
    {
        switch (register & ElectronUlaConstants.RegisterMask)
        {
            case ElectronUlaConstants.InterruptRegister:
                var result = (byte)(_status | ElectronUlaConstants.StatusHigh | (Irq ? ElectronUlaConstants.InterruptSummary : 0));
                _status &= unchecked((byte)~ElectronUlaConstants.PowerOnInterrupt);
                return result;
            case ElectronUlaConstants.TapeDataRegister:
                _status &= unchecked((byte)~ElectronUlaConstants.ReceiveFullInterrupt);
                return _received;
            default:
                return ElectronUlaConstants.UnusedUlaRegister;
        }
    }

    public void Write(int register, byte value)
    {
        register &= ElectronUlaConstants.RegisterMask;
        switch (register)
        {
            case ElectronUlaConstants.InterruptRegister:
                _interrupts = value;
                break;
            case ElectronUlaConstants.ScreenStartLowRegister:
            case ElectronUlaConstants.ScreenStartHighRegister:
                _video.WriteStart(register == ElectronUlaConstants.ScreenStartHighRegister, value);
                break;
            case ElectronUlaConstants.TapeDataRegister:
                LoadTransmitter(value);
                break;
            case ElectronUlaConstants.PageInterruptRegister:
                if ((value & ElectronUlaConstants.ClearNmiPriority) != 0) ClearRamPriority();
                if ((RomPage & ElectronUlaConstants.InternalPageMask) != ElectronUlaConstants.InternalPageSelect || (value & ElectronUlaConstants.InternalPageSelect) != 0)
                    RomPage = value & ElectronUlaConstants.PageMask;
                if ((value & ElectronUlaConstants.ClearDisplayEnd) != 0) _status &= unchecked((byte)~ElectronUlaConstants.DisplayEndInterrupt);
                if ((value & ElectronUlaConstants.ClearClock) != 0) _status &= unchecked((byte)~ElectronUlaConstants.ClockInterrupt);
                if ((value & ElectronUlaConstants.ClearHighTone) != 0) _status &= unchecked((byte)~ElectronUlaConstants.HighToneInterrupt);
                break;
            case ElectronUlaConstants.DividerRegister:
                _commsCounter.WriteDivider(value);
                break;
            case ElectronUlaConstants.ControlRegister:
                _comms = (value >> ElectronUlaConstants.CommsShift) & ElectronUlaConstants.CommsMask;
                Motor = (value & ElectronUlaConstants.TapeMotorMask) != 0;
                CapsLock = (value & ElectronUlaConstants.CapsLockMask) != 0;
                _video.SetMode(value);
                break;
            default:
                if (register >= ElectronUlaConstants.PaletteStartRegister) _video.WritePalette(register - ElectronUlaConstants.PaletteStartRegister, value);
                break;
        }
    }

    public void Tick()
    {
        TickBus();
        TickSerial();
        _tape.Tick(Motor);
        _video.Tick();
        if (_video.ClockInterruptEdge) _status |= ElectronUlaConstants.ClockInterrupt;
        if (_video.DisplayEndInterruptEdge) _status |= ElectronUlaConstants.DisplayEndInterrupt;
    }
}
