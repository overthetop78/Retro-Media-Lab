namespace RetroMediaLab.Emulation.Contracts;

/// <summary>Égalisation de restitution, indépendante du matériel émulé. Gains en pourcentage.</summary>
public sealed record AudioEqualizerSettings(int LowGain = 100, int MidGain = 100, int HighGain = 100,
    int LowFrequency = 200, int HighFrequency = 8000, bool MixStereoToMono = false);
