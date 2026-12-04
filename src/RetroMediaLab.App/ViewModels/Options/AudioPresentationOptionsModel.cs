using System.ComponentModel;
using System.Runtime.CompilerServices;
using RetroMediaLab.AudioPresentation;

namespace RetroMediaLab.App.ViewModels.Options;

internal sealed class AudioPresentationOptionsModel(AudioPresentationProfile profile, Action<AudioPresentationProfile> changed) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool Enabled { get => profile.EqualizerEnabled; set { if (value == Enabled) return; profile = profile with { EqualizerEnabled = value }; Notify(); } }
    public int LowGain { get => profile.LowGain; set { value = Math.Clamp(value, 0, 100); if (value == LowGain) return; profile = profile with { LowGain = value }; Notify(); } }
    public int MidGain { get => profile.MidGain; set { value = Math.Clamp(value, 0, 100); if (value == MidGain) return; profile = profile with { MidGain = value }; Notify(); } }
    public int HighGain { get => profile.HighGain; set { value = Math.Clamp(value, 0, 100); if (value == HighGain) return; profile = profile with { HighGain = value }; Notify(); } }
    private void Notify([CallerMemberName] string? property = null)
    {
        PropertyChanged?.Invoke(this, new(property));
        changed(profile);
    }
}
