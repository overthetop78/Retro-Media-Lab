using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private void ApplyPortableStatus(uint value, uint mask, bool saved)
    {
        if (saved && !(ArmMode > UserMode && ArmMode < SystemMode))
            return;
        if (!saved)
            CPUUpdateCPSR();
        int target = (int)(saved ? Arm7Register.RN_SPSR : Arm7Register.RN_CPSR);
        uint next = Reg[target].I;
        uint permitted = saved || ArmMode > UserMode ? mask & 15u : mask & 8u;
        for (int octet = 0; octet < sizeof(uint); octet++)
        {
            if ((permitted & (1u << octet)) == 0)
                continue;
            uint bits = 0xFFu << (octet * 8);
            next = (next & ~bits) | (value & bits);
        }
        if (saved)
        {
            Reg[target].I = next;
            return;
        }
        next |= (uint)UserMode;
        CPUSwitchMode((int)(next & 0x1F), false);
        Reg[target].I = next;
        CPUUpdateFlags();
    }
}
