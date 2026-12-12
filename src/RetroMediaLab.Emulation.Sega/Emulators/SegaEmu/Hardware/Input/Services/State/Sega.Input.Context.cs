namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public const int ContextSize = SegaInputConstants.ContextByteCount;
    private const byte ContextVersion = SegaInputConstants.ContextVersion;
    public static bool CanLoadContext(ReadOnlySpan<byte> state) => state.Length >= ContextSize && state[0] == ContextVersion;
}