using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeWriteEntries32 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint, void>)&Write32Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler0,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler1,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler2,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler3,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler4,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler5,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler6,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler7,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler8,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler9,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler10,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler11,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler12,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler13,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler14,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler15,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler16,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler17,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler18,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler19,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler20,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler21,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler22,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler23,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler24,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler25,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler26,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler27,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler28,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler29,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler30,
            (nuint)(delegate* unmanaged<uint, uint, void>)&Write32Handler31
        };

    [UnmanagedCallersOnly]
    private static void Write32Handler0(uint address, uint data) => WriteHandlers32[0]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler0X86(uint address, uint data) => WriteHandlers32[0]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler1(uint address, uint data) => WriteHandlers32[1]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler1X86(uint address, uint data) => WriteHandlers32[1]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler2(uint address, uint data) => WriteHandlers32[2]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler2X86(uint address, uint data) => WriteHandlers32[2]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler3(uint address, uint data) => WriteHandlers32[3]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler3X86(uint address, uint data) => WriteHandlers32[3]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler4(uint address, uint data) => WriteHandlers32[4]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler4X86(uint address, uint data) => WriteHandlers32[4]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler5(uint address, uint data) => WriteHandlers32[5]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler5X86(uint address, uint data) => WriteHandlers32[5]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler6(uint address, uint data) => WriteHandlers32[6]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler6X86(uint address, uint data) => WriteHandlers32[6]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler7(uint address, uint data) => WriteHandlers32[7]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler7X86(uint address, uint data) => WriteHandlers32[7]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler8(uint address, uint data) => WriteHandlers32[8]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler8X86(uint address, uint data) => WriteHandlers32[8]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler9(uint address, uint data) => WriteHandlers32[9]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler9X86(uint address, uint data) => WriteHandlers32[9]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler10(uint address, uint data) => WriteHandlers32[10]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler10X86(uint address, uint data) => WriteHandlers32[10]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler11(uint address, uint data) => WriteHandlers32[11]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler11X86(uint address, uint data) => WriteHandlers32[11]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler12(uint address, uint data) => WriteHandlers32[12]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler12X86(uint address, uint data) => WriteHandlers32[12]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler13(uint address, uint data) => WriteHandlers32[13]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler13X86(uint address, uint data) => WriteHandlers32[13]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler14(uint address, uint data) => WriteHandlers32[14]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler14X86(uint address, uint data) => WriteHandlers32[14]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler15(uint address, uint data) => WriteHandlers32[15]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler15X86(uint address, uint data) => WriteHandlers32[15]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler16(uint address, uint data) => WriteHandlers32[16]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler16X86(uint address, uint data) => WriteHandlers32[16]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler17(uint address, uint data) => WriteHandlers32[17]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler17X86(uint address, uint data) => WriteHandlers32[17]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler18(uint address, uint data) => WriteHandlers32[18]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler18X86(uint address, uint data) => WriteHandlers32[18]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler19(uint address, uint data) => WriteHandlers32[19]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler19X86(uint address, uint data) => WriteHandlers32[19]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler20(uint address, uint data) => WriteHandlers32[20]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler20X86(uint address, uint data) => WriteHandlers32[20]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler21(uint address, uint data) => WriteHandlers32[21]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler21X86(uint address, uint data) => WriteHandlers32[21]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler22(uint address, uint data) => WriteHandlers32[22]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler22X86(uint address, uint data) => WriteHandlers32[22]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler23(uint address, uint data) => WriteHandlers32[23]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler23X86(uint address, uint data) => WriteHandlers32[23]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler24(uint address, uint data) => WriteHandlers32[24]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler24X86(uint address, uint data) => WriteHandlers32[24]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler25(uint address, uint data) => WriteHandlers32[25]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler25X86(uint address, uint data) => WriteHandlers32[25]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler26(uint address, uint data) => WriteHandlers32[26]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler26X86(uint address, uint data) => WriteHandlers32[26]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler27(uint address, uint data) => WriteHandlers32[27]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler27X86(uint address, uint data) => WriteHandlers32[27]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler28(uint address, uint data) => WriteHandlers32[28]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler28X86(uint address, uint data) => WriteHandlers32[28]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler29(uint address, uint data) => WriteHandlers32[29]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler29X86(uint address, uint data) => WriteHandlers32[29]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler30(uint address, uint data) => WriteHandlers32[30]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler30X86(uint address, uint data) => WriteHandlers32[30]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write32Handler31(uint address, uint data) => WriteHandlers32[31]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write32Handler31X86(uint address, uint data) => WriteHandlers32[31]!(address, data);
}
