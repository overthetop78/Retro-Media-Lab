using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Emulation;

internal sealed class MachineSession : IAsyncDisposable
{
    private static readonly HashSet<MachineSession> OpenSessions = [];
    internal static IReadOnlyList<MachineSession> All => OpenSessions.ToArray();
    private Func<IReadOnlyList<EmulationMedia>, IEmulatedMachine> _machineFactory;
    private readonly List<EmulationMedia> _mountedMedia;
    private readonly Func<IReadOnlyList<EmulationMedia>, Task>? _persistMountedMedia;
    private IEmulatedMachine _machine;
    private bool _disposed;
    private bool _powered;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private Task? _disposeTask;
    private long _failedPowerOnVersion;
    private bool _hasLiveMachine = true;
    private bool _recreateOnPowerOn;

    internal MachineSession(IEmulatedMachine machine, Func<IReadOnlyList<EmulationMedia>, IEmulatedMachine> machineFactory, IEnumerable<EmulationMedia> mountedMedia)
        : this(string.Empty, Guid.Empty, string.Empty, machine, machineFactory, mountedMedia) { }

    internal MachineSession(string moduleId, Guid configurationId, string displayName, IEmulatedMachine machine, Func<IReadOnlyList<EmulationMedia>, IEmulatedMachine> machineFactory, IEnumerable<EmulationMedia> mountedMedia, Func<IReadOnlyList<EmulationMedia>, Task>? persistMountedMedia = null)
    {
        ModuleId = moduleId;
        ConfigurationId = configurationId;
        DisplayName = displayName;
        _machine = machine;
        _machineFactory = machineFactory;
        _mountedMedia = mountedMedia.Where(media => media.IsInserted).ToList();
        _persistMountedMedia = persistMountedMedia;
        OpenSessions.Add(this);
    }

    internal string ModuleId { get; }
    internal Guid ConfigurationId { get; }
    internal string DisplayName { get; }
    internal IEmulatedMachine Machine => _machine;
    internal bool IsPowered => _powered && _machine.State is EmulationMachineState.Starting
        or EmulationMachineState.Running or EmulationMachineState.Paused or EmulationMachineState.Stopping;
    internal IReadOnlyList<EmulationMedia> MountedMedia => _mountedMedia;
    internal event EventHandler<IEmulatedMachine>? MachineChanged;

    internal Task PowerOnAsync() => RequestPowerAsync(toggle: false);

    private Task RequestPowerAsync(bool toggle)
    {
        long failureVersion = _failedPowerOnVersion;
        return RunExclusiveAsync(async () =>
        {
            if (toggle && IsPowered) await PowerOffCoreAsync();
            else if (failureVersion == _failedPowerOnVersion) await PowerOnCoreAsync();
        });
    }

    private async Task PowerOnCoreAsync()
    {
        if (IsPowered) return;
        try
        {
            if (_recreateOnPowerOn || (_powered && !IsPowered)) await DisposeCurrentMachineAsync();
            if (!_hasLiveMachine) CreateMachine();
            await _machine.Lifecycle.StartAsync();
            _powered = true;
        }
        catch
        {
            _failedPowerOnVersion++;
            await DisposeCurrentMachineAsync();
            throw;
        }
    }

    internal Task PowerOffAsync() => RunExclusiveAsync(PowerOffCoreAsync);

    private async Task PowerOffCoreAsync()
    {
        if (!_hasLiveMachine) return;
        await DisposeCurrentMachineAsync();
    }

    internal Task TogglePowerAsync() => RequestPowerAsync(toggle: true);

    internal Task TogglePauseAsync() => RunExclusiveAsync(TogglePauseCoreAsync);

    private async Task TogglePauseCoreAsync()
    {
        if (!IsPowered) return;
        if (_machine.State == EmulationMachineState.Running)
            await _machine.Lifecycle.PauseAsync();
        else if (_machine.State == EmulationMachineState.Paused)
            await _machine.Lifecycle.ResumeAsync();
    }

    internal Task RecreateRunningMachineAsync() => RunExclusiveAsync(RecreateRunningMachineCoreAsync);

    private async Task RecreateRunningMachineCoreAsync()
    {
        var wasPowered = IsPowered;
        await DisposeCurrentMachineAsync();
        CreateMachine();
        if (!wasPowered) return;
        try
        {
            await _machine.Lifecycle.StartAsync();
            _powered = true;
        }
        catch
        {
            await DisposeCurrentMachineAsync();
            throw;
        }
    }

    internal Task UpdateMachineFactoryAsync(Func<IReadOnlyList<EmulationMedia>, IEmulatedMachine> machineFactory, IReadOnlyList<EmulationMediaDevice> mediaDevices, IReadOnlyList<EmulationMedia> mountedMedia)
        => RunExclusiveAsync(() =>
    {
        _machineFactory = machineFactory;
        var next = mountedMedia.Where(media => media.IsInserted
            && mediaDevices.Any(device => device.Slot == media.Slot && device.MediaType == media.Type)).ToArray();
        ReplaceMountedMedia(next);
        if (!IsPowered) _recreateOnPowerOn = true;
        return Task.CompletedTask;
    });

    internal Task InsertAsync(EmulationMedia media, bool requiresMachineRecreation) => RunExclusiveAsync(async () =>
    {
        var next = _mountedMedia.Where(item => item.Slot != media.Slot).Append(media).ToArray();
        if (IsPowered && requiresMachineRecreation) await RecreateRunningMachineAsync(next);
        else if (IsPowered) await _machine.Media.InsertAsync(media);
        else _recreateOnPowerOn = true;
        ReplaceMountedMedia(next);
        if (_persistMountedMedia is not null) await _persistMountedMedia(next);
    });

    internal Task EjectAsync(EmulationMediaSlot slot, bool requiresMachineRecreation) => RunExclusiveAsync(async () =>
    {
        var next = _mountedMedia.Where(item => item.Slot != slot).ToArray();
        if (IsPowered && requiresMachineRecreation) await RecreateRunningMachineAsync(next);
        else if (IsPowered) await _machine.Media.EjectAsync(slot);
        else _recreateOnPowerOn = true;
        ReplaceMountedMedia(next);
        if (_persistMountedMedia is not null) await _persistMountedMedia(next);
    });

    internal Task SoftResetAsync() => RunExclusiveAsync(async () =>
    {
        if (IsPowered) await _machine.Lifecycle.SoftResetAsync();
    });

    internal Task HardResetAsync() => RunExclusiveAsync(async () =>
    {
        if (IsPowered) await _machine.Lifecycle.HardResetAsync();
    });

    private async Task RunExclusiveAsync(Func<Task> operation)
    {
        ObjectDisposedException.ThrowIf(_disposed || _disposeTask is not null, this);
        await _operationGate.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            await operation();
        }
        finally { _operationGate.Release(); }
    }

    public ValueTask DisposeAsync() => new(_disposeTask ??= DisposeCoreAsync());

    private async Task DisposeCoreAsync()
    {
        await _operationGate.WaitAsync();
        try { await DisposeCurrentMachineAsync(); }
        finally
        {
            _disposed = true;
            OpenSessions.Remove(this);
            _operationGate.Release();
            _operationGate.Dispose();
        }
    }

    private void CreateMachine()
    {
        _machine = _machineFactory(_mountedMedia);
        _hasLiveMachine = true;
        _recreateOnPowerOn = false;
        MachineChanged?.Invoke(this, _machine);
    }

    private async Task RecreateRunningMachineAsync(IReadOnlyList<EmulationMedia> media)
    {
        await DisposeCurrentMachineAsync();
        _machine = _machineFactory(media);
        _hasLiveMachine = true;
        MachineChanged?.Invoke(this, _machine);
        try
        {
            await _machine.Lifecycle.StartAsync();
            _powered = true;
        }
        catch
        {
            await DisposeCurrentMachineAsync();
            throw;
        }
    }

    private void ReplaceMountedMedia(IEnumerable<EmulationMedia> media)
    {
        _mountedMedia.Clear();
        _mountedMedia.AddRange(media);
    }

    private async Task DisposeCurrentMachineAsync()
    {
        if (!_hasLiveMachine) return;
        try { await _machine.Lifecycle.StopAsync(); }
        finally
        {
            try { await _machine.DisposeAsync(); }
            finally
            {
                _hasLiveMachine = false;
                _powered = false;
            }
        }
    }
}
