using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        private readonly Arm7Di _cpu;
        private ServiceOwner? _serviceOwner;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _disposed;
        private bool _invalidatePending;
        private BorrowedCode? _code;
    }
}
