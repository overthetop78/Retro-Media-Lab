namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    // Cold path. The owning arena serializes access to this allocator.
    internal sealed class RegionAllocator
    {
        private readonly record struct FreeBlock(int Offset, int Size) : IComparable<FreeBlock>
        {
            public int CompareTo(FreeBlock other) => Offset.CompareTo(other.Offset);
        }
        private readonly int _capacity;
        private readonly List<FreeBlock> _blocks = [];

        internal RegionAllocator(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            _capacity = capacity;
            _blocks.Add(new(0, capacity));
        }

        internal bool CanAllocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            foreach (FreeBlock block in _blocks)
                if (block.Size >= bytes)
                    return true;
            return false;
        }

        internal int Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            for (int i = 0; i < _blocks.Count; i++)
            {
                FreeBlock block = _blocks[i];
                if (block.Size < bytes) continue;
                if (block.Size == bytes) _blocks.RemoveAt(i);
                else _blocks[i] = new(checked(block.Offset + bytes), block.Size - bytes);
                return block.Offset;
            }
            return -1;
        }

        internal void Free(int offset, int bytes)
        {
            if (offset < 0 || bytes <= 0 || offset > _capacity || bytes > _capacity - offset)
                throw new ArgumentOutOfRangeException(nameof(offset));
            var block = new FreeBlock(offset, bytes);
            int index = _blocks.BinarySearch(block);
            if (index >= 0) throw new InvalidOperationException(MappingErrors.Allocation);
            index = ~index;
            int end = checked(offset + bytes);
            if (index < _blocks.Count && end > _blocks[index].Offset)
                throw new InvalidOperationException(MappingErrors.Allocation);
            if (index > 0 && _blocks[index - 1].Offset + _blocks[index - 1].Size > offset)
                throw new InvalidOperationException(MappingErrors.Allocation);
            if (index < _blocks.Count && end == _blocks[index].Offset)
            {
                block = new(block.Offset, checked(block.Size + _blocks[index].Size));
                _blocks.RemoveAt(index);
            }
            if (index > 0)
            {
                FreeBlock previous = _blocks[index - 1];
                if (previous.Offset + previous.Size == block.Offset)
                {
                    block = new(previous.Offset, checked(previous.Size + block.Size));
                    _blocks.RemoveAt(--index);
                }
            }
            _blocks.Insert(index, block);
        }
    }
}
