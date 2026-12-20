namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal abstract unsafe class PvrImGuiDriver : IDisposable
{
    private readonly Dictionary<nint, float> _aspectRatios = [];

    protected PvrImGuiDriver(PvrGraphicsModule module) => module.Overlay.Frontend?.UpdateStyle();

    internal virtual void Reset() => _aspectRatios.Clear();

    internal abstract void NewFrame();

    internal abstract void RenderDrawData(nint drawData, bool guiOpen);

    internal abstract void Present();

    internal virtual void SetFrameRendered()
    {
    }

    internal abstract nint GetTexture(string name);

    internal abstract nint UpdateTexture(string name, byte* data, int width, int height, bool nearestSampling);

    internal abstract void DeleteTexture(string name);

    internal nint UpdateTextureAndAspectRatio(string name, byte* data, int width, int height, bool nearestSampling)
    {
        nint textureId = UpdateTexture(name, data, width, height, nearestSampling);
        if (textureId != 0)
            _aspectRatios[textureId] = (float)width / height;
        return textureId;
    }

    internal float GetAspectRatio(nint textureId) => _aspectRatios.TryGetValue(textureId, out float ratio) ? ratio : 1f;

    internal void UpdateAspectRatio(nint textureId, float aspectRatio)
    {
        if (textureId != 0)
            _aspectRatios[textureId] = aspectRatio;
    }

    public abstract void Dispose();
}
