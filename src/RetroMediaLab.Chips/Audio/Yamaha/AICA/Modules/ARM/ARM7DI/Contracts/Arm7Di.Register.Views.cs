using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

[StructLayout(LayoutKind.Explicit)]
internal struct Arm7RegisterPair
{
    [FieldOffset(0)] internal Arm7RegisterBytes B;
    [FieldOffset(0)] internal Arm7RegisterFlags FLG;
    [FieldOffset(0)] internal Arm7ProgramStatus PSR;
    [FieldOffset(0)] internal uint I;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Arm7RegisterBytes
{
    internal byte B0;
    internal byte B1;
    internal byte B2;
    internal byte B3;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Arm7RegisterFlags
{
    private uint _value;

    internal bool V
    {
        readonly get => (_value & 0x10000000) != 0;
        set => _value = (_value & 0xEFFFFFFF) | (value ? 0x10000000u : 0);
    }

    internal bool C
    {
        readonly get => (_value & 0x20000000) != 0;
        set => _value = (_value & 0xDFFFFFFF) | (value ? 0x20000000u : 0);
    }

    internal bool Z
    {
        readonly get => (_value & 0x40000000) != 0;
        set => _value = (_value & 0xBFFFFFFF) | (value ? 0x40000000u : 0);
    }

    internal bool N
    {
        readonly get => (_value & 0x80000000) != 0;
        set => _value = (_value & 0x7FFFFFFF) | (value ? 0x80000000u : 0);
    }

    internal uint NZCV
    {
        readonly get => _value >> 28;
        set => _value = (_value & 0x0FFFFFFF) | (value << 28);
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct Arm7ProgramStatus
{
    private uint _value;

    internal uint M
    {
        readonly get => _value & 0x1F;
        set => _value = (_value & 0xFFFFFFE0) | (value & 0x1F);
    }

    internal uint NZCV
    {
        readonly get => _value >> 28;
        set => _value = (_value & 0x0FFFFFFF) | (value << 28);
    }
}
