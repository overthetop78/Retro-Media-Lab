using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe partial class PortableFrontend
        {
            private readonly Dsp _owner;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private readonly Dictionary<PortableSpace, View> _views = new();
            private readonly List<PinnedView> _pins = new();
            private readonly ContextAddress _context = new();
            private ServiceContext? _serviceContext;
            private Dynarec.ExecutionStorage? _execution;
            private Dynarec.GuestMemory? _memory;
            private Dynarec.ServiceSet? _services;
            private Dynarec.NativeRuntime? _runtime;
            private ulong _programGeneration = 1;
            private bool _running;
            private bool _disposed;

        }
    }
}
