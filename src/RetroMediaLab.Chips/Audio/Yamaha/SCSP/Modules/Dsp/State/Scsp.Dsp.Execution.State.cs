namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private PortableFrontend? _portable;
        private bool _useDynarec;
        private volatile bool _executing;
        private volatile bool _disposeRequested;
        private int _executionThread;

    }
}
