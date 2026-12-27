
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class X86Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X86Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X86)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX86Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX86Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX86Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }
}
