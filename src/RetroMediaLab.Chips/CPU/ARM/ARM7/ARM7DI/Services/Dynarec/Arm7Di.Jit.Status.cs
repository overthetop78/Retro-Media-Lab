using R = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private static void ApplyPortableStatus(uint value, uint mask, bool saved)
    {
        if (saved && !(ArmMode > 0x10 && ArmMode < 0x1F))
            return;
        if (!saved)
            CPUUpdateCPSR();
        int target = (int)(saved ? R.RN_SPSR : R.RN_CPSR);
        uint next = Reg[target].I;
        uint permitted = saved || ArmMode > 0x10 ? mask & 15u : mask & 8u;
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
        next |= 0x10;
        CPUSwitchMode((int)(next & 0x1F), false);
        Reg[target].I = next;
        CPUUpdateFlags();
    }
}
