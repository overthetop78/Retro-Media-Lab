using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Enums;
using RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

namespace RetroMediaLab.Chips.Video.Sega.VDP;

public sealed partial class Vdp
{
    private Psg? _sound;
    private Psg Sound => _sound ?? throw new InvalidOperationException(VdpSoundConstants.NotInitialized);

    public void InitializeSound(BandLimitedBuffer output, int clockMultiplier, bool highQuality) =>
        _sound = new Psg(output, PsgType.Integrated, clockMultiplier) { HighQuality = highQuality };

    public int SoundContextSize => Psg.ContextSize;
    public void SetSoundChannelVolumes(ReadOnlySpan<int> volumes) => volumes.CopyTo(Sound.ChannelVolumes);
    public void ResetSound() => Sound.Reset();
    public void ConfigureSound(uint cycles, uint preamp, uint pan) => Sound.Configure(cycles, preamp, pan);
    public void WriteSound(uint cycles, uint value) => Sound.Write(cycles, value);
    public void EndSoundFrame(uint cycles) => Sound.EndFrame(cycles);
    public int SaveSoundContext(Span<byte> state) => Sound.SaveContext(state);
    public bool CanLoadSoundContext(ReadOnlySpan<byte> state) => Sound.CanLoadContext(state);
    public int LoadSoundContext(ReadOnlySpan<byte> state) => Sound.LoadContext(state);
}
