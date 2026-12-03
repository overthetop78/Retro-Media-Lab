using System.Buffers;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;

internal sealed class CpuVideoFrameProcessingResult(VideoFrame sourceFrame, VideoFrame? processedFrame, byte[]? bgra32Pixels,
    long configurationVersion, Exception? error, byte[]? rented = null) : IDisposable
{
    private byte[]? _rented = rented;
    internal VideoFrame SourceFrame { get; } = sourceFrame;
    internal VideoFrame? ProcessedFrame { get; } = processedFrame;
    internal byte[]? Bgra32Pixels { get; } = bgra32Pixels;
    internal long ConfigurationVersion { get; } = configurationVersion;
    internal Exception? Error { get; } = error;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _rented, null) is { } pixels)
            ArrayPool<byte>.Shared.Return(pixels);
    }
}

internal sealed class SoftwareVideoFrameProcessingWorker : IDisposable
{
    private readonly object _gate = new();
    private readonly IEmulationVideoProcessingPipeline _pipeline;
    private WorkItem? _pending;
    private Task? _processingTask;
    private bool _running;
    private bool _disposed;
    private bool _resetHistory;

    internal void ResetHistory()
    {
        lock (_gate) _resetHistory = true;
    }

    internal void Suspend()
    {
        lock (_gate)
        {
            _pending?.ReleasePixels();
            _pending = null;
            _resetHistory = true;
        }
    }

    internal SoftwareVideoFrameProcessingWorker(IEmulationVideoProcessingPipeline pipeline) => _pipeline = pipeline;

    internal void Submit(EmulationVideoProcessingConfiguration configuration, VideoFrame frame, EmulationVideoProcessingSize outputSize, long configurationVersion, Action<CpuVideoFrameProcessingResult> completed, VideoFrame? transientSource = null)
        => SubmitCore(configuration, frame, outputSize, configurationVersion, completed, transientSource, default);

    internal bool SubmitBorrowed(EmulationVideoProcessingConfiguration configuration, VideoFrame metadata,
        ReadOnlySpan<byte> pixels, EmulationVideoProcessingSize outputSize, long configurationVersion,
        Action<CpuVideoFrameProcessingResult> completed) =>
        SubmitCore(configuration, metadata, outputSize, configurationVersion, completed, metadata, pixels);

    private bool SubmitCore(EmulationVideoProcessingConfiguration configuration, VideoFrame frame,
        EmulationVideoProcessingSize outputSize, long configurationVersion, Action<CpuVideoFrameProcessingResult> completed,
        VideoFrame? transientSource, ReadOnlySpan<byte> borrowedPixels)
    {
        lock (_gate)
        {
            if (_disposed) return false;
            _pending?.ReleasePixels();
            _pending = null;
            _pending = new WorkItem(configuration, frame, outputSize, configurationVersion, completed, transientSource,
                borrowedPixels);
            if (_running) return true;
            _running = true;
            try
            {
                _processingTask = Task.Run(ProcessPending);
                return true;
            }
            catch
            {
                _pending.ReleasePixels();
                _pending = null;
                _running = false;
                throw;
            }
        }
    }

    public void Dispose()
    {
        Task? processingTask;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _pending?.ReleasePixels();
            _pending = null;
            processingTask = _processingTask;
        }
        try { processingTask?.GetAwaiter().GetResult(); }
        finally { _pipeline.Dispose(); }
    }

    private void ProcessPending()
    {
        while (true)
        {
            WorkItem? work;
            bool resetHistory;
            lock (_gate)
            {
                if (_disposed || _pending is null)
                {
                    _running = false;
                    return;
                }
                work = _pending;
                _pending = null;
                resetHistory = _resetHistory;
                _resetHistory = false;
            }

            CpuVideoFrameProcessingResult result;
            try
            {
                if (resetHistory) _pipeline.ResetTemporalHistory();
                var processed = _pipeline.Process(work.Configuration, work.Frame, new EmulationVideoProcessingSize(work.Frame.Width, work.Frame.Height), work.OutputSize);
                bool direct = EmulationVideoPixelFunctions.TryGetXrgbArray(processed, out var directPixels);
                byte[]? pixels = direct ? null : EmulationVideoPixelFunctions.ToBgra32(processed);
                result = new(work.Source, processed, pixels, work.ConfigurationVersion, null,
                    direct ? work.TransferPixels(directPixels.Array) : null);
            }
            catch (Exception error)
            {
                result = new(work.Source, null, null, work.ConfigurationVersion, error);
            }
            finally { work.ReleasePixels(); }

            lock (_gate)
            {
                if (_disposed)
                {
                    result.Dispose();
                    continue;
                }
            }
            try { work.Completed(result); }
            catch
            {
                WorkItem? pending;
                lock (_gate)
                {
                    _running = false;
                    pending = _pending;
                    _pending = null;
                }
                try { result.Dispose(); }
                finally { pending?.ReleasePixels(); }
                throw;
            }
        }
    }

    private sealed class WorkItem
    {
        private byte[]? _rented;

        internal WorkItem(EmulationVideoProcessingConfiguration configuration, VideoFrame frame,
            EmulationVideoProcessingSize outputSize, long version, Action<CpuVideoFrameProcessingResult> completed,
            VideoFrame? transientSource, ReadOnlySpan<byte> borrowedPixels)
        {
            Configuration = configuration;
            Source = transientSource ?? frame;
            OutputSize = outputSize;
            ConfigurationVersion = version;
            Completed = completed;
            if (transientSource is not null)
            {
                ReadOnlySpan<byte> source = borrowedPixels.IsEmpty ? frame.Pixels.Span : borrowedPixels;
                _rented = ArrayPool<byte>.Shared.Rent(source.Length);
                source.CopyTo(_rented);
                frame = frame with { Pixels = _rented.AsMemory(0, source.Length) };
            }
            Frame = frame;
        }

        internal EmulationVideoProcessingConfiguration Configuration { get; }
        internal VideoFrame Frame { get; }
        internal VideoFrame Source { get; }
        internal EmulationVideoProcessingSize OutputSize { get; }
        internal long ConfigurationVersion { get; }
        internal Action<CpuVideoFrameProcessingResult> Completed { get; }

        internal byte[]? TransferPixels(byte[]? output) =>
            _rented is not null && ReferenceEquals(output, _rented) ? Interlocked.Exchange(ref _rented, null) : null;

        internal void ReleasePixels()
        {
            if (Interlocked.Exchange(ref _rented, null) is { } pixels)
                ArrayPool<byte>.Shared.Return(pixels);
        }
    }
}
