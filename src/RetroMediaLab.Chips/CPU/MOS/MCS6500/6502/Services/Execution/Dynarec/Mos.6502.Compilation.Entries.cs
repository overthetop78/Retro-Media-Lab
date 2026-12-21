using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void EnterCapturedInstruction(CapturedInstruction instruction, bool reusable)
            {
                Checkpoint(instruction.Address, _completedCycles);
                _checkpointCycleBase = _completedCycles;
                if (!reusable) return;

                var location = new Dynarec.TranslationLocation(instruction.Address,
                    _key.Mode, _key.Variant, _key.MemoryView, _key.Continuation);
                int incoming = _b.CreateBlock();
                int body = _b.CreateBlock();
                _b.Jump(incoming);
                _b.SelectBlock(incoming);
                _b.Jump(body);

                int entry = _b.CreateBlock();
                _b.AddEntry(location, entry);
                _b.SelectBlock(entry);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                    Dynarec.Value.None, immediate: _blockCycles,
                    auxiliary: _b.AddExit(location, [], false));

                Dynarec.Value[]? restored = null;
                if (_directRegisters is not null)
                {
                    restored = new Dynarec.Value[_directRegisters.Length];
                    for (int i = 0; i < restored.Length; i++)
                        restored[i] = LoadState(Cpu6502CompilationConstants.Offset(
                            (Cpu6502CompilationConstants.Word)i), Dynarec.DataType.I32);
                }
                _b.Jump(body);
                _b.SelectBlock(body);
                if (restored is not null)
                    for (int i = 0; i < restored.Length; i++)
                        _directRegisters![i] = _b.Phi(Dynarec.DataType.I32,
                            [new(incoming, _directRegisters[i]), new(entry, restored[i])]);
            }
        }
    }
}
