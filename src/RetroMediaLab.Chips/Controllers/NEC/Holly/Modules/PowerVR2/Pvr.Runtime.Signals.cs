namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;



internal static partial class PvrRuntime
{
    private static Action<PvrInterrupt, bool>? _interrupt;
    private static Action? _inputLatch;
    private static Action? _vblankOut;

    internal static void BindSignals(
        Action<PvrInterrupt, bool>? interrupt,
        Action? inputLatch,
        Action? vblankOut)
    {
        _interrupt = interrupt;
        _inputLatch = inputLatch;
        _vblankOut = vblankOut;
    }

    internal static void RaiseInterrupt(PvrInterrupt interrupt, bool secondary = false) =>
        _interrupt?.Invoke(interrupt, secondary);

    internal static void InputLatch() => _inputLatch?.Invoke();
    internal static void VblankOut() => _vblankOut?.Invoke();
}
