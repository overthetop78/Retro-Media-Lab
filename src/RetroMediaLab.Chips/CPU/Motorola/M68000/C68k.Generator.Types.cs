#if C68K_GEN
namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68kGenerator
{
    private readonly record struct EffectiveAddressInfo(uint Name, uint Mask, uint Match);

    private readonly record struct OpcodeInfo(
        string Name,
        ushort Base,
        ushort Mask,
        sbyte SizeType,
        sbyte SizeShift,
        sbyte EffectiveAddressModeShift,
        sbyte RegisterShift,
        sbyte SecondEffectiveAddressModeShift,
        sbyte SecondRegisterShift,
        string SupportedEffectiveAddresses,
        string SecondSupportedEffectiveAddresses,
        Action Generate);
}
#endif
