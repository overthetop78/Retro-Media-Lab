
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class X64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX64Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX64Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX64Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }
}
