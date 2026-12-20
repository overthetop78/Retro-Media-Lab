using VkRenderPass = Silk.NET.Vulkan.RenderPass;
using System.Runtime.InteropServices;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Semaphore = Silk.NET.Vulkan.Semaphore;
using VkBuffer = Silk.NET.Vulkan.Buffer;
using VkFence = Silk.NET.Vulkan.Fence;
using VkPipeline = Silk.NET.Vulkan.Pipeline;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal readonly record struct PvrVulkanDescriptorWrite(
    DescriptorSet Set, uint Binding, uint ArrayElement, DescriptorType Type,
    DescriptorImageInfo? Image, DescriptorBufferInfo? Buffer);

internal readonly record struct PvrVulkanPolySetKey(byte Mask, ulong Sampler0, ulong View0, ulong Sampler1,
    ulong View1, ulong VertexBuffer, ulong VertexOffset, ulong VertexRange,
    ulong LightBuffer, ulong LightOffset, ulong LightRange)
{
    internal static PvrVulkanPolySetKey Create(bool modifier, DescriptorImageInfo? image0,
        DescriptorImageInfo? image1, DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
    {
        byte mask = (byte)((modifier ? 16 : 0) | (image0.HasValue ? 1 : 0) | (image1.HasValue ? 2 : 0)
            | (vertex.HasValue ? 4 : 0) | (light.HasValue ? 8 : 0));
        return new(mask, image0?.Sampler.Handle ?? 0, image0?.ImageView.Handle ?? 0,
            image1?.Sampler.Handle ?? 0, image1?.ImageView.Handle ?? 0,
            vertex?.Buffer.Handle ?? 0, vertex?.Offset ?? 0, vertex?.Range ?? 0,
            light?.Buffer.Handle ?? 0, light?.Offset ?? 0, light?.Range ?? 0);
    }
}

internal sealed unsafe class PvrVulkanDevice(Device handle) : IDisposable
{
    internal Device Handle { get; private set; } = handle;
    private static Vk Api => PvrVk.Api;
    private KhrSwapchain? _swapchainApi;
    internal KhrSwapchain SwapchainApi => _swapchainApi!;

    internal void InitSwapchain(Silk.NET.Vulkan.Instance instance)
    {
        if (!Api.TryGetDeviceExtension(instance, Handle, out _swapchainApi) || _swapchainApi is null)
            throw new PvrVulkanException(Result.ErrorExtensionNotPresent, "VK_KHR_swapchain");
    }


    public static implicit operator Device(PvrVulkanDevice device) => device.Handle;

    public void Dispose()
    {
        if (Handle.Handle == 0)
            return;

        try
        {
            Api.DestroyDevice(Handle, null);
        }
        finally
        {
            try
            {
                _swapchainApi?.Dispose();
            }
            finally
            {
                _swapchainApi = null;
                Handle = default;
            }
        }
    }

    internal Queue GetQueue(uint familyIndex, uint index)
    {
        Api.GetDeviceQueue(Handle, familyIndex, index, out Queue queue);
        return queue;
    }

    internal Result WaitForFences(ReadOnlySpan<VkFence> fences, bool waitAll, ulong timeout)
    {
        fixed (VkFence* pointer = fences)
            return Api.WaitForFences(Handle, (uint)fences.Length, pointer, waitAll, timeout);
    }

    internal void ResetFences(ReadOnlySpan<VkFence> fences)
    {
        fixed (VkFence* pointer = fences)
            PvrVk.ResultCheck(Api.ResetFences(Handle, (uint)fences.Length, pointer), nameof(ResetFences));
    }

    internal void WaitIdle() => PvrVk.ResultCheck(Api.DeviceWaitIdle(Handle), nameof(WaitIdle));

    internal PvrVulkanOwned<CommandPool> CreateCommandPoolUnique(CommandPoolCreateFlags flags, uint familyIndex)
    {
        CommandPoolCreateInfo info = new()
        {
            SType = StructureType.CommandPoolCreateInfo,
            Flags = flags,
            QueueFamilyIndex = familyIndex
        };
        return CreateCommandPoolUnique(info);
    }

    internal void ResetCommandPool(CommandPool pool, CommandPoolResetFlags flags)
        => PvrVk.ResultCheck(Api.ResetCommandPool(Handle, pool, flags), nameof(ResetCommandPool));

    internal PvrVulkanOwned<CommandBuffer> AllocateCommandBufferUnique(CommandPool pool, CommandBufferLevel level)
    {
        CommandBufferAllocateInfo info = new()
        {
            SType = StructureType.CommandBufferAllocateInfo,
            CommandPool = pool,
            Level = level,
            CommandBufferCount = 1
        };
        PvrVk.ResultCheck(Api.AllocateCommandBuffers(Handle, &info, out CommandBuffer buffer), "AllocateCommandBuffers");
        return new(buffer, value => Api.FreeCommandBuffers(Handle, pool, 1, &value));
    }

    internal PvrVulkanOwned<DescriptorPool> CreateDescriptorPoolUnique(
        DescriptorPoolCreateFlags flags, uint maxSets, ReadOnlySpan<DescriptorPoolSize> poolSizes)
    {
        fixed (DescriptorPoolSize* sizes = poolSizes)
        {
            DescriptorPoolCreateInfo info = new()
            {
                SType = StructureType.DescriptorPoolCreateInfo,
                Flags = flags,
                MaxSets = maxSets,
                PoolSizeCount = (uint)poolSizes.Length,
                PPoolSizes = sizes
            };
            return CreateDescriptorPoolUnique(info);
        }
    }

    internal PvrVulkanOwned<DescriptorSetLayout> CreateDescriptorSetLayoutUnique(ReadOnlySpan<DescriptorSetLayoutBinding> bindings)
    {
        fixed (DescriptorSetLayoutBinding* pointer = bindings)
        {
            DescriptorSetLayoutCreateInfo info = new()
            {
                SType = StructureType.DescriptorSetLayoutCreateInfo,
                BindingCount = (uint)bindings.Length,
                PBindings = pointer
            };
            return CreateDescriptorSetLayoutUnique(info);
        }
    }

    internal PvrVulkanOwned<DescriptorSet>[] AllocateDescriptorSetsUnique(DescriptorPool pool, ReadOnlySpan<DescriptorSetLayout> layouts)
    {
        var sets = new DescriptorSet[layouts.Length];
        fixed (DescriptorSetLayout* layoutPointer = layouts)
        fixed (DescriptorSet* setPointer = sets)
        {
            DescriptorSetAllocateInfo info = new()
            {
                SType = StructureType.DescriptorSetAllocateInfo,
                DescriptorPool = pool,
                DescriptorSetCount = (uint)layouts.Length,
                PSetLayouts = layoutPointer
            };
            PvrVk.ResultCheck(Api.AllocateDescriptorSets(Handle, &info, setPointer), "AllocateDescriptorSets");
        }
        return Array.ConvertAll(sets, set => new PvrVulkanOwned<DescriptorSet>(set, value =>
            PvrVk.ResultCheck(Api.FreeDescriptorSets(Handle, pool, 1, &value), "FreeDescriptorSets")));
    }

    internal void WritePolySet(DescriptorSet set, DescriptorImageInfo? image0, DescriptorImageInfo? image1,
        DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
    {
        Span<PvrVulkanDescriptorWrite> writes = stackalloc PvrVulkanDescriptorWrite[4];
        int count = 0;
        if (image0.HasValue)
            writes[count++] = new(set, 0, 0, DescriptorType.CombinedImageSampler, image0, null);
        if (image1.HasValue)
            writes[count++] = new(set, 1, 0, DescriptorType.CombinedImageSampler, image1, null);
        if (vertex.HasValue)
            writes[count++] = new(set, 2, 0, DescriptorType.UniformBuffer, null, vertex);
        if (light.HasValue)
            writes[count++] = new(set, 3, 0, DescriptorType.UniformBuffer, null, light);
        UpdateDescriptorSets(writes[..count]);
    }

    internal void UpdateDescriptorSets(ReadOnlySpan<PvrVulkanDescriptorWrite> updates)
    {
        if (updates.IsEmpty)
            return;

        if (updates.Length != 1)
        {
            UpdateDescriptorSetBatch(updates);
            return;
        }

        ref readonly PvrVulkanDescriptorWrite update = ref updates[0];
        if (update.Image is null && update.Buffer is null)
            throw new ArgumentException("A descriptor write requires image or buffer information.", nameof(updates));
        DescriptorImageInfo image = default;
        DescriptorBufferInfo buffer = default;
        WriteDescriptorSet write = new()
        {
            SType = StructureType.WriteDescriptorSet,
            DstSet = update.Set,
            DstBinding = update.Binding,
            DstArrayElement = update.ArrayElement,
            DescriptorCount = 1,
            DescriptorType = update.Type
        };
        if (update.Image is { } imageInfo)
        {
            image = imageInfo;
            write.PImageInfo = &image;
        }
        else if (update.Buffer is { } bufferInfo)
        {
            buffer = bufferInfo;
            write.PBufferInfo = &buffer;
        }
        Api.UpdateDescriptorSets(Handle, 1, &write, 0, null);
    }

    private void UpdateDescriptorSetBatch(ReadOnlySpan<PvrVulkanDescriptorWrite> updates)
    {
        const int stackLimit = 16;
        bool useStack = updates.Length <= stackLimit;
        Span<WriteDescriptorSet> writes = useStack
            ? stackalloc WriteDescriptorSet[updates.Length] : new WriteDescriptorSet[updates.Length];
        Span<DescriptorImageInfo> images = useStack
            ? stackalloc DescriptorImageInfo[updates.Length] : new DescriptorImageInfo[updates.Length];
        Span<DescriptorBufferInfo> buffers = useStack
            ? stackalloc DescriptorBufferInfo[updates.Length] : new DescriptorBufferInfo[updates.Length];
        fixed (WriteDescriptorSet* writePointer = writes)
        fixed (DescriptorImageInfo* imagePointer = images)
        fixed (DescriptorBufferInfo* bufferPointer = buffers)
        {
            for (int i = 0; i < updates.Length; i++)
            {
                ref readonly PvrVulkanDescriptorWrite update = ref updates[i];
                if (update.Image is null && update.Buffer is null)
                    throw new ArgumentException("A descriptor write requires image or buffer information.", nameof(updates));
                WriteDescriptorSet write = new()
                {
                    SType = StructureType.WriteDescriptorSet,
                    DstSet = update.Set,
                    DstBinding = update.Binding,
                    DstArrayElement = update.ArrayElement,
                    DescriptorCount = 1,
                    DescriptorType = update.Type
                };
                if (update.Image is { } image)
                {
                    images[i] = image;
                    write.PImageInfo = imagePointer + i;
                }
                else if (update.Buffer is { } buffer)
                {
                    buffers[i] = buffer;
                    write.PBufferInfo = bufferPointer + i;
                }
                writes[i] = write;
            }
            Api.UpdateDescriptorSets(Handle, (uint)writes.Length, writePointer, 0, null);
        }
    }

    internal PvrVulkanOwned<PipelineLayout> CreatePipelineLayoutUnique(
        ReadOnlySpan<DescriptorSetLayout> layouts, ReadOnlySpan<PushConstantRange> pushConstants)
    {
        fixed (DescriptorSetLayout* layoutPointer = layouts)
        fixed (PushConstantRange* constantPointer = pushConstants)
        {
            PipelineLayoutCreateInfo info = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = (uint)layouts.Length,
                PSetLayouts = layoutPointer,
                PushConstantRangeCount = (uint)pushConstants.Length,
                PPushConstantRanges = constantPointer
            };
            return CreatePipelineLayoutUnique(info);
        }
    }

    internal PvrVulkanOwned<PipelineCache> CreatePipelineCacheUnique(ReadOnlySpan<byte> data)
    {
        fixed (byte* pointer = data)
        {
            PipelineCacheCreateInfo info = new()
            {
                SType = StructureType.PipelineCacheCreateInfo,
                InitialDataSize = (nuint)data.Length,
                PInitialData = pointer
            };
            return CreatePipelineCacheUnique(info);
        }
    }

    internal byte[] GetPipelineCacheData(PipelineCache cache)
    {
        nuint size = 0;
        PvrVk.ResultCheck(Api.GetPipelineCacheData(Handle, cache, &size, null), nameof(GetPipelineCacheData));
        if (size == 0)
            return [];

        byte[] data = new byte[checked((int)size)];
        fixed (byte* pointer = data)
            PvrVk.ResultCheck(Api.GetPipelineCacheData(Handle, cache, &size, pointer), nameof(GetPipelineCacheData));
        if ((nuint)data.Length != size)
            Array.Resize(ref data, checked((int)size));
        return data;
    }

    internal PvrVulkanOwned<VkPipeline> CreateGraphicsPipelineUnique(PipelineCache cache, GraphicsPipelineCreateInfo info)
    {
        VkPipeline pipeline = default;
        Result result = Api.CreateGraphicsPipelines(Handle, cache, 1, &info, null, &pipeline);
        if (result != Result.Success)
        {
            if (pipeline.Handle != 0)
                Api.DestroyPipeline(Handle, pipeline, null);
            PvrVk.ResultCheck(result, "CreateGraphicsPipelines");
        }
        return new(pipeline, value => Api.DestroyPipeline(Handle, value, null));
    }

    internal PvrVulkanOwned<ShaderModule> CreateShaderModuleUnique(List<uint> spirv)
    {
        fixed (uint* pointer = CollectionsMarshal.AsSpan(spirv))
        {
            ShaderModuleCreateInfo info = new()
            {
                SType = StructureType.ShaderModuleCreateInfo,
                CodeSize = (nuint)spirv.Count * sizeof(uint),
                PCode = pointer
            };
            return CreateShaderModuleUnique(info);
        }
    }

    internal PvrVulkanOwned<Framebuffer> CreateFramebufferUnique(
        VkRenderPass renderPass, ReadOnlySpan<ImageView> attachments, uint width, uint height, uint layers)
    {
        fixed (ImageView* pointer = attachments)
        {
            FramebufferCreateInfo info = new()
            {
                SType = StructureType.FramebufferCreateInfo,
                RenderPass = renderPass,
                AttachmentCount = (uint)attachments.Length,
                PAttachments = pointer,
                Width = width,
                Height = height,
                Layers = layers
            };
            return CreateFramebufferUnique(info);
        }
    }

    internal PvrVulkanOwned<VkFence> CreateFenceUnique(FenceCreateFlags flags)
    {
        FenceCreateInfo info = new() { SType = StructureType.FenceCreateInfo, Flags = flags };
        return CreateFenceUnique(info);
    }

    internal PvrVulkanOwned<Semaphore> CreateSemaphoreUnique()
    {
        SemaphoreCreateInfo info = new() { SType = StructureType.SemaphoreCreateInfo };
        return CreateSemaphoreUnique(info);
    }

    internal PvrVulkanOwned<SwapchainKHR> CreateSwapchainUnique(SwapchainCreateInfoKHR info)
    {
        PvrVk.ResultCheck(SwapchainApi.CreateSwapchain(Handle, &info, null, out SwapchainKHR swapchain), "CreateSwapchain");
        return new(swapchain, value => SwapchainApi.DestroySwapchain(Handle, value, null));
    }

    internal Result AcquireNextImage(SwapchainKHR swapchain, ulong timeout, Semaphore semaphore, VkFence fence, out uint index)
        {
        uint acquiredIndex = 0;
        Result result = SwapchainApi.AcquireNextImage(Handle, swapchain, timeout, semaphore, fence, &acquiredIndex);
        index = acquiredIndex;
        return result;
    }

    internal Image[] GetSwapchainImages(SwapchainKHR swapchain)
    {
        uint count = 0;
        Image[] images;
        Result result;
        do
        {
            PvrVk.ResultCheck(SwapchainApi.GetSwapchainImages(Handle, swapchain, &count, null), nameof(GetSwapchainImages));
            images = new Image[count];
            fixed (Image* pointer = images)
                result = SwapchainApi.GetSwapchainImages(Handle, swapchain, &count, pointer);
        }
        while (result == Result.Incomplete);

        PvrVk.ResultCheck(result, nameof(GetSwapchainImages));
        if (count != images.Length)
            Array.Resize(ref images, checked((int)count));
        return images;
    }

    internal MemoryRequirements GetImageMemoryRequirements(Image image)
    {
        Api.GetImageMemoryRequirements(Handle, image, out MemoryRequirements requirements);
        return requirements;
    }

    internal SubresourceLayout GetImageSubresourceLayout(Image image, ImageSubresource subresource)
    {
        Api.GetImageSubresourceLayout(Handle, image, &subresource, out SubresourceLayout layout);
        return layout;
    }

    internal PvrVulkanOwned<DeviceMemory> AllocateMemoryUnique(ulong size, uint memoryType)
    {
        MemoryAllocateInfo info = new()
        {
            SType = StructureType.MemoryAllocateInfo,
            AllocationSize = size,
            MemoryTypeIndex = memoryType
        };
        PvrVk.ResultCheck(Api.AllocateMemory(Handle, &info, null, out DeviceMemory memory), "AllocateMemory");
        return new(memory, value => Api.FreeMemory(Handle, value, null));
    }

    internal void BindImageMemory(Image image, DeviceMemory memory, ulong offset)
        => PvrVk.ResultCheck(Api.BindImageMemory(Handle, image, memory, offset), nameof(BindImageMemory));

    internal void* MapMemory(DeviceMemory memory, ulong offset, ulong size)
    {
        void* data;
        PvrVk.ResultCheck(Api.MapMemory(Handle, memory, offset, size, 0, &data), nameof(MapMemory));
        return data;
    }

    internal void UnmapMemory(DeviceMemory memory) => Api.UnmapMemory(Handle, memory);

    internal PvrVulkanOwned<VkBuffer> CreateBufferUnique(BufferCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateBuffer(Handle, &info, null, out VkBuffer handle), "CreateBuffer");
        return new(handle, value => Api.DestroyBuffer(Handle, value, null));
    }

    internal PvrVulkanOwned<Image> CreateImageUnique(ImageCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateImage(Handle, &info, null, out Image handle), "CreateImage");
        return new(handle, value => Api.DestroyImage(Handle, value, null));
    }

    internal PvrVulkanOwned<ImageView> CreateImageViewUnique(ImageViewCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateImageView(Handle, &info, null, out ImageView handle), "CreateImageView");
        return new(handle, value => Api.DestroyImageView(Handle, value, null));
    }

    internal PvrVulkanOwned<Sampler> CreateSamplerUnique(SamplerCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateSampler(Handle, &info, null, out Sampler handle), "CreateSampler");
        return new(handle, value => Api.DestroySampler(Handle, value, null));
    }

    internal PvrVulkanOwned<VkRenderPass> CreateRenderPassUnique(RenderPassCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateRenderPass(Handle, &info, null, out VkRenderPass handle), "CreateRenderPass");
        return new(handle, value => Api.DestroyRenderPass(Handle, value, null));
    }

    private PvrVulkanOwned<Semaphore> CreateSemaphoreUnique(SemaphoreCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateSemaphore(Handle, &info, null, out Semaphore handle), "CreateSemaphore");
        return new(handle, value => Api.DestroySemaphore(Handle, value, null));
    }

    private PvrVulkanOwned<Framebuffer> CreateFramebufferUnique(FramebufferCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateFramebuffer(Handle, &info, null, out Framebuffer handle), "CreateFramebuffer");
        return new(handle, value => Api.DestroyFramebuffer(Handle, value, null));
    }

    private PvrVulkanOwned<VkFence> CreateFenceUnique(FenceCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateFence(Handle, &info, null, out VkFence handle), "CreateFence");
        return new(handle, value => Api.DestroyFence(Handle, value, null));
    }

    private PvrVulkanOwned<CommandPool> CreateCommandPoolUnique(CommandPoolCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateCommandPool(Handle, &info, null, out CommandPool handle), "CreateCommandPool");
        return new(handle, value => Api.DestroyCommandPool(Handle, value, null));
    }

    private PvrVulkanOwned<PipelineLayout> CreatePipelineLayoutUnique(PipelineLayoutCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreatePipelineLayout(Handle, &info, null, out PipelineLayout handle), "CreatePipelineLayout");
        return new(handle, value => Api.DestroyPipelineLayout(Handle, value, null));
    }

    private PvrVulkanOwned<DescriptorPool> CreateDescriptorPoolUnique(DescriptorPoolCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateDescriptorPool(Handle, &info, null, out DescriptorPool handle), "CreateDescriptorPool");
        return new(handle, value => Api.DestroyDescriptorPool(Handle, value, null));
    }

    private PvrVulkanOwned<DescriptorSetLayout> CreateDescriptorSetLayoutUnique(DescriptorSetLayoutCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateDescriptorSetLayout(Handle, &info, null, out DescriptorSetLayout handle), "CreateDescriptorSetLayout");
        return new(handle, value => Api.DestroyDescriptorSetLayout(Handle, value, null));
    }

    private PvrVulkanOwned<PipelineCache> CreatePipelineCacheUnique(PipelineCacheCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreatePipelineCache(Handle, &info, null, out PipelineCache handle), "CreatePipelineCache");
        return new(handle, value => Api.DestroyPipelineCache(Handle, value, null));
    }

    private PvrVulkanOwned<ShaderModule> CreateShaderModuleUnique(ShaderModuleCreateInfo info)
    {
        PvrVk.ResultCheck(Api.CreateShaderModule(Handle, &info, null, out ShaderModule handle), "CreateShaderModule");
        return new(handle, value => Api.DestroyShaderModule(Handle, value, null));
    }
}
