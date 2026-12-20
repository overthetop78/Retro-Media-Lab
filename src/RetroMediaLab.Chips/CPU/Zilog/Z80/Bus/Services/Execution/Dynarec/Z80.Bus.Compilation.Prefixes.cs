using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private Dynarec.Value ModifyBits(Dynarec.Value value)
        {
            int group = OpcodeFields.Group, bit = OpcodeFields.Register;
            if (group == 0)
            {
                Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.RotateOperand(_b, FlagsAccess, value, Flags, bit, accumulator: false);
                SetFlags(result.Flags);
                return result.Value;
            }
            return Byte(group == 2 ? And(value, ~(1u << bit)) : Or(value, C(1u << bit)));
        }

        private void EmitCb()
        {
            int register = OpcodeFields.Source, group = OpcodeFields.Group;
            if (group == 1)
            {
                if (register == 6) Read(Load(Z80BusCompilationConstants.Word.HL), CpuZ80Flow.ReadBit);
                else
                {
                    Dynarec.Value value = Register(register);
                    SetFlags(Z80CompilationArithmetic.BitOperand(_b, value, value, Flags, OpcodeFields.Register));
                    Retire();
                }
                return;
            }
            if (register == 6)
            {
                Store(Z80BusCompilationConstants.Word.Address, Load(Z80BusCompilationConstants.Word.HL));
                Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.CbMemory);
                Read(Load(Z80BusCompilationConstants.Word.Address), CpuZ80Flow.ReadModifyWrite);
                return;
            }
            SetRegister(register, ModifyBits(Register(register)));
            Retire();
        }

        private void EmitIndexedCb()
        {
            Store(Z80BusCompilationConstants.Word.RegisterCode, (uint)(OpcodeFields.Source));
            Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.CbMemory);
            Internal(2, CpuZ80Flow.InternalIndexCbRead);
        }

        private void EmitEd()
        {
            int opcode = _opcode;
            if ((opcode & 0xe4) == 0xa0)
            {
                CpuZ80Operation block = (opcode & 3) switch
                {
                    0 => CpuZ80Operation.BlockTransfer,
                    1 => CpuZ80Operation.BlockCompare,
                    2 => CpuZ80Operation.BlockInput,
                    _ => CpuZ80Operation.BlockOutput
                };
                Store(Z80BusCompilationConstants.Word.Operation, (uint)block);
                if ((opcode & 2) != 0) Internal(1, CpuZ80Flow.InternalBlockStart);
                else Read(Load(Z80BusCompilationConstants.Word.HL), CpuZ80Flow.BlockReadMemory);
                return;
            }
            if ((opcode & 0xc7) == 0x44)
            {
                Apply(Z80CompilationArithmetic.AddSubtract8(_b, FlagsAccess, C(0), Accumulator, C(0), subtract: true));
                Retire();
                return;
            }
            if ((opcode & 0xc7) == 0x45)
            { Pop(CpuZ80Operation.ReturnNmi); return; }
            if ((opcode & 0xc7) == 0x46)
            {
                int selector = (opcode >> 3) & 3;
                Z80InterruptMode mode = selector < 2 ? Z80InterruptMode.Mode0
                    : selector == 2 ? Z80InterruptMode.Mode1 : Z80InterruptMode.Mode2;
                Interrupt(Z80BusCompilationConstants.InterruptAction.SetMode, (uint)mode);
                Retire();
                return;
            }
            if ((opcode & 0xc7) == 0x40)
            {
                Store(Z80BusCompilationConstants.Word.RegisterCode, (uint)(OpcodeFields.Register));
                Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.IoReadRegister);
                Dynarec.Value port = Load(Z80BusCompilationConstants.Word.BC);
                LatchNext(port);
                Cycle(Z80BusCycle.IoRead, port, C(0));
                return;
            }
            if ((opcode & 0xc7) == 0x41)
            {
                Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.IoWrite);
                Dynarec.Value port = Load(Z80BusCompilationConstants.Word.BC);
                LatchNext(port);
                int source = OpcodeFields.Register;
                Dynarec.Value value = source == 6
                    ? C((byte)(_key.Variant >> (Z80BusCompilationConstants.FieldBits * 2))) : Register(source);
                Cycle(Z80BusCycle.IoWrite, port, value);
                return;
            }
            if ((opcode & 0xcf) == 0x4a)
            { PairOperation(CpuZ80Operation.AddCarryPair, 7); return; }
            if ((opcode & 0xcf) == 0x42)
            { PairOperation(CpuZ80Operation.SubtractCarryPair, 7); return; }
            if ((opcode & 0xcf) is 0x43 or 0x4b)
            {
                Store(Z80BusCompilationConstants.Word.PairCode, (uint)(OpcodeFields.Pair));
                ImmediateWord((opcode & 0xcf) == 0x43
                    ? CpuZ80Operation.WriteAbsoluteWord : CpuZ80Operation.ReadAbsoluteWord);
                return;
            }
            switch (opcode)
            {
                case 0x47: case 0x4f: case 0x57: case 0x5f:
                    CpuZ80Operation transfer = opcode switch
                    {
                        0x47 => CpuZ80Operation.LoadIFromAccumulator,
                        0x4f => CpuZ80Operation.LoadRFromAccumulator,
                        0x57 => CpuZ80Operation.LoadAccumulatorFromI,
                        _ => CpuZ80Operation.LoadAccumulatorFromR
                    };
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)transfer);
                    Internal(1, CpuZ80Flow.InternalOperation);
                    break;
                case 0x67: case 0x6f:
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)(opcode == 0x67
                        ? CpuZ80Operation.RotateDigitsRight : CpuZ80Operation.RotateDigitsLeft));
                    Store(Z80BusCompilationConstants.Word.Address, Load(Z80BusCompilationConstants.Word.HL));
                    LatchNext(Load(Z80BusCompilationConstants.Word.Address));
                    Read(Load(Z80BusCompilationConstants.Word.Address), CpuZ80Flow.ReadModifyWrite);
                    break;
                default:
                    Retire();
                    break;
            }
        }
    }
}
