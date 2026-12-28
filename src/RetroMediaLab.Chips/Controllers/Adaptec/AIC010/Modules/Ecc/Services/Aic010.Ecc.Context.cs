using System.IO;
using System.Text.Json;
using Aic010EccConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants.Aic010EccConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services;

internal sealed partial class Aic010Ecc
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic010EccConstants.StateVersion,
        Taps = _taps,
        Syndrome = _syndrome,
        Control = _control,
        ShiftPending = _shiftPending,
        Polynomial = _polynomial,
        VisibleMask = _visibleMask,
        FeedbackPolynomial = _feedbackPolynomial,
        DataClockEnabled = _dataClockEnabled,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic010EccConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _byteTable = null;
        _tablePolynomial = 0;
        _taps = s.Taps;
        _syndrome = s.Syndrome;
        _control = s.Control;
        _shiftPending = s.ShiftPending;
        _polynomial = s.Polynomial;
        _visibleMask = s.VisibleMask;
        _feedbackPolynomial = s.FeedbackPolynomial;
        _dataClockEnabled = s.DataClockEnabled;
    }
}
