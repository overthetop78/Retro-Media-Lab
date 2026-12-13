using System.Runtime.InteropServices;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static partial class GameInputDeviceMonitor
{
    internal static void StartMonitoring() => Worker.Post(EnsureInitialized);

    internal static void StopMonitoring()
    {
        if (!Worker.Stop(() =>
        {
            Shutdown();
            lock (Sync)
            {
                _initialized = false;
                InitializationFailed = false;
            }
        }, ShutdownTimeout))
            throw new TimeoutException(GameInputDiagnosticCodes.WorkerStopTimeout);
    }

    internal static IReadOnlyList<GameInputDeviceDescriptor> GetConnectedControllerDetailsCached()
    {
        lock (Sync)
            return Devices.Values.Where(entry => entry.IsController).Select(entry => entry.Descriptor).ToArray();
    }

    internal static IReadOnlyList<GameInputControllerState> ReadAll() => ReadControllerSnapshot().States;

    internal static GameInputControllerSnapshot ReadControllerSnapshot() => Worker.Invoke(() =>
    {
        EnsureInitialized();
        lock (Sync)
        {
            var entries = Devices.Values.Where(entry => entry.IsController)
                .OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
            return new GameInputControllerSnapshot(entries.Select(Read).ToArray(),
                entries.Select(entry => entry.Descriptor).ToArray());
        }
    });
    internal static IReadOnlyList<GameInputDeviceDescriptor> GetConnectedControllerDetails() => Worker.Invoke(() =>
    {
        EnsureInitialized();
        return GetConnectedControllerDetailsCached();
    });

    internal static GameInputLiveState? ReadDetailedState(string deviceId) => Worker.Invoke(() =>
    {
        EnsureInitialized();
        lock (Sync)
            return Devices.TryGetValue(deviceId, out var entry) && entry.IsController ? ReadDetailed(entry) : null;
    });

    internal static (IReadOnlyList<GameInputLiveState> States, IReadOnlyList<GameInputDeviceDescriptor> Descriptors) ReadAllDetailedStates() => Worker.Invoke(() =>
    {
        EnsureInitialized();
        lock (Sync)
        {
            var entries = Devices.Values.Where(entry => entry.IsController)
                .OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
            return ((IReadOnlyList<GameInputLiveState>)entries.Select(ReadDetailed).ToArray(),
                (IReadOnlyList<GameInputDeviceDescriptor>)entries.Select(entry => entry.Descriptor).ToArray());
        }
    });
    internal static string? GetControllerName(string deviceId)
    {
        lock (Sync)
            return Devices.TryGetValue(deviceId, out var entry) && entry.IsController ? entry.Name : null;
    }

    internal static GameInputSystemButtons GetSystemButtons(string deviceId)
    {
        lock (Sync) return SystemButtons.GetValueOrDefault(deviceId);
    }
    internal static void RefreshConnectedDevices()
    {
        Worker.Invoke(() =>
        {
            if (InitializationFailed)
            {
                if (!Shutdown()) return;
                lock (Sync)
                {
                    _initialized = false;
                    InitializationFailed = false;
                }
            }

            EnsureInitialized();
            if (_gameInput is null)
            {
                return;
            }

            var refreshTokens = new List<ulong>(ControllerRefreshFilters.Length);
            foreach (var filter in ControllerRefreshFilters)
            {
                var result = _gameInput.RegisterDeviceCallback(null, filter, GameInputDeviceStatus.Any, GameInputEnumerationKind.Blocking, new IntPtr(unchecked((long)(uint)filter)), Marshal.GetFunctionPointerForDelegate(DeviceCallback), out var refreshToken);
                if (result < 0)
                {
                    foreach (var token in refreshTokens) SafeUnregister(token);
                    GameInputDiagnostics.RecordRefreshRegistrationFailure(filter, result);
                    return;
                }
                refreshTokens.Add(refreshToken);
            }

            DrainDeviceChanges();
            foreach (var token in refreshTokens)
                if (!SafeUnregister(token))
                    GameInputDiagnostics.RecordRefreshUnregisterFailure(token);
        });
    }

    internal static void SetFocusPolicyForDiagnostics(GameInputFocusPolicy policy) => Worker.Invoke(() =>
    {
        EnsureInitialized();
        _gameInput?.SetFocusPolicy(policy);
    });

    internal static bool SetRumble(string deviceId, float lowFrequency, float highFrequency, float leftTrigger, float rightTrigger) => Worker.Invoke(() => SetRumbleCore(deviceId, lowFrequency, highFrequency, leftTrigger, rightTrigger));

    private static unsafe bool SetRumbleCore(string deviceId, float lowFrequency, float highFrequency, float leftTrigger, float rightTrigger)
    {
        EnsureInitialized();
        lock (Sync)
        {
            if (!Devices.TryGetValue(deviceId, out var entry) || !entry.IsController) return false;
            var rumble = new GameInputRumbleParams
            {
                LowFrequency = Math.Clamp(lowFrequency, 0f, 1f),
                HighFrequency = Math.Clamp(highFrequency, 0f, 1f),
                LeftTrigger = Math.Clamp(leftTrigger, 0f, 1f),
                RightTrigger = Math.Clamp(rightTrigger, 0f, 1f)
            };
            try
            {
                entry.Device.SetRumbleState((IntPtr)(&rumble));
                return true;
            }
            catch (Exception exception) when (IsInteropFailure(exception))
            {
                return false;
            }
        }
    }

    internal static GameInputPhysicalInputState ReadPhysicalInput() => Worker.Invoke(() =>
    {
        EnsureInitialized();
        lock (Sync)
        {
            var entries = Devices.Values.ToArray();
            var keys = new List<GameInputKeyState>();
            var mice = new List<GameInputMouseReading>();
            foreach (var entry in entries)
            {
                if ((entry.InputKinds & GameInputKind.Keyboard) != 0)
                    keys.AddRange(GameInputKeyboardStateReader.Read(_gameInput, entry, IsInteropFailure, Release));
                if ((entry.InputKinds & GameInputKind.Mouse) != 0)
                {
                    long x = 0, y = 0, wx = 0, wy = 0;
                    var buttons = GameInputMouseButtons.None;
                    if (GameInputMouseStateReader.TryRead(_gameInput, entry, out var state, IsInteropFailure, Release))
                    {
                        buttons = state.Buttons;
                        if (PreviousMouse.TryGetValue(entry.Id, out var previous))
                        {
                            x = state.PositionX - previous.PositionX;
                            y = state.PositionY - previous.PositionY;
                            wx = state.WheelX - previous.WheelX;
                            wy = state.WheelY - previous.WheelY;
                        }
                        PreviousMouse[entry.Id] = state;
                    }
                    mice.Add(new GameInputMouseReading(entry.Id, x, y, wx, wy, buttons));
                }
            }
            var controllers = entries.Where(entry => entry.IsController).OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
            return new GameInputPhysicalInputState(keys.ToArray(), mice.ToArray(),
                controllers.Select(Read).ToArray(), controllers.Select(entry => entry.Descriptor).ToArray());
        }
    });
}
