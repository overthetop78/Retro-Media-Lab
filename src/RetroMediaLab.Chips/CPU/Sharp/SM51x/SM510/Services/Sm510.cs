using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Contracts;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.SM510.Services;

/// <summary>MCU Sharp SM510 : exécution quatre bits, RAM, diviseur, pilote LCD et sorties sonores.</summary>
public sealed class Sm510
{
    public const int ClockHz = 32768;
    private readonly Sm51xCore _core;

    public Sm510(Sm51xFixedProgram program, ISm51xPins pins, int rMask = 2)
        => _core = new(Sm51xModel.Sm510, program, pins, rMask);

    public ushort ProgramCounter => _core.ProgramCounter;
    public ulong InstructionCount => _core.InstructionCount;
    public uint IllegalInstructionCount => _core.IllegalInstructionCount;
    public int DividerPhase => _core.DividerPhase;
    public bool DividerOverflowPending => _core.DividerOverflowPending;
    public void SetWakeup(bool active) => _core.SetWakeup(active);
    public void Reset() => _core.Reset();
    public void Advance(int oscillatorTicks) => _core.Advance(oscillatorTicks);
    public byte[] CaptureState() => _core.CaptureState();
    public void RestoreState(ReadOnlySpan<byte> state) => _core.RestoreState(state);
    public byte[] CaptureDataMemory() => _core.CaptureDataMemory();
    public void RestoreDataMemory(ReadOnlySpan<byte> memory) => _core.RestoreDataMemory(memory);
    public void RestoreDividerPhase(int phase) => _core.RestoreDividerPhase(phase);
}
