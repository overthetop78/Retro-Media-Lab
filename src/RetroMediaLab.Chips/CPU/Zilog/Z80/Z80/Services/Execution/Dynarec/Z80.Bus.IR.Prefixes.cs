using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using A = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services.Z80BusIrArithmetic;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private J.Value ModifyBits(J.Value value)
        {
            int group = _opcode >> 6, bit = (_opcode >> 3) & 7;
            if (group == 0)
            {
                A.Result result = A.Rotate(_b, value, Flags, bit, accumulator: false);
                SetFlags(result.Flags);
                return result.Value;
            }
            return Byte(group == 2 ? And(value, ~(1u << bit)) : Or(value, C(1u << bit)));
        }

        private void EmitCb()
        {
            int register = _opcode & 7, group = _opcode >> 6;
            if (group == 1)
            {
                if (register == 6) Read(Load(N.Word.HL), CpuZ80Flow.ReadBit);
                else
                {
                    J.Value value = Register(register);
                    SetFlags(A.Bit(_b, value, value, Flags, (_opcode >> 3) & 7));
                    Retire();
                }
                return;
            }
            if (register == 6)
            {
                Store(N.Word.Address, Load(N.Word.HL));
                Store(N.Word.Operation, (uint)CpuZ80Operation.CbMemory);
                Read(Load(N.Word.Address), CpuZ80Flow.ReadModifyWrite);
                return;
            }
            SetRegister(register, ModifyBits(Register(register)));
            Retire();
        }

        private void EmitIndexedCb()
        {
            Store(N.Word.RegisterCode, (uint)(_opcode & 7));
            Store(N.Word.Operation, (uint)CpuZ80Operation.CbMemory);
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
                Store(N.Word.Operation, (uint)block);
                if ((opcode & 2) != 0) Internal(1, CpuZ80Flow.InternalBlockStart);
                else Read(Load(N.Word.HL), CpuZ80Flow.BlockReadMemory);
                return;
            }
            if ((opcode & 0xc7) == 0x44)
            {
                Apply(A.AddSubtract8(_b, C(0), Accumulator, C(0), subtract: true));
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
                Interrupt(N.InterruptAction.SetMode, (uint)mode);
                Retire();
                return;
            }
            if ((opcode & 0xc7) == 0x40)
            {
                Store(N.Word.RegisterCode, (uint)((opcode >> 3) & 7));
                Store(N.Word.Flow, (uint)CpuZ80Flow.IoReadRegister);
                J.Value port = Load(N.Word.BC);
                LatchNext(port);
                Cycle(Z80BusCycle.IoRead, port, C(0));
                return;
            }
            if ((opcode & 0xc7) == 0x41)
            {
                Store(N.Word.Flow, (uint)CpuZ80Flow.IoWrite);
                J.Value port = Load(N.Word.BC);
                LatchNext(port);
                int source = (opcode >> 3) & 7;
                J.Value value = source == 6
                    ? C((byte)(_key.Variant >> (N.FieldBits * 2))) : Register(source);
                Cycle(Z80BusCycle.IoWrite, port, value);
                return;
            }
            if ((opcode & 0xcf) == 0x4a)
            { PairOperation(CpuZ80Operation.AddCarryPair, 7); return; }
            if ((opcode & 0xcf) == 0x42)
            { PairOperation(CpuZ80Operation.SubtractCarryPair, 7); return; }
            if ((opcode & 0xcf) is 0x43 or 0x4b)
            {
                Store(N.Word.PairCode, (uint)((opcode >> 4) & 3));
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
                    Store(N.Word.Operation, (uint)transfer);
                    Internal(1, CpuZ80Flow.InternalOperation);
                    break;
                case 0x67: case 0x6f:
                    Store(N.Word.Operation, (uint)(opcode == 0x67
                        ? CpuZ80Operation.RotateDigitsRight : CpuZ80Operation.RotateDigitsLeft));
                    Store(N.Word.Address, Load(N.Word.HL));
                    LatchNext(Load(N.Word.Address));
                    Read(Load(N.Word.Address), CpuZ80Flow.ReadModifyWrite);
                    break;
                default:
                    Retire();
                    break;
            }
        }
    }
}
