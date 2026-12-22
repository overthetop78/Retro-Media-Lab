using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Threading;
using System.Security.Cryptography;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CodeFingerprint(ulong A, ulong B, ulong C, ulong D);

    internal sealed class FingerprintWriter : IDisposable
    {
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] _scratch = new byte[sizeof(ulong)];
        internal void Number(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(_scratch, value);
            _hash.AppendData(_scratch);
        }
        internal void Integer(int value) => Number(unchecked((ulong)(long)value));
        internal void Flag(bool value) => Number(value ? 1UL : 0);
        internal void Guid(Guid value)
        {
            Span<byte> bytes = stackalloc byte[Limits.GuidBytes];
            if (!value.TryWriteBytes(bytes)) throw Errors.Create(ErrorCode.Code);
            _hash.AppendData(bytes);
        }
        internal CodeFingerprint Finish()
        {
            Span<byte> bytes = stackalloc byte[Limits.FingerprintBytes];
            if (_hash.GetHashAndReset(bytes) != bytes.Length) throw Errors.Create(ErrorCode.Code);
            return new(BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(ulong)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 2)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 3)..]));
        }
        public void Dispose() => _hash.Dispose();
    }

    internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
        return writer.Finish();
    }

    internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
        writer.Integer(dispatch.AddressBits); writer.Integer(dispatch.AlignmentShift);
        writer.Guid(region.Identity.Frontend);
        writer.Number(region.Identity.Revision);
        writer.Number(region.Identity.StateLayout);
        writer.Number(region.Identity.ServiceLayout);
        Location(region.Location);
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
        writer.Integer(region.Entries.Length);
        foreach (RegionEntry entry in region.Entries) { Location(entry.Location); writer.Integer(entry.Block); }
        writer.Integer(region.Types.Length);
        foreach (DataType type in region.Types) writer.Number((byte)type);
        writer.Integer(region.Fields.Length);
        foreach (StateField field in region.Fields)
        {
            writer.Integer(field.Id); writer.Integer(field.Offset); writer.Number((byte)field.Type);
        }
        writer.Integer(memory.Count);
        for (int i = 0; i < memory.Count; i++)
        {
            MemorySpaceSpec space = memory.Space(i);
            writer.Number(space.Id); writer.Integer(space.AddressBits); writer.Integer(space.PageShift);
        }
        writer.Integer(region.Accesses.Length);
        foreach (MemoryAccess access in region.Accesses)
        {
            writer.Number(access.Space); writer.Integer(access.Bytes); writer.Integer(access.Alignment);
            writer.Flag(access.BigEndian); writer.Flag(access.Signed);
            writer.Integer(access.ReadService); writer.Integer(access.WriteService);
        }
        writer.Integer(region.Exits.Length);
        foreach (ExitMap map in region.Exits)
        {
            Location(map.Location); writer.Flag(map.EffectCommitted);
            writer.Integer(map.Bindings.Length);
            foreach (StateBinding binding in map.Bindings) { writer.Integer(binding.Field); Value(binding.Value); }
            writer.Integer(map.LocationValues.Length);
            foreach (LocationBinding binding in map.LocationValues)
            { writer.Number((byte)binding.Field); Value(binding.Value); }
        }
        writer.Integer(region.Calls.Length);
        foreach (ServiceCallSite call in region.Calls)
        {
            writer.Integer(call.Service); writer.Integer(call.FaultExitMap); writer.Integer(call.SuccessExitMap);
            writer.Integer(call.Arguments.Length);
            foreach (Value argument in call.Arguments) Value(argument);
        }
        writer.Integer(services.Count);
        for (int i = 0; i < services.Count; i++)
        {
            ServiceDefinition service = services.Get(i);
            writer.Integer(service.Id); writer.Number(unchecked((ulong)(nuint)service.Address));
            writer.Flag(service.Result.HasValue);
            if (service.Result is { } result) writer.Number((byte)result);
            writer.Flag(service.WithContext); writer.Integer(service.Parameters.Length);
            foreach (DataType parameter in service.Parameters) writer.Number((byte)parameter);
            Fields(service.Effects.Reads); Fields(service.Effects.Writes);
            writer.Number((byte)service.Effects.Memory); writer.Number((byte)service.Effects.Timing);
            writer.Flag(service.Effects.MayExit); writer.Flag(service.Effects.ChangesFloatingEnvironment);
        }
        writer.Integer(region.Blocks.Length);
        foreach (IrBlock block in region.Blocks)
        {
            writer.Integer(block.Id); writer.Integer(block.Phis.Length);
            foreach (Phi phi in block.Phis)
            {
                Value(phi.Result); writer.Integer(phi.Inputs.Length);
                foreach (PhiInput input in phi.Inputs) { writer.Integer(input.Predecessor); Value(input.Value); }
            }
            writer.Integer(block.Instructions.Length);
            foreach (IrInstruction instruction in block.Instructions)
            {
                writer.Number((byte)instruction.Op); Value(instruction.Result);
                Value(instruction.A); Value(instruction.B); Value(instruction.C);
                writer.Number(instruction.Immediate); writer.Number(instruction.High); writer.Integer(instruction.Auxiliary);
            }
            Terminal end = block.Terminal;
            writer.Number((byte)end.Kind); writer.Integer(end.Taken); writer.Integer(end.NotTaken);
            Value(end.Condition); writer.Number((uint)end.Reason); writer.Integer(end.ExitMap);
        }
        return writer.Finish();

        void Value(Value value) { writer.Integer(value.Id); writer.Number((byte)value.Type); }
        void Location(TranslationLocation location)
        {
            writer.Number(location.Pc); writer.Number(location.Mode); writer.Number(location.Variant);
            writer.Number(location.MemoryView); writer.Number(location.Continuation);
        }
        void Fields(FieldSet fields)
        {
            writer.Flag(fields.All); writer.Integer(fields.Fields.Length);
            foreach (int field in fields.Fields) writer.Integer(field);
        }
    }
    internal sealed class PublishedImage : IDisposable
    {
        private CodeArena.CodeAllocation? _allocation;
        private readonly nint _address;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
        internal int SpillBytes { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref _allocation) is null, this);
                return _address;
            }
        }
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout,
            ReadOnlySpan<NativeEntry> entries)
        {
            _address = allocation.EntryAddress;
            _allocation = allocation;
            SpillBytes = spillBytes;
            Layout = layout;
            _entries = entries.ToArray();
        }
        public void Dispose()
            => Interlocked.Exchange(ref _allocation, null)?.Retire();
    }

    internal static PublishedImage PublishImage(CodeArena.ArenaOwner owner,
        NativeImage image, int spillBytes, ServiceSet? services)
    {
        if (image.Layout.Target != HostTarget.Current || spillBytes < 0)
            throw Errors.Create(ErrorCode.Target);
        var entryLocations = new HashSet<TranslationLocation>();
        foreach (NativeEntry entry in image.Entries)
            if ((uint)entry.Offset >= (uint)image.Bytes || !entryLocations.Add(entry.Location))
                throw Errors.Create(ErrorCode.Code);
        HostTarget target = image.Layout.Target;
        bool windows = target.System == HostSystem.Windows;
        bool registrationRequired = !windows || target.Architecture != HostArchitecture.X86;
        byte[] unwind = !windows ? [] : target.Architecture switch
        {
            HostArchitecture.X64 => WindowsUnwind.EncodeX64(image),
            HostArchitecture.Arm64 => WindowsArmUnwind.Encode(image),
            HostArchitecture.X86 => [],
            _ => throw Errors.Create(ErrorCode.Target)
        };
        int unwindOffset = HostAbi.Align(image.Bytes, UnwindEncoding.RecordAlignment);
        int bytes = unwind.Length != 0 ? checked(unwindOffset + unwind.Length) : image.Bytes;
        CodeArena.CodeAllocation allocation = owner.Allocate(bytes);
        try
        {
            allocation.ReserveResources((services is null ? 0 : 1) + (registrationRequired ? 1 : 0));
            if (services is not null)
            {
                ServiceSet.ServiceLease? lease = services.Retain();
                try { allocation.AttachResource(lease); lease = null; }
                finally { lease?.Dispose(); }
            }
            byte[] generated = image.Finish(allocation.Address);
            if (generated.Length != image.Bytes) throw Errors.Create(ErrorCode.Code);
            byte[] published;
            if (unwind.Length != 0)
            {
                published = new byte[bytes];
                generated.CopyTo(published, 0);
                unwind.CopyTo(published, unwindOffset);
            }
            else published = generated;
            allocation.Publish(published);
            IDisposable? registration = !registrationRequired ? null
                : !windows ? new DwarfUnwind.Registration(DwarfUnwind.Encode(image, (nuint)allocation.Address))
                : target.Architecture == HostArchitecture.X64
                    ? WindowsUnwind.Registration.RegisterX64(allocation.Address, image.Bytes, unwindOffset)
                    : new WindowsArmUnwind.Registration(allocation.Address, image.Bytes, unwindOffset);
            try
            {
                if (registration is not null) allocation.AttachResource(registration);
                registration = null;
            }
            finally { registration?.Dispose(); }
            allocation.SealResources();
            return new PublishedImage(allocation, spillBytes, image.Layout, image.Entries);
        }
        catch (Exception error)
        {
            try { allocation.Retire(); }
            catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
            throw;
        }
    }

    internal sealed class SharedCodeCache
    {
        internal sealed class Entry(CodeFingerprint fingerprint, PublishedImage code)
        {
            internal readonly CodeFingerprint Fingerprint = fingerprint;
            internal readonly PublishedImage Code = code;
            internal int References = 1;
        }
        private readonly object Gate = new();
        private readonly Dictionary<CodeFingerprint, Entry> Entries = [];

        internal CodeLease Acquire(CodeFingerprint fingerprint, Func<PublishedImage> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
                if (Entries.TryGetValue(fingerprint, out Entry? cached)) return Retain(cached);

            // Compilation, platform registration and losing-image disposal run outside Gate.
            PublishedImage? candidate = factory();
            CodeLease? result = null;
            try
            {
                lock (Gate)
                {
                    if (Entries.TryGetValue(fingerprint, out Entry? cached)) result = Retain(cached);
                    else
                    {
                        var entry = new Entry(fingerprint, candidate);
                        result = new CodeLease(this, entry);
                        Entries.Add(fingerprint, entry);
                        result.Commit();
                        candidate = null;
                    }
                }
                candidate?.Dispose(); candidate = null;
                return result;
            }
            catch (Exception error)
            {
                Exception failure = error;
                try { result?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                try { candidate?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                throw Errors.Wrap(failure);
            }
        }
        private CodeLease Retain(Entry entry)
        {
            int references = checked(entry.References + 1);
            var lease = new CodeLease(this, entry);
            entry.References = references;
            lease.Commit();
            return lease;
        }

        private void Release(Entry entry)
        {
            lock (Gate)
            {
                if (!Entries.TryGetValue(entry.Fingerprint, out Entry? current) || !ReferenceEquals(current, entry))
                    throw Errors.Create(ErrorCode.Code);
                if (--entry.References != 0) return;
                Entries.Remove(entry.Fingerprint);
            }
            entry.Code.Dispose();
        }

        internal sealed class CodeLease : IDisposable
        {
            private Entry? _entry;
            private bool _committed;
            private readonly SharedCodeCache _cache;
            internal CodeLease(SharedCodeCache cache, Entry entry)
            {
                _cache = cache;
                _entry = entry;
            }
            internal void Commit() => _committed = true;
            internal PublishedImage Code => Volatile.Read(ref _entry)?.Code
                ?? throw new ObjectDisposedException(nameof(CodeLease));
            ~CodeLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose()
            {
                ReleaseOnce();
                GC.SuppressFinalize(this);
            }
            private void ReleaseOnce()
            {
                Entry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null && _committed) _cache.Release(entry);
            }
        }
    }

}
