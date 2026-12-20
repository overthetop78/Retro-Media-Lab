using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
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

            JitApi.Value offset = registerOffset
                ? ShiftImmediate(Register((int)(_opcode & 15)),
                    (int)((_opcode >> 5) & 3),
                    (int)((_opcode >> 7) & 31), CarryIn).Value
                : U(_opcode & 0xFFF);
            JitApi.Value original = Register(rn);
            JitApi.Value adjusted = up ? Add(original, offset) : Sub(original, offset);
            JitApi.Value address = pre ? adjusted : original;

            if (load)
            {
                JitApi.Value value = CallValue(bytes ? Arm7JitConstants.Helper.Read8 : Arm7JitConstants.Helper.Read32, address);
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
                Call(bytes ? Arm7JitConstants.Helper.Write8 : Arm7JitConstants.Helper.Write32, address, Register(rd));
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
            JitApi.Value address = Register(rn);
            JitApi.Value value = CallValue(bytes ? Arm7JitConstants.Helper.Read8 : Arm7JitConstants.Helper.Read32, address);
            // Preserve a bus callback's possible modification of Rm between read and write.
            Call(bytes ? Arm7JitConstants.Helper.Write8 : Arm7JitConstants.Helper.Write32, address, Register(rm));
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
            JitApi.Value offset = immediate
                ? U((_opcode & 15) | ((_opcode >> 4) & 0xF0))
                : Register((int)(_opcode & 15));
            JitApi.Value original = Register(rn);
            JitApi.Value adjusted = up ? Add(original, offset) : Sub(original, offset);
            JitApi.Value address = pre ? adjusted : original;
            Charge(4);
            JitApi.Value raw = CallValue(half ? Arm7JitConstants.Helper.ReadSigned16 : Arm7JitConstants.Helper.Read8, address);
            JitApi.Value value = half ? raw :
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
            JitApi.Value original = Register(rn);
            JitApi.Value updated = up ? Add(original, U(size)) : Sub(original, U(size));
            JitApi.Value first = up
                ? pre ? Add(original, U(4)) : original
                : pre ? updated : Add(updated, U(4));
            JitApi.Value address = And(first, 0xFFFFFFFC);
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
                    Register(storage, CallValue(Arm7JitConstants.Helper.Read32, address));
                    Charge(register == 15 ? 3u : 2u);
                }
                else
                {
                    JitApi.Value value = register == 15
                        ? Add(Register(15), U(4)) : Register(storage);
                    Call(Arm7JitConstants.Helper.Write32, address, value);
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
                        Call(Arm7JitConstants.Helper.RestoreCpsr);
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
