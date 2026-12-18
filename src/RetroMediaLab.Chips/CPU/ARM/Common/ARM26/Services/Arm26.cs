using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

/// <summary>ARM 26 bits : pipeline matériel, instructions conditionnelles et exceptions de la carte.</summary>
/// <remarks>Le bus emprunté possède la mémoire et ses temps d’accès. Aucun appel système
/// du programme invité n’est remplacé par une opération de l’hôte.</remarks>
public sealed partial class CpuArm26(IArmBus bus, Arm26Model model = Arm26Model.Arm2) : ICpuArm26
{
    private readonly uint[] _registers = GC.AllocateArray<uint>(N.StateWords, pinned: true);
    private readonly uint[,] _banks = new uint[C.ModeCount, C.FiqBankedRegisters];
    private readonly uint[] _pipeline = new uint[C.PipelineWords];
    private readonly bool[] _prefetchAborts = new bool[C.PipelineWords];
    private uint _address;
    private uint _status;
    private bool _pipelineReady;
    private bool _nextFetchSequential;
    private Arm26Mode _operandMode;
    private Arm26Mode? _deferredOperandMode;

    public uint PC => _address;
    public uint Status => _status;
    public Arm26Mode Mode => (Arm26Mode)(_status & C.ModeMask);
    public uint InstructionAddress { get; private set; }
    public long Cycles { get; private set; }
    public long Instructions { get; private set; }

    public void Reset()
    {
        InvalidatePortableCode();
        Array.Clear(_registers);
        Array.Clear(_banks);
        _status = C.IrqDisable | C.FiqDisable | (uint)Arm26Mode.Supervisor;
        _address = C.ResetVector;
        _operandMode = Mode;
        _deferredOperandMode = null;
        _pipelineReady = false;
        ResetCache();
        Instructions = Cycles = NativeInstructions = CompiledInstructions = 0;
        InternalCycle();
        RefillPipeline();
    }
}
