using RetroMediaLab.Chips.Common.Timing;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4Scheduler(Sh4Context context)
{
    private const int SaveVersion19 = 814;
    private const int SaveVersion31 = 826;
    internal const int SaveVersion58 = 853;
    internal const int Channel2SaveVersion = 856;

    private record struct Entry(ChipSchedulerCallback? Callback, nint Argument, int Tag, int Start, int End, ulong Generation);

    private readonly List<Entry> _entries = [];
    private ulong _futureBase;
    private bool _eventsChanged = true;
    private ulong _resolvedAt;
    private int _nextId = -1;
    private int _tickDepth;
    private ulong _registrationGeneration;

    private static uint Remaining(Entry entry, uint reference)
        => entry.End == -1 ? uint.MaxValue : unchecked((uint)entry.End - reference);

    internal void RecomputeNext()
    {
        ulong now64 = Now64();
        if (!_eventsChanged && _resolvedAt == now64)
            return;

        uint difference = uint.MaxValue;
        int slot = -1;
        uint now = unchecked((uint)now64);
        for (int id = 0; id < _entries.Count; id++)
        {
            uint remaining = Remaining(_entries[id], now);
            if (remaining < difference)
            {
                difference = remaining;
                slot = id;
            }
        }

        _nextId = slot;
        context.SchedulerNext = slot != -1
            ? unchecked((int)difference)
            : MainClock;
        _futureBase = unchecked(now64 + (ulong)context.SchedulerNext);
        _resolvedAt = now64;
        _eventsChanged = false;
    }

    internal int Register(int tag, ChipSchedulerCallback callback, nint argument = 0)
    {
        _eventsChanged = true;
        var entry = new Entry(callback, argument, tag, -1, -1, ++_registrationGeneration);
        for (int id = 0; _tickDepth == 0 && id < _entries.Count; id++)
        {
            if (_entries[id].Callback is null)
            {
                _entries[id] = entry;
                return id;
            }
        }

        _entries.Add(entry);
        return _entries.Count - 1;
    }

    internal void Unregister(int id)
    {
        if (id == -1)
            return;

        _eventsChanged = true;
        Sh4HostRuntime.Verify(id < _entries.Count, "id < (int)sch_list.size()");
        {
            ref Entry entry = ref CollectionsMarshal.AsSpan(_entries)[id];
            entry.Callback = null;
            entry.End = -1;
            entry.Generation = ++_registrationGeneration;
        }
        if (_tickDepth == 0)
            TrimCancelledSuffix();
        RecomputeNext();
    }

    private void TrimCancelledSuffix()
    {
        while (_entries.Count != 0 && _entries[^1].Callback is null)
            _entries.RemoveAt(_entries.Count - 1);
    }

    private uint Now32() => unchecked((uint)Now64());

    internal ulong Now64() => unchecked(_futureBase - (ulong)context.SchedulerNext);

    internal void Request(int id, int cycles)
    {
        _eventsChanged = true;
        Sh4HostRuntime.Verify(cycles == -1 || (cycles >= 0 && cycles <= MainClock),
            "cycles == -1 || (cycles >= 0 && cycles <= SH4_MAIN_CLOCK)");
        ref Entry entry = ref CollectionsMarshal.AsSpan(_entries)[id];
        uint now = Now32();
        entry.Start = unchecked((int)now);
        if (cycles == -1)
        {
            entry.End = -1;
        }
        else
        {
            entry.End = unchecked(entry.Start + cycles);
            if (entry.End == -1)
                entry.End++;
        }

        int remaining = context.SchedulerNext;
        if (_nextId >= 0 && id != _nextId && remaining >= 0
            && Remaining(_entries[_nextId], now) == (uint)remaining
            && Remaining(entry, now) > (uint)remaining)
            return;

        RecomputeNext();
    }

    internal bool IsScheduled(int id) => _entries[id].End != -1;

    private void HandleCallback(int id)
    {
        // A callback may grow the List or cancel/re-register this slot.
        // Keep only values, never a reference into its backing array, across it.
        Entry entry = _entries[id];
        int interval = unchecked(entry.End - entry.Start);
        uint now = Now32();
        int jitter = unchecked((int)(now - (uint)entry.Start) - interval);
        entry.Start = unchecked((int)now);
        entry.End = -1;
        _eventsChanged = true;
        _entries[id] = entry;
        int next = entry.Callback!(entry.Tag, interval, jitter, entry.Argument);
        if (next > 0 && _entries[id].Generation == entry.Generation && _entries[id].Callback is not null)
            Request(id, Math.Max(0, next - jitter));
    }

    internal void Tick(int cycles)
    {
        if (context.SchedulerNext >= 0)
            return;

        _tickDepth++;
        try
        {
            uint sliceStart = unchecked(Now32() - (uint)cycles);
            if (_nextId != -1)
            {
                int entryCount = _entries.Count;
                for (int id = 0; id < entryCount; id++)
                {
                    int remaining = unchecked((int)Remaining(_entries[id], sliceStart));
                    if (remaining >= 0 && remaining <= cycles)
                        HandleCallback(id);
                }
            }
        }
        finally
        {
            if (--_tickDepth == 0)
                TrimCancelledSuffix();
            RecomputeNext();
        }
    }

    internal void Reset(bool hard)
    {
        if (hard)
        {
            _eventsChanged = true;
            _futureBase = 0;
            _nextId = -1;
            foreach (ref Entry entry in CollectionsMarshal.AsSpan(_entries))
                entry.Start = entry.End = -1;
            context.SchedulerNext = 0;
        }
    }

    internal void Serialize(BinaryWriter writer, int id)
    {
        Entry entry = _entries[id];
        writer.Write(entry.Tag);
        writer.Write(entry.Start);
        writer.Write(entry.End);
    }

    internal void Deserialize(BinaryReader reader, int id)
    {
        _eventsChanged = true;
        ref Entry entry = ref CollectionsMarshal.AsSpan(_entries)[id];
        entry.Tag = reader.ReadInt32();
        entry.Start = reader.ReadInt32();
        entry.End = reader.ReadInt32();
    }

    internal void Serialize(BinaryWriter writer)
    {
        writer.Write(_futureBase);
        Serialize(writer, SaveSlots.Audio);
        Serialize(writer, SaveSlots.AudioRtc);
        Serialize(writer, SaveSlots.Media);
        Serialize(writer, SaveSlots.Input);
        Serialize(writer, SaveSlots.PeripheralDma);
        Serialize(writer, SaveSlots.RenderEnd);
        Serialize(writer, SaveSlots.VideoSync);
        var dma = context.AddressSpace.DmaRegisters;
        Serialize(writer, dma.Channel2ScheduleId);
        writer.Write(dma.Channel2StopRequested);
    }

    internal void DeserializeState(BinaryReader reader, int version)
    {
        _eventsChanged = true;
        _futureBase = reader.ReadUInt64();
        if (version is >= SaveVersion19 and <= SaveVersion31)
            reader.ReadUInt32();

        Deserialize(reader, SaveSlots.Audio);
        Deserialize(reader, SaveSlots.AudioRtc);
        Deserialize(reader, SaveSlots.Media);
        Deserialize(reader, SaveSlots.Input);
        Deserialize(reader, SaveSlots.PeripheralDma);
        if (version < SaveVersion58)
        {
            foreach (int id in context.AddressSpace.TimerRegisters.SchedulerIds)
                Deserialize(reader, id);
        }

        Deserialize(reader, SaveSlots.RenderEnd);
        Deserialize(reader, SaveSlots.VideoSync);
        var dma = context.AddressSpace.DmaRegisters;
        if (version >= Channel2SaveVersion)
        {
            Deserialize(reader, dma.Channel2ScheduleId);
            dma.Channel2StopRequested = reader.ReadBoolean();
        }
        else
        {
            ref Entry entry = ref CollectionsMarshal.AsSpan(_entries)[dma.Channel2ScheduleId];
            entry.Start = entry.End = -1;
            dma.Channel2StopRequested = false;
        }
    }
}
