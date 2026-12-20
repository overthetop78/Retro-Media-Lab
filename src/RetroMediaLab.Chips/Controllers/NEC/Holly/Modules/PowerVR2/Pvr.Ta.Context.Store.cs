using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PowerVr2Ta;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrTaContextStore : IDisposable
{
    private readonly PvrGraphicsModule _module;
    internal PvrTaContextStore(PvrGraphicsModule module) => _module = module;

    internal byte CurrentState;
    internal uint CurrentList = 7;
    internal uint RenderPass;
    internal TaContext? CurrentContext;
    internal TaDataContext CurrentData;

    internal void SetCurrentTarc(uint address)
    {
        if (address != NoTaContext)
        {
            if (CurrentContext is not null)
                SetCurrentTarc(NoTaContext);

            _module.Verify(CurrentContext is null);
            CurrentContext = FindContext(address, true);
            CurrentData = CurrentContext!.Tad;
        }
        else
        {
            _module.Verify(CurrentContext is not null);
            CurrentContext!.Tad = CurrentData;
            CurrentContext = null;
            CurrentData.Reset(null);
        }
    }

    private readonly List<TaContext> ContextList = [];

    private TaContext? FindContext(uint address, bool allocateNew = false)
    {
        TaContext? oldContext = null;
        foreach (TaContext context in ContextList)
        {
            if (context.Address == address)
            {
                context.LastFrameUsed = _module.Renderer.FrameCount;
                return context;
            }
            if (unchecked(_module.Renderer.FrameCount - context.LastFrameUsed) > 60)
                oldContext = context;
        }

        if (allocateNew)
        {
            TaContext context;
            if (oldContext is not null)
            {
                context = oldContext;
                context.Reset();
            }
            else
            {
                context = _module.RenderQueue.AllocateContext();
                ContextList.Add(context);
            }
            context.Address = address;
            context.LastFrameUsed = _module.Renderer.FrameCount;
            return context;
        }
        return null;
    }

    internal TaContext? TaContextPop(uint address)
    {
        for (int i = 0; i < ContextList.Count; i++)
        {
            if (ContextList[i].Address == address)
            {
                TaContext context = ContextList[i];

                if (CurrentContext == context)
                    SetCurrentTarc(NoTaContext);

                ContextList.RemoveAt(i);
                return context;
            }
        }
        return null;
    }

    internal void TerminateContexts()
    {
        if (CurrentContext is not null)
            SetCurrentTarc(NoTaContext);

        foreach (TaContext context in ContextList)
            context.Dispose();
        ContextList.Clear();

        _module.RenderQueue.ClearPool();
    }

    private const uint NullContext = uint.MaxValue;

    private void SerializeContext(BinaryWriter writer, TaContext? context, bool dryRun)
    {
        if (dryRun)
        {
            writer.BaseStream.Seek(4 + 4 + TaDataSize, SeekOrigin.Current);
            return;
        }
        if (context is null)
        {
            writer.Write(NullContext);
            return;
        }
        writer.Write(context.Address);
        TaDataContext data = context == CurrentContext ? CurrentData : context.Tad;
        uint size = (uint)(data.ThdData - data.ThdRoot);
        writer.Write(size);
        writer.Write(new ReadOnlySpan<byte>(data.ThdRoot, (int)size));
    }

    private TaContext? DeserializeContext(BinaryReader reader, int version)
    {
        uint address = reader.ReadUInt32();
        if (address == NullContext)
            return null;

        uint size = reader.ReadUInt32();
        if (size > TaDataSize)
            throw new InvalidDataException("Invalid TA context size");

        TaContext context = FindContext(address, true)!;
        ref TaDataContext data = ref context.Tad;
        reader.BaseStream.ReadExactly(new Span<byte>(data.ThdRoot, (int)size));
        data.ThdData = data.ThdRoot + size;
        if (version < 821)
        {
            uint renderPassCount = reader.ReadUInt32();
            ulong remaining = (ulong)sizeof(uint) * renderPassCount;
            Span<byte> discarded = stackalloc byte[256];
            while (remaining > 0)
            {
                int count = (int)Math.Min((ulong)discarded.Length, remaining);
                reader.BaseStream.ReadExactly(discarded[..count]);
                remaining -= (ulong)count;
            }
        }
        return context;
    }

    internal void SerializeTaContext(BinaryWriter writer, bool dryRun = false)
    {
        writer.Write((uint)ContextList.Count);
        int currentContext = -1;
        for (int index = 0; index < ContextList.Count; index++)
        {
            TaContext context = ContextList[index];
            if (context == CurrentContext)
                currentContext = index;
            SerializeContext(writer, context, dryRun);
        }
        writer.Write(currentContext);
    }

    internal void DeserializeTaContext(BinaryReader reader, int version)
    {
        if (CurrentContext is not null)
            SetCurrentTarc(NoTaContext);
        if (version >= 820)
        {
            uint listSize = reader.ReadUInt32();
            foreach (TaContext context in ContextList)
                _module.RenderQueue.RecycleContext(context);
            ContextList.Clear();
            for (uint i = 0; i < listSize; i++)
                DeserializeContext(reader, version);
            int currentContext = reader.ReadInt32();
            if (currentContext >= 0 && currentContext < ContextList.Count)
                SetCurrentTarc(ContextList[currentContext].Address);
        }
        else
        {
            TaContext? currentContext = DeserializeContext(reader, version);
            if (currentContext is not null)
                SetCurrentTarc(currentContext.Address);
            if (version >= 815)
                DeserializeContext(reader, version);
        }
    }
    public void Dispose() => TerminateContexts();
}
