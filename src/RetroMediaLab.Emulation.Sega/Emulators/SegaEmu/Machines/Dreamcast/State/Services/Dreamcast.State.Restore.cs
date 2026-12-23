namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal void RestoreState(ReadOnlyMemory<byte> data)
    {
        using var reader = new DreamcastStateDeserializer(this, data);
        if (!TryRunOnExecutionOwner(() => RestoreStateOnOwner(reader)))
            RestoreStateOnOwner(reader);
    }

    private void RestoreStateOnOwner(DreamcastStateDeserializer reader)
    {
        DrainVblankProducer();
        try
        {
            if (!Holly.GraphicsHasPreloadedCustomTextures())
            {
                Holly.GraphicsTerminateCustomTextures();
                Holly.GraphicsInitCustomTextures();
            }
            Sh4.FlushMmuTable();
#if !SH4_DYNAREC_NONE
            _recompiler!.ResetCompiledBlocks();
#endif
            Sh4.UnprotectWatchedMemory();
            Sh4.ResetMemoryWatch();

            AudioOutput.Reset();
            DreamcastStateSerializer.Deserialize(this, reader);

            Sh4.SetMmuState();
            Events.Broadcast(DreamcastEvent.LoadState);
        }
        catch (Exception error) { FailExecution(error, notifyPause: true); }
    }
}
