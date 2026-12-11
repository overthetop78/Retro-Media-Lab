using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeReadEntries16 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort>)&Read16Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler0,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler1,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler2,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler3,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler4,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler5,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler6,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler7,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler8,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler9,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler10,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler11,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler12,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler13,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler14,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler15,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler16,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler17,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler18,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler19,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler20,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler21,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler22,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler23,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler24,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler25,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler26,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler27,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler28,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler29,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler30,
            (nuint)(delegate* unmanaged<uint, ushort>)&Read16Handler31
        };

    [UnmanagedCallersOnly]
    private static ushort Read16Handler0(uint address) => ReadHandlers16[0]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler0X86(uint address) => ReadHandlers16[0]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler1(uint address) => ReadHandlers16[1]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler1X86(uint address) => ReadHandlers16[1]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler2(uint address) => ReadHandlers16[2]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler2X86(uint address) => ReadHandlers16[2]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler3(uint address) => ReadHandlers16[3]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler3X86(uint address) => ReadHandlers16[3]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler4(uint address) => ReadHandlers16[4]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler4X86(uint address) => ReadHandlers16[4]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler5(uint address) => ReadHandlers16[5]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler5X86(uint address) => ReadHandlers16[5]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler6(uint address) => ReadHandlers16[6]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler6X86(uint address) => ReadHandlers16[6]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler7(uint address) => ReadHandlers16[7]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler7X86(uint address) => ReadHandlers16[7]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler8(uint address) => ReadHandlers16[8]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler8X86(uint address) => ReadHandlers16[8]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler9(uint address) => ReadHandlers16[9]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler9X86(uint address) => ReadHandlers16[9]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler10(uint address) => ReadHandlers16[10]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler10X86(uint address) => ReadHandlers16[10]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler11(uint address) => ReadHandlers16[11]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler11X86(uint address) => ReadHandlers16[11]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler12(uint address) => ReadHandlers16[12]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler12X86(uint address) => ReadHandlers16[12]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler13(uint address) => ReadHandlers16[13]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler13X86(uint address) => ReadHandlers16[13]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler14(uint address) => ReadHandlers16[14]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler14X86(uint address) => ReadHandlers16[14]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler15(uint address) => ReadHandlers16[15]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler15X86(uint address) => ReadHandlers16[15]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler16(uint address) => ReadHandlers16[16]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler16X86(uint address) => ReadHandlers16[16]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler17(uint address) => ReadHandlers16[17]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler17X86(uint address) => ReadHandlers16[17]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler18(uint address) => ReadHandlers16[18]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler18X86(uint address) => ReadHandlers16[18]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler19(uint address) => ReadHandlers16[19]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler19X86(uint address) => ReadHandlers16[19]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler20(uint address) => ReadHandlers16[20]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler20X86(uint address) => ReadHandlers16[20]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler21(uint address) => ReadHandlers16[21]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler21X86(uint address) => ReadHandlers16[21]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler22(uint address) => ReadHandlers16[22]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler22X86(uint address) => ReadHandlers16[22]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler23(uint address) => ReadHandlers16[23]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler23X86(uint address) => ReadHandlers16[23]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler24(uint address) => ReadHandlers16[24]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler24X86(uint address) => ReadHandlers16[24]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler25(uint address) => ReadHandlers16[25]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler25X86(uint address) => ReadHandlers16[25]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler26(uint address) => ReadHandlers16[26]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler26X86(uint address) => ReadHandlers16[26]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler27(uint address) => ReadHandlers16[27]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler27X86(uint address) => ReadHandlers16[27]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler28(uint address) => ReadHandlers16[28]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler28X86(uint address) => ReadHandlers16[28]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler29(uint address) => ReadHandlers16[29]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler29X86(uint address) => ReadHandlers16[29]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler30(uint address) => ReadHandlers16[30]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler30X86(uint address) => ReadHandlers16[30]!(address);

    [UnmanagedCallersOnly]
    private static ushort Read16Handler31(uint address) => ReadHandlers16[31]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static ushort Read16Handler31X86(uint address) => ReadHandlers16[31]!(address);

}
