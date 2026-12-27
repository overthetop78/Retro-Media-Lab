using System;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController
{
    private readonly Sh4Context _context;
    private readonly Sh4AddressSpace _addressSpace;
    private Sh4Mmu _mmu => _addressSpace.Mmu;
    private readonly Action _resetCodeCache;
    private readonly Sh4Configuration _configuration;
    private readonly Sh4InstructionCache _instructionCache;
    private readonly Sh4OperandCache _operandCache;
    internal uint[] Registers { get; } = GC.AllocateArray<uint>(RegisterCount, pinned: true);
}
