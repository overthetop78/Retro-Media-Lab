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


## Pourquoi un MOS 6502 et un Z80 ne démarrent-ils pas ensemble dans le même processus ?

Conflit reproduit en Debug dynarec avec un seul build et une seule DLL Chips, base `8c0115b814`, processus 19320 : Master System / Space Harrier et BBC Micro Model B / Elite, états conservés. Le Z80 initialise son arène à 16 Mio ; le MOS demande ensuite 32 Mio et reçoit `DynarecException: The native execution capacity is insufficient` dans `CodeArena.Acquire`. Le BBC échoue pendant la chauffe, avant toute exécution simultanée mesurée. La Master System exécute du code natif ; les deux machines ne fonctionnent donc pas ensemble dans ce test.

Fichier responsable : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Code.cs`.

```csharp
private static CodeArena? _shared;
// Dans Acquire(int bytes), sous le verrou Gate :
CodeArena arena = _shared ??= new CodeArena(bytes);
if (arena._memory.Length != bytes)
    throw Errors.Create(ErrorCode.Capacity);
```

La taille demandée est comparée à celle d’une arène globale déjà créée ; aucun épuisement réel des 32 Mio n’est établi. Ce refus est un défaut générique du moteur commun lorsque deux propriétaires demandent des capacités différentes, indépendamment de leurs threads. Le test utilise bien deux threads distincts dans le même processus et la même instance chargée de Chips ; deux processus séparés auraient masqué ce conflit.

Résultat autonome : `artifacts/Tests_Machines/Concurrent/Results/Concurrent.Debug.Dynarec.json`, avec pile d’erreur, tailles, identité du processus et empreintes des assemblies. Diagnostic uniquement ; moteur inchangé.

## Correction : arène et cache propres à chaque instance du dynarec

Le conflit 16/32 Mio est corrigé en créant une arène par NativeRuntime. Son verrou, ses allocations et son retrait différé restent locaux. Le cache d’images est également instancié par runtime afin qu’aucune lease ne désigne une allocation appartenant à un autre runtime. Les contrôles de thread propriétaire et les protections du code actif sont conservés. Les bindings d’une même instance continuent de réutiliser leurs images compilées ; aucun partage inter-instance n’est introduit. Aucune valeur de capacité des puces n’est changée.

### Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Code.cs`

#### Code remplacé complet
```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CodeArena
    {
        private readonly record struct FreeRange(int Offset, int Bytes);
        private static readonly object Gate = new();
        private static CodeArena? _shared;
        private readonly ExecutableMemory _memory;
        private readonly List<FreeRange> _free = [];
        private readonly List<CodeAllocation> _retired = [];
        private int _owners;
        private int _active;
        private int _liveAllocations;
        private bool _draining;

        private CodeArena(int bytes)
        {
            _free.EnsureCapacity(1);
            _memory = ExecutableMemory.Create(bytes);
            _free.Add(new(0, bytes));
        }

        internal static ArenaOwner Acquire(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            lock (Gate)
            {
                CodeArena arena = _shared ??= new CodeArena(bytes);
                if (arena._memory.Length != bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                try
                {
                    int owners = checked(arena._owners + 1);
                    var owner = new ArenaOwner(arena);
                    arena._owners = owners;
                    return owner;
                }
                catch
                {
                    arena.CloseIfUnused();
                    throw;
                }
            }
        }

        private CodeAllocation Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int reserved = HostAbi.Align(bytes, Limits.StackAlignment);
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange range = _free[i];
                if (range.Bytes < reserved) continue;
                int live = checked(_liveAllocations + 1);
                _retired.EnsureCapacity(live);
                _free.EnsureCapacity(checked(_free.Count + live));
                var allocation = new CodeAllocation(this, range.Offset, bytes, reserved);
                int owners = checked(_owners + 1);
                if (range.Bytes == reserved) _free.RemoveAt(i);
                else _free[i] = new(checked(range.Offset + reserved), range.Bytes - reserved);
                _owners = owners;
                _liveAllocations = live;
                return allocation;
            }
            throw Errors.Create(ErrorCode.Capacity);
        }

        private void ReleaseRange(CodeAllocation allocation)
        {
            allocation._retired = true;
            _retired.Add(allocation);
        }

        private static void DrainRetired()
        {
            CodeArena arena;
            int remaining;
            lock (Gate)
            {
                if (_shared is not { } current || current._active != 0 || current._draining || current._retired.Count == 0)
                    return;
                arena = current; arena._draining = true;
                remaining = arena._retired.Count;
            }
            Exception? first = null;
            try
            {
                while (true)
                {
                    CodeAllocation allocation;
                    lock (Gate)
                    {
                        if (arena._active != 0) break;
                        if (remaining == 0)
                        {
                            if (first is not null || arena._retired.Count == 0) break;
                            remaining = arena._retired.Count;
                        }
                        int index = --remaining;
                        allocation = arena._retired[index];
                        arena._retired.RemoveAt(index);
                    }
                    bool released;
                    Exception? error;
                    try { released = allocation.TryReleaseResources(out error); }
                    catch (Exception failure) { released = false; error = failure; }
                    lock (Gate)
                    {
                        if (released)
                        {
                            arena._free.Add(new(allocation.Offset, allocation.ReservedBytes));
                            allocation._arena = null;
                            arena._owners--; arena._liveAllocations--;
                            arena.Coalesce();
                        }
                        else
                        {
                            arena._retired.Add(allocation);
                            first ??= error ?? Errors.Create(ErrorCode.Code);
                        }
                    }
                }
            }
            finally
            {
                lock (Gate)
                {
                    arena._draining = false;
                    arena.CloseIfUnused();
                }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private void Coalesce()
        {
            _free.Sort(static (a, b) => a.Offset.CompareTo(b.Offset));
            int written = 0;
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange current = _free[i];
                if (written != 0)
                {
                    FreeRange previous = _free[written - 1];
                    if (previous.Offset + previous.Bytes == current.Offset)
                    {
                        _free[written - 1] = new(previous.Offset,
                            checked(previous.Bytes + current.Bytes));
                        continue;
                    }
                }
                _free[written++] = current;
            }
            if (written != _free.Count) _free.RemoveRange(written, _free.Count - written);
        }

        private void CloseIfUnused()
        {
            if (_owners != 0 || _active != 0) return;
            _memory.Dispose();
            _shared = null;
        }

        internal sealed class ArenaOwner : IDisposable
        {
            private CodeArena? _arena;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private bool _executing;
            internal ArenaOwner(CodeArena arena) => _arena = arena;

            internal CodeAllocation Allocate(int bytes)
            {
                EnsureOwner();
                DrainRetired();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    return _arena.Allocate(bytes);
                }
            }

            // Enter/Leave surround the entire native dispatch session.
            // No arena operation occurs at an instruction or linked-block boundary.
            internal void Enter()
            {
                EnsureOwner();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    _arena._active = checked(_arena._active + 1);
                    _executing = true;
                }
            }

            internal void Leave()
            {
                EnsureOwner();
                lock (Gate)
                {
                    if (!_executing || _arena is null)
                        throw Errors.Create(ErrorCode.Session);
                    CodeArena arena = _arena;
                    _executing = false;
                    arena._active--;
                    arena.CloseIfUnused();
                }
                DrainRetired();
            }

            ~ArenaOwner() { try { Release(false); } catch { } }
            public void Dispose()
            {
                Release(true);
                GC.SuppressFinalize(this);
            }
            private void Release(bool checkThread)
            {
                if (checkThread) EnsureOwner();
                lock (Gate)
                {
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    CodeArena? arena = _arena;
                    if (arena is null) return;
                    _arena = null;
                    arena._owners--;
                    arena.CloseIfUnused();
                }
                DrainRetired();
            }

            private void EnsureOwner()
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw Errors.Create(ErrorCode.Session);
            }
        }

        internal sealed class CodeAllocation
        {
            internal CodeArena? _arena;
            private bool _published;
            private bool _resourcesSealed;
            internal bool _retired;
            private List<IDisposable>? _resources;
            internal int Offset { get; }
            internal int Bytes { get; }
            internal int ReservedBytes { get; }
            internal CodeAllocation(CodeArena arena, int offset, int bytes, int reserved)
            {
                _arena = arena;
                Offset = offset;
                Bytes = bytes;
                ReservedBytes = reserved;
            }

            internal nint Address
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            // Ownership transfers only after this call returns successfully.
            // Service-library leases and unwind registrations follow code lifetime.
            internal void AttachResource(IDisposable resource)
            {
                ArgumentNullException.ThrowIfNull(resource);
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_resourcesSealed || _retired) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= []).Add(resource);
                }
            }

            internal void ReserveResources(int count)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (count < 0 || _resourcesSealed) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= new List<IDisposable>(count)).EnsureCapacity(count);
                }
            }

            internal void SealResources()
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (!_published) throw Errors.Create(ErrorCode.Code);
                    _resourcesSealed = true;
                }
            }

            internal nint EntryAddress
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        if (!_resourcesSealed) throw Errors.Create(ErrorCode.Code);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            internal bool TryReleaseResources(out Exception? error)
            {
                error = null;
                List<IDisposable>? resources = _resources;
                if (resources is null) return true;
                for (int i = resources.Count - 1; i >= 0; i--)
                    try { resources[i].Dispose(); resources[i] = null!; }
                    catch (Exception current) { error ??= current; }
                int retained = 0;
                for (int i = 0; i < resources.Count; i++)
                    if (resources[i] is { } resource) resources[retained++] = resource;
                if (retained != resources.Count) resources.RemoveRange(retained, resources.Count - retained);
                if (retained == 0) _resources = null;
                return retained == 0;
            }

            internal void Publish(ReadOnlySpan<byte> code)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_published || _retired || code.Length != Bytes)
                        throw Errors.Create(ErrorCode.Code);
                    _arena._memory.Write(Offset, code);
                    _published = true;
                }
            }

            // The caller must remove dispatch entries and incoming links first.
            // This action executes before any address can become reusable.
            // Every binding must already be unpublished before the last code lease is released.
            internal void Retire()
            {
                lock (Gate)
                {
                    CodeArena? arena = _arena;
                    if (arena is null || _retired) return;
                    // Queue/range capacity was reserved by the cold Allocate() path.
                    arena.ReleaseRange(this);
                }
                DrainRetired();
            }

        }
    }
    internal readonly record struct DispatchGeometry(int AddressBits, int AlignmentShift)
    {
        internal int Levels => Math.Max(1, checked((AddressBits - AlignmentShift +
            Limits.DispatchIndexBits - 1) / Limits.DispatchIndexBits));
        internal void Validate()
        {
            if (AddressBits < 1 || AddressBits > Limits.AddressBits ||
                AlignmentShift < 0 || AlignmentShift > AddressBits || AlignmentShift >= Limits.AddressBits)
                throw Errors.Create(ErrorCode.Layout);
        }
    }

    internal sealed unsafe class NativeAddressTable : IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly DispatchGeometry _geometry;
        private readonly nint _missing;
        private readonly nint[] _empty;
        private readonly List<nint> _allocations = [];
        private readonly List<nint> _leaves = [];
        private nint _root;
        private bool _disposed;
        internal DispatchGeometry Geometry => _geometry;
        internal nint Address { get { EnsureOwner(); return _root; } }

        internal NativeAddressTable(ExecutionStorage execution,
            DispatchGeometry geometry, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            geometry.Validate();
            if (missingEntry == 0) throw Errors.Create(ErrorCode.Code);
            _execution = execution;
            _geometry = geometry;
            _missing = missingEntry;
            _empty = new nint[geometry.Levels];
            try
            {
                _empty[0] = AllocateTable(_missing, false);
                for (int level = 1; level < _empty.Length; level++)
                    _empty[level] = AllocateTable(_empty[level - 1], false);
                _root = AllocateTable(_empty.Length == 1 ? _missing : _empty[^2],
                    _empty.Length == 1);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Domain selection fixes mode, variant, memory view and continuation.
        // The native path indexes this root using only the guest PC.
        internal nint SlotAddress(ulong pc)
        {
            EnsureOwner();
            return (nint)Slot(pc, true);
        }

        internal void Publish(ulong pc, nint entry)
        {
            EnsureOwner();
            if (entry == 0) throw Errors.Create(ErrorCode.Code);
            Volatile.Write(ref *Slot(pc, true), entry);
        }

        internal void Revoke(ulong pc)
        {
            EnsureOwner();
            nint* slot = Slot(pc, false);
            if (Volatile.Read(ref *slot) == _missing) return;
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            Volatile.Write(ref *slot, _missing);
        }

        internal void Clear()
        {
            EnsureOwner();
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            foreach (nint leaf in _leaves)
                for (int i = 0; i < Limits.DispatchEntries; i++)
                    Volatile.Write(ref ((nint*)leaf)[i], _missing);
        }

        private nint* Slot(ulong pc, bool create)
        {
            if ((_geometry.AddressBits < Limits.AddressBits &&
                    (pc >> _geometry.AddressBits) != 0) ||
                (pc & ((1UL << _geometry.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _geometry.AlignmentShift;
            nint table = _root;
            for (int level = _geometry.Levels - 1; level > 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                ref nint cell = ref ((nint*)table)[part];
                nint child = Volatile.Read(ref cell);
                if (create && child == _empty[level - 1])
                {
                    child = AllocateTable(level == 1 ? _missing : _empty[level - 2], level == 1);
                    Volatile.Write(ref cell, child);
                }
                table = child;
            }
            return &((nint*)table)[(int)(index & Limits.DispatchMask)];
        }

        private nint AllocateTable(nint fill, bool leaf)
        {
            _allocations.EnsureCapacity(checked(_allocations.Count + 1));
            if (leaf) _leaves.EnsureCapacity(checked(_leaves.Count + 1));
            nuint bytes = checked((nuint)Limits.DispatchEntries * (nuint)sizeof(nint));
            nint table = (nint)NativeMemory.Alloc(bytes);
            if (table == 0) throw new OutOfMemoryException();
            _allocations.Add(table);
            new Span<nint>((void*)table, Limits.DispatchEntries).Fill(fill);
            if (leaf) _leaves.Add(table);
            return table;
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread)
                throw Errors.Create(ErrorCode.Session);
        }

        ~NativeAddressTable() { ReleaseAllocations(); }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            ReleaseAllocations();
            GC.SuppressFinalize(this);
        }
        internal void ReleaseAllocations()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                foreach (nint allocation in _allocations)
                    NativeMemory.Free((void*)allocation);
            }
            finally
            {
                _allocations.Clear();
                _leaves.Clear();
                _root = 0;
            }
        }
    }

}

```

#### Nouveau code complet
```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CodeArena
    {
        private readonly record struct FreeRange(int Offset, int Bytes);
        private readonly object Gate = new();
        private readonly ExecutableMemory _memory;
        private readonly List<FreeRange> _free = [];
        private readonly List<CodeAllocation> _retired = [];
        private int _owners;
        private int _active;
        private int _liveAllocations;
        private bool _draining;

        private CodeArena(int bytes)
        {
            _free.EnsureCapacity(1);
            _memory = ExecutableMemory.Create(bytes);
            _free.Add(new(0, bytes));
        }

        internal static ArenaOwner Acquire(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            var arena = new CodeArena(bytes);
            try
            {
                var owner = new ArenaOwner(arena);
                arena._owners = 1;
                return owner;
            }
            catch
            {
                arena.CloseIfUnused();
                throw;
            }
        }

        private CodeAllocation Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int reserved = HostAbi.Align(bytes, Limits.StackAlignment);
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange range = _free[i];
                if (range.Bytes < reserved) continue;
                int live = checked(_liveAllocations + 1);
                _retired.EnsureCapacity(live);
                _free.EnsureCapacity(checked(_free.Count + live));
                var allocation = new CodeAllocation(this, range.Offset, bytes, reserved);
                int owners = checked(_owners + 1);
                if (range.Bytes == reserved) _free.RemoveAt(i);
                else _free[i] = new(checked(range.Offset + reserved), range.Bytes - reserved);
                _owners = owners;
                _liveAllocations = live;
                return allocation;
            }
            throw Errors.Create(ErrorCode.Capacity);
        }

        private void ReleaseRange(CodeAllocation allocation)
        {
            allocation._retired = true;
            _retired.Add(allocation);
        }

        private void DrainRetired()
        {
            CodeArena arena = this;
            int remaining;
            lock (Gate)
            {
                if (_active != 0 || _draining || _retired.Count == 0)
                    return;
                arena._draining = true;
                remaining = arena._retired.Count;
            }
            Exception? first = null;
            try
            {
                while (true)
                {
                    CodeAllocation allocation;
                    lock (Gate)
                    {
                        if (arena._active != 0) break;
                        if (remaining == 0)
                        {
                            if (first is not null || arena._retired.Count == 0) break;
                            remaining = arena._retired.Count;
                        }
                        int index = --remaining;
                        allocation = arena._retired[index];
                        arena._retired.RemoveAt(index);
                    }
                    bool released;
                    Exception? error;
                    try { released = allocation.TryReleaseResources(out error); }
                    catch (Exception failure) { released = false; error = failure; }
                    lock (Gate)
                    {
                        if (released)
                        {
                            arena._free.Add(new(allocation.Offset, allocation.ReservedBytes));
                            allocation._arena = null;
                            arena._owners--; arena._liveAllocations--;
                            arena.Coalesce();
                        }
                        else
                        {
                            arena._retired.Add(allocation);
                            first ??= error ?? Errors.Create(ErrorCode.Code);
                        }
                    }
                }
            }
            finally
            {
                lock (Gate)
                {
                    arena._draining = false;
                    arena.CloseIfUnused();
                }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private void Coalesce()
        {
            _free.Sort(static (a, b) => a.Offset.CompareTo(b.Offset));
            int written = 0;
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange current = _free[i];
                if (written != 0)
                {
                    FreeRange previous = _free[written - 1];
                    if (previous.Offset + previous.Bytes == current.Offset)
                    {
                        _free[written - 1] = new(previous.Offset,
                            checked(previous.Bytes + current.Bytes));
                        continue;
                    }
                }
                _free[written++] = current;
            }
            if (written != _free.Count) _free.RemoveRange(written, _free.Count - written);
        }

        private void CloseIfUnused()
        {
            if (_owners != 0 || _active != 0) return;
            _memory.Dispose();
        }

        internal sealed class ArenaOwner : IDisposable
        {
            private CodeArena? _arena;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private bool _executing;
            private readonly object Gate;
            internal ArenaOwner(CodeArena arena)
            {
                _arena = arena;
                Gate = arena.Gate;
            }

            internal CodeAllocation Allocate(int bytes)
            {
                EnsureOwner();
                CodeArena arena = _arena ?? throw new ObjectDisposedException(nameof(ArenaOwner));
                arena.DrainRetired();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    return _arena.Allocate(bytes);
                }
            }

            // Enter/Leave surround the entire native dispatch session.
            // No arena operation occurs at an instruction or linked-block boundary.
            internal void Enter()
            {
                EnsureOwner();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    _arena._active = checked(_arena._active + 1);
                    _executing = true;
                }
            }

            internal void Leave()
            {
                EnsureOwner();
                CodeArena arena;
                lock (Gate)
                {
                    if (!_executing || _arena is null)
                        throw Errors.Create(ErrorCode.Session);
                    arena = _arena;
                    _executing = false;
                    arena._active--;
                    arena.CloseIfUnused();
                }
                arena.DrainRetired();
            }

            ~ArenaOwner() { try { Release(false); } catch { } }
            public void Dispose()
            {
                Release(true);
                GC.SuppressFinalize(this);
            }
            private void Release(bool checkThread)
            {
                if (checkThread) EnsureOwner();
                CodeArena? arena;
                lock (Gate)
                {
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    arena = _arena;
                    if (arena is null) return;
                    _arena = null;
                    arena._owners--;
                    arena.CloseIfUnused();
                }
                arena.DrainRetired();
            }

            private void EnsureOwner()
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw Errors.Create(ErrorCode.Session);
            }
        }

        internal sealed class CodeAllocation
        {
            internal CodeArena? _arena;
            private readonly object Gate;
            private bool _published;
            private bool _resourcesSealed;
            internal bool _retired;
            private List<IDisposable>? _resources;
            internal int Offset { get; }
            internal int Bytes { get; }
            internal int ReservedBytes { get; }
            internal CodeAllocation(CodeArena arena, int offset, int bytes, int reserved)
            {
                _arena = arena;
                Gate = arena.Gate;
                Offset = offset;
                Bytes = bytes;
                ReservedBytes = reserved;
            }

            internal nint Address
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            // Ownership transfers only after this call returns successfully.
            // Service-library leases and unwind registrations follow code lifetime.
            internal void AttachResource(IDisposable resource)
            {
                ArgumentNullException.ThrowIfNull(resource);
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_resourcesSealed || _retired) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= []).Add(resource);
                }
            }

            internal void ReserveResources(int count)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (count < 0 || _resourcesSealed) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= new List<IDisposable>(count)).EnsureCapacity(count);
                }
            }

            internal void SealResources()
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (!_published) throw Errors.Create(ErrorCode.Code);
                    _resourcesSealed = true;
                }
            }

            internal nint EntryAddress
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        if (!_resourcesSealed) throw Errors.Create(ErrorCode.Code);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            internal bool TryReleaseResources(out Exception? error)
            {
                error = null;
                List<IDisposable>? resources = _resources;
                if (resources is null) return true;
                for (int i = resources.Count - 1; i >= 0; i--)
                    try { resources[i].Dispose(); resources[i] = null!; }
                    catch (Exception current) { error ??= current; }
                int retained = 0;
                for (int i = 0; i < resources.Count; i++)
                    if (resources[i] is { } resource) resources[retained++] = resource;
                if (retained != resources.Count) resources.RemoveRange(retained, resources.Count - retained);
                if (retained == 0) _resources = null;
                return retained == 0;
            }

            internal void Publish(ReadOnlySpan<byte> code)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_published || _retired || code.Length != Bytes)
                        throw Errors.Create(ErrorCode.Code);
                    _arena._memory.Write(Offset, code);
                    _published = true;
                }
            }

            // The caller must remove dispatch entries and incoming links first.
            // This action executes before any address can become reusable.
            // Every binding must already be unpublished before the last code lease is released.
            internal void Retire()
            {
                CodeArena? arena;
                lock (Gate)
                {
                    arena = _arena;
                    if (arena is null || _retired) return;
                    // Queue/range capacity was reserved by the cold Allocate() path.
                    arena.ReleaseRange(this);
                }
                arena.DrainRetired();
            }

        }
    }
    internal readonly record struct DispatchGeometry(int AddressBits, int AlignmentShift)
    {
        internal int Levels => Math.Max(1, checked((AddressBits - AlignmentShift +
            Limits.DispatchIndexBits - 1) / Limits.DispatchIndexBits));
        internal void Validate()
        {
            if (AddressBits < 1 || AddressBits > Limits.AddressBits ||
                AlignmentShift < 0 || AlignmentShift > AddressBits || AlignmentShift >= Limits.AddressBits)
                throw Errors.Create(ErrorCode.Layout);
        }
    }

    internal sealed unsafe class NativeAddressTable : IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly DispatchGeometry _geometry;
        private readonly nint _missing;
        private readonly nint[] _empty;
        private readonly List<nint> _allocations = [];
        private readonly List<nint> _leaves = [];
        private nint _root;
        private bool _disposed;
        internal DispatchGeometry Geometry => _geometry;
        internal nint Address { get { EnsureOwner(); return _root; } }

        internal NativeAddressTable(ExecutionStorage execution,
            DispatchGeometry geometry, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            geometry.Validate();
            if (missingEntry == 0) throw Errors.Create(ErrorCode.Code);
            _execution = execution;
            _geometry = geometry;
            _missing = missingEntry;
            _empty = new nint[geometry.Levels];
            try
            {
                _empty[0] = AllocateTable(_missing, false);
                for (int level = 1; level < _empty.Length; level++)
                    _empty[level] = AllocateTable(_empty[level - 1], false);
                _root = AllocateTable(_empty.Length == 1 ? _missing : _empty[^2],
                    _empty.Length == 1);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Domain selection fixes mode, variant, memory view and continuation.
        // The native path indexes this root using only the guest PC.
        internal nint SlotAddress(ulong pc)
        {
            EnsureOwner();
            return (nint)Slot(pc, true);
        }

        internal void Publish(ulong pc, nint entry)
        {
            EnsureOwner();
            if (entry == 0) throw Errors.Create(ErrorCode.Code);
            Volatile.Write(ref *Slot(pc, true), entry);
        }

        internal void Revoke(ulong pc)
        {
            EnsureOwner();
            nint* slot = Slot(pc, false);
            if (Volatile.Read(ref *slot) == _missing) return;
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            Volatile.Write(ref *slot, _missing);
        }

        internal void Clear()
        {
            EnsureOwner();
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            foreach (nint leaf in _leaves)
                for (int i = 0; i < Limits.DispatchEntries; i++)
                    Volatile.Write(ref ((nint*)leaf)[i], _missing);
        }

        private nint* Slot(ulong pc, bool create)
        {
            if ((_geometry.AddressBits < Limits.AddressBits &&
                    (pc >> _geometry.AddressBits) != 0) ||
                (pc & ((1UL << _geometry.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _geometry.AlignmentShift;
            nint table = _root;
            for (int level = _geometry.Levels - 1; level > 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                ref nint cell = ref ((nint*)table)[part];
                nint child = Volatile.Read(ref cell);
                if (create && child == _empty[level - 1])
                {
                    child = AllocateTable(level == 1 ? _missing : _empty[level - 2], level == 1);
                    Volatile.Write(ref cell, child);
                }
                table = child;
            }
            return &((nint*)table)[(int)(index & Limits.DispatchMask)];
        }

        private nint AllocateTable(nint fill, bool leaf)
        {
            _allocations.EnsureCapacity(checked(_allocations.Count + 1));
            if (leaf) _leaves.EnsureCapacity(checked(_leaves.Count + 1));
            nuint bytes = checked((nuint)Limits.DispatchEntries * (nuint)sizeof(nint));
            nint table = (nint)NativeMemory.Alloc(bytes);
            if (table == 0) throw new OutOfMemoryException();
            _allocations.Add(table);
            new Span<nint>((void*)table, Limits.DispatchEntries).Fill(fill);
            if (leaf) _leaves.Add(table);
            return table;
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread)
                throw Errors.Create(ErrorCode.Session);
        }

        ~NativeAddressTable() { ReleaseAllocations(); }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            ReleaseAllocations();
            GC.SuppressFinalize(this);
        }
        internal void ReleaseAllocations()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                foreach (nint allocation in _allocations)
                    NativeMemory.Free((void*)allocation);
            }
            finally
            {
                _allocations.Clear();
                _leaves.Clear();
                _root = 0;
            }
        }
    }

}

```

### Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

#### Code remplacé complet
```csharp
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Threading;
using System.Security.Cryptography;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CodeFingerprint(ulong A, ulong B, ulong C, ulong D);

    internal sealed class FingerprintWriter : IDisposable
    {
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] _scratch = new byte[sizeof(ulong)];
        internal void Number(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(_scratch, value);
            _hash.AppendData(_scratch);
        }
        internal void Integer(int value) => Number(unchecked((ulong)(long)value));
        internal void Flag(bool value) => Number(value ? 1UL : 0);
        internal void Guid(Guid value)
        {
            Span<byte> bytes = stackalloc byte[Limits.GuidBytes];
            if (!value.TryWriteBytes(bytes)) throw Errors.Create(ErrorCode.Code);
            _hash.AppendData(bytes);
        }
        internal CodeFingerprint Finish()
        {
            Span<byte> bytes = stackalloc byte[Limits.FingerprintBytes];
            if (_hash.GetHashAndReset(bytes) != bytes.Length) throw Errors.Create(ErrorCode.Code);
            return new(BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(ulong)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 2)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 3)..]));
        }
        public void Dispose() => _hash.Dispose();
    }

    internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
        return writer.Finish();
    }

    internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
        writer.Integer(dispatch.AddressBits); writer.Integer(dispatch.AlignmentShift);
        writer.Guid(region.Identity.Frontend);
        writer.Number(region.Identity.Revision);
        writer.Number(region.Identity.StateLayout);
        writer.Number(region.Identity.ServiceLayout);
        Location(region.Location);
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
        writer.Integer(region.Types.Length);
        foreach (DataType type in region.Types) writer.Number((byte)type);
        writer.Integer(region.Fields.Length);
        foreach (StateField field in region.Fields)
        {
            writer.Integer(field.Id); writer.Integer(field.Offset); writer.Number((byte)field.Type);
        }
        writer.Integer(memory.Count);
        for (int i = 0; i < memory.Count; i++)
        {
            MemorySpaceSpec space = memory.Space(i);
            writer.Number(space.Id); writer.Integer(space.AddressBits); writer.Integer(space.PageShift);
        }
        writer.Integer(region.Accesses.Length);
        foreach (MemoryAccess access in region.Accesses)
        {
            writer.Number(access.Space); writer.Integer(access.Bytes); writer.Integer(access.Alignment);
            writer.Flag(access.BigEndian); writer.Flag(access.Signed);
            writer.Integer(access.ReadService); writer.Integer(access.WriteService);
        }
        writer.Integer(region.Exits.Length);
        foreach (ExitMap map in region.Exits)
        {
            Location(map.Location); writer.Flag(map.EffectCommitted);
            writer.Integer(map.Bindings.Length);
            foreach (StateBinding binding in map.Bindings) { writer.Integer(binding.Field); Value(binding.Value); }
            writer.Integer(map.LocationValues.Length);
            foreach (LocationBinding binding in map.LocationValues)
            { writer.Number((byte)binding.Field); Value(binding.Value); }
        }
        writer.Integer(region.Calls.Length);
        foreach (ServiceCallSite call in region.Calls)
        {
            writer.Integer(call.Service); writer.Integer(call.FaultExitMap); writer.Integer(call.SuccessExitMap);
            writer.Integer(call.Arguments.Length);
            foreach (Value argument in call.Arguments) Value(argument);
        }
        writer.Integer(services.Count);
        for (int i = 0; i < services.Count; i++)
        {
            ServiceDefinition service = services.Get(i);
            writer.Integer(service.Id); writer.Number(unchecked((ulong)(nuint)service.Address));
            writer.Flag(service.Result.HasValue);
            if (service.Result is { } result) writer.Number((byte)result);
            writer.Flag(service.WithContext); writer.Integer(service.Parameters.Length);
            foreach (DataType parameter in service.Parameters) writer.Number((byte)parameter);
            Fields(service.Effects.Reads); Fields(service.Effects.Writes);
            writer.Number((byte)service.Effects.Memory); writer.Number((byte)service.Effects.Timing);
            writer.Flag(service.Effects.MayExit); writer.Flag(service.Effects.ChangesFloatingEnvironment);
        }
        writer.Integer(region.Blocks.Length);
        foreach (IrBlock block in region.Blocks)
        {
            writer.Integer(block.Id); writer.Integer(block.Phis.Length);
            foreach (Phi phi in block.Phis)
            {
                Value(phi.Result); writer.Integer(phi.Inputs.Length);
                foreach (PhiInput input in phi.Inputs) { writer.Integer(input.Predecessor); Value(input.Value); }
            }
            writer.Integer(block.Instructions.Length);
            foreach (IrInstruction instruction in block.Instructions)
            {
                writer.Number((byte)instruction.Op); Value(instruction.Result);
                Value(instruction.A); Value(instruction.B); Value(instruction.C);
                writer.Number(instruction.Immediate); writer.Number(instruction.High); writer.Integer(instruction.Auxiliary);
            }
            Terminal end = block.Terminal;
            writer.Number((byte)end.Kind); writer.Integer(end.Taken); writer.Integer(end.NotTaken);
            Value(end.Condition); writer.Number((uint)end.Reason); writer.Integer(end.ExitMap);
        }
        return writer.Finish();

        void Value(Value value) { writer.Integer(value.Id); writer.Number((byte)value.Type); }
        void Location(TranslationLocation location)
        {
            writer.Number(location.Pc); writer.Number(location.Mode); writer.Number(location.Variant);
            writer.Number(location.MemoryView); writer.Number(location.Continuation);
        }
        void Fields(FieldSet fields)
        {
            writer.Flag(fields.All); writer.Integer(fields.Fields.Length);
            foreach (int field in fields.Fields) writer.Integer(field);
        }
    }
    internal sealed class PublishedImage : IDisposable
    {
        private CodeArena.CodeAllocation? _allocation;
        private readonly nint _address;
        internal int SpillBytes { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref _allocation) is null, this);
                return _address;
            }
        }
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout)
        {
            _address = allocation.EntryAddress;
            _allocation = allocation;
            SpillBytes = spillBytes;
            Layout = layout;
        }
        public void Dispose()
            => Interlocked.Exchange(ref _allocation, null)?.Retire();
    }

    internal static PublishedImage PublishImage(CodeArena.ArenaOwner owner,
        NativeImage image, int spillBytes, ServiceSet? services)
    {
        if (image.Layout.Target != HostTarget.Current || spillBytes < 0)
            throw Errors.Create(ErrorCode.Target);
        HostTarget target = image.Layout.Target;
        bool windows = target.System == HostSystem.Windows;
        bool registrationRequired = !windows || target.Architecture != HostArchitecture.X86;
        byte[] unwind = !windows ? [] : target.Architecture switch
        {
            HostArchitecture.X64 => WindowsUnwind.EncodeX64(image),
            HostArchitecture.Arm64 => WindowsArmUnwind.Encode(image),
            HostArchitecture.X86 => [],
            _ => throw Errors.Create(ErrorCode.Target)
        };
        int unwindOffset = HostAbi.Align(image.Bytes, UnwindEncoding.RecordAlignment);
        int bytes = unwind.Length != 0 ? checked(unwindOffset + unwind.Length) : image.Bytes;
        CodeArena.CodeAllocation allocation = owner.Allocate(bytes);
        try
        {
            allocation.ReserveResources((services is null ? 0 : 1) + (registrationRequired ? 1 : 0));
            if (services is not null)
            {
                ServiceSet.ServiceLease? lease = services.Retain();
                try { allocation.AttachResource(lease); lease = null; }
                finally { lease?.Dispose(); }
            }
            byte[] generated = image.Finish(allocation.Address);
            if (generated.Length != image.Bytes) throw Errors.Create(ErrorCode.Code);
            byte[] published;
            if (unwind.Length != 0)
            {
                published = new byte[bytes];
                generated.CopyTo(published, 0);
                unwind.CopyTo(published, unwindOffset);
            }
            else published = generated;
            allocation.Publish(published);
            IDisposable? registration = !registrationRequired ? null
                : !windows ? new DwarfUnwind.Registration(DwarfUnwind.Encode(image, (nuint)allocation.Address))
                : target.Architecture == HostArchitecture.X64
                    ? WindowsUnwind.Registration.RegisterX64(allocation.Address, image.Bytes, unwindOffset)
                    : new WindowsArmUnwind.Registration(allocation.Address, image.Bytes, unwindOffset);
            try
            {
                if (registration is not null) allocation.AttachResource(registration);
                registration = null;
            }
            finally { registration?.Dispose(); }
            allocation.SealResources();
            return new PublishedImage(allocation, spillBytes, image.Layout);
        }
        catch (Exception error)
        {
            try { allocation.Retire(); }
            catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
            throw;
        }
    }

    internal static class SharedCodeCache
    {
        internal sealed class Entry(CodeFingerprint fingerprint, PublishedImage code)
        {
            internal readonly CodeFingerprint Fingerprint = fingerprint;
            internal readonly PublishedImage Code = code;
            internal int References = 1;
        }
        private static readonly object Gate = new();
        private static readonly Dictionary<CodeFingerprint, Entry> Entries = [];

        internal static CodeLease Acquire(CodeFingerprint fingerprint, Func<PublishedImage> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
                if (Entries.TryGetValue(fingerprint, out Entry? cached)) return Retain(cached);

            // Compilation, platform registration and losing-image disposal run outside Gate.
            PublishedImage? candidate = factory();
            CodeLease? result = null;
            try
            {
                lock (Gate)
                {
                    if (Entries.TryGetValue(fingerprint, out Entry? cached)) result = Retain(cached);
                    else
                    {
                        var entry = new Entry(fingerprint, candidate);
                        result = new CodeLease(entry);
                        Entries.Add(fingerprint, entry);
                        result.Commit();
                        candidate = null;
                    }
                }
                candidate?.Dispose(); candidate = null;
                return result;
            }
            catch (Exception error)
            {
                Exception failure = error;
                try { result?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                try { candidate?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                throw Errors.Wrap(failure);
            }
        }
        private static CodeLease Retain(Entry entry)
        {
            int references = checked(entry.References + 1);
            var lease = new CodeLease(entry);
            entry.References = references;
            lease.Commit();
            return lease;
        }

        private static void Release(Entry entry)
        {
            lock (Gate)
            {
                if (!Entries.TryGetValue(entry.Fingerprint, out Entry? current) || !ReferenceEquals(current, entry))
                    throw Errors.Create(ErrorCode.Code);
                if (--entry.References != 0) return;
                Entries.Remove(entry.Fingerprint);
            }
            entry.Code.Dispose();
        }

        internal sealed class CodeLease : IDisposable
        {
            private Entry? _entry;
            private bool _committed;
            internal CodeLease(Entry entry) => _entry = entry;
            internal void Commit() => _committed = true;
            internal PublishedImage Code => Volatile.Read(ref _entry)?.Code
                ?? throw new ObjectDisposedException(nameof(CodeLease));
            ~CodeLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose()
            {
                ReleaseOnce();
                GC.SuppressFinalize(this);
            }
            private void ReleaseOnce()
            {
                Entry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null && _committed) Release(entry);
            }
        }
    }

}

```

#### Nouveau code complet
```csharp
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Threading;
using System.Security.Cryptography;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CodeFingerprint(ulong A, ulong B, ulong C, ulong D);

    internal sealed class FingerprintWriter : IDisposable
    {
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] _scratch = new byte[sizeof(ulong)];
        internal void Number(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(_scratch, value);
            _hash.AppendData(_scratch);
        }
        internal void Integer(int value) => Number(unchecked((ulong)(long)value));
        internal void Flag(bool value) => Number(value ? 1UL : 0);
        internal void Guid(Guid value)
        {
            Span<byte> bytes = stackalloc byte[Limits.GuidBytes];
            if (!value.TryWriteBytes(bytes)) throw Errors.Create(ErrorCode.Code);
            _hash.AppendData(bytes);
        }
        internal CodeFingerprint Finish()
        {
            Span<byte> bytes = stackalloc byte[Limits.FingerprintBytes];
            if (_hash.GetHashAndReset(bytes) != bytes.Length) throw Errors.Create(ErrorCode.Code);
            return new(BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(ulong)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 2)..]),
                BinaryPrimitives.ReadUInt64LittleEndian(bytes[(sizeof(ulong) * 3)..]));
        }
        public void Dispose() => _hash.Dispose();
    }

    internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
        return writer.Finish();
    }

    internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
        writer.Integer(dispatch.AddressBits); writer.Integer(dispatch.AlignmentShift);
        writer.Guid(region.Identity.Frontend);
        writer.Number(region.Identity.Revision);
        writer.Number(region.Identity.StateLayout);
        writer.Number(region.Identity.ServiceLayout);
        Location(region.Location);
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
        writer.Integer(region.Types.Length);
        foreach (DataType type in region.Types) writer.Number((byte)type);
        writer.Integer(region.Fields.Length);
        foreach (StateField field in region.Fields)
        {
            writer.Integer(field.Id); writer.Integer(field.Offset); writer.Number((byte)field.Type);
        }
        writer.Integer(memory.Count);
        for (int i = 0; i < memory.Count; i++)
        {
            MemorySpaceSpec space = memory.Space(i);
            writer.Number(space.Id); writer.Integer(space.AddressBits); writer.Integer(space.PageShift);
        }
        writer.Integer(region.Accesses.Length);
        foreach (MemoryAccess access in region.Accesses)
        {
            writer.Number(access.Space); writer.Integer(access.Bytes); writer.Integer(access.Alignment);
            writer.Flag(access.BigEndian); writer.Flag(access.Signed);
            writer.Integer(access.ReadService); writer.Integer(access.WriteService);
        }
        writer.Integer(region.Exits.Length);
        foreach (ExitMap map in region.Exits)
        {
            Location(map.Location); writer.Flag(map.EffectCommitted);
            writer.Integer(map.Bindings.Length);
            foreach (StateBinding binding in map.Bindings) { writer.Integer(binding.Field); Value(binding.Value); }
            writer.Integer(map.LocationValues.Length);
            foreach (LocationBinding binding in map.LocationValues)
            { writer.Number((byte)binding.Field); Value(binding.Value); }
        }
        writer.Integer(region.Calls.Length);
        foreach (ServiceCallSite call in region.Calls)
        {
            writer.Integer(call.Service); writer.Integer(call.FaultExitMap); writer.Integer(call.SuccessExitMap);
            writer.Integer(call.Arguments.Length);
            foreach (Value argument in call.Arguments) Value(argument);
        }
        writer.Integer(services.Count);
        for (int i = 0; i < services.Count; i++)
        {
            ServiceDefinition service = services.Get(i);
            writer.Integer(service.Id); writer.Number(unchecked((ulong)(nuint)service.Address));
            writer.Flag(service.Result.HasValue);
            if (service.Result is { } result) writer.Number((byte)result);
            writer.Flag(service.WithContext); writer.Integer(service.Parameters.Length);
            foreach (DataType parameter in service.Parameters) writer.Number((byte)parameter);
            Fields(service.Effects.Reads); Fields(service.Effects.Writes);
            writer.Number((byte)service.Effects.Memory); writer.Number((byte)service.Effects.Timing);
            writer.Flag(service.Effects.MayExit); writer.Flag(service.Effects.ChangesFloatingEnvironment);
        }
        writer.Integer(region.Blocks.Length);
        foreach (IrBlock block in region.Blocks)
        {
            writer.Integer(block.Id); writer.Integer(block.Phis.Length);
            foreach (Phi phi in block.Phis)
            {
                Value(phi.Result); writer.Integer(phi.Inputs.Length);
                foreach (PhiInput input in phi.Inputs) { writer.Integer(input.Predecessor); Value(input.Value); }
            }
            writer.Integer(block.Instructions.Length);
            foreach (IrInstruction instruction in block.Instructions)
            {
                writer.Number((byte)instruction.Op); Value(instruction.Result);
                Value(instruction.A); Value(instruction.B); Value(instruction.C);
                writer.Number(instruction.Immediate); writer.Number(instruction.High); writer.Integer(instruction.Auxiliary);
            }
            Terminal end = block.Terminal;
            writer.Number((byte)end.Kind); writer.Integer(end.Taken); writer.Integer(end.NotTaken);
            Value(end.Condition); writer.Number((uint)end.Reason); writer.Integer(end.ExitMap);
        }
        return writer.Finish();

        void Value(Value value) { writer.Integer(value.Id); writer.Number((byte)value.Type); }
        void Location(TranslationLocation location)
        {
            writer.Number(location.Pc); writer.Number(location.Mode); writer.Number(location.Variant);
            writer.Number(location.MemoryView); writer.Number(location.Continuation);
        }
        void Fields(FieldSet fields)
        {
            writer.Flag(fields.All); writer.Integer(fields.Fields.Length);
            foreach (int field in fields.Fields) writer.Integer(field);
        }
    }
    internal sealed class PublishedImage : IDisposable
    {
        private CodeArena.CodeAllocation? _allocation;
        private readonly nint _address;
        internal int SpillBytes { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref _allocation) is null, this);
                return _address;
            }
        }
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout)
        {
            _address = allocation.EntryAddress;
            _allocation = allocation;
            SpillBytes = spillBytes;
            Layout = layout;
        }
        public void Dispose()
            => Interlocked.Exchange(ref _allocation, null)?.Retire();
    }

    internal static PublishedImage PublishImage(CodeArena.ArenaOwner owner,
        NativeImage image, int spillBytes, ServiceSet? services)
    {
        if (image.Layout.Target != HostTarget.Current || spillBytes < 0)
            throw Errors.Create(ErrorCode.Target);
        HostTarget target = image.Layout.Target;
        bool windows = target.System == HostSystem.Windows;
        bool registrationRequired = !windows || target.Architecture != HostArchitecture.X86;
        byte[] unwind = !windows ? [] : target.Architecture switch
        {
            HostArchitecture.X64 => WindowsUnwind.EncodeX64(image),
            HostArchitecture.Arm64 => WindowsArmUnwind.Encode(image),
            HostArchitecture.X86 => [],
            _ => throw Errors.Create(ErrorCode.Target)
        };
        int unwindOffset = HostAbi.Align(image.Bytes, UnwindEncoding.RecordAlignment);
        int bytes = unwind.Length != 0 ? checked(unwindOffset + unwind.Length) : image.Bytes;
        CodeArena.CodeAllocation allocation = owner.Allocate(bytes);
        try
        {
            allocation.ReserveResources((services is null ? 0 : 1) + (registrationRequired ? 1 : 0));
            if (services is not null)
            {
                ServiceSet.ServiceLease? lease = services.Retain();
                try { allocation.AttachResource(lease); lease = null; }
                finally { lease?.Dispose(); }
            }
            byte[] generated = image.Finish(allocation.Address);
            if (generated.Length != image.Bytes) throw Errors.Create(ErrorCode.Code);
            byte[] published;
            if (unwind.Length != 0)
            {
                published = new byte[bytes];
                generated.CopyTo(published, 0);
                unwind.CopyTo(published, unwindOffset);
            }
            else published = generated;
            allocation.Publish(published);
            IDisposable? registration = !registrationRequired ? null
                : !windows ? new DwarfUnwind.Registration(DwarfUnwind.Encode(image, (nuint)allocation.Address))
                : target.Architecture == HostArchitecture.X64
                    ? WindowsUnwind.Registration.RegisterX64(allocation.Address, image.Bytes, unwindOffset)
                    : new WindowsArmUnwind.Registration(allocation.Address, image.Bytes, unwindOffset);
            try
            {
                if (registration is not null) allocation.AttachResource(registration);
                registration = null;
            }
            finally { registration?.Dispose(); }
            allocation.SealResources();
            return new PublishedImage(allocation, spillBytes, image.Layout);
        }
        catch (Exception error)
        {
            try { allocation.Retire(); }
            catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
            throw;
        }
    }

    internal sealed class SharedCodeCache
    {
        internal sealed class Entry(CodeFingerprint fingerprint, PublishedImage code)
        {
            internal readonly CodeFingerprint Fingerprint = fingerprint;
            internal readonly PublishedImage Code = code;
            internal int References = 1;
        }
        private readonly object Gate = new();
        private readonly Dictionary<CodeFingerprint, Entry> Entries = [];

        internal CodeLease Acquire(CodeFingerprint fingerprint, Func<PublishedImage> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
                if (Entries.TryGetValue(fingerprint, out Entry? cached)) return Retain(cached);

            // Compilation, platform registration and losing-image disposal run outside Gate.
            PublishedImage? candidate = factory();
            CodeLease? result = null;
            try
            {
                lock (Gate)
                {
                    if (Entries.TryGetValue(fingerprint, out Entry? cached)) result = Retain(cached);
                    else
                    {
                        var entry = new Entry(fingerprint, candidate);
                        result = new CodeLease(this, entry);
                        Entries.Add(fingerprint, entry);
                        result.Commit();
                        candidate = null;
                    }
                }
                candidate?.Dispose(); candidate = null;
                return result;
            }
            catch (Exception error)
            {
                Exception failure = error;
                try { result?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                try { candidate?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                throw Errors.Wrap(failure);
            }
        }
        private CodeLease Retain(Entry entry)
        {
            int references = checked(entry.References + 1);
            var lease = new CodeLease(this, entry);
            entry.References = references;
            lease.Commit();
            return lease;
        }

        private void Release(Entry entry)
        {
            lock (Gate)
            {
                if (!Entries.TryGetValue(entry.Fingerprint, out Entry? current) || !ReferenceEquals(current, entry))
                    throw Errors.Create(ErrorCode.Code);
                if (--entry.References != 0) return;
                Entries.Remove(entry.Fingerprint);
            }
            entry.Code.Dispose();
        }

        internal sealed class CodeLease : IDisposable
        {
            private Entry? _entry;
            private bool _committed;
            private readonly SharedCodeCache _cache;
            internal CodeLease(SharedCodeCache cache, Entry entry)
            {
                _cache = cache;
                _entry = entry;
            }
            internal void Commit() => _committed = true;
            internal PublishedImage Code => Volatile.Read(ref _entry)?.Code
                ?? throw new ObjectDisposedException(nameof(CodeLease));
            ~CodeLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose()
            {
                ReleaseOnce();
                GC.SuppressFinalize(this);
            }
            private void ReleaseOnce()
            {
                Entry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null && _committed) _cache.Release(entry);
            }
        }
    }

}

```

### Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

#### Code remplacé complet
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

#### Nouveau code complet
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
        private readonly SharedCodeCache _codeCache = new();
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
                _entry = _codeCache.Acquire(Fingerprint(CacheImageKind.Entry, _layout),
                    () => backend.Publish(arena, _entryFrame, 0, null));
                _missing = _codeCache.Acquire(Fingerprint(CacheImageKind.MissingCode, _layout),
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
            SharedCodeCache.CodeLease? lease = _codeCache.Acquire(key, () =>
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


### Validation simultanée de la correction 16/32 Mio

Test Debug dynarec réussi dans un seul build et un seul processus (PID 53880), avec une seule DLL Chips corrigée. Chevauchement mesuré : 30.001 secondes. Les objets arènes et caches sont distincts par référence. Les deux états de jeu existants sont restaurés et les deux machines produisent des trames et exécutent du code natif.

BBC : thread 4, arène 33554432 octets, 1246 trames terminées, activité native 16182941
SMS : thread 5, arène 16777216 octets, 1270 trames terminées, activité native 21765804

Résultats autonomes avant/après : artifacts/Tests_Machines/Concurrent/Results/Concurrent.Debug.Dynarec.Before.json et Concurrent.Debug.Dynarec.After.json. Builds Chips et banc commun sans erreur ni avertissement. Cette validation porte sur le conflit 16/32 Mio ; elle ne valide pas encore l’isolation de toutes les autres machines.

### Pourquoi ForwardLocals répète-t-il les mêmes comparaisons de champs ?

Relevé EventPipe de 15 s, Debug dynarec Dreamcast, thread d’émulation : installation 88,99 % inclusifs ; ForwardLocals 58,24 % inclusifs. Ce sont des temps échantillonnés de pile, non des comptes exacts d’appels. Observe et Invalidate parcourent tous les champs à chaque champ lu/écrit ; les effets explicites des services relancent ce parcours pour chaque champ déclaré. Les intersections de champs sont immuables pendant la passe. Elles sont désormais mémorisées à leur première utilisation pour la région, puis réutilisées. Les alias I32/F32/I64/F64 qui se chevauchent restent invalidés exactement comme avant. Aucun choix de puce ou de machine n’est ajouté à Common.

### Mémoriser les intersections de champs pendant ForwardLocals

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
            var rewritten = new IrInstruction[source.Blocks.Length][];
~~~

Nouveau code :
~~~csharp
            var fieldOverlaps = new int[source.Fields.Length][];
            var rewritten = new IrInstruction[source.Blocks.Length][];
~~~

### Réutiliser les intersections pour Observe

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
                    StateField observed = source.Fields[field];
                    for (int f = 0; f < stores.Length; f++)
                        if (Overlap(observed, source.Fields[f])) stores[f] = Limits.NoIndex;
~~~

Nouveau code :
~~~csharp
                    foreach (int f in OverlappingFields(field))
                        stores[f] = Limits.NoIndex;
~~~

### Réutiliser les intersections pour Invalidate

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
                    StateField written = source.Fields[field];
                    for (int f = 0; f < state.Length; f++)
                        if (Overlap(written, source.Fields[f]))
                        { state[f] = Value.None; stores[f] = Limits.NoIndex; }
~~~

Nouveau code :
~~~csharp
                    foreach (int f in OverlappingFields(field))
                    { state[f] = Value.None; stores[f] = Limits.NoIndex; }
~~~

### Calculer chaque liste d’intersections une seule fois par région

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
            Value Resolve(Value value)
            {
                if (value.IsNone) return value;
                while (aliases[value.Id] != value) value = aliases[value.Id];
                return value;
            }

~~~

Nouveau code :
~~~csharp
            Value Resolve(Value value)
            {
                if (value.IsNone) return value;
                while (aliases[value.Id] != value) value = aliases[value.Id];
                return value;
            }

            int[] OverlappingFields(int field)
            {
                if (fieldOverlaps[field] is { } cached) return cached;
                var matches = new List<int>();
                StateField selected = source.Fields[field];
                for (int candidate = 0; candidate < source.Fields.Length; candidate++)
                    if (Overlap(selected, source.Fields[candidate])) matches.Add(candidate);
                return fieldOverlaps[field] = matches.ToArray();
            }

~~~

### Lire et effacer le statut flottant sans service géré

Ajout générique autorisé explicitement par l’utilisateur. ReadFloatingStatus retourne I32 : Invalid=1, DivideByZero=2, Overflow=4, Underflow=8, Inexact=16, InputDenormal=32. ClearFloatingStatus efface uniquement ces drapeaux dans l’environnement flottant invité actif. Les masques d’exceptions, arrondis, DAZ/FTZ, FPCR et les autres bits de FPSR restent conservés. Les deux opérations requièrent un runtime configuré pour un environnement flottant invité. Elles ne sont ni fusionnées, ni propagées comme des expressions pures ; l’ordre avec les opérations flottantes reste celui de l’IR. Aucun callback et aucune règle SH-4 dans Common.

### Ajouter les opérations et les bits portables du statut flottant

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Enums/Dynarec.Enums.cs`

Code remplacé :
~~~csharp
        FloatMultiplyAdd
    }
~~~

Nouveau code :
~~~csharp
        FloatMultiplyAdd,
        ReadFloatingStatus, ClearFloatingStatus
    }

    [Flags]
    internal enum FloatingStatus : uint
    {
        None = 0, Invalid = 1, DivideByZero = 2, Overflow = 4,
        Underflow = 8, Inexact = 16, InputDenormal = 32
    }
~~~

### Séparer les masques de statut des paramètres de contrôle flottant

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Floating.Constants.cs`

Code remplacé :
~~~csharp
        internal const uint MxcsrDefault = 0x1F80;
~~~

Nouveau code :
~~~csharp
        internal const uint MxcsrDefault = 0x1F80;
        internal const uint MxcsrStatusMask = 0x3F;
        internal const int MxcsrPrimaryStatusMask = 0x3C;
        internal const int MxcsrInputDenormal = 0x02;
        internal const byte MxcsrPrimaryStatusShift = 1, MxcsrDenormalStatusShift = 4;
        internal const uint ArmStatusMask = 0x9F, ArmPrimaryStatusMask = 0x1F;
        internal const uint ArmInputDenormal = 0x80;
        internal const int ArmDenormalStatusShift = 2;
~~~

### Vérifier les opérandes des opérations de statut flottant

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
                        case IrOp.Service:
                            Require(a.IsNone && b.IsNone && c.IsNone);
~~~

Nouveau code :
~~~csharp
                        case IrOp.ReadFloatingStatus:
                            Require(!r.IsNone && r.Type == DataType.I32 &&
                                a.IsNone && b.IsNone && c.IsNone);
                            break;
                        case IrOp.ClearFloatingStatus:
                            Require(r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Service:
                            Require(a.IsNone && b.IsNone && c.IsNone);
~~~

### Émettre STMXCSR/AND/LDMXCSR et normaliser les drapeaux pour x64 et x86

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Intel.cs`

Code remplacé :
~~~csharp
        internal void FloatingControl(bool load, int address, int displacement)
        {
            Register(address);
            int group = load ? IntelEncoding.LoadMxcsrGroup : IntelEncoding.StoreMxcsrGroup;
            Prefix(false, group, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.FloatingControl);
            MemoryOperand(group, address, displacement);
        }

~~~

Nouveau code :
~~~csharp
        internal void FloatingControl(bool load, int address, int displacement)
        {
            Register(address);
            int group = load ? IntelEncoding.LoadMxcsrGroup : IntelEncoding.StoreMxcsrGroup;
            Prefix(false, group, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.FloatingControl);
            MemoryOperand(group, address, displacement);
        }

        internal void ReadFloatingStatus(int context, int destination)
        {
            FloatingControl(false, context, ContextOffsets.GuestMxcsr);
            Load(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, FloatingEncoding.MxcsrPrimaryStatusMask, false);
            ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, FloatingEncoding.MxcsrPrimaryStatusShift, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Count, (int)FloatingStatus.Invalid, false);
            Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
            Load(IntelRegisters.Count, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Count, FloatingEncoding.MxcsrInputDenormal, false);
            ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Count, FloatingEncoding.MxcsrDenormalStatusShift, false);
            Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
            if (destination != IntelRegisters.Accumulator)
                Move(destination, IntelRegisters.Accumulator, false);
        }

        internal void ClearFloatingStatus(int context)
        {
            FloatingControl(false, context, ContextOffsets.GuestMxcsr);
            Load(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, unchecked((int)~FloatingEncoding.MxcsrStatusMask), false);
            Store(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint));
            FloatingControl(true, context, ContextOffsets.GuestMxcsr);
        }

~~~

### Raccorder les opérations de statut au backend X64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
    internal sealed class X64ValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal IntelAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal X64ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length];
            _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id], Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value result, int source, bool normalize = true)
        {
            ValueLocation destination = _allocation[result];
            if (destination.IsSpilled)
            {
                // A narrow store performs truncation without changing a live source.
                _assembler.Store(source, _layout.Spills, destination.SpillOffset, Bytes(result.Type));
                return;
            }
            if (destination.Register != source)
                _assembler.Move(destination.Register, source, Wide(result));
            if (normalize && Bytes(result.Type) < sizeof(uint))
                _assembler.ArithmeticImmediate(IrOp.And, destination.Register,
                    checked((1 << (Bytes(result.Type) * Limits.ByteBits)) - 1), false);
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelRegisters.Accumulator : copy.Destination.Register;
            if (!copy.Constant.IsNone)
                source = ReadInteger(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.Load(scratch, _layout.Spills,
                    copy.Source.SpillOffset, Bytes(copy.Type), false, copy.Type == DataType.I64);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.Store(source, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
            else if (copy.Destination.Register != source)
                _assembler.Move(copy.Destination.Register, source, copy.Type == DataType.I64);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            Value result = instruction.Result;
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (result.IsNone || !Integer(result.Type)) return false;
            int target = Target(result);
            switch (instruction.Op)
            {
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.Load(target, _layout.State, field.Offset,
                        Bytes(field.Type), false, Wide(result));
                    WriteInteger(result, target, false);
                    return true;
                case IrOp.Copy:
                    WriteInteger(result, ReadInteger(instruction.A, IntelRegisters.Accumulator));
                    return true;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Binary(instruction);
                    return true;
                case IrOp.Not:
                case IrOp.Negate:
                    int unary = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (unary != target) _assembler.Move(target, unary, Wide(result));
                    _assembler.Unary(instruction.Op, target, Wide(result));
                    WriteInteger(result, target);
                    return true;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Shift(instruction);
                    return true;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Compare(instruction);
                    return true;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    int extended = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (instruction.Op == IrOp.Truncate)
                    {
                        if (result.Type == DataType.I32)
                        {
                            // Also clear the high half when source and destination
                            // share a physical register after an I64-to-I32 truncate.
                            _assembler.Move(target, extended, false);
                            WriteInteger(result, target, false);
                        }
                        else WriteInteger(result, extended);
                    }
                    else
                    {
                        _assembler.ExtendRegister(target, extended, Bytes(instruction.A.Type),
                            instruction.Op == IrOp.SignExtend, Wide(result));
                        WriteInteger(result, target);
                    }
                    return true;
                case IrOp.Select:
                    Select(instruction);
                    return true;
                default:
                    return false;
            }
        }

        private void Binary(IrInstruction instruction)
        {
            Value result = instruction.Result;
            bool wide = Wide(result);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            int destination = Target(result);
            bool commutative = instruction.Op != IrOp.Subtract;
            if (destination == right && destination != left)
            {
                if (commutative) (left, right) = (right, left);
                else destination = IntelRegisters.Accumulator;
            }
            if (destination != left) _assembler.Move(destination, left, wide);
            if (instruction.Op == IrOp.Multiply) _assembler.Multiply(destination, right, wide);
            else _assembler.Arithmetic(instruction.Op, destination, right, wide);
            WriteInteger(result, destination);
        }

        private void Shift(IrInstruction instruction)
        {
            int bytes = Bytes(instruction.Result.Type);
            int mask = checked(bytes * Limits.ByteBits - 1);
            byte? immediate = null;
            if (_constant[instruction.B.Id]) immediate = (byte)(_low[instruction.B.Id] & (uint)mask);
            else
            {
                int count = ReadInteger(instruction.B, IntelRegisters.Count);
                if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, mask, false);
            }
            int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int destination = Target(instruction.Result);
            if (source != destination) _assembler.Move(destination, source, Wide(instruction.Result));
            if (bytes < sizeof(uint))
                _assembler.ShiftNarrow(instruction.Op, destination, bytes, immediate);
            else if (immediate is { } count)
                _assembler.ShiftImmediate(instruction.Op, destination, count, Wide(instruction.Result));
            else _assembler.ShiftCl(instruction.Op, destination, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private void Compare(IrInstruction instruction)
        {
            bool signed = instruction.Op == IrOp.LessSigned;
            bool wide = Wide(instruction.A);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            if (signed && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.ExtendRegister(IntelRegisters.Accumulator, left, Bytes(instruction.A.Type), true, false);
                left = IntelRegisters.Accumulator;
                _assembler.ExtendRegister(IntelRegisters.Count, right, Bytes(instruction.B.Type), true, false);
                right = IntelRegisters.Count;
            }
            _assembler.Compare(left, right, wide);
            byte condition = instruction.Op switch
            {
                IrOp.Equal => IntelEncoding.EqualCondition,
                IrOp.LessSigned => IntelEncoding.LessCondition,
                _ => IntelEncoding.BelowCondition
            };
            int destination = Target(instruction.Result);
            _assembler.SetCondition(condition, destination);
            WriteInteger(instruction.Result, destination, false);
        }

        private void Select(IrInstruction instruction)
        {
            int destination = Target(instruction.Result);
            int condition = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            _assembler.Test(condition, condition, false);
            int whenTrue = ReadInteger(instruction.B, IntelRegisters.Count);
            if (whenTrue == destination)
            {
                _assembler.Move(IntelRegisters.Count, whenTrue, Wide(instruction.Result));
                whenTrue = IntelRegisters.Count;
            }
            int whenFalse = ReadInteger(instruction.C, IntelRegisters.Accumulator);
            if (destination != whenFalse) _assembler.Move(destination, whenFalse, Wide(instruction.Result));
            _assembler.ConditionalMove(IntelEncoding.NotEqualCondition, destination, whenTrue, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private int Target(Value value)
        {
            ValueLocation location = _allocation[value];
            return location.IsSpilled ? IntelRegisters.Accumulator : location.Register;
        }
        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type)
            => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
    }


~~~

Nouveau code :
~~~csharp
    internal sealed class X64ValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal IntelAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal X64ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length];
            _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id], Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value result, int source, bool normalize = true)
        {
            ValueLocation destination = _allocation[result];
            if (destination.IsSpilled)
            {
                // A narrow store performs truncation without changing a live source.
                _assembler.Store(source, _layout.Spills, destination.SpillOffset, Bytes(result.Type));
                return;
            }
            if (destination.Register != source)
                _assembler.Move(destination.Register, source, Wide(result));
            if (normalize && Bytes(result.Type) < sizeof(uint))
                _assembler.ArithmeticImmediate(IrOp.And, destination.Register,
                    checked((1 << (Bytes(result.Type) * Limits.ByteBits)) - 1), false);
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelRegisters.Accumulator : copy.Destination.Register;
            if (!copy.Constant.IsNone)
                source = ReadInteger(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.Load(scratch, _layout.Spills,
                    copy.Source.SpillOffset, Bytes(copy.Type), false, copy.Type == DataType.I64);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.Store(source, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
            else if (copy.Destination.Register != source)
                _assembler.Move(copy.Destination.Register, source, copy.Type == DataType.I64);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            Value result = instruction.Result;
            if (instruction.Op == IrOp.ClearFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ClearFloatingStatus(_layout.Context);
                return true;
            }
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (result.IsNone || !Integer(result.Type)) return false;
            int target = Target(result);
            switch (instruction.Op)
            {
                case IrOp.ReadFloatingStatus:
                    if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                    _assembler.ReadFloatingStatus(_layout.Context, IntelRegisters.Accumulator);
                    WriteInteger(result, IntelRegisters.Accumulator, false);
                    return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.Load(target, _layout.State, field.Offset,
                        Bytes(field.Type), false, Wide(result));
                    WriteInteger(result, target, false);
                    return true;
                case IrOp.Copy:
                    WriteInteger(result, ReadInteger(instruction.A, IntelRegisters.Accumulator));
                    return true;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Binary(instruction);
                    return true;
                case IrOp.Not:
                case IrOp.Negate:
                    int unary = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (unary != target) _assembler.Move(target, unary, Wide(result));
                    _assembler.Unary(instruction.Op, target, Wide(result));
                    WriteInteger(result, target);
                    return true;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Shift(instruction);
                    return true;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Compare(instruction);
                    return true;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    int extended = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (instruction.Op == IrOp.Truncate)
                    {
                        if (result.Type == DataType.I32)
                        {
                            // Also clear the high half when source and destination
                            // share a physical register after an I64-to-I32 truncate.
                            _assembler.Move(target, extended, false);
                            WriteInteger(result, target, false);
                        }
                        else WriteInteger(result, extended);
                    }
                    else
                    {
                        _assembler.ExtendRegister(target, extended, Bytes(instruction.A.Type),
                            instruction.Op == IrOp.SignExtend, Wide(result));
                        WriteInteger(result, target);
                    }
                    return true;
                case IrOp.Select:
                    Select(instruction);
                    return true;
                default:
                    return false;
            }
        }

        private void Binary(IrInstruction instruction)
        {
            Value result = instruction.Result;
            bool wide = Wide(result);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            int destination = Target(result);
            bool commutative = instruction.Op != IrOp.Subtract;
            if (destination == right && destination != left)
            {
                if (commutative) (left, right) = (right, left);
                else destination = IntelRegisters.Accumulator;
            }
            if (destination != left) _assembler.Move(destination, left, wide);
            if (instruction.Op == IrOp.Multiply) _assembler.Multiply(destination, right, wide);
            else _assembler.Arithmetic(instruction.Op, destination, right, wide);
            WriteInteger(result, destination);
        }

        private void Shift(IrInstruction instruction)
        {
            int bytes = Bytes(instruction.Result.Type);
            int mask = checked(bytes * Limits.ByteBits - 1);
            byte? immediate = null;
            if (_constant[instruction.B.Id]) immediate = (byte)(_low[instruction.B.Id] & (uint)mask);
            else
            {
                int count = ReadInteger(instruction.B, IntelRegisters.Count);
                if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, mask, false);
            }
            int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int destination = Target(instruction.Result);
            if (source != destination) _assembler.Move(destination, source, Wide(instruction.Result));
            if (bytes < sizeof(uint))
                _assembler.ShiftNarrow(instruction.Op, destination, bytes, immediate);
            else if (immediate is { } count)
                _assembler.ShiftImmediate(instruction.Op, destination, count, Wide(instruction.Result));
            else _assembler.ShiftCl(instruction.Op, destination, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private void Compare(IrInstruction instruction)
        {
            bool signed = instruction.Op == IrOp.LessSigned;
            bool wide = Wide(instruction.A);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            if (signed && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.ExtendRegister(IntelRegisters.Accumulator, left, Bytes(instruction.A.Type), true, false);
                left = IntelRegisters.Accumulator;
                _assembler.ExtendRegister(IntelRegisters.Count, right, Bytes(instruction.B.Type), true, false);
                right = IntelRegisters.Count;
            }
            _assembler.Compare(left, right, wide);
            byte condition = instruction.Op switch
            {
                IrOp.Equal => IntelEncoding.EqualCondition,
                IrOp.LessSigned => IntelEncoding.LessCondition,
                _ => IntelEncoding.BelowCondition
            };
            int destination = Target(instruction.Result);
            _assembler.SetCondition(condition, destination);
            WriteInteger(instruction.Result, destination, false);
        }

        private void Select(IrInstruction instruction)
        {
            int destination = Target(instruction.Result);
            int condition = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            _assembler.Test(condition, condition, false);
            int whenTrue = ReadInteger(instruction.B, IntelRegisters.Count);
            if (whenTrue == destination)
            {
                _assembler.Move(IntelRegisters.Count, whenTrue, Wide(instruction.Result));
                whenTrue = IntelRegisters.Count;
            }
            int whenFalse = ReadInteger(instruction.C, IntelRegisters.Accumulator);
            if (destination != whenFalse) _assembler.Move(destination, whenFalse, Wide(instruction.Result));
            _assembler.ConditionalMove(IntelEncoding.NotEqualCondition, destination, whenTrue, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private int Target(Value value)
        {
            ValueLocation location = _allocation[value];
            return location.IsSpilled ? IntelRegisters.Accumulator : location.Register;
        }
        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type)
            => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
    }


~~~

### Raccorder les opérations de statut au backend X86

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

Code remplacé :
~~~csharp
    internal sealed class X86ValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal IntelAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;
        internal X86WideEmitter WideValues { get; }

        internal X86ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler, int temporary)
        {
            if (layout.Target.Architecture != HostArchitecture.X86)
                throw Errors.Create(ErrorCode.Target);
            if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length];
            _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
            WideValues = new X86WideEmitter(region, layout, allocation, assembler,
                ReadInteger, (result, register) => WriteInteger(result, register), temporary);
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id], Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value result, int source, bool normalize = true)
        {
            ValueLocation destination = _allocation[result];
            if (destination.IsSpilled)
            {
                // A narrow store performs truncation without changing a live source.
                _assembler.Store(source, _layout.Spills, destination.SpillOffset, Bytes(result.Type));
                return;
            }
            if (destination.Register != source)
                _assembler.Move(destination.Register, source, Wide(result));
            if (normalize && Bytes(result.Type) < sizeof(uint))
                _assembler.ArithmeticImmediate(IrOp.And, destination.Register,
                    checked((1 << (Bytes(result.Type) * Limits.ByteBits)) - 1), false);
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (copy.Type == DataType.I64) { WideValues.Copy(copy); return; }
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelRegisters.Accumulator : copy.Destination.Register;
            if (!copy.Constant.IsNone)
                source = ReadInteger(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.Load(scratch, _layout.Spills,
                    copy.Source.SpillOffset, Bytes(copy.Type), false, copy.Type == DataType.I64);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.Store(source, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
            else if (copy.Destination.Register != source)
                _assembler.Move(copy.Destination.Register, source, copy.Type == DataType.I64);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (WideValues.TryEmit(instruction)) return true;
            Value result = instruction.Result;
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (result.IsNone || !Integer(result.Type)) return false;
            int target = Target(result);
            switch (instruction.Op)
            {
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.Load(target, _layout.State, field.Offset,
                        Bytes(field.Type), false, Wide(result));
                    WriteInteger(result, target, false);
                    return true;
                case IrOp.Copy:
                    WriteInteger(result, ReadInteger(instruction.A, IntelRegisters.Accumulator));
                    return true;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Binary(instruction);
                    return true;
                case IrOp.Not:
                case IrOp.Negate:
                    int unary = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (unary != target) _assembler.Move(target, unary, Wide(result));
                    _assembler.Unary(instruction.Op, target, Wide(result));
                    WriteInteger(result, target);
                    return true;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Shift(instruction);
                    return true;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Compare(instruction);
                    return true;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    int extended = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (instruction.Op == IrOp.Truncate)
                    {
                        if (result.Type == DataType.I32)
                        {
                            // Also clear the high half when source and destination
                            // share a physical register after an I64-to-I32 truncate.
                            _assembler.Move(target, extended, false);
                            WriteInteger(result, target, false);
                        }
                        else WriteInteger(result, extended);
                    }
                    else
                    {
                        _assembler.ExtendRegister(target, extended, Bytes(instruction.A.Type),
                            instruction.Op == IrOp.SignExtend, Wide(result));
                        WriteInteger(result, target);
                    }
                    return true;
                case IrOp.Select:
                    Select(instruction);
                    return true;
                default:
                    return false;
            }
        }

        private void Binary(IrInstruction instruction)
        {
            Value result = instruction.Result;
            bool wide = Wide(result);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            int destination = Target(result);
            bool commutative = instruction.Op != IrOp.Subtract;
            if (destination == right && destination != left)
            {
                if (commutative) (left, right) = (right, left);
                else destination = IntelRegisters.Accumulator;
            }
            if (destination != left) _assembler.Move(destination, left, wide);
            if (instruction.Op == IrOp.Multiply) _assembler.Multiply(destination, right, wide);
            else _assembler.Arithmetic(instruction.Op, destination, right, wide);
            WriteInteger(result, destination);
        }

        private void Shift(IrInstruction instruction)
        {
            int bytes = Bytes(instruction.Result.Type);
            int mask = checked(bytes * Limits.ByteBits - 1);
            byte? immediate = null;
            if (_constant[instruction.B.Id]) immediate = (byte)(_low[instruction.B.Id] & (uint)mask);
            else
            {
                if (instruction.B.Type == DataType.I64) WideValues.Part(instruction.B, false, IntelRegisters.Count);
                else
                {
                    int count = ReadInteger(instruction.B, IntelRegisters.Count);
                    if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                }
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, mask, false);
            }
            int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int destination = Target(instruction.Result);
            if (source != destination) _assembler.Move(destination, source, Wide(instruction.Result));
            if (bytes < sizeof(uint))
                _assembler.ShiftNarrow(instruction.Op, destination, bytes, immediate);
            else if (immediate is { } count)
                _assembler.ShiftImmediate(instruction.Op, destination, count, Wide(instruction.Result));
            else _assembler.ShiftCl(instruction.Op, destination, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private void Compare(IrInstruction instruction)
        {
            bool signed = instruction.Op == IrOp.LessSigned;
            bool wide = Wide(instruction.A);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            if (signed && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.ExtendRegister(IntelRegisters.Accumulator, left, Bytes(instruction.A.Type), true, false);
                left = IntelRegisters.Accumulator;
                _assembler.ExtendRegister(IntelRegisters.Count, right, Bytes(instruction.B.Type), true, false);
                right = IntelRegisters.Count;
            }
            _assembler.Compare(left, right, wide);
            byte condition = instruction.Op switch
            {
                IrOp.Equal => IntelEncoding.EqualCondition,
                IrOp.LessSigned => IntelEncoding.LessCondition,
                _ => IntelEncoding.BelowCondition
            };
            int destination = Target(instruction.Result);
            _assembler.SetCondition(condition, destination);
            WriteInteger(instruction.Result, destination, false);
        }

        private void Select(IrInstruction instruction)
        {
            int destination = Target(instruction.Result);
            int condition = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            _assembler.Test(condition, condition, false);
            int whenTrue = ReadInteger(instruction.B, IntelRegisters.Count);
            if (whenTrue == destination)
            {
                _assembler.Move(IntelRegisters.Count, whenTrue, Wide(instruction.Result));
                whenTrue = IntelRegisters.Count;
            }
            int whenFalse = ReadInteger(instruction.C, IntelRegisters.Accumulator);
            if (destination != whenFalse) _assembler.Move(destination, whenFalse, Wide(instruction.Result));
            _assembler.ConditionalMove(IntelEncoding.NotEqualCondition, destination, whenTrue, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private int Target(Value value)
        {
            ValueLocation location = _allocation[value];
            return location.IsSpilled ? IntelRegisters.Accumulator : location.Register;
        }
        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type)
            => type is DataType.I8 or DataType.I16 or DataType.I32;
    }


~~~

Nouveau code :
~~~csharp
    internal sealed class X86ValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal IntelAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;
        internal X86WideEmitter WideValues { get; }

        internal X86ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler, int temporary)
        {
            if (layout.Target.Architecture != HostArchitecture.X86)
                throw Errors.Create(ErrorCode.Target);
            if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length];
            _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
            WideValues = new X86WideEmitter(region, layout, allocation, assembler,
                ReadInteger, (result, register) => WriteInteger(result, register), temporary);
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id], Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value result, int source, bool normalize = true)
        {
            ValueLocation destination = _allocation[result];
            if (destination.IsSpilled)
            {
                // A narrow store performs truncation without changing a live source.
                _assembler.Store(source, _layout.Spills, destination.SpillOffset, Bytes(result.Type));
                return;
            }
            if (destination.Register != source)
                _assembler.Move(destination.Register, source, Wide(result));
            if (normalize && Bytes(result.Type) < sizeof(uint))
                _assembler.ArithmeticImmediate(IrOp.And, destination.Register,
                    checked((1 << (Bytes(result.Type) * Limits.ByteBits)) - 1), false);
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (copy.Type == DataType.I64) { WideValues.Copy(copy); return; }
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelRegisters.Accumulator : copy.Destination.Register;
            if (!copy.Constant.IsNone)
                source = ReadInteger(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.Load(scratch, _layout.Spills,
                    copy.Source.SpillOffset, Bytes(copy.Type), false, copy.Type == DataType.I64);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.Store(source, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
            else if (copy.Destination.Register != source)
                _assembler.Move(copy.Destination.Register, source, copy.Type == DataType.I64);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (WideValues.TryEmit(instruction)) return true;
            Value result = instruction.Result;
            if (instruction.Op == IrOp.ClearFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ClearFloatingStatus(_layout.Context);
                return true;
            }
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (result.IsNone || !Integer(result.Type)) return false;
            int target = Target(result);
            switch (instruction.Op)
            {
                case IrOp.ReadFloatingStatus:
                    if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                    _assembler.ReadFloatingStatus(_layout.Context, IntelRegisters.Accumulator);
                    WriteInteger(result, IntelRegisters.Accumulator, false);
                    return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.Load(target, _layout.State, field.Offset,
                        Bytes(field.Type), false, Wide(result));
                    WriteInteger(result, target, false);
                    return true;
                case IrOp.Copy:
                    WriteInteger(result, ReadInteger(instruction.A, IntelRegisters.Accumulator));
                    return true;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Binary(instruction);
                    return true;
                case IrOp.Not:
                case IrOp.Negate:
                    int unary = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (unary != target) _assembler.Move(target, unary, Wide(result));
                    _assembler.Unary(instruction.Op, target, Wide(result));
                    WriteInteger(result, target);
                    return true;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Shift(instruction);
                    return true;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Compare(instruction);
                    return true;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    int extended = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (instruction.Op == IrOp.Truncate)
                    {
                        if (result.Type == DataType.I32)
                        {
                            // Also clear the high half when source and destination
                            // share a physical register after an I64-to-I32 truncate.
                            _assembler.Move(target, extended, false);
                            WriteInteger(result, target, false);
                        }
                        else WriteInteger(result, extended);
                    }
                    else
                    {
                        _assembler.ExtendRegister(target, extended, Bytes(instruction.A.Type),
                            instruction.Op == IrOp.SignExtend, Wide(result));
                        WriteInteger(result, target);
                    }
                    return true;
                case IrOp.Select:
                    Select(instruction);
                    return true;
                default:
                    return false;
            }
        }

        private void Binary(IrInstruction instruction)
        {
            Value result = instruction.Result;
            bool wide = Wide(result);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            int destination = Target(result);
            bool commutative = instruction.Op != IrOp.Subtract;
            if (destination == right && destination != left)
            {
                if (commutative) (left, right) = (right, left);
                else destination = IntelRegisters.Accumulator;
            }
            if (destination != left) _assembler.Move(destination, left, wide);
            if (instruction.Op == IrOp.Multiply) _assembler.Multiply(destination, right, wide);
            else _assembler.Arithmetic(instruction.Op, destination, right, wide);
            WriteInteger(result, destination);
        }

        private void Shift(IrInstruction instruction)
        {
            int bytes = Bytes(instruction.Result.Type);
            int mask = checked(bytes * Limits.ByteBits - 1);
            byte? immediate = null;
            if (_constant[instruction.B.Id]) immediate = (byte)(_low[instruction.B.Id] & (uint)mask);
            else
            {
                if (instruction.B.Type == DataType.I64) WideValues.Part(instruction.B, false, IntelRegisters.Count);
                else
                {
                    int count = ReadInteger(instruction.B, IntelRegisters.Count);
                    if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                }
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, mask, false);
            }
            int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int destination = Target(instruction.Result);
            if (source != destination) _assembler.Move(destination, source, Wide(instruction.Result));
            if (bytes < sizeof(uint))
                _assembler.ShiftNarrow(instruction.Op, destination, bytes, immediate);
            else if (immediate is { } count)
                _assembler.ShiftImmediate(instruction.Op, destination, count, Wide(instruction.Result));
            else _assembler.ShiftCl(instruction.Op, destination, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private void Compare(IrInstruction instruction)
        {
            bool signed = instruction.Op == IrOp.LessSigned;
            bool wide = Wide(instruction.A);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            if (signed && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.ExtendRegister(IntelRegisters.Accumulator, left, Bytes(instruction.A.Type), true, false);
                left = IntelRegisters.Accumulator;
                _assembler.ExtendRegister(IntelRegisters.Count, right, Bytes(instruction.B.Type), true, false);
                right = IntelRegisters.Count;
            }
            _assembler.Compare(left, right, wide);
            byte condition = instruction.Op switch
            {
                IrOp.Equal => IntelEncoding.EqualCondition,
                IrOp.LessSigned => IntelEncoding.LessCondition,
                _ => IntelEncoding.BelowCondition
            };
            int destination = Target(instruction.Result);
            _assembler.SetCondition(condition, destination);
            WriteInteger(instruction.Result, destination, false);
        }

        private void Select(IrInstruction instruction)
        {
            int destination = Target(instruction.Result);
            int condition = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            _assembler.Test(condition, condition, false);
            int whenTrue = ReadInteger(instruction.B, IntelRegisters.Count);
            if (whenTrue == destination)
            {
                _assembler.Move(IntelRegisters.Count, whenTrue, Wide(instruction.Result));
                whenTrue = IntelRegisters.Count;
            }
            int whenFalse = ReadInteger(instruction.C, IntelRegisters.Accumulator);
            if (destination != whenFalse) _assembler.Move(destination, whenFalse, Wide(instruction.Result));
            _assembler.ConditionalMove(IntelEncoding.NotEqualCondition, destination, whenTrue, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private int Target(Value value)
        {
            ValueLocation location = _allocation[value];
            return location.IsSpilled ? IntelRegisters.Accumulator : location.Register;
        }
        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type)
            => type is DataType.I8 or DataType.I16 or DataType.I32;
    }


~~~

### Émettre MRS/MSR FPSR sans modifier FPCR sur ARM64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
        internal void FloatingControl(bool write, bool status, int register)
            => Code.UInt32((status
                ? (write ? ArmEncoding.WriteFpsr : ArmEncoding.ReadFpsr)
                : (write ? ArmEncoding.WriteFpcr : ArmEncoding.ReadFpcr)) | Register(register));

~~~

Nouveau code :
~~~csharp
        internal void FloatingControl(bool write, bool status, int register)
            => Code.UInt32((status
                ? (write ? ArmEncoding.WriteFpsr : ArmEncoding.ReadFpsr)
                : (write ? ArmEncoding.WriteFpcr : ArmEncoding.ReadFpcr)) | Register(register));

        internal void ReadFloatingStatus(int context, int destination)
        {
            FloatingControl(false, true, ArmEncoding.Scratch);
            Store(ArmEncoding.Scratch, context, ContextOffsets.GuestFpsr, sizeof(ulong));
            Move(ArmEncoding.SecondScratch, ArmEncoding.Scratch, false);
            MoveImmediate(ArmEncoding.ThirdScratch, FloatingEncoding.ArmPrimaryStatusMask, false);
            Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            MoveImmediate(ArmEncoding.ThirdScratch, FloatingEncoding.ArmInputDenormal, false);
            Arithmetic(IrOp.And, ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, false);
            ShiftImmediate(IrOp.ShiftRight, ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, FloatingEncoding.ArmDenormalStatusShift, false);
            Arithmetic(IrOp.Or, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            if (destination != ArmEncoding.Scratch)
                Move(destination, ArmEncoding.Scratch, false);
        }

        internal void ClearFloatingStatus(int context)
        {
            FloatingControl(false, true, ArmEncoding.Scratch);
            MoveImmediate(ArmEncoding.SecondScratch, ~FloatingEncoding.ArmStatusMask, false);
            Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            Store(ArmEncoding.Scratch, context, ContextOffsets.GuestFpsr, sizeof(ulong));
            FloatingControl(true, true, ArmEncoding.Scratch);
        }

~~~

### Raccorder les opérations de statut au backend ARM64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
    internal sealed class ArmValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly ArmAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal ArmAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal ArmValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, ArmAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.Arm64 ||
                (allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length]; _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id] & Mask(value.Type), Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value value, int source)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            ValueLocation location = _allocation[value];
            if (location.IsSpilled)
            {
                _assembler.Store(source, _layout.Spills, location.SpillOffset, Bytes(value.Type));
                return;
            }
            if (Bytes(value.Type) < sizeof(uint))
                _assembler.Extend(location.Register, source, Bytes(value.Type), false, false);
            else _assembler.Move(location.Register, source, Wide(value));
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int target = copy.Destination.IsSpilled ? ArmEncoding.Scratch : copy.Destination.Register;
            if (!copy.Constant.IsNone)
            {
                int source = ReadInteger(copy.Constant, target);
                if (source != target) _assembler.Move(target, source, copy.Type == DataType.I64);
            }
            else if (copy.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, copy.Source.SpillOffset,
                    Bytes(copy.Type), false, copy.Type == DataType.I64);
            else if (target != copy.Source.Register)
                _assembler.Move(target, copy.Source.Register, copy.Type == DataType.I64);
            if (copy.Destination.IsSpilled)
                _assembler.Store(target, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (instruction.Result.IsNone || !Integer(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation destination = _allocation[result];
            int target = destination.IsSpilled ? ArmEncoding.Scratch : destination.Register;
            if (instruction.Op == IrOp.LoadState)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                _assembler.Load(target, _layout.State, field.Offset, Bytes(field.Type), false, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Copy or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.SignExtend)
                {
                    _assembler.Extend(target, source, Bytes(instruction.A.Type), true, Wide(result));
                    WriteInteger(result, target);
                }
                else WriteInteger(result, source);
                return true;
            }
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight)
            {
                EmitShift(instruction, target);
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                int condition = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Compare(condition, ArmEncoding.RegisterMask, Wide(instruction.A));
                int yes = ReadInteger(instruction.B, ArmEncoding.Scratch);
                int no = ReadInteger(instruction.C, ArmEncoding.SecondScratch);
                _assembler.Select(target, yes, no, ArmEncoding.NotEqualCondition, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Not or IrOp.Negate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.Not)
                {
                    _assembler.MoveImmediate(ArmEncoding.SecondScratch, Mask(result.Type), Wide(result));
                    _assembler.Arithmetic(IrOp.Xor, target, source, ArmEncoding.SecondScratch, Wide(result));
                }
                else _assembler.Arithmetic(IrOp.Subtract, target, ArmEncoding.RegisterMask, source, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is not (IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)) return false;
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
            {
                bool wide = Wide(instruction.A);
                if (instruction.Op == IrOp.LessSigned && Bytes(instruction.A.Type) < sizeof(uint))
                {
                    _assembler.Extend(ArmEncoding.Scratch, left, Bytes(instruction.A.Type), true, false);
                    _assembler.Extend(ArmEncoding.SecondScratch, right, Bytes(instruction.B.Type), true, false);
                    left = ArmEncoding.Scratch; right = ArmEncoding.SecondScratch;
                }
                _assembler.Compare(left, right, wide);
                _assembler.MoveImmediate(target, 1, false);
                byte condition = instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition
                    : instruction.Op == IrOp.LessSigned ? ArmEncoding.SignedLessCondition : ArmEncoding.BelowCondition;
                _assembler.Select(target, target, ArmEncoding.RegisterMask, condition, false);
            }
            else _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
            WriteInteger(result, target);
            return true;
        }

        private void EmitShift(IrInstruction instruction, int target)
        {
            int bits = Bytes(instruction.Result.Type) * Limits.ByteBits;
            bool wide = Wide(instruction.Result);
            bool known = IsConstant(instruction.B, out ulong count, out _);
            if (!known)
            {
                int source = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
                if (source != ArmEncoding.SecondScratch) _assembler.Move(ArmEncoding.SecondScratch, source, false);
            }
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            if (left != target) _assembler.Move(target, left, wide);
            if (instruction.Op == IrOp.ShiftArithmetic && bits < sizeof(uint) * Limits.ByteBits)
                _assembler.Extend(target, target, Bytes(instruction.A.Type), true, false);
            if (instruction.Op == IrOp.RotateRight && bits < sizeof(uint) * Limits.ByteBits)
                for (int step = bits; step < sizeof(uint) * Limits.ByteBits; step *= 2)
                {
                    _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch, target, step, false);
                    _assembler.Arithmetic(IrOp.Or, target, target, ArmEncoding.ThirdScratch, false);
                }
            if (known)
                _assembler.ShiftImmediate(instruction.Op, target, target, (int)(count & (ulong)(bits - 1)), wide);
            else
            {
                if (bits < sizeof(uint) * Limits.ByteBits)
                {
                    _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(bits - 1), false);
                    _assembler.Arithmetic(IrOp.And, ArmEncoding.SecondScratch,
                        ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, false);
                }
                _assembler.ShiftVariable(instruction.Op, target, target, ArmEncoding.SecondScratch, wide);
            }
        }

        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type) => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
        private static ulong Mask(DataType type)
            => type == DataType.I64 ? ulong.MaxValue : (1UL << (Bytes(type) * Limits.ByteBits)) - 1;
    }


~~~

Nouveau code :
~~~csharp
    internal sealed class ArmValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly ArmAssembler _assembler;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal ArmAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal ArmValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, ArmAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.Arm64 ||
                (allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length]; _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id] & Mask(value.Type), Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value value, int source)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            ValueLocation location = _allocation[value];
            if (location.IsSpilled)
            {
                _assembler.Store(source, _layout.Spills, location.SpillOffset, Bytes(value.Type));
                return;
            }
            if (Bytes(value.Type) < sizeof(uint))
                _assembler.Extend(location.Register, source, Bytes(value.Type), false, false);
            else _assembler.Move(location.Register, source, Wide(value));
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int target = copy.Destination.IsSpilled ? ArmEncoding.Scratch : copy.Destination.Register;
            if (!copy.Constant.IsNone)
            {
                int source = ReadInteger(copy.Constant, target);
                if (source != target) _assembler.Move(target, source, copy.Type == DataType.I64);
            }
            else if (copy.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, copy.Source.SpillOffset,
                    Bytes(copy.Type), false, copy.Type == DataType.I64);
            else if (target != copy.Source.Register)
                _assembler.Move(target, copy.Source.Register, copy.Type == DataType.I64);
            if (copy.Destination.IsSpilled)
                _assembler.Store(target, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.ClearFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ClearFloatingStatus(_layout.Context);
                return true;
            }
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
                return true;
            }
            if (instruction.Result.IsNone || !Integer(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation destination = _allocation[result];
            int target = destination.IsSpilled ? ArmEncoding.Scratch : destination.Register;
            if (instruction.Op == IrOp.ReadFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ReadFloatingStatus(_layout.Context, ArmEncoding.Scratch);
                WriteInteger(result, ArmEncoding.Scratch);
                return true;
            }
            if (instruction.Op == IrOp.LoadState)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                _assembler.Load(target, _layout.State, field.Offset, Bytes(field.Type), false, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Copy or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.SignExtend)
                {
                    _assembler.Extend(target, source, Bytes(instruction.A.Type), true, Wide(result));
                    WriteInteger(result, target);
                }
                else WriteInteger(result, source);
                return true;
            }
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight)
            {
                EmitShift(instruction, target);
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                int condition = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Compare(condition, ArmEncoding.RegisterMask, Wide(instruction.A));
                int yes = ReadInteger(instruction.B, ArmEncoding.Scratch);
                int no = ReadInteger(instruction.C, ArmEncoding.SecondScratch);
                _assembler.Select(target, yes, no, ArmEncoding.NotEqualCondition, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Not or IrOp.Negate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.Not)
                {
                    _assembler.MoveImmediate(ArmEncoding.SecondScratch, Mask(result.Type), Wide(result));
                    _assembler.Arithmetic(IrOp.Xor, target, source, ArmEncoding.SecondScratch, Wide(result));
                }
                else _assembler.Arithmetic(IrOp.Subtract, target, ArmEncoding.RegisterMask, source, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is not (IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)) return false;
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
            {
                bool wide = Wide(instruction.A);
                if (instruction.Op == IrOp.LessSigned && Bytes(instruction.A.Type) < sizeof(uint))
                {
                    _assembler.Extend(ArmEncoding.Scratch, left, Bytes(instruction.A.Type), true, false);
                    _assembler.Extend(ArmEncoding.SecondScratch, right, Bytes(instruction.B.Type), true, false);
                    left = ArmEncoding.Scratch; right = ArmEncoding.SecondScratch;
                }
                _assembler.Compare(left, right, wide);
                _assembler.MoveImmediate(target, 1, false);
                byte condition = instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition
                    : instruction.Op == IrOp.LessSigned ? ArmEncoding.SignedLessCondition : ArmEncoding.BelowCondition;
                _assembler.Select(target, target, ArmEncoding.RegisterMask, condition, false);
            }
            else _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
            WriteInteger(result, target);
            return true;
        }

        private void EmitShift(IrInstruction instruction, int target)
        {
            int bits = Bytes(instruction.Result.Type) * Limits.ByteBits;
            bool wide = Wide(instruction.Result);
            bool known = IsConstant(instruction.B, out ulong count, out _);
            if (!known)
            {
                int source = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
                if (source != ArmEncoding.SecondScratch) _assembler.Move(ArmEncoding.SecondScratch, source, false);
            }
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            if (left != target) _assembler.Move(target, left, wide);
            if (instruction.Op == IrOp.ShiftArithmetic && bits < sizeof(uint) * Limits.ByteBits)
                _assembler.Extend(target, target, Bytes(instruction.A.Type), true, false);
            if (instruction.Op == IrOp.RotateRight && bits < sizeof(uint) * Limits.ByteBits)
                for (int step = bits; step < sizeof(uint) * Limits.ByteBits; step *= 2)
                {
                    _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch, target, step, false);
                    _assembler.Arithmetic(IrOp.Or, target, target, ArmEncoding.ThirdScratch, false);
                }
            if (known)
                _assembler.ShiftImmediate(instruction.Op, target, target, (int)(count & (ulong)(bits - 1)), wide);
            else
            {
                if (bits < sizeof(uint) * Limits.ByteBits)
                {
                    _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(bits - 1), false);
                    _assembler.Arithmetic(IrOp.And, ArmEncoding.SecondScratch,
                        ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, false);
                }
                _assembler.ShiftVariable(instruction.Op, target, target, ArmEncoding.SecondScratch, wide);
            }
        }

        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type) => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
        private static ulong Mask(DataType type)
            => type == DataType.I64 ? ulong.MaxValue : (1UL << (Bytes(type) * Limits.ByteBits)) - 1;
    }


~~~

### Vérification native temporaire des deux opérations

Fichier temporaire `artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Floating.Status.Tests.cs`, supprimé après utilisation. Les 64 combinaisons de drapeaux sont injectées dans l’environnement invité ; lecture normalisée, effacement et paramètres de contrôle sont vérifiés. Six calculs supplémentaires couvrent Invalid, DivideByZero, Overflow/Inexact, Underflow/Inexact, Inexact et deux arrondis distincts pour 1/3. Aucun jeu ni fichier de sauvegarde n’est utilisé.
~~~csharp
using System;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class FloatingStatusChecks
{
    private sealed class State : SafeHandle
    {
        internal readonly uint[] Words = GC.AllocateArray<uint>(6, pinned: true);
        internal State() : base(nint.Zero, true)
        { fixed (uint* pointer = Words) SetHandle((nint)pointer); }
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle() { handle = 0; return true; }
    }

    private sealed class Frontend : Dynarec.IRegionFrontend
    {
        public Dynarec.TranslationIdentity Identity { get; } =
            new(new Guid("e7715882-a639-45aa-aa00-99e36f0c3e6e"), 1, 1, 1);
        public int StateBytes => 6 * sizeof(uint);
        public Dynarec.TranslationLocation GetKey() => new(0, 0, 0, 0);
        public void CommitKey(Dynarec.TranslationLocation location) { }
        public bool IsCurrent(Dynarec.CodeDependency dependency) => true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            Dynarec.StateField[] fields =
            [
                new(0, 0, Dynarec.DataType.F32), new(1, 4, Dynarec.DataType.F32),
                new(2, 8, Dynarec.DataType.F32), new(3, 12, Dynarec.DataType.I32),
                new(4, 16, Dynarec.DataType.I32), new(5, 20, Dynarec.DataType.I32)
            ];
            var builder = new Dynarec.RegionBuilder(Identity, location, StateBytes, fields);
            int entry = builder.CreateBlock(); builder.SelectBlock(entry);
            builder.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: 1, auxiliary: builder.AddExit(location, [], false));
            Store(3, builder.Emit(Dynarec.IrOp.ReadFloatingStatus, Dynarec.DataType.I32));
            builder.Effect(Dynarec.IrOp.ClearFloatingStatus, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None);
            var first = builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.F32, auxiliary: 0);
            var second = builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.F32, auxiliary: 1);
            Store(2, builder.Emit(Dynarec.IrOp.FloatDivide, Dynarec.DataType.F32, first, second));
            Store(4, builder.Emit(Dynarec.IrOp.ReadFloatingStatus, Dynarec.DataType.I32));
            builder.Effect(Dynarec.IrOp.ClearFloatingStatus, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None);
            Store(5, builder.Emit(Dynarec.IrOp.ReadFloatingStatus, Dynarec.DataType.I32));
            builder.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, immediate: 1);
            builder.Exit(Dynarec.ExitReason.Stop, builder.AddExit(new(1, 0, 0, 0), [], true));
            return builder.Finish(entry);
            void Store(int field, Dynarec.Value value)
                => builder.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: field);
        }
    }

    internal static int Run()
    {
        using var execution = new Dynarec.ExecutionStorage();
        using var memory = new Dynarec.GuestMemory(execution, [new(1, 16, 12)]);
        using var services = new Dynarec.ServiceSet([]);
        using var state = new State();
        var frontend = new Frontend();
        using var runtime = new Dynarec.NativeRuntime(execution, memory, services, frontend,
            Dynarec.CreateBackend(), new(16, 0), 1024 * 1024, true, true);
        bool arm = Dynarec.HostTarget.Current.Architecture == Dynarec.HostArchitecture.Arm64;
        int checks = 0;
        for (uint flags = 0; flags < 64; flags++)
            Check(0x3F800000, 0x3F800000, 0, false, flags, 0x3F800000);
        Check(0, 0, 1);
        Check(0x3F800000, 0, 2);
        Check(0x7F7FFFFF, 0x3F000000, 20);
        Check(0x00800000, 0x40400000, 24);
        Check(0x3F800000, 0x40400000, 16, false, 0, 0x3EAAAAAB);
        Check(0x3F800000, 0x40400000, 16, true, 0, 0x3EAAAAAA);
        Console.WriteLine($"FloatingStatus: {checks} native checks passed on {Dynarec.HostTarget.Current.Architecture}.");
        return 0;

        void Check(uint first, uint second, uint expected, bool towardZero = false, uint initial = 0, uint? bits = null)
        {
            uint intelFlags = (initial & 1) | ((initial & 30) << 1) | ((initial & 32) >> 4);
            ulong armFlags = (initial & 31) | ((initial & 32) << 2) | (1UL << 27);
            var environment = new Dynarec.FloatingEnvironment(
                0x1F80 | (towardZero ? 0x6000u : 0) | intelFlags,
                towardZero ? 3UL << 22 : 0, armFlags);
            state.Words[0] = first; state.Words[1] = second;
            var result = runtime.Run(state, frontend.StateBytes, null, frontend.GetKey(), 1, 1, environment);
            if (state.Words[3] != initial || state.Words[4] != expected || state.Words[5] != 0 ||
                bits is { } exact && state.Words[2] != exact)
                throw new InvalidOperationException($"Floating status mismatch: initial={initial:X}, expected={expected:X}, actual={state.Words[3]:X}/{state.Words[4]:X}/{state.Words[5]:X}, result={state.Words[2]:X8}");
            if (arm ? result.Floating.Fpcr != environment.Fpcr ||
                    (result.Floating.Fpsr & ~0x9FUL) != (environment.Fpsr & ~0x9FUL)
                : (result.Floating.Mxcsr & ~0x3Fu) != (environment.Mxcsr & ~0x3Fu))
                throw new InvalidOperationException("Floating control changed while clearing status.");
            checks++;
        }
    }
}

~~~

### Validation du statut flottant natif

Les 70 contrôles natifs passent sur x64 : 64 combinaisons de drapeaux et six cas IEEE/arrondis. Les contrôles confirment la conservation des bits de contrôle lors de l’effacement. Les backends x86 et ARM64 sont compilés, sans exécution sur ces architectures. Après 50 frames dynarec, les empreintes restent identiques au binaire précédent : état architectural `0FCF1292C3DB7257EC3597385C8F9A21F78C7671B802CE6FA507B3E2E50915B0`, image `BCC3FCBAA1838E47EE5921C94DE97FB405C470205584D9C86F36793943350651`. Le fichier temporaire Dreamcast.Floating.Status.Tests.cs, son inclusion dans le projet et les branches FloatingStatus/functional-50 ont été retirés après utilisation ; le code du contrôle reste consigné ci-dessus.

### Contrat générique du propriétaire de la comptabilisation temporelle

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Enums/Dynarec.Enums.cs`

Code remplacé :
~~~csharp
    internal enum ExitReason : uint

~~~

Nouveau code :
~~~csharp
    internal enum ExecutionTimingModel : byte { RuntimeBudget, GuestCounter }

    internal enum ExitReason : uint

~~~

### Choix déclaré une fois par frontend, mode budget existant conservé par défaut

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Execution.Contracts.cs`

Code remplacé :
~~~csharp
    internal interface IRegionFrontend
    {

~~~

Nouveau code :
~~~csharp
    internal interface IRegionFrontend
    {
        ExecutionTimingModel TimingModel => ExecutionTimingModel.RuntimeBudget;

~~~

### Séparer les images natives selon leur contrat temporel

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Dynarec.Abi.cs`

Code remplacé :
~~~csharp
        bool GuestFloatingEnvironment, bool UsesVectorRegisters, int OutgoingBytes);
~~~

Nouveau code :
~~~csharp
        bool GuestFloatingEnvironment, bool UsesVectorRegisters, int OutgoingBytes,
        ExecutionTimingModel TimingModel = ExecutionTimingModel.RuntimeBudget);
~~~

### Conserver le choix dans le layout immuable

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Dynarec.Abi.cs`

Code remplacé :
~~~csharp
        internal HostLayoutKey Key => new(Target, GuestFloatingEnvironment, UsesVectorRegisters, OutgoingBytes);
~~~

Nouveau code :
~~~csharp
        internal HostLayoutKey Key => new(Target, GuestFloatingEnvironment, UsesVectorRegisters, OutgoingBytes, TimingModel);
        internal ExecutionTimingModel TimingModel { get; }
~~~

### Résoudre le contrat lors de la création du layout, sans branche native par instruction

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Dynarec.Abi.cs`

Code remplacé :
~~~csharp
            bool usesVectorRegisters, int outgoingBytes = 0)
        {
            Target = target;
~~~

Nouveau code :
~~~csharp
            bool usesVectorRegisters, int outgoingBytes = 0,
            ExecutionTimingModel timingModel = ExecutionTimingModel.RuntimeBudget)
        {
            if (!Enum.IsDefined(timingModel)) throw Errors.Create(ErrorCode.Layout);
            TimingModel = timingModel;
            Target = target;
~~~

### Vérifier une fois la cohérence entre horloge invitée et services de l’horloge runtime

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs`

Code remplacé :
~~~csharp
        internal int MaximumOutgoingBytes(HostAbi abi)

~~~

Nouveau code :
~~~csharp
        internal bool UsesRuntimeTiming
        {
            get
            {
                foreach (ServiceDefinition definition in _definitions)
                    if (definition.Effects.Timing != TimingEffects.None) return true;
                return false;
            }
        }

        internal int MaximumOutgoingBytes(HostAbi abi)

~~~

### Construire un runtime avec un seul propriétaire temporel

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

Code remplacé :
~~~csharp
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi));
~~~

Nouveau code :
~~~csharp
            ExecutionTimingModel timingModel = frontend.TimingModel;
            if (timingModel == ExecutionTimingModel.GuestCounter && services.UsesRuntimeTiming)
                throw Errors.Create(ErrorCode.Service);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi), timingModel);
~~~

### API GuestCounter sans fausse échéance envoyée par chaque puce

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

Code remplacé :
~~~csharp
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            EnsureOwner();
~~~

Nouveau code :
~~~csharp
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            if (_layout.TimingModel != ExecutionTimingModel.RuntimeBudget)
                throw Errors.Create(ErrorCode.Session);
            return RunCore(state, stateBytes, serviceOwner, location,
                budget, cyclesUntilEvent, floating, cancellationToken);
        }

        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            FloatingEnvironment floating, CancellationToken cancellationToken = default)
        {
            if (_layout.TimingModel != ExecutionTimingModel.GuestCounter)
                throw Errors.Create(ErrorCode.Session);
            return RunCore(state, stateBytes, serviceOwner, location,
                long.MaxValue, long.MaxValue, floating, cancellationToken);
        }

        private NativeExecutionResult RunCore(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken)
        {
            EnsureOwner();
~~~

### Empreinte incluant le contrat temporel : internal static CodeFingerprint Fingerprint(CacheImageKind kind

Fichier : `src\RetroMediaLab.Chips\Common\Dynarec\Runtime\Dynarec.Cache.cs`

Code remplacé :
~~~csharp
internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
~~~

Nouveau code :
~~~csharp
internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
~~~

### Empreinte incluant le contrat temporel : internal static CodeFingerprint Fingerprint(IrRegion region

Fichier : `src\RetroMediaLab.Chips\Common\Dynarec\Runtime\Dynarec.Cache.cs`

Code remplacé :
~~~csharp
internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Integer(layout.OutgoingBytes);
~~~

Nouveau code :
~~~csharp
internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
~~~

### Valider les régions selon leur contrat temporel

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Budget.cs`

Code remplacé :
~~~csharp
        internal RegionBudgetPlan(IrRegion region)

~~~

Nouveau code :
~~~csharp
        internal RegionBudgetPlan(IrRegion region,
            ExecutionTimingModel timingModel = ExecutionTimingModel.RuntimeBudget)

~~~

### Retirer la réservation obligatoire pour GuestCounter sans désactiver la validation des cycles du graphe et du comptage

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Budget.cs`

Code remplacé :
~~~csharp
            _credits[_offsets[region.Entry]] = 0;
            foreach (RegionEntry entry in region.Entries) _credits[_offsets[entry.Block]] = 0;
~~~

Nouveau code :
~~~csharp
            ulong entryCredit = timingModel == ExecutionTimingModel.GuestCounter
                ? (ulong)long.MaxValue : 0;
            _credits[_offsets[region.Entry]] = entryCredit;
            foreach (RegionEntry entry in region.Entries) _credits[_offsets[entry.Block]] = entryCredit;
~~~

### Spécialiser le plan temporel du backend : Dynarec.X64.cs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
var budget = new RegionBudgetPlan(region);
~~~

Nouveau code :
~~~csharp
var budget = new RegionBudgetPlan(region, layout.TimingModel);
~~~

### Spécialiser le plan temporel du backend : Dynarec.X86.cs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

Code remplacé :
~~~csharp
var budget = new RegionBudgetPlan(region);
~~~

Nouveau code :
~~~csharp
var budget = new RegionBudgetPlan(region, layout.TimingModel);
~~~

### Spécialiser le plan temporel du backend : Dynarec.Arm64.cs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
var budget = new RegionBudgetPlan(region);
~~~

Nouveau code :
~~~csharp
var budget = new RegionBudgetPlan(region, layout.TimingModel);
~~~

### X64 : retirer la soustraction du budget redondant de GuestCounter

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
                        _assembler.ArithmeticImmediate(IrOp.Subtract, _layout.Budget, cycles, true);
~~~

Nouveau code :
~~~csharp
                        if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                            _assembler.ArithmeticImmediate(IrOp.Subtract, _layout.Budget, cycles, true);
~~~

Le mode GuestCounter comptabilise Executed sans utiliser une seconde limite de temps dans le runtime. Le frontend reste responsable de rendre la main via ses sorties matérielles ou Pending ; les graphes IR cycliques sans point de contrôle restent rejetés. RuntimeBudget conserve ses réservations et sa sémantique actuelles. Les deux modes possèdent des clés de code distinctes. Les services qui pilotent l’horloge runtime ne peuvent pas être associés à GuestCounter.

### X64 : même spécialisation des grandes charges, sans soustraction inutile

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
                    _assembler.Arithmetic(IrOp.Subtract, _layout.Budget, IntelRegisters.Accumulator, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed, IntelRegisters.Accumulator, true);
~~~

Nouveau code :
~~~csharp
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                        _assembler.Arithmetic(IrOp.Subtract, _layout.Budget, IntelRegisters.Accumulator, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed, IntelRegisters.Accumulator, true);
~~~

### X86 : comptage sans lecture/modification/écriture d’un second budget

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

Code remplacé :
~~~csharp
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                    _assembler.PackedRegister(PackedEncoding.Subtract64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
~~~

Nouveau code :
~~~csharp
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                    {
                        _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                        _assembler.PackedRegister(PackedEncoding.Subtract64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                        _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                    }
~~~

### ARM64 : conserver le comptage, retirer le débit redondant de GuestCounter

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
                    _assembler.Arithmetic(IrOp.Subtract, _layout.Budget,
                        _layout.Budget, ArmEncoding.Scratch, true);
~~~

Nouveau code :
~~~csharp
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                        _assembler.Arithmetic(IrOp.Subtract, _layout.Budget,
                            _layout.Budget, ArmEncoding.Scratch, true);
~~~

### Résultat du contrôle SH-4 isolé après centralisation

Le véritable compilateur/exécuteur SH-4 est utilisé seul avec Common ; aucun CPU interpréteur, machine, GPU, AICA, firmware ou média n’est créé. Les séquences d’entrée SHIL sont des ADD déterministes : le décodeur binaire et les accès de bus ne sont pas couverts par ce contrôle.

| Taille | Compilations | Appels chauds | Blocs chauds | ADD invités vérifiés | Allocations gérées chaudes (octets) |
|---|---:|---:|---:|---:|---:|
| 1 | 1 | 1000 | 16000 | 16000 | 0 |
| 4 | 1 | 1000 | 16000 | 64000 | 0 |
| 16 | 1 | 1000 | 16000 | 256000 | 0 |
| 64 | 1 | 1000 | 16000 | 1024000 | 0 |

Les valeurs des registres, le compte Executed et le compteur signé sont vérifiés après chaque appel. Exemple bloc 64 avec un crédit invité de 1 : 64 ADD exécutés, compteur à −63, puis dette déduite lors de l’ajout de la tranche suivante. Le nombre de captures reste exactement 1 après 1 000 appels par taille ; aucun doublon de calcul ni recompilation à chaud dans ces cas. Les durées brèves du microcontrôle ne sont pas utilisées pour annoncer un pourcentage de gain machine.

### Arrêt coopératif avant chaînage GuestCounter — X64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
~~~

Nouveau code :
~~~csharp
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                    {
                        _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                            ContextOffsets.Pending, sizeof(uint), false, false);
                        _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                        _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                            ExitLabel(ExitReason.Pending, end.ExitMap));
                    }
                    EmitExit(end.Reason, end.ExitMap);
~~~

### Arrêt coopératif avant chaînage GuestCounter — X86

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

Code remplacé :
~~~csharp
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
~~~

Nouveau code :
~~~csharp
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                    {
                        _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                            ContextOffsets.Pending, sizeof(uint), false, false);
                        _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                        _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                            ExitLabel(ExitReason.Pending, end.ExitMap));
                    }
                    EmitExit(end.Reason, end.ExitMap);
~~~

### Arrêt coopératif avant chaînage GuestCounter — Arm64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
~~~

Nouveau code :
~~~csharp
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                        CheckPending(end.ExitMap);
                    EmitExit(end.Reason, end.ExitMap);
~~~
