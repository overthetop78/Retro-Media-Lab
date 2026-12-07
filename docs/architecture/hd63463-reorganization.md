# Réorganisation structurelle HD63463

Demande utilisateur : 653cf08e-c134-4798-9d24-e5053d6cf569. Le contrôleur reste dans Chips/Controllers/Hitachi/HDC/HD63463 et conserve les contrats matériels communs inchangés. Aucun correctif matériel ni optimisation algorithmique dans ce lot.

- [x] Préparation et référence
  - [x] Créer temporairement `artifacts/hd63463-structure/` : copie des 19 sources initiales, script de répartition syntaxique et banc intrinsèque buffers/commandes/seek ; conserver les mesures et signatures ici, puis supprimer les sources et artefacts temporaires après validation.
- [x] Découpage prescrit
  - [x] Compléter ce relevé avec les actions concrètes de création des fichiers cible et la répartition des champs/méthodes, avant leur écriture.
- [x] Validation et clôture
  - [x] Actualiser ce relevé : correspondance de l'arborescence, comparaison des corps et initialisations inchangés, tests HD63463 existants Debug/Release, compilation Acorn ciblée, coût avant/après des extractions.
  - [x] Supprimer `artifacts/hd63463-structure/` après conservation des résultats, sans relancer les tests pour cette suppression.

## Actions de répartition détaillées

- [x] Écrire les fichiers cible
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Hd63463.cs` : Hd63463, _disk, _driveSignals, _clock, _status, _command, _phase, _initialized, Busy, Status.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Addressing/Hd63463.Address.cs` : _head, _sector, CheckAddress.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Addressing/Hd63463.Address.Fragment.cs` : FragmentAddress.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Addressing/Hd63463.Address.Advance.cs` : AdvanceDiskRecord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Buffers/Hd63463.Buffer.cs` : _buffers, _buffer, _bufferOffset.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Buffers/Hd63463.Buffer.Access.cs` : BeginBufferAccess, OpenBuffer.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Buffers/Hd63463.Buffer.Dma.cs` : CompleteBufferDma.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Buffers/Hd63463.Buffer.Word.cs` : ReadBufferWord, WriteBufferWord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Commands/Hd63463.Command.cs` : WriteCommand.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Commands/Hd63463.Command.Result.cs` : Finish.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Control/Hd63463.Control.cs` : _testMode, BeginControl, DriveOutputsEnabled.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Control/Hd63463.Control.Abort.cs` : BeginAbort.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Control/Hd63463.Control.Event.cs` : CompleteControlEvent.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Control/Hd63463.Control.Reset.cs` : Reset.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Dma/Hd63463.Dma.cs` : DmaMode, DmaDone.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Dma/Hd63463.Dma.Read.cs` : ReadDma.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Dma/Hd63463.Dma.Write.cs` : WriteDma.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Dma/Hd63463.Dma.Request.cs` : _drq, Drq, SetDrq, DataRequestChanged, DmaRequestPending.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.cs` : _unit, _selected, Unit, CheckedUnit, UnitBit, Image.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.Configuration.cs` : _cylinders, _heads, _sectors, _recordLengths, _specified, _latencies, _writeLatencies, _speeds, _rotationsPerMinute, Configure.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.Media.cs` : MediaChanged.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.Selection.cs` : SelectDrive.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.Status.cs` : CheckDrive.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Drives/Hd63463.Drive.Statistics.cs` : _seeks, _reads, _writes, _activity, Active, SeekCount, ReadBlocks, WrittenBlocks, RecordAccessCompleted.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/ErrorCode/Hd63463.ErrorCode.cs` : _lastEccSyndrome, _lastEccLength, _lastEccAvailable, _readFieldStatus, ResetErrorCode.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/ErrorCode/Hd63463.ErrorCode.Validation.cs` : CheckRecordedData.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/ErrorCode/Hd63463.ErrorCode.Check.cs` : CheckEcc.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Formatting/Hd63463.Format.cs` : _formatDmaBytes, _formatRecordCount, BeginFormat.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Formatting/Hd63463.Format.Identifier.cs` : WriteFormatIdentifierWord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Formatting/Hd63463.Format.Track.cs` : BeginFormatTrack.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Formatting/Hd63463.Format.Fragment.cs` : WriteFormatFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Identifiers/Hd63463.Identifier.cs` : _identifierIndex, _identifierDmaBytes, _identifierSectors, BeginIdentifierRead.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Identifiers/Hd63463.Identifier.Read.cs` : CollectIdentifier.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Identifiers/Hd63463.Identifier.Dma.cs` : ReadIdentifierWord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Interrupts/Hd63463.Interrupt.cs` : _irq, _interruptMode, Irq, InterruptChanged, UpdateInterrupt.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Parameters/Hd63463.Parameter.cs` : _parameters, _parameterRead, _parameterWrite, ParameterWord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Parameters/Hd63463.Parameter.Read.cs` : ReadParameter.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Parameters/Hd63463.Parameter.Write.cs` : WriteParameter.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Polling/Hd63463.Polling.cs` : _polling, BeginPolling, EndPolling, DisablePolling.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.cs` : _readyBuffers, _recordOffset, _diskBuffer, _hostChunksRemaining, _recordComplete, _recordDmaDone, _betweenRecords, _writeReady, _waitingForReadBuffer, _recordStage, RecordBytes, HasBufferedData, ResetRecord, BeginRecordCommand.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.Stage.cs` : AdvanceRecordStage.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.Read.cs` : ReadRecordFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.Read.Dma.cs` : ReadRecordWord, StopReadDma.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.Write.cs` : WriteRecordEvent.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Records/Hd63463.Record.Write.Dma.cs` : QueueWriteBuffer.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Rotation/Hd63463.Rotation.cs` : _rotationPositions, _rotationRates, AdvanceRotation.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Rotation/Hd63463.Rotation.Geometry.cs` : SyncBytes, Gap1Bytes, PadBytes, ErrorCodeBytes, RecordSpanBytes, PhysicalRecord, DataStartByte.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Rotation/Hd63463.Rotation.Angle.cs` : RotationPeriod, ByteAngle, TrackFitsRotation.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Rotation/Hd63463.Rotation.Timing.cs` : TicksToAngle, TicksToIndex, TicksToByte, ByteTransferTicks, ScheduleIdentifier, ScheduleDataFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Search/Hd63463.Search.cs` : _physicalRecord, _searchTimeout, _timeoutClockPhase, IdentifierPresent.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Search/Hd63463.Search.Identifier.cs` : LocateRecord.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Search/Hd63463.Search.Schedule.cs` : ScheduleRecordSearch.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Search/Hd63463.Search.Timeout.cs` : TimeoutClockPeriod, AdvanceSearchClock, StartSearchTimeout.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Seeking/Hd63463.Seek.cs` : _tracks, _cylinder, BeginSeek, ParallelSeek.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Seeking/Hd63463.Seek.Timing.cs` : SeekSettlingTicks.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Seeking/Hd63463.Seek.Completion.cs` : _seekDelays, _validUnits, _completedSeeks, FinishPositioning, DriveSeekCompleted.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Specification/Hd63463.Specification.cs` : _specification, Specify.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Specification/Hd63463.Specification.Apply.cs` : CompleteSpecify.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Timing/Hd63463.Timing.cs` : Advance.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Timing/Hd63463.Timing.Delay.cs` : _delay, BeginDelay, Delay, ControllerCycles.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Timing/Hd63463.Timing.Event.cs` : ExecuteEvent.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Transfers/Hd63463.Transfer.cs` : _remaining, BeginTransfer, Writing, MediaFailure.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Transfers/Hd63463.Transfer.Fragment.Read.cs` : LoadFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Transfers/Hd63463.Transfer.Fragment.Write.cs` : StoreFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Transfers/Hd63463.Transfer.Fragment.Compare.cs` : StoreOrCompareFragment.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Buffer.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Command.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Control.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Drive.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Error.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Format.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Identifier.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Parameter.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Record.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Rotation.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Search.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Seek.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Specification.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Status.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Timing.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Constants/Hd63463.ErrorCode.Constants.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Enums/Hd63463.Command.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Enums/Hd63463.Phase.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Enums/Hd63463.Record.Stage.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Interfaces/IHd63463.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Functions/ErrorCode/Hd63463.ErrorCode.Fire.Functions.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Functions/ErrorCode/Hd63463.ErrorCode.Crc.Functions.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Functions/ErrorCode/Hd63463.ErrorCode.Correction.Functions.cs` : répartition correspondante de la demande, valeurs et corps conservés.
  - [x] Créer ou modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Commands/Hd63463.Command.Execute.cs` : répartition correspondante de la demande, valeurs et corps conservés.
- [x] Supprimer les anciennes sources remplacées dans HD63463 : conserver uniquement les fichiers cible ci-dessus, aucun autre composant modifié.

## Vérification de conservation du code

Les 363 membres initiaux (contrôleur, constantes, fonctions et interface) sont tous présents. Comparaison des jetons C# hors espaces/commentaires : 361 membres strictement identiques ; seuls `WriteCommand` et `BeginSeek` sont remplacés par leurs versions extraites. Deux méthodes nouvelles, explicitement demandées par le découpage : `ExecuteCommand(int length)` et `StepPulseCycles(byte low, int steps)`. Les validations restent dans les méthodes appelantes, dans leur ordre d'origine.

Arborescence : 90 fichiers conformes à la liste fournie (les deux noms partagés entre Enums et Services comptent chacun dans leur dossier). Le fichier vide `Functions/ErrorCode/Hd63463.ErrorCode.Functions.cs` est omis conformément à la section 5 de la demande. Les tableaux de lecteurs sont conservés ; aucune classe d'état artificielle par lecteur n'est créée. `IHd63463` ne garde que son alias C et son implémentation est déclarée dans `Services/Hd63463.cs`.

## Mesures intrinsèques avant/après

Banc temporaire compilant les sources initiales puis les sources réparties, Debug/Release, compilation tiered désactivée. Cinq passages de 20 000 opérations après chauffe de 500 opérations, ordre A/B/B/A. Buffers : écriture puis lecture des 128 mots du buffer, coût par mot PIO ; Seek : commandes de déplacement successives, coût par commande (ns). Résumé : moyenne des deux médianes de chaque version.

| Configuration | Chemin | Avant ns | Après ns | Écart de coût |
|---|---|---:|---:|---:|
| Debug | Buffers PIO / mot | 32,719 | 33,338 | +1,89 % |
| Debug | Commande Seek | 1 098,883 | 1 160,683 | +5,62 % |
| Release | Buffers PIO / mot | 4,950 | 4,848 | −2,07 % |
| Release | Commande Seek | 197,178 | 186,585 | −5,37 % |

Médianes des séries A1/B1/B2/A2 : Debug buffers 33,605 / 33,817 / 32,859 / 31,834 ; Debug Seek 1 119,655 / 1 170,880 / 1 150,485 / 1 078,110 ; Release buffers 4,708 / 4,949 / 4,746 / 5,192 ; Release Seek 174,445 / 181,400 / 191,770 / 219,910.

Plages min/max globales avant → après : buffers Debug 31,152–39,612 → 31,331–39,158 ; Seek Debug 1 038,220–1 239,840 → 973,075–1 378,960 ; buffers Release 4,309–5,862 → 4,290–5,770 ; Seek Release 172,320–361,605 → 170,990–251,365 ns. Le surcoût médian Seek Debug est signalé, sans le masquer ; les plages se recouvrent et ces mesures ne suffisent pas à attribuer un écart de cette taille au seul code. Aucun gain d'optimisation revendiqué, aucun changement algorithmique ajouté pour ces fluctuations.

Toutes les empreintes des champs internes, buffers, registres, états, positions angulaires, compteurs et sommes transférées sont strictement identiques entre versions : buffers `C63A66F2E405CE62A22569BB7D5F4212D599CDFCCCF6D03DC75B7B8CAE2880B6` ; Seek `D75A24F2B07C17CDC770440FC44B0C5C8B06B5269D759F9FA38C06341F6175C4`. Ce sont des mesures du contrôleur seul, pas des FPS de machine ni des durées matérielles.

## Validation finale

- **178/178 tests HD63463 Debug (496 ms)** et **178/178 Release (459 ms)**, réutilisés sans ajouter ni modifier de test.
- Compilations ciblées Chips et Acorn réussies dans les configurations concernées ; Acorn Debug et Release : zéro erreur.
- Interface publique conservée, indépendance de Chips et contrats communs inchangés.
- Aucun fichier vide de fonctions ajouté. Aucun nouveau projet, abstraction, mécanisme matériel ni optimisation de CPU/scheduler.
- Banc, copies de référence et script de répartition supprimés après conservation des mesures. Aucun commit créé automatiquement.