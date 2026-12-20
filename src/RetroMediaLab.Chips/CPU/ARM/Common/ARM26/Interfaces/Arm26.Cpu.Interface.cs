using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
/// <summary>Contrat matériel du composant CpuArm26 ; aucune ressource hôte n'est possédée par ce contrat.</summary>
public interface ICpuArm26 : IDisposable
{
    uint PC { get; }

    uint Status { get; }

    Arm26Mode Mode { get; }

    uint InstructionAddress { get; }

    long Cycles { get; }

    long Instructions { get; }

    void Reset();
    void Step();
    uint GetRegister(int register);
    bool UseDynarec { get; set; }
    long NativeInstructions { get; }
    long CompiledInstructions { get; }
    void RunWhile(Func<bool> canContinue);
    void ReleaseExecutionResources();
    byte[] SaveContext();
    bool CanLoadContext(ReadOnlySpan<byte> state);
    void LoadContext(ReadOnlySpan<byte> state);
}
