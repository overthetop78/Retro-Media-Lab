using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend
    {
        private void AddView(PortableSpace space, nint address, int bytes, bool word)
        {
            var storage = new BorrowedMemory(address, bytes);
            bool adopted = false;
            try { _views.Add(space, new(storage, word)); adopted = true; }
            finally { if (!adopted) ((IDisposable)storage).Dispose(); }
        }

        private uint Read(PortableSpace space, ulong address)
        {
            View view = Validate(space, address);
            ReadOnlySpan<byte> memory = view.Storage.GetSpan().Slice((int)address);
            return view.Word ? BinaryPrimitives.ReadUInt16LittleEndian(memory) : BinaryPrimitives.ReadUInt32LittleEndian(memory);
        }
        private void Write(PortableSpace space, ulong address, uint value)
        {
            View view = Validate(space, address);
            Span<byte> memory = view.Storage.GetSpan().Slice((int)address);
            if (view.Word) BinaryPrimitives.WriteUInt16LittleEndian(memory, (ushort)value);
            else BinaryPrimitives.WriteUInt32LittleEndian(memory, value);
        }
        private View Validate(PortableSpace space, ulong address)
        {
            if (!_views.TryGetValue(space, out View view)) throw new InvalidOperationException();
            int bytes = view.Word ? sizeof(ushort) : sizeof(uint);
            if (address > (ulong)view.Storage.Length || (ulong)bytes > (ulong)view.Storage.Length - address)
                throw new InvalidOperationException();
            return view;
        }
    }
}
