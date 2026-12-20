using System.IO;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Services;

internal partial class A3000Arm3Board
{
    public Type? StateType => null;

    public object CaptureState() => CaptureNativeContext();

    public void RestoreState(object state)
    {
        if (state is not byte[] context) throw new ArgumentException("Invalid ARM250 state type.", nameof(state));
        LoadNativeContext(context);
    }

    internal byte[] CaptureNativeContext() => throw new NotSupportedException();
    internal bool CanLoadNativeContext(ReadOnlySpan<byte> context) => false;
    internal void LoadNativeContext(ReadOnlySpan<byte> context) => throw new InvalidDataException("Not an ARM250 machine.");
}
