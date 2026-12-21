# Isolation des instances de machines et de puces

L’état d’exécution appartient à chaque instance en interpréteur et en dynarec. Le monothread exécute toutes les puces de la machine sur son thread d’émulation, y compris plusieurs exemplaires identiques. Il ne fusionne jamais leurs états. L’utilisation de workers supplémentaires appartient à la machine.

## Correction déjà appliquée au dynarec commun

Une arène et un cache d’images sont désormais propres à chaque NativeRuntime. Le conflit reproduit entre les demandes de 16 et 32 Mio était causé par une arène globale. Le nouveau code a été compilé en Debug et validé par 30,001 secondes d’exécution simultanée BBC Micro Model B / Master System dans le même processus, avec une seule DLL Chips : arènes et caches distincts, 32 et 16 Mio, activité native et vidéo sur les deux machines. Résultat : artifacts/Tests_Machines/Concurrent/Results/Concurrent.Debug.Dynarec.After.json.

## Instantané initial : champs statiques candidats

Cet inventaire cible les déclarations de champs statiques modifiables ; il ne constitue pas une preuve d’isolation exhaustive. Les tableaux static readonly sont examinés séparément : un tableau de décodage fixé à l’initialisation peut rester partagé, un tampon de travail ou un état invité ne le peut pas. Les registres de handlers natifs et les compteurs d’identifiants de processus ont une responsabilité distincte et ne sont pas automatiquement supprimés.

### Chips

```text
src/RetroMediaLab.Chips\Common\Dynarec\Runtime\Dynarec.Bindings.cs:34:        private static long _nextInstallSequence;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Power.Vr2.Ta.cs:22:    private static byte[]? _transitions;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Direct3D11\Pvr.Dx11.Renderer.cs:71:    private static long _sharedGeneration;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Pvr.Gles.Draw.cs:725:    private static long _sharedCaptureGeneration;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Pvr.Gl.cs:134:    private static PvrGl? _current;
src/RetroMediaLab.Chips\CPU\Motorola\M68000\Services\Dynarec\C68k.Dynarec.State.cs:32:        private static NativeScalarLayout? _cached;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Vulkan\Pvr.Vulkan.Shader.Compiler.Contracts.cs:6:    private static int _initCount;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Vulkan\Pvr.Vulkan.Context.cs:1136:    private static long _sharedGeneration;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Vulkan\Pvr.Vk.cs:23:    private static int _loaderUsers;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Vulkan\Pvr.Vk.cs:24:    private static nint _loader;
src/RetroMediaLab.Chips\Controllers\NEC\Holly\Modules\PowerVR2\Vulkan\Pvr.Vk.cs:25:    private static Vk? _api;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Fault.Handler.Windows.cs:15:    private static nint _vectoredHandler;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Fault.Handler.Windows.cs:16:    private static delegate* unmanaged[Stdcall]<ExceptionPointers*, int> _previousExceptionHandler;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Host.Runtime.Posix.cs:10:    private static Sh4PosixSignalAction _nextSegvHandler;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Host.Runtime.Posix.cs:13:    private static Sh4PosixSignalAction _nextBusHandler;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Host.Runtime.Posix.cs:113:    private static Action _requestHostExit = null!;
src/RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Fault.Memory.Registry.cs:8:    private static Registration[] _spaces = [];
src/RetroMediaLab.Chips\CPU\Hitachi\SH1\SH7034\Modules\SH1\Services\Dynarec\Sh1.Dynarec.State.cs:31:        private static NativeScalarLayout? _cached;
```

### Machines

```text
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:10:    private static uint _cddaIndex = CddaSize;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:11:    private static int _schedulerId;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:12:    internal static int SenseAsc;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:13:    internal static int SenseAscq;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:14:    internal static int SenseKey;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:15:    private static byte _deviceControl;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:16:    private static bool _commandInterruptPending;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:17:    private static bool _openRequested;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:18:    private static int _scanStep;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:19:    private static uint _setModeOffset;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:20:    private static ReadParameters _readParameters;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:21:    private static PacketCommand _packet;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:24:    private static byte _ataCommand;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:25:    private static Cdda _cdda;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:26:    private static DriveState _state;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:27:    private static GdRomDiscType _discType;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:28:    private static uint _dataWriteMode;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:29:    private static uint _driveSelect;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:30:    private static ErrorRegister _error;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:31:    private static InterruptReasonRegister _interruptReason;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:32:    private static FeaturesRegister _features;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:33:    private static SectorCountRegister _sectorCount;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:34:    private static SectorNumberRegister _sectorNumber;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:35:    private static StatusRegister _status;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:36:    private static ByteCountRegister _byteCount;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\GDROM\Contracts\GdRom.State.cs:37:    private static DriveHardwareInfo _hardware;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\Firmware\Services\Dreamcast.Nv.Memory.cs:13:    private static DreamcastMemoryChip _rom = null!;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\Firmware\Services\Dreamcast.Nv.Memory.cs:14:    private static DreamcastWritableChip _flash = null!;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Hardware\Firmware\Services\Dreamcast.Nv.Memory.cs:17:    private static Bindings _bindings = null!;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Reios.cs:28:    private static DreamcastFirmwareFlash _flashRom;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Reios.cs:29:    private static uint _baseFad = 45150;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Reios.cs:30:    private static bool _descramble;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Reios.cs:31:    private static uint _bootSectors;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Options.cs:12:    private static string _gameId = string.Empty;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Options.cs:13:    private static bool _perGame;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.Session.cs:9:    private static INetworkSession? _service;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.Session.cs:10:    private static Func<INetworkSession>? _createDcNet;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.Session.cs:11:    private static Func<INetworkSession>? _createPicoTcp;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.Session.cs:12:    private static bool _usingDcNet;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:40:    private static DreamcastSwitchTransport? _switchTransport;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:41:    private static string? _switchName;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:42:    private static EmulationNetworks.ServicesConnection? _switchServices;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:43:    private static string? _forwardProfiles;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:44:    private static IAsyncDisposable? _switchBridge;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.cs:46:    private static bool _bridgeDhcp;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Netplay.cs:15:    private static Action<MapleInputState[]>? _updateLocalInput;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Netplay.cs:16:    private static IDreamcastNetplaySession? _session;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Host.Storage.cs:17:    private static IReadOnlyDictionary<string, string> _firmwarePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Host.Storage.cs:18:    private static string _systemDirectory = "";
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Host.Storage.cs:19:    private static string _contentDirectory = "";
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Host.Storage.cs:20:    private static string _saveDirectory = "";
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.GdRom.Hle.cs:75:    private static State _state = new();
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.GdRom.Hle.cs:76:    private static int _schedulerId = -1;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Disc.Drive.cs:9:    private static GdRomDisc? _disc;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Descrambler.cs:9:    private static uint _seed;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Console.State.cs:7:    private static byte _atomiswaveMapleDevices;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Console.State.cs:9:    private static bool _atomiswaveRamTestSkipped;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Console.State.cs:10:    private static int _dmaTag;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Console.State.cs:11:    private static int _dmaStart = -1;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Audio.Output.cs:14:    private static int _writePosition;
src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Audio.Output.cs:15:    private static SubmitSamples? _submit;
```

## Défauts encore présents dans Dreamcast

Le singleton DreamcastEmulator.Instance et les services statiques GD-ROM, firmware, réseau, Maple et configuration empêchent encore l’indépendance de plusieurs instances. Le verrou _dreamcastInUse ne doit être retiré qu’après remplacement de ces propriétaires globaux. Les états console et audio sont traités en premier sans modifier le format de sauvegarde. Ce travail concerne les deux modes CPU, pas seulement le dynarec.


## Corrections appliquées depuis cet instantané

- Dynarec commun : arène, verrou et cache d’images par NativeRuntime ; test simultané réussi.
- Dreamcast : objets console et audio possédés par la board, callback audio lié à son AICA et format de sauvegarde conservé.
- Dreamcast : lecteur de disque possédé par la board, média injecté et précache attaché/détaché sur ce lecteur.
- Chargement Dreamcast : graine locale et tampon de travail propre à chaque appel, rendu au pool dans finally.

Les changements Dreamcast n’ont pas été inclus dans le test BBC/Master System et restent à valider après la fin de leur raccordement. Les références DreamcastEmulator.Instance, le contrôleur GD-ROM, les réglages, Maple, le firmware et le réseau globaux sont encore ouverts. Le verrou interdisant deux Dreamcast reste en place tant que ces propriétaires ne sont pas séparés.

## Avancement de la migration des propriétaires Dreamcast

Le code possède maintenant les objets suivants dans DreamcastEmulator : ConsoleState, AudioOutput, DiscDrive, GdRom, Settings, Options, NvMemory, FirmwareStorage, HostStorage, DriveFirmware, GdRomHle, Reios, Network et Netplay.

- Le contrôleur GD-ROM contient ses registres, ses tampons PIO/DMA, le secteur CDDA et ses identifiants de scheduler. Son bus reçoit le SH-4 et le callback Holly de la board. Le média reçoit son contrôleur.
- Les options contiennent leur valeur configurée, leur surcharge et leur liste de remise à zéro dans le même propriétaire.
- ROM/flash et chemins de fichiers appartiennent à leur board ; la cartographie mémoire reçoit NvMemory et Network explicitement.
- Le firmware HLE reçoit le propriétaire ; le chargeur ELF reçoit explicitement la mémoire de destination.
- BBA, modem, transports, callbacks et netplay sont des objets du réseau de la board. Les services de switch partagés du projet Network ne sont pas modifiés dans ce lot.
- Le chemin DreamcastMachine alternatif conserve son propre SegaGdRomDrive et ne monte plus son image dans le contrôleur de l’autre implémentation.

Maple (ports, périphériques, entrées, VMU, liens physiques et arcade), les événements/sauvegardes de session et les derniers consommateurs de DreamcastEmulator.Instance restent à migrer. Le singleton et la protection _dreamcastInUse sont encore présents : plusieurs Dreamcast ne sont donc pas encore annoncées fonctionnelles. Ces modifications Dreamcast ne sont pas incluses dans le test simultané BBC/Master System et restent à compiler et à valider après la fin des raccordements. Aucune mesure de performance ne leur est attribuée.
## Avancement apres migration Maple et session

Maple, ses peripheriques, les entrees JVS, les sorties haptiques, les evenements, les callbacks hote et les sauvegardes sont maintenant rattaches a leur proprietaire. Les etats sonores VMU sont propres aux peripheriques ; leur format est versione V66. ManagedCore cree sa Dreamcast ; le singleton et la garde globale sont retires des sources. Les routes Holly, RTC, memoire, reseau et tactile utilisent les ressources de la board. Les paragraphes precedents de progression decrivent les etapes intermediaires, pas le statut final actuel.

Validation manquante : compilation des modifications Dreamcast et fonctionnement de plusieurs instances. Le test BBC/Master System valide uniquement les arenes/caches du dynarec. La migration globale ne peut pas etre annoncee terminee sur cette seule preuve.

## Compilation du raccordement Sega

Build cible Debug du module Sega, dependances deja compilees : 0 erreur, 18 avertissements. Le nouvel avertissement du constructeur DMA sans proprietaire est supprime avec ce constructeur inutilise. Les avertissements restants concernent SF7000, Saturn et les boards Z80/Pico ; ils ne prouvent aucun defaut de partage. Cette compilation valide les signatures et raccordements, pas le fonctionnement ni les performances de plusieurs Dreamcast. Aucun test fonctionnel Dreamcast lance dans ce lot.


## Qualification des partages restants apres compilation Sega

Lecture ciblee des declarations statiques de Chips et des machines AcornEmu/SegaEmu. Cette recherche est un reperage statique ; elle ne prouve pas seule toutes les independances ni le fonctionnement concurrent.

| Source | Donnees partagees | Qualification |
| --- | --- | --- |
| Chips/Controllers/NEC/Holly/Modules/PowerVR2/Power.Vr2.Ta.cs | _transitions, TransitionGate | Table fixe de transitions construite une seule fois sous verrou. Les etats courants du TA ne sont pas stockes dans cette table. |
| Chips/CPU/Hitachi/SH4/Sh4.Fault.Memory.Registry.cs | _spaces, Gate | Registre de processus : une Registration contient son Sh4AddressSpace ; publication par Volatile, retrait et attente des lecteurs avant liberation. Ce registre ne remplace pas les memoires par instance. |
| Chips/CPU/Hitachi/SH4/Sh4.Fault.Handler.Windows.cs | handler Windows et precedent | Raccordement aux exceptions du processus. Les adresses sont resolues par le registre des espaces. La presence de ces champs ne signifie pas un CPU invite global. |
| Chips/Controllers/NEC/Holly/Modules/PowerVR2/Vulkan/Pvr.Vk.cs | chargeur natif, API, nombre de clients | Ressource de processus avec LoaderGate et comptage des utilisateurs ; les instances/device Vulkan restent distincts. |
| Chips/Controllers/NEC/Holly/Modules/PowerVR2/Direct3D11/Pvr.Dx11.Renderer.cs ; Pvr.Gles.Draw.cs ; Vulkan/Pvr.Vulkan.Context.cs | generations | Identifiants attribues avec Interlocked.Increment. Ce ne sont pas des registres, buffers ou images invites partages. |
| Chips/Controllers/NEC/Holly/Modules/PowerVR2/Pvr.Gl.cs | _current ThreadStatic | Selection du contexte GL courant du thread hote. Les pointeurs et caches sont membres de PvrGl. Ce mecanisme hote reste a verifier pour les changements de contexte ; il ne doit pas servir a selectionner une machine invitee. |
| Chips/CPU/Hitachi/SH4/Sh4.Host.Notifications.cs | Display, TranslateMessage | Callbacks de notification globaux. Aucun raccordement de ces deux proprietes trouve dans src lors de cette lecture. Ils ne constituent pas un etat invite ; leur configuration future par machine doit toutefois passer par un proprietaire explicite. |
| Chips/CPU/Hitachi/SH4/Sh4.Host.Runtime.Posix.cs | _requestHostExit et anciens handlers | Raccordement de signal de processus. Aucun appel de Setup trouve dans src lors de cette lecture. Une activation future pour plusieurs machines devra definir la fermeture du processus plutot que selectionner implicitement la derniere machine. |

Le relevement cible des champs statiques mutables dans les boards Acorn et Sega hors Dreamcast ne renvoie pas de nouvel etat candidat. Les tables readonly restent a distinguer de leurs eventuelles mutations : leur seule declaration ne suffit pas a prouver leur immutabilite.

Validation acquise : module Sega Debug compile, zero erreur. Validation absente : executions de plusieurs Dreamcast et verification comportementale des etats/peripheriques convertis. Aucun resultat du test BBC/Master System ne couvre ces dernieres modifications.
## Peripheriques et contextes de thread : lecture complementaire

- RFID : Rfid.Reader.Writer.Storage.cs copie MushikingChipData/Vf4CardData dans _cardData de son instance. Les modeles de cartes ne sont pas utilises comme memoire courante.
- JVS/Maple : les consommateurs reperes de NaomiButtons, AtomiswaveButtons et AtomiswaveLightGunButtons lisent les correspondances fixes ; les touches courantes sont dans InputState de la MapleMachine proprietaire.
- Sega lightgun : hc_256/hc_320 sont lus pour calculer le latch de compteur. Le compteur produit appartient au composant d'entree, pas aux tables.
- Owner.Command.Scope.cs : le ThreadStatic _active signale une commande proprietaire sur le thread hote et interdit une nouvelle session d'emulation pendant cette commande. Il ne contient pas une instance de machine.
- Sh4.Core.Registers.cs : les trois ThreadStatic memorisent le mode flottant applique au thread hote. Fpscr et les registres invites restent membres du coeur. Ce cache hote ne constitue pas un registre invite partage.
- Power.Vr2.Ta.Contracts.cs : TaTypeLut.Instance est une table de classification ; la presence du nom Instance ne constitue pas a elle seule un singleton de machine.

La compilation Sega est valide. Le test de deux Dreamcast est hors de la demande utilisateur et ne constitue aucune condition de validation. Le test demande concerne deux machines differentes, BBC Micro et Master System. Il ne faut pas etendre ce resultat aux peripheriques Dreamcast ni annoncer les performances de cette migration.
## Verification des proprietaires : premiers montages multiples

Le perimetre est celui des machines disponibles, pas le lancement impose de deux exemplaires de la meme machine. Deux puces identiques dans un meme montage doivent toutefois posseder chacune leur etat, y compris en mono.

| Montage | Source inspectee | Faits releves dans le code | Limite |
| --- | --- | --- | --- |
| Saturn | Saturn.Machine.cs ; Saturn.Cpu.Workers.cs ; Services/Managed.Core.cs | ManagedCore cree SaturnMemory pour sa Saturn. Deux appels distincts new Sh7095 creent _master et _slave avec leurs bus distincts. ExecuteCpuPair appelle directement les deux CPU lorsque _useCpuWorkers est faux. En multi, chaque worker utilise son CPU ; les deux tranches sont attendues dans finally. CloseCpuWorkers ferme les deux workers ; DisposeMachineResources detruit ensuite les CPU. | Cette lecture ne remplace pas encore la verification transitive de toutes les autres puces Saturn. |
| MegaDrive | MegaDrive.Board.cs ; Buses/MegaDrive.Board.Chip.Wiring.cs ; Board/MegaDrive.Board.Initialization.cs | _mainCpuComponent, _z80, cartographie, callbacks memoire et composants cartridge/CD/audio sont des membres de la board. Le CPU principal est cree avec le bus de cette board. Les tableaux de mapping pointent sur sa work_ram/zram ; les fermetures visent ses composants. | Les autres variantes doivent etre verifiees explicitement ; le code ressemblant ne suffit pas a les declarer verifiees. |
| BBC Master Turbo, coprocesseur | Turbo/Coprocessor/Services/BbcMaster.Turbo.Coprocessor.Board.cs | _ram, _rom et _cpu appartiennent a la board coprocesseur ; le constructeur copie la ROM et cree un Cpu65C102. Dispose detache seulement les callbacks Tube qui correspondent a cette instance, puis detruit son CPU dans finally. | Le raccordement au Master et le chemin worker restent a inspecter. |
| BBC Master 512, coprocesseur | Master512/Coprocessor/Services/BbcMaster.512.Coprocessor.Board.cs | RAM, ROM, refresh, CPU80186 et callbacks sont membres du coprocesseur. Dispose retire les callbacks de cette instance et ferme le CPU dans finally, puis desactive le dispatch Tube proprietaire. | Le raccordement au Master et le chemin worker restent a inspecter. |

Aucune modification fonctionnelle imposee aux montages corrects par cette lecture. La verification des autres machines se poursuit ; aucune revendication exhaustive n'est tiree de ces quatre lignes.
## Variantes Sega : proprietaires de board inspectes individuellement

| Board | CPU membres | Creation video/audio | Fermeture |
| --- | --- | --- | --- |
| Sg1000/SG1000.Board.cs | private CpuZ80<Sg1000Machine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| Sg1000/SG1000II.Board.cs | private CpuZ80<Sg1000IIMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| Sg1000/SG1000II.Ram.Expansion.Board.cs | private CpuZ80<Sg1000IIRamExpansionMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| Sc3000/SC3000.Board.cs | private CpuZ80<Sc3000Machine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| Sf7000/SF7000.Board.cs | private CpuZ80<Sf7000Machine> _z80 | _vdp ligne 100 ; _sound ligne 112 | Dispose ligne 160 |
| MasterSystem/MasterSystem.Board.cs | private CpuZ80<MasterSystemMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| MasterSystem/MasterSystemII.Board.cs | private CpuZ80<MasterSystemIIMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| MarkIII/MarkIII.Board.cs | private CpuZ80<MarkIIIMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| GameGear/GameGear.Board.cs | private CpuZ80<GameGearMachine> _z80 | _vdp ligne 104 ; _sound ligne 116 | Dispose ligne 164 |
| Pico/Pico.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu | _vdp ligne 131 ; _sound ligne 145 | Dispose ligne 211 |
| MegaDrive/MegaDriveII.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu ; private CpuZ80<MegaDriveIIMachine> _z80 | _vdp ligne 142 ; _sound ligne 156 | Dispose ligne 222 |
| MegaCd/MegaCd.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu ; private CpuZ80<MegaCdMachine> _z80 | _vdp ligne 142 ; _sound ligne 156 | Dispose ligne 222 |
| MegaCd/MegaCdII.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu ; private CpuZ80<MegaCdIIMachine> _z80 | _vdp ligne 142 ; _sound ligne 156 | Dispose ligne 222 |
| MegaCd/MegaCdThirtyTwoX.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu ; private CpuZ80<MegaCdThirtyTwoXMachine> _z80 | _vdp ligne 142 ; _sound ligne 156 | Dispose ligne 222 |
| ThirtyTwoX/ThirtyTwoX.Board.cs | private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent ; private Cpu68000<MegaDriveCpuBus> _mainCpu ; private CpuZ80<ThirtyTwoXMachine> _z80 | _vdp ligne 142 ; _sound ligne 156 | Dispose ligne 222 |

Les quinze fichiers ont chacun leurs champs CPU, VDP, son, callbacks et cartographie. Les declarations ne designent pas une instance globale. La creation de SoundUnit a aussi ete lue : ses chips FM et PSG sont des champs, crees par ce SoundUnit ; le PSG integre au VDP passe par le VDP fourni par la board. Cette verification de propriete ne declare pas encore tous les chemins transitifs de chaque chip inspectes. Aucune modification fonctionnelle ni nouveau test dans ce lot.

## Boards Acorn : creations individuelles relevees

| Board | Creation du CPU ou de la puce integree dans ce fichier |
| --- | --- |
| BbcMicro/BbcMicro.ModelA.Board.cs | L154 : Cpu = new Cpu6502(this); |
| BbcMicro/BbcMicro.ModelB.Board.cs | L154 : Cpu = new Cpu6502(this); |
| BbcMicro/BbcMicro.ModelBPlus.Board.cs | L159 : Cpu = new Cpu6502(this); |
| BbcMicro/BbcMicro.ModelBPlus128.Board.cs | L159 : Cpu = new Cpu6502(this); |
| BbcMaster/BbcMaster.128.Board.cs | L166 : Cpu = new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz); |
| BbcMaster/BbcMaster.Turbo.Board.cs | L172 : Cpu = new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz); |
| BbcMaster/BbcMaster.512.Board.cs | L172 : Cpu = new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz); |
| BbcMaster/BbcMaster.ET.Board.cs | L166 : Cpu = new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz); |
| BbcMaster/BbcMaster.Compact.Board.cs | L170 : Cpu = new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz); |
| AcornAtom/Atom.Board.cs | L78 : _cpu = new Cpu6502(this, AtomConstants.CpuClock); |
| AcornElectron/Electron.Board.cs | L33 : _cpu = new Cpu6502(this); |
| A3000/A3000.Board.cs | L92 : _cpu = new CpuArm26(this, Arm26Configuration.Arm2); |
| A3000/A3000.Arm3.Board.cs | L92 : _cpu = new CpuArm26(this, Arm26Configuration.Arm3); |
| Archimedes/Archimedes.Board.cs | L92 : _cpu = new CpuArm26(this, Arm26Configuration.Arm2); |
| Archimedes/Archimedes.Arm3.Board.cs | L92 : _cpu = new CpuArm26(this, Arm26Configuration.Arm3); |
| A3010/A3010.Board.cs | L71 : _integrated = new Arm250(this, rom, ramBytes); |
| A3020/A3020.Board.cs | L71 : _integrated = new Arm250(this, rom, ramBytes); |
| A4000/A4000.Board.cs | L71 : _integrated = new Arm250(this, rom, ramBytes); |
| AcornSystem/Acorn.System1.Board.cs | L111 : _cpu6502 = new Cpu6502(this, _clock); |
| AcornSystem/Acorn.System2.Board.cs | L116 : _cpu6502 = new Cpu6502(this, _clock); |
| AcornSystem/Acorn.System3.Board.cs | L116 : _cpu6502 = new Cpu6502(this, _clock); |
| AcornSystem/Acorn.System3.M6809.Board.cs | L138 : _cpu6809 = new Cpu6809(this); |
| AcornSystem/Acorn.System4.Board.cs | L116 : _cpu6502 = new Cpu6502(this, _clock); |
| AcornSystem/Acorn.System5.Board.cs | L126 : _cpu6502 = new Cpu6502(_fastCpuBus ?? (ICpuBus)this, _clock); |

BBC : les VIA, ACIA, audio, clavier et memoires sont des champs des boards. Les partials Execution inspectes ferment Disks/Winchester puis Cpu dans finally. Turbo et 512 possedent un coprocesseur distinct ; leur fermeture passe par DisposeBoardResources et detruit ce coprocesseur puis le CPU hote.

Archimedes/A3000 ARM2 et ARM3 : chaque board cree ses Vl86C110, Vl86C410, Vl86C310 et son CpuArm26. A3010/A3020/A4000 : chacune cree un Arm250 et les acces MEMC/IOC/VIDC/CPU passent par cette instance integree. Ces observations portent sur la propriete des objets : les chips et services transitifs restent a qualifier avant toute conclusion exhaustive.

Les System 1/2 figurent dans cette verification de code ; aucune campagne FPS n'est lancee pour eux. Aucun test supplementaire n'est requis comme condition de poursuite de cet audit.

## Proprietaires des frontends CPU et DSP

| Source | Champs de proprietaire et runtime reperes |
| --- | --- |
| src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Frontend.cs | L11 : private readonly CpuZ80<TBus> _cpu;<br>L18 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Dynarec.Frontend.cs | L11 : private readonly CpuZ80 _cpu;<br>L18 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Compilation.Frontend.cs | L13 : private readonly Scu _owner;<br>L21 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.Frontend.cs | L10 : private readonly Cpu80186 _cpu;<br>L17 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs | L12 : private readonly Cpu6502 _cpu;<br>L21 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Dynarec.Frontend.cs | L9 : private readonly C68k _cpu;<br>L19 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Dynarec.Frontend.cs | L12 : private readonly Cpu68000<TBus> _cpu;<br>L19 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Dynarec.Frontend.cs | L14 : private readonly Ssp1601 _owner;<br>L21 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.Compilation.Frontend.cs | L17 : private readonly Dsp _owner;<br>L26 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Dynarec.Frontend.cs | L12 : private readonly Cpu6809 _cpu;<br>L19 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Frontend.cs | L18 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs | L13 : private readonly AicaDsp _owner;<br>L24 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Dynarec.Frontend.cs | L14 : private readonly Sh2<TBus> _cpu;<br>L24 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/ARM/ARM7DI/Services/Dynarec/Arm7Di.Dynarec.Frontend.cs | L11 : private readonly Arm7Di _cpu;<br>L21 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SH7034/Modules/SH1/Services/Dynarec/Sh1.Dynarec.Frontend.cs | L10 : private readonly Sh1Core _owner;<br>L20 : private Dynarec.NativeRuntime? _runtime; |
| src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Frontend.cs | L11 : private readonly CpuArm26 _cpu;<br>L18 : private Dynarec.NativeRuntime? _runtime; |

Les frontends CPU inspectes creent leur NativeRuntime dans un champ non statique et liberent leur propre runtime. Les mots d'etat portable du MOS6502 et du Z80 sont egalement des tableaux par instance. L'etat de l'interpreteur reste dans les champs du meme CPU : choisir le mode ne remplace pas son proprietaire.

C68k.Dynarec.State.cs : NativeScalarLayout._cached conserve uniquement des offsets relatifs int[], MinimumRelativeOffset et StateBytes. Create calcule Unsafe.ByteOffset puis retourne ces valeurs ; aucune reference au CPU ni adresse de registres n'est conservee dans le cache. Il ne faut donc pas le confondre avec l'etat ou le pointeur natif de chaque CPU.

SCSP et AICA : les frontends DSP possedent leur Dsp/AicaDsp, ExecutionStorage et NativeRuntime. ARM7DI reste un module interne de l'AICA ; son frontend possede cet Arm7Di. SSP1601 reste interne au SVP ; son frontend possede ce Ssp1601. Aucun second moteur commun ni thread implicite n'est cree par cette qualification. Le SCU et les composants non programmables restent a examiner dans la suite de la verification.

## Correction du partage des versions de mapping Sega

La lecture syntaxique des declarations C# (y compris multiline) a releve un candidat supplementaire hors des boards : CartridgeMemoryBank._mappingVersion dans Cartridge/CartridgeAddressSpace.cs. Ce compteur etait lu par tous les MappedCpuBus et modifie par les mappings, ROM, BIOS et 32X de toutes les machines.

Correction appliquee : un CartridgeMappingVersion appartient a chaque CartridgeAddressSpace. Les banques du meme montage (main et sub MegaCD), la cartouche, les ecritures firmware et les notifications 32X utilisent ce compteur local. Les cartouches 8 bits conservent leur propre compteur lorsqu'elles n'utilisent pas cet espace 68000. Les caches des bus ne voient donc plus les changements de mapping d'une autre machine. Le code avant/apres complet est conserve dans Sega/SegaEmu/SegaEmu.Corrections.md. Common/Dynarec est inchange par ce lot.

Compilation ciblee Sega apres correction : zero erreur, 18 avertissements. Aucun gain FPS ni validation fonctionnelle supplementaire annonce.

## Controleurs : proprietaires inspectes

- SCU : _dspNativeGate, _dspPortable, _dspExecutionMode et _dspNativeExecuting appartiennent au Scu. DspPortableFrontend retient ce Scu, ses donnees MD et ses objets ExecutionStorage/GuestMemory/NativeRuntime. Son identite statique est une description de traduction, pas un DSP partage.
- VIA6522 : _registers, timers, latches, flags et callbacks de ports sont membres du Via6522. Deux VIA dans une BBC ne partagent pas ces champs.
- TubeUla : les files _toHost/_toParasite, derniers octets, niveaux IRQ/NMI/reset et callbacks appartiennent a l'ULA. La board relie le host et son coprocesseur a cette meme ULA du montage ; une autre machine construit la sienne.
- SH1 NativeScalarLayout._cached est une disposition d'offsets, comme celle du C68k ; il ne retient pas le Sh1State utilise pour calculer ces offsets.
- Le compilateur shader Vulkan utilise LifetimeGate pour son compteur _initCount et l'initialisation globale de la bibliotheque hote. Ce compteur ne constitue pas un etat GPU invite.

La recherche syntaxique ne remplace pas la qualification des tableaux readonly et des ressources recues des appelants. Ces derniers points restent dans la verification en cours.
## Configurations, objets en lecture seule et fermeture

- Managed.Core.Options.cs cree SystemConfiguration par appel. System.Configuration.cs cree Sound, Video, Cartridge et Sms pour cet objet ; les boards recoivent la configuration du coeur. CpuConfigurationFunctions.Main/Secondary sont des valeurs de configuration, tandis que CreateMain/CreateSecondary/CreateZ80 creent un CPU neuf avec le bus fourni.
- SaturnDiscDrive.Empty est un record de callbacks constants sans lecteur courant : ses delegates ne capturent aucune machine. Le SaturnDiscDrive reel possede _disc, TOC, secteurs et sous-canaux. ReadSubchannelFad est init-only.
- Arm26Configuration expose uniquement un Model attribue au constructeur prive. Acb4000DriveParameters.Default est un readonly record struct. Les descriptions video/pins, profils de timing et schemas periodiques partages sont des descriptions, pas des compteurs ou registres invites.
- Les comparateurs et convertisseurs graphiques partages utilisent leurs parametres ; les buffers de sortie et textures sont fournis par leur proprietaire. Le XbrzConfig partage contient les valeurs du scaler ; aucune ecriture de configuration trouvee dans les consommateurs inspectes.

### Thread de chaque machine

Acorn/Common/Services/Machine.cs et Sega/Common/Services/Machine.cs possedent chacun leur champ _thread. Leurs Machine.Lifecycle.cs appellent StartThread avec Run, leur cancellation et leurs champs d'instance. StopAsync attend la boucle puis WaitForThreadAsync dans finally. Le choix du moteur interprete ou natif ne change pas cette propriete.

Acorn/Common/Services/Machine.Commands.cs libere le coeur dans la sortie de RunCore. Sega/Common/Services/Machine.Commands.cs appelle _core.Stop sur le thread de la machine ; Managed.Core.Stop detruit Dreamcast, Saturn ou _system dans des finally. En cas d'echec d'initialisation Sega, Managed.Core.Initialize appelle Dispose dans son propre finally avant de rendre la main : il ne faut donc pas conclure a une fuite a partir du seul test initialized dans Machine.Commands.cs. La liberation ulterieure du wrapper ne constitue pas un transfert des chips encore actives au thread appelant.

### Deux CPU identiques dans un montage mono

Mega32X.cs cree deux Sh7095 avec deux Sh2Bus identifies 0 et 1. Mega32X.Cpu.Workers.cs appelle RunProcessor pour chaque CPU directement lorsque _useCpuOwnerWorkers est faux. Il ne cree les deux ExecutionWorker que dans le chemin multi autorise. Chaque worker capture son index, utilise son _cpus[cpu] et libere les ressources d'execution de ce CPU. Cette propriete vaut pour les boards 32X et MegaCD32X qui possedent leur Mega32X.

Les constats de ce chapitre sont issus du code actuel. Ils ne constituent pas une mesure de vitesse ni une validation fonctionnelle des modifications Dreamcast. Aucun test de deux machines identiques n'est une condition de cet audit.
## Qualification des dernieres tables et controles

- Aica.Sound.Generator.cs initialise les tables Action<Channel>/Action<Lfo> dans son constructeur statique. Les lambdas sont statiques et recoivent le Channel/Lfo a traiter. Channel conserve son AicaSoundGenerator _owner ; Channels est un tableau du generateur. Les tables ne capturent aucune AICA particuliere.
- Scsp.Legacy.Mixer.cs utilise des delegates LegacySlotUpdate qui recoivent explicitement Scsp chip, le slot et les buffers. La table de choix de routine ne contient pas les slots courants.
- Vl86C110.Core.cs conserve RAM et index de mapping dans ses champs. Vl86C410.Core.cs conserve les reloads, temps restants et latches des timers dans ses tableaux. Vl86C310.Core.cs conserve ses registres dans son propre tableau. Les descriptions statiques de video/pins sont des valeurs descriptives.
- Hd146818.cs conserve ses registres et son diviseur dans son instance ; Export retourne une copie. Les profils de timing et descriptions de SRAM/ROM/portes logiques partages ne contiennent pas le contenu courant des composants.
- Les tableaux de slots TMS9918 sont des horaires de bus fixes. Les metadonnees d'instructions, champs IR, formats de pixels et layouts de sommets sont des descriptions fixes ; leurs consommateurs travaillent sur les registres et buffers fournis par leur instance.

## Etat de la verification de code

La verification a couvert les proprietaires des boards AcornEmu/SegaEmu repertoriees ci-dessus, les frontends CPU/DSP, les declarations statiques de leurs sources et de Chips (analyse syntaxique C#, pas uniquement recherche sur une ligne), leurs proprietes statiques initialisees et la qualification des principales tables/ressources partagees.

Deux couplages effectifs ont ete corriges : arene/cache du dynarec par runtime et version de mapping cartouche Sega par machine. Les services Dreamcast globaux ont ete migres vers leur proprietaire. Les puces identiques d'un meme montage restent des instances distinctes en mono ; le choix du worker reste a la machine. Les paragraphes precedents indiquant des migrations encore ouvertes decrivent les etapes intermediaires ; ils ne constituent pas une demande de nouveau test.

| Verification | Preuve et portee |
| --- | --- |
| Arenes et caches dynarec distincts | Test BBC + Master System dans le meme processus/build : 30 secondes communes, deux tailles 32/16 Mio, succes sans exception. |
| Propriete des machines et chips | Creations et champs d'instance releves dans les boards et frontends ; tables/registrations de processus qualifiees separement. |
| Compilation des raccordements Sega actuels | Debug cible apres correction du mapping : 0 erreur, 18 avertissements restants. |
| Trace des modifications | Code avant/apres conserve dans les fichiers Corrections Dynarec commun, Dreamcast et SegaEmu ; aucun commit cree. |
| Fonctionnement et performances de toutes les machines apres migration | Non mesures dans ce lot. La verification de code et le build ne sont pas presentes comme une campagne fonctionnelle/FPS. Aucun test supplementaire n'est impose. |

Le test de deux Dreamcast n'a pas ete execute et ne fait pas partie du perimetre. Les changements ne sont pas presentes comme une acceleration mesuree ni comme une preuve generale d'absence de regression.