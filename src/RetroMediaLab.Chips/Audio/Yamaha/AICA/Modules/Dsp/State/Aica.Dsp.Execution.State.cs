namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed partial class AicaDsp
{
    private bool _batchActive;
    private PortableFrontend? _portable;
    private bool _useDynarec = true;
    private volatile bool _executing;
    private volatile bool _termRequested;
    private int _executionThread;
}
