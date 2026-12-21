# BBC Master 128 — constats et pistes

## Campagne de référence du 19 décembre 2026

Assemblage conforme à MasterFunctions.Create : MOS 3.20 complet 128 Kio, banques système 9–15, BASIC IV en banque 12, 65C12 2 MHz, RAM 128 Kio, WD1770 et E/S étendues. Firmware original lu directement dans AppData. La préparation utilise Elite, édition locale [!BOOT], commande *RUN !BOOT.

Les problèmes observés seront consignés ici avec des pistes, sans correction de production pendant les mesures.


## Préparation : capacité d'état et édition du jeu

- `BbcMicroMachine.StateType` est nul quand la mémoire Master est présente ; `CaptureState()` refuse donc volontairement la sauvegarde complète. Ce n'est pas une nouvelle exception d'émulation : le banc a utilisé une capacité absente. La préparation doit reprendre le protocole prévu pour ces machines : démarrage et entrées fixes avant chaque passage. Aucune sauvegarde partielle ne sera créée et cette capacité ne sera pas activée artificiellement.
- La variante Elite [!BOOT] choisie pour le B+ affiche « Disc full » au chargement sur ce Master 128. Cause non établie : compatibilité de l'édition, chargeur ou chemins DFS/WD1770 propres au Master. Ce message ne prouve pas à lui seul un défaut du bloc disque.
- Pistes : utiliser une édition Master vérifiée ; si le message persiste avec elle, confronter les appels DFS et le contrôle WD1770 à une référence avant toute correction matérielle.

La capture de préparation est conservée dans ScreenShots. Aucun FPS système/BIOS n'est publié à la place du jeu.


### Préparation adaptée à la capacité réelle

Le banc utilise désormais un démarrage interprété reproductible, puis la même séquence de touches avant chaque passage. Le mode mesuré est sélectionné après cette préparation ; chauffe de 10 secondes et mesure de 30 secondes inchangées. Aucun appel de sauvegarde/restauration machine ni nouvel état partiel.

L'image locale Elite 1986 [h5] contient un chargeur qui sélectionne explicitement M128Elt lorsque l'identification MOS indique le Master 128. Elle est vérifiée à la place de l'édition 1984 [!BOOT] ; firmware original inchangé.


## Scénario Master vérifié

Elite 1986 [h5] de la collection locale atteint le jeu via son chargeur M128Elt. La capture montre le cockpit et les étoiles en vue gauche F2. La préparation est relancée intégralement avant chacun des six passages ; les empreintes initiales du CPU et de la vidéo ainsi que le nombre de cycles de préparation sont enregistrés pour vérifier la répétabilité. Les sauvegardes machine restent indisponibles.

| Configuration | Interpréteur (FPS) | Dynarec (FPS) |
|---|---:|---:|
| Debug | 45,807 | 9,478 |
| DebugOptimized | 315,048 | 43,681 |
| Release | 318,022 | 42,474 |


## Travaux supplémentaires demandés, à traiter après la campagne en cours

1. Raccorder et valider une sauvegarde/restauration complète du Master 128. L'absence actuelle de capacité n'est plus seulement une limite à signaler : sa correction est demandée. Les états de la mémoire, des composants Master et des périphériques devront être couverts ; ne pas annoncer un contexte partiel comme une sauvegarde machine.
2. Établir la cause exacte de « Disc full » avec l'édition Elite 1984 [!BOOT] initialement utilisée : opération DFS, paramètres et origine du message. L'édition Master 1986 permet la mesure du scénario courant mais ne clôture pas ce diagnostic.

Les modifications et leur code avant/après seront écrits ici avant application, puis validés. Aucune de ces deux tâches n'est encore déclarée réalisée.


## Priorité immédiate : sauvegarde puis comparaison avec le B+

Les deux travaux sont avancés avant la suite des FPS à la demande explicite de l'utilisateur. Le même SSD [!BOOT] démarre sur B+ avec le même WD1770 et MediaEngine : le diagnostic de Disc full doit comparer en priorité les appels DFS et le raccordement Master, sans réécrire le composant partagé par hypothèse.


## Cause de « Disc full » identifiée par lecture du code

Image concernée : Elite 1984 [!BOOT], la même que celle fonctionnant sur le B+. Aucune campagne de tests ni modification du WD1770/MediaEngine n'a été nécessaire pour ce diagnostic.

Le chargeur sélectionne le ROM BASIC, positionne PAGE à &1900, lit l'octet &8015 puis choisit seulement entre deux jeux d'entrées internes : &BE8A/&BD2C pour BASIC I, ou &BE71/&BD14 pour les autres versions. Il ne prévoit donc pas d'entrées propres à BASIC IV du Master.

Dans BASIC II du B+, &BE71 et &BD14 correspondent au traitement attendu par ce chargeur. Dans le BASIC IV du ROM Master MOS 3.20, le code situé à &BE71 est :

```asm
LDX #&2B
STX &3D
LDX #&80
STX &3E
LDX &18
STX &42
LDA #0
TAY
LDX #&37
JSR &FFDD
```

&FFDD est OSFILE ; A=0 demande une sauvegarde à partir du bloc &37. Le saut privé prévu pour BASIC II entre donc dans une routine de sauvegarde de BASIC IV, avec un bloc que ce chargeur n'a pas préparé pour cette fonction. Cela explique le message DFS « Disc full » observé sur le Master.

Conclusion : l'origine est **l'utilisation d'entrées internes BASIC incompatibles par cette édition du chargeur**. Ce constat n'est ni une erreur de capacité démontrée du SSD, ni un défaut démontré du raccordement MediaEngine ou du WD1770. Le B+ utilise BASIC II et ne rencontre pas ce détournement de fonction.

Correction du scénario déjà retenue : utiliser Elite 1986 [h5], dont le chargeur sélectionne explicitement M128Elt pour le Master 128. Ne pas modifier le firmware ni le contrôleur pour faire correspondre leurs adresses à BASIC II. Les autres hypothèses ne nécessitent plus d'audit sans nouvel indice.


### Raccordement état : `src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Constants/Hd146818Constants.cs`

Code à remplacer :

```csharp
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants;

public static class Hd146818Constants
{
    public const int RegisterCount = 64;
    public const int AddressMask = RegisterCount - 1;
    public const int Seconds = 0;
    public const int SecondsAlarm = 1;
    public const int Minutes = 2;
    public const int MinutesAlarm = 3;
    public const int Hours = 4;
    public const int HoursAlarm = 5;
    public const int DayOfWeek = 6;
    public const int Day = 7;
    public const int Month = 8;
    public const int Year = 9;
    public const int StatusA = 10;
    public const int StatusB = 11;
    public const int StatusC = 12;
    public const int StatusD = 13;
    public const int ConfigurationStart = 14;
    public const byte BinaryData = 0x04;
    public const byte TwentyFourHour = 0x02;
    public const byte StopUpdates = 0x80;
    public const byte Afternoon = 0x80;
    public const byte ValidRam = 0x80;
    public const byte SevenBits = 0x7f;
    public const byte LowNibble = 0x0f;
    public const byte DaylightSaving = 0x01;
    public const byte UpdateInProgress = 0x80;
    public const byte SquareWaveEnable = 0x08;
    public const byte UpdateFlag = 0x10;
    public const byte AlarmFlag = 0x20;
    public const byte PeriodicFlag = 0x40;
    public const byte UpdateInterruptEnable = 0x10;
    public const byte AlarmInterruptEnable = 0x20;
    public const byte PeriodicInterruptEnable = 0x40;
    public const byte InterruptFlag = 0x80;
    public const byte InterruptCauses = UpdateFlag | AlarmFlag | PeriodicFlag;
    public const byte ResetClearedEnables = UpdateInterruptEnable | AlarmInterruptEnable | PeriodicInterruptEnable | SquareWaveEnable;
    public const byte AlarmDontCare = 0xc0;
    public const byte DividerMask = 0x70;
    public const int DividerShift = 4;
    public const int DividerResetStart = 6;
    public const int HighFrequency = 4194304;
    public const int MediumFrequency = 1048576;
    public const int LowFrequency = 32768;
    public const int LowFrequencyDivider = 2;
    public const int WarningDivisor = 4096;
    public const int LowUpdateCycles = 65;
    public const int HighUpdateCycles = 1040;
    public const int MediumUpdateCycles = 260;
    public const int SecondsPerMinute = 60;
    public const int MinutesPerHour = 60;
    public const int HoursPerDay = 24;
    public const int DaysPerWeek = 7;
    public const int MonthsPerYear = 12;
    public const int LeapYearPeriod = 4;
    public const int HalfClocksPerCycle = 2;
    public const int ClockOutDivider = 4;
    public const int Sunday = 1;
    public const int February = 2;
    public const int April = 4;
    public const int June = 6;
    public const int September = 9;
    public const int October = 10;
    public const int November = 11;
    public const int EarlyRolloverDay = 29;
    public const int ThirtyDayMonthEnd = 30;
    public const int LeapFebruaryLastDay = 29;
    public const int CommonFebruaryLastDay = 28;
    public static ReadOnlySpan<int> MonthDays => [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
    public const int HoursPerHalfDay = 12;
    public const int CenturyYears = 100;
    public static IReadOnlyList<int> TimeFields { get; } = [Seconds, Minutes, Hours, DayOfWeek, Day, Month, Year];
}
```

Nouveau code complet :

```csharp
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants;

public static class Hd146818Constants
{
    public const int StateVersion = 1;
    public const int RegisterCount = 64;
    public const int AddressMask = RegisterCount - 1;
    public const int Seconds = 0;
    public const int SecondsAlarm = 1;
    public const int Minutes = 2;
    public const int MinutesAlarm = 3;
    public const int Hours = 4;
    public const int HoursAlarm = 5;
    public const int DayOfWeek = 6;
    public const int Day = 7;
    public const int Month = 8;
    public const int Year = 9;
    public const int StatusA = 10;
    public const int StatusB = 11;
    public const int StatusC = 12;
    public const int StatusD = 13;
    public const int ConfigurationStart = 14;
    public const byte BinaryData = 0x04;
    public const byte TwentyFourHour = 0x02;
    public const byte StopUpdates = 0x80;
    public const byte Afternoon = 0x80;
    public const byte ValidRam = 0x80;
    public const byte SevenBits = 0x7f;
    public const byte LowNibble = 0x0f;
    public const byte DaylightSaving = 0x01;
    public const byte UpdateInProgress = 0x80;
    public const byte SquareWaveEnable = 0x08;
    public const byte UpdateFlag = 0x10;
    public const byte AlarmFlag = 0x20;
    public const byte PeriodicFlag = 0x40;
    public const byte UpdateInterruptEnable = 0x10;
    public const byte AlarmInterruptEnable = 0x20;
    public const byte PeriodicInterruptEnable = 0x40;
    public const byte InterruptFlag = 0x80;
    public const byte InterruptCauses = UpdateFlag | AlarmFlag | PeriodicFlag;
    public const byte ResetClearedEnables = UpdateInterruptEnable | AlarmInterruptEnable | PeriodicInterruptEnable | SquareWaveEnable;
    public const byte AlarmDontCare = 0xc0;
    public const byte DividerMask = 0x70;
    public const int DividerShift = 4;
    public const int DividerResetStart = 6;
    public const int HighFrequency = 4194304;
    public const int MediumFrequency = 1048576;
    public const int LowFrequency = 32768;
    public const int LowFrequencyDivider = 2;
    public const int WarningDivisor = 4096;
    public const int LowUpdateCycles = 65;
    public const int HighUpdateCycles = 1040;
    public const int MediumUpdateCycles = 260;
    public const int SecondsPerMinute = 60;
    public const int MinutesPerHour = 60;
    public const int HoursPerDay = 24;
    public const int DaysPerWeek = 7;
    public const int MonthsPerYear = 12;
    public const int LeapYearPeriod = 4;
    public const int HalfClocksPerCycle = 2;
    public const int ClockOutDivider = 4;
    public const int Sunday = 1;
    public const int February = 2;
    public const int April = 4;
    public const int June = 6;
    public const int September = 9;
    public const int October = 10;
    public const int November = 11;
    public const int EarlyRolloverDay = 29;
    public const int ThirtyDayMonthEnd = 30;
    public const int LeapFebruaryLastDay = 29;
    public const int CommonFebruaryLastDay = 28;
    public static ReadOnlySpan<int> MonthDays => [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
    public const int HoursPerHalfDay = 12;
    public const int CenturyYears = 100;
    public static IReadOnlyList<int> TimeFields { get; } = [Seconds, Minutes, Hours, DayOfWeek, Day, Month, Year];
}
```


### Raccordement état : `src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Contracts/Hd146818.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Enums;
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;

public sealed record Hd146818State
{
    public required int Version { get; init; }
    public required long ReferenceFrequency { get; init; }
    public required int ClockFrequency { get; init; }
    public required Hd146818Variant Variant { get; init; }
    public required byte[] Registers { get; init; }
    public required bool Reset { get; init; }
    public required bool PowerSense { get; init; }
    public required bool Irq { get; init; }
    public required bool SquareWave { get; init; }
    public required bool ClockOut { get; init; }
    public required bool ClockFrequencySelect { get; init; }
    public required bool UpdateInProgress { get; init; }
    public required long NextUip { get; init; }
    public required long UpdateEnd { get; init; }
    public required long HalfClocks { get; init; }
    public required long DividerOrigin { get; init; }
    public required long ReferenceClock { get; init; }
    public required int BusAddress { get; init; }
    public required bool BusAddressStrobe { get; init; }
    public required bool BusDataStrobe { get; init; }
    public required bool BusIntelMode { get; init; }
    public required bool BusReading { get; init; }
    public required bool BusWriting { get; init; }
    public required bool Standby { get; init; }
    public required bool StandbyPin { get; init; }
    public required bool StandbySample { get; init; }
    public required bool MotorolaMode { get; init; }
    public required byte BusReadData { get; init; }
    public required int? InitialMonthLength { get; init; }
    public required bool AutumnAdjustmentDone { get; init; }
}
```


### Raccordement état : `src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Services/Hd146818.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
using R = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;

public sealed partial class Hd146818
{
    public Hd146818State CaptureState() => new()
    {
        Version = R.StateVersion,
        ReferenceFrequency = ReferenceFrequency,
        ClockFrequency = ClockFrequency,
        Variant = Variant,
        Registers = (byte[])_registers.Clone(),
        Reset = _reset,
        PowerSense = _powerSense,
        Irq = _irq,
        SquareWave = _squareWave,
        ClockOut = _clockOut,
        ClockFrequencySelect = _clockFrequencySelect,
        UpdateInProgress = _updateInProgress,
        NextUip = _nextUip,
        UpdateEnd = _updateEnd,
        HalfClocks = _halfClocks,
        DividerOrigin = _dividerOrigin,
        ReferenceClock = _referenceClock,
        BusAddress = _busAddress,
        BusAddressStrobe = _busAddressStrobe,
        BusDataStrobe = _busDataStrobe,
        BusIntelMode = _busIntelMode,
        BusReading = _busReading,
        BusWriting = _busWriting,
        Standby = _standby,
        StandbyPin = _standbyPin,
        StandbySample = _standbySample,
        MotorolaMode = _motorolaMode,
        BusReadData = _busReadData,
        InitialMonthLength = _initialMonthLength,
        AutumnAdjustmentDone = _autumnAdjustmentDone,
    };

    public void RestoreState(Hd146818State state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != R.StateVersion || state.ReferenceFrequency != ReferenceFrequency
            || state.ClockFrequency != ClockFrequency || state.Variant != Variant
            || state.Registers?.Length != _registers.Length || state.HalfClocks < 0
            || state.ReferenceClock < 0 || state.DividerOrigin < 0 || state.DividerOrigin > state.HalfClocks
            || state.NextUip < 0 || state.UpdateEnd < 0 || (uint)state.BusAddress > R.AddressMask
            || state.InitialMonthLength is < 28 or > 31)
            throw new ArgumentException(nameof(state));
        bool oldIrq = _irq, oldSquareWave = _squareWave, oldClockOut = _clockOut;
        state.Registers.CopyTo(_registers, 0);
        _reset = state.Reset;
        _powerSense = state.PowerSense;
        _irq = state.Irq;
        _squareWave = state.SquareWave;
        _clockOut = state.ClockOut;
        _clockFrequencySelect = state.ClockFrequencySelect;
        _updateInProgress = state.UpdateInProgress;
        _nextUip = state.NextUip;
        _updateEnd = state.UpdateEnd;
        _halfClocks = state.HalfClocks;
        _dividerOrigin = state.DividerOrigin;
        _referenceClock = state.ReferenceClock;
        _busAddress = state.BusAddress;
        _busAddressStrobe = state.BusAddressStrobe;
        _busDataStrobe = state.BusDataStrobe;
        _busIntelMode = state.BusIntelMode;
        _busReading = state.BusReading;
        _busWriting = state.BusWriting;
        _standby = state.Standby;
        _standbyPin = state.StandbyPin;
        _standbySample = state.StandbySample;
        _motorolaMode = state.MotorolaMode;
        _busReadData = state.BusReadData;
        _initialMonthLength = state.InitialMonthLength;
        _autumnAdjustmentDone = state.AutumnAdjustmentDone;
        if (oldIrq != _irq) IrqChanged?.Invoke(_irq);
        if (oldSquareWave != _squareWave) _squareWaveChanged?.Invoke(_squareWave);
        if (oldClockOut != _clockOut) _clockOutChanged?.Invoke(_clockOut);
        _publishedNextClockEvent = NextClockEvent;
        NextClockEventChanged?.Invoke(_publishedNextClockEvent);
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Constants/Master.Constants.cs`

Code à remplacer :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants;

internal static class MasterConstants
{
    internal const int MainBytes = 32768;
    internal const int ShadowBytes = 20480;
    internal const int AndyBytes = 4096;
    internal const int HazelBytes = 8192;
    internal const int BankBytes = 16384;
    internal const int SystemBytes = 131072;
    internal const int CompactSystemBytes = 65536;
    internal const int ShadowStart = 0x3000;
    internal const int RamEnd = 0x8000;
    internal const int AndyEnd = 0x9000;
    internal const int HazelStart = 0xc000;
    internal const int HazelEnd = 0xe000;
    internal const int IoStart = 0xfc00;
    internal const int IoEnd = 0xff00;
    internal const int RomSelect = 0xfe30;
    internal const int AccessControl = 0xfe34;
    internal const byte DisplayShadow = 0x01;
    internal const byte MosShadow = 0x02;
    internal const byte CpuShadow = 0x04;
    internal const byte HazelSelected = 0x08;
    internal const byte InternalTube = 0x10;
    internal const byte InternalBus = 0x20;
    internal const byte TestRom = 0x40;
    internal const byte InterruptRequest = 0x80;
    internal const byte AndySelected = 0x80;
    internal const byte RomSelectMask = 0x8f;
    internal const decimal CompactDriveDiameter = 3.5m;
    internal const int BasicBank = 12;
    internal const int CompactBasicBank = 14;
    internal const int FirstSystemBank = 9;
    internal static IReadOnlyList<int> RamBanks { get; } = [4, 5, 6, 7];
    internal const int CmosBytes = 64;
    internal const byte CmosOscillatorSelection = 0x20;
    internal const byte CmosEnable = 0x40;
    internal const byte CmosAddressStrobe = 0x80;
    internal const byte CmosRead = 0x02;
    internal const byte CmosDataStrobe = 0x04;
    internal const int RegisterBlockBytes = 4;
    internal const int MasterDriveMask = 0x03;
    internal const int MasterDriveReset = 0x04;
    internal const int MasterDriveSide = 0x10;
    internal const int MasterDriveDensity = 0x20;
    internal const int BbcDriveReset = 0x20;
    internal const int BbcDriveSide = 0x04;
    internal const int BbcDriveDensity = 0x08;
    internal const int BbcDriveRegisters = 0xfe84;
    internal const int LegacyDiskStart = 0xfe80;
    internal const int LegacyDiskEnd = 0xfea0;
    internal const int LegacyAdcStart = 0xfec0;
    internal const int LegacyAdcEnd = 0xfee0;
    internal const int UnusedUlaStart = 0xfe2c;
    internal const int DiskControl = 0xfe24;
    internal const int DiskRegisters = 0xfe28;
    internal const int AdcStart = 0xfe18;
    internal const int EconetStation = 0xfe38;
    internal const int EconetNmiEnable = 0xfe3c;
    internal const int TubeStart = 0xfee0;
    internal const int TubeEnd = 0xfef0;
    internal const int TubeClockMultiplier = 2;
}
```

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants;

internal static class MasterConstants
{
    internal const int StateVersion = 1;
    internal const int MainBytes = 32768;
    internal const int ShadowBytes = 20480;
    internal const int AndyBytes = 4096;
    internal const int HazelBytes = 8192;
    internal const int BankBytes = 16384;
    internal const int SystemBytes = 131072;
    internal const int CompactSystemBytes = 65536;
    internal const int ShadowStart = 0x3000;
    internal const int RamEnd = 0x8000;
    internal const int AndyEnd = 0x9000;
    internal const int HazelStart = 0xc000;
    internal const int HazelEnd = 0xe000;
    internal const int IoStart = 0xfc00;
    internal const int IoEnd = 0xff00;
    internal const int RomSelect = 0xfe30;
    internal const int AccessControl = 0xfe34;
    internal const byte DisplayShadow = 0x01;
    internal const byte MosShadow = 0x02;
    internal const byte CpuShadow = 0x04;
    internal const byte HazelSelected = 0x08;
    internal const byte InternalTube = 0x10;
    internal const byte InternalBus = 0x20;
    internal const byte TestRom = 0x40;
    internal const byte InterruptRequest = 0x80;
    internal const byte AndySelected = 0x80;
    internal const byte RomSelectMask = 0x8f;
    internal const decimal CompactDriveDiameter = 3.5m;
    internal const int BasicBank = 12;
    internal const int CompactBasicBank = 14;
    internal const int FirstSystemBank = 9;
    internal static IReadOnlyList<int> RamBanks { get; } = [4, 5, 6, 7];
    internal const int CmosBytes = 64;
    internal const byte CmosOscillatorSelection = 0x20;
    internal const byte CmosEnable = 0x40;
    internal const byte CmosAddressStrobe = 0x80;
    internal const byte CmosRead = 0x02;
    internal const byte CmosDataStrobe = 0x04;
    internal const int RegisterBlockBytes = 4;
    internal const int MasterDriveMask = 0x03;
    internal const int MasterDriveReset = 0x04;
    internal const int MasterDriveSide = 0x10;
    internal const int MasterDriveDensity = 0x20;
    internal const int BbcDriveReset = 0x20;
    internal const int BbcDriveSide = 0x04;
    internal const int BbcDriveDensity = 0x08;
    internal const int BbcDriveRegisters = 0xfe84;
    internal const int LegacyDiskStart = 0xfe80;
    internal const int LegacyDiskEnd = 0xfea0;
    internal const int LegacyAdcStart = 0xfec0;
    internal const int LegacyAdcEnd = 0xfee0;
    internal const int UnusedUlaStart = 0xfe2c;
    internal const int DiskControl = 0xfe24;
    internal const int DiskRegisters = 0xfe28;
    internal const int AdcStart = 0xfe18;
    internal const int EconetStation = 0xfe38;
    internal const int EconetNmiEnable = 0xfe3c;
    internal const int TubeStart = 0xfee0;
    internal const int TubeEnd = 0xfef0;
    internal const int TubeClockMultiplier = 2;
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Contracts/Master.Memory.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;

internal sealed record MasterMemoryState(int Version, byte[] Shadow, byte[] Andy, byte[] Hazel,
    byte RomSelect, byte AccessControl);
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Contracts/Master.Clock.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;

internal sealed record MasterClockState(int Version, Hd146818State Clock,
    byte PortA, byte PortB, byte Latch, bool Enabled);
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Services/Master.Memory.cs`

Code à remplacer :

```csharp
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>LYNNE (20 Kio), ANDY (4 Kio) et HAZEL (8 Kio) ; le MOS sélectionne les accès par ACCCON et ROMSEL.</summary>
internal sealed class MasterMemory
{
    private readonly byte[] _shadow = new byte[C.ShadowBytes];
    private readonly byte[] _andy = new byte[C.AndyBytes];
    private readonly byte[] _hazel = new byte[C.HazelBytes];
    internal byte RomSelect { get; private set; }
    internal byte AccessControl { get; private set; }
    internal bool Irq => (AccessControl & C.InterruptRequest) != 0;
    internal Action<bool>? IrqChanged { get; set; }
    internal bool TestRom(ushort address) => address is >= C.IoStart and < C.IoEnd && (AccessControl & C.TestRom) != 0;
    internal void Select(ushort address, byte value)
    {
        if ((address & ~3) == C.RomSelect) RomSelect = (byte)(value & C.RomSelectMask);
        else if ((address & ~3) == C.AccessControl)
        {
            var previous = Irq;
            AccessControl = value;
            if (previous != Irq) IrqChanged?.Invoke(Irq);
        }
    }
    private bool Shadow(ushort address, ushort instruction) => address is >= C.ShadowStart and < C.RamEnd
        && ((instruction is >= C.HazelStart and < C.HazelEnd && (AccessControl & C.HazelSelected) == 0)
            ? (AccessControl & C.MosShadow) != 0 : (AccessControl & C.CpuShadow) != 0);
    internal bool Private(ushort address) => address is >= C.RamEnd and < C.AndyEnd && (RomSelect & C.AndySelected) != 0
        || address is >= C.HazelStart and < C.HazelEnd && (AccessControl & C.HazelSelected) != 0;
    internal byte Read(ushort address, ushort instruction, byte[] main) => Private(address)
        ? address < C.AndyEnd ? _andy[address - C.RamEnd] : _hazel[address - C.HazelStart]
        : Shadow(address, instruction) ? _shadow[address - C.ShadowStart] : main[address];
    internal void Write(ushort address, ushort instruction, byte value, byte[] main)
    {
        if (Private(address)) { if (address < C.AndyEnd) _andy[address - C.RamEnd] = value; else _hazel[address - C.HazelStart] = value; }
        else if (Shadow(address, instruction)) _shadow[address - C.ShadowStart] = value;
        else main[address] = value;
    }
    internal byte ReadVideo(int address, byte[] main) => address is >= C.ShadowStart and < C.RamEnd && (AccessControl & C.DisplayShadow) != 0 ? _shadow[address - C.ShadowStart] : main[address & (C.MainBytes - 1)];
    internal void Reset(bool cold)
    {
        var previous = Irq;
        RomSelect = 0; AccessControl = 0;
        if (previous) IrqChanged?.Invoke(false);
        if (cold) { Array.Clear(_shadow); Array.Clear(_andy); Array.Clear(_hazel); }
    }
}
```

Nouveau code complet :

```csharp
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>LYNNE (20 Kio), ANDY (4 Kio) et HAZEL (8 Kio) ; le MOS sélectionne les accès par ACCCON et ROMSEL.</summary>
internal sealed partial class MasterMemory
{
    private readonly byte[] _shadow = new byte[C.ShadowBytes];
    private readonly byte[] _andy = new byte[C.AndyBytes];
    private readonly byte[] _hazel = new byte[C.HazelBytes];
    internal byte RomSelect { get; private set; }
    internal byte AccessControl { get; private set; }
    internal bool Irq => (AccessControl & C.InterruptRequest) != 0;
    internal Action<bool>? IrqChanged { get; set; }
    internal bool TestRom(ushort address) => address is >= C.IoStart and < C.IoEnd && (AccessControl & C.TestRom) != 0;
    internal void Select(ushort address, byte value)
    {
        if ((address & ~3) == C.RomSelect) RomSelect = (byte)(value & C.RomSelectMask);
        else if ((address & ~3) == C.AccessControl)
        {
            var previous = Irq;
            AccessControl = value;
            if (previous != Irq) IrqChanged?.Invoke(Irq);
        }
    }
    private bool Shadow(ushort address, ushort instruction) => address is >= C.ShadowStart and < C.RamEnd
        && ((instruction is >= C.HazelStart and < C.HazelEnd && (AccessControl & C.HazelSelected) == 0)
            ? (AccessControl & C.MosShadow) != 0 : (AccessControl & C.CpuShadow) != 0);
    internal bool Private(ushort address) => address is >= C.RamEnd and < C.AndyEnd && (RomSelect & C.AndySelected) != 0
        || address is >= C.HazelStart and < C.HazelEnd && (AccessControl & C.HazelSelected) != 0;
    internal byte Read(ushort address, ushort instruction, byte[] main) => Private(address)
        ? address < C.AndyEnd ? _andy[address - C.RamEnd] : _hazel[address - C.HazelStart]
        : Shadow(address, instruction) ? _shadow[address - C.ShadowStart] : main[address];
    internal void Write(ushort address, ushort instruction, byte value, byte[] main)
    {
        if (Private(address)) { if (address < C.AndyEnd) _andy[address - C.RamEnd] = value; else _hazel[address - C.HazelStart] = value; }
        else if (Shadow(address, instruction)) _shadow[address - C.ShadowStart] = value;
        else main[address] = value;
    }
    internal byte ReadVideo(int address, byte[] main) => address is >= C.ShadowStart and < C.RamEnd && (AccessControl & C.DisplayShadow) != 0 ? _shadow[address - C.ShadowStart] : main[address & (C.MainBytes - 1)];
    internal void Reset(bool cold)
    {
        var previous = Irq;
        RomSelect = 0; AccessControl = 0;
        if (previous) IrqChanged?.Invoke(false);
        if (cold) { Array.Clear(_shadow); Array.Clear(_andy); Array.Clear(_hazel); }
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Services/Master.Clock.cs`

Code à remplacer :

```csharp
using R = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>Câblage CMOS du BBC Master sur le VIA et son bus lent.</summary>
internal sealed class MasterClock
{
    private readonly Hd146818 _clock = new(BbcMicroModelConstants.CpuFrequencyHz);
    private readonly Func<long> _referenceClock;
    private byte _portA;
    private byte _portB;
    private byte _latch;
    private bool _enabled;
    internal bool Irq => _clock.Irq;
    internal long? NextClockEvent => _clock.NextClockEvent;
    internal Action<bool>? IrqChanged { set => _clock.IrqChanged = value; }
    internal Action<long?>? NextClockEventChanged { set => _clock.NextClockEventChanged = value; }
    internal void AdvanceTo(long clock) => _clock.AdvanceTo(clock);
    private static ReadOnlySpan<byte> Configuration => [0, 0xfe, 0, 0xeb, 0, 0xc9, 0xff, 0xff, 0x12, 0, 0x17, 0xc8, 0x1e, 5, 0, 0x35, 0xa6];
    internal MasterClock(byte station = 0, byte filingSystem = 9, Func<long>? referenceClock = null)
    {
        _referenceClock = referenceClock ?? (() => 0);
        _clock.SetPowerSense(true);
        _clock.WriteRegister(R.StatusA, C.CmosOscillatorSelection);
        _clock.WriteRegister(R.StatusB, R.TwentyFourHour);
        var registers = _clock.Export();
        Configuration.CopyTo(registers.AsSpan(R.ConfigurationStart));
        registers[R.ConfigurationStart] = station;
        registers[R.ConfigurationStart + 5] = (byte)(0xc0 | filingSystem);
        _clock.Import(registers);
        InitializeCalendar();
    }
    internal void Address(byte portB, byte portA)
    {
        Synchronize();
        _portA = portA;
        _portB = portB;
        _enabled = (portB & C.CmosEnable) != 0;
        DriveBus();
    }
    internal void Update(byte latch, byte portA)
    {
        Synchronize();
        _portA = portA;
        _latch = latch;
        DriveBus();
    }
    private void DriveBus() => _clock.SetBus(_portA, _enabled, (_portB & C.CmosAddressStrobe) != 0,
        (_latch & C.CmosDataStrobe) != 0, (_latch & C.CmosRead) != 0);
    internal byte ReadBus() => _clock.DrivingDataBus ? _clock.DataBus : byte.MaxValue;
    internal byte ReadRegister(int address) { Synchronize(); return _clock.ReadRegister(address); }
    internal void WriteRegister(int address, byte value) { Synchronize(); _clock.WriteRegister(address, value); }
    internal byte[] Export() { Synchronize(); return _clock.Export(); }
    internal void Import(ReadOnlySpan<byte> bytes)
    {
        Synchronize();
        _clock.Import(bytes);
        // The battery-backed clock is seeded by its owner, never by the reusable chip.
        // Older CMOS files contain configuration, not a timestamp of when the machine was stopped.
        _clock.WriteRegister(R.StatusA, (byte)((_clock.ReadRegister(R.StatusA) & R.LowNibble) | C.CmosOscillatorSelection));
        InitializeCalendar();
    }

    private void Synchronize() => _clock.AdvanceTo(_referenceClock());

    private void InitializeCalendar()
    {
        var now = DateTime.Now;
        var control = _clock.ReadRegister(R.StatusB);
        _clock.WriteRegister(R.StatusB, (byte)(control | R.StopUpdates));
        byte Encode(int value) => (control & R.BinaryData) != 0 ? (byte)value : (byte)((value / 10 << 4) | value % 10);
        _clock.WriteRegister(R.Seconds, Encode(now.Second));
        _clock.WriteRegister(R.Minutes, Encode(now.Minute));
        var hours = (control & R.TwentyFourHour) != 0 ? Encode(now.Hour)
            : (byte)(Encode((now.Hour + R.HoursPerHalfDay - 1) % R.HoursPerHalfDay + 1)
                | (now.Hour >= R.HoursPerHalfDay ? R.Afternoon : 0));
        _clock.WriteRegister(R.Hours, hours);
        _clock.WriteRegister(R.DayOfWeek, Encode((int)now.DayOfWeek + 1));
        _clock.WriteRegister(R.Day, Encode(now.Day));
        _clock.WriteRegister(R.Month, Encode(now.Month));
        _clock.WriteRegister(R.Year, Encode(now.Year % R.CenturyYears));
        _clock.WriteRegister(R.StatusB, control);
    }
}
```

Nouveau code complet :

```csharp
using R = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>Câblage CMOS du BBC Master sur le VIA et son bus lent.</summary>
internal sealed partial class MasterClock
{
    private readonly Hd146818 _clock = new(BbcMicroModelConstants.CpuFrequencyHz);
    private readonly Func<long> _referenceClock;
    private byte _portA;
    private byte _portB;
    private byte _latch;
    private bool _enabled;
    internal bool Irq => _clock.Irq;
    internal long? NextClockEvent => _clock.NextClockEvent;
    internal Action<bool>? IrqChanged { set => _clock.IrqChanged = value; }
    internal Action<long?>? NextClockEventChanged { set => _clock.NextClockEventChanged = value; }
    internal void AdvanceTo(long clock) => _clock.AdvanceTo(clock);
    private static ReadOnlySpan<byte> Configuration => [0, 0xfe, 0, 0xeb, 0, 0xc9, 0xff, 0xff, 0x12, 0, 0x17, 0xc8, 0x1e, 5, 0, 0x35, 0xa6];
    internal MasterClock(byte station = 0, byte filingSystem = 9, Func<long>? referenceClock = null)
    {
        _referenceClock = referenceClock ?? (() => 0);
        _clock.SetPowerSense(true);
        _clock.WriteRegister(R.StatusA, C.CmosOscillatorSelection);
        _clock.WriteRegister(R.StatusB, R.TwentyFourHour);
        var registers = _clock.Export();
        Configuration.CopyTo(registers.AsSpan(R.ConfigurationStart));
        registers[R.ConfigurationStart] = station;
        registers[R.ConfigurationStart + 5] = (byte)(0xc0 | filingSystem);
        _clock.Import(registers);
        InitializeCalendar();
    }
    internal void Address(byte portB, byte portA)
    {
        Synchronize();
        _portA = portA;
        _portB = portB;
        _enabled = (portB & C.CmosEnable) != 0;
        DriveBus();
    }
    internal void Update(byte latch, byte portA)
    {
        Synchronize();
        _portA = portA;
        _latch = latch;
        DriveBus();
    }
    private void DriveBus() => _clock.SetBus(_portA, _enabled, (_portB & C.CmosAddressStrobe) != 0,
        (_latch & C.CmosDataStrobe) != 0, (_latch & C.CmosRead) != 0);
    internal byte ReadBus() => _clock.DrivingDataBus ? _clock.DataBus : byte.MaxValue;
    internal byte ReadRegister(int address) { Synchronize(); return _clock.ReadRegister(address); }
    internal void WriteRegister(int address, byte value) { Synchronize(); _clock.WriteRegister(address, value); }
    internal byte[] Export() { Synchronize(); return _clock.Export(); }
    internal void Import(ReadOnlySpan<byte> bytes)
    {
        Synchronize();
        _clock.Import(bytes);
        // The battery-backed clock is seeded by its owner, never by the reusable chip.
        // Older CMOS files contain configuration, not a timestamp of when the machine was stopped.
        _clock.WriteRegister(R.StatusA, (byte)((_clock.ReadRegister(R.StatusA) & R.LowNibble) | C.CmosOscillatorSelection));
        InitializeCalendar();
    }

    private void Synchronize() => _clock.AdvanceTo(_referenceClock());

    private void InitializeCalendar()
    {
        var now = DateTime.Now;
        var control = _clock.ReadRegister(R.StatusB);
        _clock.WriteRegister(R.StatusB, (byte)(control | R.StopUpdates));
        byte Encode(int value) => (control & R.BinaryData) != 0 ? (byte)value : (byte)((value / 10 << 4) | value % 10);
        _clock.WriteRegister(R.Seconds, Encode(now.Second));
        _clock.WriteRegister(R.Minutes, Encode(now.Minute));
        var hours = (control & R.TwentyFourHour) != 0 ? Encode(now.Hour)
            : (byte)(Encode((now.Hour + R.HoursPerHalfDay - 1) % R.HoursPerHalfDay + 1)
                | (now.Hour >= R.HoursPerHalfDay ? R.Afternoon : 0));
        _clock.WriteRegister(R.Hours, hours);
        _clock.WriteRegister(R.DayOfWeek, Encode((int)now.DayOfWeek + 1));
        _clock.WriteRegister(R.Day, Encode(now.Day));
        _clock.WriteRegister(R.Month, Encode(now.Month));
        _clock.WriteRegister(R.Year, Encode(now.Year % R.CenturyYears));
        _clock.WriteRegister(R.StatusB, control);
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Services/Master.Memory.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

internal sealed partial class MasterMemory
{
    internal MasterMemoryState CaptureState() => new(C.StateVersion, (byte[])_shadow.Clone(),
        (byte[])_andy.Clone(), (byte[])_hazel.Clone(), RomSelect, AccessControl);

    internal void RestoreState(MasterMemoryState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.StateVersion || state.Shadow?.Length != _shadow.Length
            || state.Andy?.Length != _andy.Length || state.Hazel?.Length != _hazel.Length
            || (state.RomSelect & ~C.RomSelectMask) != 0)
            throw new ArgumentException(nameof(state));
        bool previous = Irq;
        state.Shadow.CopyTo(_shadow, 0);
        state.Andy.CopyTo(_andy, 0);
        state.Hazel.CopyTo(_hazel, 0);
        RomSelect = state.RomSelect;
        AccessControl = state.AccessControl;
        if (previous != Irq) IrqChanged?.Invoke(Irq);
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Common/Services/Master.Clock.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

internal sealed partial class MasterClock
{
    internal MasterClockState CaptureState()
    {
        Synchronize();
        return new(C.StateVersion, _clock.CaptureState(), _portA, _portB, _latch, _enabled);
    }

    internal void RestoreState(MasterClockState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.StateVersion || state.Enabled != ((state.PortB & C.CmosEnable) != 0))
            throw new ArgumentException(nameof(state));
        _portA = state.PortA;
        _portB = state.PortB;
        _latch = state.Latch;
        _enabled = state.Enabled;
        // Restore the latched chip bus directly: SetBus or Import would create edges or reseed the calendar.
        _clock.RestoreState(state.Clock);
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/Bbc.Micro.State.Constants.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

internal static class BbcMicroStateConstants
{
    internal const int Version = 1;
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/User.Port.Pointer.Constants.cs`

Code à remplacer :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

/// <summary>Broches des connecteurs et adaptation des déplacements hôtes ; aucune fréquence de puce ajoutée.</summary>
internal static class UserPortPointerConstants
{
    internal const string ConnectedOption = "acornemu.userPort.pointer";
    internal const string Group = "Emulation.Tab.Mouse";
    internal const string EnabledLabel = "Emulation.Value.Enabled";
    // Fenêtre initiale de rééchantillonnage avant de disposer de deux instants d'entrée.
    // Les fenêtres suivantes suivent les cycles réellement écoulés entre les entrées hôtes.
    // Ce n'est ni une horloge physique de souris ni une limite de débit des fronts.
    internal const int InitialHostSampleCycles = 2048;
    internal const byte UserX = 0x01, UserY = 0x04;
    internal const byte UserLeft = 0x20, UserMiddle = 0x40, UserRight = 0x80;
    internal const byte CompactX = 0x08, CompactY = 0x10;
    internal const byte CompactLeft = 0x01, CompactMiddle = 0x02, CompactRight = 0x04;
}
```

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

/// <summary>Broches des connecteurs et adaptation des déplacements hôtes ; aucune fréquence de puce ajoutée.</summary>
internal static class UserPortPointerConstants
{
    internal const int StateVersion = 1;
    internal const string ConnectedOption = "acornemu.userPort.pointer";
    internal const string Group = "Emulation.Tab.Mouse";
    internal const string EnabledLabel = "Emulation.Value.Enabled";
    // Fenêtre initiale de rééchantillonnage avant de disposer de deux instants d'entrée.
    // Les fenêtres suivantes suivent les cycles réellement écoulés entre les entrées hôtes.
    // Ce n'est ni une horloge physique de souris ni une limite de débit des fronts.
    internal const int InitialHostSampleCycles = 2048;
    internal const byte UserX = 0x01, UserY = 0x04;
    internal const byte UserLeft = 0x20, UserMiddle = 0x40, UserRight = 0x80;
    internal const byte CompactX = 0x08, CompactY = 0x10;
    internal const byte CompactLeft = 0x01, CompactMiddle = 0x02, CompactRight = 0x04;
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Contracts/User.Port.Pointer.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

internal sealed record UserPortMotionState(long Start, long Duration, long Total, long Emitted, long Remaining);
internal sealed record UserPortPointerState(int Version, byte XMask, byte YMask, byte LeftMask,
    byte MiddleMask, byte RightMask, UserPortMotionState X, UserPortMotionState Y, long LastInputTime,
    long SampleCycles, bool HasInputTime, bool PhaseX, bool PhaseY, byte PortB, long Time);
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/User.Port.Pointer.cs`

Code à remplacer :

```csharp
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.UserPortPointerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Adaptation des entrées hôtes aux broches du port utilisateur, sans sondage du VIA.</summary>
/// <remarks>Les compteurs bornés représentent les déplacements hôtes à rééchantillonner, pas une FIFO
/// ajoutée au matériel. Les fronts de quadrature entrent dans le VIA à leur échéance ; ses registres,
/// modes, interruptions et horloges restent entièrement possédés par le circuit existant.</remarks>
internal sealed class UserPortPointer
{
    private readonly byte _xMask, _yMask, _leftMask, _middleMask, _rightMask;
    private readonly Action<bool> _setCb1, _setCb2;
    private Motion _x, _y;
    private long _lastInputTime;
    private long _sampleCycles = C.InitialHostSampleCycles;
    private bool _hasInputTime;
    private bool _phaseX, _phaseY;
    private long _nextSignal = long.MaxValue;
    internal byte PortB { get; private set; } = byte.MaxValue;
    internal long Time { get; private set; }
    internal long? NextSignal => _nextSignal == long.MaxValue ? null : _nextSignal;
    internal Action<long?>? NextSignalChanged { get; set; }
    internal Action<bool>? Pb6Changed { get; set; }

    internal UserPortPointer(bool acornPinout, Action<bool> setCb1, Action<bool> setCb2)
    {
        (_xMask, _yMask, _leftMask, _middleMask, _rightMask) = acornPinout
            ? (C.CompactX, C.CompactY, C.CompactLeft, C.CompactMiddle, C.CompactRight)
            : (C.UserX, C.UserY, C.UserLeft, C.UserMiddle, C.UserRight);
        _setCb1 = setCb1;
        _setCb2 = setCb2;
    }

    internal void SetInput(EmulationPointerState pointer, long time)
    {
        AdvanceTo(time);
        var buttons = _leftMask | _middleMask | _rightMask;
        var previous = PortB;
        PortB = (byte)((PortB | buttons)
            & ~(pointer.Left ? _leftMask : 0) & ~(pointer.Middle ? _middleMask : 0) & ~(pointer.Right ? _rightMask : 0));
        if (((previous ^ PortB) & 0x40) != 0) Pb6Changed?.Invoke((PortB & 0x40) != 0);
        if (_hasInputTime && time > _lastInputTime) _sampleCycles = time - _lastInputTime;
        _lastInputTime = time;
        _hasInputTime = true;
        // Les deltas décrivent le mouvement sur un intervalle d'entrée, pas un ordre de
        // faire tourner une roue à débit constant jusqu'à épuisement d'une file.
        _x.Schedule(pointer.DeltaX, time, _sampleCycles);
        _y.Schedule(pointer.DeltaY, time, _sampleCycles);
        SetNext(Math.Min(_x.Next, _y.Next));
    }

    internal void AdvanceTo(long time)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(time, Time);
        while (_nextSignal <= time && _nextSignal != long.MaxValue)
        {
            Time = _nextSignal;
            var x = _x.Next == Time;
            var y = _y.Next == Time;
            if (x)
            {
                _phaseX = !_phaseX;
                SetDirection(_xMask, _x.Positive ? !_phaseX : _phaseX);
                _x.Step();
            }
            if (y)
            {
                _phaseY = !_phaseY;
                SetDirection(_yMask, _y.Positive ? _phaseY : !_phaseY);
                _y.Step();
            }
            // Les données des deux axes sont stables avant les fronts d'entrée.
            if (x) _setCb1(_phaseX);
            if (y) _setCb2(_phaseY);
            SetNext(Math.Min(_x.Next, _y.Next));
        }
        Time = time;
    }

    /// <summary>Réapplique les niveaux lors du raccordement ou du reset du récepteur, sans déplacer la souris.</summary>
    internal void SynchronizePins() { _setCb1(_phaseX); _setCb2(_phaseY); }

    private void SetDirection(byte mask, bool high) => PortB = high ? (byte)(PortB | mask) : (byte)(PortB & ~mask);

    /// <summary>Répartit les déplacements relatifs reçus sur leur fenêtre temporelle, axe par axe.</summary>
    private struct Motion
    {
        private long _start, _duration, _total, _emitted, _remaining;
        internal readonly bool Positive => _remaining > 0;
        internal readonly long Next => _remaining == 0 ? long.MaxValue
            : checked(_start + ((_emitted + 1) * _duration + _total - 1) / _total);

        internal void Schedule(int delta, long time, long duration)
        {
            // Une arrivée anticipée peut recouvrir la fin du lot précédent. Conserver son
            // déplacement restant, mais le répartir dans la nouvelle fenêtre sans dette temporelle.
            _remaining = Math.Clamp(_remaining + delta, int.MinValue, int.MaxValue);
            _total = Math.Abs(_remaining);
            _emitted = 0;
            _start = time;
            _duration = duration;
        }

        internal void Step() { _remaining -= Math.Sign(_remaining); _emitted++; }
    }

    private void SetNext(long time)
    {
        if (_nextSignal == time) return;
        _nextSignal = time;
        NextSignalChanged?.Invoke(NextSignal);
    }
}
```

Nouveau code complet :

```csharp
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.UserPortPointerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Adaptation des entrées hôtes aux broches du port utilisateur, sans sondage du VIA.</summary>
/// <remarks>Les compteurs bornés représentent les déplacements hôtes à rééchantillonner, pas une FIFO
/// ajoutée au matériel. Les fronts de quadrature entrent dans le VIA à leur échéance ; ses registres,
/// modes, interruptions et horloges restent entièrement possédés par le circuit existant.</remarks>
internal sealed partial class UserPortPointer
{
    private readonly byte _xMask, _yMask, _leftMask, _middleMask, _rightMask;
    private readonly Action<bool> _setCb1, _setCb2;
    private Motion _x, _y;
    private long _lastInputTime;
    private long _sampleCycles = C.InitialHostSampleCycles;
    private bool _hasInputTime;
    private bool _phaseX, _phaseY;
    private long _nextSignal = long.MaxValue;
    internal byte PortB { get; private set; } = byte.MaxValue;
    internal long Time { get; private set; }
    internal long? NextSignal => _nextSignal == long.MaxValue ? null : _nextSignal;
    internal Action<long?>? NextSignalChanged { get; set; }
    internal Action<bool>? Pb6Changed { get; set; }

    internal UserPortPointer(bool acornPinout, Action<bool> setCb1, Action<bool> setCb2)
    {
        (_xMask, _yMask, _leftMask, _middleMask, _rightMask) = acornPinout
            ? (C.CompactX, C.CompactY, C.CompactLeft, C.CompactMiddle, C.CompactRight)
            : (C.UserX, C.UserY, C.UserLeft, C.UserMiddle, C.UserRight);
        _setCb1 = setCb1;
        _setCb2 = setCb2;
    }

    internal void SetInput(EmulationPointerState pointer, long time)
    {
        AdvanceTo(time);
        var buttons = _leftMask | _middleMask | _rightMask;
        var previous = PortB;
        PortB = (byte)((PortB | buttons)
            & ~(pointer.Left ? _leftMask : 0) & ~(pointer.Middle ? _middleMask : 0) & ~(pointer.Right ? _rightMask : 0));
        if (((previous ^ PortB) & 0x40) != 0) Pb6Changed?.Invoke((PortB & 0x40) != 0);
        if (_hasInputTime && time > _lastInputTime) _sampleCycles = time - _lastInputTime;
        _lastInputTime = time;
        _hasInputTime = true;
        // Les deltas décrivent le mouvement sur un intervalle d'entrée, pas un ordre de
        // faire tourner une roue à débit constant jusqu'à épuisement d'une file.
        _x.Schedule(pointer.DeltaX, time, _sampleCycles);
        _y.Schedule(pointer.DeltaY, time, _sampleCycles);
        SetNext(Math.Min(_x.Next, _y.Next));
    }

    internal void AdvanceTo(long time)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(time, Time);
        while (_nextSignal <= time && _nextSignal != long.MaxValue)
        {
            Time = _nextSignal;
            var x = _x.Next == Time;
            var y = _y.Next == Time;
            if (x)
            {
                _phaseX = !_phaseX;
                SetDirection(_xMask, _x.Positive ? !_phaseX : _phaseX);
                _x.Step();
            }
            if (y)
            {
                _phaseY = !_phaseY;
                SetDirection(_yMask, _y.Positive ? _phaseY : !_phaseY);
                _y.Step();
            }
            // Les données des deux axes sont stables avant les fronts d'entrée.
            if (x) _setCb1(_phaseX);
            if (y) _setCb2(_phaseY);
            SetNext(Math.Min(_x.Next, _y.Next));
        }
        Time = time;
    }

    /// <summary>Réapplique les niveaux lors du raccordement ou du reset du récepteur, sans déplacer la souris.</summary>
    internal void SynchronizePins() { _setCb1(_phaseX); _setCb2(_phaseY); }

    private void SetDirection(byte mask, bool high) => PortB = high ? (byte)(PortB | mask) : (byte)(PortB & ~mask);

    /// <summary>Répartit les déplacements relatifs reçus sur leur fenêtre temporelle, axe par axe.</summary>
    private partial struct Motion
    {
        private long _start, _duration, _total, _emitted, _remaining;
        internal readonly bool Positive => _remaining > 0;
        internal readonly long Next => _remaining == 0 ? long.MaxValue
            : checked(_start + ((_emitted + 1) * _duration + _total - 1) / _total);

        internal void Schedule(int delta, long time, long duration)
        {
            // Une arrivée anticipée peut recouvrir la fin du lot précédent. Conserver son
            // déplacement restant, mais le répartir dans la nouvelle fenêtre sans dette temporelle.
            _remaining = Math.Clamp(_remaining + delta, int.MinValue, int.MaxValue);
            _total = Math.Abs(_remaining);
            _emitted = 0;
            _start = time;
            _duration = duration;
        }

        internal void Step() { _remaining -= Math.Sign(_remaining); _emitted++; }
    }

    private void SetNext(long time)
    {
        if (_nextSignal == time) return;
        _nextSignal = time;
        NextSignalChanged?.Invoke(NextSignal);
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/User.Port.Pointer.State.cs`

Créer ce fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.UserPortPointerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class UserPortPointer
{
    internal UserPortPointerState CaptureState() => new(C.StateVersion, _xMask, _yMask, _leftMask,
        _middleMask, _rightMask, _x.CaptureState(), _y.CaptureState(), _lastInputTime, _sampleCycles,
        _hasInputTime, _phaseX, _phaseY, PortB, Time);

    internal void RestoreState(UserPortPointerState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.StateVersion || state.XMask != _xMask || state.YMask != _yMask
            || state.LeftMask != _leftMask || state.MiddleMask != _middleMask || state.RightMask != _rightMask
            || state.Time < 0 || state.LastInputTime < 0 || state.SampleCycles <= 0)
            throw new ArgumentException(nameof(state));
        _x.RestoreState(state.X);
        _y.RestoreState(state.Y);
        _lastInputTime = state.LastInputTime;
        _sampleCycles = state.SampleCycles;
        _hasInputTime = state.HasInputTime;
        _phaseX = state.PhaseX;
        _phaseY = state.PhaseY;
        PortB = state.PortB;
        Time = state.Time;
        _nextSignal = Math.Min(_x.Next, _y.Next);
        // VIA pins are restored with the VIA context, without generating a new input edge.
        NextSignalChanged?.Invoke(NextSignal);
    }

    private partial struct Motion
    {
        internal readonly UserPortMotionState CaptureState() => new(_start, _duration, _total, _emitted, _remaining);
        internal void RestoreState(UserPortMotionState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            if (state.Start < 0 || state.Duration < 0 || state.Total < 0 || state.Emitted < 0
                || state.Emitted > state.Total || state.Remaining is < int.MinValue or > int.MaxValue
                || Math.Abs(state.Remaining) != state.Total - state.Emitted
                || (state.Total != 0 && state.Duration == 0))
                throw new ArgumentException(nameof(state));
            _start = state.Start;
            _duration = state.Duration;
            _total = state.Total;
            _emitted = state.Emitted;
            _remaining = state.Remaining;
        }
    }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Contracts/Bbc.Micro.State.cs`

Code à remplacer :

```csharp
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

/// <summary>Données de la carte commune BBC ; la sérialisation est assurée par EmulatorCore.</summary>
internal sealed record BbcMicroState
{
    public required byte[] Ram { get; init; }
    public required ModelBPlusMemoryState? PlusMemory { get; init; }
    public required int CyclesPerFrame { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required Via6522State SystemVia { get; init; }
    public required Via6522State? UserVia { get; init; }
    public required Adc7002State? Adc { get; init; }
    public required KeyboardState Keyboard { get; init; }
    public required SidewaysRamState SidewaysRam { get; init; }
    public required MemoryExtensionState MemoryExtension { get; init; }
    public required AudioState Audio { get; init; }
    public required VideoState Video { get; init; }
    public required SerialState Serial { get; init; }
    public required TapeState Tape { get; init; }
    public required DisksState Disks { get; init; }
    public required EconetState Econet { get; init; }
    public required long MasterClockWakeTick { get; init; }
    public required long WinchesterWakeTick { get; init; }
    public required long AdcWakeTick { get; init; }
    public required byte FireInputs { get; init; }
    public required bool TapeClockRequired { get; init; }
    public required byte Latch { get; init; }
    public required byte SoundDataBus { get; init; }
    public required int KeyboardColumn { get; init; }
    public required long Ticks { get; init; }
    public required long NextFrame { get; init; }
    public required bool Break { get; init; }
    public required BbcInterruptSources InterruptSources { get; init; }
    public required BbcNmiSources NmiSources { get; init; }
    public required bool ViaTrailingEdgePending { get; init; }
}
```

Nouveau code complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

/// <summary>Données de la carte commune BBC ; la sérialisation est assurée par EmulatorCore.</summary>
internal sealed record BbcMicroState
{
    public int Version { get; init; }
    public MasterMemoryState? MasterMemory { get; init; }
    public MasterClockState? MasterClock { get; init; }
    public UserPortPointerState? Pointer { get; init; }
    public long PointerWakeTick { get; init; } = long.MaxValue;
    public required byte[] Ram { get; init; }
    public required ModelBPlusMemoryState? PlusMemory { get; init; }
    public required int CyclesPerFrame { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required Via6522State SystemVia { get; init; }
    public required Via6522State? UserVia { get; init; }
    public required Adc7002State? Adc { get; init; }
    public required KeyboardState Keyboard { get; init; }
    public required SidewaysRamState SidewaysRam { get; init; }
    public required MemoryExtensionState MemoryExtension { get; init; }
    public required AudioState Audio { get; init; }
    public required VideoState Video { get; init; }
    public required SerialState Serial { get; init; }
    public required TapeState Tape { get; init; }
    public required DisksState Disks { get; init; }
    public required EconetState Econet { get; init; }
    public required long MasterClockWakeTick { get; init; }
    public required long WinchesterWakeTick { get; init; }
    public required long AdcWakeTick { get; init; }
    public required byte FireInputs { get; init; }
    public required bool TapeClockRequired { get; init; }
    public required byte Latch { get; init; }
    public required byte SoundDataBus { get; init; }
    public required int KeyboardColumn { get; init; }
    public required long Ticks { get; init; }
    public required long NextFrame { get; init; }
    public required bool Break { get; init; }
    public required BbcInterruptSources InterruptSources { get; init; }
    public required BbcNmiSources NmiSources { get; init; }
    public required bool ViaTrailingEdgePending { get; init; }
}
```


### Raccordement état : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.State.cs`

Code à remplacer :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine
{
    // Les autres assemblages seront raccordés avec leurs données propres ; ne pas
    // proposer de sauvegarde partielle lorsqu'un de leurs composants est présent.
    public Type? StateType => _masterMemory is null && _tube is null
        && !_compact && !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        return new BbcMicroState
        {
            Ram = (byte[])_ram.Clone(),
            PlusMemory = _plusMemory?.CaptureState(),
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _masterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || (_plusMemory is null) != (saved.PlusMemory is null))
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        if (_plusMemory is not null) _plusMemory.RestoreState(saved.PlusMemory!);
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _masterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}
```

Nouveau code complet :

```csharp
using S = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine
{
    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => _tube is null
        && !_compact && !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        var masterClock = _masterClock?.CaptureState();
        return new BbcMicroState
        {
            Version = S.Version,
            MasterMemory = _masterMemory?.CaptureState(),
            MasterClock = masterClock,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = _plusMemory?.CaptureState(),
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _masterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Version is not (0 or S.Version)
            || (_masterMemory is not null && saved.Version != S.Version)
            || (_masterMemory is null) != (saved.MasterMemory is null)
            || (_masterClock is null) != (saved.MasterClock is null)
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || (_plusMemory is null) != (saved.PlusMemory is null))
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _masterMemory?.RestoreState(saved.MasterMemory!);
        _masterClock?.RestoreState(saved.MasterClock!);
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        if (_plusMemory is not null) _plusMemory.RestoreState(saved.PlusMemory!);
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _masterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}
```


## Enregistrement de la partie Elite et reprise des mesures

Le contexte Master est désormais raccordé dans le code. Le banc enregistre la partie d'Elite en mode PrepareState, puis recharge le même fichier pour chaque mesure. La vérification demandée est l'utilisation réelle de cette sauvegarde avec le jeu.

Fichier : `artifacts/Tests_Machines/Acorn/BBC Master 128/Benchmarks/Bbc.Master.128.Fps.Reference.cs`.

Code à remplacer :

```csharp
            Console.WriteLine($"{config} {mode}: preparing deterministic cold boot.");
            BootGame(machine);
            if (config == "Prepare")
            {
                Capture(machine, "Bbc.Master.128.Elite.Loaded");
                Console.WriteLine("Master Elite loading scene captured.");
                return 0;
            }
            EnterFlight(machine);
            if (config == "PrepareScene")
            {
                Capture(machine, "Bbc.Master.128.Elite.Scene.F2");
                Console.WriteLine("Master Elite flight scene captured.");
                return 0;
            }
            string? statePath = null;

```

Nouveau code :

```csharp
            string statePath = Root + "/States/Bbc.Master.128.Elite.json";
            if (config.StartsWith("Prepare", StringComparison.Ordinal))
            {
                BootGame(machine);
                if (config == "Prepare")
                {
                    Capture(machine, "Bbc.Master.128.Elite.Loaded");
                    Console.WriteLine("Master Elite loading scene captured.");
                    return 0;
                }
                EnterFlight(machine);
                Capture(machine, "Bbc.Master.128.Elite.Scene.F2");
                if (config == "PrepareState")
                {
                    Directory.CreateDirectory(Root + "/States");
                    File.WriteAllBytes(statePath, JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                    Console.WriteLine("Master Elite complete game state saved: " + statePath);
                }
                return 0;
            }
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);

```

Le résultat FPS indique maintenant SavedState et l'empreinte du fichier réellement rechargé.


### Raccordement appliqué

Les fichiers ci-dessus sont effectivement créés/modifiés dans le worktree et compilent en Debug et Release. Le contexte complet est maintenant exposé pour le Master 128 de base par StateType ; EmulatorCore en déduit directement SupportsSaveStates. Les assemblages optionnels non encore couverts (Tube, Compact et Winchester) conservent leur garde existante.

La partie Elite a été enregistrée dans `States/Bbc.Master.128.Elite.json`, puis rechargée par le banc. Les passages FPS sont maintenant effectués à partir de ce fichier, sans démarrage à froid répété. Aucun microbenchmark ou nouveau banc de validation n'est ajouté.


### Reprise effective depuis le state de jeu

La sauvegarde `Bbc.Master.128.Elite.json` a été rechargée en Debug. L'empreinte vidéo initiale `2449652DA286A6806F59A02C0EB294ACBFB51A4AFD86B759B0EFCF5A653917C3`, les 81 629 185 cycles et l'empreinte CPU `DE97BF3644D6EB69CDDAA2AFAAB0BC123602C7370053F459ED40D37CB1F37090` sont identiques à ceux du démarrage ayant servi à préparer la partie. Le jeu avance après restauration ; premier passage interpréteur 45,807 FPS. Les anciennes mesures à froid (47,507 / 9,399 FPS Debug) restent historiques et sont remplacées dans le référentiel par les passages chargés depuis le state.


## Bilan depuis le state complet

Les six passages ont rechargé le fichier d'Elite dont l'empreinte est `4A8C18301B148062F88914F32F10AD7482879E7F46FEFE5EFDF2664AAAEB9286`. Les empreintes CPU et vidéo initiales sont identiques dans les six configurations ; le moteur natif est effectivement actif dans les trois passages dynarec. Aucun échec de restauration ni exception pendant les mesures.

La sauvegarde du Master de base est raccordée dans le code ; le même jeu est désormais réutilisé sans refaire son démarrage. Le contexte garde les mémoires Master, la sélection des banques, le calendrier/CMOS et ses phases de bus, le pointeur éventuel et les états de la carte commune. Les assemblages Tube, Compact ou Winchester restent exclus tant que leurs états propres ne sont pas raccordés.

Problème de performance restant : Release dynarec 42,474 FPS contre 318,022 FPS interpréteur. Pistes : coût du frontend 65C12 par phases, callbacks et synchronisations, traduction prenant en compte la cartographie Master ; 37 041 retraits de bindings sont relevés, sans mesure de coût permettant d'en faire la cause principale. Charge hôte non maîtrisée. Aucun audit ni changement WD1770/MediaEngine lié à cet incident.


## Pourquoi l’avancement du lecteur WD1770 ne compile-t-il pas ?

Build Debug du commit `fe7e2ea355` : CS0034, ligne 228. _tickBaseHalfClock est ulong et la propriété publique HalfClocksPerClock est int (valeur actuelle 2). Convertir explicitement l’incrément positif ; conserver l’addition existante. Le défaut appartient au service de lecteur AcornEmu partagé avec les autres machines qui l’utilisent, pas à la puce WD1770 ni au Dynarec.

**Correction appliquée ; compilation non relancée.**

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Services/Wd1770.Drive.Clock.cs`.

### Code remplacé
```csharp
        _tickBaseHalfClock +=
            Chip.HalfClocksPerClock;
```

### Nouveau code appliqué
```csharp
        _tickBaseHalfClock +=
            checked((ulong)Chip.HalfClocksPerClock);
```
