namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const int FilterCoefficientBits = 30;
    private const int FilterMantissaBits = 9;
    private const uint FilterMantissaMask = (1u << FilterMantissaBits) - 1;
    private const uint FilterMantissaImplicitBit = 1u << FilterMantissaBits;
    private const int FilterExponentMaximum = 15;
    private const uint FilterMantissaScaleDivisor = 8;
    private const int FilterSquaredCoefficientShift = 47;
    private const int FilterFrequencyInputBits = 25;
    private const int FilterResonanceScale = 4096;
    private const long FilterFeedback1Unity = 128L * 1024 * (1 << (FilterCoefficientBits - 16));
    private const long FilterFeedback2Unity = 64L * 1024 * (1 << (FilterCoefficientBits - 16));
    private const int FilterSampleMinimum = -(1 << 19);
    private const int FilterSampleMaximum = (1 << 19) - 1;
}
