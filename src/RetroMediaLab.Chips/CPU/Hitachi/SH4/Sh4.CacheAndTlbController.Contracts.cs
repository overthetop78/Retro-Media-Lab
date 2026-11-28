namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController(
    Sh4Context context, Sh4AddressSpace addressSpace, Action resetCodeCache, Sh4Configuration configuration,
    Sh4InstructionCache instructionCache, Sh4OperandCache operandCache)
    : Sh4RegisterBank(18)
{
    private readonly Sh4Context _context = context;
    private Sh4Mmu _mmu => addressSpace.Mmu;
    private readonly Action _resetCodeCache = resetCodeCache;
    private readonly Sh4Configuration _configuration = configuration;
    private readonly Sh4InstructionCache _instructionCache = instructionCache;
    private readonly Sh4OperandCache _operandCache = operandCache;

    internal partial void WriteQueueAddress(uint address, uint value);
}
