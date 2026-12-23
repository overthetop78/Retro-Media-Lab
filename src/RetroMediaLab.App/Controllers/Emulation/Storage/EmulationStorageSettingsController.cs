using RetroMediaLab.App.Contracts.Emulation.Storage;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Views.Controls.Emulation.Storage;
using RetroMediaLab.App.Views.Dialogs.Emulation.Storage;
using System.Windows;
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.App.Services.Emulation;
using RetroMediaLab.App.Functions.Emulation.Storage;
using RetroMediaLab.App.Constants.Localization;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.App.Services.Windows;
using RetroMediaLab.Emulation.Functions;


namespace RetroMediaLab.App.Controllers.Emulation.Storage;

internal sealed class EmulationStorageSettingsController
{
    private readonly IEmulationStorageSettingsManager _manager;
    private readonly Func<EmulationDefaultFolderCategory?, string> _defaultFolder;
    private readonly string _moduleId;
    private EmulationStorageDeviceList _view = null!;
    private IEmulationConfiguration? _configuration;
    private EmulationStorageSettings _settings = new([], [], []);

    internal EmulationStorageSettingsController(string moduleId, IEmulationStorageSettingsManager manager, Func<EmulationDefaultFolderCategory?, string> defaultFolder)
    {
        _moduleId = moduleId;
        _manager = manager;
        _defaultFolder = defaultFolder;
    }

    internal EmulationStorageDeviceList? PresentationList => _view;
    internal event EventHandler? SettingsChanged;

    internal UIElement CreateContent(IEmulationConfiguration configuration)
    {
        _view = new EmulationStorageDeviceList();
        _view.AddRequested += AddDevice;
        _view.RemoveRequested += RemoveDevice;
        _view.ConfigureRequested += ConfigureDevice;
        _configuration = configuration;
        _settings = _manager.DescribeStorageSettings(configuration);
        foreach (var device in _settings.AvailableDevices.Where(device => device.UsesDirectory && device.DefaultImageSubdirectory is not null))
        {
            var items = (_settings.DeviceSettings ?? []).ToList();
            var current = items.FirstOrDefault(item => item.Slot == device.Slot);
            if (!string.IsNullOrWhiteSpace(current?.MemoryCardPath)) continue;
            items.RemoveAll(item => item.Slot == device.Slot);
            items.Add(new EmulationStorageDeviceSettings(device.Slot, MemoryCardPath: ImageDirectory(device)));
            _settings = _settings with { DeviceSettings = items };
        }
        Rebuild();
        return _view;
    }

    internal IEmulationConfiguration Apply(IEmulationConfiguration configuration)
    {
        if (_configuration is null || _configuration.ModuleId != configuration.ModuleId
            || _configuration.MachineId != configuration.MachineId || _configuration.Id != configuration.Id)
            return configuration;
        foreach (var device in _settings.AvailableDevices.Where(device => device.UsesDirectory && device.DefaultImageSubdirectory is not null))
        {
            var path = _settings.DeviceSettings?.FirstOrDefault(item => item.Slot == device.Slot)?.MemoryCardPath;
            if (!string.IsNullOrWhiteSpace(path)) EmulationStoragePathFunctions.EnsureDirectory(path);
        }
        return _manager.ApplyStorageSettings(configuration, _settings);
    }

    private string ImageDirectory(EmulationMediaDevice device) => device.ImageDirectory
        ?? (device.DefaultImageSubdirectory is { } subdirectory
            ? Path.Combine(device.MediaType == EmulationMediaType.MemoryCard
                ? EmulationStoragePathFunctions.MachineDirectory(
                    EmulationStoragePathFunctions.ModuleDirectory(StoragePaths.DataDirectory, _moduleId),
                    _configuration?.MachineId ?? throw new InvalidOperationException())
                : _defaultFolder(EmulationDefaultFolderCategory.HardDisk), subdirectory)
            : _defaultFolder(EmulationDefaultFolderCategory.HardDisk));

    private void AddDevice(object? sender, EventArgs args)
    {
        var candidates = _settings.AvailableDevices.Where(device => !_settings.ConfiguredSlots.Contains(device.Slot)).ToArray();
        if (candidates.Length == 0) return;
        var dialog = new AddStorageDeviceDialog(candidates.Select(device => device.MediaType).Distinct());
        EmulationMediaType type;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            type = dialog.SelectedType;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        var selected = candidates.First(device => device.MediaType == type);
        var deviceSettings = (_settings.DeviceSettings ?? []).ToList();
        if (selected.FloppyOptions is { Models.Count: > 0 } floppy)
            deviceSettings.Add(new EmulationStorageDeviceSettings(selected.Slot, new FloppyDriveSettings(floppy.Models[0].Value, "100", false, false)));
        _settings = _settings with
        {
            ConfiguredSlots = _settings.ConfiguredSlots.Append(selected.Slot).ToArray(),
            DeviceSettings = deviceSettings
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RemoveDevice(object? sender, EmulationStorageDeviceEventArgs args)
    {
        if (!TryFind(args.Device, out var device) || device.IsPermanent) return;
        _settings = _settings with
        {
            ConfiguredSlots = _settings.ConfiguredSlots.Where(slot => slot != device.Slot).ToArray(),
            MountedMedia = _settings.MountedMedia.Where(media => media.Slot != device.Slot).ToArray(),
            DeviceSettings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).ToArray()
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureDevice(object? sender, EmulationStorageDeviceEventArgs args)
    {
        if (!TryFind(args.Device, out var device)) return;
        switch (device.ConfigurationKind)
        {
            case EmulationStorageConfigurationKind.TapeDrive:
                ConfigureManagedStorage(device);
                break;
            case EmulationStorageConfigurationKind.FloppyDrive:
                ConfigureFloppy(device);
                break;
            case EmulationStorageConfigurationKind.HardDiskDrive:
                ConfigureHardDisk(device);
                break;
            case EmulationStorageConfigurationKind.CartridgeSlot:
                ConfigureCartridgeSlot(device);
                break;
            case EmulationStorageConfigurationKind.CompactDiscDrive:
                ConfigureCompactDisc(device);
                break;
            case EmulationStorageConfigurationKind.ManagedStorage:
                ConfigureManagedStorage(device);
                break;
            case EmulationStorageConfigurationKind.MemoryCard:
                ConfigureMemoryCard(device);
                break;
        }
    }

    private void ConfigureManagedStorage(EmulationMediaDevice device)
    {
        var current = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot);
        var dialog = new ManagedStorageConfigurationDialog(DeviceLabel(device), DeviceModel(device, device.Slot),
            _moduleId, device.ConfigurationFields ?? [], current?.Options,
            device.ConfigurationOptionDetailedResourceKey is { Length: > 0 } helpKey
                ? LocExtension.GetForModule(_moduleId, helpKey) : null, device.ConfigurationBlocks);
        IReadOnlyDictionary<string, string> selected;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            selected = dialog.Options;
        }
        finally { WpfWindowNavigationService.CloseOwnedDialog(dialog); }
        _settings = _settings with
        {
            DeviceSettings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot)
                .Append(new EmulationStorageDeviceSettings(device.Slot, Options: selected)).ToArray()
        };
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureMemoryCard(EmulationMediaDevice device)
    {
        var current = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot)?.MemoryCardPath;
        if (device.UsesDirectory)
        {
            var directoryDialog = new MemoryCardDirectoryConfigurationDialog(DeviceLabel(device), current, ImageDirectory(device));
            try
            {
                if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), directoryDialog) != true) return;
                SetMemoryCardPath(device, directoryDialog.SupportPath);
            }
            finally { WpfWindowNavigationService.CloseOwnedDialog(directoryDialog); }
            return;
        }
        var dialog = new HardDiskDriveConfigurationDialog(
            DeviceLabel(device),
            MachineDisplayName, current,
            ImageDirectory(device),
            device.HardDiskFormats ?? throw new InvalidOperationException(),
            EmulationMediaDialogFunctions.ClientGuid(_moduleId, _configuration?.MachineId ?? string.Empty, device.Slot),
            fixedImageSizeBytes: device.FixedImageSizeBytes ?? throw new InvalidOperationException(),
            defaultImageFileName: device.DefaultImageFileName,
            presentation: device.DialogPresentation);
        string? selected;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            selected = dialog.SupportPath;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        SetMemoryCardPath(device, selected);
    }

    private void SetMemoryCardPath(EmulationMediaDevice device, string? selected)
    {
        _settings = _settings with
        {
            DeviceSettings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).Append(new EmulationStorageDeviceSettings(device.Slot, MemoryCardPath: selected)).ToArray()
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureCompactDisc(EmulationMediaDevice device)
    {
        var current = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot)?.CompactDisc ?? new EmulationCompactDiscDriveSettings();
        var cacheLabel = device.CompactDiscCacheResourceKey is { } cacheResource ? LocExtension.GetForModule(_moduleId, cacheResource) : null;
        var ignoreErrorsLabel = device.CompactDiscIgnoreErrorsResourceKey is { } ignoreResource ? LocExtension.GetForModule(_moduleId, ignoreResource) : null;
        var dialog = new CompactDiscDriveConfigurationDialog(
            DeviceLabel(device),
            _configuration?.MachineId ?? string.Empty,
            DeviceModel(device, device.Slot), current,
            device.CompactDiscSpeeds, cacheLabel, ignoreErrorsLabel, _moduleId, device.ConfigurationFields,
            device.TypeResourceKey is { } typeKey ? LocExtension.GetForModule(_moduleId, typeKey) : null,
            device.ConfigurationBlocks);
        EmulationCompactDiscDriveSettings selected;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            selected = dialog.Settings;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        _settings = _settings with
        {
            DeviceSettings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).Append(new EmulationStorageDeviceSettings(device.Slot, CompactDisc: selected)).ToArray()
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureCartridgeSlot(EmulationMediaDevice device)
    {
        var current = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot) ?.Cartridge ?? new CartridgeSlotSettings();
        var label = string.IsNullOrWhiteSpace(device.ConfigurationOptionResourceKey) ? string.Empty : LocExtension.GetForModule(_moduleId, device.ConfigurationOptionResourceKey);
        var hint = string.IsNullOrWhiteSpace(device.ConfigurationOptionDetailedResourceKey) ? null : LocExtension.GetForModule(_moduleId, device.ConfigurationOptionDetailedResourceKey);
        var dialog = new CartridgeSlotConfigurationDialog(device.DisplayLabel ?? device.Slot.ToString(), MachineDisplayName, current, label, hint, _moduleId, device.ConfigurationFields, device.DescribeCartridgeOptions);
        CartridgeSlotSettings selected;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            selected = dialog.Settings;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        var settings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).Append(new EmulationStorageDeviceSettings(device.Slot, Cartridge: selected)).ToArray();
        _settings = _settings with { DeviceSettings = settings };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Nom localisé de la machine ; son identifiant reste réservé à la persistance et aux GUID.</summary>
    private string MachineDisplayName => _manager is IEmulationModule module
        && module.Machines.FirstOrDefault(machine => machine.Id == _configuration?.MachineId) is { } machine
            ? LocExtension.GetForModule(module, machine.DisplayResourceKey) : _configuration?.MachineId ?? string.Empty;

    private void ConfigureHardDisk(EmulationMediaDevice device)
    {
        var current = _settings.MountedMedia.FirstOrDefault(item => item.Slot == device.Slot);
        var currentSettings = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot);
        var dialog = new HardDiskDriveConfigurationDialog(device.DisplayLabel ?? device.Slot.ToString(),
            MachineDisplayName, current?.Path,
            device.ImageDirectory ?? _defaultFolder(EmulationDefaultFolderCategory.HardDisk),
            device.HardDiskFormats ?? [], EmulationMediaDialogFunctions.ClientGuid(_moduleId, _configuration?.MachineId ?? string.Empty, device.Slot),
            path => HardDiskDeletionService.DeleteAsync(path, _configuration!), configurationFields: device.ConfigurationFields, options: currentSettings?.Options, moduleId: _moduleId);
        string? supportPath;
        string? interfaceId;
        IReadOnlyDictionary<string, string> options;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            supportPath = dialog.SupportPath;
            interfaceId = dialog.InterfaceId;
            options = dialog.Options;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        var media = string.IsNullOrWhiteSpace(supportPath) ? null : new EmulationMedia(supportPath, device.Slot, device.MediaType, current?.IsReadOnly ?? false, true);
        _settings = _settings with
        {
            MountedMedia = _settings.MountedMedia.Where(item => item.Slot != device.Slot).Concat(media is null ? [] : new[] { media }).ToArray(),
            DeviceSettings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).Append(new EmulationStorageDeviceSettings(device.Slot, InterfaceId: media is null ? null : interfaceId?.ToLowerInvariant(), Options: options)).ToArray()
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureFloppy(EmulationMediaDevice device)
    {
        var current = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == device.Slot)?.Floppy ?? new FloppyDriveSettings(device.FloppyOptions!.Models[0].Value, "100", false, false);
        var dialog = new FloppyDriveConfigurationDialog(device.DisplayLabel ?? device.Slot.ToString(),
            MachineDisplayName, current, device.FloppyOptions!,
            EmulationMediaDialogFunctions.ClientGuid(_moduleId, _configuration?.MachineId ?? string.Empty, device.Slot), _moduleId, device.ConfigurationFields);
        FloppyDriveSettings selectedSettings;
        string? createdMediaToMount;
        try
        {
            if (WpfWindowNavigationService.ShowOwnedDialog(Window.GetWindow(_view), dialog) != true) return;
            selectedSettings = dialog.Settings;
            createdMediaToMount = dialog.CreatedMediaToMount;
        }
        finally
        {
            WpfWindowNavigationService.CloseOwnedDialog(dialog);
        }
        var settings = (_settings.DeviceSettings ?? []).Where(item => item.Slot != device.Slot).Append(new EmulationStorageDeviceSettings(device.Slot, selectedSettings)).ToArray();
        _settings = _settings with
        {
            DeviceSettings = settings,
            MountedMedia = createdMediaToMount is null ? _settings.MountedMedia : _settings.MountedMedia.Where(media => media.Slot != device.Slot)
                .Append(new EmulationMedia(createdMediaToMount, device.Slot, device.MediaType, false, true)).ToArray()
        };
        Rebuild();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryFind(EmulationStorageDeviceItem item, out EmulationMediaDevice device)
    {
        device = default!;
        device = _settings.AvailableDevices.FirstOrDefault(candidate => candidate.Slot == item.Slot)!;
        return device is not null;
    }

    private void Rebuild()
    {
        var rows = _settings.ConfiguredSlots.OrderByDescending(slot => _settings.AvailableDevices.First(device => device.Slot == slot).IsPermanent).Select(slot =>
        {
            var device = _settings.AvailableDevices.First(candidate => candidate.Slot == slot);
            var media = _settings.MountedMedia.FirstOrDefault(item => item.Slot == slot);
            var associatedPath = device.MediaType == EmulationMediaType.MemoryCard ? (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == slot)?.MemoryCardPath : media?.Path;
            var model = DeviceModel(device, slot);
            return new EmulationStorageDeviceItem(slot, DeviceLabel(device), device.MediaType, model, associatedPath, !device.IsPermanent, device.ConfigurationKind != EmulationStorageConfigurationKind.None,
                device.TypeResourceKey is { } typeKey ? LocExtension.GetForModule(_moduleId, typeKey) : null,
                device.ConfigurationKind == EmulationStorageConfigurationKind.ManagedStorage ? LocExtension.Get("Visual.Automatic") : null);
        }).ToArray();
        _view.SetDevices(rows);
        _view.SetCanAdd(_settings.AvailableDevices.Any(device => !_settings.ConfiguredSlots.Contains(device.Slot)));
    }

    private string DeviceModel(EmulationMediaDevice device, EmulationMediaSlot slot)
    {
        if (device.ModelResourceKey is { } resourceKey)
            return LocExtension.GetForModule(_moduleId, resourceKey);
        if (device.FloppyOptions is null) return device.MediaType.ToString();
        var selected = (_settings.DeviceSettings ?? []).FirstOrDefault(item => item.Slot == slot)?.Floppy?.Model;
        var choice = device.FloppyOptions.Models.FirstOrDefault(item => item.Value == selected) ?? device.FloppyOptions.Models[0];
        return string.IsNullOrWhiteSpace(choice.DisplayResourceKey) ? choice.InvariantDisplayValue ?? choice.Value : LocExtension.GetForModule(_moduleId, choice.DisplayResourceKey);
    }

    private string DeviceLabel(EmulationMediaDevice device) => device.DisplayLabelResourceKey is { } key ? LocExtension.GetForModule(_moduleId, key, device.Slot.Index + 1) : device.DisplayLabel ?? device.Slot.ToString();

}
