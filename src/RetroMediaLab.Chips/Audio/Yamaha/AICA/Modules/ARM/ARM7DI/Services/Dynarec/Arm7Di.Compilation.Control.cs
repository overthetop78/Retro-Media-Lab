using System.Numerics;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitStatus()
        {
            uint hash = ((_opcode >> 16) & 0xFF0) | ((_opcode >> 4) & 15);
            if (hash is 0x100 or 0x140)
            {
                bool saved = hash == 0x140;
                if (!saved) Call(Arm7DiCompilationConstants.Helper.UpdateCpsr);
                Register((int)((_opcode >> 12) & 15), Register(saved ? Arm7Register.RN_SPSR : Arm7Register.RN_CPSR));
                Complete();
                return true;
            }
            bool immediate = hash is >= 0x320 and <= 0x32F or >= 0x360 and <= 0x36F;
            bool register = hash is 0x120 or 0x160;
            if (!immediate && !register)
                return false;
            bool spsr = (_opcode & 0x00400000u) != 0;
            Dynarec.Value value = immediate
                ? U(BitOperations.RotateRight(_opcode & 255, (int)((_opcode >> 8) & 15) * 2))
                : Register((int)(_opcode & 15));
            Call(spsr ? Arm7DiCompilationConstants.Helper.MsrSpsr : Arm7DiCompilationConstants.Helper.MsrCpsr,
                value, U((_opcode >> 16) & 15));
            Complete();
            return true;
        }

        private bool TryEmitControl()
        {
            if ((_opcode & 0x0E000000u) == 0x0A000000u)
            {
                uint displacement = unchecked((uint)(((int)(_opcode << 8) >> 8) << 2));
                Charge(3);
                if ((_opcode & 0x01000000u) != 0)
                    Register(14, Sub(Register(15), U(4)));
                Register(15, Add(Register(15), U(displacement)));
                Register(Arm7Register.R15_ARM_NEXT, Register(15));
                Register(15, Add(Register(15), U(4)));
                Complete();
                return true;
            }
            if ((_opcode & 0x0F000000u) == 0x0F000000u)
            {
                Charge(3);
                Call(Arm7DiCompilationConstants.Helper.SoftwareInterrupt, U(_opcode & 0x00FFFFFFu));
                Complete();
                return true;
            }
            return false;
        }
    }
}
