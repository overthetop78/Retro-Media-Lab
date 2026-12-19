# BBC Micro Model A — diagnostic et corrections proposées

Base : `ec1e268673091814619503a2e60a67b7f975710d`. **Corrections appliquées dans le worktree sur demande utilisateur** : invalidation ciblée, capture multi-instructions, repli atomique, tables NMOS/CMOS et métadonnées natives, fusion des helpers précis et garde Econet. Aucun test, build, profilage ou benchmark lancé ; les résultats historiques ci-dessous ne mesurent pas ces changements.

Les extraits avant/après et les réserves conservent la préparation documentaire. Le présent statut actualise les mentions historiques « proposé/non appliqué » ; aucun gain fonctionnel ou de performance n’est déclaré validé.

## Travail documentaire

- [x] Documenter les constats et corrections de la machine et de ses puces
  - [x] Modifier ce document : expliquer la baisse interpréteur, identifier les appels et invalidations du 6502, puis fournir les unités complètes avant/après et les dépendances des propositions.

## Pourquoi la baisse de l’interpréteur n’est-elle pas encore attribuée à une modification précise ?

Debug interpréteur : **53.299 → 49.843 FPS**, soit **-6.49 %**. Un passage historique et un passage MAJ 1, avec charge hôte non maîtrisée, ne prouvent pas une régression reproductible du code. Les empreintes de l’état, de la vidéo initiale, des ROM et du média sont identiques.

Le dernier commit ne modifie que le dynarec commun, qui n’est pas appelé quand `UseDynarec` est faux. Entre le commit historique et la base actuelle, `RunClockCycle` a même reçu la garde `_portableRequested && RunPortableClockPhase()`, qui évite l’appel au frontend dans ce mode. Les changements de moteur ne constituent donc pas une explication démontrée de cette baisse. La référence est identifiée « 36107b1f9 + worktree » : son commit seul ne décrit pas exactement ses sources non commitées.

Aucun ralentissement artificiel, retrait du rendu, changement de fréquence ou correction des ROM n’est proposé. Les possibilités d’amélioration statiquement identifiées sont séparées de la cause non établie des −6,48 %.

## Le dynarec est-il absent ou actif mais trop lent ?

Il est actif : **84,013 entrées natives**, 464 images en 30.0221996 s, **15.455 FPS**. Le résultat est 3.22 fois plus lent que l’interpréteur de MAJ 1. Le problème constaté est la performance, pas une absence d’exécution native.

Les retraits passent de **15,764 sur 487 images** à **20,249 sur 464 images**, soit 32.37 → 43.64 retraits par image. Ces compteurs ne distinguent pas capacité, invalidation complète et autres causes ; on ne peut pas attribuer tous les retraits au défaut ci-dessous.

`BbcMicroMachine.RunFrame` appelle déjà `Cpu.RunInstructionsWhile(_framePending)`. Le remplacer une seconde fois par ce même raccordement ne corrigerait rien. La capture par blocs, les lectures directes et le chaînage existent déjà ; leur couverture et leur invalidation sont les points à réparer.

## Solution proposer par ChatGPT

### Pourquoi retirer tous les blocs pour une lecture directe impossible ?

La proposition est pertinente : `ReadMemorySlow` ajoute l’adresse aux lectures précises puis appelle `InvalidateCode()`. Celui-ci incrémente la génération, retire toutes les liaisons et efface la chauffe. Un accès hors des pages directement mappées n’est pas une modification de tous les programmes compilés.

Le retrait de la liaison native courante doit utiliser la méthode commune définie dans [le document du dynarec commun](../../../../chips/Common/Dynarec/Dynarec.Common.Corrections.md). Appliquer cette méthode avant de remplacer son appel dans le frontend. Elle conserve le code en vie jusqu’à la sortie native, via `BindingRegistry.Retire` et `EndNative`.

Fichier à modifier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs`.

Code à remplacer :

```csharp
public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space == N.DirectReadSpace)
            {
                _directReadUnavailable = true;
                _preciseReadAddresses.Add(_cpu._pc);
                _engine!.InvalidateCode();
                return new(J.CallbackResult.Fault);
            }
            if (access.Space != N.MetadataSpace || access.Bytes != N.MetadataWordBytes
                || bytes.Length != N.MetadataWordBytes
                || (address & (N.MetadataWordBytes - 1UL)) != 0
                || address / N.MetadataWordBytes >= (ulong)_metadata.Length)
                throw new InvalidOperationException(N.MemoryError);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes,
                _metadata[checked((int)(address / N.MetadataWordBytes))]);
            return new(J.CallbackResult.Completed);
        }
```

Nouveau code complet de cette unité :

```csharp
public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space == N.DirectReadSpace)
            {
                _directReadUnavailable = true;
                _preciseReadAddresses.Add(_cpu._pc);
                _engine!.RetireCurrentNativeBinding();
                return new(J.CallbackResult.Fault);
            }
            if (access.Space != N.MetadataSpace || access.Bytes != N.MetadataWordBytes
                || bytes.Length != N.MetadataWordBytes
                || (address & (N.MetadataWordBytes - 1UL)) != 0
                || address / N.MetadataWordBytes >= (ulong)_metadata.Length)
                throw new InvalidOperationException(N.MemoryError);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes,
                _metadata[checked((int)(address / N.MetadataWordBytes))]);
            return new(J.CallbackResult.Completed);
        }
```

### Pourquoi une instruction connue comme incompatible peut-elle revenir au milieu d’un bloc direct ?

Le choix initial vérifie `_preciseReadAddresses` uniquement pour `key.Pc`, alors que `TakeWhile` ne vérifie que le type de l’instruction. La proposition ChatGPT corrige ce second filtre. Une lecture d’E/S peut ensuite être prise par le chemin à phases existant, au lieu de recommencer des essais directs inutiles depuis un bloc précédent.

Fichier à modifier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Capture.cs`.

Code à remplacer :

```csharp
private J.IrBlock CaptureInstructions(J.Key key)
        {
            if (((key.Mode >> N.PhaseKeyShift) & N.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (N.SinglePhaseVariant | N.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            var instructions = new List<CapturedInstruction>(N.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < N.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
                uint descriptor = _metadata[opcode];
                var operation = (Op)(descriptor & N.ByteMask);
                var mode = (Mode)((descriptor >> N.MetadataModeShift) & N.ByteMask);
                int length = mode switch
                {
                    Mode.Implied or Mode.Accumulator or Mode.NopOneCycle => N.SingleByteInstructionLength,
                    Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY or Mode.Indirect or
                    Mode.AbsoluteIndexedIndirect or Mode.NopAbsolute => N.ThreeByteInstructionLength,
                    Mode.NopRepeatedOperand when (byte)(descriptor >> N.MetadataRepeatedShift) == N.CmosLongNopRepeatedCycles => N.ThreeByteInstructionLength,
                    _ => N.TwoByteInstructionLength
                };
                ushort next = unchecked((ushort)(address + length));
                bool stop = mode == Mode.Relative || operation is Op.Brk or Op.Jam or Op.Jsr or
                    Op.Jmp or Op.Rts or Op.Rti or Op.Plp or Op.Cld or Op.Sed;
                instructions.Add(new(address, opcode, descriptor, next, stop));
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            _instructionBlockStarts.Add(checked((ushort)key.Pc));
            byte[] snapshot = new byte[instructions.Count * N.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> N.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (N.AtomicReadVariant | N.PreciseReadVariant)) == N.AtomicReadVariant
                && _cpu.CanDeferReadCycles && !_preciseReadAddresses.Contains(checked((ushort)key.Pc))
                && CanCompileDirectRead(instructions[0]);
            if ((key.Variant & N.AtomicReadVariant) != 0)
            {
                int count = directReads ? instructions.TakeWhile(CanCompileDirectRead).Count() : 1;
                if (count < instructions.Count) instructions.RemoveRange(count, instructions.Count - count);
                snapshot = snapshot[..(count * N.CapturedInstructionBytes)];
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            J.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
```

Nouveau code complet de cette unité :

```csharp
private J.IrBlock CaptureInstructions(J.Key key)
        {
            if (((key.Mode >> N.PhaseKeyShift) & N.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (N.SinglePhaseVariant | N.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            var instructions = new List<CapturedInstruction>(N.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < N.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
                uint descriptor = _metadata[opcode];
                var operation = (Op)(descriptor & N.ByteMask);
                var mode = (Mode)((descriptor >> N.MetadataModeShift) & N.ByteMask);
                int length = mode switch
                {
                    Mode.Implied or Mode.Accumulator or Mode.NopOneCycle => N.SingleByteInstructionLength,
                    Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY or Mode.Indirect or
                    Mode.AbsoluteIndexedIndirect or Mode.NopAbsolute => N.ThreeByteInstructionLength,
                    Mode.NopRepeatedOperand when (byte)(descriptor >> N.MetadataRepeatedShift) == N.CmosLongNopRepeatedCycles => N.ThreeByteInstructionLength,
                    _ => N.TwoByteInstructionLength
                };
                ushort next = unchecked((ushort)(address + length));
                bool stop = mode == Mode.Relative || operation is Op.Brk or Op.Jam or Op.Jsr or
                    Op.Jmp or Op.Rts or Op.Rti or Op.Plp or Op.Cld or Op.Sed;
                instructions.Add(new(address, opcode, descriptor, next, stop));
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            _instructionBlockStarts.Add(checked((ushort)key.Pc));
            byte[] snapshot = new byte[instructions.Count * N.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> N.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (N.AtomicReadVariant | N.PreciseReadVariant)) == N.AtomicReadVariant
                && _cpu.CanDeferReadCycles && !_preciseReadAddresses.Contains(checked((ushort)key.Pc))
                && CanCompileDirectRead(instructions[0]);
            if ((key.Variant & N.AtomicReadVariant) != 0)
            {
                int count = directReads
                    ? instructions.TakeWhile(instruction =>
                        CanCompileDirectRead(instruction)
                        && !_preciseReadAddresses.Contains(instruction.Address)).Count()
                    : 1;
                if (count < instructions.Count) instructions.RemoveRange(count, instructions.Count - count);
                snapshot = snapshot[..(count * N.CapturedInstructionBytes)];
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            J.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
```

### Ces deux changements expliquent-ils déjà tous les retraits observés ?

Non. Le chemin de faute et la purge globale sont démontrés par lecture ; leur fréquence pendant les deux fenêtres MAJ 1 ne l’est pas. Les échecs de lecture directe et les vrais opcodes modifiés doivent rester distincts. La proposition ne supprime pas `InvalidateCode()` du moteur ni le contrôle des opcodes. Aucun gain FPS ni nombre de retraits évités n’est annoncé avant validation décidée par l’utilisateur.

## Pourquoi les blocs non directs restent-ils limités à une instruction ?

`CaptureInstructions` applique `: 1` à tous les blocs atomiques qui ne prennent pas le chemin de lecture directe. La présence d’un store, d’un accès précis ou d’une instruction non admise par `CanCompileDirectRead` suffit donc à supprimer le regroupement pour ce bloc. Ce n’est pas une limitation de `PhaseEmitter.Compile` : cette méthode parcourt déjà `_instructions`, contrôle le PC et les opcodes, conserve les fins de bloc et publie les phases/horloges nécessaires.

**Proposition complémentaire, après les deux corrections ChatGPT** : limiter le préfixe uniquement quand il sera émis par `CompileDirectReads`. Sinon conserver la liste capturée pour `Compile`. Conserver huit instructions maximum, la limite de cycles existante, les instructions de fin, les gardes et tous les accès matériels. Cette proposition diminue potentiellement les transitions ; elle ne supprime pas les callbacks par phase du chemin précis et ne garantit pas de résoudre seule le rapport de performance.

Le code à remplacer est la méthode de capture complète donnée dans la section précédente, après application de la solution ChatGPT. Sa version cumulative est :

```csharp
private J.IrBlock CaptureInstructions(J.Key key)
        {
            if (((key.Mode >> N.PhaseKeyShift) & N.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (N.SinglePhaseVariant | N.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            var instructions = new List<CapturedInstruction>(N.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < N.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
                uint descriptor = _metadata[opcode];
                var operation = (Op)(descriptor & N.ByteMask);
                var mode = (Mode)((descriptor >> N.MetadataModeShift) & N.ByteMask);
                int length = mode switch
                {
                    Mode.Implied or Mode.Accumulator or Mode.NopOneCycle => N.SingleByteInstructionLength,
                    Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY or Mode.Indirect or
                    Mode.AbsoluteIndexedIndirect or Mode.NopAbsolute => N.ThreeByteInstructionLength,
                    Mode.NopRepeatedOperand when (byte)(descriptor >> N.MetadataRepeatedShift) == N.CmosLongNopRepeatedCycles => N.ThreeByteInstructionLength,
                    _ => N.TwoByteInstructionLength
                };
                ushort next = unchecked((ushort)(address + length));
                bool stop = mode == Mode.Relative || operation is Op.Brk or Op.Jam or Op.Jsr or
                    Op.Jmp or Op.Rts or Op.Rti or Op.Plp or Op.Cld or Op.Sed;
                instructions.Add(new(address, opcode, descriptor, next, stop));
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            _instructionBlockStarts.Add(checked((ushort)key.Pc));
            byte[] snapshot = new byte[instructions.Count * N.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> N.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (N.AtomicReadVariant | N.PreciseReadVariant)) == N.AtomicReadVariant
                && _cpu.CanDeferReadCycles && !_preciseReadAddresses.Contains(checked((ushort)key.Pc))
                && CanCompileDirectRead(instructions[0]);
            if (directReads)
            {
                int count = 0;
                while (count < instructions.Count
                    && CanCompileDirectRead(instructions[count])
                    && !_preciseReadAddresses.Contains(instructions[count].Address))
                {
                    count++;
                }
                if (count < instructions.Count)
                {
                    instructions.RemoveRange(count, instructions.Count - count);
                    snapshot = snapshot[..(count * N.CapturedInstructionBytes)];
                }
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            J.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
```

La première instruction est déjà admissible et absente de `_preciseReadAddresses` lorsque `directReads` vaut vrai : le préfixe ne devient donc pas vide. Le frontend reste spécifique au 6502 ; aucun sélecteur d’opcode 6502 ne doit être ajouté au Common. Ne pas augmenter arbitrairement `MaximumBlockInstructions`, les capacités de cache ou les fréquences pour présenter un gain.

## Quel appel sans effet peut-on éviter sur le BBC Model A interprété ?

`BbcMicroMachine.Tick` appelle `_econet.Tick()` à chaque cycle. Dans le scénario mesuré, l’interface Econet est absente ; `Econet.Tick` revient immédiatement sur `if (!_enabled) return;`. En Debug, cela reste un appel géré répété pour un périphérique non installé. C’est une possibilité locale de réduction du travail, **pas la cause démontrée des −6,48 %**, ni une promesse de gain important.

Proposition : mémoriser le choix immuable du constructeur dans la carte et conditionner cet appel. Le contrôleur Econet conserve sa propre garde ; la machine garde tous les autres ticks et les transports. Aucun changement de contexte nécessaire : la présence de l’interface appartient à la configuration, pas à un état temporel nouveau. Les ports et cartes qui possèdent Econet continuent à l’horloger.

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`.

Champ actuel :

```csharp
    private readonly Econet _econet;
```

Nouveau groupe de champs complet :

```csharp
    private readonly Econet _econet;
    private readonly bool _econetClockEnabled;
```

Initialisation actuelle :

```csharp
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
```

Nouvelle initialisation complète :

```csharp
        _econetClockEnabled = econetInterface;
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
```

Fichier à modifier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`.

Code à remplacer :

```csharp
public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        _turbo?.RunHostCycle();
        _master512?.RunHostCycle();
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _masterClockWakeTick) _masterClock!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
```

Nouveau code complet de cette unité :

```csharp
public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        _turbo?.RunHostCycle();
        _master512?.RunHostCycle();
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _masterClockWakeTick) _masterClock!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        if (_econetClockEnabled) _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
```

## Quelles références locales soutiennent ce diagnostic sans constituer un portage ?

- `artifacts/References/Machines/Acorn/BBC Micro/beebjit/jit_compiler.c` : gestion distincte des opcodes/arguments dynamiques (`jit_compiler_check_dynamics` et `jit_compiler_try_make_dynamic_opcode`). La référence traite la modification de code comme une propriété localisée, pas comme une raison de jeter systématiquement tous les blocs pour un accès de données incompatible.
- Dans RML, `Mos.6502.IR.Phases.cs`, `PhaseEmitter.Compile` montre le regroupement déjà disponible et ses gardes ; `Mos.6502.IR.Direct.Reads.cs` montre le chemin direct et ses retours précis. Les remplacements ci-dessus sont construits sur ces contrats existants : ce n’est pas un portage de Beebjit et aucun gain de Beebjit n’est attribué à RML.

## Quels fichiers faut-il créer, supprimer ou déplacer en production ?

Aucun pour ces propositions. Modifier uniquement les fichiers désignés. Conserver les états Elite, les captures, les builds Reference/Current et les bancs existants. La méthode Common doit être ajoutée avant l’appel du frontend. La version cumulative de capture remplace la version minimale, elle ne s’ajoute pas comme seconde méthode.

## Qu’est-ce qui reste à déterminer ?

La couverture réelle des blocs directs, la fréquence des fautes de pages directes, les vrais opcodes modifiés et le coût restant des callbacks ne sont pas chiffrés par les deux JSON de FPS. Les anciens 10,83/6,65 callbacks par instruction ne sont pas des compteurs MAJ 1. Les modifications proposées ne doivent pas être déclarées compilées, sûres dans tous les cas ou plus rapides avant la validation ultérieure choisie par l’utilisateur. Aucun test n’est demandé ou lancé dans ce travail documentaire.

## Solution proposer par ChatGPT — complément sur les callbacks

### Les nouveaux chiffres démontrent-ils le coût actuel de MAJ 1 ?

Les documents locaux confirment les relevés cités, avec leur portée historique :

- `BBC.Micro.ModelA.Surcouts.md` : 22,199 ms CPU/image interpréteur et 91,502 ms dynarec sous instrumentation ; 90,58 % des échantillons exclusifs résolus dans `RunNative`. Cette attribution ne sépare pas précisément le code natif, les transitions et les callbacks.
- `docs/chips/CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md`, section des premières lectures natives : 6,6506 callbacks par instruction native et 73,72 % du temps moteur dans les corps gérés. C’est un relevé antérieur, pas une mesure répétée sur MAJ 1. Les 33 520 060 callbacks cités ne sont pas un nouveau compteur de la campagne actuelle.

La priorité structurelle proposée est fondée : le frontend conserve des helpers élémentaires de lecture, écriture, complétion et fin de cycle. Pour un `STA` zéro-page, sans préparation RESET à chaque phase, l’émission peut faire BeforePhase + Read + AcceptHeldOpcode + EndCycle, puis Read + EndCycle, puis Write + Complete + EndCycle : neuf callbacks pour trois cycles invités. Si la préparation est imposée à chaque phase, ce nombre augmente. Le buffer portable comporte 28 mots de 32 bits, soit 112 octets, même si tous les callbacks ne recopient pas systématiquement tous ces mots.

Les corps gérés comprennent également les ticks matériels du BBC : il ne faut pas assimiler 73,72 % à un coût entièrement supprimable de passage natif/C#. Le cache est un problème réel, mais ne résout pas à lui seul ces échanges.

### Pourquoi exécuter un seul cycle lors d’un repli alors que le mode atomique accepte une instruction entière ?

La correction proposée est pertinente dans ce mode. `InterpretInstruction` place déjà `_portableInterpreting = true`. `Cpu6502.Step` évite alors son entrée dynarec et prend le parcours canonique interprété ; le chemin NMOS sans récepteur d’horloge va vers `StepNmos`. Il respecte la fin d’instruction/interruption ou le cycle retenu.

Le mode `RunOnePhase` doit rester strictement prioritaire et inchangé. Le mode continu non atomique conserve `Clock()`. Le nombre de cycles est toujours calculé par différence réelle de `Cpu.Cycles` ; `CyclesCommitted = true` indique au Common que ces cycles ont déjà fait avancer la carte. L’export en `finally` reste obligatoire, y compris si Step échoue.

Cette correction est indépendante du retrait ciblé et de la capture. Elle évite des allers-retours sur le repli interprété ; elle ne transforme pas les stores ou la pile en accès RAM natifs et ne doit pas être présentée comme une amélioration du mode interpréteur pur.

Fichier à modifier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs`. Remplacer seulement la méthode ci-dessous ; aucun fichier nouveau.

Code à remplacer :

```csharp
public J.StepResult InterpretInstruction()
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstructionInProgress = false;
#endif
            long before = _cpu.Cycles;
            _cpu._portableInterpreting = true;
            try
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.ClockCmos();
                    else _cpu.ClockNmos();
                }
                else
                {
                    _cpu.Clock();
                }
            }
            finally
            {
                _cpu._portableInterpreting = false;
                _cpu.ExportPortable6502();
            }
            return new(checked((uint)(_cpu.Cycles - before)),
                _cpu._portableSinglePhase ? J.Exit.Stopped : J.Exit.Dispatch, true);
        }
```

Nouveau code complet :

```csharp
public J.StepResult InterpretInstruction()
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstructionInProgress = false;
#endif
            long before = _cpu.Cycles;
            _cpu._portableInterpreting = true;
            try
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.ClockCmos();
                    else _cpu.ClockNmos();
                }
                else if (_cpu._portableAtomicInstructions)
                {
                    _cpu.Step();
                }
                else
                {
                    _cpu.Clock();
                }
            }
            finally
            {
                _cpu._portableInterpreting = false;
                _cpu.ExportPortable6502();
            }
            return new(checked((uint)(_cpu.Cycles - before)),
                _cpu._portableSinglePhase ? J.Exit.Stopped : J.Exit.Dispatch, true);
        }
```

### Quelles parties de la liste de priorités ne sont pas encore des correctifs complets ?

Les écritures RAM natives, les branches et accès pile spécialisés et le regroupement des événements restent des directions sans implémentation complète dans ces premiers compléments. La fusion `Complete`/`EndCycle`, initialement dans ce cas, dispose désormais des remplacements coordonnés de la section « comment réduire le nombre de callbacks du chemin précis ? » ajoutée plus bas ; ils restent non appliqués et non validés.

En particulier, marquer simplement les pages de lecture `Write` ou différer toutes les écritures avant les ticks serait incorrect : les écritures doivent rester visibles à leur instant matériel, préserver les registres d’E/S, le rendu lisant la RAM, les écritures factices et l’automodification. Supprimer l’import/export sans définir quels helpers modifient l’état peut aussi écraser les résultats natifs ou perdre une interruption. Le regroupement des cycles demande les prochaines échéances réellement observables de la machine, pas un nombre arbitraire.

Les premières propositions traitent les purges excessives, le filtre d’admissibilité, la coupure à une instruction et le repli atomique. Le lot callbacks ajouté ensuite propose en plus une réduction du nombre de transitions du chemin précis. Il ne supprime pas tous les helpers nécessaires ; aucune accélération finale n’est affirmée.

## Complément à traiter dans ce document

- [x] Examiner les vraies tables de données du 6502 avec Beebjit comme référence locale.
  - [x] Ajouter les constats sur les tables existantes et le code proposé pour précalculer la première phase.
  - [x] Ajouter les tables de classification de compilation et le remplacement cumulatif de la capture, sans modifier les sources.

## Existe-t-il de vraies tables de données d’opcodes pour les deux moteurs ?

Oui. `NMOS/Mos.6502.Decode.cs` contient les 256 entrées littérales de `NmosInstructions`, indexées directement par l’octet d’opcode. `CMOS/Mos.6502.CMOS.Decode.cs` construit la variante CMOS une seule fois. `Stores` et `Modifies` sont déjà des champs immuables calculés à l’initialisation : ce n’est pas un décodage répété à chaque consultation.

Le natif dispose aussi de `PortableDecode.Nmos` et `PortableDecode.Cmos`, deux tableaux de 256 `uint` épinglés dans `Dynarec/Mos.6502.Jit.Decode.Table.cs`. Leurs mots contiennent opération, mode, répétitions et première phase. Leur construction n’est pas dans la boucle d’exécution native.

La référence locale Beebjit confirme l’usage de véritables données : `artifacts/References/Machines/Acorn/BBC Micro/beebjit/defs_6502.c` expose notamment les modes, longueurs, cycles et propriétés de flags/registres ; `jit_compiler.c`, fonction de décodage autour des lignes 247–264, consulte les tableaux par opcode puis `g_opmodelens[opmode]`. Le principe retenu est ce précalcul, sans recopier des identifiants de modes ou temporisations incompatibles avec RML.

### Quelles classifications restent répétées inutilement ?

La première phase est encore sélectionnée à chaque lecture d’opcode dans l’interpréteur. La capture JIT recalcule longueur et fin de bloc, puis `CanCompileDirectRead` reclassifie l’opération et le mode. Ce dernier coût se situe dans la construction/reconstruction des blocs, pas dans chaque instruction native déjà compilée. Les propositions ci-dessous sont candidates : leur bénéfice n’est pas mesuré.

### Comment précalculer la première phase dans les tables existantes ?

Tous les chemins ci-dessous sont sous `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/`. Ne pas remplacer les 256 définitions ni leurs variantes. Ajouter cet alias dans les deux fichiers de définition si absent :
```csharp
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;
```

Fichier : `NMOS/Mos.6502.Decode.cs`. Remplacer uniquement la structure complète.

Avant :
```csharp
    private readonly struct NmosInstruction(Cpu6502Operation operation, Cpu6502AddressMode mode)
    {
        public readonly Cpu6502Operation Operation = operation;
        public readonly Cpu6502AddressMode Mode = mode;
        public readonly bool Stores = operation is Cpu6502Operation.Sta or Cpu6502Operation.Stx or Cpu6502Operation.Sty
            or Cpu6502Operation.Sax or Cpu6502Operation.Ahx or Cpu6502Operation.Shx or Cpu6502Operation.Shy or Cpu6502Operation.Tas;
        public readonly bool Modifies = operation is Cpu6502Operation.Asl or Cpu6502Operation.Lsr or Cpu6502Operation.Rol
            or Cpu6502Operation.Ror or Cpu6502Operation.Inc or Cpu6502Operation.Dec or Cpu6502Operation.Slo or Cpu6502Operation.Rla
            or Cpu6502Operation.Sre or Cpu6502Operation.Rra or Cpu6502Operation.Dcp or Cpu6502Operation.Isc;
    }
```

Nouvelle structure complète :
```csharp
    private readonly struct NmosInstruction(Cpu6502Operation operation, Cpu6502AddressMode mode)
    {
        public readonly Cpu6502Operation Operation = operation;
        public readonly Cpu6502AddressMode Mode = mode;
        public readonly bool Stores = operation is Cpu6502Operation.Sta or Cpu6502Operation.Stx or Cpu6502Operation.Sty
            or Cpu6502Operation.Sax or Cpu6502Operation.Ahx or Cpu6502Operation.Shx or Cpu6502Operation.Shy or Cpu6502Operation.Tas;
        public readonly bool Modifies = operation is Cpu6502Operation.Asl or Cpu6502Operation.Lsr or Cpu6502Operation.Rol
            or Cpu6502Operation.Ror or Cpu6502Operation.Inc or Cpu6502Operation.Dec or Cpu6502Operation.Slo or Cpu6502Operation.Rla
            or Cpu6502Operation.Sre or Cpu6502Operation.Rra or Cpu6502Operation.Dcp or Cpu6502Operation.Isc;
        public readonly Phase FirstPhase = operation switch
        {
            Cpu6502Operation.Brk => Phase.BrkPadding,
            Cpu6502Operation.Jam => Phase.JamOperand,
            _ => mode is Cpu6502AddressMode.Implied or Cpu6502AddressMode.Accumulator
                ? Phase.Implied : Phase.OperandLow
        };
    }
```

Fichier : `NMOS/Mos.6502.NMOS.cs`. Remplacer le bloc `case Phase.Opcode` complet ci-dessous dans le switch existant.

Avant :
```csharp
            case Phase.Opcode:
                if (!ReadNmosCycle(_pc, out value, sync: true)) return false;
                // Une attente sur SYNC laisse les entrées se stabiliser avant d'accepter l'opcode.
                if (_nmosOpcodeHeld && (_nmiPrevious || _irqPrevious && (_p & InterruptDisable) == 0))
                {
                    BeginNmosInterrupt(_nmiPrevious ? C.NmiVector : C.IrqVector, opcodeRead: true);
                    break;
                }
                _nmosOpcodeHeld = false;
                _pc++;
                _nmosInstruction = NmosInstructions[value];
                _nmosHardwareInterrupt = false;
                _branchIrqSample = _branchNmiSample = null;
                _nmosPhase = _nmosInstruction.Operation switch
                {
                    Op.Brk => Phase.BrkPadding,
                    Op.Jam => Phase.JamOperand,
                    _ => _nmosInstruction.Mode is Mode.Implied or Mode.Accumulator ? Phase.Implied : Phase.OperandLow
                };
                break;
```

Nouveau bloc complet :
```csharp
            case Phase.Opcode:
                if (!ReadNmosCycle(_pc, out value, sync: true)) return false;
                // Une attente sur SYNC laisse les entrées se stabiliser avant d'accepter l'opcode.
                if (_nmosOpcodeHeld && (_nmiPrevious || _irqPrevious && (_p & InterruptDisable) == 0))
                {
                    BeginNmosInterrupt(_nmiPrevious ? C.NmiVector : C.IrqVector, opcodeRead: true);
                    break;
                }
                _nmosOpcodeHeld = false;
                _pc++;
                _nmosInstruction = NmosInstructions[value];
                _nmosHardwareInterrupt = false;
                _branchIrqSample = _branchNmiSample = null;
                _nmosPhase = _nmosInstruction.FirstPhase;
                break;
```

Fichier : `CMOS/Mos.6502.CMOS.Decode.cs`. Remplacer uniquement la structure complète.

Avant :
```csharp
    private readonly struct CmosInstruction(Op operation, Mode mode, byte repeatedCycles = 0)
    {
        public readonly Op Operation = operation;
        public readonly Mode Mode = mode;
        public readonly byte RepeatedCycles = repeatedCycles;
        public readonly bool Stores = operation is Op.Sta or Op.Stx or Op.Sty or Op.Stz;
        public readonly bool Modifies = operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror or Op.Inc or Op.Dec or Op.Tsb or Op.Trb;
    }
```

Nouvelle structure complète :
```csharp
    private readonly struct CmosInstruction(Op operation, Mode mode, byte repeatedCycles = 0)
    {
        public readonly Op Operation = operation;
        public readonly Mode Mode = mode;
        public readonly byte RepeatedCycles = repeatedCycles;
        public readonly bool Stores = operation is Op.Sta or Op.Stx or Op.Sty or Op.Stz;
        public readonly bool Modifies = operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror or Op.Inc or Op.Dec or Op.Tsb or Op.Trb;
        public readonly Phase FirstPhase = mode == Mode.NopOneCycle ? Phase.Opcode
            : operation == Op.Brk ? Phase.BrkPadding
            : mode is Mode.Implied or Mode.Accumulator ? Phase.Implied
            : repeatedCycles != 0 ? Phase.NopRepeat : Phase.OperandLow;
    }
```

Fichier : `CMOS/Mos.6502.CMOS.cs`. Remplacer le bloc `case Phase.Opcode` complet ci-dessous dans le switch existant.

Avant :
```csharp
            case Phase.Opcode:
                if (!ReadCmosCycle(_pc, out value, sync: true)) return false;
                if (_cmosOpcodeHeld && (_nmiPrevious || _irqPrevious && (_p & InterruptDisable) == 0))
                {
                    BeginCmosInterrupt(_nmiPrevious ? C.NmiVector : C.IrqVector, opcodeRead: true);
                    break;
                }
                _cmosOpcodeHeld = _cmosHardwareInterrupt = false;
                _pc++;
                _cmosInstruction = CmosDecode.Instructions[value];
                _cmosNopRemaining = _cmosInstruction.RepeatedCycles;
                if (_cmosInstruction.Mode == Mode.NopOneCycle) CompleteCmosInstruction();
                else _cmosPhase = _cmosInstruction.Operation == Op.Brk ? Phase.BrkPadding
                    : _cmosInstruction.Mode is Mode.Implied or Mode.Accumulator ? Phase.Implied
                    : _cmosNopRemaining != 0 ? Phase.NopRepeat : Phase.OperandLow;
                break;
```

Nouveau bloc complet :
```csharp
            case Phase.Opcode:
                if (!ReadCmosCycle(_pc, out value, sync: true)) return false;
                if (_cmosOpcodeHeld && (_nmiPrevious || _irqPrevious && (_p & InterruptDisable) == 0))
                {
                    BeginCmosInterrupt(_nmiPrevious ? C.NmiVector : C.IrqVector, opcodeRead: true);
                    break;
                }
                _cmosOpcodeHeld = _cmosHardwareInterrupt = false;
                _pc++;
                _cmosInstruction = CmosDecode.Instructions[value];
                _cmosNopRemaining = _cmosInstruction.RepeatedCycles;
                if (_cmosInstruction.FirstPhase == Phase.Opcode)
                    CompleteCmosInstruction();
                else
                    _cmosPhase = _cmosInstruction.FirstPhase;
                break;
```

Conserver l’appel `CompleteCmosInstruction` pour le NOP CMOS d’un cycle : affecter seulement `Phase.Opcode` perdrait ses effets de fin d’instruction. Les interruptions, lectures SYNC et attentes restent avant la consultation de la table. Aucune valeur matérielle ni format de contexte sauvegardé ne change dans cette proposition.

### Comment remplacer les classifications répétées de capture par des données ?

Compléter les tableaux existants avec une table immuable de longueur, fin de bloc et admissibilité de lecture directe. La construire une fois à partir des métadonnées canoniques évite une deuxième définition manuelle des opcodes. Les tableaux `uint` épinglés et leur format restent identiques. Les conditions dynamiques (`CanDeferReadCycles`, adresses déjà incompatibles) restent contrôlées à la capture.

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Decode.Table.cs`.

Avant — contenu intégral :
```csharp
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class PortableDecode
    {
        internal static readonly uint[] Nmos = Create(false);
        internal static readonly uint[] Cmos = Create(true);

        private static uint[] Create(bool cmos)
        {
            var table = GC.AllocateArray<uint>(N.OpcodeCount, pinned: true);
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                Op operation;
                Mode mode;
                byte repeated;
                if (cmos)
                {
                    CmosInstruction definition = CmosDecode.Instructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = definition.RepeatedCycles;
                }
                else
                {
                    NmosInstruction definition = NmosInstructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = 0;
                }
                Phase first;
                if (cmos && mode == Mode.NopOneCycle)
                    first = Phase.Opcode;
                else if (operation == Op.Brk)
                    first = Phase.BrkPadding;
                else if (!cmos && operation == Op.Jam)
                    first = Phase.JamOperand;
                else if (mode is Mode.Implied or Mode.Accumulator)
                    first = Phase.Implied;
                else if (cmos && repeated != 0)
                    first = Phase.NopRepeat;
                else
                    first = Phase.OperandLow;
                table[opcode] = (byte)operation
                    | ((uint)(byte)mode << N.MetadataModeShift)
                    | ((uint)repeated << N.MetadataRepeatedShift)
                    | ((uint)(byte)first << N.MetadataPhaseShift);
            }
            return table;
        }
    }
}
```

Nouveau fichier complet :
```csharp
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private readonly struct CompilationOpcode(byte length, bool endsBlock, bool directReadCandidate)
    {
        internal readonly byte Length = length;
        internal readonly bool EndsBlock = endsBlock;
        internal readonly bool DirectReadCandidate = directReadCandidate;
    }

    private static class PortableDecode
    {
        internal static readonly uint[] Nmos = Create(false);
        internal static readonly uint[] Cmos = Create(true);
        internal static readonly CompilationOpcode[] NmosCompilation = CreateCompilation(Nmos);
        internal static readonly CompilationOpcode[] CmosCompilation = CreateCompilation(Cmos);

        private static CompilationOpcode[] CreateCompilation(uint[] metadata)
        {
            var table = new CompilationOpcode[N.OpcodeCount];
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                uint descriptor = metadata[opcode];
                var operation = (Op)(descriptor & N.ByteMask);
                var mode = (Mode)((descriptor >> N.MetadataModeShift) & N.ByteMask);
                byte length = mode switch
                {
                    Mode.Implied or Mode.Accumulator or Mode.NopOneCycle => N.SingleByteInstructionLength,
                    Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY or Mode.Indirect or
                    Mode.AbsoluteIndexedIndirect or Mode.NopAbsolute => N.ThreeByteInstructionLength,
                    Mode.NopRepeatedOperand when (byte)(descriptor >> N.MetadataRepeatedShift)
                        == N.CmosLongNopRepeatedCycles => N.ThreeByteInstructionLength,
                    _ => N.TwoByteInstructionLength
                };
                bool stop = mode == Mode.Relative || operation is Op.Brk or Op.Jam or Op.Jsr
                    or Op.Jmp or Op.Rts or Op.Rti or Op.Plp or Op.Cld or Op.Sed;
                bool direct;
                if (mode == Mode.Accumulator)
                    direct = operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror;
                else if (mode == Mode.Implied)
                    direct = operation is Op.Tax or Op.Tay or Op.Txa or Op.Tya or Op.Tsx or Op.Txs
                        or Op.Dex or Op.Dey or Op.Inx or Op.Iny or Op.Clc or Op.Sec or Op.Cli
                        or Op.Sei or Op.Clv or Op.Nop;
                else
                    direct = (mode is Mode.Immediate or Mode.ZeroPage or Mode.Absolute
                            or Mode.ZeroPageX or Mode.ZeroPageY or Mode.AbsoluteX or Mode.AbsoluteY
                            or Mode.IndexedIndirect or Mode.IndirectIndexed)
                        && (operation is Op.Ora or Op.And or Op.Eor or Op.Adc or Op.Sbc or Op.Lda
                            or Op.Ldx or Op.Ldy or Op.Cmp or Op.Cpx or Op.Cpy or Op.Bit or Op.Nop);
                table[opcode] = new(length, stop, direct);
            }
            return table;
        }


        private static uint[] Create(bool cmos)
        {
            var table = GC.AllocateArray<uint>(N.OpcodeCount, pinned: true);
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                Op operation;
                Mode mode;
                byte repeated;
                Phase first;
                if (cmos)
                {
                    CmosInstruction definition = CmosDecode.Instructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = definition.RepeatedCycles;
                    first = definition.FirstPhase;
                }
                else
                {
                    NmosInstruction definition = NmosInstructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = 0;
                    first = definition.FirstPhase;
                }
                table[opcode] = (byte)operation
                    | ((uint)(byte)mode << N.MetadataModeShift)
                    | ((uint)repeated << N.MetadataRepeatedShift)
                    | ((uint)(byte)first << N.MetadataPhaseShift);
            }
            return table;
        }
    }
}
```

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Capture.cs`.

Remplacer la déclaration de données :
```csharp
        private readonly record struct CapturedInstruction(
            ushort Address, byte Opcode, uint Descriptor, ushort Next, bool EndsBlock);
```

Par cette déclaration complète :
```csharp
        private readonly record struct CapturedInstruction(
            ushort Address, byte Opcode, uint Descriptor, ushort Next, bool EndsBlock,
            bool DirectReadCandidate);
```

Pour `CaptureInstructions`, le code actuel complet figure dans les corrections de capture précédentes. **La version cumulative suivante remplace ces versions**, en réunissant table de compilation, exclusion des adresses précises au milieu d’un bloc et maintien des blocs non directs de plusieurs instructions. Ne pas appliquer ensuite une ancienne version de cette méthode.

Nouveau code complet de `CaptureInstructions` :
```csharp
        private J.IrBlock CaptureInstructions(J.Key key)
        {
            if (((key.Mode >> N.PhaseKeyShift) & N.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (N.SinglePhaseVariant | N.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            CompilationOpcode[] compilation = ReferenceEquals(_metadata, PortableDecode.Cmos)
                ? PortableDecode.CmosCompilation : PortableDecode.NmosCompilation;
            var instructions = new List<CapturedInstruction>(N.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < N.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
                uint descriptor = _metadata[opcode];
                CompilationOpcode definition = compilation[opcode];
                ushort next = unchecked((ushort)(address + definition.Length));
                bool stop = definition.EndsBlock;
                instructions.Add(new(address, opcode, descriptor, next, stop,
                    definition.DirectReadCandidate));
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            _instructionBlockStarts.Add(checked((ushort)key.Pc));
            byte[] snapshot = new byte[instructions.Count * N.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> N.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (N.AtomicReadVariant | N.PreciseReadVariant)) == N.AtomicReadVariant
                && _cpu.CanDeferReadCycles && !_preciseReadAddresses.Contains(checked((ushort)key.Pc))
                && CanCompileDirectRead(instructions[0]);
            if (directReads)
            {
                int count = 0;
                while (count < instructions.Count
                    && CanCompileDirectRead(instructions[count])
                    && !_preciseReadAddresses.Contains(instructions[count].Address))
                {
                    count++;
                }
                if (count < instructions.Count)
                    instructions.RemoveRange(count, instructions.Count - count);
                snapshot = snapshot[..(count * N.CapturedInstructionBytes)];
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            J.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
```

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Direct.Reads.cs`.

Avant — méthode complète :
```csharp
        private static bool CanCompileDirectRead(CapturedInstruction instruction)
        {
            var operation = (Op)(instruction.Descriptor & N.ByteMask);
            var mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
            if (mode == Mode.Accumulator)
                return operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror;
            if (mode == Mode.Implied)
                return operation is Op.Tax or Op.Tay or Op.Txa or Op.Tya or Op.Tsx or Op.Txs
                    or Op.Dex or Op.Dey or Op.Inx or Op.Iny or Op.Clc or Op.Sec or Op.Cli
                    or Op.Sei or Op.Clv or Op.Nop;
            return mode is Mode.Immediate or Mode.ZeroPage or Mode.Absolute or Mode.ZeroPageX or Mode.ZeroPageY
                    or Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndexedIndirect or Mode.IndirectIndexed
                && operation is Op.Ora or Op.And or Op.Eor or Op.Adc or Op.Sbc or Op.Lda
                    or Op.Ldx or Op.Ldy or Op.Cmp or Op.Cpx or Op.Cpy or Op.Bit or Op.Nop;
        }
```

Nouvelle méthode complète :
```csharp
        private static bool CanCompileDirectRead(CapturedInstruction instruction)
            => instruction.DirectReadCandidate;
```

### Qu’est-ce que ces tables ne doivent pas précalculer ?

Les adresses effectives dépendant des registres, franchissements de page, résultats ALU, retenues, flags, conditions de branchement et interruptions restent dynamiques. Les opcodes attendus restent comparés aux octets réellement lus pour l’automodification. Les fonctions de référence Beebjit relatives aux instructions dynamiques ne justifient pas de supprimer ces gardes.

Dans `Mos.6502.IR.Phases.cs`, un opcode capturé publie déjà son descripteur constant ; le décodage de l’opcode réel est réservé au chemin nécessitant ce décodage. Les passes de repli des constantes du Common s’exécutent pendant la compilation. De même, le switch C# du compilateur d’IR sélectionne les instructions à émettre : ce n’est pas un switch exécuté par chaque instruction native produite. Le remplacer par des délégués n’apporterait pas la table de données demandée.

Le bénéfice recherché ici est la suppression de classifications statiques répétées. Il ne remplace pas le traitement des callbacks, de la granularité ou des invalidations identifiés plus haut. Aucune augmentation de FPS n’est affirmée. Aucun fichier de production n’est créé, supprimé ou modifié par cette analyse ; les blocs ci-dessus sont des propositions à appliquer ultérieurement.

## Solution proposer par ChatGPT — faut-il réutiliser FirstPhase dans la table native ?

Oui. Après les ajouts proposés à `NmosInstruction` et `CmosInstruction`, la table native doit consommer `definition.FirstPhase` au lieu de refaire la classification. Le **nouveau fichier complet proposé** `Mos.6502.Jit.Decode.Table.cs` ci-dessus est corrigé directement : les deux branches de `Create` lisent ce champ. L’extrait « Avant » conserve le code antérieur pour désigner le remplacement.

Cette modification dépend des structures complètes `NmosInstruction` et `CmosInstruction` proposées plus haut. Elle ne s’applique pas isolément avant leur champ `FirstPhase`. Le mot `uint` garde ses offsets et son format ; le tableau reste épinglé, et les tables de compilation restent dérivées des mêmes métadonnées.

Le calcul supprimé se faisait **une fois pendant la construction des tables**, pas à chaque instruction native. C’est une centralisation pertinente, sans preuve de gain significatif de FPS. Le bénéfice éventuel en boucle interprétée vient de l’utilisation de la première phase déjà stockée, proposée séparément plus haut.

### L’appréciation et l’ordre proposés changent-ils le périmètre actuel ?

Non. Retrait ciblé, exclusion des adresses incompatibles, regroupement des blocs et repli atomique restent des propositions à appliquer et valider ; les optimisations de table et le garde Econet sont également non appliqués. Le dernier ordre suggéré est consigné dans le document Common : Common, blocs 6502, repli atomique, tables, puis validations machine sur demande. Ce n’est pas une instruction d’exécuter maintenant ces changements ou ces tests.

La réduction du nombre de callbacks demeure non résolue par les seuls correctifs communs. Ceux-ci peuvent diminuer leur coût unitaire et éviter des entrées ou invalidations inutiles, sans garantir à eux seuls des blocs suffisamment longs ni moins d’appels matériels par instruction.

## Complément callbacks — travail documentaire

- [x] Intégrer les fusions pertinentes proposées dans `Mos.6502.Dynarec.Callbacks.Corrections.md`.
  - [x] Ajouter dans ce document l’appréciation de cohérence, les différences avec les propositions existantes et les décomptes statiques.
  - [x] Ajouter dans ce document les remplacements complets proposés pour les cinq fichiers du frontend 6502, sans toucher aux sources.
  - [x] Modifier les mentions précédentes devenues incomplètes et préciser les dépendances, limites et versions de contrat.

## Solution proposer par ChatGPT — comment réduire le nombre de callbacks du chemin précis ?

Source : `Mos.6502.Dynarec.Callbacks.Corrections.md`, document fourni, base annoncée `ec1e26867`. Le présent ajout compare cette proposition aux corrections déjà écrites ; aucun nouvel audit des sources, compilation, test ou mesure n’est exécuté. Les remplacements restent proposés, **non appliqués**.

### Est-ce déjà couvert par les correctifs précédents ?

Non. Les correctifs Common réduisent certains coûts unitaires et les entrées inutiles ; le repli `Step` et les blocs multi-instructions réduisent d’autres frontières. La fusion `Complete`/`EndCycle` était seulement une direction sans code complet. Le présent lot fournit maintenant ses remplacements coordonnés, ainsi que la fusion préparation/lecture/acceptation d’opcode et le traitement CMOS.

### Le regroupement proposé est-il cohérent ?

Oui comme proposition à valider : il garde les opérations CPU en IR et les mêmes méthodes d’accès au bus ; les actions fusionnées restent à l’intérieur de leur cycle. Il distingue les sorties RESET consommé, changement de phase, lecture non réussie et diversion de l’opcode tenu. Les complétions et échantillonnages sont déclarés pendant la compilation, réinitialisés avant chaque phase émise, puis exécutés dans le helper de fin de cette phase. Ils ne sont pas reportés à l’instruction suivante.

Le lot est distinct du chemin de lecture directe : celui-ci garde `CommitReadCycles` et son contrat sans effet sur l’état. Le nouveau `FinishPhase` doit importer les valeurs CPU modifiées par l’IR, échantillonner le branchement avant la complétion, puis fermer le cycle et exporter l’état. Les signatures, identifiants, appels émis et dispatcher doivent être remplacés ensemble.

La fusion réduit aussi le nombre de passages par le pont où les échéances et demandes en attente sont examinées. Sa cohérence structurelle ne prouve donc pas encore l’équivalence de toutes les frontières d’événements, de RESET/RDY/IRQ/NMI ou des sorties anticipées. Ces limites restent explicites ; aucun retrait de protection Common n’est proposé.

### Quels gains sont seulement des décomptes statiques ?

| Instruction, chemin précis, sans préparation RESET répétée | Avant | Après | Cycles invités |
|---|---:|---:|---:|
| NMOS STA zp | 9 | 6 | 3 |
| NMOS LDA #imm | 7 | 4 | 2 |
| NMOS branchement non pris | 8 | 4 | 2 |
| CMOS NOP d'un cycle | 5 | 2 | 1 |

Ces nombres sont des décomptes de l'émission de helpers sur des instructions sans faute, sans attente et sans interruption. Ils ne constituent pas une mesure de FPS, ni un taux garanti sur l'ensemble d'Elite. Une instruction directe déjà compilée avec CommitReadCycles bénéficie de son chemin existant et reste à un callback. La préparation RESET reste émise séparément sur les phases hors opcode lorsque requise.

Exemple STA zp : avant (BeforePhase, Read, AcceptHeldOpcode, EndCycle) + (Read, EndCycle) + (Write, Complete, EndCycle). Après (ReadOpcode, EndCycle) + (Read, EndCycle) + (Write, FinishPhase). Chaque cycle et son accès matériel sont conservés ; la fermeture de l'oscillateur reste après l'opération CPU de ce cycle.


### Quels fichiers sont concernés et dans quel ordre ?

Les cinq fichiers et leurs remplacements exacts suivent. Aucun ajout, déplacement ou suppression de fichier de production. La suppression des quatre anciens identifiants de helpers concerne le **contrat proposé**, pas la suppression des fonctionnalités. Ne pas remplacer intégralement `Mos.6502.Jit.Frontend.cs` : conserver les corrections précédentes de lecture directe, de capture et de repli ; seuls les signatures et `PrepareHelper` sont concernés ici.

Le numéro 8 est la succession proposée de la base 7 du document. Il doit identifier ce nouveau contrat de façon unique lors d’une application ultérieure. Le format d’état reste en révision 1. Les cinq arguments de `FinishPhase` utilisent le calcul de capacité déjà prévu par le Common ; aucun agrandissement arbitraire de tampon n’est proposé.

### Comment distinguer les sorties du chargement d’opcode et réviser son contrat ?

#### Résultats du chargement d'opcode fusionné

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs`

**Ancien :**

```csharp
    internal const uint ReadSuccess = 1u << 8;
```

**Nouveau :**

```csharp
    internal const uint ReadSuccess = 1u << 8;
    internal const uint OpcodePhaseConsumed = 1u << 9;
    internal const uint OpcodePhaseChanged = 1u << 10;
    internal const uint OpcodeDiverted = 1u << 11;
```

#### Contrat des helpers : suppression des entrées redondantes

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs`

**Ancien :**

```csharp
    internal const int BeforePhaseHelper = 0;
    internal const int ReadHelper = 1;
    internal const int WriteHelper = 2;
    internal const int CompleteHelper = 3;
    internal const int BranchSampleHelper = 4;
    internal const int ResolveVectorHelper = 5;
    internal const int AcceptHeldOpcodeHelper = 6;
    internal const int FinishOpcodeHelper = 7;
    internal const int ResetCompleteHelper = 8;
    internal const int MemoryLockHelper = 9;
    internal const int EndCycleHelper = 10;
    internal const int InvalidateCodeHelper = 11;
    internal const int DecodeActualOpcodeHelper = 12;
    internal const int CommitReadCyclesHelper = 13;
    internal const int HelperCount = 14;
```

**Nouveau :**

```csharp
    internal const int BeforePhaseHelper = 0;
    internal const int ReadHelper = 1;
    internal const int WriteHelper = 2;
    internal const int FinishPhaseHelper = 3;
    internal const int ResolveVectorHelper = 4;
    internal const int ReadOpcodeHelper = 5;
    internal const int FinishOpcodeAndEndCycleHelper = 6;
    internal const int ResetCompleteHelper = 7;
    internal const int MemoryLockHelper = 8;
    internal const int EndCycleHelper = 9;
    internal const int InvalidateCodeHelper = 10;
    internal const int DecodeActualOpcodeHelper = 11;
    internal const int CommitReadCyclesHelper = 12;
    internal const int HelperCount = 13;
```

#### Version de contrat : ne pas réutiliser les anciens blocs

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs`

**Ancien :**

```csharp
    internal const ulong FrontendRevision = 7;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 7;
```

**Nouveau :**

```csharp
    internal const ulong FrontendRevision = 8;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 8;
```

### Comment raccorder les signatures et la synchronisation du frontend ?

#### Signatures du frontend

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs`

**Ancien :**

```csharp
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []),
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32], J.HelperStateEffects.Read),
            new(null, []),
            new(J.IrType.I32, []),
            new(null, []),
            new(null, []),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, []),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32], J.HelperStateEffects.None)
        ];
```

**Nouveau :**

```csharp
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []), // BeforePhase
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // Read
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // Write
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32, J.IrType.I32,
                J.IrType.I32, J.IrType.I32]), // FinishPhase
            new(null, []), // ResolveVector
            new(J.IrType.I32, []), // ReadOpcode
            new(J.IrType.I32, [J.IrType.I32]), // FinishOpcodeAndEndCycle
            new(null, []), // ResetComplete
            new(null, [J.IrType.I32]), // MemoryLock
            new(J.IrType.I32, [J.IrType.I32]), // EndCycle
            new(null, []), // InvalidateCode
            new(null, [J.IrType.I32]), // DecodeActualOpcode
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32], J.HelperStateEffects.None)
        ];
```

#### Supprimer la spécialisation de l'ancien helper de branchement

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs`

**Ancien :**

```csharp
        public void PrepareHelper(int helper, J.Key instruction)
        {
            if (helper == N.BranchSampleHelper)
                _cpu._p = (byte)_cpu.PortableWords[(int)N.Word.P];
            else
                _cpu.ImportPortable6502();
        }
```

**Nouveau :**

```csharp
        public void PrepareHelper(int helper, J.Key instruction)
            => _cpu.ImportPortable6502();
```

### Comment exécuter les actions fusionnées sans réordonner les accès matériels ?

#### Dispatcher : fusion de fin d'instruction, branchement et fin de cycle

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs`

**Ancien :**

```csharp
        public J.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            switch (helper)
            {
                case N.BeforePhaseHelper:
                    RequireArguments(arguments, 0);
                    long preparationStart = _cpu.Cycles;
                    result.Low = PreparePhase();
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low != N.PhaseReady) _diagnosticInstructionInProgress = false;
#endif
                    return new(J.CallbackResult.Completed,
                        checked((uint)(_cpu.Cycles - preparationStart)), 0, true);
                case N.CommitReadCyclesHelper:
                    return CommitReadCycles(arguments, out result);
                case N.ReadHelper:
                    return ReadCycle(arguments, out result);
                case N.WriteHelper:
                    return WriteCycle(arguments, out result);
            }
            long before = _cpu.Cycles;
            switch (helper)
            {
                case N.CompleteHelper:
                    RequireArguments(arguments, 2);
                    if (arguments[1].Low == 0) break;
                    Phase next = (Phase)arguments[0].Low;
                    if (_cpu.cmos)
                    {
                        if (next != Phase.Opcode)
                            throw new InvalidOperationException(N.StateError);
                        _cpu.CompleteCmosInstruction();
                    }
                    else _cpu.CompleteNmosInstruction(next);
#if RML_DYNAREC_DIAGNOSTICS
                    if (_diagnosticInstructionInProgress) _diagnosticNativeInstructions++;
                    _diagnosticInstructionInProgress = false;
#endif
                    break;
                case N.BranchSampleHelper:
                    RequireArguments(arguments, 2);
                    if (arguments[0].Low == 0) break;
                    bool irq = _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0;
                    if (arguments[1].Low != 0)
                    {
                        _cpu._branchIrqSample |= irq;
                        _cpu._branchNmiSample |= _cpu._nmiPrevious;
                    }
                    else
                    {
                        _cpu._branchIrqSample = irq;
                        _cpu._branchNmiSample = _cpu._nmiPrevious;
                    }
                    break;
                case N.ResolveVectorHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos)
                    {
                        if (_cpu._cmosHardwareInterrupt && _cpu._cmosVector == C.IrqVector
                            && _cpu._nmiPending)
                        {
                            _cpu._cmosVector = C.NmiVector;
                            _cpu._nmiPending = _cpu._nmiAccepted = false;
                        }
                    }
                    else
                    {
                        _cpu._nmosVector = _cpu.InterruptVector(
                            _cpu._nmosVector, _cpu._nmosHardwareInterrupt);
                    }
                    break;
                case N.AcceptHeldOpcodeHelper:
                    RequireArguments(arguments, 0);
                    result.Low = AcceptHeldOpcode() ? 1UL : 0UL;
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low == 0) _diagnosticInstructionInProgress = true;
#endif
                    break;
                case N.FinishOpcodeHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
                        _cpu.CompleteCmosInstruction();
#if RML_DYNAREC_DIAGNOSTICS
                    if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
                    {
                        _diagnosticNativeInstructions++;
                        _diagnosticInstructionInProgress = false;
                    }
                    else _diagnosticInstructionInProgress = true;
#endif
                    break;
                case N.ResetCompleteHelper:
                    RequireArguments(arguments, 0);
                    _cpu._irqPending = false;
                    _cpu._nmiAccepted = _cpu._nmiPrevious;
                    if (_cpu.cmos) _cpu._cmosPhase = Phase.Opcode;
                    else _cpu._nmosPhase = Phase.Opcode;
                    break;
                case N.MemoryLockHelper:
                    RequireArguments(arguments, 1);
                    _cpu.SetMemoryLock(arguments[0].Low != 0);
                    break;
                case N.DecodeActualOpcodeHelper:
                    RequireArguments(arguments, 1);
                    if (arguments[0].Low >= (ulong)_metadata.Length)
                        throw new InvalidOperationException(N.StateError);
                    uint actualDescriptor = _metadata[checked((int)arguments[0].Low)];
                    uint[] words = _cpu.PortableWords;
                    words[(int)N.Word.Operation] = actualDescriptor & N.ByteMask;
                    words[(int)N.Word.AddressMode] = (actualDescriptor >> N.MetadataModeShift) & N.ByteMask;
                    words[(int)N.Word.RepeatedCycles] = (actualDescriptor >> N.MetadataRepeatedShift) & N.ByteMask;
                    words[(int)N.Word.NopRemaining] = words[(int)N.Word.RepeatedCycles];
                    words[(int)N.Word.Phase] = actualDescriptor >> N.MetadataPhaseShift;
                    _cpu.ImportPortable6502();
                    break;
                case N.InvalidateCodeHelper:
#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticOpcodeMismatches++;
#endif
                    RequireArguments(arguments, 0);
                    _instructionBlockStarts.Clear();
                    _engine!.InvalidateCode();
                    break;
                case N.EndCycleHelper:
                    RequireArguments(arguments, 1);
                    _cpu.FinishPortableClock();
                    result.Low = (!_cpu._portableSinglePhase && _canContinue?.Invoke() != true) ||
                        (arguments[0].Low == 0 && _cpu._samplesReset) ? 1UL : 0UL;
                    break;
                default:
                    throw new InvalidOperationException(N.StateError);
            }
            if (helper != N.BranchSampleHelper)
                _cpu.ExportPortable6502();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }
```

**Nouveau :**

```csharp
        public J.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            switch (helper)
            {
                case N.BeforePhaseHelper:
                    RequireArguments(arguments, 0);
                    long preparationStart = _cpu.Cycles;
                    result.Low = PreparePhase();
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low != N.PhaseReady) _diagnosticInstructionInProgress = false;
#endif
                    return new(J.CallbackResult.Completed,
                        checked((uint)(_cpu.Cycles - preparationStart)), 0, true);
                case N.ReadOpcodeHelper:
                    return ReadOpcodeCycle(arguments, out result);
                case N.CommitReadCyclesHelper:
                    return CommitReadCycles(arguments, out result);
                case N.ReadHelper:
                    return ReadCycle(arguments, out result);
                case N.WriteHelper:
                    return WriteCycle(arguments, out result);
            }
            long before = _cpu.Cycles;
            switch (helper)
            {
                case N.FinishPhaseHelper:
                    RequireArguments(arguments, 5);
                    SampleBranch(arguments[2].Low != 0, arguments[3].Low != 0);
                    if (arguments[1].Low != 0)
                        CompleteInstruction((Phase)arguments[0].Low);
                    result.Low = EndCycle(arguments[4].Low != 0);
                    break;
                case N.ResolveVectorHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos)
                    {
                        if (_cpu._cmosHardwareInterrupt && _cpu._cmosVector == C.IrqVector
                            && _cpu._nmiPending)
                        {
                            _cpu._cmosVector = C.NmiVector;
                            _cpu._nmiPending = _cpu._nmiAccepted = false;
                        }
                    }
                    else
                    {
                        _cpu._nmosVector = _cpu.InterruptVector(
                            _cpu._nmosVector, _cpu._nmosHardwareInterrupt);
                    }
                    break;
                case N.FinishOpcodeAndEndCycleHelper:
                    RequireArguments(arguments, 1);
                    if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
                    {
                        _cpu.CompleteCmosInstruction();
#if RML_DYNAREC_DIAGNOSTICS
                        _diagnosticNativeInstructions++;
                        _diagnosticInstructionInProgress = false;
#endif
                    }
#if RML_DYNAREC_DIAGNOSTICS
                    else _diagnosticInstructionInProgress = true;
#endif
                    result.Low = EndCycle(arguments[0].Low != 0);
                    break;
                case N.ResetCompleteHelper:
                    RequireArguments(arguments, 0);
                    _cpu._irqPending = false;
                    _cpu._nmiAccepted = _cpu._nmiPrevious;
                    if (_cpu.cmos) _cpu._cmosPhase = Phase.Opcode;
                    else _cpu._nmosPhase = Phase.Opcode;
                    break;
                case N.MemoryLockHelper:
                    RequireArguments(arguments, 1);
                    _cpu.SetMemoryLock(arguments[0].Low != 0);
                    break;
                case N.DecodeActualOpcodeHelper:
                    RequireArguments(arguments, 1);
                    if (arguments[0].Low >= (ulong)_metadata.Length)
                        throw new InvalidOperationException(N.StateError);
                    uint actualDescriptor = _metadata[checked((int)arguments[0].Low)];
                    uint[] words = _cpu.PortableWords;
                    words[(int)N.Word.Operation] = actualDescriptor & N.ByteMask;
                    words[(int)N.Word.AddressMode] = (actualDescriptor >> N.MetadataModeShift) & N.ByteMask;
                    words[(int)N.Word.RepeatedCycles] = (actualDescriptor >> N.MetadataRepeatedShift) & N.ByteMask;
                    words[(int)N.Word.NopRemaining] = words[(int)N.Word.RepeatedCycles];
                    words[(int)N.Word.Phase] = actualDescriptor >> N.MetadataPhaseShift;
                    _cpu.ImportPortable6502();
                    break;
                case N.InvalidateCodeHelper:
#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticOpcodeMismatches++;
#endif
                    RequireArguments(arguments, 0);
                    _instructionBlockStarts.Clear();
                    _engine!.InvalidateCode();
                    break;
                case N.EndCycleHelper:
                    RequireArguments(arguments, 1);
                    result.Low = EndCycle(arguments[0].Low != 0);
                    break;
                default:
                    throw new InvalidOperationException(N.StateError);
            }
            _cpu.ExportPortable6502();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private void CompleteInstruction(Phase next)
        {
            if (_cpu.cmos)
            {
                if (next != Phase.Opcode)
                    throw new InvalidOperationException(N.StateError);
                _cpu.CompleteCmosInstruction();
            }
            else _cpu.CompleteNmosInstruction(next);
#if RML_DYNAREC_DIAGNOSTICS
            if (_diagnosticInstructionInProgress) _diagnosticNativeInstructions++;
            _diagnosticInstructionInProgress = false;
#endif
        }

        private void SampleBranch(bool enabled, bool accumulate)
        {
            if (!enabled) return;
            bool irq = _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0;
            if (accumulate)
            {
                _cpu._branchIrqSample |= irq;
                _cpu._branchNmiSample |= _cpu._nmiPrevious;
            }
            else
            {
                _cpu._branchIrqSample = irq;
                _cpu._branchNmiSample = _cpu._nmiPrevious;
            }
        }

        private ulong EndCycle(bool prepareEveryPhase)
        {
            _cpu.FinishPortableClock();
            return (!_cpu._portableSinglePhase && _canContinue?.Invoke() != true) ||
                (!prepareEveryPhase && _cpu._samplesReset) ? 1UL : 0UL;
        }
```

#### Chargement d'opcode : préparation, lecture, acceptation dans un seul callback

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs`

**Ancien :**

```csharp
        private J.CallbackEffect ReadCycle(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue)
                throw new InvalidOperationException(N.StateError);
            ushort address = (ushort)arguments[0].Low;
            bool sync = arguments[1].Low != 0;
            long before = _cpu.Cycles;
            _cpu.BeginPortableClock(address, writing: false, value: 0, sync: sync);
            byte value = 0;
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos
                    ? _cpu.ReadCmosCycle(address, out value, sync)
                    : _cpu.ReadNmosCycle(address, out value, sync);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            _cpu.ExportPortable6502();
            result = new J.Slot { Low = value | (success ? N.ReadSuccess : 0u) };
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            return new(J.CallbackResult.Completed,
                elapsed == 0 ? 0u : elapsed - 1,
                elapsed == 0 ? 0u : 1u, true);
        }
```

**Nouveau :**

```csharp
        private J.CallbackEffect ReadOpcodeCycle(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 0);
            long before = _cpu.Cycles;
            uint preparation = PreparePhase();
            uint preparationCycles = checked((uint)(_cpu.Cycles - before));
            if (preparation != N.PhaseReady)
            {
#if RML_DYNAREC_DIAGNOSTICS
                _diagnosticInstructionInProgress = false;
#endif
                result = new J.Slot
                {
                    Low = preparation == N.PhaseConsumed
                        ? N.OpcodePhaseConsumed : N.OpcodePhaseChanged
                };
                return new(J.CallbackResult.Completed, preparationCycles, 0, true);
            }

            J.CallbackEffect effect = ReadBusCycle(_cpu._pc, sync: true,
                acceptOpcode: true, out result);
            return new(effect.Result, checked(effect.ExtraCycles + preparationCycles),
                effect.AdvancedBaseCycles, true);
        }

        private J.CallbackEffect ReadCycle(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue)
                throw new InvalidOperationException(N.StateError);
            return ReadBusCycle((ushort)arguments[0].Low,
                arguments[1].Low != 0, acceptOpcode: false, out result);
        }

        private J.CallbackEffect ReadBusCycle(ushort address, bool sync,
            bool acceptOpcode, out J.Slot result)
        {
            long before = _cpu.Cycles;
            _cpu.BeginPortableClock(address, writing: false, value: 0, sync: sync);
            byte value = 0;
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos
                    ? _cpu.ReadCmosCycle(address, out value, sync)
                    : _cpu.ReadNmosCycle(address, out value, sync);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            uint elapsed = checked((uint)(_cpu.Cycles - before));

            bool diverted = false;
            uint acceptCycles = 0;
            if (success && acceptOpcode)
            {
                before = _cpu.Cycles;
                diverted = AcceptHeldOpcode();
                acceptCycles = checked((uint)(_cpu.Cycles - before));
#if RML_DYNAREC_DIAGNOSTICS
                if (!diverted) _diagnosticInstructionInProgress = true;
#endif
            }

            _cpu.ExportPortable6502();
            result = new J.Slot
            {
                Low = value | (success ? N.ReadSuccess : 0u)
                    | (diverted ? N.OpcodeDiverted : 0u)
            };
            return new(J.CallbackResult.Completed,
                checked((elapsed == 0 ? 0u : elapsed - 1) + acceptCycles),
                elapsed == 0 ? 0u : 1u, true);
        }
```

### Comment émettre ces fusions et conserver les sorties anticipées ?

#### État de compilation : différer seulement la déclaration de fin de phase

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`

**Ancien :**

```csharp
            private J.Value _opcodeMismatch = J.Value.None;
```

**Nouveau :**

```csharp
            private J.Value _opcodeMismatch = J.Value.None;
            private J.Value _completionEnabled = J.Value.None;
            private Phase _completionNext;
            private J.Value _branchSampleEnabled = J.Value.None;
            private J.Value _branchSampleAccumulate = J.Value.None;
```

#### Émission de la terminaison fusionnée

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`

**Ancien :**

```csharp
            private void Call(int helper, ReadOnlySpan<J.Value> arguments, uint? cycles = null)
                => _b.Call(helper, null, arguments, CallbackOffset(cycles ?? _cycles),
                    helper == N.BranchSampleHelper ? J.HelperStateEffects.Read : J.HelperStateEffects.ReadWrite);
            private void Complete()
            {
                Complete(Const(1));
                _nextPhase = Phase.Opcode;
            }
            private void Complete(J.Value enabled, Phase next = Phase.Opcode)
                => Call(N.CompleteHelper, [Const((uint)next), enabled]);
```

**Nouveau :**

```csharp
            private void Call(int helper, ReadOnlySpan<J.Value> arguments, uint? cycles = null)
                => _b.Call(helper, null, arguments, CallbackOffset(cycles ?? _cycles),
                    J.HelperStateEffects.ReadWrite);

            private void Complete()
            {
                Complete(Const(1));
                _nextPhase = Phase.Opcode;
            }

            private void Complete(J.Value enabled, Phase next = Phase.Opcode)
            {
                if (!_completionEnabled.IsNone)
                    throw new InvalidOperationException(N.StateError);
                _completionEnabled = enabled;
                _completionNext = next;
            }

            private void SampleBranch(J.Value enabled, J.Value accumulate)
            {
                if (!_branchSampleEnabled.IsNone)
                    throw new InvalidOperationException(N.StateError);
                _branchSampleEnabled = enabled;
                _branchSampleAccumulate = accumulate;
            }

            private J.Value EmitEndCycle(uint totalCycles)
            {
                J.Value prepare = Const(_prepareEveryPhase ? 1u : 0u);
                uint cycles = checked(totalCycles - _checkpointCycleBase);
                if (_cmos && _phase == Phase.Opcode)
                    return _b.Call(N.FinishOpcodeAndEndCycleHelper, J.IrType.I32,
                        [prepare], cycles);
                if (!_completionEnabled.IsNone || !_branchSampleEnabled.IsNone)
                {
                    J.Value complete = _completionEnabled.IsNone ? Const(0) : _completionEnabled;
                    J.Value sample = _branchSampleEnabled.IsNone ? Const(0) : _branchSampleEnabled;
                    J.Value accumulate = _branchSampleAccumulate.IsNone
                        ? Const(0) : _branchSampleAccumulate;
                    return _b.Call(N.FinishPhaseHelper, J.IrType.I32,
                        [Const((uint)_completionNext), complete, sample, accumulate, prepare], cycles);
                }
                return _b.Call(N.EndCycleHelper, J.IrType.I32, [prepare], cycles);
            }
```

#### Boucle de compilation complète : préparer une seule fois

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`

**Ancien :**

```csharp
            internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot)
            {
                _b.Checkpoint(_key.Pc, 0);
                uint totalCycles;
                int instructionIndex = 0;
                while (true)
                {
                    _nextPhase = null;
                    _exitCondition = J.Value.None;
                    _opcodeMismatch = J.Value.None;
                    if (_phase == Phase.Opcode && _instructions is not null)
                    {
                        CapturedInstruction instruction = _instructions[instructionIndex];
                        _expectedOpcode = instruction.Opcode;
                        _expectedDescriptor = instruction.Descriptor;
                        _operation = (Op)(instruction.Descriptor & N.ByteMask);
                        _mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
                        _repeated = (byte)(instruction.Descriptor >> N.MetadataRepeatedShift);
                        if (_cmos)
                        {
                            var definition = new CmosInstruction(_operation, _mode, _repeated);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        else
                        {
                            var definition = new NmosInstruction(_operation, _mode);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        if (_completedCycles != 0)
                        {
                            _b.Checkpoint(instruction.Address, _completedCycles);
                            _checkpointCycleBase = _completedCycles;
                            _b.Guard(NotBool(Equal(Load(N.Word.Pc), Const(instruction.Address))),
                                Destination(), J.Exit.Dispatch, _completedCycles);
                        }
                    }
                    if (_prepareEveryPhase || _phase == Phase.Opcode)
                    {
                        J.Value state = _b.Call(N.BeforePhaseHelper, J.IrType.I32, [], CallbackOffset(0));
                        _b.Guard(Equal(state, Const(N.PhaseConsumed)), Destination(),
                            _single || _present ? J.Exit.Stopped : J.Exit.CodeChanged, _completedCycles);
                        _b.Guard(Equal(state, Const(N.PhaseChanged)), Destination(), J.Exit.CodeChanged, _completedCycles);
                    }
                    EmitPhase();
                    totalCycles = checked(_completedCycles + _cycles);
                    J.Value deadline = _b.Call(N.EndCycleHelper, J.IrType.I32, [Const(_prepareEveryPhase ? 1u : 0u)], checked(totalCycles - _checkpointCycleBase));
                    if (!_opcodeMismatch.IsNone)
                    {
                        _b.BeginIf(_opcodeMismatch);
                        Call(N.InvalidateCodeHelper, [], _cycles);
                        _b.EndIf();
                        _b.Guard(_opcodeMismatch, Destination(), J.Exit.CodeChanged, totalCycles);
                    }
                    if (!_exitCondition.IsNone)
                        break; // The terminal retains both native chaining slots.
                    if (_single || _present || _nextPhase is not Phase nextPhase ||
                        totalCycles >= (_instructions is null ? N.MaximumPhaseCycles : N.MaximumBlockCycles))
                        break;
                    if (nextPhase == Phase.Opcode)
                    {
                        if (_instructions is null || _instructions[instructionIndex].EndsBlock ||
                            ++instructionIndex == _instructions.Length)
                            break;
                    }
                    _b.Guard(deadline, Destination(), J.Exit.Budget, totalCycles);
                    _completedCycles = totalCycles;
                    _phase = nextPhase;
                }
                J.Destination next = Destination();
                if (_instructions is not null)
                {
                    EmittedInstructions = Math.Min(_instructions.Length, instructionIndex + 1);
                    snapshot = snapshot[..(EmittedInstructions * N.CapturedInstructionBytes)];
                }
                return _b.Finish(new J.Terminal(_exitCondition, next, next, totalCycles, _return), snapshot, []);
            }
```

**Nouveau :**

```csharp
            internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot)
            {
                _b.Checkpoint(_key.Pc, 0);
                uint totalCycles;
                int instructionIndex = 0;
                while (true)
                {
                    _nextPhase = null;
                    _exitCondition = J.Value.None;
                    _opcodeMismatch = J.Value.None;
                    _completionEnabled = J.Value.None;
                    _completionNext = Phase.Opcode;
                    _branchSampleEnabled = J.Value.None;
                    _branchSampleAccumulate = J.Value.None;
                    if (_phase == Phase.Opcode && _instructions is not null)
                    {
                        CapturedInstruction instruction = _instructions[instructionIndex];
                        _expectedOpcode = instruction.Opcode;
                        _expectedDescriptor = instruction.Descriptor;
                        _operation = (Op)(instruction.Descriptor & N.ByteMask);
                        _mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
                        _repeated = (byte)(instruction.Descriptor >> N.MetadataRepeatedShift);
                        if (_cmos)
                        {
                            var definition = new CmosInstruction(_operation, _mode, _repeated);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        else
                        {
                            var definition = new NmosInstruction(_operation, _mode);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        if (_completedCycles != 0)
                        {
                            _b.Checkpoint(instruction.Address, _completedCycles);
                            _checkpointCycleBase = _completedCycles;
                            _b.Guard(NotBool(Equal(Load(N.Word.Pc), Const(instruction.Address))),
                                Destination(), J.Exit.Dispatch, _completedCycles);
                        }
                    }
                    if (_prepareEveryPhase && _phase != Phase.Opcode)
                    {
                        J.Value state = _b.Call(N.BeforePhaseHelper, J.IrType.I32, [], CallbackOffset(0));
                        _b.Guard(Equal(state, Const(N.PhaseConsumed)), Destination(),
                            _single || _present ? J.Exit.Stopped : J.Exit.CodeChanged, _completedCycles);
                        _b.Guard(Equal(state, Const(N.PhaseChanged)), Destination(), J.Exit.CodeChanged, _completedCycles);
                    }
                    EmitPhase();
                    totalCycles = checked(_completedCycles + _cycles);
                    J.Value deadline = EmitEndCycle(totalCycles);
                    if (!_opcodeMismatch.IsNone)
                    {
                        _b.BeginIf(_opcodeMismatch);
                        Call(N.InvalidateCodeHelper, [], _cycles);
                        _b.EndIf();
                        _b.Guard(_opcodeMismatch, Destination(), J.Exit.CodeChanged, totalCycles);
                    }
                    if (!_exitCondition.IsNone)
                        break; // The terminal retains both native chaining slots.
                    if (_single || _present || _nextPhase is not Phase nextPhase ||
                        totalCycles >= (_instructions is null ? N.MaximumPhaseCycles : N.MaximumBlockCycles))
                        break;
                    if (nextPhase == Phase.Opcode)
                    {
                        if (_instructions is null || _instructions[instructionIndex].EndsBlock ||
                            ++instructionIndex == _instructions.Length)
                            break;
                    }
                    _b.Guard(deadline, Destination(), J.Exit.Budget, totalCycles);
                    _completedCycles = totalCycles;
                    _phase = nextPhase;
                }
                J.Destination next = Destination();
                if (_instructions is not null)
                {
                    EmittedInstructions = Math.Min(_instructions.Length, instructionIndex + 1);
                    snapshot = snapshot[..(EmittedInstructions * N.CapturedInstructionBytes)];
                }
                return _b.Finish(new J.Terminal(_exitCondition, next, next, totalCycles, _return), snapshot, []);
            }
```

#### Émission opcode complète : conserver les quatre sorties

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`

**Ancien :**

```csharp
            private void Opcode()
            {
                J.Value opcode = Read(Load(N.Word.Pc), sync: true);
                if (_expectedOpcode is byte expected)
                    _opcodeMismatch = NotBool(Equal(opcode, Const(expected)));
                J.Value diverted = _b.Call(N.AcceptHeldOpcodeHelper, J.IrType.I32, [], CallbackOffset(_cycles));
                _b.Guard(diverted, Destination(), _return, checked(_completedCycles + _cycles));
                Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                if (_expectedOpcode.HasValue)
                {
                    PublishDescriptor(Const(_expectedDescriptor));
                    _b.BeginIf(_opcodeMismatch);
                    Call(N.DecodeActualOpcodeHelper, [opcode]);
                    _b.EndIf();
                }
                else
                {
                    J.Value address = _b.Unary(J.IrOp.ZeroExtend,
                        ShiftLeft(opcode, N.MetadataWordShift), J.IrType.I64);
                    J.Value descriptor = _b.Read(address, J.IrType.I32,
                        new J.Access(N.MetadataSpace, N.MetadataWordBytes, N.MetadataWordBytes,
                            J.ByteOrder.Little, SignExtend: false), CallbackOffset(_cycles));
                    PublishDescriptor(descriptor);
                }
                if (_cmos) Call(N.FinishOpcodeHelper, []);
                if (_expectedOpcode.HasValue)
                    _nextPhase = (Phase)(_expectedDescriptor >> N.MetadataPhaseShift);
            }
```

**Nouveau :**

```csharp
            private void Opcode()
            {
                J.Value encoded = _b.Call(N.ReadOpcodeHelper, J.IrType.I32, [], CallbackOffset(0));
                _b.Guard(NonZero(And(encoded, N.OpcodePhaseConsumed)), Destination(),
                    _single || _present ? J.Exit.Stopped : J.Exit.CodeChanged, _completedCycles);
                _b.Guard(NonZero(And(encoded, N.OpcodePhaseChanged)), Destination(),
                    J.Exit.CodeChanged, _completedCycles);
                _b.Guard(Equal(And(encoded, N.ReadSuccess), Const(0)),
                    Destination(), _return, checked(_completedCycles + _cycles));
                _b.Guard(NonZero(And(encoded, N.OpcodeDiverted)), Destination(),
                    _return, checked(_completedCycles + _cycles));
                J.Value opcode = Byte(encoded);
                if (_expectedOpcode is byte expected)
                    _opcodeMismatch = NotBool(Equal(opcode, Const(expected)));
                Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                if (_expectedOpcode.HasValue)
                {
                    PublishDescriptor(Const(_expectedDescriptor));
                    _b.BeginIf(_opcodeMismatch);
                    Call(N.DecodeActualOpcodeHelper, [opcode]);
                    _b.EndIf();
                }
                else
                {
                    J.Value address = _b.Unary(J.IrOp.ZeroExtend,
                        ShiftLeft(opcode, N.MetadataWordShift), J.IrType.I64);
                    J.Value descriptor = _b.Read(address, J.IrType.I32,
                        new J.Access(N.MetadataSpace, N.MetadataWordBytes, N.MetadataWordBytes,
                            J.ByteOrder.Little, SignExtend: false), CallbackOffset(_cycles));
                    PublishDescriptor(descriptor);
                }
                if (_expectedOpcode.HasValue)
                    _nextPhase = (Phase)(_expectedDescriptor >> N.MetadataPhaseShift);
            }
```

#### Branche sur franchissement de page

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`

**Ancien :**

```csharp
                        if (!_cmos) Call(N.BranchSampleHelper, [Const(1), Const(1)]);
```

**Nouveau :**

```csharp
                        if (!_cmos) SampleBranch(Const(1), Const(1));
```

#### Branche relative : conserver l'échantillonnage avant complétion

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Addressing.cs`

**Ancien :**

```csharp
                        if (!_cmos)
                            Call(N.BranchSampleHelper, [taken, Const(0)]);
```

**Nouveau :**

```csharp
                        if (!_cmos)
                            SampleBranch(taken, Const(0));
```

### Quelles invariantes empêchent de considérer la fusion comme déjà validée ?

- PreparePhase peut consommer un cycle en RESET : l'ancien callback publiait ces cycles comme ExtraCycles, sans AdvancedBaseCycles avant de sortir au checkpoint. ReadOpcode publie exactement cette distinction et retourne OpcodePhaseConsumed. Un changement de phase sans lecture sort à la durée déjà exécutée. Lorsque la phase est prête, la lecture se fait à _cpu._pc *après* la préparation.
- ReadBusCycle conserve le temps mesuré avant l'acceptation ; le premier cycle déjà exécuté est AdvancedBaseCycles, les autres cycles et le temps de préparation/acceptation sont ExtraCyclesCommitted, comme dans la somme des anciens callbacks. Les gardes de lecture annulée et diversion chargent la même durée statique que les anciens gardes. La réception de RDY/RESET après présentation et les fronts d'horloge utilisent les mêmes méthodes.
- FinishPhase s'exécute au décalage de fin du cycle, comme les anciens Complete, BranchSample et EndCycle. Il échantillonne les IRQ/NMI avant Complete, clôt l'horloge après Complete, puis vérifie la même échéance. L'import d'état entier de ce callback contient le P natif et la phase déjà calculés par l'IR. La complétion est conditionnelle, y compris pour un branchement pris ou JAM. Le nouvel export final est unique.
- Aucun changement des valeurs des opcodes, des pages mémoire, des opérations ALU, de la fréquence ou des délais des périphériques. Les callbacks matériel nécessaires restent (lecture/écriture, ticks, signaux). Le pont Common actualise l'échéance après la transaction fusionnée plutôt qu'entre deux actions sans garde d'événement intermédiaire. Les validations des frontières d'événements et de l'état portable doivent donc être exécutées avant de retenir la fusion ; ne pas supposer que le décompte statique garantit l'équivalence.
- Les helpers Receive/Write existants continuent de traiter les accès bus dans le même ordre. Aucun SuppressGCTransition.


### Comment combiner ce lot avec les propositions précédentes ?

Conserver le retrait ciblé lors d’une lecture directe impossible, les adresses précises exclues des blocs directs, la capture cumulative, le repli atomique et les tables proposées. Ce lot ne remplace aucune de leurs méthodes complètes. Dans `Mos.6502.Jit.Frontend.cs`, modifier seulement les unités indiquées ici ; ne pas rétablir l’ancien `ReadMemorySlow` ou l’ancien `InterpretInstruction` en recopiant le fichier du commit de base.

L’invalidation d’un **opcode réellement modifié**, conservée dans `InvalidateCodeHelper`, est distincte de l’échec d’une lecture directe déjà traité par retrait ciblé. Le nouvel extrait du dispatcher ne réintroduit pas de purge dans le chemin de lecture directe. La nouvelle numérotation des helpers oblige à mettre à jour ensemble tous les appels émis de ce lot et les signatures ; les anciens corps compilés ne doivent pas être réutilisés sous le contrat révisé.

Les remplacements de `Complete`, `SampleBranch` et `EmitEndCycle` concernent le chemin précis émis par `Compile`. Les champs de déclaration de fin de phase doivent être réinitialisés avant chaque phase, comme dans la nouvelle boucle complète. Ne pas déplacer `FinishPortableClock` après la phase suivante ni transformer cette fusion en regroupement arbitraire de cycles.

### Qu’est-ce qui reste hors de ce complément ?

Les écritures natives directes, la pile native, la suppression générale des synchronisations d’état et le regroupement des événements machine ne sont pas implémentés par ces extraits. Les lectures/écritures matérielles, écritures factices, mémoire automodifiante et effets vidéo/DMA restent à préserver. Le chemin direct de lecture conserve son callback par instruction ; aucun contrat de pages écrivables n’est ajouté.

Les nombres 9→6, 7→4, 8→4 et 5→2 restent les décomptes statiques du document fourni dans ses cas définis. Ils ne prouvent ni le taux moyen sous Elite ni l’équivalence temporelle ni un gain de FPS. Les compilations, traces bus et mesures proposées dans le fichier fourni ne sont pas lancées ; leur exécution reste une décision ultérieure de l’utilisateur.

## Quelles corrections sont maintenant appliquées ?

- Retrait de la liaison native courante lors d’un échec de lecture directe, sans purge générale du cache.
- Exclusion des adresses précises au milieu des blocs directs et maintien de blocs précis multi-instructions.
- Repli atomique par `Step`, avec priorité du mode phase unique et export conservé en `finally`.
- Première phase précalculée dans les définitions NMOS/CMOS, réutilisée par l’interpréteur et `PortableDecode.Create`.
- Tables de longueur, fin de bloc et admissibilité de lecture directe ; capture et consommateur adaptés.
- Garde du tick Econet en l’absence de l’interface.
- Contrats frontend/helpers révisés à 8, état conservé en révision 1 ; fusion `ReadOpcode`, `FinishPhase` et `FinishOpcodeAndEndCycle`, avec dispatcher, signatures et appels IR remplacés ensemble.

Aucun fichier de production créé, déplacé ou supprimé. Les quatre identifiants de helpers remplacés n’ont plus d’utilisation dans le code 6502. Les emplacements d’invalidation réelle d’opcode restent distincts de l’échec de lecture directe. Les corrections Common nécessaires sont appliquées dans le même worktree.

Les décomptes de callbacks du document restent statiques. Aucune nouvelle valeur de FPS, de ns ou d’allocations n’est disponible. Compilation, événements/interruptions, cycles bus, restauration d’état et ABI restent à valider lorsque l’utilisateur demandera ces vérifications. Aucun commit effectué.

## Quel problème reste observé pendant MAJ 2 ?

Commit `973acc91b`. Build Debug reconstruit dans Current ; même état Elite et mêmes empreintes initiales de vidéo, ROM et média que la référence. Dix secondes de chauffe et trente secondes mesurées, sans instrumentation de profilage. Interpréteur : 54,324 FPS ; dynarec : 21,653 FPS. Le dynarec reste environ 2,51 fois plus lent malgré son amélioration par rapport à la référence historique (16,206 FPS). Il n’est donc pas considéré comme corrigé en performances.

Activité native mesurée : 24 599 entrées et 792 retraits pour 650 images. Ces compteurs ne mesurent pas les callbacks ni leur coût et ne suffisent pas à attribuer le ralentissement restant. La granularité et les accès/helpers encore nécessaires restent des pistes à traiter après les mesures demandées. Aucun autre correctif n’est appliqué pendant cette campagne.

## Que confirme la campagne MAJ 2 terminée ?

Les six passages du commit `973acc91b` sont inscrits dans la ligne MAJ 2 du référentiel FPS. Les trois builds sont conservés dans `Current/{Debug,DebugOptimized,Release}`, avec leurs manifests et empreintes. Compilation du banc et de ses dépendances réussie dans les trois configurations, sans avertissement ni erreur après reprise du build Release. Le manque d’espace pendant sa première préparation n’est pas un défaut d’émulation.

Même état Elite, vidéo initiale, ROM, média, RAM et mode cassette pour les six résultats ; 10 secondes de chauffe et 30 secondes mesurées. Aucun profileur activé. Chaque passage est terminé avec un code de sortie nul ; les trois passages interprétés n’ont aucune entrée native et les trois passages dynarec ont une activité native effective.

| Configuration | Interpréteur MAJ 2 | Dynarec MAJ 2 | Rapport temps/image dynarec / interpréteur |
|---|---:|---:|---:|
| Debug | 54.324 FPS | 21.653 FPS | ×2.51 |
| DebugOptimized | 313.658 FPS | 138.495 FPS | ×2.26 |
| Release | 324.398 FPS | 132.031 FPS | ×2.46 |

Le problème de performance du dynarec reste ouvert : il demeure plus lent que l’interpréteur dans les trois configurations. Les gains par rapport aux références historiques ne permettent pas d’attribuer séparément le bénéfice à chaque correction. Charge hôte non maîtrisée et une mesure par cas : les écarts ne prouvent pas à eux seuls une régression ou un gain causal reproductible. Les empreintes initiales communes et la réussite des passages ne remplacent pas une validation complète des cycles, interruptions et contrats ABI.

Pistes restantes : nombre et coût des callbacks du chemin précis, synchronisations d’état encore nécessaires, part du code invité couverte par les lectures directes, longueur des blocs et fréquence des sorties. Cette campagne sans instrumentation ne mesure pas ces contributions ; aucune cause nouvelle n’est présentée comme démontrée et aucune correction supplémentaire n’est appliquée.
