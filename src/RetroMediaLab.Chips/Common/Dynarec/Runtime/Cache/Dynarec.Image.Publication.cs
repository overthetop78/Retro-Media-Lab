using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
            HostArchitecture.X64 => WindowsX64Unwind.EncodeX64(image),
            HostArchitecture.Arm64 => WindowsArm64Unwind.Encode(image),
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
                    ? WindowsX64Unwind.Registration.RegisterX64(allocation.Address, image.Bytes, unwindOffset)
                    : new WindowsArm64Unwind.Registration(allocation.Address, image.Bytes, unwindOffset);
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
}
