using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CodeBuffer
    {
        private readonly record struct Reference(int Position, int Label);
        private readonly record struct AbsoluteReference(int Position, int Label, int Bytes);
        private readonly List<AbsoluteReference> _absolute = [];
        private readonly List<byte> _bytes = [];
        private readonly List<int> _labels = [];
        private readonly List<Reference> _branches = [];
        private bool _finished;
        internal int Position => _bytes.Count;

        internal void Byte(byte value)
        {
            EnsureOpen();
            _bytes.Add(value);
        }

        internal void UInt16(ushort value)
        {
            int position = Reserve(sizeof(ushort));
            BinaryPrimitives.WriteUInt16LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(ushort)), value);
        }

        internal void UInt32(uint value)
        {
            int position = Reserve(sizeof(uint));
            BinaryPrimitives.WriteUInt32LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(uint)), value);
        }

        internal void UInt64(ulong value)
        {
            int position = Reserve(sizeof(ulong));
            BinaryPrimitives.WriteUInt64LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(ulong)), value);
        }

        internal int Label()
        {
            EnsureOpen();
            int label = _labels.Count;
            _labels.Add(Limits.NoIndex);
            return label;
        }

        internal void Bind(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || _labels[label] != Limits.NoIndex)
                throw Errors.Create(ErrorCode.Code);
            _labels[label] = Position;
        }

        internal void Relative32(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count)
                throw Errors.Create(ErrorCode.Code);
            _branches.Add(new(Position, label));
            UInt32(0);
        }

        internal void Align(int alignment)
        {
            EnsureOpen();
            int end = HostAbi.Align(Position, alignment);
            while (Position < end) Byte(0);
        }

        internal int LabelOffset(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || _labels[label] == Limits.NoIndex)
                throw Errors.Create(ErrorCode.Code);
            return _labels[label];
        }

        internal void PatchUInt32(int position, uint value)
        {
            EnsureOpen();
            if (position < 0 || position > _bytes.Count - sizeof(uint))
                throw Errors.Create(ErrorCode.Code);
            BinaryPrimitives.WriteUInt32LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(uint)), value);
        }

        internal void AbsoluteLabel(int label, int bytes)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || bytes is not (sizeof(uint) or sizeof(ulong)))
                throw Errors.Create(ErrorCode.Code);
            _absolute.Add(new(Position, label, bytes));
            Reserve(bytes);
        }

        internal byte[] Finish(nint baseAddress = 0)
        {
            EnsureOpen();
            if (_absolute.Count != 0 && baseAddress == 0)
                throw Errors.Create(ErrorCode.Code);
            foreach (AbsoluteReference reference in _absolute)
            {
                int destination = LabelOffset(reference.Label);
                ulong address = checked((ulong)(nuint)baseAddress + (uint)destination);
                Span<byte> target = CollectionsMarshal.AsSpan(_bytes).Slice(reference.Position, reference.Bytes);
                if (reference.Bytes == sizeof(ulong))
                    BinaryPrimitives.WriteUInt64LittleEndian(target, address);
                else
                    BinaryPrimitives.WriteUInt32LittleEndian(target, checked((uint)address));
            }
            foreach (Reference branch in _branches)
            {
                int destination = _labels[branch.Label];
                if (destination == Limits.NoIndex) throw Errors.Create(ErrorCode.Code);
                int displacement = checked(destination - branch.Position - sizeof(int));
                BinaryPrimitives.WriteInt32LittleEndian(
                    CollectionsMarshal.AsSpan(_bytes).Slice(branch.Position, sizeof(int)),
                    displacement);
            }
            byte[] result = _bytes.ToArray();
            _finished = true;
            return result;
        }

        private int Reserve(int bytes)
        {
            EnsureOpen();
            int position = _bytes.Count;
            int capacity = checked(position + bytes);
            _bytes.EnsureCapacity(capacity);
            while (_bytes.Count < capacity) _bytes.Add(0);
            return position;
        }

        private void EnsureOpen()
            => ObjectDisposedException.ThrowIf(_finished, this);
    }
}
