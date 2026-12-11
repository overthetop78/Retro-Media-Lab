using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeReadEntries32 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, uint>)&Read32Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler0,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler1,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler2,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler3,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler4,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler5,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler6,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler7,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler8,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler9,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler10,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler11,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler12,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler13,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler14,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler15,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler16,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler17,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler18,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler19,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler20,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler21,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler22,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler23,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler24,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler25,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler26,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler27,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler28,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler29,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler30,
            (nuint)(delegate* unmanaged<uint, uint>)&Read32Handler31
        };

    [UnmanagedCallersOnly]
    private static uint Read32Handler0(uint address) => ReadHandlers32[0]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler0X86(uint address) => ReadHandlers32[0]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler1(uint address) => ReadHandlers32[1]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler1X86(uint address) => ReadHandlers32[1]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler2(uint address) => ReadHandlers32[2]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler2X86(uint address) => ReadHandlers32[2]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler3(uint address) => ReadHandlers32[3]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler3X86(uint address) => ReadHandlers32[3]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler4(uint address) => ReadHandlers32[4]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler4X86(uint address) => ReadHandlers32[4]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler5(uint address) => ReadHandlers32[5]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler5X86(uint address) => ReadHandlers32[5]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler6(uint address) => ReadHandlers32[6]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler6X86(uint address) => ReadHandlers32[6]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler7(uint address) => ReadHandlers32[7]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler7X86(uint address) => ReadHandlers32[7]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler8(uint address) => ReadHandlers32[8]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler8X86(uint address) => ReadHandlers32[8]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler9(uint address) => ReadHandlers32[9]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler9X86(uint address) => ReadHandlers32[9]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler10(uint address) => ReadHandlers32[10]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler10X86(uint address) => ReadHandlers32[10]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler11(uint address) => ReadHandlers32[11]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler11X86(uint address) => ReadHandlers32[11]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler12(uint address) => ReadHandlers32[12]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler12X86(uint address) => ReadHandlers32[12]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler13(uint address) => ReadHandlers32[13]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler13X86(uint address) => ReadHandlers32[13]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler14(uint address) => ReadHandlers32[14]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler14X86(uint address) => ReadHandlers32[14]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler15(uint address) => ReadHandlers32[15]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler15X86(uint address) => ReadHandlers32[15]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler16(uint address) => ReadHandlers32[16]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler16X86(uint address) => ReadHandlers32[16]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler17(uint address) => ReadHandlers32[17]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler17X86(uint address) => ReadHandlers32[17]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler18(uint address) => ReadHandlers32[18]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler18X86(uint address) => ReadHandlers32[18]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler19(uint address) => ReadHandlers32[19]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler19X86(uint address) => ReadHandlers32[19]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler20(uint address) => ReadHandlers32[20]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler20X86(uint address) => ReadHandlers32[20]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler21(uint address) => ReadHandlers32[21]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler21X86(uint address) => ReadHandlers32[21]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler22(uint address) => ReadHandlers32[22]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler22X86(uint address) => ReadHandlers32[22]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler23(uint address) => ReadHandlers32[23]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler23X86(uint address) => ReadHandlers32[23]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler24(uint address) => ReadHandlers32[24]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler24X86(uint address) => ReadHandlers32[24]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler25(uint address) => ReadHandlers32[25]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler25X86(uint address) => ReadHandlers32[25]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler26(uint address) => ReadHandlers32[26]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler26X86(uint address) => ReadHandlers32[26]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler27(uint address) => ReadHandlers32[27]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler27X86(uint address) => ReadHandlers32[27]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler28(uint address) => ReadHandlers32[28]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler28X86(uint address) => ReadHandlers32[28]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler29(uint address) => ReadHandlers32[29]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler29X86(uint address) => ReadHandlers32[29]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler30(uint address) => ReadHandlers32[30]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler30X86(uint address) => ReadHandlers32[30]!(address);

    [UnmanagedCallersOnly]
    private static uint Read32Handler31(uint address) => ReadHandlers32[31]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static uint Read32Handler31X86(uint address) => ReadHandlers32[31]!(address);

}
