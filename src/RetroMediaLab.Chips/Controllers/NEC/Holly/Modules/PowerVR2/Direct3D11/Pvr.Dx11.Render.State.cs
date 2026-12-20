using SharpGen.Runtime;
using Vortice.Direct3D11;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;

internal sealed partial class PvrDx11DepthStencilStates
{
    private readonly PvrDx11Context _context;

    internal PvrDx11DepthStencilStates(PvrDx11Context context) => _context = context;

    private Result CreateDepthStencilState(in DepthStencilDescription desc, out ID3D11DepthStencilState? state)
    {
        return _context.Device.CreateDepthStencilState(desc, out state);
    }
}

internal sealed partial class PvrDx11BlendStates
{
    private readonly PvrDx11Context _context;

    internal PvrDx11BlendStates(PvrDx11Context context) => _context = context;

    private Result CreateBlendState(in BlendDescription desc, out ID3D11BlendState? state)
    {
        return _context.Device.CreateBlendState(desc, out state);
    }
}
