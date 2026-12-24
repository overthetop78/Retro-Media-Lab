namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const int NativeContextSize = ContextLayout.Chip.Size;
    private const int DetuneContextStride = sizeof(ushort);
    public const int ContextSize = NativeContextSize + ChannelCount * OperatorsPerChannel * DetuneContextStride;

    private static class ContextLayout
    {
        public static class Operator
        {
            public const int Size = 80;
            public const int KeyScaleRate = 8;
            public const int AttackRate = 12;
            public const int DecayRate = 16;
            public const int SustainRate = 20;
            public const int ReleaseRate = 24;
            public const int EffectiveKeyScaleRate = 28;
            public const int Multiplier = 32;
            public const int Phase = 36;
            public const int PhaseIncrement = 40;
            public const int EnvelopePhase = 44;
            public const int TotalLevel = 48;
            public const int EnvelopeVolume = 52;
            public const int SustainLevel = 56;
            public const int OutputVolume = 60;
            public const int AttackShift = 64;
            public const int AttackSelect = 65;
            public const int DecayShift = 66;
            public const int DecaySelect = 67;
            public const int SustainShift = 68;
            public const int SustainSelect = 69;
            public const int ReleaseShift = 70;
            public const int ReleaseSelect = 71;
            public const int SsgMode = 72;
            public const int SsgInversion = 73;
            public const int Key = 74;
            public const int AmplitudeMask = 76;
        }

        public static class Channel
        {
            public const int Size = 400;
            public const int Operators = 0;
            public const int Algorithm = 320;
            public const int FeedbackShift = 321;
            public const int FeedbackHistory = 324;
            public const int DelayedModulation = 376;
            public const int PhaseModulationSensitivity = 380;
            public const int AmplitudeModulationShift = 384;
            public const int Frequency = 388;
            public const int KeyCode = 392;
            public const int PackedFrequency = 396;
        }

        public static class Control
        {
            public const int Size = 1060;
            public const int Address = 0;
            public const int Status = 2;
            public const int Mode = 4;
            public const int FrequencyHigh = 8;
            public const int TimerA = 12;
            public const int TimerAPeriod = 16;
            public const int TimerACounter = 20;
            public const int TimerB = 24;
            public const int TimerBPeriod = 28;
            public const int TimerBCounter = 32;
            public const int Detune = 36;
            public const int CanonicalDetuneEntryCount = 256;
        }

        public static class SpecialChannel
        {
            public const int Size = 32;
            public const int Frequencies = 0;
            public const int FrequencyHigh = 12;
            public const int KeyCodes = 13;
            public const int PackedFrequencies = 16;
            public const int CsmKey = 28;
        }

        public static class Opn
        {
            public const int Size = 1168;
            public const int Control = 0;
            public const int SpecialChannel = 1060;
            public const int Pan = 1092;
            public const int EnvelopeCounter = 1140;
            public const int EnvelopeTimer = 1144;
            public const int LfoCounter = 1148;
            public const int LfoTimer = 1152;
            public const int LfoPeriod = 1156;
            public const int LfoAmplitude = 1160;
            public const int LfoPhase = 1164;
        }

        public static class Chip
        {
            public const int Size = 3576;
            public const int Channels = 0;
            public const int DacEnabled = 2400;
            public const int DacOutput = 2404;
            public const int Opn = 2408;
        }

    }
}
