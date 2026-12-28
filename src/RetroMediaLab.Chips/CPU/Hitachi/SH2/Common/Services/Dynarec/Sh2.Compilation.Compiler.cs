using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void DispatchAdvance()
        {
            int next = _b.AddExit(new(Sh2CompilationConstants.AdvanceAddress, _key.Mode, _key.Variant, _key.MemoryView), [], true);
            _b.Exit(Dynarec.ExitReason.None, next);
        }

        private void DispatchFetchedInstruction()
        {
            // Dispatch only the word fetched by this CPU. A miss resumes with the same
            // latched opcode and PC, without another bus transaction or cycle charge.
            Dynarec.Value opcode = Load(Sh2CompilationConstants.Word.Opcode);
            Dynarec.Value index = Wide(Shl(opcode, Sh2CompilationConstants.InstructionAlignmentShift), false);
            int next = _b.AddExit(_key, [], true,
                [
                    new(Dynarec.LocationField.Pc, index),
                    new(Dynarec.LocationField.Variant, LoadWide(Sh2CompilationConstants.Word.Variant))
                ]);
            _b.Exit(Dynarec.ExitReason.None, next);
        }

        internal Dynarec.IrRegion Compile()
        {
            if (_key.MemoryView != 0 || _key.Continuation != 0 ||
                _key.Mode != (ulong)Sh2CompilationConstants.Point.Execute ||
                _length is < 1 or > Sh2CompilationConstants.WordsPerKey)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            bool slot = false;
            for (_index = 0; _index < _length; _index++)
            {
                _opcode = unchecked((ushort)(_words >> (_index * Sh2CompilationConstants.OpcodeBits)));
                _kind = Sh2InstructionSet.Decode(_opcode);
                bool branch = Sh2InstructionSet.IsDelayedBranch(_opcode);
                if (_index != 0 && (branch || _index + 1 == _length))
                {
                    uint distance = slot ? 1u : (uint)_index;
                    Store(Sh2CompilationConstants.Word.ProgramCounter,
                        Add(Pc, U(distance * Sh2CompilationConstants.InstructionBytes)));
                }
                // A taken delayed branch commits its target after the slot.
                // A conditional branch that fell through left Branch at zero.
                if (slot)
                    Store(Sh2CompilationConstants.Word.Branch,
                        Shl(Load(Sh2CompilationConstants.Word.Branch), 1));
                slot = branch;
                _ended = false;
                if (!(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitControlTransfers() || TryEmitControl()) || !_ended)
                    throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            }
            _b.AddDependency(new(Sh2CompilationConstants.OpcodeSpace, _key.Pc, sizeof(ushort), _words));
            return _b.Finish(_entry);
        }
    }
}
