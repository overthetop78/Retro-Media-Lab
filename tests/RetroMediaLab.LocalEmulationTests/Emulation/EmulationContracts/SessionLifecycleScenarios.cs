using RetroMediaLab.App.Services.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Tests.Application.TestInfrastructure;
namespace RetroMediaLab.Tests.Emulation.EmulationContracts;
internal static class SessionLifecycleScenarios
{
    public static async Task CancellationAndIsolation()
    {
        var cancelled=new Machine { StartError=new OperationCanceledException() }; var retry=new Machine(); var independent=new Machine();
        await using var first=new MachineSession(cancelled.Value,_=>retry.Value,[]);
        await using var second=new MachineSession(independent.Value,_=>throw new InvalidOperationException(),[]);
        await second.PowerOnAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(first.PowerOnAsync);
        Assert.False(first.IsPowered); Assert.True(second.IsPowered); Assert.Equal(new[]{"StartAsync"},independent.Calls);
        var changes=0; EventHandler<IEmulatedMachine> handler=(_,_)=>changes++;
        first.MachineChanged+=handler; first.MachineChanged-=handler;
        await first.PowerOnAsync(); Assert.Equal(0,changes); Assert.True(first.IsPowered);
        await first.DisposeAsync(); Assert.True(second.IsPowered); Assert.Equal(new[]{"StartAsync"},independent.Calls);
        await Assert.ThrowsAsync<ObjectDisposedException>(()=>first.InsertAsync(Disk,false));
        await Assert.ThrowsAsync<ObjectDisposedException>(()=>first.EjectAsync(Disk.Slot,false));
    }
    public static async Task MediaRecreation(bool powered,bool recreate,bool eject)
    {
        var first=new Machine(); var replacement=new Machine(); var calls=0; IReadOnlyList<EmulationMedia>? supplied=null;
        await using var session=new MachineSession(first.Value,media=>{calls++; supplied=media.ToArray(); return replacement.Value;},[Disk]);
        if(powered) await session.PowerOnAsync();
        var next=Disk with{Path="replacement"};
        if(eject) await session.EjectAsync(Disk.Slot,recreate); else await session.InsertAsync(next,recreate);
        Assert.Equal(powered,session.IsPowered);
        if (!powered)
        {
            Assert.Equal(0, calls); Assert.Same(first.Value, session.Machine);
            Assert.Empty(first.Calls); Assert.Empty(replacement.Calls);
            await session.PowerOnAsync();
            Assert.Equal(1, calls); Assert.Same(replacement.Value, session.Machine);
            Assert.Equal(new[] { "StopAsync", "DisposeAsync" }, first.Calls);
            Assert.Equal(new[] { "StartAsync" }, replacement.Calls);
            Assert.Equal(session.MountedMedia, supplied);
        }
        else if (recreate)
        {
            Assert.Equal(1,calls); Assert.Same(replacement.Value,session.Machine);
            Assert.Equal(new[]{"StartAsync"},replacement.Calls);
            Assert.Equal(new[]{"StartAsync","StopAsync","DisposeAsync"},first.Calls);
            Assert.Equal(session.MountedMedia,supplied);
        }
        else { Assert.Equal(0,calls); Assert.Same(first.Value,session.Machine); Assert.Equal(eject?"EjectAsync":"InsertAsync",first.Calls[^1]); }
        if(eject) Assert.Empty(session.MountedMedia); else Assert.Equal(next,Assert.Single(session.MountedMedia));
    }
    public static async Task StoppedMediaValidationCanBeRetriedAfterEjection()
    {
        var first = new Machine(); var replacement = new Machine(); var calls = 0;
        var disk = new EmulationMedia("hard-disk", EmulationMediaSlot.HardDisk0, EmulationMediaType.HardDisk, false, true);
        await using var session = new MachineSession(first.Value, media =>
        {
            calls++;
            if (media.Count > 1) throw new ArgumentException("synthetic single-disk frontend");
            Assert.Equal(Disk, Assert.Single(media));
            return replacement.Value;
        }, [Disk]);
        await session.InsertAsync(disk, true);
        Assert.Equal(2, session.MountedMedia.Count);
        Assert.Equal(0, calls); Assert.Empty(first.Calls);
        await Assert.ThrowsAsync<ArgumentException>(session.PowerOnAsync);
        Assert.False(session.IsPowered);
        Assert.Equal(new[] { "StopAsync", "DisposeAsync" }, first.Calls);
        await session.EjectAsync(disk.Slot, true);
        Assert.Equal(1, calls);
        await session.PowerOnAsync();
        Assert.True(session.IsPowered); Assert.Equal(2, calls);
        Assert.Same(replacement.Value, session.Machine);
        Assert.Equal(new[] { "StartAsync" }, replacement.Calls);
        Assert.Equal(new[] { "StopAsync", "DisposeAsync" }, first.Calls);
    }

    public static async Task UpdatedConfigurationIsUsedOnNextStart(bool powered)
    {
        var original = new Machine();
        var updated = new Machine();
        var factoryCalls = 0;
        await using var session = new MachineSession(original.Value, _ => throw new InvalidOperationException(), [Disk]);
        if (powered) await session.PowerOnAsync();

        await session.UpdateMachineFactoryAsync(media =>
        {
            factoryCalls++;
            Assert.Equal(Disk, Assert.Single(media));
            return updated.Value;
        }, [new EmulationMediaDevice(Disk.Slot, Disk.Type, [])], [Disk]);

        if (powered)
        {
            Assert.Same(original.Value, session.Machine);
            Assert.Equal(0, factoryCalls);
            await session.PowerOffAsync();
            await session.PowerOnAsync();
        }
        else
        {
            Assert.Equal(0, factoryCalls);
            Assert.Empty(original.Calls);
            await session.PowerOnAsync();
        }

        Assert.Same(updated.Value, session.Machine);
        Assert.Equal(1, factoryCalls);
        Assert.Equal(new[] { "StartAsync" }, updated.Calls);
    }
    public static async Task UpdatedDevicesRemoveOnlyUnsupportedMedia(bool powered, bool changedType)
    {
        var original = new Machine();
        var updated = new Machine();
        var retained = new EmulationMedia("hard-disk", EmulationMediaSlot.HardDisk0, EmulationMediaType.HardDisk, false, true);
        IReadOnlyList<EmulationMedia>? supplied = null;
        await using var session = new MachineSession(original.Value, _ => throw new InvalidOperationException(), [Disk, retained]);
        if (powered) await session.PowerOnAsync();
        var devices = new List<EmulationMediaDevice> { new(retained.Slot, retained.Type, []) };
        if (changedType) devices.Add(new(Disk.Slot, EmulationMediaType.Tape, []));

        await session.UpdateMachineFactoryAsync(media =>
        {
            supplied = media.ToArray();
            return updated.Value;
        }, devices, [Disk, retained]);

        Assert.Equal(retained, Assert.Single(session.MountedMedia));
        Assert.Same(original.Value, session.Machine);
        Assert.Null(supplied);
        if (powered)
        {
            Assert.Equal(new[] { "StartAsync" }, original.Calls);
            await session.PowerOffAsync();
        }
        else Assert.Empty(original.Calls);
        await session.PowerOnAsync();
        Assert.Equal(retained, Assert.Single(supplied!));
        Assert.Same(updated.Value, session.Machine);
        Assert.True(session.IsPowered);
    }
    private static EmulationMedia Disk => new("virtual", EmulationMediaSlot.Floppy0, EmulationMediaType.Floppy, false, true);
    public static async Task Lifecycle()
    {
        var first = new Machine(); var second = new Machine(); var factories = 0;
        await using var session = new MachineSession(first.Value, media => { factories++; Assert.Equal(Disk, Assert.Single(media)); return second.Value; }, [Disk]);
        var changed = 0; session.MachineChanged += (sender, machine) => { Assert.Same(session, sender); Assert.Same(second.Value, machine); changed++; };
        await session.TogglePauseAsync(); Assert.Empty(first.Calls);
        await session.PowerOnAsync(); await session.PowerOnAsync();
        Assert.True(session.IsPowered); Assert.Equal(new[] { "StartAsync" }, first.Calls);
        await session.TogglePauseAsync(); Assert.Equal(EmulationMachineState.Paused, first.State);
        await session.TogglePauseAsync(); Assert.Equal(EmulationMachineState.Running, first.State);
        await session.PowerOffAsync(); await session.PowerOffAsync(); Assert.False(session.IsPowered);
        Assert.Equal(new[] { "StartAsync", "PauseAsync", "ResumeAsync", "StopAsync", "DisposeAsync" }, first.Calls);
        await session.PowerOnAsync(); Assert.Equal(1, factories); Assert.Equal(1, changed);
        Assert.Same(second.Value, session.Machine); Assert.True(session.IsPowered);
        await session.DisposeAsync(); await session.DisposeAsync();
        Assert.Equal(new[] { "StartAsync", "StopAsync", "DisposeAsync" }, second.Calls);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => session.PowerOnAsync());
    }
    public static async Task Failure()
    {
        var error = new IOException("synthetic start error");
        var first = new Machine { StartError = error }; var second = new Machine();
        await using var session = new MachineSession(first.Value, _ => second.Value, []);
        Assert.Same(error, await Assert.ThrowsAsync<IOException>(() => session.PowerOnAsync()));
        Assert.False(session.IsPowered);
        Assert.Equal(new[] { "StartAsync", "StopAsync", "DisposeAsync" }, first.Calls);
        await session.PowerOnAsync(); Assert.True(session.IsPowered); Assert.Same(second.Value, session.Machine);
    }
    public static async Task MediaFailure()
    {
        var machine = new Machine();
        await using var session = new MachineSession(machine.Value, _ => throw new InvalidOperationException("Unexpected recreation"), [Disk]);
        await session.PowerOnAsync();
        var error = new IOException("synthetic media error"); machine.MediaError = error;
        Assert.Same(error, await Assert.ThrowsAsync<IOException>(() => session.InsertAsync(Disk with { Path = "replacement" }, false)));
        Assert.Equal(Disk, Assert.Single(session.MountedMedia));
        machine.MediaError = null;
        await session.InsertAsync(Disk with { Path = "replacement" }, false);
        Assert.Equal("replacement", Assert.Single(session.MountedMedia).Path);
        await session.EjectAsync(Disk.Slot, false); Assert.Empty(session.MountedMedia);
    }
    public static async Task ResetRoutesStayOnTheCurrentPausedMachine()
    {
        var machine = new Machine();
        await using var session = new MachineSession(machine.Value, _ => throw new InvalidOperationException("Reset must not recreate the machine"), []);
        await session.SoftResetAsync();
        await session.HardResetAsync();
        Assert.Empty(machine.Calls);
        await session.PowerOnAsync();
        await session.TogglePauseAsync();
        await session.SoftResetAsync();
        await session.HardResetAsync();
        Assert.True(session.IsPowered);
        Assert.Equal(EmulationMachineState.Paused, machine.State);
        Assert.Equal(new[] { "StartAsync", "PauseAsync", "SoftResetAsync", "HardResetAsync" }, machine.Calls);
    }

    public static async Task FaultedMachineCanBePoweredOnAgain()
    {
        var first = new Machine();
        var replacement = new Machine();
        await using var session = new MachineSession(first.Value, _ => replacement.Value, []);
        await session.PowerOnAsync();
        first.State = EmulationMachineState.Faulted;
        Assert.False(session.IsPowered);
        await session.TogglePowerAsync();
        Assert.Same(replacement.Value, session.Machine);
        Assert.True(session.IsPowered);
        Assert.Equal(new[] { "StartAsync", "StopAsync", "DisposeAsync" }, first.Calls);
    }

    public static async Task PowerOffWaitsForAnInProgressPowerOn()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string>();
        var state = EmulationMachineState.Created;
        async Task StartAsync()
        {
            state = EmulationMachineState.Starting;
            entered.TrySetResult();
            await release.Task;
            state = EmulationMachineState.Running;
        }
        var lifecycle = ControlledDependencies.Simulate<IEmulationLifecycle>((method, _) =>
        {
            calls.Add(method.Name);
            if (method.Name == "StartAsync") return new ValueTask(StartAsync());
            if (method.Name == "StopAsync") { state = EmulationMachineState.Stopped; return ValueTask.CompletedTask; }
            throw new InvalidOperationException(method.Name);
        });
        var machine = ControlledDependencies.Simulate<IEmulatedMachine>((method, _) => method.Name switch
        {
            "get_Lifecycle" => lifecycle,
            "get_State" => state,
            "DisposeAsync" => ValueTask.CompletedTask,
            _ => throw new InvalidOperationException(method.Name)
        });
        await using var session = new MachineSession(machine, _ => throw new InvalidOperationException("Unexpected recreation"), []);
        Task on = session.PowerOnAsync();
        try
        {
            await entered.Task;
            Task off = session.PowerOffAsync();
            Assert.False(off.IsCompleted);
            Assert.Equal(new[] { "StartAsync" }, calls);
            release.TrySetResult();
            await Task.WhenAll(on, off);
            Assert.False(session.IsPowered);
            Assert.Equal(new[] { "StartAsync", "StopAsync" }, calls);
        }
        finally { release.TrySetResult(); }
    }

    public static async Task FailedStartDoesNotReplayQueuedPowerOn()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async ValueTask FailStartAsync()
        {
            entered.TrySetResult();
            await release.Task;
            throw new IOException("Failed start");
        }
        var first = new Machine { StartOperation = FailStartAsync };
        var replacement = new Machine();
        int creations = 0;
        await using var session = new MachineSession(first.Value, _ => { creations++; return replacement.Value; }, []);
        Task start = session.TogglePowerAsync();
        try
        {
            await entered.Task;
            Task queued = session.TogglePowerAsync();
            release.TrySetResult();
            await Assert.ThrowsAsync<IOException>(() => start);
            await queued;
            Assert.False(session.IsPowered);
            Assert.Equal(0, creations);
            Assert.Equal(new[] { "StartAsync", "StopAsync", "DisposeAsync" }, first.Calls);
            await session.TogglePowerAsync();
            Assert.True(session.IsPowered);
            Assert.Equal(1, creations);
        }
        finally { release.TrySetResult(); }
    }

    public static async Task FailedStartStaysOffWhenCleanupFails(bool disposeFails)
    {
        var cleanupError = new IOException("Failed cleanup");
        var first = new Machine
        {
            StartError = new IOException("Failed start"),
            StopError = disposeFails ? null : cleanupError,
            DisposeError = disposeFails ? cleanupError : null
        };
        var replacement = new Machine();
        await using var session = new MachineSession(first.Value, _ => replacement.Value, []);
        await Assert.ThrowsAsync<IOException>(session.PowerOnAsync);
        Assert.False(session.IsPowered);
        Assert.Equal(new[] { "StartAsync", "StopAsync", "DisposeAsync" }, first.Calls);
        await session.SoftResetAsync();
        await session.HardResetAsync();
        Assert.Equal(3, first.Calls.Count);
        await session.PowerOnAsync();
        Assert.True(session.IsPowered);
        Assert.Same(replacement.Value, session.Machine);
    }

    internal sealed class Machine
    {
        public List<string> Calls { get; } = [];
        public EmulationMachineState State { get; set; }
        public Exception? StartError { get; init; }
        public Func<ValueTask>? StartOperation { get; init; }
        public Exception? StopError { get; init; }
        public Exception? DisposeError { get; init; }
        public Exception? MediaError { get; set; }
        public IEmulatedMachine Value { get; }
        public Machine()
        {
            var lifecycle = ControlledDependencies.Simulate<IEmulationLifecycle>((method, _) => {
                Calls.Add(method.Name);
                if (method.Name == "StartAsync" && StartError is not null) throw StartError;
                if (method.Name == "StartAsync" && StartOperation is not null) return StartOperation();
                if (method.Name == "StopAsync" && StopError is not null) throw StopError;
                State = method.Name switch { "StartAsync" or "ResumeAsync" => EmulationMachineState.Running, "PauseAsync" => EmulationMachineState.Paused, "StopAsync" => EmulationMachineState.Stopped, "SoftResetAsync" or "HardResetAsync" => State, _ => throw new InvalidOperationException(method.Name) };
                return ValueTask.CompletedTask;
            });
            var media = ControlledDependencies.Simulate<IEmulationMedia>((method, _) => { Calls.Add(method.Name); if (MediaError is not null) throw MediaError; return ValueTask.CompletedTask; });
            Value = ControlledDependencies.Simulate<IEmulatedMachine>((method, _) => {
                switch (method.Name) {
                    case "get_Lifecycle": return lifecycle;
                    case "get_Media": return media;
                    case "get_State": return State;
                    case "DisposeAsync": Calls.Add(method.Name); if (DisposeError is not null) throw DisposeError; return ValueTask.CompletedTask;
                    default: throw new InvalidOperationException(method.Name);
                }
            });
        }
    }
}
