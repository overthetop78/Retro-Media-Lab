namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

internal sealed partial class SoundUnit
{
    private int PsgContextSize => _discretePsg is not null
        ? RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services.Sn764xx.ContextSize : _psgVdp!.SoundContextSize;

    private void SetPsgChannelVolumes(ReadOnlySpan<int> volumes)
    {
        if (_discretePsg is { } discrete) volumes.CopyTo(discrete.ChannelVolumes);
        else _psgVdp!.SetSoundChannelVolumes(volumes);
    }

    private void ResetPsg()
    {
        if (_discretePsg is { } discrete) discrete.Reset();
        else _psgVdp!.ResetSound();
    }

    public void WritePsg(uint cycles, uint value)
    {
        if (_discretePsg is { } discrete) discrete.Write(cycles, value);
        else _psgVdp!.WriteSound(cycles, value);
    }

    public void ConfigurePsg(uint cycles, uint preamp, uint pan)
    {
        if (_discretePsg is { } discrete) discrete.Configure(cycles, preamp, pan);
        else _psgVdp!.ConfigureSound(cycles, preamp, pan);
    }

    private void EndPsgFrame(uint cycles)
    {
        if (_discretePsg is { } discrete) discrete.EndFrame(cycles);
        else _psgVdp!.EndSoundFrame(cycles);
    }

    private int SavePsgContext(Span<byte> state) => _discretePsg is { } discrete
        ? discrete.SaveContext(state) : _psgVdp!.SaveSoundContext(state);
    private bool CanLoadPsgContext(ReadOnlySpan<byte> state) => _discretePsg is { } discrete
        ? discrete.CanLoadContext(state) : _psgVdp!.CanLoadSoundContext(state);
    private int LoadPsgContext(ReadOnlySpan<byte> state) => _discretePsg is { } discrete
        ? discrete.LoadContext(state) : _psgVdp!.LoadSoundContext(state);
}
