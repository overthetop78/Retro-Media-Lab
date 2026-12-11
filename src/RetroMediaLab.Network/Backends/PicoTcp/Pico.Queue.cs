namespace RetroMediaLab.Network.Backends.PicoTcp;

internal sealed unsafe class PicoQueue
{
    internal const uint QueueLimit = 0;

    internal uint Frames;
    internal uint Size;
    internal uint MaxFrames { get; set; }
    internal uint MaxSize;
    internal PicoFrame* Head;
    internal PicoFrame* Tail;
#if PICO_SUPPORT_MUTEX
    private object? _mutex;
#endif
    internal byte Shared;
    internal ushort Overhead;

    internal int Enqueue(PicoFrame* frame)
    {
        if (MaxFrames != 0 && MaxFrames <= Frames)
            return -1;

        uint size = unchecked(frame->BufferLength + Size);
#pragma warning disable CS0162
        if (QueueLimit != 0 && QueueLimit < size)
            return -1;
#pragma warning restore CS0162

        if (MaxSize != 0 && MaxSize < size)
            return -1;

        object? mutex = Lock();
        try
        {
            frame->Next = null;
            if (Head == null)
            {
                Head = frame;
                Tail = frame;
                Size = 0;
                Frames = 0;
            }
            else
            {
                Tail->Next = frame;
                Tail = frame;
            }

            Size = unchecked(Size + frame->BufferLength + Overhead);
            Frames++;
            DebugQueue();
        }
        finally
        {
            Unlock(mutex);
        }

        return unchecked((int)Size);
    }

    internal PicoFrame* Dequeue()
    {
        PicoFrame* frame = Head;
        if (frame == null)
            return null;

        if (Frames < 1)
            return null;

        object? mutex = Lock();
        try
        {
            Head = frame->Next;
            Frames--;
            Size = unchecked(Size - (frame->BufferLength - Overhead));
            if (Head == null)
                Tail = null;

            DebugQueue();
            frame->Next = null;
        }
        finally
        {
            Unlock(mutex);
        }

        return frame;
    }

    internal PicoFrame* Peek()
    {
        PicoFrame* frame = Head;
        if (Frames < 1)
            return null;

        DebugQueue();
        return frame;
    }

    internal void Deinitialize()
    {
#if PICO_SUPPORT_MUTEX
        if (Shared != 0)
            _mutex = null;
#endif
    }

    internal void Empty()
    {
        PicoFrame* frame = Dequeue();
        while (frame != null)
        {
            PicoFrameOperations.Discard(frame);
            frame = Dequeue();
        }
    }

    internal void Protect() => Shared = 1;

    private object? Lock()
    {
#if PICO_SUPPORT_MUTEX
        if (Shared != 0)
        {
            object mutex = LazyInitializer.EnsureInitialized(ref _mutex);
            Monitor.Enter(mutex);
            return mutex;
        }
#endif
        return null;
    }

    private static void Unlock(object? mutex)
    {
#if PICO_SUPPORT_MUTEX
        if (mutex is not null)
            Monitor.Exit(mutex);
#endif
    }

    [System.Diagnostics.Conditional("PICO_SUPPORT_DEBUG_TOOLS")]
    private void DebugQueue()
    {
        PicoFrame* frame = Head;
        var description = new System.Text.StringBuilder().Append(Frames).Append(": ");
        while (frame != null)
        {
            description.Append('(').Append(((nuint)frame).ToString("x")).Append(")-->");
            frame = frame->Next;
        }
        System.Diagnostics.Debug.WriteLine(description.Append('X').ToString());
    }
}
