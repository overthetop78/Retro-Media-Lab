namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal bool CanSaveState => Settings.Content.Path.Length != 0
        && !Settings.Network.Online
        && !Maple.AnyStorageEnabled();

    internal byte[] CaptureState()
    {
        byte[]? captured = null;
        if (TryRunOnExecutionOwner(() => captured = CaptureState()))
            return captured!;
        DrainVblankProducer();

        using var counter = new DreamcastStateWriter(this);
        DreamcastStateSerializer.Serialize(this, counter);
        byte[] state = GC.AllocateUninitializedArray<byte>(checked((int)counter.Size));
        int written;
        using (var stateWriter = new DreamcastStateWriter(this, state.AsMemory(), state.Length, false))
        {
            DreamcastStateSerializer.Serialize(this, stateWriter);
            written = checked((int)stateWriter.Size);
        }
        if (written != state.Length)
            Array.Resize(ref state, written);
        return state;
    }
}
