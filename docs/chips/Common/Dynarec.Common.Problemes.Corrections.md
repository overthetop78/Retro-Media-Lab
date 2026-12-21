# Dynarec commun — corrections et statut des essais

> **Version conservee : celle mesuree a 53,44 FPS, frontend21. Ce document contient aussi des codes historiques. Les mentions NON CONSERVE, NON APPLIQUE ou NON VALIDE signifient NE PAS APPLIQUER. Les blocs restent pour tracabilite avant le commit.**
>
> **NON CONSERVE** : essai applique puis retire. **NON APPLIQUE** : proposition absente de la version choisie. **NON VALIDE** : validation incomplete, donc non retenue. **VERSION HISTORIQUE REMPLACEE** : ancien code complet a ne pas recopier, meme si le mecanisme a ete conserve dans une version ulterieure. Un manque de gain ne prouve pas un defaut fonctionnel.

## Inventaire des versions non retenues ou historiques

| Lot ou version | Statut |
| --- | --- |
| Pourquoi le code déjà disponible provoque-t-il des sorties CodeMissing ? | LOT MIXTE HISTORIQUE — X64 CONSERVE APRES REEVALUATION ; X86/ARM64 NON APPLIQUES |
| Adresses constantes x64 — calcul des indices à la compilation | NON CONSERVE — NE PAS APPLIQUER |
| Nouvel essai du chaînage — x64 seul avec FIFO et 32 Mio | VERSION HISTORIQUE REMPLACEE — NON CONSERVEE TELLE QUELLE |
| Retrait des compteurs temporaires du runtime | INSTRUMENTS TEMPORAIRES RETIRES |


## État des remplacements de la campagne en cours

> **STATUT : NOTE DE SUIVI, PAS UNE CORRECTION A APPLIQUER.** Inventaire du code conserve et des essais retires.

| Remplacement | État dans les sources |
| --- | --- |
| Retrait FIFO global des bindings lors d’un manque de capacité | Conservé ; premier passage 21,664 FPS contre 15,657 FPS au départ |
| Comparaison des domaines dynamiques dans EmitExit x64 | Conservée après confirmation intrinsèque : +17,94 % DirectReads, +18,19 % MixedRam ; 32 images concordantes |
| Comparaison des domaines dynamiques x86 et ARM64 | Retirée après le premier essai ; non réappliquée |
| Précalcul x64 des indices des lectures à adresse constante | Retiré ; 32,627 contre 31,958 FPS au contrôle immédiat |

Les codes d’essais retirés restent dans ce document pour conserver leur trace jusqu’au commit. Les résultats successifs sont consignés dans `docs/chips/CPU/MOS/Mos6502/Mos6502.Profilage.md`. Aucun commit n’est effectué pendant cette campagne.

## Pourquoi le code déjà disponible provoque-t-il des sorties CodeMissing ?

> **STATUT : LOT MIXTE HISTORIQUE — X64 CONSERVE APRES REEVALUATION ; X86/ARM64 NON APPLIQUES.** Le premier lot combine est retire. Seul x64 a ensuite ete reintroduit et valide ; x86 et ARM64 ne sont pas appliques.

Le profilage CPU seul reproduit 14 385 113 sorties CodeMissing sans installation pendant la fenêtre DirectReads. EmitExit traite un champ dynamique non constant comme un changement de domaine. Le remplacement publie la destination complète, compare les champs dynamiques au domaine courant et conserve le dispatch natif lorsqu'ils correspondent. Les vraies différences de domaine rendent toujours la main au runtime.

### X64

> **STATUT DE CETTE ARCHITECTURE : CONSERVEE APRES REINTRODUCTION ET VALIDATION.** Le chaînage x64 a ete reintroduit et conserve apres sa validation intrinseque.

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`.

Remplacer intégralement la méthode `EmitExit` par :


> **EXTRAIT PRESENT DANS LES SOURCES CONSERVEES.** Cette correspondance ne valide pas les autres blocs historiques du lot.

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            ulong targetPc = target.Pc;
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out targetPc, out _);
            if (constantPc) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        dynamicFields |= 1u << (int)field;
                        return false;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                bool wide = field != LocationField.Continuation;
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(IntelRegisters.Data, expected, wide);
                _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, wide);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
            }

        }
```

### X86

> **STATUT DE CETTE ARCHITECTURE : NON APPLIQUEE — NE PAS APPLIQUER.** Cette variante a ete retiree apres le premier lot et non reappliquee.

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`.

Remplacer intégralement la méthode `EmitExit` par :


> **NON APPLIQUE — NE PAS APPLIQUER A LA VERSION CONSERVEE.** Cette variante a ete retiree apres le premier lot et non reappliquee.

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            ulong targetPc = target.Pc;
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out targetPc, out _);
            if (constantPc) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        dynamicFields |= 1u << (int)field;
                        return false;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                int offset = checked(ContextOffsets.Location + LocationOffset(field));
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context, offset, sizeof(uint), false, false);
                _assembler.MoveImmediate(IntelRegisters.Data, unchecked((uint)expected), false);
                _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
                if (field == LocationField.Continuation) return;
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    checked(offset + sizeof(uint)), sizeof(uint), false, false);
                _assembler.MoveImmediate(IntelRegisters.Data, expected >> 32, false);
                _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
            }

        }
```

### ARM64

> **STATUT DE CETTE ARCHITECTURE : NON APPLIQUEE — NE PAS APPLIQUER.** Cette variante a ete retiree apres le premier lot et non reappliquee.

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`.

Remplacer intégralement la méthode `EmitExit` par :


> **NON APPLIQUE — NE PAS APPLIQUER A LA VERSION CONSERVEE.** Cette variante a ete retiree apres le premier lot et non reappliquee.

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            ulong targetPc = map.Location.Pc;
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out targetPc, out _);
            if (constantPc) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                {
                    StoreDynamic(field, dynamic);
                    dynamicFields |= 1u << (int)field;
                    return false;
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                bool wide = field != LocationField.Continuation;
                _assembler.Load(ArmEncoding.Scratch, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(ArmEncoding.SecondScratch, expected, wide);
                _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, wide);
                _assembler.Jump(different, ArmEncoding.NotEqualCondition);
            }

        }
```



### Code remplacé dans src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs


> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = target.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, target.Pc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _))
                StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        return true;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }
        }
```


### Code remplacé dans src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs


> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = target.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, target.Pc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _))
                StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        return true;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }
        }
```


### Code remplacé dans src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs


> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = map.Location.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _)) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                { StoreDynamic(field, dynamic); return true; }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }
        }
```


## Décision du lot combiné

> **STATUT : NOTE DE SUIVI, PAS UNE CORRECTION A APPLIQUER.** Decision historique du premier lot ; elle ne retire pas le chaînage x64 valide plus bas.

Remplacement EmitExit tenté puis retiré des trois backends : le lot combiné est passé de 15,657 à 7,357 FPS. Sa contribution est isolée en mesurant le remplacement FinishRegion seul. Les codes avant/après de la tentative restent conservés dans ce document ; le correctif Common n'est pas présenté comme conservé.


## Lot capacité — ordre FIFO global des bindings

> **STATUT : MECANISME CONSERVE ; VERSIONS HISTORIQUES SIGNALEES SOUS CHAQUE BLOC.** Le FIFO global est conserve ; les anciennes versions de fichiers ou de compteurs restent historiques.

Remplacer la victime choisie selon la première case d'un dictionnaire par la plus ancienne installation de tous les domaines du runtime. Chaque binding possède un nœud de liste supprimé avec lui, sans file d'entrées périmées. La séquence globale est attribuée à froid. Le retrait reste hors session native et utilise Remove, donc conserve le retrait différé des images et les contrats de durée de vie. Aucun changement dans les instructions des puces.

Des compteurs conditionnés par RML_DYNAREC_DIAGNOSTICS relèvent Install, Compile, octets émis, échecs Capacity et retraits de capacité. Le banc existant les lit avant et après la fenêtre ; aucun compteur n'est interrogé dans sa boucle de mesure.

### src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs

Ancien fichier :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct TranslationDomainKey(ulong Mode, ulong Variant,
        ulong MemoryView, uint Continuation)
    {
        internal static TranslationDomainKey From(TranslationLocation location)
            => new(location.Mode, location.Variant, location.MemoryView, location.Continuation);
    }

    internal sealed class BindingDomain : ICodeInvalidationTarget, IDisposable
    {
        private readonly record struct SourcePage(ulong Space, ulong Address);
        private sealed class Binding(SharedCodeCache.CodeLease code,
            CodeDependency[] dependencies, SourcePage[] pages)
        {
            internal readonly SharedCodeCache.CodeLease Code = code;
            internal readonly CodeDependency[] Dependencies = dependencies;
            internal readonly SourcePage[] Pages = pages;
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly GuestMemoryLayout _memory;
        private readonly Func<CodeDependency, bool> _validate;
        private readonly NativeAddressTable _table;
        private readonly Dictionary<ulong, Binding> _bindings = [];
        private readonly Dictionary<SourcePage, HashSet<ulong>> _sources = [];
        private IDisposable? _subscription;
        private bool _disposed;
        internal TranslationDomainKey Key { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address { get { EnsureOwner(); return _table.Address; } }
        internal int SpillBytes { get; private set; }

        internal BindingDomain(ExecutionStorage execution, GuestMemory memory,
            Func<CodeDependency, bool> validate, DispatchGeometry geometry,
            TranslationDomainKey key, HostLayoutKey layout, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(validate);
            _memory = memory.Layout; _validate = validate; Key = key; Layout = layout;
            _table = new NativeAddressTable(execution, geometry, missingEntry);
            try { _subscription = memory.Subscribe(this); }
            catch { _table.Dispose(); throw; }
        }

        internal bool TryGet(ulong pc, out nint entry)
        {
            EnsureOwner();
            if (_bindings.TryGetValue(pc, out Binding? binding))
            {
                entry = binding.Code.Code.Address;
                return true;
            }
            entry = 0;
            return false;
        }

        // Ownership of code transfers only after installation succeeds.
        internal void Install(TranslationLocation location, SharedCodeCache.CodeLease code,
            ReadOnlySpan<CodeDependency> dependencies)
        {
            EnsureOwner();
            if (TranslationDomainKey.From(location) != Key || code.Code.Layout != Layout)
                throw Errors.Create(ErrorCode.Code);
            var pages = new HashSet<SourcePage>();
            foreach (CodeDependency dependency in dependencies)
            {
                dependency.Validate();
                if (!_validate(dependency)) throw Errors.Create(ErrorCode.Code);
                MemorySpaceSpec space = _memory.Space(_memory.SpaceIndex(dependency.Space));
                ulong first = dependency.Address & ~space.PageMask;
                ulong last = checked(dependency.Address + dependency.Length - 1) & ~space.PageMask;
                for (ulong page = first; ; page = checked(page + (ulong)space.PageBytes))
                {
                    pages.Add(new(dependency.Space, page));
                    if (page == last) break;
                }
            }
            var keys = new SourcePage[pages.Count];
            pages.CopyTo(keys);
            var binding = new Binding(code, dependencies.ToArray(), keys);
            _ = _table.SlotAddress(location.Pc);
            _bindings.EnsureCapacity(checked(_bindings.Count + 1));
            _sources.EnsureCapacity(checked(_sources.Count + keys.Length));
            Remove(location.Pc);
            try
            {
                foreach (SourcePage page in keys)
                {
                    if (!_sources.TryGetValue(page, out HashSet<ulong>? set))
                    {
                        set = [];
                        _sources.Add(page, set);
                    }
                    set.Add(location.Pc);
                }
                _bindings.Add(location.Pc, binding);
                _table.Publish(location.Pc, code.Code.Address);
                SpillBytes = Math.Max(SpillBytes, code.Code.SpillBytes);
            }
            catch
            {
                _bindings.Remove(location.Pc);
                RemoveIndex(location.Pc, keys);
                _table.Revoke(location.Pc);
                throw;
            }
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            if (bytes == 0) return;
            if (address > ulong.MaxValue - (bytes - 1)) throw Errors.Create(ErrorCode.Code);
            MemorySpaceSpec spec = _memory.Space(_memory.SpaceIndex(space));
            ulong first = address & ~spec.PageMask;
            ulong last = (address + bytes - 1) & ~spec.PageMask;
            Exception? firstError = null;
            for (ulong page = first; ; page = checked(page + (ulong)spec.PageBytes))
            {
                var key = new SourcePage(space, page);
                while (_sources.TryGetValue(key, out HashSet<ulong>? set) && set.Count != 0)
                {
                    ulong pc = 0;
                    bool found = false, stale = false;
                    using (HashSet<ulong>.Enumerator iterator = set.GetEnumerator())
                    {
                        while (iterator.MoveNext())
                        {
                            pc = iterator.Current;
                            if (!_bindings.TryGetValue(pc, out Binding? binding))
                            { found = stale = true; break; }
                            foreach (CodeDependency dependency in binding.Dependencies)
                                if (dependency.Space == space && dependency.Address <= address + bytes - 1 &&
                                    address <= dependency.Address + dependency.Length - 1)
                                { found = true; break; }
                            if (found) break;
                        }
                    }
                    if (!found) break;
                    if (stale) { set.Remove(pc); continue; }
                    try { Remove(pc); }
                    catch (Exception error) { firstError ??= error; }
                }
                if (page == last) break;
            }
            if (firstError is not null) throw Errors.Wrap(firstError);
        }

        internal bool TryRetireForCapacity()
        {
            EnsureOwner();
            ulong pc;
            using (Dictionary<ulong, Binding>.KeyCollection.Enumerator iterator = _bindings.Keys.GetEnumerator())
            {
                if (!iterator.MoveNext()) return false;
                pc = iterator.Current;
            }
            Remove(pc);
            return true;
        }

        private void Remove(ulong pc)
        {
            if (!_bindings.Remove(pc, out Binding? binding)) return;
            try { _table.Revoke(pc); }
            finally
            {
                RemoveIndex(pc, binding.Pages);
                binding.Code.Dispose();
            }
        }
        private void RemoveIndex(ulong pc, ReadOnlySpan<SourcePage> pages)
        {
            foreach (SourcePage page in pages)
                if (_sources.TryGetValue(page, out HashSet<ulong>? set))
                {
                    set.Remove(pc);
                    if (set.Count == 0) _sources.Remove(page);
                }
        }
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            Exception? first = null;
            try { _subscription?.Dispose(); } catch (Exception error) { first = error; }
            _subscription = null;
            while (_bindings.Count != 0)
            {
                ulong pc;
                using (Dictionary<ulong, Binding>.KeyCollection.Enumerator iterator = _bindings.Keys.GetEnumerator())
                {
                    if (!iterator.MoveNext()) break;
                    pc = iterator.Current;
                }
                try { Remove(pc); } catch (Exception error) { first ??= error; }
            }
            try { _table.Dispose(); } catch (Exception error) { first ??= error; }
            _sources.Clear(); _disposed = true;
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}

```
Nouveau fichier complet :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct TranslationDomainKey(ulong Mode, ulong Variant,
        ulong MemoryView, uint Continuation)
    {
        internal static TranslationDomainKey From(TranslationLocation location)
            => new(location.Mode, location.Variant, location.MemoryView, location.Continuation);
    }

    internal sealed class BindingDomain : ICodeInvalidationTarget, IDisposable
    {
        private readonly record struct SourcePage(ulong Space, ulong Address);
        private sealed class Binding(SharedCodeCache.CodeLease code,
            CodeDependency[] dependencies, SourcePage[] pages, ulong pc, long sequence)
        {
            internal readonly SharedCodeCache.CodeLease Code = code;
            internal readonly CodeDependency[] Dependencies = dependencies;
            internal readonly SourcePage[] Pages = pages;
            internal readonly long Sequence = sequence;
            internal readonly LinkedListNode<ulong> Retirement = new(pc);
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly GuestMemoryLayout _memory;
        private readonly Func<CodeDependency, bool> _validate;
        private readonly NativeAddressTable _table;
        private readonly Dictionary<ulong, Binding> _bindings = [];
        private readonly LinkedList<ulong> _retirementOrder = new();
        private static long _nextInstallSequence;
        internal long OldestSequence
        {
            get
            {
                EnsureOwner();
                return _retirementOrder.First is { } first
                    ? _bindings[first.Value].Sequence : long.MaxValue;
            }
        }
        private readonly Dictionary<SourcePage, HashSet<ulong>> _sources = [];
        private IDisposable? _subscription;
        private bool _disposed;
        internal TranslationDomainKey Key { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address { get { EnsureOwner(); return _table.Address; } }
        internal int SpillBytes { get; private set; }

        internal BindingDomain(ExecutionStorage execution, GuestMemory memory,
            Func<CodeDependency, bool> validate, DispatchGeometry geometry,
            TranslationDomainKey key, HostLayoutKey layout, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(validate);
            _memory = memory.Layout; _validate = validate; Key = key; Layout = layout;
            _table = new NativeAddressTable(execution, geometry, missingEntry);
            try { _subscription = memory.Subscribe(this); }
            catch { _table.Dispose(); throw; }
        }

        internal bool TryGet(ulong pc, out nint entry)
        {
            EnsureOwner();
            if (_bindings.TryGetValue(pc, out Binding? binding))
            {
                entry = binding.Code.Code.Address;
                return true;
            }
            entry = 0;
            return false;
        }

        // Ownership of code transfers only after installation succeeds.
        internal void Install(TranslationLocation location, SharedCodeCache.CodeLease code,
            ReadOnlySpan<CodeDependency> dependencies)
        {
            EnsureOwner();
            if (TranslationDomainKey.From(location) != Key || code.Code.Layout != Layout)
                throw Errors.Create(ErrorCode.Code);
            var pages = new HashSet<SourcePage>();
            foreach (CodeDependency dependency in dependencies)
            {
                dependency.Validate();
                if (!_validate(dependency)) throw Errors.Create(ErrorCode.Code);
                MemorySpaceSpec space = _memory.Space(_memory.SpaceIndex(dependency.Space));
                ulong first = dependency.Address & ~space.PageMask;
                ulong last = checked(dependency.Address + dependency.Length - 1) & ~space.PageMask;
                for (ulong page = first; ; page = checked(page + (ulong)space.PageBytes))
                {
                    pages.Add(new(dependency.Space, page));
                    if (page == last) break;
                }
            }
            var keys = new SourcePage[pages.Count];
            pages.CopyTo(keys);
            var binding = new Binding(code, dependencies.ToArray(), keys, location.Pc,
                System.Threading.Interlocked.Increment(ref _nextInstallSequence));
            _ = _table.SlotAddress(location.Pc);
            _bindings.EnsureCapacity(checked(_bindings.Count + 1));
            _sources.EnsureCapacity(checked(_sources.Count + keys.Length));
            Remove(location.Pc);
            try
            {
                foreach (SourcePage page in keys)
                {
                    if (!_sources.TryGetValue(page, out HashSet<ulong>? set))
                    {
                        set = [];
                        _sources.Add(page, set);
                    }
                    set.Add(location.Pc);
                }
                _bindings.Add(location.Pc, binding);
                _retirementOrder.AddLast(binding.Retirement);
                _table.Publish(location.Pc, code.Code.Address);
                SpillBytes = Math.Max(SpillBytes, code.Code.SpillBytes);
            }
            catch
            {
                _bindings.Remove(location.Pc);
                if (binding.Retirement.List is not null) _retirementOrder.Remove(binding.Retirement);
                RemoveIndex(location.Pc, keys);
                _table.Revoke(location.Pc);
                throw;
            }
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            if (bytes == 0) return;
            if (address > ulong.MaxValue - (bytes - 1)) throw Errors.Create(ErrorCode.Code);
            MemorySpaceSpec spec = _memory.Space(_memory.SpaceIndex(space));
            ulong first = address & ~spec.PageMask;
            ulong last = (address + bytes - 1) & ~spec.PageMask;
            Exception? firstError = null;
            for (ulong page = first; ; page = checked(page + (ulong)spec.PageBytes))
            {
                var key = new SourcePage(space, page);
                while (_sources.TryGetValue(key, out HashSet<ulong>? set) && set.Count != 0)
                {
                    ulong pc = 0;
                    bool found = false, stale = false;
                    using (HashSet<ulong>.Enumerator iterator = set.GetEnumerator())
                    {
                        while (iterator.MoveNext())
                        {
                            pc = iterator.Current;
                            if (!_bindings.TryGetValue(pc, out Binding? binding))
                            { found = stale = true; break; }
                            foreach (CodeDependency dependency in binding.Dependencies)
                                if (dependency.Space == space && dependency.Address <= address + bytes - 1 &&
                                    address <= dependency.Address + dependency.Length - 1)
                                { found = true; break; }
                            if (found) break;
                        }
                    }
                    if (!found) break;
                    if (stale) { set.Remove(pc); continue; }
                    try { Remove(pc); }
                    catch (Exception error) { firstError ??= error; }
                }
                if (page == last) break;
            }
            if (firstError is not null) throw Errors.Wrap(firstError);
        }

        internal bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_retirementOrder.First is not { } first) return false;
            Remove(first.Value);
            return true;
        }

        private void Remove(ulong pc)
        {
            if (!_bindings.Remove(pc, out Binding? binding)) return;
            _retirementOrder.Remove(binding.Retirement);
            try { _table.Revoke(pc); }
            finally
            {
                RemoveIndex(pc, binding.Pages);
                binding.Code.Dispose();
            }
        }
        private void RemoveIndex(ulong pc, ReadOnlySpan<SourcePage> pages)
        {
            foreach (SourcePage page in pages)
                if (_sources.TryGetValue(page, out HashSet<ulong>? set))
                {
                    set.Remove(pc);
                    if (set.Count == 0) _sources.Remove(page);
                }
        }
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            Exception? first = null;
            try { _subscription?.Dispose(); } catch (Exception error) { first = error; }
            _subscription = null;
            while (_bindings.Count != 0)
            {
                ulong pc;
                using (Dictionary<ulong, Binding>.KeyCollection.Enumerator iterator = _bindings.Keys.GetEnumerator())
                {
                    if (!iterator.MoveNext()) break;
                    pc = iterator.Current;
                }
                try { Remove(pc); } catch (Exception error) { first ??= error; }
            }
            try { _table.Dispose(); } catch (Exception error) { first ??= error; }
            _sources.Clear(); _disposed = true;
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}

```


### src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs

Ancien fichier :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemory _memory;
        private readonly ServiceSet _services;
        private readonly IRegionFrontend _frontend;
        private readonly TranslationIdentity _identity;
        private readonly int _stateBytes;
        private readonly INativeBackend _backend;
        private readonly HostLayout _layout;
        private readonly DispatchGeometry _dispatch;
        private readonly Dictionary<TranslationDomainKey, BindingDomain> _domains = [];
        private readonly NativeImage _entryFrame;
        private CodeArena.ArenaOwner? _arena;
        private SharedCodeCache.CodeLease? _entry;
        private SharedCodeCache.CodeLease? _missing;
        private ServiceSet.ServiceLease? _serviceLease;
        private GuestMemory.ExecutionLease? _memoryLease;
        private readonly InvalidationInbox _invalidationInbox;
        private ExecutionGroup.Registration? _groupRegistration;
        private bool _running;
        private bool _disposed;

        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters, ExecutionGroup? group = null)
        {
            ArgumentNullException.ThrowIfNull(execution);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(backend);
            if (execution.IsExecuting || backend.Target != HostTarget.Current || frontend.StateBytes <= 0)
                throw Errors.Create(ErrorCode.Session);
            dispatch.Validate();
            _execution = execution; _memory = memory; _services = services;
            _frontend = frontend; _identity = frontend.Identity; _stateBytes = frontend.StateBytes;
            _backend = backend; _dispatch = dispatch;
            _invalidationInbox = new(this, execution);
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi));
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
                _memoryLease = memory.RegisterExecution(execution);
                CodeArena.ArenaOwner arena = _arena = CodeArena.Acquire(arenaBytes);
                _entry = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.Entry, _layout),
                    () => backend.Publish(arena, _entryFrame, 0, null));
                _missing = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.MissingCode, _layout),
                    () => backend.Publish(arena, backend.CreateMissing(_layout, _entryFrame), 0, null));
            }
            catch (Exception error)
            {
                try { Dispose(); }
                catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
                throw;
            }
        }

        // The CPU owns the borrowed state and service-owner handles.
        // Their storage remains pinned/alive for the entire call, including cold compilation.
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(state);
            if (_running || _execution.IsExecuting || stateBytes != _stateBytes ||
                budget > long.MaxValue || _frontend.Identity != _identity || _frontend.StateBytes != _stateBytes)
                throw Errors.Create(ErrorCode.Session);
            if (_layout.GuestFloatingEnvironment) floating.Validate(_layout.Target);
            OwnerCommandScope.RejectExecution();
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            bool stateReference = false, serviceReference = false;
            _running = true;
            try
            {
                state.DangerousAddRef(ref stateReference);
                if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                nint stateAddress = state.DangerousGetHandle();
                nint serviceAddress = 0;
                if (serviceOwner is not null)
                {
                    serviceOwner.DangerousAddRef(ref serviceReference);
                    if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                    serviceAddress = serviceOwner.DangerousGetHandle();
                }
                ulong executed = 0, committed = 0;
                ulong remaining = Math.Min(budget, cyclesUntilEvent);
                uint exitMap = 0;
                while (true)
                {
                    _invalidationInbox.Drain();
                    Pending pending = _execution.TakePending();
                    if (pending != Pending.None || remaining == 0)
                        return new(location, pending == Pending.None ? ExitReason.Budget : Reason(pending),
                            executed, committed, remaining, exitMap, pending, floating);

                    BindingDomain domain = Domain(location);
                    if (!domain.TryGet(location.Pc, out nint address))
                    {
                        Install(domain, location);
                        if (!domain.TryGet(location.Pc, out address)) throw Errors.Create(ErrorCode.Code);
                    }
                    _execution.EnsureSpillCapacity(checked((nuint)domain.SpillBytes));
                    NativeExecutionResult result = Invoke(domain, address, stateAddress,
                        serviceAddress, location, budget, executed, committed, remaining, floating);
                    location = result.Location; executed = result.Executed;
                    committed = result.Committed; remaining = result.Remaining;
                    floating = result.Floating; exitMap = result.ExitMap;
                    if (result.Reason == ExitReason.CodeMissing && result.Pending == Pending.None)
                        continue;
                    return result;
                }
            }
            finally
            {
                try
                {
                    if (serviceReference) serviceOwner!.DangerousRelease();
                }
                finally
                {
                    try { if (stateReference) state.DangerousRelease(); }
                    finally { _running = false; }
                }
            }
        }

        private NativeExecutionResult Invoke(BindingDomain domain, nint address,
            nint state, nint serviceOwner, TranslationLocation location, ulong limit,
            ulong executed, ulong committed, ulong remaining, FloatingEnvironment floating)
        {
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            NativeExecutionResult result = default;
            Exception? failure = null;
            bool entered = false, memoryEntered = false;
            try
            {
                _memoryLease!.Enter(); memoryEntered = true;
                arena.Enter(); entered = true;
                using ExecutionStorage.Session session = _execution.Enter(state, _memory.Address,
                    domain.Address, serviceOwner, location, limit);
                NativeContext* context = session.Pointer;
                context->Executed = executed; context->Committed = committed;
                context->Budget = remaining;
                context->GuestMxcsr = floating.Mxcsr;
                context->GuestFpcr = floating.Fpcr;
                context->GuestFpsr = floating.Fpsr;
                context->DispatchAddress = address;
                nint root = _entry!.Code.Address;
                ((delegate* unmanaged[Cdecl]<NativeContext*, void>)root)(context);
                Exception? fault = _execution.TakeFault();
                if (fault is not null) throw Errors.Wrap(fault);
                if (!Enum.IsDefined(context->Reason) || context->Reason is ExitReason.None or ExitReason.Fault ||
                    context->Executed < executed || context->Committed < committed ||
                    context->Committed > context->Executed)
                    throw Errors.Create(ErrorCode.State);
                Pending pending = _execution.TakePending();
                ExitReason reason = pending != Pending.None &&
                    context->Reason is ExitReason.Pending or ExitReason.CodeMissing or ExitReason.Budget
                    ? Reason(pending) : context->Reason;
                result = new(context->Location, reason, context->Executed, context->Committed,
                    context->Budget, context->ExitMap, pending,
                    new(context->GuestMxcsr, context->GuestFpcr, context->GuestFpsr));
            }
            catch (Exception error) { failure = error; }
            finally
            {
                if (entered)
                    try { arena.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                if (memoryEntered)
                    try { _memoryLease!.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                try { _memory.CollectRetired(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
            if (failure is not null) throw Errors.Wrap(failure);
            return result;
        }

        private BindingDomain Domain(TranslationLocation location)
        {
            TranslationDomainKey key = TranslationDomainKey.From(location);
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address);
            try { _domains.Add(key, domain); }
            catch { domain.Dispose(); throw; }
            return domain;
        }

        private void Install(BindingDomain domain, TranslationLocation location)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            IrRegion region = _frontend.Translate(location, _memory);
            if (region.Identity != _identity || region.StateBytes != _stateBytes || region.Location != location)
                throw Errors.Create(ErrorCode.Graph);
            CodeFingerprint key = Fingerprint(region, _layout, _memory.Layout, _services, _dispatch);
            SharedCodeCache.CodeLease? lease = SharedCodeCache.Acquire(key, () =>
            {
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, _dispatch, _entryFrame);
                return PublishWithCapacityRecovery(compiled);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    if (!TryRetireForCapacity()) throw;
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            foreach (BindingDomain domain in _domains.Values)
                if (domain.TryRetireForCapacity()) return true;
            return false;
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            Exception? first = null;
            foreach (BindingDomain domain in _domains.Values)
                try { domain.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            if (first is not null) throw Errors.Wrap(first);
        }

        internal void PostInvalidation(ulong space, ulong address, ulong bytes)
            => _invalidationInbox.Post(space, address, bytes);

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);

        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }

        private static ExitReason Reason(Pending pending)
            => (pending & Pending.Stop) != 0 ? ExitReason.Stop
                : (pending & Pending.Interrupt) != 0 ? ExitReason.Interrupt
                : (pending & Pending.Invalidated) != 0 ? ExitReason.Invalidated
                : (pending & Pending.Deadline) != 0 ? ExitReason.Budget : ExitReason.Pending;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            Exception? first = null;
            try
            {
                _invalidationInbox.Close();
                Release(_groupRegistration); _groupRegistration = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
                _domains.Clear();
            }
            finally
            {
                try { Release(_missing); _missing = null; }
                finally
                {
                    try { Release(_entry); _entry = null; }
                    finally
                    {
                        try { Release(_serviceLease); _serviceLease = null; }
                        finally
                        {
                            try { Release(_memoryLease); _memoryLease = null; }
                            finally { Release(_arena); _arena = null; _disposed = true; }
                        }
                    }
                }
            }
            if (first is not null) throw Errors.Wrap(first);
            void Release(IDisposable? resource)
            {
                try { resource?.Dispose(); }
                catch (Exception error) { first = first is null ? error : new AggregateException(first, error); }
            }
        }
    }
}

```
Nouveau fichier complet :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemory _memory;
        private readonly ServiceSet _services;
        private readonly IRegionFrontend _frontend;
        private readonly TranslationIdentity _identity;
        private readonly int _stateBytes;
        private readonly INativeBackend _backend;
        private readonly HostLayout _layout;
        private readonly DispatchGeometry _dispatch;
        private readonly Dictionary<TranslationDomainKey, BindingDomain> _domains = [];
        private readonly NativeImage _entryFrame;
        private CodeArena.ArenaOwner? _arena;
        private SharedCodeCache.CodeLease? _entry;
        private SharedCodeCache.CodeLease? _missing;
        private ServiceSet.ServiceLease? _serviceLease;
        private GuestMemory.ExecutionLease? _memoryLease;
        private readonly InvalidationInbox _invalidationInbox;
        private ExecutionGroup.Registration? _groupRegistration;
        #if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticInstallations, _diagnosticCompilations, _diagnosticNativeBytes;
        private long _diagnosticCapacityFailures, _diagnosticCapacityEvictions;
#endif
        private bool _running;
        private bool _disposed;

        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters, ExecutionGroup? group = null)
        {
            ArgumentNullException.ThrowIfNull(execution);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(backend);
            if (execution.IsExecuting || backend.Target != HostTarget.Current || frontend.StateBytes <= 0)
                throw Errors.Create(ErrorCode.Session);
            dispatch.Validate();
            _execution = execution; _memory = memory; _services = services;
            _frontend = frontend; _identity = frontend.Identity; _stateBytes = frontend.StateBytes;
            _backend = backend; _dispatch = dispatch;
            _invalidationInbox = new(this, execution);
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi));
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
                _memoryLease = memory.RegisterExecution(execution);
                CodeArena.ArenaOwner arena = _arena = CodeArena.Acquire(arenaBytes);
                _entry = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.Entry, _layout),
                    () => backend.Publish(arena, _entryFrame, 0, null));
                _missing = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.MissingCode, _layout),
                    () => backend.Publish(arena, backend.CreateMissing(_layout, _entryFrame), 0, null));
            }
            catch (Exception error)
            {
                try { Dispose(); }
                catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
                throw;
            }
        }

        // The CPU owns the borrowed state and service-owner handles.
        // Their storage remains pinned/alive for the entire call, including cold compilation.
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(state);
            if (_running || _execution.IsExecuting || stateBytes != _stateBytes ||
                budget > long.MaxValue || _frontend.Identity != _identity || _frontend.StateBytes != _stateBytes)
                throw Errors.Create(ErrorCode.Session);
            if (_layout.GuestFloatingEnvironment) floating.Validate(_layout.Target);
            OwnerCommandScope.RejectExecution();
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            bool stateReference = false, serviceReference = false;
            _running = true;
            try
            {
                state.DangerousAddRef(ref stateReference);
                if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                nint stateAddress = state.DangerousGetHandle();
                nint serviceAddress = 0;
                if (serviceOwner is not null)
                {
                    serviceOwner.DangerousAddRef(ref serviceReference);
                    if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                    serviceAddress = serviceOwner.DangerousGetHandle();
                }
                ulong executed = 0, committed = 0;
                ulong remaining = Math.Min(budget, cyclesUntilEvent);
                uint exitMap = 0;
                while (true)
                {
                    _invalidationInbox.Drain();
                    Pending pending = _execution.TakePending();
                    if (pending != Pending.None || remaining == 0)
                        return new(location, pending == Pending.None ? ExitReason.Budget : Reason(pending),
                            executed, committed, remaining, exitMap, pending, floating);

                    BindingDomain domain = Domain(location);
                    if (!domain.TryGet(location.Pc, out nint address))
                    {
                        Install(domain, location);
                        if (!domain.TryGet(location.Pc, out address)) throw Errors.Create(ErrorCode.Code);
                    }
                    _execution.EnsureSpillCapacity(checked((nuint)domain.SpillBytes));
                    NativeExecutionResult result = Invoke(domain, address, stateAddress,
                        serviceAddress, location, budget, executed, committed, remaining, floating);
                    location = result.Location; executed = result.Executed;
                    committed = result.Committed; remaining = result.Remaining;
                    floating = result.Floating; exitMap = result.ExitMap;
                    if (result.Reason == ExitReason.CodeMissing && result.Pending == Pending.None)
                        continue;
                    return result;
                }
            }
            finally
            {
                try
                {
                    if (serviceReference) serviceOwner!.DangerousRelease();
                }
                finally
                {
                    try { if (stateReference) state.DangerousRelease(); }
                    finally { _running = false; }
                }
            }
        }

        private NativeExecutionResult Invoke(BindingDomain domain, nint address,
            nint state, nint serviceOwner, TranslationLocation location, ulong limit,
            ulong executed, ulong committed, ulong remaining, FloatingEnvironment floating)
        {
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            NativeExecutionResult result = default;
            Exception? failure = null;
            bool entered = false, memoryEntered = false;
            try
            {
                _memoryLease!.Enter(); memoryEntered = true;
                arena.Enter(); entered = true;
                using ExecutionStorage.Session session = _execution.Enter(state, _memory.Address,
                    domain.Address, serviceOwner, location, limit);
                NativeContext* context = session.Pointer;
                context->Executed = executed; context->Committed = committed;
                context->Budget = remaining;
                context->GuestMxcsr = floating.Mxcsr;
                context->GuestFpcr = floating.Fpcr;
                context->GuestFpsr = floating.Fpsr;
                context->DispatchAddress = address;
                nint root = _entry!.Code.Address;
                ((delegate* unmanaged[Cdecl]<NativeContext*, void>)root)(context);
                Exception? fault = _execution.TakeFault();
                if (fault is not null) throw Errors.Wrap(fault);
                if (!Enum.IsDefined(context->Reason) || context->Reason is ExitReason.None or ExitReason.Fault ||
                    context->Executed < executed || context->Committed < committed ||
                    context->Committed > context->Executed)
                    throw Errors.Create(ErrorCode.State);
                Pending pending = _execution.TakePending();
                ExitReason reason = pending != Pending.None &&
                    context->Reason is ExitReason.Pending or ExitReason.CodeMissing or ExitReason.Budget
                    ? Reason(pending) : context->Reason;
                result = new(context->Location, reason, context->Executed, context->Committed,
                    context->Budget, context->ExitMap, pending,
                    new(context->GuestMxcsr, context->GuestFpcr, context->GuestFpsr));
            }
            catch (Exception error) { failure = error; }
            finally
            {
                if (entered)
                    try { arena.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                if (memoryEntered)
                    try { _memoryLease!.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                try { _memory.CollectRetired(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
            if (failure is not null) throw Errors.Wrap(failure);
            return result;
        }

        private BindingDomain Domain(TranslationLocation location)
        {
            TranslationDomainKey key = TranslationDomainKey.From(location);
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address);
            try { _domains.Add(key, domain); }
            catch { domain.Dispose(); throw; }
            return domain;
        }

        private void Install(BindingDomain domain, TranslationLocation location)
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstallations++;
#endif
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            IrRegion region = _frontend.Translate(location, _memory);
            if (region.Identity != _identity || region.StateBytes != _stateBytes || region.Location != location)
                throw Errors.Create(ErrorCode.Graph);
            CodeFingerprint key = Fingerprint(region, _layout, _memory.Layout, _services, _dispatch);
            SharedCodeCache.CodeLease? lease = SharedCodeCache.Acquire(key, () =>
            {
                #if RML_DYNAREC_DIAGNOSTICS
                _diagnosticCompilations++;
#endif
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, _dispatch, _entryFrame);
                #if RML_DYNAREC_DIAGNOSTICS
                _diagnosticNativeBytes += compiled.Image.Bytes;
#endif
                return PublishWithCapacityRecovery(compiled);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    #if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticCapacityFailures++;
#endif
                    if (!TryRetireForCapacity()) throw;
#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticCapacityEvictions++;
#endif
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            BindingDomain? oldest = null;
            long sequence = long.MaxValue;
            foreach (BindingDomain domain in _domains.Values)
            {
                long candidate = domain.OldestSequence;
                if (candidate < sequence) { sequence = candidate; oldest = domain; }
            }
            return oldest?.TryRetireForCapacity() ?? false;
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            Exception? first = null;
            foreach (BindingDomain domain in _domains.Values)
                try { domain.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            if (first is not null) throw Errors.Wrap(first);
        }

        internal void PostInvalidation(ulong space, ulong address, ulong bytes)
            => _invalidationInbox.Post(space, address, bytes);

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);

        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }

        private static ExitReason Reason(Pending pending)
            => (pending & Pending.Stop) != 0 ? ExitReason.Stop
                : (pending & Pending.Interrupt) != 0 ? ExitReason.Interrupt
                : (pending & Pending.Invalidated) != 0 ? ExitReason.Invalidated
                : (pending & Pending.Deadline) != 0 ? ExitReason.Budget : ExitReason.Pending;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            Exception? first = null;
            try
            {
                _invalidationInbox.Close();
                Release(_groupRegistration); _groupRegistration = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
                _domains.Clear();
            }
            finally
            {
                try { Release(_missing); _missing = null; }
                finally
                {
                    try { Release(_entry); _entry = null; }
                    finally
                    {
                        try { Release(_serviceLease); _serviceLease = null; }
                        finally
                        {
                            try { Release(_memoryLease); _memoryLease = null; }
                            finally { Release(_arena); _arena = null; _disposed = true; }
                        }
                    }
                }
            }
            if (first is not null) throw Errors.Wrap(first);
            void Release(IDisposable? resource)
            {
                try { resource?.Dispose(); }
                catch (Exception error) { first = first is null ? error : new AggregateException(first, error); }
            }
        }
    }
}

```


### artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs

Ancien fichier :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMicroFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Micro Model A";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private const string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1984)(Acornsoft)\Elite (1984)(Acornsoft).ssd";
    private const string StatePath = Root + "/States/Bbc.Micro.ModelA.Elite.json";
    private static void Frames(BbcMicroModelABoard machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroModelABoard machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroModelABoard machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static int Snapshot(string label)
    {
        var frames = new List<object>();
        byte[] state = File.ReadAllBytes(StatePath);
        foreach (var tapeMode in new[] { EmulationTapePlaybackMode.RealTime, EmulationTapePlaybackMode.Direct })
        {
            BbcMicroModelABoard? board = null;
            IEmulationDiskImage? disk = null;
            try
            {
                byte[] dfs = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(Path.Combine(Firmware, "Acorn DFS v0.9H [variant 2].rom")), FirmwareCategory.DiscFilingSystem);
                board = new BbcMicroModelABoard(File.ReadAllBytes(Path.Combine(Firmware, "os12.rom")), File.ReadAllBytes(Path.Combine(Firmware, "basic2.rom")),
                    memoryBytes: 32 * 1024, characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
                    diskInterface: true, optionRoms: new Dictionary<int, byte[]> { [14] = dfs }, expandedIo: false);
                disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
                board.AttachFloppy(0, disk);
                board.RestoreState(JsonSerializer.Deserialize(state, board.StateType!)!);
                board.ConfigureTape(new(Mode: tapeMode));
                board.Cpu.UseDynarec = true;
                for (int frame = 0; frame < 16; frame++)
                {
                    byte[] video = board.RunFrame();
                    short[] audio = board.DrainAudio();
                    frames.Add(new { TapeMode = tapeMode.ToString(), Frame = frame,
                        State = JsonSerializer.SerializeToElement(board.CaptureState(), board.StateType!),
                        VideoSha256 = Hash(video), AudioSha256 = Hash(System.Runtime.InteropServices.MemoryMarshal.AsBytes(audio.AsSpan())),
                        Boundary = board.Cpu.AtInstructionBoundary });
                }
            }
            finally { try { board?.Dispose(); } finally { disk?.Dispose(); } }
        }
        File.WriteAllText(Root + "/Results/Bbc.Micro.ModelA.Snapshot." + label + ".json", JsonSerializer.Serialize(frames));
        Console.WriteLine("Captured " + frames.Count + " native frames: " + label);
        return 0;
    }
    public static int Main(string[] args)
    {
        if (args[0] == "Snapshot") return Snapshot(args[1]);
        string config = args[0], mode = args[1], commit = args[2];
        string series = config.StartsWith("Prepare", StringComparison.Ordinal) ? "Reference" : args.ElementAtOrDefault(3) ?? "Reference";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/States");
        Directory.CreateDirectory(Root + "/Results");
        BbcMicroModelABoard? machine = null;
        IEmulationDiskImage? disk = null;
        string resultPath = $"{Root}/Results/Bbc.Micro.ModelA.{series}.{config}.{mode}.json";
        string? profileDirectory = Environment.GetEnvironmentVariable("RML_PROFILE_DIRECTORY");
        if (profileDirectory is not null)
        {
            Directory.CreateDirectory(profileDirectory);
            resultPath = Path.Combine(profileDirectory, "Bench.Result.json");
        }
        try
        {
            string mosPath = Path.Combine(Firmware, "os12.rom"), basicPath = Path.Combine(Firmware, "basic2.rom");
            byte[] mos = File.ReadAllBytes(mosPath), basic = File.ReadAllBytes(basicPath);
            byte[] dfs = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(Path.Combine(Firmware, "Acorn DFS v0.9H [variant 2].rom")), FirmwareCategory.DiscFilingSystem);
            byte[] characters = File.ReadAllBytes(Path.Combine(Firmware, "saa5050"));
            machine = new BbcMicroModelABoard(mos, basic, memoryBytes: 32 * 1024, characters: characters,
                diskInterface: true, optionRoms: new Dictionary<int, byte[]> { [14] = dfs }, expandedIo: false);
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            if (config == "PrepareKey")
            {
                machine.RestoreState(JsonSerializer.Deserialize(File.ReadAllBytes(StatePath.Replace(".json", ".Candidate.json")), machine.StateType!)!);
                var key = Enum.Parse<EmulationKey>(args[3]);
                machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
                Frames(machine, 60);
                machine.SetInput(EmulationInputSnapshot.Empty);
                Frames(machine, 100);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Scene." + key);
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite scene captured after " + key);
                return 0;
            }
            if (config == "PrepareFlight")
            {
                machine.RestoreState(JsonSerializer.Deserialize(File.ReadAllBytes(StatePath.Replace(".json", ".Candidate.json")), machine.StateType!)!);
                Type(machine, "N");
                Frames(machine, 150);
                Type(machine, " ");
                Frames(machine, 50);
                machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.AcornF0 } });
                Frames(machine, 5);
                machine.SetInput(EmulationInputSnapshot.Empty);
                Frames(machine, 100);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Flight");
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite flight candidate captured.");
                return 0;
            }
            if (config == "Prepare")
            {
                Frames(machine, BootFrames);
                Type(machine, "*DISC\r*EXEC !BOOT\r");
                Frames(machine, 1000);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Loaded");
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite initial scene captured; inspect before FPS measurements.");
                return 0;
            }
            string statePath = StatePath;
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);
            var tape = (Tape)typeof(BbcMicroModelABoard).GetField("_tape", Hidden)!.GetValue(machine)!;
            var actualTapeMode = tape.Settings.Mode;
            if (actualTapeMode != EmulationTapePlaybackMode.RealTime) throw new InvalidOperationException("Elite reference tape mode changed.");
            string initialVideo = Hash(machine.Video.Render());
            machine.Cpu.UseDynarec = mode == "Dynarec";
            if (machine.Cpu.UseDynarec != (mode == "Dynarec")) throw new InvalidOperationException("CPU engine selection failed.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            object? Frontend() => machine.Cpu.GetType().GetField("_portableFrontend", Hidden)!.GetValue(machine.Cpu);
            long NativeInstructions()
            {
                object? frontend = Frontend();
                if (frontend is null) return 0;
                FieldInfo counter = frontend.GetType().GetField("_diagnosticNativeInstructions", Hidden)
                    ?? throw new InvalidOperationException("Build the benchmark with Native.Counters.props to verify actual native instruction completion.");
                return (long)counter.GetValue(frontend)!;
            }
            int CachedInstructions()
            {
                object? frontend = Frontend();
                return frontend is null ? 0 : (int)frontend.GetType().GetField("_cachedCount", Hidden)!.GetValue(frontend)!;
            }
            bool diagnosticMode = args.Contains("--diagnostics", StringComparer.Ordinal);
            long[] DiagnosticCounters()
            {
                if (!diagnosticMode || Frontend() is not { } frontend) return [];
                long Read(string name) => (long)frontend.GetType().GetField(name, Hidden)!.GetValue(frontend)!;
                return [Read("_diagnosticNativeInstructions"), Read("_diagnosticCapturedBlocks"),
                    Read("_diagnosticCapturedInstructions"), Read("_diagnosticOpcodeMismatches")];
            }
            object? DiagnosticResult(long[] before, long[] after)
            {
                if (!diagnosticMode || before.Length == 0) return null;
                return new { NativeInstructionsCompleted = after[0] - before[0],
                    CapturedInstructionBlocks = after[1] - before[1], CapturedInstructions = after[2] - before[2],
                    OpcodeMismatches = after[3] - before[3], CommonTimingAvailable = false };
            }
            long[] diagnosticBefore = DiagnosticCounters();
            int cacheBefore = CachedInstructions();
            long beforeInstructions = NativeInstructions(), beforeFrames = machine.Video.Frame;
                        if (profileDirectory is not null)
            {
                File.WriteAllText(Path.Combine(profileDirectory, "Ready.txt"), Environment.ProcessId.ToString());
                var wait = Stopwatch.StartNew();
                while (!File.Exists(Path.Combine(profileDirectory, "Go.txt")))
                {
                    if (wait.Elapsed.TotalSeconds > 120 || File.Exists(Path.Combine(profileDirectory, "Abort.txt")))
                        throw new OperationCanceledException("Profiling start cancelled.");
                    Thread.Sleep(20);
                }
            }
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            if (profileDirectory is not null)
            {
                File.WriteAllText(Path.Combine(profileDirectory, "Measured.txt"), DateTime.UtcNow.ToString("O"));
                var wait = Stopwatch.StartNew();
                while (!File.Exists(Path.Combine(profileDirectory, "Stopped.txt")))
                {
                    if (wait.Elapsed.TotalSeconds > 120 || File.Exists(Path.Combine(profileDirectory, "Abort.txt")))
                        throw new OperationCanceledException("Profiling stop cancelled.");
                    Thread.Sleep(20);
                }
            }
            long frames = machine.Video.Frame - beforeFrames, nativeInstructions = NativeInstructions() - beforeInstructions;
            if (frames <= 0) throw new InvalidOperationException("No actual CRTC frame was emulated.");
            long[] diagnosticAfter = DiagnosticCounters();
            int cacheAfter = CachedInstructions();
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMicroModelA", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo,
                MosPath = mosPath, MosSha256 = Hash(mos), BasicPath = basicPath, BasicSha256 = Hash(basic),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)), MemoryBytes = 32 * 1024,
                Series = series, TapeMode = actualTapeMode.ToString(), NativeEntries = (long?)null, NativeInstructionsCompleted = nativeInstructions, NativeCounterKind = "Completed6502Instructions", NativeCounterBuild = true, ExecutionModel = "CallerThread", EngineRequested = machine.Cpu.UseDynarec,
                NativeActive = nativeInstructions > 0, CpuProgramCounter = machine.Cpu.PC,
                NativeCachedInstructionsBefore = cacheBefore, NativeCachedInstructionsAfter = cacheAfter,
                SharedKernelsBefore = (int?)null, SharedKernelsAfter = (int?)null, NativeRetirements = (long?)null,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)),
                RetainedIdentitiesAfter = (int?)null,
                Diagnostics = DiagnosticResult(diagnosticBefore, diagnosticAfter) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            if (mode == "Dynarec" && nativeInstructions == 0) throw new InvalidOperationException("Dynarec selected but no native instruction completed during measurement.");
            if (!args.Contains("--results-only", StringComparer.Ordinal))
            {
                if (profileDirectory is not null) { Console.WriteLine(JsonSerializer.Serialize(result)); return 0; }
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
                int start = document.IndexOf("### BbcMicroModelA\n", StringComparison.Ordinal);
                string tests = series switch
                {
                    "Reference" => "Référence",
                    "MAJ1" => "MAJ 1",
                    "MAJ2" => "MAJ 2",
                    "MultiThread" => "MultiThread",
                    "Reference.Check" => "Contrôle Référence",
                    "RunWhile.Check" => "Contrôle RunWhile",
                    _ => "Raccordement RunWhile"
                };
                int row = document.IndexOf("| " + tests + " |", start, StringComparison.Ordinal);
                int end = document.IndexOf('\n', row);
                string[] cells = document[row..end].Split('|');
                int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
                cells[2] = " " + commit + " ";
                cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
                document = document[..row] + string.Join('|', cells) + document[end..];
                File.WriteAllText(Document, document);
            }
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Config = config, Mode = mode, Error = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}

```
Nouveau fichier complet :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMicroFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Micro Model A";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private const string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1984)(Acornsoft)\Elite (1984)(Acornsoft).ssd";
    private const string StatePath = Root + "/States/Bbc.Micro.ModelA.Elite.json";
    private static void Frames(BbcMicroModelABoard machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroModelABoard machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroModelABoard machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static int Snapshot(string label)
    {
        var frames = new List<object>();
        byte[] state = File.ReadAllBytes(StatePath);
        foreach (var tapeMode in new[] { EmulationTapePlaybackMode.RealTime, EmulationTapePlaybackMode.Direct })
        {
            BbcMicroModelABoard? board = null;
            IEmulationDiskImage? disk = null;
            try
            {
                byte[] dfs = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(Path.Combine(Firmware, "Acorn DFS v0.9H [variant 2].rom")), FirmwareCategory.DiscFilingSystem);
                board = new BbcMicroModelABoard(File.ReadAllBytes(Path.Combine(Firmware, "os12.rom")), File.ReadAllBytes(Path.Combine(Firmware, "basic2.rom")),
                    memoryBytes: 32 * 1024, characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
                    diskInterface: true, optionRoms: new Dictionary<int, byte[]> { [14] = dfs }, expandedIo: false);
                disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
                board.AttachFloppy(0, disk);
                board.RestoreState(JsonSerializer.Deserialize(state, board.StateType!)!);
                board.ConfigureTape(new(Mode: tapeMode));
                board.Cpu.UseDynarec = true;
                for (int frame = 0; frame < 16; frame++)
                {
                    byte[] video = board.RunFrame();
                    short[] audio = board.DrainAudio();
                    frames.Add(new { TapeMode = tapeMode.ToString(), Frame = frame,
                        State = JsonSerializer.SerializeToElement(board.CaptureState(), board.StateType!),
                        VideoSha256 = Hash(video), AudioSha256 = Hash(System.Runtime.InteropServices.MemoryMarshal.AsBytes(audio.AsSpan())),
                        Boundary = board.Cpu.AtInstructionBoundary });
                }
            }
            finally { try { board?.Dispose(); } finally { disk?.Dispose(); } }
        }
        File.WriteAllText(Root + "/Results/Bbc.Micro.ModelA.Snapshot." + label + ".json", JsonSerializer.Serialize(frames));
        Console.WriteLine("Captured " + frames.Count + " native frames: " + label);
        return 0;
    }
    public static int Main(string[] args)
    {
        if (args[0] == "Snapshot") return Snapshot(args[1]);
        string config = args[0], mode = args[1], commit = args[2];
        string series = config.StartsWith("Prepare", StringComparison.Ordinal) ? "Reference" : args.ElementAtOrDefault(3) ?? "Reference";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/States");
        Directory.CreateDirectory(Root + "/Results");
        BbcMicroModelABoard? machine = null;
        IEmulationDiskImage? disk = null;
        string resultPath = $"{Root}/Results/Bbc.Micro.ModelA.{series}.{config}.{mode}.json";
        string? profileDirectory = Environment.GetEnvironmentVariable("RML_PROFILE_DIRECTORY");
        if (profileDirectory is not null)
        {
            Directory.CreateDirectory(profileDirectory);
            resultPath = Path.Combine(profileDirectory, "Bench.Result.json");
        }
        try
        {
            string mosPath = Path.Combine(Firmware, "os12.rom"), basicPath = Path.Combine(Firmware, "basic2.rom");
            byte[] mos = File.ReadAllBytes(mosPath), basic = File.ReadAllBytes(basicPath);
            byte[] dfs = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(Path.Combine(Firmware, "Acorn DFS v0.9H [variant 2].rom")), FirmwareCategory.DiscFilingSystem);
            byte[] characters = File.ReadAllBytes(Path.Combine(Firmware, "saa5050"));
            machine = new BbcMicroModelABoard(mos, basic, memoryBytes: 32 * 1024, characters: characters,
                diskInterface: true, optionRoms: new Dictionary<int, byte[]> { [14] = dfs }, expandedIo: false);
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            if (config == "PrepareKey")
            {
                machine.RestoreState(JsonSerializer.Deserialize(File.ReadAllBytes(StatePath.Replace(".json", ".Candidate.json")), machine.StateType!)!);
                var key = Enum.Parse<EmulationKey>(args[3]);
                machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
                Frames(machine, 60);
                machine.SetInput(EmulationInputSnapshot.Empty);
                Frames(machine, 100);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Scene." + key);
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite scene captured after " + key);
                return 0;
            }
            if (config == "PrepareFlight")
            {
                machine.RestoreState(JsonSerializer.Deserialize(File.ReadAllBytes(StatePath.Replace(".json", ".Candidate.json")), machine.StateType!)!);
                Type(machine, "N");
                Frames(machine, 150);
                Type(machine, " ");
                Frames(machine, 50);
                machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.AcornF0 } });
                Frames(machine, 5);
                machine.SetInput(EmulationInputSnapshot.Empty);
                Frames(machine, 100);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Flight");
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite flight candidate captured.");
                return 0;
            }
            if (config == "Prepare")
            {
                Frames(machine, BootFrames);
                Type(machine, "*DISC\r*EXEC !BOOT\r");
                Frames(machine, 1000);
                Capture(machine, "Bbc.Micro.ModelA.Elite.Loaded");
                File.WriteAllBytes(StatePath.Replace(".json", ".Candidate.json"), JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
                Console.WriteLine("Elite initial scene captured; inspect before FPS measurements.");
                return 0;
            }
            string statePath = StatePath;
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);
            var tape = (Tape)typeof(BbcMicroModelABoard).GetField("_tape", Hidden)!.GetValue(machine)!;
            var actualTapeMode = tape.Settings.Mode;
            if (actualTapeMode != EmulationTapePlaybackMode.RealTime) throw new InvalidOperationException("Elite reference tape mode changed.");
            string initialVideo = Hash(machine.Video.Render());
            machine.Cpu.UseDynarec = mode == "Dynarec";
            if (machine.Cpu.UseDynarec != (mode == "Dynarec")) throw new InvalidOperationException("CPU engine selection failed.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            object? Frontend() => machine.Cpu.GetType().GetField("_portableFrontend", Hidden)!.GetValue(machine.Cpu);
            long NativeInstructions()
            {
                object? frontend = Frontend();
                if (frontend is null) return 0;
                FieldInfo counter = frontend.GetType().GetField("_diagnosticNativeInstructions", Hidden)
                    ?? throw new InvalidOperationException("Build the benchmark with Native.Counters.props to verify actual native instruction completion.");
                return (long)counter.GetValue(frontend)!;
            }
            int CachedInstructions()
            {
                object? frontend = Frontend();
                return frontend is null ? 0 : (int)frontend.GetType().GetField("_cachedCount", Hidden)!.GetValue(frontend)!;
            }
            bool diagnosticMode = args.Contains("--diagnostics", StringComparer.Ordinal);
            long[] DiagnosticCounters()
            {
                if (!diagnosticMode || Frontend() is not { } frontend) return [];
                long Read(string name) => (long)frontend.GetType().GetField(name, Hidden)!.GetValue(frontend)!;
                return [Read("_diagnosticNativeInstructions"), Read("_diagnosticCapturedBlocks"),
                    Read("_diagnosticCapturedInstructions"), Read("_diagnosticOpcodeMismatches"),
                    Common("_diagnosticInstallations"), Common("_diagnosticCompilations"),
                    Common("_diagnosticNativeBytes"), Common("_diagnosticCapacityFailures"), Common("_diagnosticCapacityEvictions")];
                long Common(string name)
                {
                    object runtime = frontend.GetType().GetField("_runtime", Hidden)!.GetValue(frontend)!;
                    return (long)runtime.GetType().GetField(name, Hidden)!.GetValue(runtime)!;
                }
            }
            object? DiagnosticResult(long[] before, long[] after)
            {
                if (!diagnosticMode || before.Length == 0) return null;
                return new { NativeInstructionsCompleted = after[0] - before[0],
                    CapturedInstructionBlocks = after[1] - before[1], CapturedInstructions = after[2] - before[2],
                    OpcodeMismatches = after[3] - before[3], Installations = after[4] - before[4], Compilations = after[5] - before[5], NativeBytes = after[6] - before[6], CapacityFailures = after[7] - before[7], CapacityEvictions = after[8] - before[8], CommonTimingAvailable = false };
            }
            long[] diagnosticBefore = DiagnosticCounters();
            int cacheBefore = CachedInstructions();
            long beforeInstructions = NativeInstructions(), beforeFrames = machine.Video.Frame;
                        if (profileDirectory is not null)
            {
                File.WriteAllText(Path.Combine(profileDirectory, "Ready.txt"), Environment.ProcessId.ToString());
                var wait = Stopwatch.StartNew();
                while (!File.Exists(Path.Combine(profileDirectory, "Go.txt")))
                {
                    if (wait.Elapsed.TotalSeconds > 120 || File.Exists(Path.Combine(profileDirectory, "Abort.txt")))
                        throw new OperationCanceledException("Profiling start cancelled.");
                    Thread.Sleep(20);
                }
            }
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            if (profileDirectory is not null)
            {
                File.WriteAllText(Path.Combine(profileDirectory, "Measured.txt"), DateTime.UtcNow.ToString("O"));
                var wait = Stopwatch.StartNew();
                while (!File.Exists(Path.Combine(profileDirectory, "Stopped.txt")))
                {
                    if (wait.Elapsed.TotalSeconds > 120 || File.Exists(Path.Combine(profileDirectory, "Abort.txt")))
                        throw new OperationCanceledException("Profiling stop cancelled.");
                    Thread.Sleep(20);
                }
            }
            long frames = machine.Video.Frame - beforeFrames, nativeInstructions = NativeInstructions() - beforeInstructions;
            if (frames <= 0) throw new InvalidOperationException("No actual CRTC frame was emulated.");
            long[] diagnosticAfter = DiagnosticCounters();
            int cacheAfter = CachedInstructions();
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMicroModelA", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo,
                MosPath = mosPath, MosSha256 = Hash(mos), BasicPath = basicPath, BasicSha256 = Hash(basic),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)), MemoryBytes = 32 * 1024,
                Series = series, TapeMode = actualTapeMode.ToString(), NativeEntries = (long?)null, NativeInstructionsCompleted = nativeInstructions, NativeCounterKind = "Completed6502Instructions", NativeCounterBuild = true, ExecutionModel = "CallerThread", EngineRequested = machine.Cpu.UseDynarec,
                NativeActive = nativeInstructions > 0, CpuProgramCounter = machine.Cpu.PC,
                NativeCachedInstructionsBefore = cacheBefore, NativeCachedInstructionsAfter = cacheAfter,
                SharedKernelsBefore = (int?)null, SharedKernelsAfter = (int?)null, NativeRetirements = (long?)null,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)),
                RetainedIdentitiesAfter = (int?)null,
                Diagnostics = DiagnosticResult(diagnosticBefore, diagnosticAfter) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            if (mode == "Dynarec" && nativeInstructions == 0) throw new InvalidOperationException("Dynarec selected but no native instruction completed during measurement.");
            if (!args.Contains("--results-only", StringComparer.Ordinal))
            {
                if (profileDirectory is not null) { Console.WriteLine(JsonSerializer.Serialize(result)); return 0; }
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
                int start = document.IndexOf("### BbcMicroModelA\n", StringComparison.Ordinal);
                string tests = series switch
                {
                    "Reference" => "Référence",
                    "MAJ1" => "MAJ 1",
                    "MAJ2" => "MAJ 2",
                    "MultiThread" => "MultiThread",
                    "Reference.Check" => "Contrôle Référence",
                    "RunWhile.Check" => "Contrôle RunWhile",
                    _ => "Raccordement RunWhile"
                };
                int row = document.IndexOf("| " + tests + " |", start, StringComparison.Ordinal);
                int end = document.IndexOf('\n', row);
                string[] cells = document[row..end].Split('|');
                int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
                cells[2] = " " + commit + " ";
                cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
                document = document[..row] + string.Join('|', cells) + document[end..];
                File.WriteAllText(Document, document);
            }
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Config = config, Mode = mode, Error = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}

```


### Résultat du FIFO global

Conservé : 21,664 FPS contre 15,657 (+38,36 %). 1 167 évictions de capacité et 2 699 compilations persistent. Le nouveau code FIFO est celui conservé ; le remplacement EmitExit tenté précédemment reste retiré.


## Adresses constantes x64 — calcul des indices à la compilation

> **STATUT : NON CONSERVE — NE PAS APPLIQUER.** Essai retire : gain trop faible et non concluant sous charge variable.

Les adresses constantes conservent la résolution de la racine courante, les permissions, le backing, sa longueur et la surveillance des écritures. Seuls les calculs déjà connus des indices, du débordement d’adresse et de l’alignement sont retirés du code exécuté. Les adresses dynamiques conservent leur chemin existant.

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

Avant :

> **CODE AVANT — reference historique ; pas un remplacement a appliquer.**

```csharp
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            Address(guest);
            if (space.AddressBits < Limits.AddressBits)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (access.Alignment != 1)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root),
                sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                Address(guest);
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (shift != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, checked((byte)shift), true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(ulong), false, true);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count,
                MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator,
                (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                MemoryOffsets.Backing, sizeof(ulong), false, true);
            Address(guest);
            if (space.PageMask == 0) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
            else _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(ulong), false, true);
            _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, true);
        }

```
Après :

> **NON CONSERVE — NE PAS REAPPLIQUER CE LOT.** Essai retire : gain trop faible et non concluant sous charge variable.

```csharp
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            bool constant = _values.IsConstant(guest, out ulong address, out _);
            if (constant)
            {
                if ((space.AddressBits < Limits.AddressBits && address >> space.AddressBits != 0)
                    || (address & (uint)(access.Alignment - 1)) != 0)
                {
                    _assembler.Jump(slow);
                    return;
                }
            }
            else
            {
                Address(guest);
            if (space.AddressBits < Limits.AddressBits)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (access.Alignment != 1)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            }
            _assembler.Load(IntelRegisters.Count, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root),
                sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (constant)
                {
                    int part = (int)((address >> shift) & Limits.DispatchMask);
                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                        checked(part * sizeof(ulong)), sizeof(ulong), false, true);
                    continue;
                }
                Address(guest);
                if (shift != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, checked((byte)shift), true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(ulong), false, true);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count,
                MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator,
                (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                MemoryOffsets.Backing, sizeof(ulong), false, true);
            if (constant)
                _assembler.MoveImmediate(IntelRegisters.Accumulator,
                    checked((address & space.PageMask) + (uint)access.Bytes), false);
            else
            {
                Address(guest);
                if (space.PageMask == 0) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                else _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
                _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            }
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(ulong), false, true);
            _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, true);
        }

```


Résultat : 32,627 FPS contre 31,958 FPS au contrôle immédiat (+2,10 %). Essai retiré : bénéfice trop faible au regard du problème principal et de la variation de charge constatée. Le code avant/après reste conservé ici.


## Nouvel essai du chaînage — x64 seul avec FIFO et 32 Mio

> **STATUT : VERSION HISTORIQUE REMPLACEE — NON CONSERVEE TELLE QUELLE.** Ce resultat machine ne retenait pas le lot. La decision finale est la confirmation intrinseque x64, conservee plus bas.
Le premier essai cumulait les trois backends et précédait la récupération FIFO et l’augmentation du budget propre au 6502. Il ne valide pas cette combinaison. Cet essai applique seulement EmitExit x64 (code complet au début du document), sans changement des backends x86/ARM64 ni du frontend. Contrôle immédiat conservé : 31,958 FPS.


Chaînage x64 avec FIFO : 32,487 FPS contre 31,958 FPS (+1,66 %), 1 720 compilations et aucune éviction. Retiré faute de gain substantiel démontré sur la machine. Le défaut de sortie dynamique reste décrit, mais cet essai ne suffit pas à en faire le coût dominant.


## Vérification intrinsèque du chaînage x64

> **STATUT : MECANISME CONSERVE ; VERSIONS HISTORIQUES SIGNALEES SOUS CHAQUE BLOC.** La comparaison des domaines dynamiques x64 est conservee.
Le faible écart sur Elite ne sépare pas le moteur du travail des périphériques. Le même remplacement EmitExit documenté au début est mesuré isolément sur DirectReads et MixedRam, avec le bus plat déjà documenté. Aucun résultat de ces charges ne sera converti en gain de FPS machine.


### Confirmation intrinsèque du chaînage — remplacement conservé

| Charge | Avant (cycles/s) | Après (cycles/s) | Évolution |
| --- | ---: | ---: | ---: |
| DirectReads | 4472381 | 5274774 | +17.94 % |
| MixedRam | 3999671 | 4727357 | +18.19 % |

Chauffe 10 s, mesure 30 s, mêmes programmes et bus plat. Aucune installation ni compilation pendant ces quatre mesures. Les gains sont intrinsèques à ces charges, sans attribution d’un gain équivalent aux FPS d’Elite. La comparaison de 32 images Elite avec le comparateur interpréteur reste sans différence. Le remplacement x64 est conservé.


## Retrait des compteurs temporaires du runtime

> **STATUT : INSTRUMENTS TEMPORAIRES RETIRES.** Les sondes temporaires sont retirees ; FIFO et code fonctionnel demeurent conserves.

Les compteurs de compilation/capacité ont servi au diagnostic. Les six blocs conditionnels suivants sont retirés ; le FIFO et les méthodes fonctionnelles restent conservés. Le compteur préexistant des instructions invitées dans le CPU reste disponible.

Code retiré :

> **INSTRUMENTATION / VERSION TEMPORAIRE NON CONSERVEE — NE PAS REINSTALLER.** Le code fonctionnel sans ces sondes reste dans les sources.

```csharp
        #if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticInstallations, _diagnosticCompilations, _diagnosticNativeBytes;
        private long _diagnosticCapacityFailures, _diagnosticCapacityEvictions;
#endif

#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstallations++;
#endif

                #if RML_DYNAREC_DIAGNOSTICS
                _diagnosticCompilations++;
#endif

                #if RML_DYNAREC_DIAGNOSTICS
                _diagnosticNativeBytes += compiled.Image.Bytes;
#endif

                    #if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticCapacityFailures++;
#endif

#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticCapacityEvictions++;
#endif

```
Fichier complet après retrait des compteurs :

> **EXTRAIT PRESENT DANS LES SOURCES CONSERVEES.** Cette correspondance ne valide pas les autres blocs historiques du lot.

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemory _memory;
        private readonly ServiceSet _services;
        private readonly IRegionFrontend _frontend;
        private readonly TranslationIdentity _identity;
        private readonly int _stateBytes;
        private readonly INativeBackend _backend;
        private readonly HostLayout _layout;
        private readonly DispatchGeometry _dispatch;
        private readonly Dictionary<TranslationDomainKey, BindingDomain> _domains = [];
        private readonly NativeImage _entryFrame;
        private CodeArena.ArenaOwner? _arena;
        private SharedCodeCache.CodeLease? _entry;
        private SharedCodeCache.CodeLease? _missing;
        private ServiceSet.ServiceLease? _serviceLease;
        private GuestMemory.ExecutionLease? _memoryLease;
        private readonly InvalidationInbox _invalidationInbox;
        private ExecutionGroup.Registration? _groupRegistration;
        private bool _running;
        private bool _disposed;

        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters, ExecutionGroup? group = null)
        {
            ArgumentNullException.ThrowIfNull(execution);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(backend);
            if (execution.IsExecuting || backend.Target != HostTarget.Current || frontend.StateBytes <= 0)
                throw Errors.Create(ErrorCode.Session);
            dispatch.Validate();
            _execution = execution; _memory = memory; _services = services;
            _frontend = frontend; _identity = frontend.Identity; _stateBytes = frontend.StateBytes;
            _backend = backend; _dispatch = dispatch;
            _invalidationInbox = new(this, execution);
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi));
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
                _memoryLease = memory.RegisterExecution(execution);
                CodeArena.ArenaOwner arena = _arena = CodeArena.Acquire(arenaBytes);
                _entry = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.Entry, _layout),
                    () => backend.Publish(arena, _entryFrame, 0, null));
                _missing = SharedCodeCache.Acquire(Fingerprint(CacheImageKind.MissingCode, _layout),
                    () => backend.Publish(arena, backend.CreateMissing(_layout, _entryFrame), 0, null));
            }
            catch (Exception error)
            {
                try { Dispose(); }
                catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
                throw;
            }
        }

        // The CPU owns the borrowed state and service-owner handles.
        // Their storage remains pinned/alive for the entire call, including cold compilation.
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(state);
            if (_running || _execution.IsExecuting || stateBytes != _stateBytes ||
                budget > long.MaxValue || _frontend.Identity != _identity || _frontend.StateBytes != _stateBytes)
                throw Errors.Create(ErrorCode.Session);
            if (_layout.GuestFloatingEnvironment) floating.Validate(_layout.Target);
            OwnerCommandScope.RejectExecution();
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            bool stateReference = false, serviceReference = false;
            _running = true;
            try
            {
                state.DangerousAddRef(ref stateReference);
                if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                nint stateAddress = state.DangerousGetHandle();
                nint serviceAddress = 0;
                if (serviceOwner is not null)
                {
                    serviceOwner.DangerousAddRef(ref serviceReference);
                    if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                    serviceAddress = serviceOwner.DangerousGetHandle();
                }
                ulong executed = 0, committed = 0;
                ulong remaining = Math.Min(budget, cyclesUntilEvent);
                uint exitMap = 0;
                while (true)
                {
                    _invalidationInbox.Drain();
                    Pending pending = _execution.TakePending();
                    if (pending != Pending.None || remaining == 0)
                        return new(location, pending == Pending.None ? ExitReason.Budget : Reason(pending),
                            executed, committed, remaining, exitMap, pending, floating);

                    BindingDomain domain = Domain(location);
                    if (!domain.TryGet(location.Pc, out nint address))
                    {
                        Install(domain, location);
                        if (!domain.TryGet(location.Pc, out address)) throw Errors.Create(ErrorCode.Code);
                    }
                    _execution.EnsureSpillCapacity(checked((nuint)domain.SpillBytes));
                    NativeExecutionResult result = Invoke(domain, address, stateAddress,
                        serviceAddress, location, budget, executed, committed, remaining, floating);
                    location = result.Location; executed = result.Executed;
                    committed = result.Committed; remaining = result.Remaining;
                    floating = result.Floating; exitMap = result.ExitMap;
                    if (result.Reason == ExitReason.CodeMissing && result.Pending == Pending.None)
                        continue;
                    return result;
                }
            }
            finally
            {
                try
                {
                    if (serviceReference) serviceOwner!.DangerousRelease();
                }
                finally
                {
                    try { if (stateReference) state.DangerousRelease(); }
                    finally { _running = false; }
                }
            }
        }

        private NativeExecutionResult Invoke(BindingDomain domain, nint address,
            nint state, nint serviceOwner, TranslationLocation location, ulong limit,
            ulong executed, ulong committed, ulong remaining, FloatingEnvironment floating)
        {
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            NativeExecutionResult result = default;
            Exception? failure = null;
            bool entered = false, memoryEntered = false;
            try
            {
                _memoryLease!.Enter(); memoryEntered = true;
                arena.Enter(); entered = true;
                using ExecutionStorage.Session session = _execution.Enter(state, _memory.Address,
                    domain.Address, serviceOwner, location, limit);
                NativeContext* context = session.Pointer;
                context->Executed = executed; context->Committed = committed;
                context->Budget = remaining;
                context->GuestMxcsr = floating.Mxcsr;
                context->GuestFpcr = floating.Fpcr;
                context->GuestFpsr = floating.Fpsr;
                context->DispatchAddress = address;
                nint root = _entry!.Code.Address;
                ((delegate* unmanaged[Cdecl]<NativeContext*, void>)root)(context);
                Exception? fault = _execution.TakeFault();
                if (fault is not null) throw Errors.Wrap(fault);
                if (!Enum.IsDefined(context->Reason) || context->Reason is ExitReason.None or ExitReason.Fault ||
                    context->Executed < executed || context->Committed < committed ||
                    context->Committed > context->Executed)
                    throw Errors.Create(ErrorCode.State);
                Pending pending = _execution.TakePending();
                ExitReason reason = pending != Pending.None &&
                    context->Reason is ExitReason.Pending or ExitReason.CodeMissing or ExitReason.Budget
                    ? Reason(pending) : context->Reason;
                result = new(context->Location, reason, context->Executed, context->Committed,
                    context->Budget, context->ExitMap, pending,
                    new(context->GuestMxcsr, context->GuestFpcr, context->GuestFpsr));
            }
            catch (Exception error) { failure = error; }
            finally
            {
                if (entered)
                    try { arena.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                if (memoryEntered)
                    try { _memoryLease!.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                try { _memory.CollectRetired(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
            if (failure is not null) throw Errors.Wrap(failure);
            return result;
        }

        private BindingDomain Domain(TranslationLocation location)
        {
            TranslationDomainKey key = TranslationDomainKey.From(location);
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address);
            try { _domains.Add(key, domain); }
            catch { domain.Dispose(); throw; }
            return domain;
        }

        private void Install(BindingDomain domain, TranslationLocation location)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            IrRegion region = _frontend.Translate(location, _memory);
            if (region.Identity != _identity || region.StateBytes != _stateBytes || region.Location != location)
                throw Errors.Create(ErrorCode.Graph);
            CodeFingerprint key = Fingerprint(region, _layout, _memory.Layout, _services, _dispatch);
            SharedCodeCache.CodeLease? lease = SharedCodeCache.Acquire(key, () =>
            {
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, _dispatch, _entryFrame);
                return PublishWithCapacityRecovery(compiled);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    if (!TryRetireForCapacity()) throw;
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            BindingDomain? oldest = null;
            long sequence = long.MaxValue;
            foreach (BindingDomain domain in _domains.Values)
            {
                long candidate = domain.OldestSequence;
                if (candidate < sequence) { sequence = candidate; oldest = domain; }
            }
            return oldest?.TryRetireForCapacity() ?? false;
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            Exception? first = null;
            foreach (BindingDomain domain in _domains.Values)
                try { domain.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            if (first is not null) throw Errors.Wrap(first);
        }

        internal void PostInvalidation(ulong space, ulong address, ulong bytes)
            => _invalidationInbox.Post(space, address, bytes);

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);

        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }

        private static ExitReason Reason(Pending pending)
            => (pending & Pending.Stop) != 0 ? ExitReason.Stop
                : (pending & Pending.Interrupt) != 0 ? ExitReason.Interrupt
                : (pending & Pending.Invalidated) != 0 ? ExitReason.Invalidated
                : (pending & Pending.Deadline) != 0 ? ExitReason.Budget : ExitReason.Pending;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            Exception? first = null;
            try
            {
                _invalidationInbox.Close();
                Release(_groupRegistration); _groupRegistration = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
                _domains.Clear();
            }
            finally
            {
                try { Release(_missing); _missing = null; }
                finally
                {
                    try { Release(_entry); _entry = null; }
                    finally
                    {
                        try { Release(_serviceLease); _serviceLease = null; }
                        finally
                        {
                            try { Release(_memoryLease); _memoryLease = null; }
                            finally { Release(_arena); _arena = null; _disposed = true; }
                        }
                    }
                }
            }
            if (first is not null) throw Errors.Wrap(first);
            void Release(IDisposable? resource)
            {
                try { resource?.Dispose(); }
                catch (Exception error) { first = first is null ? error : new AggregateException(first, error); }
            }
        }
    }
}

```

