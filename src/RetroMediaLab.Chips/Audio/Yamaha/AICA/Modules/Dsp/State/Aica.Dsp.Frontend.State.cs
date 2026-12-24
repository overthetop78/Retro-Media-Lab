using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend
    {
        private readonly AicaDsp _owner;
        private readonly Dictionary<PortableSpace, View> _views = [];
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly uint _ramMask;
        private BorrowedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private ulong _programGeneration;
        private bool _running;
        private bool _disposed;

        private bool _batchPrepared;
    }
}
