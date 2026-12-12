namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static partial class SegaInputTopology
{
    internal readonly record struct Port(int Index, int Parent, int Socket, PeripheralCategory Peripheral);

    internal static Model ControllerModel(MachineConfiguration configuration)
    {
        var model = ModelCatalog.Get(configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id
            && ModelConstants.GetMasterSystemConverter(configuration.Model, configuration.Options) is not null
                ? ModelConstants.MasterSystem : configuration.Model);
        return configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id && model.Id == ModelConstants.Pico
            ? model with { ControllerPortCount = IntegratedControllerCount } : model;
    }

    internal static bool SupportsJCart(MachineConfiguration configuration) =>
        configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id
        && ModelConstants.IsMegaDriveFamily(configuration.Model);

    internal static bool JCartEnabled(MachineConfiguration configuration) =>
        SupportsJCart(configuration)
        && bool.TryParse(configuration.Options?.GetValueOrDefault(StorageSettingsFunctionsConstants.JCartEnabledOption), out bool enabled)
        && enabled;

    internal static bool Applies(MachineConfiguration configuration) =>
        configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id &&
        configuration.Model is not (ModelConstants.Saturn or ModelConstants.Dreamcast or ModelConstants.StV
            or ModelConstants.Naomi or ModelConstants.Naomi2 or ModelConstants.Atomiswave or ModelConstants.SystemSp or ModelConstants.Model3);

    internal static bool IsAdapter(PeripheralCategory type) => type is
        PeripheralCategory.SegaTeamPlayer or PeripheralCategory.SegaMasterTap or PeripheralCategory.SegaWayPlay;

    internal static PeripheralCategory Root(MachineConfiguration configuration, int port)
    {
        var type = Requested(configuration, port);
        return ControllerCatalog.Normalize(ControllerModel(configuration), type);
    }

    internal static PeripheralCategory Requested(MachineConfiguration configuration, int port) =>
        configuration.Input?.Controllers?.FirstOrDefault(item => item.Port == port)?.Peripheral
        ?? configuration.Controllers?.ElementAtOrDefault(port) ?? PeripheralCategory.Automatic;

    internal static Port[] Ports(MachineConfiguration configuration)
    {
        int physical = ControllerModel(configuration).ControllerPortCount;
        var ports = new List<Port>();
        for (int root = 0; root < physical; root++) ports.Add(new(root, PhysicalParent, root, Root(configuration, root)));
        for (int root = 0; root < physical; root++)
        {
            var adapter = ports[root].Peripheral;
            if (adapter == PeripheralCategory.SegaJustifier)
            {
                ports.Add(new(ports.Count, root, SecondJustifierSocket, PeripheralCategory.SegaJustifier));
                continue;
            }
            if (!IsAdapter(adapter)) continue;
            for (int socket = 0; socket < AdapterPorts; socket++)
            {
                int index = ports.Count;
                var type = configuration.Input?.Controllers?.FirstOrDefault(item => item.Port == index)?.Peripheral
                    ?? configuration.Controllers?.ElementAtOrDefault(index)
                    ?? (adapter == PeripheralCategory.SegaMasterTap ? PeripheralCategory.SegaMasterSystemController : PeripheralCategory.SegaMegaDriveSixButton);
                ports.Add(new(index, root, socket, type));
            }
        }
        if (JCartEnabled(configuration))
            for (int socket = 0; socket < JCartPorts; socket++)
            {
                int index = ports.Count;
                var type = configuration.Input?.Controllers?.FirstOrDefault(item => item.Port == index)?.Peripheral
                    ?? configuration.Controllers?.ElementAtOrDefault(index) ?? PeripheralCategory.SegaMegaDriveThreeButton;
                ports.Add(new(index, JCartParent, socket, type));
            }
        return ports.ToArray();
    }

    internal static IReadOnlyList<PeripheralCategory> Choices(MachineConfiguration configuration, Port port)
    {
        var model = ControllerModel(configuration);
        if (port.Parent == JCartParent)
            return [PeripheralCategory.SegaMegaDriveThreeButton, PeripheralCategory.SegaMegaDriveSixButton, PeripheralCategory.None];
        if (port.Parent >= 0 && Root(configuration, port.Parent) == PeripheralCategory.SegaJustifier)
            return [PeripheralCategory.SegaJustifier];
        if (port.Parent >= 0)
            return Root(configuration, port.Parent) == PeripheralCategory.SegaMasterTap
                ? [PeripheralCategory.SegaMasterSystemController, PeripheralCategory.None]
                : [PeripheralCategory.SegaMegaDriveThreeButton, PeripheralCategory.SegaMegaDriveSixButton, PeripheralCategory.None];
        if (port.Index == 1 && Root(configuration, 0) == PeripheralCategory.SegaWayPlay) return [PeripheralCategory.None];
        return ControllerCatalog.Types(model).Where(type =>
            !(port.Index == 0 && type is PeripheralCategory.SegaMenacer or PeripheralCategory.SegaJustifier)
            && !(port.Index != 0 && type == PeripheralCategory.SegaWayPlay)).ToArray();
    }

    internal static Port[] Players(MachineConfiguration configuration, bool includeDisconnected = false)
    {
        var ports = Ports(configuration);
        var result = new List<Port>();
        foreach (var root in ports.Where(port => port.Parent == PhysicalParent))
        {
            if (root.Index == 1 && ports[0].Peripheral == PeripheralCategory.SegaWayPlay) continue;
            if (IsAdapter(root.Peripheral)) result.AddRange(ports.Where(port => port.Parent == root.Index
                && (includeDisconnected || port.Peripheral != PeripheralCategory.None)));
            else if (root.Peripheral != PeripheralCategory.None)
            {
                result.Add(root);
                if (root.Peripheral == PeripheralCategory.SegaJustifier)
                    result.AddRange(ports.Where(port => port.Parent == root.Index));
            }
        }
        result.AddRange(ports.Where(port => port.Parent == JCartParent
            && (includeDisconnected || port.Peripheral != PeripheralCategory.None)));
        return result.ToArray();
    }
}
