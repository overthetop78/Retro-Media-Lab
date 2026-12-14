using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterGamepads(
        Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(
            PeripheralHardwareIds.Xbox360,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Xbox360,
                PeripheralGamepadIdentificationConstants.Xbox360Name,
                PeripheralGamepadIdentificationConstants.MicrosoftManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateStandardGamepadControls(),

                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.MicrosoftManufacturer, PeripheralGamepadIdentificationConstants.Xbox360Machine)
                ],

                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.MicrosoftVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.Xbox360ProductId
                    }
                ]
            });

        definitions.Add(
            PeripheralHardwareIds.XboxOne,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.XboxOne,
                PeripheralGamepadIdentificationConstants.XboxOneName,
                PeripheralGamepadIdentificationConstants.MicrosoftManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateStandardGamepadControls(),

                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.MicrosoftManufacturer,
                        PeripheralGamepadIdentificationConstants.XboxOneMachine)
                ]
            });

        definitions.Add(
            PeripheralHardwareIds.XboxSeries,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.XboxSeries,
                PeripheralGamepadIdentificationConstants.XboxSeriesName,
                PeripheralGamepadIdentificationConstants.MicrosoftManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateStandardGamepadControls(supportsShare: true),

                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.MicrosoftManufacturer, PeripheralGamepadIdentificationConstants.XboxSeriesXMachine),
                    new(PeripheralGamepadIdentificationConstants.MicrosoftManufacturer, PeripheralGamepadIdentificationConstants.XboxSeriesSMachine)
                ],

                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.MicrosoftVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.XboxSeriesProductId
                    }
                ]
            });

        definitions.Add(
            PeripheralHardwareIds.XboxRematchCore,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.XboxRematchCore,
                PeripheralGamepadIdentificationConstants.XboxRematchCoreName,
                PeripheralGamepadIdentificationConstants.PdpManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateStandardGamepadControls(supportsShare: true),

                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.PdpVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.XboxRematchCoreProductId,
                        IsExactModelMatch = true
                    }
                ]
            });

        definitions.Add(
            PeripheralHardwareIds.SonyDualShock4,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.SonyDualShock4,
                PeripheralGamepadIdentificationConstants.DualShock4Name,
                PeripheralGamepadIdentificationConstants.SonyManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateSonyGamepadControls(dualSense: false),

                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.SonyManufacturer, PeripheralGamepadIdentificationConstants.PlayStation4Machine)
                ],

                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.SonyVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.DualShock4ProductId,
                        IsExactModelMatch = true
                    },

                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.SonyVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.DualShock4Revision2ProductId,
                        IsExactModelMatch = true
                    }
                ]
            });

        definitions.Add(
            PeripheralHardwareIds.SonyDualSense,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.SonyDualSense,
                PeripheralGamepadIdentificationConstants.DualSenseName,
                PeripheralGamepadIdentificationConstants.SonyManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                Controls = CreateSonyGamepadControls(dualSense: true),

                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.SonyManufacturer, PeripheralGamepadIdentificationConstants.PlayStation5Machine)
                ],

                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.SonyVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.DualSenseProductId,
                        IsExactModelMatch = true
                    }
                ]
            });
        definitions.Add(
            PeripheralHardwareIds.MegaDrive6UsbReplica,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.MegaDrive6UsbReplica,
                PeripheralGamepadIdentificationConstants.MegaDrive6UsbReplicaName,
                PeripheralGamepadIdentificationConstants.UnknownManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                LayoutId = PeripheralHardwareIds.MegaDrive6,
                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.MegaDrive6UsbReplicaVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.MegaDrive6UsbReplicaProductId,
                        IsExactModelMatch = true
                    }
                ]
            });
        definitions.Add(
            PeripheralHardwareIds.Nintendo64UsbReplica,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Nintendo64UsbReplica,
                PeripheralGamepadIdentificationConstants.Nintendo64UsbReplicaName,
                PeripheralGamepadIdentificationConstants.UnknownManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                LayoutId = PeripheralHardwareIds.Nintendo64Pad,
                Identities =
                [
                    new()
                    {
                        VendorId = PeripheralGamepadIdentificationConstants.Nintendo64UsbReplicaVendorId,
                        ProductId = PeripheralGamepadIdentificationConstants.Nintendo64UsbReplicaProductId,
                        IsExactModelMatch = true
                    }
                ]
            });
    }
}
