using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Presenters.Input;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Tests.Interface.DeviceSettingsViews;

namespace RetroMediaLab.Tests.Interface;

[Collection("WPF")]
public sealed class GameInputDiagnosticTests(StaExecutionScenarios sta)
{
    [Fact]
    public void AppendPreservesCodeArgumentsAndOriginalEntry()
    {
        var entry = GameInputDiagnosticEntry.Create(GameInputDiagnosticCodes.ReadFailure, "device", GameInputKind.Gamepad, -1);
        var appended = entry.Append("; one").Append("; two");
        Assert.Equal(string.Empty, entry.Suffix);
        Assert.Equal("; one; two", appended.Suffix);
        Assert.Equal(entry.Code, appended.Code);
        Assert.Same(entry.Arguments, appended.Arguments);
    }

    [Fact]
    public Task PresenterTranslatesNestedEntriesAndPreservesSuffixes() => sta.Run(() =>
    {
        var nested = GameInputDiagnosticEntry.Create(GameInputDiagnosticCodes.NoMapping);
        var entry = GameInputDiagnosticEntry.Create(GameInputDiagnosticCodes.Mapper, nested).Append("; raw=0012");
        Assert.Equal(LocExtension.Get(GameInputDiagnosticCodes.Mapper,
            LocExtension.Get(GameInputDiagnosticCodes.NoMapping)) + "; raw=0012", GameInputDiagnosticPresenter.Format(entry));
        Assert.Equal(string.Empty, GameInputDiagnosticPresenter.Format((GameInputDiagnosticEntry?)null));
        Assert.Equal("; raw=0012", GameInputDiagnosticPresenter.Format(GameInputDiagnosticEntry.Create(string.Empty).Append("; raw=0012")));
        Assert.Equal(string.Join(Environment.NewLine, GameInputDiagnosticPresenter.Format(entry), LocExtension.Get(GameInputDiagnosticCodes.NoMapping)),
            GameInputDiagnosticPresenter.Format(new[] { entry, nested }));
    });

    [Fact]
    public Task ReadFailuresRetainCodesArgumentsAndTechnicalSuffixes() => sta.Run(() =>
    {
        var read = GameInputDiagnostics.LastRead;
        var detailed = GameInputDiagnostics.LastDetailedRead;
        var callback = GameInputDiagnostics.LastCallback;
        try
        {
            GameInputDiagnostics.RecordControllerReading("device", GameInputKind.Gamepad, true, 6, 12, 1);
            Assert.Equal(GameInputDiagnosticCodes.ControllerReading, GameInputDiagnostics.LastRead!.Code);
            Assert.Equal(new object?[] { "device", GameInputKind.Gamepad, true, 6u, 12u, 1u }, GameInputDiagnostics.LastRead.Arguments);
            Assert.Equal(LocExtension.Get(GameInputDiagnosticCodes.ControllerReading, "device", GameInputKind.Gamepad, true, 6u, 12u, 1u),
                GameInputDiagnosticPresenter.Format(GameInputDiagnostics.LastRead));
            GameInputDiagnostics.RecordDetailedReading("device", GameInputKind.RawDeviceReport);
            GameInputDiagnostics.RecordRawReportSize(64);
            GameInputDiagnostics.RecordRawReportCopy(64, 32);
            Assert.Equal("; rawSize=64; rawSize=64; copied=32", GameInputDiagnostics.LastDetailedRead!.Suffix);
            Assert.Equal(LocExtension.Get(GameInputDiagnosticCodes.DetailedReading, "device", GameInputKind.RawDeviceReport) +
                "; rawSize=64; rawSize=64; copied=32", GameInputDiagnosticPresenter.Format(GameInputDiagnostics.LastDetailedRead));
            GameInputDiagnostics.LastDetailedRead = null;
            GameInputDiagnostics.RecordMissingRawReport();
            Assert.Equal("; rawReport=null", GameInputDiagnosticPresenter.Format(GameInputDiagnostics.LastDetailedRead));
            var exception = new InvalidOperationException();
            GameInputDiagnostics.RecordDeviceCallbackFailure(exception);
            Assert.Equal(GameInputDiagnosticCodes.DeviceCallbackFailure, GameInputDiagnostics.LastCallback!.Code);
            Assert.Equal(new object?[] { nameof(InvalidOperationException), exception.HResult }, GameInputDiagnostics.LastCallback.Arguments);
        }
        finally
        {
            GameInputDiagnostics.LastRead = read;
            GameInputDiagnostics.LastDetailedRead = detailed;
            GameInputDiagnostics.LastCallback = callback;
        }
    });

    [Fact]
    public Task EnumerationRetainsOrderingAndNestedNoMapping() => sta.Run(() =>
    {
        GameInputDiagnostics.Clear();
        try
        {
            var a = DeviceListScenarios.Device("a");
            var z = DeviceListScenarios.Device("z");
            GameInputDiagnostics.RecordEnumeration(z, default, null);
            GameInputDiagnostics.RecordEnumeration(a, default, null);
            var entries = GameInputDiagnostics.Enumeration;
            Assert.Equal(30, entries.Count);
            Assert.Equal(a.ProductName, entries[0].Arguments[0]);
            Assert.Equal(z.ProductName, entries[15].Arguments[0]);
            var mapper = entries.First(entry => entry.Code == GameInputDiagnosticCodes.Mapper);
            Assert.Equal(GameInputDiagnosticCodes.NoMapping, Assert.IsType<GameInputDiagnosticEntry>(Assert.Single(mapper.Arguments)).Code);
            Assert.Contains(LocExtension.Get(GameInputDiagnosticCodes.Mapper, LocExtension.Get(GameInputDiagnosticCodes.NoMapping)),
                GameInputDiagnosticPresenter.Format(entries));
            GameInputDiagnostics.RemoveDevice(a.Id);
            Assert.Equal(15, GameInputDiagnostics.Enumeration.Count);
        }
        finally
        {
            GameInputDiagnostics.Clear();
        }
    });

    [Fact]
    public void DiagnosticCollectionsSupportConcurrentWritesAndSnapshots()
    {
        var descriptor = DeviceListScenarios.Device("concurrent");
        var entry = new GameInputDeviceEntry(descriptor.Id, descriptor.ProductName, GameInputKind.Controller,
            null!, IntPtr.Zero, null, true, descriptor);
        GameInputDiagnostics.Clear();
        try
        {
            Parallel.For(0, 1000, index =>
            {
                GameInputDiagnostics.RecordEnumeration(descriptor, default, null);
                GameInputDiagnostics.RecordDeviceCallback(IntPtr.Zero, (ulong)index, entry, GameInputDeviceStatus.Connected, default);
                _ = GameInputDiagnostics.Enumeration;
                _ = GameInputDiagnostics.RawEnumeration;
                _ = GameInputDiagnostics.DeviceCallbackTrace;
                if (index % 2 == 0) GameInputDiagnostics.RemoveDevice(descriptor.Id);
                if (index % 7 == 0) GameInputDiagnostics.Clear();
            });
            var trace = GameInputDiagnostics.DeviceCallbackTrace;
            Assert.True(string.IsNullOrEmpty(trace) || trace.Split(Environment.NewLine).Length <= GameInputConstants.MaximumDeviceCallbackTraceLineCount);
        }
        finally
        {
            GameInputDiagnostics.Clear();
        }
    }
}