using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value DataAddress(Dynarec.Value address, int bytes, out Dynarec.Value ram, bool contiguousRead = false)
        {
            address = And(address, Arm7DiCompilationConstants.DataAddressMask);
            ram = Binary(Dynarec.IrOp.LessUnsigned, address, U(Arm7DiCompilationConstants.RamWindowBytes));
            Dynarec.Value aligned = And(address, (contiguousRead ? _ramMask : Arm7DiCompilationConstants.DataAddressMask) & unchecked(~((uint)bytes - 1)));
            return EmitUnary(Dynarec.IrOp.ZeroExtend, Choose(ram, aligned, address), Dynarec.DataType.I64);
        }

        private Dynarec.Value ReadData(Arm7DiCompilationConstants.Helper helper, Dynarec.Value address)
        {
            int bytes = helper is Arm7DiCompilationConstants.Helper.Read32 ? sizeof(uint) :
                helper is Arm7DiCompilationConstants.Helper.Read16 or Arm7DiCompilationConstants.Helper.ReadSigned16
                    ? sizeof(ushort) : sizeof(byte);
            Dynarec.Value nativeAddress = DataAddress(address, bytes, out Dynarec.Value ram, contiguousRead: true);
            int before = Snapshot(false), after = Snapshot(true);
            Dynarec.Value value = _b.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, nativeAddress,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _b.AddMemoryAccess(new(Arm7DiCompilationConstants.DataReadSpace, bytes, 1, false,
                    helper == Arm7DiCompilationConstants.Helper.ReadSigned16, (int)helper)));
            if (bytes == sizeof(uint))
            {
                Dynarec.Value shift = ShiftLeft(And(address, sizeof(uint) - 1), U(3));
                value = Choose(ram, RotateRight(value, shift), value);
            }
            return value;
        }

        private void WriteData(Arm7DiCompilationConstants.Helper helper, Dynarec.Value address, Dynarec.Value value)
        {
            int bytes = helper == Arm7DiCompilationConstants.Helper.Write32 ? sizeof(uint) :
                helper == Arm7DiCompilationConstants.Helper.Write16 ? sizeof(ushort) : sizeof(byte);
            Dynarec.Value nativeAddress = DataAddress(address, bytes, out _);
            int before = Snapshot(false), after = Snapshot(true);
            _b.Effect(Dynarec.IrOp.StoreMemory, nativeAddress, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _b.AddMemoryAccess(new(Arm7DiCompilationConstants.DataMemorySpace, bytes, 1, false, false,
                    WriteService: (int)helper)));
        }

        private bool TryEmitSingleTransfer()
        {
            if ((_opcode & 0x0C000000u) != 0x04000000u)
                return false;

            bool registerOffset = (_opcode & 0x02000000u) != 0;
            if (registerOffset && (_opcode & 0x10u) != 0)
                return false;

            bool pre = (_opcode & 0x01000000u) != 0;
            bool up = (_opcode & 0x00800000u) != 0;
            bool bytes = (_opcode & 0x00400000u) != 0;
            bool writeBack = !pre || (_opcode & 0x00200000u) != 0;
            bool load = (_opcode & 0x00100000u) != 0;
            int rn = (int)((_opcode >> 16) & 15);
            int rd = (int)((_opcode >> 12) & 15);

            Dynarec.Value offset = registerOffset
                ? ShiftImmediate(Register((int)(_opcode & 15)),
                    (int)((_opcode >> 5) & 3),
                    (int)((_opcode >> 7) & 31), CarryIn).Value
                : U(_opcode & 0xFFF);
            Dynarec.Value original = Register(rn);
            Dynarec.Value adjusted = up ? Add(original, offset) : Sub(original, offset);
            Dynarec.Value address = pre ? adjusted : original;

            if (load)
            {
                Dynarec.Value value = ReadData(bytes ? Arm7DiCompilationConstants.Helper.Read8 : Arm7DiCompilationConstants.Helper.Read32, address);
                Register(rd, value);
                if (writeBack && rd != rn)
                {
                    // Post-index source handlers update the live base after the read.
                    // Pre-index handlers publish the address captured before the read.
                    Register(rn, pre ? adjusted :
                        up ? Add(Register(rn), offset) : Sub(Register(rn), offset));
                }
                Charge(4);
                if (!bytes && rd == 15)
                {
                    Charge(2);
                    FinishDataPc(false);
                }
            }
            else
            {
                WriteData(bytes ? Arm7DiCompilationConstants.Helper.Write8 : Arm7DiCompilationConstants.Helper.Write32, address, Register(rd));
                if (writeBack)
                    Register(rn, adjusted);
                Charge(3);
            }
            Complete();
            return true;
        }

        private bool TryEmitSwap()
        {
            if ((_opcode & 0x0FB00FF0u) != 0x01000090u)
                return false;

            bool bytes = (_opcode & 0x00400000u) != 0;
            int rn = (int)((_opcode >> 16) & 15);
            int rd = (int)((_opcode >> 12) & 15);
            int rm = (int)(_opcode & 15);
            Dynarec.Value address = Register(rn);
            Dynarec.Value value = ReadData(bytes ? Arm7DiCompilationConstants.Helper.Read8 : Arm7DiCompilationConstants.Helper.Read32, address);
            // Preserve a bus callback's possible modification of Rm between read and write.
            WriteData(bytes ? Arm7DiCompilationConstants.Helper.Write8 : Arm7DiCompilationConstants.Helper.Write32, address, Register(rm));
            Register(rd, value);
            Complete();
            return true;
        }

        private bool TryEmitSignedTransfer()
        {
            // Only the signed-byte and signed-halfword forms present in this core.
            uint form = _opcode & 0x0E1000D0u;
            if (form != 0x001000D0u)
                return false;

            bool half = (_opcode & 0x20u) != 0;
            bool pre = (_opcode & 0x01000000u) != 0;
            bool up = (_opcode & 0x00800000u) != 0;
            bool immediate = (_opcode & 0x00400000u) != 0;
            bool writeBack = !pre || (_opcode & 0x00200000u) != 0;
            int rn = (int)((_opcode >> 16) & 15);
            int rd = (int)((_opcode >> 12) & 15);
            Dynarec.Value offset = immediate
                ? U((_opcode & 15) | ((_opcode >> 4) & 0xF0))
                : Register((int)(_opcode & 15));
            Dynarec.Value original = Register(rn);
            Dynarec.Value adjusted = up ? Add(original, offset) : Sub(original, offset);
            Dynarec.Value address = pre ? adjusted : original;
            Charge(4);
            Dynarec.Value raw = ReadData(half ? Arm7DiCompilationConstants.Helper.ReadSigned16 : Arm7DiCompilationConstants.Helper.Read8, address);
            Dynarec.Value value = half ? raw :
                ShiftArithmetic(ShiftLeft(raw, U(24)), U(24));
            Register(rd, value);
            if (writeBack && rd != rn)
                Register(rn, adjusted);
            Complete();
            return true;
        }

        private int UserTransferRegister(int register)
        {
            int mode = (int)_key.Variant;
            if (register is >= 8 and <= 12 && mode == 0x11)
                return (int)Arm7Register.R8_FIQ + register - 8;
            if (register is 13 or 14 && mode is not (0x10 or 0x1F))
                return (int)Arm7Register.R13_USR + register - 13;
            return register;
        }

        private bool TryEmitMultipleTransfer()
        {
            if ((_opcode & 0x0E000000u) != 0x08000000u)
                return false;

            bool pre = (_opcode & 0x01000000u) != 0;
            bool up = (_opcode & 0x00800000u) != 0;
            bool user = (_opcode & 0x00400000u) != 0;
            bool writeBack = (_opcode & 0x00200000u) != 0;
            bool load = (_opcode & 0x00100000u) != 0;
            uint list = _opcode & 0xFFFF;
            bool pc = (list & 0x8000) != 0;
            int rn = (int)((_opcode >> 16) & 15);
            uint size = (uint)System.Numerics.BitOperations.PopCount(list) * 4;
            Dynarec.Value original = Register(rn);
            Dynarec.Value updated = up ? Add(original, U(size)) : Sub(original, U(size));
            Dynarec.Value first = up
                ? pre ? Add(original, U(4)) : original
                : pre ? updated : Add(updated, U(4));
            Dynarec.Value address = And(first, 0xFFFFFFFC);
            bool firstRegister = true;
            Charge(2);

            for (int register = 0; register < 16; register++)
            {
                if ((list & (1u << register)) == 0)
                    continue;
                int storage = user && (!load || !pc) && register != 15
                    ? UserTransferRegister(register) : register;
                if (load)
                {
                    Register(storage, ReadData(Arm7DiCompilationConstants.Helper.Read32, address));
                    Charge(register == 15 ? 3u : 2u);
                }
                else
                {
                    Dynarec.Value value = register == 15
                        ? Add(Register(15), U(4)) : Register(storage);
                    WriteData(Arm7DiCompilationConstants.Helper.Write32, address, value);
                    if (writeBack && (firstRegister || register == 15))
                        Register(rn, updated);
                    Charge(2);
                }
                address = Add(address, U(4));
                firstRegister = false;
            }

            if (load)
            {
                // The old handlers suppress writeback whenever Rn occurs in the list,
                // including the user-bank forms; preserve that rule.
                if (writeBack && (list & (1u << rn)) == 0)
                    Register(rn, updated);
                if (pc)
                {
                    if (user)
                    {
                        Call(Arm7DiCompilationConstants.Helper.RestoreCpsr);
                        Register(15, And(Register(15), 0xFFFFFFFC));
                    }
                    Register(Arm7Register.R15_ARM_NEXT, Register(15));
                    Register(15, Add(Register(15), U(4)));
                }
            }
            Complete();
            return true;
        }
    }
}
