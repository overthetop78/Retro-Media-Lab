using RetroMediaLab.VideoPresentation.Windows.Presenters.Emulation.Machine;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;
using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.App.Views.Controls.Emulation.Machine;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Tests.Emulation.Video;
using RetroMediaLab.VideoPresentation.Contracts;
using RetroMediaLab.VideoPresentation.Enums;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

[Collection("WPF")]
public sealed class HiddenMachineRenderingTests(StaExecutionScenarios sta)
{
    [Fact]
    public void EveryCleanupRunsAndTheFirstFailureIsPreserved()
    {
        var releases = new List<int>();
        var first = new InvalidOperationException("First cleanup failure");
        var observed = Assert.Throws<InvalidOperationException>(() => EmulationVideoCleanupFunctions.RunAll(
            () => { releases.Add(1); throw first; },
            () => { releases.Add(2); throw new ArgumentException("Another cleanup failure"); },
            () => releases.Add(3)));
        Assert.Same(first, observed);
        Assert.Equal(new[] { 1, 2, 3 }, releases);
    }

    [Fact]
    public void MissingAndFailedResourcesDoNotPreventLaterDisposal()
    {
        var releases = new List<int>();
        Assert.Throws<InvalidOperationException>(() => EmulationVideoCleanupFunctions.DisposeAll(
            [null, new CleanupResource(() => { releases.Add(1); throw new InvalidOperationException(); }), new CleanupResource(() => releases.Add(2))]));
        Assert.Equal(new[] { 1, 2 }, releases);
    }

    private sealed class CleanupResource(Action release) : IDisposable
    {
        public void Dispose() => release();
    }

    [Fact]
    public void TemporalResetClearsDisplayPersistenceFromBeforeSuspension()
    {
        using var pipeline = new RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing.SoftwareEmulationVideoProcessingPipeline();
        using var fresh = new RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing.SoftwareEmulationVideoProcessingPipeline();
        var settings = new EmulationVideoProcessingConfiguration
        {
            DisplayTechnology = EmulationVideoDisplayTechnology.FixedPixel,
            FixedPixel = new(PersistenceIntensity: 100)
        };
        var old = new VideoFrame(new byte[] { 0, 0, 255, 255, 0, 0, 255, 255 }, 1, 2, 4, EmulationPixelFormat.Xrgb8888, 0.5f, 1, TimeSpan.Zero);
        var current = old with { Pixels = new byte[] { 255, 0, 0, 255, 255, 0, 0, 255 },
            Sequence = 100, Timestamp = TimeSpan.FromSeconds(2) };
        pipeline.Process(settings, old, new(1, 2), new(1, 2));
        pipeline.ResetTemporalHistory();
        Assert.Equal(fresh.Process(settings, current, new(1, 2), new(1, 2)).Pixels.ToArray(), pipeline.Process(settings, current, new(1, 2), new(1, 2)).Pixels.ToArray());
    }

    private sealed class BlockingPipeline : IEmulationVideoProcessingPipeline
    {
        internal readonly ManualResetEventSlim Entered = new();
        internal readonly ManualResetEventSlim Release = new();
        internal readonly ConcurrentQueue<(long Sequence, int Resets)> Processed = new();
        private int _resets;
        internal bool BlockEveryFrame;
        public EmulationVideoRenderer Renderer => EmulationVideoRenderer.Wpf;
        public VideoFrame Process(EmulationVideoProcessingConfiguration configuration, VideoFrame frame, EmulationVideoProcessingSize sourceSize, EmulationVideoProcessingSize outputSize)
        {
            if (frame.Sequence == 1 || BlockEveryFrame) { Entered.Set(); Assert.True(Release.Wait(TimeSpan.FromSeconds(5))); }
            Processed.Enqueue((frame.Sequence, _resets));
            return frame;
        }
        public void ResetTemporalHistory() => _resets++;
        public void Dispose() { }
    }

    [Fact]
    public async Task SoftwareWorkerPublishesCompletedFrameWhileNewerFrameWaits()
    {
        var pipeline = new BlockingPipeline();
        var worker = new SoftwareVideoFrameProcessingWorker(pipeline);
        var completed = new ConcurrentQueue<long>();
        void Complete(CpuVideoFrameProcessingResult result)
        {
            using (result)
            {
                Assert.Null(result.Error);
                completed.Enqueue(result.ProcessedFrame!.Sequence);
            }
        }
        try
        {
            worker.Submit(new(), Frame(1), new(1, 1), 0, Complete);
            await Until(() => pipeline.Entered.IsSet);
            worker.Submit(new(), Frame(2), new(1, 1), 0, Complete);
            pipeline.Release.Set();
            await Until(() => completed.Count == 2);
            Assert.Equal(new long[] { 1, 2 }, completed.ToArray());
            // Keep a newer request pending while each controlled frame completes.
            // Pending requests may be replaced; completed results must still be published.
            pipeline.BlockEveryFrame = true;
            for (int round = 0; round < 64; round++)
            {
                pipeline.Release.Reset();
                pipeline.Entered.Reset();
                long first = 3 + round * 3;
                worker.Submit(new(), Frame(first), new(1, 1), 0, Complete);
                await Until(() => pipeline.Entered.IsSet);
                worker.Submit(new(), Frame(first + 1), new(1, 1), 0, Complete);
                worker.Submit(new(), Frame(first + 2), new(1, 1), 0, Complete);
                pipeline.Release.Set();
                await Until(() => completed.Count == 2 + (round + 1) * 2);
                Assert.Equal(new[] { first, first + 2 }, completed.ToArray()[^2..]);
            }
        }
        finally
        {
            pipeline.Release.Set();
            try { worker.Dispose(); }
            finally
            {
                pipeline.Entered.Dispose();
                pipeline.Release.Dispose();
            }
        }
    }

    [Fact]
    public async Task SoftwareWorkerDropsPendingFrameAndResetsBeforeResuming()
    {
        var pipeline = new BlockingPipeline();
        using var worker = new RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing.SoftwareVideoFrameProcessingWorker(pipeline);
        var completed = new TaskCompletionSource<CpuVideoFrameProcessingResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            worker.Submit(new(), Frame(1), new(1, 1), 0, _ => { });
            await Until(() => pipeline.Entered.IsSet);
            var dropped = Frame(2);
            worker.Submit(new(), dropped, new(1, 1), 0, _ => { }, dropped);
            worker.Suspend();
            var field = Frame(3);
            byte[] reused = [54, 123, 200, 255];
            worker.Submit(new(), field with { Pixels = reused }, new(1, 1), 1, result =>
            {
                if (result.Error is not null) completed.TrySetException(result.Error);
                else completed.TrySetResult(result);
            }, field);
            reused.AsSpan().Fill(0);
            pipeline.Release.Set();
            using var result = await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Same(field, result.SourceFrame);
            Assert.Equal(new byte[] { 54, 123, 200, 255 }, result.ProcessedFrame!.Pixels.ToArray());
            Assert.Equal(new[] { (1L, 0), (3L, 1) }, pipeline.Processed.ToArray());
        }
        finally { pipeline.Release.Set(); }

        await sta.RunAsync(async () =>
        {
            using var surface = new WpfVideoSurface();
            byte[] source = [99, 99, 1, 2, 3, 255, 88, 88, 88, 88, 4, 5, 6, 255, 77, 77, 77, 77];
            var metadata = Frame(10) with { Pixels = ReadOnlyMemory<byte>.Empty, Height = 2, Pitch = 8 };
            Assert.True(surface.TryPresentBorrowed(source.AsSpan(2, 16), metadata));
            Array.Clear(source);
            await Until(() => surface.Snapshot is not null);
            var delayed = await surface.CaptureSnapshotAsync();
            Assert.NotNull(delayed);
            Assert.True(delayed.IsFrozen);
            Assert.True(surface.TryPresentBorrowed(new byte[] { 10, 20, 30, 255, 40, 50, 60, 255 },
                metadata with { Width = 2, Height = 1, Pitch = 8, Sequence = 11 }));
            await Until(() => surface.Snapshot?.PixelWidth == 2);
            byte[] saved = new byte[8];
            delayed.CopyPixels(saved, 4, 0);
            Assert.Equal(new byte[] { 1, 2, 3, 255, 4, 5, 6, 255 }, saved);
            byte[] current = new byte[8];
            surface.Snapshot!.CopyPixels(current, 8, 0);
            Assert.Equal(new byte[] { 10, 20, 30, 255, 40, 50, 60, 255 }, current);
        });
    }

    [Fact]
    public async Task BorrowedFramesKeepTheirPixelsUntilEachResultIsReleased()
    {
        var pipeline = new BlockingPipeline();
        var worker = new SoftwareVideoFrameProcessingWorker(pipeline);
        CpuVideoFrameProcessingResult? first = null, second = null;
        pipeline.Release.Set();
        try
        {
            byte[] storage = Enumerable.Range(0, 40).Select(i => (byte)i).ToArray();
            byte[] expectedFirst = storage.AsSpan(3, 16).ToArray();
            var firstMetadata = Frame(1) with { Pixels = ReadOnlyMemory<byte>.Empty,
                Width = 1, Height = 2, Pitch = 8 };
            var firstReady = new TaskCompletionSource<CpuVideoFrameProcessingResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            Assert.True(worker.SubmitBorrowed(new(), firstMetadata, storage.AsSpan(3, 16), new(1, 2), 0,
                result => firstReady.SetResult(result)));
            storage.AsSpan().Fill(200);
            first = await firstReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Null(first.Error);
            Assert.Same(firstMetadata, first.SourceFrame);
            Assert.Equal(8, first.ProcessedFrame!.Pitch);
            Assert.Equal(expectedFirst, first.ProcessedFrame.Pixels.ToArray());

            byte[] expectedSecond = storage.AsSpan(5, 12).ToArray();
            var secondMetadata = Frame(2) with { Pixels = ReadOnlyMemory<byte>.Empty,
                Width = 2, Height = 1, Pitch = 12 };
            var secondReady = new TaskCompletionSource<CpuVideoFrameProcessingResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            Assert.True(worker.SubmitBorrowed(new(), secondMetadata, storage.AsSpan(5, 12), new(2, 1), 0,
                result => secondReady.SetResult(result)));
            storage.AsSpan().Clear();
            second = await secondReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Null(second.Error);
            Assert.Same(secondMetadata, second.SourceFrame);
            Assert.Equal(12, second.ProcessedFrame!.Pitch);
            Assert.Equal(expectedSecond, second.ProcessedFrame.Pixels.ToArray());
            Assert.Equal(expectedFirst, first.ProcessedFrame.Pixels.ToArray());
            Assert.True(first.SourceFrame.Pixels.IsEmpty);
            Assert.True(second.SourceFrame.Pixels.IsEmpty);
        }
        finally
        {
            pipeline.Release.Set();
            try { worker.Dispose(); }
            finally
            {
                first?.Dispose();
                second?.Dispose();
                pipeline.Entered.Dispose();
                pipeline.Release.Dispose();
            }
        }
    }

    private sealed class Surface(EmulationVideoRenderer renderer) : IEmulationVideoSurface
    {
        private readonly FrameworkElement view = new Border();
        public FrameworkElement View { get { BeforeView?.Invoke(); return view; } }
        public System.Windows.Media.Imaging.BitmapSource? Snapshot { get; set; }
        public int Captures;
        public Task<System.Windows.Media.Imaging.BitmapSource?> CaptureSnapshotAsync()
        {
            Captures++;
            return Task.FromResult(Snapshot);
        }
        public EmulationVideoRenderer Renderer => renderer;
        public IntPtr InputHandle => IntPtr.Zero;
        public ConcurrentQueue<long> Frames { get; } = new();
        public int Resets;
        public bool Disposed;
        public Action? BeforePresent;
        public Action? BeforeView;
        public void Present(VideoFrame frame) { BeforePresent?.Invoke(); Frames.Enqueue(frame.Sequence); }
        public void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration) { }
        public void ResetHistory() => Interlocked.Increment(ref Resets);
        public void Dispose() => Disposed = true;
    }

    [Fact]
    public Task PresenterCreationFailureReleasesItsSurfaceAndWorker() => sta.Run(() =>
    {
        var source = new VideoProcessingScenarios.VideoSource();
        var view = new MachineView();
        var surface = new Surface(EmulationVideoRenderer.Wpf) { BeforeView = () => throw new InvalidOperationException("Failed view attachment") };
        try
        {
            Assert.Throws<InvalidOperationException>(() => new MachineVideoPresenter(view, source.Machine, surface.Renderer, createSurface: _ => surface));
            Assert.True(surface.Disposed);
            Assert.Equal(0, source.Subscribers);
        }
        finally { if (!surface.Disposed) surface.Dispose(); }
    });

    private static VideoFrame Frame(long sequence) => new(new byte[] { 1, 2, 3, 255 }, 1, 1, 4, EmulationPixelFormat.Xrgb8888, 1, sequence, TimeSpan.FromMilliseconds(sequence * 20));
    private static Window Host(object content) => new()
    {
        Content = content, Width = 320, Height = 240, ShowActivated = false,
        ShowInTaskbar = false, Opacity = 0
    };
    private static async Task Drain() => await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    private static async Task Until(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < deadline) await Task.Delay(10);
        Assert.True(condition());
    }

    [Theory]
    [InlineData(EmulationVideoRenderer.Wpf)]
    [InlineData(EmulationVideoRenderer.Vulkan)]
    public Task HiddenFramesAreSkippedAndResumeUsesCurrentFrame(EmulationVideoRenderer renderer) => sta.RunAsync(async () =>
    {
        var source = new VideoProcessingScenarios.VideoSource();
        var view = new MachineView();
        var surface = new Surface(renderer);
        using var presenter = new MachineVideoPresenter(view, source.Machine, renderer, createSurface: _ => surface);
        var host = Host(view);
        try
        {
            source.Send(Frame(1));
            await Drain();
            Assert.Empty(surface.Frames);
            host.Show();
            await Until(() => surface.Frames.Contains(1));
            await Drain();
            var initialResets = surface.Resets;
            host.Hide();
            await Drain();
            var count = surface.Frames.Count;
            source.Send(Frame(2));
            source.Send(Frame(3));
            await Drain();
            Assert.Equal(count, surface.Frames.Count);
            Assert.False(surface.Disposed);
            Assert.Equal(1, source.Subscribers);
            host.Show(); // No new frame event: also covers a paused machine.
            await Until(() => surface.Frames.Contains(3));
            Assert.DoesNotContain(2, surface.Frames);
            Assert.Equal(initialResets + 1, surface.Resets);
            Assert.False(presenter.IsShaderLoading);
            presenter.Dispose();
            count = surface.Frames.Count;
            source.Send(Frame(4));
            await Drain();
            Assert.Equal(count, surface.Frames.Count);
            Assert.True(surface.Disposed);
        }
        finally { host.Close(); }
    });

    [Fact]
    public Task ReplacingMachineDropsTheQueuedWpfFrameAndItsNotification() => sta.RunAsync(async () =>
    {
        var oldSource = new VideoProcessingScenarios.VideoSource();
        var newSource = new VideoProcessingScenarios.VideoSource();
        var view = new MachineView();
        var surface = new Surface(EmulationVideoRenderer.Wpf);
        using var presenter = new MachineVideoPresenter(view, oldSource.Machine, surface.Renderer,
            createSurface: _ => surface);
        var presented = new List<long>();
        presenter.FramePresented += (_, frame) => presented.Add(frame.Sequence);
        var host = Host(view);
        try
        {
            host.Show();
            await Drain();
            oldSource.Send(Frame(101));
            presenter.SetMachine(newSource.Machine);
            newSource.Send(Frame(201));
            await Until(() => surface.Frames.Contains(201));
            await Drain();
            Assert.DoesNotContain(101, surface.Frames);
            Assert.DoesNotContain(101, presented);
            Assert.Equal(0, oldSource.Subscribers);
            Assert.Equal(1, newSource.Subscribers);
            await Task.Delay(50);
            newSource.Send(Frame(201));
            await Drain();
            Assert.Single(presented, sequence => sequence == 201);
            Assert.Equal(1L, presenter.PresentedFrameCount);
            surface.Snapshot = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96,
                System.Windows.Media.PixelFormats.Bgr32, null, new byte[] { 1, 2, 3, 255 }, 4);
            surface.Snapshot.Freeze();
            host.Hide();
            await Drain();
            newSource.Send(Frame(202) with { Pixels = ReadOnlyMemory<byte>.Empty,
                ScanMode = EmulationVideoScanMode.InterlacedEvenField });
            await Drain();
            Assert.DoesNotContain(202, surface.Frames);
            Assert.Equal(1L, presenter.PresentedFrameCount);
            Assert.Same(surface.Snapshot, await presenter.CaptureSnapshotAsync());
            Assert.Equal(1, surface.Captures);
        }
        finally { host.Close(); }
    });

    [Fact]
    public Task FullscreenContainerRemainsActiveAndMinimizingSuspends() => sta.RunAsync(async () =>
    {
        var source = new VideoProcessingScenarios.VideoSource();
        var view = new MachineView();
        var surface = new Surface(EmulationVideoRenderer.Wpf);
        using var presenter = new MachineVideoPresenter(view, source.Machine, surface.Renderer, createSurface: _ => surface);
        var host = Host(view);
        var fullscreenContainer = new Grid();
        var fullscreen = Host(fullscreenContainer);
        try
        {
            host.Show(); await Drain();
            view.DisplayHost.Children.Remove(view.Screen);
            fullscreenContainer.Children.Add(view.Screen);
            presenter.SetDisplayHost(fullscreenContainer);
            host.Hide(); fullscreen.Show(); await Drain();
            source.Send(Frame(1));
            await Until(() => surface.Frames.Contains(1));
            fullscreen.WindowState = WindowState.Minimized; await Drain();
            var count = surface.Frames.Count;
            source.Send(Frame(2)); await Drain();
            Assert.Equal(count, surface.Frames.Count);
            fullscreen.WindowState = WindowState.Normal;
            await Until(() => surface.Frames.Contains(2));
            fullscreenContainer.Children.Remove(view.Screen);
            view.DisplayHost.Children.Add(view.Screen);
            presenter.SetDisplayHost(view.DisplayHost);
            fullscreen.Hide(); host.Show(); await Drain();
            source.Send(Frame(3));
            await Until(() => surface.Frames.Contains(3));
            Assert.False(surface.Disposed);
        }
        finally { fullscreen.Close(); host.Close(); }
    });

    [Fact]
    public Task HidingDoesNotWaitForAnInFlightGpuFrameAndDropsPendingFrame() => sta.RunAsync(async () =>
    {
        var source = new VideoProcessingScenarios.VideoSource();
        var view = new MachineView();
        var surface = new Surface(EmulationVideoRenderer.Vulkan);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        surface.BeforePresent = () => { entered.Set(); Assert.True(release.Wait(TimeSpan.FromSeconds(5))); };
        using var presenter = new MachineVideoPresenter(view, source.Machine, surface.Renderer, createSurface: _ => surface);
        var host = Host(view);
        try
        {
            host.Show(); await Drain();
            source.Send(Frame(1));
            await Until(() => entered.IsSet);
            source.Send(Frame(2));
            host.Hide(); // Must return while the GPU frame is still blocked.
            release.Set();
            await Until(() => surface.Frames.Contains(1));
            await Drain();
            Assert.DoesNotContain(2, surface.Frames);
            surface.BeforePresent = null;
            source.Send(Frame(3));
            host.Show();
            await Until(() => surface.Frames.Contains(3));
            Assert.DoesNotContain(2, surface.Frames);
        }
        finally { release.Set(); host.Close(); }
    });
}
