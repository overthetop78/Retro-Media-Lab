namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private static readonly byte[] CpuBitsSet = new byte[256];
    private static readonly ushort[] ConditionMasks =
    [
        0xF0F0, 0x0F0F, 0xCCCC, 0x3333, 0xFF00, 0x00FF, 0xAAAA, 0x5555,
        0x0C0C, 0xF3F3, 0xAA55, 0x55AA, 0x0A05, 0xF5FA, 0xFFFF, 0x0000
    ];

    static Arm7Di()
    {
        for (int i = 0; i < CpuBitsSet.Length; i++)
        {
            int count = 0;
            for (int j = 0; j < 8; j++)
                if ((i & (1 << j)) != 0)
                    count++;

            CpuBitsSet[i] = (byte)count;
        }
    }
}
