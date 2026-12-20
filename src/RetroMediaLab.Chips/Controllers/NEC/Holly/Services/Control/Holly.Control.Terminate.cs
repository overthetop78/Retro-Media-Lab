using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void Terminate(Action? terminateExternalPorts = null)
    {
        if (_terminated)
            return;
        _terminated = true;
        Exception? failure = null;
        try
        {
            if (_initializationStarted)
            {
                Cleanup(ref failure, Host.TerminateSystemPorts);
                Cleanup(ref failure, G2.Term);
                Cleanup(ref failure, Maple.Terminate);
                Cleanup(ref failure, MapleDma.Term);
                Cleanup(ref failure, PvrDma.Term);
                Cleanup(ref failure, G1.Terminate);
                if (terminateExternalPorts is not null)
                    Cleanup(ref failure, terminateExternalPorts);
                Cleanup(ref failure, Interrupts.Term);
                Cleanup(ref failure, Registers.Terminate);
            }
        }
        finally
        {
            _geometryMapPort = null;
            try { Host.BindSoundInterrupt(null); }
            finally
            {
                try { Host.BindExternalInterrupts(null, null, null); }
                finally { Graphics.UnbindTextureAccessModes(Registers.Registers); }
            }
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    public void Dispose() => Terminate();

    private static void Cleanup(ref Exception? failure, Action action)
    {
        try { action(); }
        catch (Exception exception) { failure ??= exception; }
    }
}
