using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

using PicoPcm = RetroMediaLab.Chips.Audio.Sega.Chip3155641.Sega3155641;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    internal PicoMachine(MachineResources resources) : this(SystemHardware.Pico, resources) { }
    private PicoPcm _pcm = null!;
    public byte PicoPage { get; set; }
    private ReadOnlySpan<byte> StateSignature => "SEGAEMU 00000005"u8;
    private int MachineContextSize => 1 + PicoPcm.ContextSize;
    private void SaveMachineContext(Span<byte> state)
    { state[0] = PicoPage; _pcm.SaveContext(state[1..]); }
    private bool CanLoadMachineContext(ReadOnlySpan<byte> state) =>
        state.Length == MachineContextSize && state[0] <= 7 && PicoPcm.CanLoadContext(state[1..]);
    private void LoadMachineContext(ReadOnlySpan<byte> state)
    { PicoPage = state[0]; _pcm.LoadContext(state[1..]); }
    private void ResetMachineContext() { PicoPage = 0; _pcm.Reset(); }
    private void InitializeMachineBus()
    {
        InitializeMegaDriveMapping();
        _pcm = new(MachineAudioBuffer, _ => RefreshMachineInterrupt());
    }
    private void ConfigureSixteenBitIo() => ConfigurePicoIo(ReadByte, ReadWord, WriteByte, WriteWord);
    private void ConfigureZ80Ports() => UsePowerBasePorts();
    private Action<int> CreateFrameScheduler() => CreateMegaDriveFrameScheduler();
    private bool AcceptsHardware(byte hardware) => hardware == SystemHardware.Pico;
}
