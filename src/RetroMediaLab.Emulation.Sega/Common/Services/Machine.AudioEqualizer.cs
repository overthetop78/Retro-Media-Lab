namespace RetroMediaLab.Emulation.Sega.Common.Services;

internal sealed partial class Machine
{
    /// <summary>Transmet uniquement les réglages génériques annoncés par l'adaptateur sélectionné.</summary>
    private void ConfigureAudioEqualizer() =>
        _audio.SetEqualizer(_runtimePolicy?.GetAudioEqualizerSettings(Configuration, _currentOptions));
}
