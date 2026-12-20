using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

/// <summary>ARM 26 bits : pipeline matériel, instructions conditionnelles et exceptions de la carte.</summary>
/// <remarks>Le bus emprunté possède la mémoire et ses temps d’accès. Aucun appel système
/// du programme invité n’est remplacé par une opération de l’hôte.</remarks>
public sealed partial class CpuArm26 : ICpuArm26
{
    private readonly IArmBus bus;
    private readonly Arm26Model model;

    public CpuArm26(IArmBus bus) : this(bus, Arm26Model.Arm2) { }

    public CpuArm26(IArmBus bus, Arm26Configuration configuration)
        : this(bus, (configuration ?? throw new ArgumentNullException(nameof(configuration))).Model) { }

    internal CpuArm26(IArmBus bus, Arm26Model model)
    {
        this.bus = bus;
        this.model = model;
        _cacheWords = model == Arm26Model.Arm3 ? new uint[Arm3Constants.CacheWordCount] : [];
        _cacheTags = model == Arm26Model.Arm3 ? new uint[Arm3Constants.CacheLineCount] : [];
        _cacheValid = model == Arm26Model.Arm3 ? new bool[Arm3Constants.CacheLineCount] : [];
        _cacheIndex = new Dictionary<uint, int>(model == Arm26Model.Arm3 ? Arm3Constants.CacheLineCount : 0);
    }
    private readonly uint[] _registers = GC.AllocateArray<uint>(Arm26CompilationConstants.StateWords, pinned: true);
    private readonly uint[,] _banks = new uint[Arm26Constants.ModeCount, Arm26Constants.FiqBankedRegisters];
    private readonly uint[] _pipeline = new uint[Arm26Constants.PipelineWords];
    private readonly bool[] _prefetchAborts = new bool[Arm26Constants.PipelineWords];
    private uint _address;
    private uint _status;
    private bool _pipelineReady;
    private bool _nextFetchSequential;
    private Arm26Mode _operandMode;
    private Arm26Mode? _deferredOperandMode;

    public uint PC => _address;
    public uint Status => _status;
    public Arm26Mode Mode => (Arm26Mode)(_status & Arm26Constants.ModeMask);
    public uint InstructionAddress { get; private set; }
    public long Cycles { get; private set; }
    public long Instructions { get; private set; }

    public void Reset()
    {
        InvalidatePortableCode();
        Array.Clear(_registers);
        Array.Clear(_banks);
        _status = Arm26Constants.IrqDisable | Arm26Constants.FiqDisable | (uint)Arm26Mode.Supervisor;
        _address = Arm26Constants.ResetVector;
        _operandMode = Mode;
        _deferredOperandMode = null;
        _pipelineReady = false;
        ResetCache();
        Instructions = Cycles = NativeInstructions = CompiledInstructions = 0;
        InternalCycle();
        RefillPipeline();
    }
}
