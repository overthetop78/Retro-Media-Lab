using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using Port = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces.ICpuArm26;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    uint Port.PC => _cpu.PC;
    uint Port.Status => _cpu.Status;
    Arm26Mode Port.Mode => _cpu.Mode;
    uint Port.InstructionAddress => _cpu.InstructionAddress;
    long Port.Cycles => _cpu.Cycles;
    long Port.Instructions => _cpu.Instructions;
    void Port.Reset() => _cpu.Reset();
    void Port.Step() => _cpu.Step();
    uint Port.GetRegister(int register) => _cpu.GetRegister(register);
    bool Port.UseDynarec { get => _cpu.UseDynarec; set => _cpu.UseDynarec = value; }
    long Port.NativeInstructions => _cpu.NativeInstructions;
    long Port.CompiledInstructions => _cpu.CompiledInstructions;
    void Port.RunWhile(Func<bool> canContinue) => _cpu.RunWhile(canContinue);
    byte[] Port.SaveContext() => _cpu.SaveContext();
    bool Port.CanLoadContext(ReadOnlySpan<byte> state) => _cpu.CanLoadContext(state);
    void Port.LoadContext(ReadOnlySpan<byte> state) => _cpu.LoadContext(state);
}
