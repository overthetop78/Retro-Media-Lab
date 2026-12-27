using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    // Facts derived solely from integer SSA expressions; no mapping is cached here.
    private sealed class AddressBits
    {
        private readonly record struct Bits(ulong Zero, ulong One);
        private readonly IrInstruction?[] _definitions;
        private readonly Bits[] _facts;
        private readonly AddressAnalysisState[] _analysisStates;

        internal AddressBits(IrRegion region)
        {
            _definitions = new IrInstruction?[region.Types.Length];
            _facts = new Bits[region.Types.Length];
            _analysisStates = new AddressAnalysisState[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (!instruction.Result.IsNone)
                        _definitions[instruction.Result.Id] = instruction;
        }

        internal bool Zero(Value value, ulong mask) => (Get(value).Zero & mask) == mask;
        internal ulong Maximum(Value value) => ~Get(value).Zero;

        internal bool Slice(Value value, int shift, out int index)
        {
            Bits bits = Get(value);
            ulong mask = Limits.DispatchMask << shift;
            index = (int)((bits.One >> shift) & Limits.DispatchMask);
            return ((bits.Zero | bits.One) & mask) == mask;
        }

        private Bits Get(Value value)
        {
            int width = Bytes(value.Type) * Limits.ByteBits;
            ulong mask = width >= Limits.AddressBits ? ulong.MaxValue : (1UL << width) - 1;
            Bits unknown = new(~mask, 0);
            if (_analysisStates[value.Id] == AddressAnalysisState.Complete) return _facts[value.Id];
            if (_analysisStates[value.Id] == AddressAnalysisState.Visiting) return unknown;
            _analysisStates[value.Id] = AddressAnalysisState.Visiting;
            Bits bits = unknown;
            if (_definitions[value.Id] is { } instruction)
            {
                if (instruction.Op == IrOp.Constant)
                    bits = new(~instruction.Immediate, instruction.Immediate);
                else if (instruction.Op is IrOp.Copy or IrOp.ZeroExtend or IrOp.Truncate)
                    bits = Get(instruction.A);
                else if (instruction.Op is IrOp.And or IrOp.Or)
                {
                    Bits first = Get(instruction.A), second = Get(instruction.B);
                    bits = instruction.Op == IrOp.And
                        ? new(first.Zero | second.Zero, first.One & second.One)
                        : new(first.Zero & second.Zero, first.One | second.One);
                }
            }
            bits = new((bits.Zero & mask) | ~mask, bits.One & mask);
            _facts[value.Id] = bits;
            _analysisStates[value.Id] = AddressAnalysisState.Complete;
            return bits;
        }
    }
}
