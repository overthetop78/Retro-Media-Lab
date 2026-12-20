using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private static readonly Dynarec.MemoryAccess DataWordAccess = new(DspPortableDataSpace, sizeof(uint), sizeof(uint), false, false, (int)DspPortableHelper.ReadData, (int)DspPortableHelper.WriteData);

        private Dynarec.Value ReadData(Dynarec.Value address)
        {
            int before = Snapshot(false), after = Snapshot(true);
            return _b.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, address,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _b.AddMemoryAccess(DataWordAccess));
        }

        private void WriteData(Dynarec.Value address, Dynarec.Value value)
        {
            int before = Snapshot(false), after = Snapshot(true);
            _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _b.AddMemoryAccess(DataWordAccess));
        }

        private Dynarec.Value Read(uint source)
        {
            if (source <= 7)
            {
                int bank = (int)(source & 3);
                if ((source & 4) != 0) _increments |= 1 << bank;
                Dynarec.Value index = Add(K(bank * DspDataBankWords), And(Get(DspSlot.CT0 + bank), 63));
                Dynarec.Value word = ReadData(Shl(index, 2));
                return Unary(Dynarec.IrOp.ZeroExtend, word, Dynarec.DataType.I64);
            }
            return source switch
            {
                9 => And(Get(DspSlot.ALU), uint.MaxValue),
                10 => And(Shr(Get(DspSlot.ALU), 16), uint.MaxValue),
                _ => K(0)
            };
        }

        private void Increment(int bank)
            => Set(DspSlot.CT0 + bank, And(Add(Get(DspSlot.CT0 + bank), K(1)), 63));

        private void CommitIncrements()
        {
            for (int bank = 0; bank < 4; bank++)
                if ((_increments & (1 << bank)) != 0) Increment(bank);
            _increments = 0;
        }

        private void Write(uint destination, Dynarec.Value value, bool immediate)
        {
            if (destination <= 3)
            {
                int bank = (int)destination;
                Dynarec.Value index = Add(K(bank * DspDataBankWords), And(Get(DspSlot.CT0 + bank), 63));
                WriteData(Shl(index, 2), Low32(value));
                Increment(bank);
                return;
            }
            switch (destination)
            {
                case 4: Set(DspSlot.RX, Sign32(value)); break;
                case 5: Set(DspSlot.P, Sign32(value)); break;
                case 6: Set(DspSlot.RA0, And(value, immediate ? 0x1FFFFFF : uint.MaxValue)); break;
                case 7: Set(DspSlot.WA0, And(value, immediate ? 0x1FFFFFF : uint.MaxValue)); break;
                case 10: Set(DspSlot.LOP, And(value, DspLoopMask)); break;
                case 11 when !immediate: Set(DspSlot.TOP, And(value, byte.MaxValue)); break;
                case 12 when immediate:
                    Set(DspSlot.TOP, And(Add(Get(DspSlot.PC), K(1)), byte.MaxValue));
                    Set(DspSlot.Jump, value);
                    Set(DspSlot.Delayed, K(0));
                    break;
                case >= 12 and <= 15 when !immediate:
                    Set(DspSlot.CT0 + (int)destination - 12, And(value, 63));
                    break;
            }
        }

        private Dynarec.Value Condition(uint condition)
        {
            long mask = (condition & 31) switch
            {
                1 => 1L << DspZeroFlagShift,
                2 => 1L << DspSignFlagShift,
                3 => (1L << DspZeroFlagShift) | (1L << DspSignFlagShift),
                4 => 1L << DspCarryFlagShift,
                8 => 1L << DspPortableT0Shift,
                _ => 0
            };
            if (mask == 0) return C(0u);
            Dynarec.Value zero = Predicate(Equal(And(Get(DspSlot.Control), mask), 0));
            return (condition & 32) == 0 ? zero : Binary(Dynarec.IrOp.Equal, zero, C(0u), Dynarec.DataType.I32);
        }

        private void Transfer(uint word)
        {
            switch (word >> DspInstructionGroupShift)
            {
                case 0:
                    if (((word >> 23) & 4) != 0) Set(DspSlot.RX, Sign32(Read((word >> 20) & 7)));
                    if (((word >> 23) & 3) == 2) Set(DspSlot.P, Get(DspSlot.Multiply));
                    if (((word >> 23) & 3) == 3) Set(DspSlot.P, Sign32(Read((word >> 20) & 7)));
                    if (((word >> 17) & 4) != 0) Set(DspSlot.RY, Sign32(Read((word >> 14) & 7)));
                    switch ((word >> 17) & 3)
                    {
                        case 1: Set(DspSlot.AC, K(0)); break;
                        case 2: Set(DspSlot.AC, Get(DspSlot.ALU)); break;
                        case 3: Set(DspSlot.AC, Sign32(Read((word >> 14) & 7))); break;
                    }
                    CommitIncrements();
                    if (((word >> 12) & 3) == 1)
                        Write((word >> 8) & 15, K(unchecked((uint)(sbyte)word)), false);
                    if (((word >> 12) & 3) == 3)
                    {
                        Dynarec.Value value = Read(word & 15);
                        Write((word >> 8) & 15, value, false);
                        CommitIncrements();
                    }
                    break;
                case 2:
                {
                    bool conditional = (word & (1u << 25)) != 0;
                    if (conditional) BeginIf(Condition((word >> 19) & 63));
                    uint immediate = conditional
                        ? unchecked((uint)((int)(word << 13) >> 13))
                        : unchecked((uint)((int)(word << 7) >> 7));
                    Write((word >> 26) & 15, K(immediate), true);
                    if (conditional) EndIf();
                    break;
                }
                case 3:
                    switch (word >> DspInstructionClassShift)
                    {
                        case 13:
                        {
                            uint condition = (word >> 19) & 127;
                            Dynarec.Value taken = condition == 0 ? C(1u) :
                                (condition & 64) != 0 ? Condition(condition & 63) : C(0u);
                            BeginIf(taken);
                            Set(DspSlot.Jump, K(word & byte.MaxValue));
                            Set(DspSlot.Delayed, K(0));
                            EndIf();
                            break;
                        }
                        case 14:
                        {
                            Dynarec.Value active = Binary(Dynarec.IrOp.Equal,
                                Predicate(Equal(Get(DspSlot.LOP), 0)), C(0u), Dynarec.DataType.I32);
                            BeginIf(active);
                            Set(DspSlot.Jump, Get((word & DspPortableLoopTargetMask) != 0 ? DspSlot.PC : DspSlot.TOP));
                            Set(DspSlot.Delayed, K(0));
                            Set(DspSlot.LOP, Sub(Get(DspSlot.LOP), K(1)));
                            EndIf();
                            break;
                        }
                    }
                    break;
            }
        }
    }
}
