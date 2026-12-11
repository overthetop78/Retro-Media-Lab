using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    public void Initialize(Action? initializeExternalPorts = null)
    {
        ObjectDisposedException.ThrowIf(_terminated, this);
        _initializationStarted = true;
        bool complete = false;
        try
        {
            Registers.Initialize();
            Interrupts.Init();
            G1.Initialize();
            initializeExternalPorts?.Invoke();
            PvrDma.Init();
            MapleDma.Init();
            G2.Init();
            Host.InitializeSystemPorts();
            Host.BindSoundInterrupt(AicaMainInterruptChanged);
            complete = true;
        }
        finally
        {
            if (!complete)
                Terminate();
        }
    }

}
