using System.IO;
using System.Text.Json;
using Aic010Sequencer = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services.Aic010Sequencer;
using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using Aic010Clocks = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services.Aic010Clocks;
using Aic010ContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010ContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic010ContextConstants.StateVersion,
        gpioControl = gpioControl,
        gpioOutput = gpioOutput,
        gpioInputs = gpioInputs,
        branchInput = branchInput,
        externalDecode = externalDecode,
        Ecc = Ecc.SaveContext(),
        Sequencer = Sequencer.SaveContext(),
        WriteAddressMarkControl = WriteAddressMarkControl,
        DetectAddressMarkControl = DetectAddressMarkControl,
        Clocks = Clocks.SaveContext(),
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic010ContextConstants.StateVersion ||
            s.Ecc is null || !Ecc.CanLoadContext(s.Ecc) ||
            s.Sequencer is null || !Sequencer.CanLoadContext(s.Sequencer) ||
            s.Clocks is null || !Clocks.CanLoadContext(s.Clocks)) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        gpioControl = s.gpioControl;
        gpioOutput = s.gpioOutput;
        gpioInputs = s.gpioInputs;
        branchInput = s.branchInput;
        externalDecode = s.externalDecode;
        Ecc.LoadContext(s.Ecc);
        Sequencer.LoadContext(s.Sequencer);
        WriteAddressMarkControl = s.WriteAddressMarkControl;
        DetectAddressMarkControl = s.DetectAddressMarkControl;
        Clocks.LoadContext(s.Clocks);
    }
}
