namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private readonly object PortableGate = new();
    private PortableFrontend? _portableFrontend;
    private bool _portableRunning;
    private bool _portableTermPending;
    private bool _useDynarec = true;
    private int _executionExitGeneration;
    internal uint LastAdvancedSamples { get; private set; }

    private uint _nativeSamplesRemaining;
    private int _nativeExitGeneration;
    private bool _nativeSampleActive;
}
