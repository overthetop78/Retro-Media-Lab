using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel : SafeHandle
    {
        internal void ValidateOwnershipTransfer()
            => ObjectDisposedException.ThrowIf(IsClosed, this);
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private readonly object _instance;
        private int _ownerThread;
        private readonly int _codePageShift;
        private readonly MemoryLayout[] _layouts;
        private readonly NativePageTable?[] _tables;
        private readonly Dictionary<ulong, int> _spaces = [];
        private DependencyIndex? _index;

        internal NativeMemoryKernel(object instance, ReadOnlySpan<MemoryLayout> layouts,
            int ownerThread, int codePageShift) : base(0, ownsHandle: true)
        {
            ArgumentNullException.ThrowIfNull(instance);
            if (ownerThread != Environment.CurrentManagedThreadId ||
                (uint)codePageShift >= MemoryConstants.AddressBits)
                throw new ArgumentException(IrErrors.MemoryLayout);
            _ownerThread = ownerThread;
            _codePageShift = codePageShift;
            _instance = instance;
            _layouts = layouts.ToArray();
            _tables = new NativePageTable?[_layouts.Length];
            for (int position = 0; position < _layouts.Length; position++)
            {
                _layouts[position].Validate();
                _spaces.Add(_layouts[position].Space, position);
            }
            nuint bytes = checked((nuint)Math.Max(1, _layouts.Length) * (nuint)IntPtr.Size);
            void* roots = NativeMemory.AllocZeroed(bytes);
            if (roots == null)
                throw new OutOfMemoryException();
            SetHandle((nint)roots);
            try
            {
                for (int position = 0; position < _layouts.Length; position++)
                {
                    var table = new NativePageTable(_layouts[position]);
                    _tables[position] = table;
                    ((nint*)handle)[position] = table.Root;
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;
        internal ReadOnlySpan<MemoryLayout> Layouts => _layouts;
        internal nint RootTable
        {
            get
            {
                EnsureOwner();
                return handle;
            }
        }

        internal void AttachIndex(DependencyIndex index)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(index);
            if (_index is not null || !index.BelongsTo(_instance) || index.PageShift != _codePageShift)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _index = index;
        }

        private DependencyIndex Index
            => _index ?? throw new InvalidOperationException(IrErrors.MemoryLayout);

        private NativePageTable Table(ulong space)
        {
            if (!_spaces.TryGetValue(space, out int position))
                throw new ArgumentOutOfRangeException(nameof(space));
            return _tables[position] ?? throw new InvalidOperationException(IrErrors.MemoryLayout);
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }

        protected override bool ReleaseHandle()
        {
            try
            {
                _mappings.Clear();
                _physicalAliases.Clear();
                foreach (NativePageTable? table in _tables)
                    table?.Dispose();
            }
            finally
            {
                NativeMemory.Free((void*)handle);
                handle = 0;
            }
            return true;
        }
    }
}
