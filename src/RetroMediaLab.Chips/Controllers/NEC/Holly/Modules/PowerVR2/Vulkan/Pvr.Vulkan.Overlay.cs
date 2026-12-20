using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed unsafe partial class PvrVulkanOverlay
{
    public void Dispose() => Term();

    internal void Init(PvrVulkanQuadPipeline pipeline)
    {
        _pipeline = pipeline;
        for (int i = 0; i < _drawers.Length; i++)
        {
            _drawers[i]?.Dispose();
            _drawers[i] = new PvrVulkanQuadDrawer(_context);
            _drawers[i]!.Init(pipeline);
        }
        _crosshairDrawer?.Dispose();
        _crosshairDrawer = new PvrVulkanQuadDrawer(_context);
        _crosshairDrawer.Init(pipeline);
    }

    internal void Term()
    {
        try
        {
            foreach (var buffer in _commandBuffers)
                buffer?.Dispose();
        }
        finally
        {
            _commandBuffers.Clear();
            try
            {
                for (int i = 0; i < _drawers.Length; i++)
                {
                    _drawers[i]?.Dispose();
                    _drawers[i] = null;
                }
                _crosshairDrawer?.Dispose();
                _crosshairDrawer = null;
            }
            finally
            {
                _crosshairTexture?.Dispose();
                _crosshairTexture = null;
            }
        }
    }

    private PvrVulkanTexture CreateTexture(CommandBuffer commandBuffer, int width, int height, byte* data)
    {
        var texture = new PvrVulkanTexture(_context) { TextureType = PvrTextureType._8888 };
        bool initialized = false;
        try
        {
            texture.SetCommandBuffer(commandBuffer);
            texture.UploadToGpu(width, height, data, false);
            texture.SetCommandBuffer(default);
            initialized = true;
            return texture;
        }
        finally
        {
            if (!initialized)
                texture.Dispose();
        }
    }

    internal void Prepare(CommandBuffer commandBuffer, bool crosshair)
    {
        if (crosshair && _crosshairTexture == null)
        {
            fixed (uint* data = PvrOsd.GetCrosshairTextureData())
                _crosshairTexture = CreateTexture(commandBuffer, 16, 16, (byte*)data);
        }
    }

    internal CommandBuffer Prepare(CommandPool commandPool, bool crosshair)
    {
        PvrVulkanContext context = _context;
        int count = (int)context.GetSwapChainSize();
        while (_commandBuffers.Count > count)
        {
            _commandBuffers[^1]?.Dispose();
            _commandBuffers.RemoveAt(_commandBuffers.Count - 1);
        }
        while (_commandBuffers.Count < count)
            _commandBuffers.Add(null);
        int index = (int)context.GetCurrentImageIndex();
        _commandBuffers[index]?.Dispose();
        _commandBuffers[index] = context.GetDevice().AllocateCommandBufferUnique(commandPool, CommandBufferLevel.Primary);
        CommandBuffer buffer = _commandBuffers[index]!.Handle;
        PvrVk.Begin(buffer, CommandBufferUsageFlags.OneTimeSubmitBit);
        Prepare(buffer, crosshair);
        PvrVk.End(buffer);
        return buffer;
    }

    internal void Draw(CommandBuffer commandBuffer, Extent2D viewport, float scaling, bool crosshair)
    {
        PvrVulkanQuadVertex* vertices = stackalloc PvrVulkanQuadVertex[4]
        {
            new(-1f, -1f, 0f, 0f, 1f), new( 1f, -1f, 0f, 1f, 1f),
            new(-1f,  1f, 0f, 0f, 0f), new( 1f,  1f, 0f, 1f, 0f)
        };
        Vk api = _context.Api;
        if (crosshair)
        {
            _pipeline!.BindPipeline(commandBuffer);
            bool imageViewBound = false;
            float* color = stackalloc float[4];
            for (int i = 0; i < _context.Module.CrosshairColor.Length; i++)
            {
                if (!PvrOsd.CrosshairNeeded(_context.Module, i))
                    continue;
                (float x, float y) = PvrOsd.GetCrosshairPosition(_context.Module, _context.DisplaySettings, i);
                float width = _context.Module.CrosshairSize * scaling;
                float height = _context.Module.CrosshairSize * scaling;
                x -= width / 2;
                y -= height / 2;
                var view = new Viewport(x, y, width, height, 0f, 1f);
                var scissor = new Rect2D(new Offset2D((int)Math.Max(0f, x), (int)Math.Max(0f, y)),
                    new Extent2D((uint)width, (uint)height));
                api.CmdSetViewport(commandBuffer, 0, 1, &view);
                api.CmdSetScissor(commandBuffer, 0, 1, &scissor);
                uint packed = _context.Module.CrosshairColor[i];
                color[0] = (packed & 0xff) / 255f;
                color[1] = ((packed >> 8) & 0xff) / 255f;
                color[2] = ((packed >> 16) & 0xff) / 255f;
                color[3] = ((packed >> 24) & 0xff) / 255f;
                _crosshairDrawer!.Draw(commandBuffer, imageViewBound ? default : _crosshairTexture!.GetImageView(), vertices, true, color);
                imageViewBound = true;
            }
        }
    }
}
