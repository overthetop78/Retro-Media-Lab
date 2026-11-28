using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static unsafe class PicoFrameOperations
{
#if PICO_SUPPORT_DEBUG_MEMORY
    private static int framesAllocated;
#endif

    internal static void Discard(PicoFrame* frame)
    {
        if (frame == null)
            return;

        (*frame->UsageCount)--;
        if (*frame->UsageCount == 0)
        {
            if ((frame->Flags & PicoFrame.ExternalUsageCounter) != 0)
                NativeMemory.Free(frame->UsageCount);
#if PICO_SUPPORT_DEBUG_MEMORY
            System.Diagnostics.Trace.WriteLine($"Discarded buffer @{(nuint)frame->Buffer:x}, {--framesAllocated} frames in use.");
#endif
            if ((frame->Flags & PicoFrame.ExternalBuffer) == 0)
                NativeMemory.Free(frame->Buffer);
            else if (frame->NotifyFree != null)
                frame->NotifyFree(frame->Buffer);

            NativeMemory.Free(frame->Info);
        }
#if PICO_SUPPORT_DEBUG_MEMORY
        else
        {
            System.Diagnostics.Trace.WriteLine($"Removed frame @{(nuint)frame:x}, usage count now: {*frame->UsageCount}");
        }
#endif
        NativeMemory.Free(frame);
    }

    internal static PicoFrame* Copy(PicoFrame* frame)
    {
        PicoFrame* copy = AllocateZeroed<PicoFrame>();
        if (copy == null)
            return null;

        *copy = *frame;
        (*copy->UsageCount)++;
#if PICO_SUPPORT_DEBUG_MEMORY
        System.Diagnostics.Trace.WriteLine($"Copied frame @{(nuint)frame:x} into {(nuint)copy:x}, usage count now: {*copy->UsageCount}");
#endif
        copy->Next = null;
        return copy;
    }

    private static PicoFrame* DoAllocate(uint size, bool zeroCopy, bool externalBuffer)
    {
        PicoFrame* frame = AllocateZeroed<PicoFrame>();
        if (frame == null)
            return null;

        if (externalBuffer && !zeroCopy)
        {
            NativeMemory.Free(frame);
            return null;
        }

        if (!zeroCopy)
        {
            frame->Buffer = AllocateBuffer(size, out uint* usageCount);
            frame->UsageCount = usageCount;
        }
        else
        {
            frame->Flags |= PicoFrame.ExternalUsageCounter;
            frame->UsageCount = AllocateZeroed<uint>();
        }

        if (frame->UsageCount == null)
        {
            NativeMemory.Free(frame);
            return null;
        }

        frame->BufferLength = size;
        frame->Start = frame->Buffer;
        frame->Length = frame->BufferLength;
        *frame->UsageCount = 1;
        frame->NetworkHeader = frame->Buffer;
        frame->DatalinkHeader = frame->Buffer;
        frame->TransportHeader = frame->Buffer;
        frame->ApplicationHeader = frame->Buffer;
        frame->Payload = frame->Buffer;

        if (externalBuffer)
            frame->Flags |= PicoFrame.ExternalBuffer;
#if PICO_SUPPORT_DEBUG_MEMORY
        System.Diagnostics.Trace.WriteLine($"Allocated buffer @{(nuint)frame->Buffer:x}, len={size}, {++framesAllocated} frames in use.");
#endif
        return frame;
    }

    internal static PicoFrame* Allocate(uint size) => DoAllocate(size, false, false);

    private static byte* NewBuffer(PicoFrame* frame, uint size, out uint oldSize)
    {
        oldSize = 0;
        if (frame == null || size < frame->BufferLength)
            return null;

        byte* oldBuffer = frame->Buffer;
        oldSize = frame->BufferLength;
        uint usageCount = *frame->UsageCount;
        uint* oldUsageCount = frame->UsageCount;
        frame->Buffer = AllocateBuffer(size, out uint* newUsageCount);
        if (frame->Buffer == null)
        {
            frame->Buffer = oldBuffer;
            return null;
        }

        frame->UsageCount = newUsageCount;
        *frame->UsageCount = usageCount;
        frame->BufferLength = size;

        if ((frame->Flags & PicoFrame.ExternalUsageCounter) != 0)
            NativeMemory.Free(oldUsageCount);

        return oldBuffer;
    }

    private static int UpdatePointers(PicoFrame* frame, long addressDifference, byte* oldBuffer)
    {
        frame->NetworkHeader += addressDifference;
        frame->DatalinkHeader += addressDifference;
        frame->TransportHeader += addressDifference;
        frame->ApplicationHeader += addressDifference;
        frame->Start += addressDifference;
        frame->Payload += addressDifference;

        if ((frame->Flags & PicoFrame.ExternalBuffer) == 0)
            NativeMemory.Free(oldBuffer);
        else if (frame->NotifyFree != null)
            frame->NotifyFree(oldBuffer);

        frame->Flags = 0;
        return 0;
    }

    internal static int GrowHead(PicoFrame* frame, uint size)
    {
        byte* oldBuffer = NewBuffer(frame, size, out uint oldSize);
        if (oldBuffer == null)
            return -1;

        byte* destination = frame->Buffer + frame->BufferLength - oldSize;
        NativeMemory.Copy(oldBuffer, destination, oldSize);
        return UpdatePointers(frame, destination - oldBuffer, oldBuffer);
    }

    internal static int Grow(PicoFrame* frame, uint size)
    {
        byte* oldBuffer = NewBuffer(frame, size, out uint oldSize);
        if (oldBuffer == null)
            return -1;

        NativeMemory.Copy(oldBuffer, frame->Buffer, oldSize);
        return UpdatePointers(frame, frame->Buffer - oldBuffer, oldBuffer);
    }

    internal static PicoFrame* AllocateSkeleton(uint size, bool externalBuffer) =>
        DoAllocate(size, true, externalBuffer);

    internal static int SetSkeletonBuffer(PicoFrame* frame, void* buffer)
    {
        if (buffer == null)
            return -1;

        frame->Buffer = (byte*)buffer;
        frame->Start = frame->Buffer;
        return 0;
    }

    internal static PicoFrame* DeepCopy(PicoFrame* frame)
    {
        PicoFrame* copy = Allocate(frame->BufferLength);
        if (copy == null)
            return null;

        byte* buffer = copy->Buffer;
        uint* usageCount = copy->UsageCount;
        *copy = *frame;
        copy->Buffer = buffer;
        copy->UsageCount = usageCount;

        long addressDifference = copy->Buffer - frame->Buffer;
        copy->DatalinkHeader += addressDifference;
        copy->NetworkHeader += addressDifference;
        copy->TransportHeader += addressDifference;
        copy->ApplicationHeader += addressDifference;
        copy->Start += addressDifference;
        copy->Payload += addressDifference;

        if (frame->Info != null)
        {
            copy->Info = AllocateZeroed<PicoRemoteEndpoint>();
            if (copy->Info == null)
            {
                Discard(copy);
                return null;
            }

            *(PicoRemoteEndpoint*)copy->Info = *(PicoRemoteEndpoint*)frame->Info;
        }
#if PICO_SUPPORT_DEBUG_MEMORY
        System.Diagnostics.Trace.WriteLine($"Deep-copied frame @{(nuint)frame:x} into {(nuint)copy:x}, usage count now: {*copy->UsageCount}");
#endif
        copy->Next = null;
        return copy;
    }

    private static uint AddChecksum(uint sum, byte* data, uint length)
    {
        byte* stop = data + length;
        while (data < stop)
        {
            if (BitConverter.IsLittleEndian)
            {
                sum += *data++;
                if (data < stop)
                    sum += (uint)*data++ << 8;
            }
            else
            {
                sum += (uint)*data++ << 8;
                if (data < stop)
                    sum += *data++;
            }
        }

        return sum;
    }

    private static ushort FinalizeChecksum(uint sum)
    {
        while (sum >> 16 != 0)
            sum = (sum & 0xffff) + (sum >> 16);

        ushort checksum = unchecked((ushort)~sum);
        return BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(checksum) : checksum;
    }

    internal static ushort Checksum(void* buffer, uint length) =>
        FinalizeChecksum(AddChecksum(0, (byte*)buffer, length));

    internal static ushort DualBufferChecksum(void* firstBuffer, uint firstLength, void* secondBuffer, uint secondLength)
    {
        uint sum = AddChecksum(0, (byte*)firstBuffer, firstLength);
        sum = AddChecksum(sum, (byte*)secondBuffer, secondLength);
        return FinalizeChecksum(sum);
    }

    private static byte* AllocateBuffer(uint size, out uint* usageCount)
    {
        ulong alignedSize = ((ulong)size + sizeof(uint) - 1) & ~(ulong)(sizeof(uint) - 1);
        ulong allocationSize = alignedSize + sizeof(uint);
        byte* buffer = allocationSize <= nuint.MaxValue ? (byte*)AllocateZeroed((nuint)allocationSize) : null;
        usageCount = buffer == null ? null : (uint*)(buffer + alignedSize);
        return buffer;
    }

    private static T* AllocateZeroed<T>() where T : unmanaged => (T*)AllocateZeroed((nuint)sizeof(T));

    private static void* AllocateZeroed(nuint size)
    {
        try
        {
            return NativeMemory.AllocZeroed(size);
        }
        catch (OutOfMemoryException)
        {
            return null;
        }
    }
}
