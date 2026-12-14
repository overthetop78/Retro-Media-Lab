namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationSettingsField(
    string Id,
    EmulationMachineTab Tab,
    string BlockId,
    string LabelResourceKey,
    EmulationSettingsEditor Editor,
    string? Value,
    IReadOnlyList<EmulationSettingsChoice>? Choices = null,
    bool IsEnabled = true,
    bool IsVisible = true,
    string? ExplanationResourceKey = null,
    string? DetailedExplanationResourceKey = null,
    string EnabledValue = EmulationSettingConstants.Enabled,
    string DisabledValue = EmulationSettingConstants.Disabled,
    EmulationDefaultFolderCategory? DefaultFolderCategory = null,
    long? NumericValue = null,
    EmulationSettingsChoiceSource ChoiceSource = EmulationSettingsChoiceSource.Declared,
    bool RefreshSettingsOnChange = false,
    bool RequiresRestart = false,
    EmulationSettingsNumericRange? NumericRange = null,
    IReadOnlyList<string>? AppliesToControllerIds = null,
    int? ControllerPortNumber = null,
    string? FrequencyScaleFieldId = null,
    bool IsGlobalControllerOption = false,
    EmulationVideoSettingsSection VideoSection = EmulationVideoSettingsSection.Display,
    string? AutomaticValue = null,
    bool UseChoiceLabelsForSlider = false,
    string? ValueUnitResourceKey = null,
    bool UseRadioButtons = false)
{
    /// <summary>Présente un champ texte sur plusieurs lignes sans modifier son format de persistance.</summary>
    public bool IsMultiline { get; init; }

    public bool RequiresExplicitSelection { get; init; }
}
