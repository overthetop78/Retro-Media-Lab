namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed class SmpcState
{



    internal readonly byte[] Registers = new byte[Smpc.RegisterCount];
    internal readonly byte[] Smem = new byte[Smpc.SmemLength];
    internal byte DotSelect;
    internal byte MasterNmi;
    internal byte SoundReset;
    internal byte SystemReset;
    internal byte ResetButton;
    internal byte Ste;
    internal byte ResetDisabled;
    internal byte Intback;
    internal byte IntbackInput0;
    internal byte FirstPeripheral;
    internal SmpcRegion RegionId;
    internal int Timing;
    internal SmpcIntbackPhase IntbackPhase;
    internal int IntbackElapsed;
    internal byte IntbackPortModes;
    internal bool PeripheralPortsLatched;
    internal long ElapsedMicroseconds;
    internal long LastVBlankIn = -1;
    internal long VideoPeriod;
    internal long CollectionStart = -1;
    internal long CollectionScheduled = -1;
    internal long CollectionDuration;
    internal bool CollectionKnown;
    internal readonly byte[] CommandInputs = new byte[Smpc.RtcDataLength];
    internal byte ActiveCommand;
    internal byte PendingCommand;
    internal bool CommandActive;
    internal bool HasPendingCommand;
    internal bool CommandPublished;
    internal byte ResetButtonFrames;
    internal bool ResetButtonNmiSent;
    internal bool ResetButtonPulse;
    internal bool SlaveRunning;
    internal bool CdRunning = true;
    internal readonly SmpcPortData Port1 = new();
    internal readonly SmpcPortData Port2 = new();

    internal readonly byte[] PortDataLatches = new byte[Smpc.PeripheralPortCount];

    internal readonly SmpcRtcState Rtc = new();

    internal byte Command { get => Registers[Smpc.CommandRegisterIndex]; set => Registers[Smpc.CommandRegisterIndex] = value; }
    internal Span<byte> Output => Registers.AsSpan(Smpc.OutputRegisterIndex, Smpc.OutputRegisterCount);
    internal byte Status { get => Registers[Smpc.StatusRegisterIndex]; set => Registers[Smpc.StatusRegisterIndex] = value; }
    internal byte StatusFlag { get => Registers[Smpc.StatusFlagRegisterIndex]; set => Registers[Smpc.StatusFlagRegisterIndex] = value; }
    internal Span<byte> PortDataRegisters => Registers.AsSpan(Smpc.PortDataRegisterIndex, Smpc.PeripheralPortCount);
    internal Span<byte> DataDirection => Registers.AsSpan(Smpc.DataDirectionRegisterIndex, Smpc.PeripheralPortCount);
    internal byte IoSelect { get => Registers[Smpc.IoSelectRegisterIndex]; set => Registers[Smpc.IoSelectRegisterIndex] = value; }
    internal byte ExternalLatchEnable { get => Registers[Smpc.ExternalLatchRegisterIndex]; set => Registers[Smpc.ExternalLatchRegisterIndex] = value; }
}
