using RetroMediaLab.Chips.Common.Registers;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController(
    Sh4Context context, Sh4AddressSpace addressSpace, Action resetCodeCache, Sh4Configuration configuration,
    Sh4InstructionCache instructionCache, Sh4OperandCache operandCache)
    : RegisterBank(18, pinned: true)
{
    private readonly Sh4Context _context = context;
    private Sh4Mmu _mmu => addressSpace.Mmu;
    private readonly Action _resetCodeCache = resetCodeCache;
    private readonly Sh4Configuration _configuration = configuration;
    private readonly Sh4InstructionCache _instructionCache = instructionCache;
    private readonly Sh4OperandCache _operandCache = operandCache;

    internal unsafe nuint PageTableEntryHighPointer
    {
        get
        {
            fixed (uint* registers = Registers)
                return (nuint)(registers + GetRegisterIndex(Sh4MemoryMappedRegisters.PageTableEntryHighAddress));
        }
    }

    internal partial void WriteQueueAddress(uint address, uint value);
}
