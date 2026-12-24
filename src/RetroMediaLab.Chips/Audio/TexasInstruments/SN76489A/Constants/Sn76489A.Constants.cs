namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    private const int StateFormatVersion = 3;
    private const int MaximumReadyAssertNanoseconds = 150;
    private const int ToneChannels = 3;
    private const int ChannelCount = 4;
    private const int NoiseChannel = 3;
    private const int LatchFlag = 0x80;
    private const int RegisterShift = 4;
    private const int RegisterMask = 7;
    private const int AttenuationRegisterFlag = 1;
    private const int ChannelShift = 1;
    private const int LowDataMask = 0x0f;
    private const int HighDataMask = 0x3f;
    private const int HighPeriodMask = 0x3f0;
    private const int PeriodDataShift = 4;
    private const int NoiseControlMask = 7;
    private const int NoiseRateMask = 3;
    private const int NoiseToneRate = 3;
    private const int WhiteNoiseFlag = 4;
    private const int NoiseFeedbackTap = 4;
    private const int WhiteNoiseFeedbackTap = 8;
    private const int NoiseOutputBit = 1;
    private const int FixedNoisePeriodShift = 5;
    private const int ToneNoisePeriodMultiplier = 2;
    private const int SilentAttenuation = 15;
    private const int AttenuationSteps = 16;
    private const double DecibelAmplitudeDivisor = 10;

    /// <summary>Un compteur de ton avance toutes les seize périodes de l'horloge d'entrée.</summary>
    private const int ClockDivider = 16;
    private const int ClockEdgesPerPeriod = 2;
    /// <summary>Durée nominale du transfert en périodes d'entrée, indépendamment de l'audio.</summary>
    private const int TransferClocks = 32;
    /// <summary>Sur la variante TI, un registre de période nul représente 1024, et non un ton arrêté.</summary>
    private const int ZeroPeriod = 1024;
    /// <summary>Graine déterministe du modèle : représentation de quinze étages et deux étages de sortie.</summary>
    private const int NoiseSeed = 0x10000;
    private const int MaximumTonePeriod = HighPeriodMask | LowDataMask;
    private const int MaximumGeneratorPeriod = ToneNoisePeriodMultiplier * ZeroPeriod;
    private const int NoiseShiftMask = (NoiseSeed << 1) - 1;
}
