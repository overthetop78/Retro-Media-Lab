using Aic300RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private byte hostInterfaceControl;
    private bool hostSelectInput;
    private bool hostBusyInput;
    private bool hostAcknowledgeInput;
    private bool hostAcknowledgementSeen;
    private uint hostArbitrationElapsed;
    private byte publishedHostOutputs;
    public event Action? HostOutputsChanged;

    private void PublishHostOutputs()
    {
        var outputs = HostOutputState;
        if (publishedHostOutputs == outputs) return;
        publishedHostOutputs = outputs;
        HostOutputsChanged?.Invoke();
    }

    public bool HostArbitrationPending { get; private set; }
    public bool HostSelectOutput => !ResetAsserted && (hostInterfaceControl & Aic300HostConstants.HostSelectOutput) != 0;
    public bool HostBusyOutput => !ResetAsserted && (hostInterfaceControl & Aic300HostConstants.HostBusyOutput) != 0;
    public bool HostInputEnabled => !ResetAsserted && ((hostInterfaceControl & Aic300HostConstants.HostInputEnable) != 0
        || !PeripheralReading && HostTransferEnabled);
    public bool HostOutputEnabled => (HostOutputState & Aic300HostConstants.HostOutputEnable) != 0;
    public byte HostOutputState => ResetAsserted ? (byte)0 : (byte)((hostInterfaceControl & Aic300HostConstants.HostDrivenOutputs)
        | (PeripheralReading && hostPending && !hostAcknowledgeInput && !hostAcknowledgementSeen ? Aic300HostConstants.HostOutputEnable : 0));

    /// <summary>Niveaux empruntés des broches ; RESET des registres ne les détruit pas.</summary>
    public void SetHostBusInputs(bool select, bool busy, bool acknowledge = false)
    {
        hostSelectInput = select;
        hostBusyInput = busy;
        hostAcknowledgeInput = acknowledge;
        if (acknowledge && hostPending) hostAcknowledgementSeen = true;
        if (select || busy) hostArbitrationElapsed = 0;
        PublishHostOutputs();
    }

    /// <summary>Délai d'arbitrage après libération de SEL-IN et BSY-IN, exprimé en temps matériel.</summary>
    public void AdvanceHostInterfaceNanoseconds(uint nanoseconds)
    {
        if (!HostArbitrationPending || ResetAsserted || hostSelectInput || hostBusyInput) return;
        if (nanoseconds < Aic300HostConstants.HostArbitrationNanoseconds - hostArbitrationElapsed)
        {
            hostArbitrationElapsed += nanoseconds;
            return;
        }
        hostInterfaceControl |= Aic300HostConstants.HostBusyOutput | Aic300HostConstants.HostOutputEnable;
        HostArbitrationPending = false;
        hostArbitrationElapsed = 0;
        PublishHostOutputs();
    }

    private byte ReadHostInterface() => (byte)(hostInterfaceControl
        | (hostSelectInput ? Aic300HostConstants.HostSelectInput : 0) | (hostBusyInput ? Aic300HostConstants.HostBusyInput : 0)
        | (HostBusyOutput ? Aic300HostConstants.HostArbitrate : 0));

    private void WriteHostInterface(byte value)
    {
        hostInterfaceControl = (byte)(value & Aic300HostConstants.HostOutputLatches);
        HostArbitrationPending = (value & Aic300HostConstants.HostArbitrate) != 0;
        hostArbitrationElapsed = 0;
    }

    private void ResetHostInterface()
    {
        hostInterfaceControl = 0;
        hostAcknowledgementSeen = false;
        HostArbitrationPending = false;
        hostArbitrationElapsed = 0;
    }
}
