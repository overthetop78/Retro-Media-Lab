namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private sealed class DspNativeTranslator
    {
        private readonly List<DspNativeOperation> _operations = [];
        private int _temporary = (int)DspSlot.Count;
        private int _maximum = (int)DspSlot.Count;
        private int _labels = 1;
        private int _increments;
        private byte _pc;
        private bool _knownPc;
        private bool _multiplyDirty;
        private bool _setsJump;
        private int _possiblePending = DspPendingBranchInstructions;
        private bool _checkPc = true;
        private int NewLabel() => _labels++;
        private void Emit(DspNativeOp op, int destination = 0, int left = 0, int right = 0, long value = 0) => _operations.Add(new(op, destination, left, right, value));
        private int Result(DspNativeOp op, int a = 0, int b = 0, long value = 0)
        {
            int result = _temporary++;
            _maximum = Math.Max(_maximum, _temporary);
            Emit(op, result, a, b, value);
            return result;
        }

        private int K(long value) => Result(DspNativeOp.Constant, value: value);
        private int Get(DspSlot slot) => slot == DspSlot.PC && _knownPc ? K(_pc) : Result(DspNativeOp.Copy, (int)slot);
        private void Set(DspSlot slot, int value)
        {
            if (slot is DspSlot.RX or DspSlot.RY) _multiplyDirty = true;
            if (slot == DspSlot.Jump) _setsJump = true;
            Emit(DspNativeOp.Copy, (int)slot, value);
        }
        private int Add(int a, int b) => Result(DspNativeOp.Add, a, b);
        private int Sub(int a, int b) => Result(DspNativeOp.Subtract, a, b);
        private int And(int a, long mask) => Result(DspNativeOp.And, a, K(mask));
        private int Or(int a, int b) => Result(DspNativeOp.Or, a, b);
        private int Xor(int a, int b) => Result(DspNativeOp.Xor, a, b);
        private int Shl(int a, int bits) => Result(DspNativeOp.Left, a, value: bits);
        private int Shr(int a, int bits) => Result(DspNativeOp.Right, a, value: bits);
        private int Equal(int a, long b) => Result(DspNativeOp.Equal, a, K(b));
        private int Bit(int a, int bit) => Result(DspNativeOp.ExtractBit, a, value: bit);
        private int Sign32(int a) => Result(DspNativeOp.SignExtend32, a);
        private void Mark(int label) => Emit(DspNativeOp.Label, label);
        private void Jump(int label) => Emit(DspNativeOp.Jump, label);
        private void IfZero(int value, int label) => Emit(DspNativeOp.JumpZero, label, value);
        private void IfNonzero(int value, int label) => Emit(DspNativeOp.JumpNonzero, label, value);
        internal static DspNativeTranslation Translate(Scu scu, byte start, uint? fetchedWord = null, bool single = false)
        {
            var t = new DspNativeTranslator();
            int[] entries = new int[single ? 1 : DspCompiledBlockLength];
            for (int i = 0; i < entries.Length; i++)
                entries[i] = t.NewLabel();
            var targets = new HashSet<byte>();
            var words = new uint[entries.Length];
            for (int count = 0; count < words.Length; count++)
            {
                byte pc = unchecked((byte)(start + count));
                uint word = count == 0 && fetchedWord.HasValue ? fetchedWord.Value : scu._dsp.ProgramRam[pc];
                words[count] = word;
                if (word >> DspInstructionClassShift == 13 && ((word >> 19) & 127) == 0)
                    targets.Add((byte)word);
                if (word >> DspInstructionClassShift == 14 && (word & 0x08000000) != 0)
                    targets.Add(pc);
                if (word >> DspInstructionGroupShift == 2 && ((word >> 26) & 15) == 12)
                    targets.Add((byte)word);
            }
            for (int count = 0; count < words.Length;)
            {
                int length = Math.Min(DspBudgetGroupInstructions, words.Length - count);
                for (int index = 1; index < length; index++)
                {
                    if (targets.Contains(unchecked((byte)(start + count + index))))
                    {
                        length = index;
                        break;
                    }
                }
                byte pc = unchecked((byte)(start + count));
                if (count == 0 || targets.Contains(pc))
                {
                    t._possiblePending = DspPendingBranchInstructions;
                    t._checkPc = true;
                }
                t.Mark(entries[count]);
                t._temporary = (int)DspSlot.Count;
                t.IfZero(t.Result(DspNativeOp.Less, t.Add(t.Get(DspSlot.Used), t.K(length - 1)), t.Get(DspSlot.Budget)), DspNativeReturnLabel);
                for (int index = 0; index < length; index++)
                    t.Instruction(unchecked((byte)(pc + index)), words[count + index], count + index == 0 || targets.Contains(unchecked((byte)(pc + index))));
                count += length;
            }

            t.Mark(DspNativeExitLabel);
            t._knownPc = false;
            t._temporary = (int)DspSlot.Count;
            t.IfZero(t.Result(DspNativeOp.Less, t.Get(DspSlot.Used), t.Get(DspSlot.Budget)), DspNativeReturnLabel);
            t.IfZero(t.And(t.Get(DspSlot.Control), DspExecuteMask), DspNativeReturnLabel);
            foreach (byte target in targets)
            {
                int index = unchecked((byte)(target - start));
                if (index < entries.Length)
                    t.IfNonzero(t.Equal(t.Get(DspSlot.PC), target), entries[index]);
            }

            t.Mark(DspNativeReturnLabel);
            return new(t._operations.ToArray(), t._maximum);
        }

        private void Instruction(byte pc, uint word, bool entry)
        {
            _temporary = (int)DspSlot.Count;
            _increments = 0;
            _knownPc = false;
            _multiplyDirty = entry;
            _setsJump = false;
            if (_checkPc)
                IfZero(Equal(Get(DspSlot.PC), pc), DspNativeExitLabel);
            _pc = pc;
            _knownPc = true;
            if (word >> DspInstructionClassShift == 12)
            {
                Set(DspSlot.DmaInstruction, K(word));
                Set(DspSlot.Reason, K(DecodeDma(word) + DspNativeDmaBase));
                Jump(DspNativeReturnLabel);
                return;
            }
            Alu(word >> DspAluShift);
            Transfer(word);
            if (word >> DspInstructionClassShift == 15)
                Jump(DspNativeReturnLabel);
            else
                Finish();
        }

        private static int DecodeDma(uint word)
        {
            if (((word >> 10) & 31) == 0)
                return 0;
            if (((word >> 10) & 31) == 4)
                return 1;
            if (((word >> 11) & 15) == 4)
                return 2;
            if (((word >> 10) & 31) == 12)
                return 3;
            if (((word >> 11) & 15) == 8)
                return 4;
            if (((word >> 10) & 31) == 20)
                return 5;
            if (((word >> 11) & 15) == 12)
                return 6;
            if (((word >> 10) & 31) == 28)
                return 7;
            return 8;
        }

        private void Alu(uint op)
        {
            if (op > DspAluRotateByte)
                return;
            int a = Get(DspSlot.AC);
            if (op == DspAluNop)
            {
                Set(DspSlot.ALU, And(a, DspValueMask));
                return;
            }

            if (op is not (DspAluAnd or DspAluOr or DspAluXor or DspAluAdd or DspAluSubtract or DspAluAdd48 or DspAluShiftRight or DspAluRotateRight or DspAluShiftLeft or DspAluRotateLeft or DspAluRotateByte))
                return;
            bool wide = op == DspAluAdd48, arithmetic = op is DspAluAdd or DspAluSubtract or DspAluAdd48;
            int left = And(a, wide ? DspValueMask : uint.MaxValue), right = And(Get(DspSlot.P), wide ? DspValueMask : uint.MaxValue);
            int result = op switch
            {
                DspAluAnd => Result(DspNativeOp.And, left, right),
                DspAluOr => Or(left, right),
                DspAluXor => Xor(left, right),
                DspAluAdd or DspAluAdd48 => Add(left, right),
                DspAluSubtract => Sub(left, right),
                DspAluShiftRight => Or(Shr(left, 1), And(left, DspLowSignMask)),
                DspAluRotateRight => Result(DspNativeOp.RotateLeft32, left, value: DspRotateBitShift),
                DspAluShiftLeft => Shl(left, 1),
                DspAluRotateLeft => Result(DspNativeOp.RotateLeft32, left, value: 1),
                _ => Result(DspNativeOp.RotateLeft32, left, value: DspRotateByteShift)};
            int carry = op switch
            {
                DspAluAdd => Bit(result, 32),
                DspAluAdd48 => Bit(result, 48),
                DspAluSubtract => Result(DspNativeOp.Less, left, right),
                DspAluShiftRight or DspAluRotateRight => And(left, 1),
                DspAluShiftLeft or DspAluRotateLeft => Bit(left, 31),
                DspAluRotateByte => Bit(left, 24),
                _ => K(0)};
            result = And(result, wide ? DspValueMask : uint.MaxValue);
            int flags = Shl(carry, DspCarryFlagShift);
            flags = Or(flags, Shl(Equal(result, 0), DspZeroFlagShift));
            flags = Or(flags, Shl(Bit(result, wide ? 47 : 31), DspSignFlagShift));
            if (arithmetic)
            {
                int signs = Xor(left, right);
                if (op != DspAluSubtract)
                    signs = Xor(signs, K(-1));
                int overflow = Bit(Result(DspNativeOp.And, signs, Xor(left, result)), wide ? 47 : 31);
                flags = Or(flags, Shl(overflow, DspOverflowFlagShift));
            }

            Set(DspSlot.Control, Result(DspNativeOp.ReplaceBits, Get(DspSlot.Control), flags, arithmetic ? DspArithmeticFlagsMask : DspLogicFlagsMask));
            Set(DspSlot.ALU, wide ? result : Or(And(a, DspUpperMask), result));
        }

        private int Read(uint source)
        {
            if (source <= 7)
            {
                int bank = (int)(source & 3);
                if ((source & 4) != 0)
                    _increments |= 1 << bank;
                return Result(DspNativeOp.ReadWord, Get(DspSlot.Md), Add(K(bank * DspDataBankWords), And(Get(DspSlot.CT0 + bank), 63)));
            }

            if (source == 9)
                return And(Get(DspSlot.ALU), uint.MaxValue);
            if (source == 10)
                return And(Shr(Get(DspSlot.ALU), 16), uint.MaxValue);
            return K(0);
        }

        private void Increment(int bank) => Set(DspSlot.CT0 + bank, And(Add(Get(DspSlot.CT0 + bank), K(1)), 63));
        private void Commit()
        {
            for (int bank = 0; bank < 4; bank++)
                if ((_increments & (1 << bank)) != 0)
                    Increment(bank);
            _increments = 0;
        }

        private void Write(uint destination, int value, bool immediate)
        {
            if (destination <= 3)
            {
                int bank = (int)destination;
                Emit(DspNativeOp.WriteWord, value, Get(DspSlot.Md), Add(K(bank * DspDataBankWords), And(Get(DspSlot.CT0 + bank), 63)));
                Increment(bank);
                return;
            }

            switch (destination)
            {
                case 4:
                    Set(DspSlot.RX, Sign32(value));
                    break;
                case 5:
                    Set(DspSlot.P, Sign32(value));
                    break;
                case 6:
                    Set(DspSlot.RA0, And(value, immediate ? 0x1ffffff : uint.MaxValue));
                    break;
                case 7:
                    Set(DspSlot.WA0, And(value, immediate ? 0x1ffffff : uint.MaxValue));
                    break;
                case 10:
                    Set(DspSlot.LOP, And(value, DspLoopMask));
                    break;
                case 11 when !immediate:
                    Set(DspSlot.TOP, And(value, 255));
                    break;
                case 12 when immediate:
                    Set(DspSlot.TOP, And(Add(Get(DspSlot.PC), K(1)), 255));
                    Set(DspSlot.Jump, value);
                    Set(DspSlot.Delayed, K(0));
                    break;
                case >= 12 and <= 15 when !immediate:
                    Set(DspSlot.CT0 + (int)destination - 12, And(value, 63));
                    break;
            }
        }

        private void Condition(uint condition, int skip)
        {
            long mask = (condition & 31) switch
            {
                1 => 1 << DspZeroFlagShift,
                2 => 1 << DspSignFlagShift,
                3 => (1 << DspZeroFlagShift) | (1 << DspSignFlagShift),
                4 => 1 << DspCarryFlagShift,
                8 => 1 << 23,
                _ => 0
            };
            if (mask == 0)
            {
                Jump(skip);
                return;
            }

            int bits = And(Get(DspSlot.Control), mask);
            if ((condition & 32) == 0)
                IfNonzero(bits, skip);
            else
                IfZero(bits, skip);
        }

        private void Transfer(uint word)
        {
            switch (word >> DspInstructionGroupShift)
            {
                case 0:
                    if (((word >> 23) & 4) != 0)
                        Set(DspSlot.RX, Sign32(Read((word >> 20) & 7)));
                    if (((word >> 23) & 3) == 2)
                        Set(DspSlot.P, Get(DspSlot.Multiply));
                    if (((word >> 23) & 3) == 3)
                        Set(DspSlot.P, Sign32(Read((word >> 20) & 7)));
                    if (((word >> 17) & 4) != 0)
                        Set(DspSlot.RY, Sign32(Read((word >> 14) & 7)));
                    switch ((word >> 17) & 3)
                    {
                        case 1:
                            Set(DspSlot.AC, K(0));
                            break;
                        case 2:
                            Set(DspSlot.AC, Get(DspSlot.ALU));
                            break;
                        case 3:
                            Set(DspSlot.AC, Sign32(Read((word >> 14) & 7)));
                            break;
                    }

                    Commit();
                    if (((word >> 12) & 3) == 1)
                        Write((word >> 8) & 15, K(unchecked((uint)(sbyte)word)), false);
                    if (((word >> 12) & 3) == 3)
                    {
                        int value = Read(word & 15);
                        Write((word >> 8) & 15, value, false);
                        Commit();
                    }

                    break;
                case 2:
                    int skip = NewLabel();
                    bool conditional = (word & (1u << 25)) != 0;
                    if (conditional)
                        Condition((word >> 19) & 63, skip);
                    uint immediate = conditional ? unchecked((uint)((int)(word << 13) >> 13)) : unchecked((uint)((int)(word << 7) >> 7));
                    Write((word >> 26) & 15, K(immediate), true);
                    Mark(skip);
                    break;
                case 3:
                    switch (word >> DspInstructionClassShift)
                    {
                        case 13:
                            int done = NewLabel();
                            uint condition = (word >> 19) & 127;
                            if (condition != 0)
                            {
                                if ((condition & 64) == 0)
                                    Jump(done);
                                else
                                    Condition(condition & 63, done);
                            }

                            Set(DspSlot.Jump, K(word & 255));
                            Set(DspSlot.Delayed, K(0));
                            Mark(done);
                            break;
                        case 14:
                            int end = NewLabel();
                            IfZero(Get(DspSlot.LOP), end);
                            Set(DspSlot.Jump, Get((word & 0x08000000) != 0 ? DspSlot.PC : DspSlot.TOP));
                            Set(DspSlot.Delayed, K(0));
                            Set(DspSlot.LOP, Sub(Get(DspSlot.LOP), K(1)));
                            Mark(end);
                            break;
                        case 15:
                            int flags = And(Get(DspSlot.Control), ~(long)DspExecuteMask);
                            if ((word & 0x08000000) != 0)
                            {
                                flags = Or(flags, K(DspEndMask));
                                Set(DspSlot.Reason, K(DspNativeEndInterrupt));
                            }
                            else
                                Set(DspSlot.Reason, K(DspNativeEnd));
                            Set(DspSlot.Control, flags);
                            break;
                    }

                    break;
            }
        }

        private void Finish()
        {
            if (_multiplyDirty)
                Set(DspSlot.Multiply, And(Result(DspNativeOp.Multiply, Get(DspSlot.RX), Get(DspSlot.RY)), DspValueMask));
            Set(DspSlot.PC, And(Add(Get(DspSlot.PC), K(1)), 255));
            if (_setsJump) _possiblePending = DspPendingBranchInstructions;
            _checkPc = _possiblePending != 0;
            if (_possiblePending == 0)
            {
                Set(DspSlot.Used, Add(Get(DspSlot.Used), K(1)));
                return;
            }
            _possiblePending--;
            int none = NewLabel(), arm = NewLabel(), done = NewLabel();
            IfNonzero(Equal(Get(DspSlot.Jump), uint.MaxValue), none);
            IfZero(Get(DspSlot.Delayed), arm);
            Set(DspSlot.PC, And(Get(DspSlot.Jump), 255));
            Set(DspSlot.Jump, K(uint.MaxValue));
            Jump(done);
            Mark(arm);
            Set(DspSlot.Delayed, K(1));
            Mark(done);
            Mark(none);
            Set(DspSlot.Used, Add(Get(DspSlot.Used), K(1)));
        }
    }
}
