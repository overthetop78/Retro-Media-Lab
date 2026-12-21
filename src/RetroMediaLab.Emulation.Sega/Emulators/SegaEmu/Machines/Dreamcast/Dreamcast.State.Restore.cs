namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial void LoadState(DreamcastStateDeserializer reader)
    {
        if (TryRunOnExecutionOwner(() => LoadState(reader))) return;
        DrainVblankProducer();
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
        GetSh4Executor().ResetCache();
        Events.Broadcast(DreamcastEvent.LoadState);
    }
}
