namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrNoRenderer(PvrGraphicsModule module, PvrDisplaySettings displaySettings) : PvrRenderBackend(module, displaySettings)
{
    private RenderContext? _renderContext;

    internal override bool Init() => true;

    internal override void Term()
    {
    }

    internal override void Process(TaContext context)
    {
        _renderContext = context.Rend;
        Module.Parser.Parse(Module, context, true);
    }

    internal override bool Render() => !_renderContext!.IsRtt;

    internal override void RenderFramebuffer(in PvrFramebufferInfo info)
    {
        _renderContext = null;
    }
}
