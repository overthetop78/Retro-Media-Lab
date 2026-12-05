using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
#if !AICA_DSP_DYNAREC_NONE
    private enum DspBackend { Interpreter, X86, X64 }

    private static DspBackend SelectBackend(Architecture architecture) => architecture switch
    {
        Architecture.X86 => DspBackend.X86,
        Architecture.X64 => DspBackend.X64,
        _ => DspBackend.Interpreter
    };

    private static readonly DspBackend NativeBackend = SelectBackend(RuntimeInformation.ProcessArchitecture);

    internal static bool UseDynarec { get; set; } = true;

    internal static nuint PackEntry => RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? (nuint)(delegate* unmanaged[Fastcall]<int, ushort>)&PackX86
        : (nuint)(delegate* unmanaged<int, ushort>)&PackNative;

    internal static nuint UnpackEntry => RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? (nuint)(delegate* unmanaged[Fastcall]<ushort, int>)&UnpackX86
        : (nuint)(delegate* unmanaged<ushort, int>)&UnpackNative;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort PackX86(int value) => Pack(value);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static int UnpackX86(ushort value) => Unpack(value);

    [UnmanagedCallersOnly]
    private static ushort PackNative(int value) => Pack(value);

    [UnmanagedCallersOnly]
    private static int UnpackNative(ushort value) => Unpack(value);

    private static void RecInit()
    {
        if (NativeBackend == DspBackend.X86)
            InitializeX86();
        else if (NativeBackend == DspBackend.X64)
            InitializeX64();
    }

    private static void RecTerm()
    {
        if (NativeBackend == DspBackend.X86)
            TerminateX86();
        else if (NativeBackend == DspBackend.X64)
            TerminateX64();
    }

    private static void Recompile()
    {
        if (NativeBackend == DspBackend.X86)
            RecompileX86();
        else if (NativeBackend == DspBackend.X64)
            RecompileX64();
    }

    private static void RunDynarecStep()
    {
        if (NativeBackend == DspBackend.X86)
            RunStepX86();
        else if (NativeBackend == DspBackend.X64)
            RunStepX64();
    }
#else
    private static void RecInit()
    {
    }

    private static void RecTerm()
    {
    }
#endif
}
