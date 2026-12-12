namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static class SegaSpecializedInputCommands
{
    private static readonly IReadOnlyDictionary<PeripheralCategory, IReadOnlyList<InputBindingDefinition>?> CachedDefinitions =
        Enum.GetValues<PeripheralCategory>().ToDictionary(type => type, BuildDefinitions);

    internal static IReadOnlyList<InputBindingDefinition>? Definitions(PeripheralCategory type) => CachedDefinitions.GetValueOrDefault(type);
    internal static string? OfficialName(PeripheralCategory type) => type switch
    {
        PeripheralCategory.SegaSaturnMultitap => SegaInputCommandIds.SaturnMultitapName,
        PeripheralCategory.SegaJustifier => SegaInputCommandIds.JustifierName,
        PeripheralCategory.SegaGraphicBoard => SegaInputCommandIds.GraphicBoardName,
        PeripheralCategory.SegaSmashController => SegaInputCommandIds.SmashName,
        PeripheralCategory.SegaTeamPlayer => SegaInputCommandIds.TeamPlayerName,
        PeripheralCategory.SegaMasterTap => SegaInputCommandIds.MasterTapName,
        PeripheralCategory.SegaWayPlay => SegaInputCommandIds.WayPlayName,
        PeripheralCategory.SegaPico => SegaInputCommandIds.PicoName,
        PeripheralCategory.SegaTerebiOekaki => SegaInputCommandIds.TerebiName,
        _ => null
    };

    internal static string? Prefix(PeripheralCategory type) => type switch
    {
        PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaDreamcastMouse or PeripheralCategory.SegaSaturnShuttleMouse => SegaInputCommandIds.Mouse,
        PeripheralCategory.SegaLightPhaser => SegaInputCommandIds.LightPhaser,
        PeripheralCategory.SegaMenacer => SegaInputCommandIds.Menacer,
        PeripheralCategory.SegaJustifier => SegaInputCommandIds.Justifier,
        PeripheralCategory.SegaPaddleControl => SegaInputCommandIds.Paddle,
        PeripheralCategory.SegaSportsPad => SegaInputCommandIds.SportsPad,
        PeripheralCategory.SegaGraphicBoard => SegaInputCommandIds.GraphicBoard,
        PeripheralCategory.SegaSmashController => SegaInputCommandIds.Smash,
        PeripheralCategory.SegaPico => SegaInputCommandIds.Pico,
        PeripheralCategory.SegaTerebiOekaki => SegaInputCommandIds.Terebi,
        PeripheralCategory.SegaXe1Ap => SegaInputCommandIds.Xe1Ap,
        _ => null
    };

    private static IReadOnlyList<InputBindingDefinition>? BuildDefinitions(PeripheralCategory type)
    {
        if (SegaInputTopology.IsAdapter(type)) return [];
        if (type == PeripheralCategory.SegaActivator)
            return ActivatorCommandIds.Zones.Select(id => new InputBindingDefinition(id, SegaInputCommandIds.ResourcePrefix + id, string.Empty)).ToArray();
        string? prefix = Prefix(type);
        if (prefix is null) return null;
        var result = new List<InputBindingDefinition>();
        void Axis(string negative, string positive, string minus, string plus)
        {
            result.Add(new(prefix + negative, string.Empty, string.Empty, minus) { OppositeDirectionId = prefix + positive });
            result.Add(new(prefix + positive, string.Empty, string.Empty, plus) { OppositeDirectionId = prefix + negative });
        }
        Axis(SegaInputCommandIds.XNegative, SegaInputCommandIds.XPositive, SegaInputCommandIds.XMinusLabel, SegaInputCommandIds.XPlusLabel);
        if (type == PeripheralCategory.SegaDreamcastMouse)
            Axis(SegaInputCommandIds.WheelNegative, SegaInputCommandIds.WheelPositive, SegaInputCommandIds.ZMinusLabel, SegaInputCommandIds.ZPlusLabel);
        if (type != PeripheralCategory.SegaPaddleControl)
            Axis(SegaInputCommandIds.YNegative, SegaInputCommandIds.YPositive, SegaInputCommandIds.YMinusLabel, SegaInputCommandIds.YPlusLabel);
        if (type == PeripheralCategory.SegaXe1Ap)
            Axis(SegaInputCommandIds.ZNegative, SegaInputCommandIds.ZPositive, SegaInputCommandIds.ZMinusLabel, SegaInputCommandIds.ZPlusLabel);
        string[] commands = type switch
        {
            PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaDreamcastMouse or PeripheralCategory.SegaSaturnShuttleMouse => [SegaInputCommandIds.Left, SegaInputCommandIds.Right, SegaInputCommandIds.Middle, SegaInputCommandIds.Start],
            PeripheralCategory.SegaLightPhaser => [SegaInputCommandIds.Trigger],
            PeripheralCategory.SegaMenacer => [SegaInputCommandIds.Trigger, SegaInputCommandIds.Button1, SegaInputCommandIds.Button2, SegaInputCommandIds.Auxiliary],
            PeripheralCategory.SegaJustifier => [SegaInputCommandIds.Trigger, SegaInputCommandIds.Start],
            PeripheralCategory.SegaPaddleControl => [SegaInputCommandIds.Button1],
            PeripheralCategory.SegaSportsPad => [SegaInputCommandIds.Button1, SegaInputCommandIds.Button2],
            PeripheralCategory.SegaGraphicBoard => [SegaInputCommandIds.Pen, SegaInputCommandIds.Do, SegaInputCommandIds.Menu],
            PeripheralCategory.SegaTerebiOekaki => [SegaInputCommandIds.Pen],
            PeripheralCategory.SegaPico => [SegaInputCommandIds.Pen, SegaInputCommandIds.Red, SegaInputCommandIds.PreviousPage,
                SegaInputCommandIds.NextPage, SegaInputCommandIds.Storyware, SegaInputCommandIds.Up, SegaInputCommandIds.Down,
                SegaInputCommandIds.DirectionLeft, SegaInputCommandIds.DirectionRight],
            PeripheralCategory.SegaXe1Ap => [SegaInputCommandIds.ButtonA, SegaInputCommandIds.ButtonB, SegaInputCommandIds.ButtonC,
                SegaInputCommandIds.ButtonD, SegaInputCommandIds.ButtonE1, SegaInputCommandIds.ButtonE2, SegaInputCommandIds.Select, SegaInputCommandIds.Start],
            _ => []
        };
        foreach (string command in commands)
        {
            bool invariant = command is SegaInputCommandIds.Do or SegaInputCommandIds.Menu or SegaInputCommandIds.ButtonA
                or SegaInputCommandIds.ButtonB or SegaInputCommandIds.ButtonC or SegaInputCommandIds.ButtonD or SegaInputCommandIds.ButtonE1 or SegaInputCommandIds.ButtonE2
                or SegaInputCommandIds.Start or SegaInputCommandIds.Select or SegaInputCommandIds.Storyware
                or SegaInputCommandIds.Button1 or SegaInputCommandIds.Button2
                || type == PeripheralCategory.SegaGraphicBoard && command == SegaInputCommandIds.Pen;
            string resource = command switch
            {
                SegaInputCommandIds.Up => InputSettingsFunctionsConstants.ResourceControllerActionUp,
                SegaInputCommandIds.Down => InputSettingsFunctionsConstants.ResourceControllerActionDown,
                SegaInputCommandIds.DirectionLeft => InputSettingsFunctionsConstants.ResourceControllerActionLeft,
                SegaInputCommandIds.DirectionRight => InputSettingsFunctionsConstants.ResourceControllerActionRight,
                SegaInputCommandIds.Left => InputSettingsFunctionsConstants.ResourceMouseButtonLeft,
                SegaInputCommandIds.Right => InputSettingsFunctionsConstants.ResourceMouseButtonRight,
                SegaInputCommandIds.Middle => SegaInputCommandIds.ResourceMouseMiddle,
                _ => SegaInputCommandIds.ResourcePrefix + command
            };
            string label = command switch
            {
                SegaInputCommandIds.Start => SegaInputCommandIds.StartLabel,
                SegaInputCommandIds.Select => SegaInputCommandIds.SelectLabel,
                SegaInputCommandIds.Pen => SegaInputCommandIds.PenLabel,
                SegaInputCommandIds.Menu => SegaInputCommandIds.MenuLabel,
                SegaInputCommandIds.Button1 => InputSettingsFunctionsConstants.ButtonOne,
                SegaInputCommandIds.Button2 => InputSettingsFunctionsConstants.ButtonTwo,
                _ => command
            };
            result.Add(new(prefix + command, invariant ? string.Empty : resource, string.Empty, invariant ? label : null));
        }
        if (type == PeripheralCategory.SegaSmashController)
            for (int zone = 1; zone <= SegaInputCommandIds.SmashZoneCount; zone++)
                result.Add(new(prefix + SegaInputCommandIds.Zone + zone, string.Empty, string.Empty, zone.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return result;
    }
}
