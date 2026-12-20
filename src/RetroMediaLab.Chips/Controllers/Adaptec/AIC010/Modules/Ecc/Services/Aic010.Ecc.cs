using RetroMediaLab.Chips.Common.Checksums;
using Aic010EccConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010EccConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

/// <summary>Registres ECC AIC-010 : horloge du flux et impulsions logicielles distinctes.</summary>
/// <remarks>Les registres de polynôme ne sont pas initialisés par RESET. Le propriétaire
/// les programme comme le firmware. Le mode de longueur 10b ne possède pas de fonction
/// documentée : les méthodes TryClock refusent ce mode sans fabriquer de syndrome.</remarks>
internal sealed partial class Aic010Ecc
{
    private uint _taps;
    private uint _syndrome;
    private byte _control = Aic010EccConstants.Reset;
    private bool _shiftPending;
    private uint _polynomial = 1;
    private uint _visibleMask = Aic010EccConstants.Mask16;
    private uint _feedbackPolynomial = 1U << Aic010EccConstants.LowBit16;
    private bool _dataClockEnabled;

    public bool ShiftPending => _shiftPending;
    public byte Control => _control;
    public bool ResetAsserted => (_control & Aic010EccConstants.Reset) != 0;
    public bool SectorBranchEnabled => (_control & Aic010EccConstants.SectorBranch) != 0;
    public bool IsLengthDocumented => (_control & Aic010EccConstants.LengthMask) != Aic010EccConstants.UndocumentedLength;
    public uint Polynomial => _polynomial;

    public bool CheckPassed => _dataClockEnabled && (_syndrome & _visibleMask) == 0;
    internal bool SerialOutput => (_syndrome & Aic010EccConstants.HighBit) != 0;

    internal void BeginField() => _syndrome = 0;

    private void UpdateControlInputs()
    {
        var length = _control & Aic010EccConstants.LengthMask;
        _visibleMask = length switch
        {
            Aic010EccConstants.Length16 => Aic010EccConstants.Mask16,
            Aic010EccConstants.Length24 => Aic010EccConstants.Mask24,
            Aic010EccConstants.Length32 => Aic010EccConstants.Mask32,
            _ => 0
        };
        _dataClockEnabled = (_control & Aic010EccConstants.Reset) == 0 && length != Aic010EccConstants.UndocumentedLength;
        UpdateFeedbackPolynomial();
    }

    private void UpdateFeedbackPolynomial()
    {
        var lowBit = (_control & Aic010EccConstants.LengthMask) switch
        {
            Aic010EccConstants.Length16 => Aic010EccConstants.LowBit16,
            Aic010EccConstants.Length24 => Aic010EccConstants.LowBit24,
            _ => Aic010EccConstants.LowBit32
        };
        // The register inputs remain stable between writes. The syndrome itself
        // still advances at each individual data/reference clock edge.
        _feedbackPolynomial = (_polynomial & _visibleMask) | (1U << lowBit);
    }

    public void WritePolynomial(int register, byte value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(register, Aic010EccConstants.FirstPolynomialRegister);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(register, Aic010EccConstants.LastPolynomialRegister);
        var shift = (register - Aic010EccConstants.FirstPolynomialRegister) * Aic010EccConstants.BitsPerByte;
        _taps = ((_taps & ~((uint)byte.MaxValue << shift)) | ((uint)value << shift)) & Aic010EccConstants.PolynomialTapMask;
        _polynomial = (_taps << 1) | 1U;
        UpdateFeedbackPolynomial();
    }

    public void WriteControl(byte value)
    {
        var wasReset = ResetAsserted;
        _control = (byte)(value & ~Aic010EccConstants.Shift);
        _shiftPending = (value & Aic010EccConstants.Shift) != 0;
        if ((value & (Aic010EccConstants.Reset | Aic010EccConstants.Clear)) != 0) _syndrome = 0;
        UpdateControlInputs();
        if (wasReset != ResetAsserted) ResetChanged?.Invoke(ResetAsserted);
    }

    public byte ReadMiddleSyndrome()
    {
        var value = _syndrome & _visibleMask;
        return (byte)(((value >> Aic010EccConstants.MiddleByteShift) & ~1U) | ((value & Aic010EccConstants.LowSyndromeMask) != 0 ? 1U : 0U));
    }

    public byte ReadHighSyndrome() => (byte)((_syndrome & _visibleMask) >> Aic010EccConstants.HighByteShift);

    /// <summary>Front RD/REF pour l'impulsion demandée par 71h ; aucune impulsion sans horloge.</summary>
    public bool TryClockReference(bool readGate, bool writeGate)
    {
        if (!_shiftPending) return false;
        _shiftPending = false;
        if (!_dataClockEnabled || readGate || writeGate) return false;
        if ((_control & Aic010EccConstants.Clear) != 0) { _syndrome = 0; return true; }
        if ((_control & Aic010EccConstants.DisableFeedback) != 0)
            _syndrome = (_syndrome << 1) | ((_control & Aic010EccConstants.SerialInput) != 0 ? 1U : 0U);
        else Advance(false);
        return true;
    }

    /// <summary>Un bit NRZ appartenant au champ couvert par l'ECC ; hors champ le propriétaire n'appelle pas cette méthode.</summary>
    public bool TryClockDataBit(bool bit)
    {
        if (!_dataClockEnabled) return false;
        if ((_control & Aic010EccConstants.Clear) != 0) { _syndrome = 0; return true; }
        if ((_control & Aic010EccConstants.DisableFeedback) != 0)
            _syndrome = (_syndrome << 1) | (bit ? 1U : 0U);
        else Advance(bit);
        return true;
    }

    public bool TryClockDataByte(byte value)
    {
        if (!_dataClockEnabled) return false;
        if ((_control & (Aic010EccConstants.LengthMask | Aic010EccConstants.DisableFeedback | Aic010EccConstants.Clear)) == Aic010EccConstants.Length32)
        {
            if (!_byteTableValid || _tablePolynomial != Polynomial) EnsureByteTable();
            _syndrome = Crc32Msb.AdvanceByte(_syndrome, value, _byteTable);
            return true;
        }
        for (var bit = Aic010EccConstants.BitsPerByte - 1; bit >= 0; bit--)
            TryClockDataBit((value & (1 << bit)) != 0);
        return true;
    }

    private void Advance(bool bit)
    {
        var feedback = ((_syndrome & Aic010EccConstants.HighBit) != 0) != bit;
        _syndrome = ((_syndrome << 1) ^ (feedback ? _feedbackPolynomial : 0U)) & _visibleMask;
    }

    public void Reset()
    {
        var wasReset = ResetAsserted;
        _control = Aic010EccConstants.Reset;
        _syndrome = 0;
        _shiftPending = false;
        UpdateControlInputs();
        if (!wasReset) ResetChanged?.Invoke(true);
    }

    /// <summary>Changement du niveau RESET après mise à jour des registres associés.</summary>
    public event Action<bool>? ResetChanged;
}
