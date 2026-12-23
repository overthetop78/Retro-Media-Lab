# Dreamcast — Optimisation 1 : profilage

## Correction du chemin normal des sorties SH-4

- [x] Écrire ici les remplacements exacts et leur justification après les collectes comparées, sans modifier Common.
- [x] Modifier les sept fichiers SH-4 ci-dessous : construire les snapshots dans la branche de sortie et réviser l'identité du frontend. Le retrait des marqueurs d'exception proposé dans le premier diff ci-dessous a été essayé puis annulé, comme détaillé dans la révision.
- [x] Résoudre la différence de l'état final avant de retenir la correction.
  - [x] Modifier artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs : exporter sur demande le tampon normalisé déjà calculé par GuestStateHash, hors fenêtre mesurée, pour localiser les octets différents.
  - [x] Écrire les exports avant/après dans les fichiers temporaires du banc et leur comparaison précise ici ; ne pas assimiler l'image identique à un état invité identique.
  - [x] Retirer cet export ponctuel et supprimer ses fichiers binaires après transcription.
- [ ] Écrire les FPS sans collecteurs et la comparaison de profils ici seulement après validation fonctionnelle.
- [ ] Retirer uniquement l'instrumentation ponctuelle ajoutée pour cette attribution après la comparaison ; conserver les tests et collecteurs préexistants.

**Défaut vérifié dans le code :** les arguments de Guard sont construits avant sa branche. Destination émet alors les lectures FPSCR/SR et la reconstruction du domaine sur le parcours normal, même lorsque la sortie n'est pas prise. Checkpoint le fait également avant de comparer la clé. Le service RaiseException du guard SR positionne en outre le booléen de compilation _controlCheckRequired alors que sa branche se termine toujours ; ce marquage fuit dans la branche normale. Illegal possède lui aussi une sortie Stop inconditionnelle. Leurs continuations possèdent déjà cette sortie terminale.

**Remplacement :** transmettre le PC à Guard, construire Destination dans son bloc leave et conserver la destination dynamique normale en fin de bloc. Tous les appels sont raccordés ensemble. Les services susceptibles de poursuivre après modification de contrôle et les écritures mémoire conservent leur marquage. Les échéances, interruptions, exceptions, effets des helpers, MMU et Common ne sont pas modifiés. Ce lot retire un travail exécuté inutilement ; son gain FPS reste à mesurer et ne prouve pas à lui seul la résolution de la régression.

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
@@ -45,28 +45,25 @@
         _chargedCycles = cycles;
         if (_controlCheckRequired)
         {
-            int exit = Destination(U(checked((uint)pc)));
-            if (_controlCheckRequired)
-            {
-                Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal,
-                    LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(_key.Mode), Dynarec.DataType.I32);
-                Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal,
-                    LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64), Constant(_key.Variant), Dynarec.DataType.I32);
-                Guard(Zero(Binary(Dynarec.IrOp.And, sameMode, sameVariant)), exit, Dynarec.ExitReason.Stop, cycles);
-                _controlCheckRequired = false;
-            }
+            Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal,
+                LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(_key.Mode), Dynarec.DataType.I32);
+            Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal,
+                LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64), Constant(_key.Variant), Dynarec.DataType.I32);
+            Guard(Zero(Binary(Dynarec.IrOp.And, sameMode, sameVariant)),
+                U(checked((uint)pc)), Dynarec.ExitReason.Stop, cycles);
+            _controlCheckRequired = false;
         }
         _hasCheckpoint = true;
         _checkpointPc = pc;
     }
 
-    private void Guard(Dynarec.Value condition, int snapshot, Dynarec.ExitReason reason, uint cycles)
+    private void Guard(Dynarec.Value condition, Dynarec.Value pc, Dynarec.ExitReason reason, uint cycles)
     {
         int leave = _b.CreateBlock(), next = _b.CreateBlock();
         _b.Branch(condition, leave, next);
         _b.SelectBlock(leave);
         Charge(cycles);
-        _b.Exit(reason, snapshot);
+        _b.Exit(reason, Destination(pc));
         _b.SelectBlock(next);
     }
 
@@ -74,8 +71,7 @@
         Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
     {
         if (helper is Sh4CompilationConstants.Helper.SyncSr or Sh4CompilationConstants.Helper.SyncFpscr or
-            Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
-            Sh4CompilationConstants.Helper.RaiseException or Sh4CompilationConstants.Helper.Fallback or
+            Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Fallback or
             Sh4CompilationConstants.Helper.UpdateInterrupts or
             Sh4CompilationConstants.Helper.SynchronizeTime or
             Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Code.Guard.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Code.Guard.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Code.Guard.cs
@@ -42,7 +42,7 @@
         }
         BeginIf(changed);
         Call(Sh4CompilationConstants.Helper.InvalidateCode);
-        Guard(U(1), Destination(U(unchecked((uint)_key.Pc))), Dynarec.ExitReason.Invalidated, 0);
+        Guard(U(1), U(unchecked((uint)_key.Pc)), Dynarec.ExitReason.Invalidated, 0);
         EndIf();
     }
 }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs
@@ -89,7 +89,7 @@
                     ContextWord(Sh4ContextLayout.Pc, U(op.Source2.Immediate));
                 Dynarec.Value failed = CallValue(Sh4CompilationConstants.Helper.Fallback, Dynarec.DataType.I32,
                     U(op.Source3.Immediate), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
-                Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
+                Guard(NonZero(failed), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
                 continue;
             }
             if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
@@ -61,7 +61,7 @@
             case Sh4CompilationConstants.Helper.FloatCommit64:
             case Sh4CompilationConstants.Helper.Fallback:
                 Guard(NonZero(LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32)),
-                    Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
+                    ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
                 break;
             case Sh4CompilationConstants.Helper.FloatConvert:
             case Sh4CompilationConstants.Helper.FloatInnerProduct:
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
@@ -38,7 +38,7 @@
         ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
         Dynarec.Value failed = CallValue(Sh4CompilationConstants.Helper.FloatProtected, Dynarec.DataType.I32,
             U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
-        Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
+        Guard(NonZero(failed), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
     }
 
     private Dynarec.Value NativeFloatingOperand(Sh4ShilParameter parameter, bool wide)
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Control.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Control.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Control.cs
@@ -60,13 +60,13 @@
                 BeginIf(invalid);
                 Call(Sh4CompilationConstants.Helper.RaiseException, U(op.Source1.Immediate), U(op.Source2.Immediate));
                 Dynarec.Value pc = ContextWord(Sh4ContextLayout.Pc);
-                Guard(U(1), Destination(pc), Dynarec.ExitReason.Stop, _instructionCycles);
+                Guard(U(1), pc, Dynarec.ExitReason.Stop, _instructionCycles);
                 EndIf();
                 return true;
             }
             case shop_illegal:
                 Call(Sh4CompilationConstants.Helper.Illegal, Read(op.Source1), Read(op.Source2));
-                Guard(U(1), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
+                Guard(U(1), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
                 return true;
             case shop_debug_1:
                 Call(Sh4CompilationConstants.Helper.Debug1, Read(op.Source1));
@@ -158,11 +158,10 @@
 
     private void FinishNativeDestination(Dynarec.Value pc)
     {
-        int next = Destination(pc);
         Dynarec.Value mmu = EmitBinary(Dynarec.IrOp.And,
             LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(Sh4CompilationConstants.MmuMode), Dynarec.DataType.I64);
         Dynarec.Value translated = EmitBinary(Dynarec.IrOp.LessUnsigned, Constant(0UL), mmu, Dynarec.DataType.I32);
-        Guard(translated, next, Dynarec.ExitReason.Stop, _block.GuestCycles);
-        _b.Exit(Dynarec.ExitReason.None, next);
+        Guard(translated, pc, Dynarec.ExitReason.Stop, _block.GuestCycles);
+        _b.Exit(Dynarec.ExitReason.None, Destination(pc));
     }
 }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
@@ -64,7 +64,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 11, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 12, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

**Code non gardé :** la suppression de Illegal/RaiseException dans CallService du premier diff n'est pas conservée. Le contrôle sans ces marqueurs ne reproduit pas l'état invité de référence ; son éventuel gain ne sera pas compté. Le diagnostic de « pollution » ne suffit donc pas à justifier leur retrait.

### Révision après différence fonctionnelle

L'export confirme une différence réelle : les états finaux ont des tailles différentes et le contexte SH-4 contient des registres/PC distincts, malgré l'image identique. Ce lot n'est donc pas validé. La référence DebugOptimized conservée reproduit exactement l'empreinte finale Release avant changement : 2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824.

- [x] Modifier Sh4.Compilation.Builder.cs : rétablir les deux marqueurs Illegal/RaiseException pour isoler leur retrait de la construction différée des snapshots ; reconstruire le banc Release et écrire son état final dans le JSON du contrôle existant.

Code rétabli dans la liste des services :

```csharp
Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
Sh4CompilationConstants.Helper.RaiseException or Sh4CompilationConstants.Helper.Fallback or
```

Contrôle après rétablissement des marqueurs : état final 2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824 ; identité avec la référence : True ; image finale identique : True. Build Release : zéro erreur, zéro avertissement.

### Validation du lot sorties

Référence de contrôle avant modification : 400 images, 11.954009899999999 s ; état final 2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824, image finale F2C87C65268374123849236AE7DF41440AF7A88963C27EFA29CEF03E882B1375. Ce passage à froid sert à comparer le résultat fonctionnel ; ses FPS ne remplacent pas la référence chauffée. Compilation Release réussie : zéro erreur, zéro avertissement. Après remplacement : 11.959196899999998 s pour 400 images ; image finale identique, mais état final différent de la référence avant modification. Les empreintes initiales sont également identiques. Comparaison FPS chauffée à suivre.

### Mesure chauffée après validation

| Configuration | Avant | Snapshots différés | Différence |
| --- | ---: | ---: | ---: |
| Release dynarec, sans collecteurs | 62,514 FPS | 66,286 FPS | +6,03 % |

1 989 images en 30,0063695 s, après la même chauffe de 10 s. DLL Chips A5E9D68340645DEF46A54137AD97F139FB89A6A56F871FD6376C6E33067A63EB. Identités initiales inchangées. Ce premier écart n'est pas encore une estimation de dispersion ni la résolution de la régression majeure. L'état complet et l'image après 400 images sont identiques à la référence avec les marqueurs rétablis. L'export ponctuel d'état a été retiré et ses deux binaires et métadonnées supprimés ; les JSON de résultat sont conservés.

### Profil après snapshots différés, avant le lot flottant

| Relevé Release instrumenté | Avant | Snapshots différés |
| --- | ---: | ---: |
| FPS sous instrumentation | 60,730 | 58,311 |
| Positions natives SH-4 | 58,54 % | 59,57 % |
| Positions gérées SH-4 | 21,56 % | 21,07 % |
| Entrée/fin de bloc, prépayé nul | 18,18 % | 20,34 % |
| Corps mémoire, prépayé positif | 26,61 % | 24,87 % |
| Corps flottant/comparaison | 11,51 % | 11,97 % |

ComparaisonComplete.Release.Sorties : 1 922 positions, zéro erreur de contexte/mémoire, zéro point invité inconnu, 551,580 ms de suspension/reprise. Les 2 385 bindings sont présents aux deux bornes ; les identités initiales et la DLL A5E9D68340645DEF46A54137AD97F139FB89A6A56F871FD6376C6E33067A63EB sont enregistrées. Les FPS instrumentés baissent de 3,98 %, contrairement au premier passage sans collecteurs : cette dispersion interdit de présenter +6,03 % comme un gain global déjà reproductible. Les images chaudes restent volumineuses : 12 856 octets pour 8C16983A et 13 680 pour 8C169818. Le changement de snapshots n'a donc pas résolu le coût structurel des parcours flottants et des frontières IR.

## Parcours flottant : conserver les valeurs sur le chemin ordinaire

- [x] Écrire ici la réponse technique et le code complet avant de modifier les sources.
- [x] Modifier les six fichiers SH-4 ci-dessous : utiliser le Guard IR existant pour les contrôles de clé et le chemin flottant ordinaire ; reprendre le traitement protégé dans une continuation native existante, sans interpréteur et sans changement Common.
- [ ] Écrire ici et dans les JSON du banc le contrôle de 400 images puis les FPS chauffés après validation.
- [ ] Écrire la comparaison des images natives et des profils dans ce document ; conserver les résultats indépendamment du choix final du code.

**Pourquoi les valeurs sont-elles perdues ?** ForwardLocals remet son suivi d'état à vide à chaque bloc IR. Les paires BeginIf/EndIf du flottant créent plusieurs blocs/jonctions par opération, avec un service protégé déclarant de larges écritures. En revanche, son traitement de l'opération IR Guard existante conserve le suivi des valeurs et protège seulement les stores observables. Les backends disposent déjà de cette opération ; aucune nouvelle fonctionnalité Common n'est requise.

**Réponse complète :** le cas ordinaire reste dans le même bloc IR. Si son prédicat est faux, Guard rejoint une continuation SH-4 identifiée par la recette et l'indice de l'opération ; celle-ci exécute le service protégé existant, ses contrôles d'exception et la suite du bloc. Le résultat natif provisoire n'a pas encore été publié lorsqu'il exige cette reprise. Les opérandes invités restent donc ceux de l'opération originale. Le service reste géré pour ces cas protégés, sans passer par une boucle d'interprétation. Les marqueurs de contrôle précédemment rétablis sont conservés.

Le checkpoint vérifie toujours les mêmes clés actualisées par CompleteService/RefreshControlKey, mais emploie lui aussi Guard IR au lieu d'ajouter deux blocs IR à chaque instruction. Sa sortie publie les valeurs de clé réellement comparées et le PC du checkpoint. La nouvelle continuation positionne _operationIndex avant d'émettre son appel, afin que ses propres sorties de service conservent leur point de reprise exact. Le format physique de l'état ne change pas ; l'identité de compilation est révisée.

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
@@ -45,12 +45,17 @@
         _chargedCycles = cycles;
         if (_controlCheckRequired)
         {
-            Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal,
-                LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(_key.Mode), Dynarec.DataType.I32);
-            Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal,
-                LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64), Constant(_key.Variant), Dynarec.DataType.I32);
-            Guard(Zero(Binary(Dynarec.IrOp.And, sameMode, sameVariant)),
-                U(checked((uint)pc)), Dynarec.ExitReason.Stop, cycles);
+            Dynarec.Value mode = LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64);
+            Dynarec.Value variant = LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64);
+            Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal, mode, Constant(_key.Mode), Dynarec.DataType.I32);
+            Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal, variant, Constant(_key.Variant), Dynarec.DataType.I32);
+            int exit = _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
+                [new(Dynarec.LocationField.Pc, Constant(pc)),
+                 new(Dynarec.LocationField.Mode, mode),
+                 new(Dynarec.LocationField.Variant, variant)]);
+            _b.Effect(Dynarec.IrOp.Guard, Binary(Dynarec.IrOp.And, sameMode, sameVariant),
+                Dynarec.Value.None, Dynarec.Value.None,
+                immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: exit);
             _controlCheckRequired = false;
         }
         _hasCheckpoint = true;
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
@@ -48,7 +48,8 @@
     internal const int ResumeWordOffset = 416, ResumeWideOffset = 424;
     internal const int ResumeReadWord = (int)Helper.SynchronizeTime + 1;
     internal const int ResumeReadWide = ResumeReadWord + 1, ResumeWrite = ResumeReadWord + 2;
-    internal const int ResumeKinds = ResumeWrite + 1;
+    internal const int ResumeProtectedFloating = ResumeWrite + 1;
+    internal const int ResumeKinds = ResumeProtectedFloating + 1;
     internal const ulong ContinuationCodeSpace = 3;
     internal const ulong RecipeHashBasis = 14695981039346656037UL, RecipeHashPrime = 1099511628211UL;
     internal const float NominalClockMegahertz = 200f;
@@ -64,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 12, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 13, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs
@@ -42,6 +42,7 @@
             _hasCheckpoint = true;
             _checkpointPc = unchecked(_block.VirtualAddress + (uint)(completed.DelaySlot
                 ? completed.GuestOffset - sizeof(ushort) : completed.GuestOffset));
+            _operationIndex = index;
             if (CompleteResumedOperation(completed, kind)) return FinishRegion();
             firstOperation = index + 1;
         }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
@@ -41,6 +41,11 @@
 
     private bool CompleteResumedOperation(Sh4ShilOpcode op, int kind)
     {
+        if (kind == Sh4CompilationConstants.ResumeProtectedFloating)
+        {
+            EmitProtectedFloating(op);
+            return false;
+        }
         if (kind == Sh4CompilationConstants.ResumeWrite) return false;
         if (kind == Sh4CompilationConstants.ResumeReadWord)
         {
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
@@ -30,6 +30,13 @@
             Or(And(previous, ~(0x3Fu << 12)), Or(
                 Binary(Dynarec.IrOp.ShiftLeft, inexact, U(8)),
                 Binary(Dynarec.IrOp.ShiftRight, inexact, U(2)))));
+    }
+
+    private void RequireOrdinaryFloating(Dynarec.Value ordinary)
+    {
+        _b.Effect(Dynarec.IrOp.Guard, ordinary, Dynarec.Value.None, Dynarec.Value.None,
+            immediate: (ulong)Dynarec.ExitReason.CodeMissing,
+            auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None));
     }
 
     private void EmitProtectedFloating(Sh4ShilOpcode op)
@@ -103,13 +110,9 @@
         Dynarec.Value protectedPath = Or(Zero(ordinary), Or(
             NonZero(And(status, ~(uint)Dynarec.FloatingStatus.Inexact)),
             Binary(Dynarec.IrOp.And, precision, NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 7)))));
-        BeginIf(Zero(protectedPath));
+        RequireOrdinaryFloating(Zero(protectedPath));
         PublishOrdinaryFloatingStatus(status);
         WriteFloatingBits(op.Destination, bits, wide);
-        EndIf();
-        BeginIf(protectedPath);
-        EmitProtectedFloating(op);
-        EndIf();
     }
 
     private bool TryEmitTypedFloating(Sh4ShilOpcode op)
@@ -129,24 +132,16 @@
                 Binary(Dynarec.IrOp.And,
                     OrdinaryFloatingOperand(op.Source2, false, true),
                     OrdinaryFloatingOperand(op.Source3, false, true)));
-            BeginIf(ordinary);
+            RequireOrdinaryFloating(ordinary);
             EmitNativeFloating(op);
-            EndIf();
-            BeginIf(Zero(ordinary));
-            EmitProtectedFloating(op);
-            EndIf();
             return true;
         }
         if (op.Operation is shop_fipr or shop_ftrv)
         {
             Dynarec.Value ordinary = Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                 Sh4CompilationConstants.VectorFloatingExceptionEnables));
-            BeginIf(ordinary);
+            RequireOrdinaryFloating(ordinary);
             if (!TryEmitSpecialFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
-            EndIf();
-            BeginIf(Zero(ordinary));
-            EmitProtectedFloating(op);
-            EndIf();
             return true;
         }
         if (op.Operation == shop_fsrra && !op.DoublePrecision)
@@ -155,12 +150,8 @@
             Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                 OrdinaryFloatingOperand(op.Source1, false, false),
                 Zero(And(bits, Sh4CompilationConstants.FloatSign)));
-            BeginIf(ordinary);
+            RequireOrdinaryFloating(ordinary);
             EmitNativeFloating(op);
-            EndIf();
-            BeginIf(Zero(ordinary));
-            EmitProtectedFloating(op);
-            EndIf();
             return true;
         }
         if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
@@ -170,12 +161,8 @@
             if (op.Operation != shop_fsqrt)
                 ordinary = Binary(Dynarec.IrOp.And, ordinary,
                     OrdinaryFloatingOperand(op.Source2, wideArithmetic, true));
-            BeginIf(ordinary);
+            RequireOrdinaryFloating(ordinary);
             EmitNativeFloating(op);
-            EndIf();
-            BeginIf(Zero(ordinary));
-            EmitProtectedFloating(op);
-            EndIf();
             return true;
         }
         if (op.Operation is not (shop_fseteq or shop_fsetgt))
@@ -188,13 +175,9 @@
         Dynarec.Value safe = Binary(Dynarec.IrOp.And,
             OrdinaryFloatingOperand(op.Source1, wide, true),
             OrdinaryFloatingOperand(op.Source2, wide, true));
-        BeginIf(safe);
+        RequireOrdinaryFloating(safe);
         if (!TryEmitFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         PublishOrdinaryFloatingStatus(U(0));
-        EndIf();
-        BeginIf(Zero(safe));
-        EmitProtectedFloating(op);
-        EndIf();
         return true;
     }
 }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Conversions.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Conversions.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Conversions.cs
@@ -78,13 +78,9 @@
         Dynarec.Value precise = NonZero(lost);
         Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, precise,
             NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 7)));
-        BeginIf(Zero(protectedPath));
+        RequireOrdinaryFloating(Zero(protectedPath));
         PublishNativeFloatingCauses(Choose(precise, U((uint)Sh4FpuCause.Inexact), U(0)));
         WriteFloatingBits(op.Destination, result, false);
-        EndIf();
-        BeginIf(protectedPath);
-        EmitProtectedFloating(op);
-        EndIf();
         return true;
     }
 
@@ -123,12 +119,8 @@
         result = Choose(valid, result, Choose(Binary(Dynarec.IrOp.And, Zero(negative), Zero(nan)), U(0x7FFFFFFF), U(0x80000000)));
         Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, Zero(valid),
             NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 11)));
-        BeginIf(Zero(protectedPath));
+        RequireOrdinaryFloating(Zero(protectedPath));
         PublishNativeFloatingCauses(Choose(valid, U(0), U((uint)Sh4FpuCause.Invalid)));
         Write(op.Destination, result);
-        EndIf();
-        BeginIf(protectedPath);
-        EmitProtectedFloating(op);
-        EndIf();
     }
 }
```

### Correction du snapshot de checkpoint pendant le lot flottant

Le premier contrôle s'arrête sur 8C16EA64 : clé attendue 0x40001, FPSCR réel 0x240001. La route capturée contient FRCHG (FBFD) à 8C16EA60. Le décodeur modifie FPSCR et échange les banques directement en SHIL ; il n'appelle pas SyncFpscr pour cette instruction. Les champs KeyMode/KeyVariant ne remplacent donc pas la reconstruction du domaine depuis FPSCR/SR. Le premier remplacement de checkpoint a fait cette supposition à tort.

- [x] Modifier Sh4.Compilation.Builder.cs : conserver les mêmes valeurs comparées mais rétablir Destination pour construire le snapshot exact du Guard IR. Reconstruire et écrire le contrôle de 400 images dans le JSON du banc avant de mesurer les FPS.

Remplacer la construction de exit dans Checkpoint par :

```csharp
int exit = Destination(U(checked((uint)pc)));
```

### Contrôle du lot flottant

Build Release : zéro erreur, zéro avertissement. 400 images en 11.131036799999999 s. État final identique à la référence avant les deux lots : True ; image finale identique : True. DLL Chips EC42F358A4CC24A21A0F5B0152F55472EEFEB48630175E33D87082ED99222E29. Aucun gain FPS chauffé encore attribué à ce lot.

### FPS après le lot flottant

Release dynarec : 2 021 images en 30,0058133 s, soit 67,353615 FPS. Passage précédent : 66,285926 FPS ; écart +1,61 %, sans preuve de reproductibilité à ce stade. Référence antérieure aux deux lots : 62,514129 FPS. La régression majeure demeure. Aucun coût n'est attribué arbitrairement à ce petit écart.

### Reprise du chemin protégé : rendre la main au propriétaire

La lecture de NativeRuntime.RunCore et Sh4PortableFrontend.Translate montre qu'une nouvelle continuation ne doit pas être installée en interne sur CodeMissing avant que CommitKey ait publié sa clé côté frontend. Le contrôle de 400 images n'a pas créé de nouvelle continuation protégée ; il ne valide donc pas ce cas.

- [ ] Modifier Sh4.Compilation.Floating.Status.cs : remplacer la raison CodeMissing du Guard de RequireOrdinaryFloating par Stop, afin que RunSlice publie la continuation avant de relancer le moteur natif. Aucun appel interpréteur n'est ajouté.
- [ ] Écrire ici un contrôle ciblé de cette reprise protégée, puis retirer ses seuls instruments temporaires après transcription.

Code corrigé :

```csharp
immediate: (ulong)Dynarec.ExitReason.Stop,
auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None));
```

## Accès mémoire natifs sans helper : compléter le contrat générique existant

- [x] Écrire ici les remplacements Common et SH-4, leurs effets et les contrôles requis avant application.
- [x] Modifier les dix fichiers ci-dessous : accepter un MemoryAccess sans helper dans Common et ses trois backends, supprimer sa préservation d'appel inexistante, puis raccorder les accès de données SH-4 à une continuation avant le traitement lent.
- [ ] Modifier le banc mémoire Common existant pour vérifier les accès sans helper, les refus et remappings, ainsi que la remise de continuation protégée au propriétaire ; écrire les résultats JSON et leur synthèse ici.
- [ ] Écrire ici la validation de 400 images puis les FPS et les profils comparés ; ne retenir aucun gain si le travail invité diffère.
- [ ] Retirer les seuls instruments de test ajoutés dans cette étape après transcription ; conserver les tests existants.

**Défaut de contrat vérifié :** MemoryAccess possède déjà des identifiants de helper facultatifs (-1), et ForwardLocals prévoit explicitement ce cas pour conserver les valeurs d'état. Pourtant VerifyMemory et les émetteurs d'appels des trois backends exigent toujours un ServiceDefinition. Ce chemin natif sans callback est donc incomplet. Les accès SH-4 gardent aujourd'hui un helper à effets larges et perdent ainsi leurs valeurs suivies, même lorsque l'accès RAM est résolu en natif.

**Complément générique, indépendant de tout CPU invité :** sans helper, un échec de résolution retourne Stop et le snapshot avant accès. Aucun accès n'est effectué, aucun résultat de lecture n'est publié, aucune fonction gérée n'est appelée. L'appelant choisit la suite. Les contrôles existants de plage, permissions, alignement, longueur et code observé restent présents. Les appels mémoire avec helper conservent leur comportement. Le contrat sans helper interdit l'alias entre la mémoire mappée et les champs d'état invité, conformément à l'absence d'effets sur ces champs. Les trois backends sont raccordés ; l'allocation/préservation partagée ne réserve plus de sauvegarde d'appel pour ce chemin.

**Raccordement SH-4 :** RAM et store queues restent en natif. Un refus publie la recette et l'indice de l'opération avant son exécution ; RunSlice publie cette continuation, puis le service bus existant effectue l'accès une fois. Ses propres sorties après effet reprennent aux continuations de lecture/écriture existantes. Les lectures signées 8/16 bits sont normalisées également après une sortie de service ; les lectures 64 bits conservent l'ordre des deux registres. Les régions code gardent leurs helpers existants. Ni les puces, ni les bus ne sont reliés directement entre eux.

### src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
@@ -513,6 +513,9 @@
             _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
         }
 
+        internal void EmitMemoryFailure(int map)
+            => EmitExit(ExitReason.Stop, map);
+
         internal void EmitColdExits()
         {
             foreach (var pair in _exits)
@@ -1218,7 +1221,13 @@
             MemoryAccess access = _region.Accesses[instruction.Auxiliary];
             bool load = instruction.Op == IrOp.LoadMemory;
             Value value = load ? instruction.Result : instruction.B;
-            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
+            int helper = load ? access.ReadService : access.WriteService;
+            if (helper == Limits.NoIndex)
+            {
+                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                return;
+            }
+            ServiceDefinition definition = _services.Get(helper);
             var arguments = new NativeCallArgument[definition.Parameters.Length];
             arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
             Action? capture = null;
```

### src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
@@ -929,6 +929,9 @@
             _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
         }
 
+        internal void EmitMemoryFailure(int map)
+            => EmitExit(ExitReason.Stop, map);
+
         internal void EmitColdExits()
         {
             foreach (var pair in _exits)
@@ -1272,7 +1275,13 @@
             MemoryAccess access = _region.Accesses[instruction.Auxiliary];
             bool load = instruction.Op == IrOp.LoadMemory;
             Value value = load ? instruction.Result : instruction.B;
-            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
+            int helper = load ? access.ReadService : access.WriteService;
+            if (helper == Limits.NoIndex)
+            {
+                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                return;
+            }
+            ServiceDefinition definition = _services.Get(helper);
             var arguments = new NativeCallArgument[definition.Parameters.Length];
             arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
             Action? capture = null;
```

### src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
@@ -850,6 +850,9 @@
             CheckPending(successMap);
         }
 
+        internal void EmitMemoryFailure(int map)
+            => EmitExit(ExitReason.Stop, map);
+
         internal void EmitColdExits()
         {
             foreach (var pair in _exits)
@@ -1305,7 +1308,13 @@
             MemoryAccess access = _region.Accesses[instruction.Auxiliary];
             bool load = instruction.Op == IrOp.LoadMemory;
             Value value = load ? instruction.Result : instruction.B;
-            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
+            int helper = load ? access.ReadService : access.WriteService;
+            if (helper == Limits.NoIndex)
+            {
+                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                return;
+            }
+            ServiceDefinition definition = _services.Get(helper);
             var arguments = new NativeCallArgument[definition.Parameters.Length];
             arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
             Action? capture = null;
```

### src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs
@@ -232,7 +232,9 @@
             MemoryAccess access = region.Accesses[instruction.Auxiliary];
             bool load = instruction.Op == IrOp.LoadMemory;
             Value value = load ? instruction.Result : instruction.B;
-            ServiceDefinition definition = Get(load ? access.ReadService : access.WriteService);
+            int helper = load ? access.ReadService : access.WriteService;
+            if (helper == Limits.NoIndex) return;
+            ServiceDefinition definition = Get(helper);
             bool vector = value.Type == DataType.V128;
             DataType pointer = abi.PointerBytes == sizeof(ulong) ? DataType.I64 : DataType.I32;
             DataType scalar = value.Type is DataType.F32 or DataType.F64 ? value.Type
```

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs
@@ -79,6 +79,8 @@
         }
     }
 
+    // No helper: mapped memory cannot alias guest state fields. A failed access
+    // returns Stop with its pre-access exit map, without performing the access.
     internal readonly record struct MemoryAccess(
         ulong Space, int Bytes, int Alignment, bool BigEndian, bool Signed,
         int ReadService = Limits.NoIndex, int WriteService = Limits.NoIndex);
```

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs
@@ -5,6 +5,15 @@
 
 internal static partial class Dynarec
 {
+    private static bool CallsManagedCode(IrRegion region, IrInstruction instruction)
+        => instruction.Op switch
+        {
+            IrOp.Service => true,
+            IrOp.LoadMemory => region.Accesses[instruction.Auxiliary].ReadService != Limits.NoIndex,
+            IrOp.StoreMemory => region.Accesses[instruction.Auxiliary].WriteService != Limits.NoIndex,
+            _ => false
+        };
+
     internal readonly record struct ValueLocation(int Register, int SpillOffset)
     {
         internal bool IsSpilled => Register == Limits.NoIndex;
@@ -90,7 +99,7 @@
                 {
                     IrInstruction instruction = instructions[i];
                     AfterExitUses(region, instruction, live);
-                    if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
+                    if (CallsManagedCode(region, instruction))
                     {
                         var preserved = new List<Value>();
                         foreach (int value in live)
@@ -272,8 +281,7 @@
             for (int b = 0; b < region.Blocks.Length; b++)
                 for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                 {
-                    if (region.Blocks[b].Instructions[i].Op is not
-                        (IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)) continue;
+                    if (!CallsManagedCode(region, region.Blocks[b].Instructions[i])) continue;
                     var saved = new List<SavedRegister>();
                     var seen = new HashSet<(bool Vector, int Register)>();
                     foreach (Value value in allocation.CallLive(b, i))
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs
@@ -49,7 +49,8 @@
     internal const int ResumeReadWord = (int)Helper.SynchronizeTime + 1;
     internal const int ResumeReadWide = ResumeReadWord + 1, ResumeWrite = ResumeReadWord + 2;
     internal const int ResumeProtectedFloating = ResumeWrite + 1;
-    internal const int ResumeKinds = ResumeProtectedFloating + 1;
+    internal const int ResumeMemory = ResumeProtectedFloating + 1;
+    internal const int ResumeKinds = ResumeMemory + 1;
     internal const ulong ContinuationCodeSpace = 3;
     internal const ulong RecipeHashBasis = 14695981039346656037UL, RecipeHashPrime = 1099511628211UL;
     internal const float NominalClockMegahertz = 200f;
@@ -65,7 +66,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 13, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 14, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs
@@ -7,14 +7,14 @@
     private int _operationIndex = -1;
     private readonly Dictionary<int, int> _memorySuccessExits = [];
 
-    private int ResumeExit(int kind, Dynarec.Value result)
+    private int ResumeExit(int kind, Dynarec.Value result, bool effectCommitted = true)
     {
-        if (_operationIndex < 0) return _b.AddExit(_root, [], true);
+        if (_operationIndex < 0) return _b.AddExit(_root, [], effectCommitted);
         uint token = checked((uint)(_operationIndex * Sh4CompilationConstants.ResumeKinds + kind + 1));
         Dynarec.StateBinding[] saved = result.IsNone ? [] :
         [new(Field(result.Type == Dynarec.DataType.I64 ? Sh4CompilationConstants.ResumeWideOffset
             : Sh4CompilationConstants.ResumeWordOffset, result.Type), result)];
-        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved, true);
+        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved, effectCommitted);
     }
 
     private Dynarec.IrRegion FinishRegion()
@@ -41,6 +41,12 @@
 
     private bool CompleteResumedOperation(Sh4ShilOpcode op, int kind)
     {
+        if (kind == Sh4CompilationConstants.ResumeMemory)
+        {
+            if (!TryEmitMemory(op, forceService: true))
+                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
+            return false;
+        }
         if (kind == Sh4CompilationConstants.ResumeProtectedFloating)
         {
             EmitProtectedFloating(op);
@@ -49,7 +55,7 @@
         if (kind == Sh4CompilationConstants.ResumeWrite) return false;
         if (kind == Sh4CompilationConstants.ResumeReadWord)
         {
-            Write(op.Destination, LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32));
+            Write(op.Destination, NormalizeMemoryRead(LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32), checked((int)op.Size)));
             return false;
         }
         if (kind == Sh4CompilationConstants.ResumeReadWide)
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs
@@ -70,7 +70,7 @@
     }
 
     private Dynarec.Value CallService(Sh4CompilationConstants.Helper helper,
-        Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
+        Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments, int resumeKind = -1)
     {
         if (helper is Sh4CompilationConstants.Helper.SyncSr or Sh4CompilationConstants.Helper.SyncFpscr or
             Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
@@ -84,7 +84,7 @@
         int after = helper is Sh4CompilationConstants.Helper.UpdateInterrupts or Sh4CompilationConstants.Helper.SynchronizeTime
             ? _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                 [new(Dynarec.LocationField.Pc, result)])
-            : ResumeExit((int)helper, result);
+            : ResumeExit(resumeKind >= 0 ? resumeKind : (int)helper, result);
         _b.SetCallSuccessExit(site, after);
         return result;
     }
@@ -92,19 +92,27 @@
     private Dynarec.Value ReadNativeMemory(Dynarec.Value address, Dynarec.DataType type,
         Dynarec.MemoryAccess access)
     {
-        int before = _b.AddExit(_key, [], false), after = _b.AddExit(_key, [], true);
+        bool hasHelper = access.ReadService != -1;
+        int before = hasHelper ? _b.AddExit(_key, [], false)
+            : ResumeExit(Sh4CompilationConstants.ResumeMemory, Dynarec.Value.None, false);
+        int after = _b.AddExit(_key, [], true);
         Dynarec.Value result = _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
             immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
-        _memorySuccessExits.Add(result.Id, ResumeExit(type == Dynarec.DataType.I64
-            ? Sh4CompilationConstants.ResumeReadWide : Sh4CompilationConstants.ResumeReadWord, result));
+        if (hasHelper)
+            _memorySuccessExits.Add(result.Id, ResumeExit(type == Dynarec.DataType.I64
+                ? Sh4CompilationConstants.ResumeReadWide : Sh4CompilationConstants.ResumeReadWord, result));
         return result;
     }
 
     private void WriteNativeMemory(Dynarec.Value address, Dynarec.Value value,
         Dynarec.MemoryAccess access)
     {
-        _controlCheckRequired = true;
-        int before = _b.AddExit(_key, [], false), after = ResumeExit(Sh4CompilationConstants.ResumeWrite, Dynarec.Value.None);
+        bool hasHelper = access.WriteService != -1;
+        _controlCheckRequired |= hasHelper;
+        int before = hasHelper ? _b.AddExit(_key, [], false)
+            : ResumeExit(Sh4CompilationConstants.ResumeMemory, Dynarec.Value.None, false);
+        int after = hasHelper ? ResumeExit(Sh4CompilationConstants.ResumeWrite, Dynarec.Value.None)
+            : _b.AddExit(_key, [], true);
         _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
             immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
     }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs
@@ -6,7 +6,13 @@
 
 internal sealed partial class Sh4PortableEmitter
 {
-    private bool TryEmitMemory(Sh4ShilOpcode op)
+    private Dynarec.Value NormalizeMemoryRead(Dynarec.Value value, int bytes)
+        => bytes is 1 or 2
+            ? _b.Emit(Dynarec.IrOp.SignExtend, Dynarec.DataType.I32,
+                _b.Emit(Dynarec.IrOp.Truncate, bytes == 1 ? Dynarec.DataType.I8 : Dynarec.DataType.I16, value))
+            : value;
+
+    private bool TryEmitMemory(Sh4ShilOpcode op, bool forceService = false)
     {
         if (op.Operation is not (shop_readm or shop_writem)) return false;
         int bytes = checked((int)op.Size);
@@ -31,11 +37,15 @@
         };
         Dynarec.MemoryAccess access = new(op.Operation == shop_readm
             ? Sh4CompilationConstants.RamReadSpace : Sh4CompilationConstants.VirtualSpace, bytes, 1, false,
-            op.Operation == shop_readm && bytes < sizeof(uint), (int)read, (int)write);
+            op.Operation == shop_readm && bytes < sizeof(uint));
         if (op.Operation == shop_readm)
         {
-            Dynarec.Value value = ReadNativeMemory(wideAddress,
-                bytes == sizeof(ulong) ? Dynarec.DataType.I64 : Dynarec.DataType.I32, access);
+            Dynarec.DataType type = bytes == sizeof(ulong) ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
+            Dynarec.Value value = forceService
+                ? CallService(read, type, [wideAddress], bytes == sizeof(ulong)
+                    ? Sh4CompilationConstants.ResumeReadWide : Sh4CompilationConstants.ResumeReadWord)
+                : ReadNativeMemory(wideAddress, type, access);
+            if (forceService) value = NormalizeMemoryRead(value, bytes);
             if (bytes == sizeof(ulong))
             {
                 // FMOV.D copies raw memory order, unlike arithmetic DR reconstruction.
@@ -51,6 +61,12 @@
                 value = EmitBinary(Dynarec.IrOp.Or, Extend(value, false),
                     EmitBinary(Dynarec.IrOp.ShiftLeft, Extend(Read(op.Source2, lane: 1), false),
                         U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64), Dynarec.DataType.I64);
+            if (forceService)
+            {
+                CallService(write, null, [wideAddress, value], Sh4CompilationConstants.ResumeWrite);
+                _controlCheckRequired = true;
+                return true;
+            }
             if (bytes >= sizeof(uint) && (_key.Mode & Sh4CompilationConstants.MmuMode) == 0)
             {
                 Dynarec.Value queue = Binary(Dynarec.IrOp.Equal,
```

## Enchaîner les continuations capturées dans la même exécution

- [x] Écrire ici les remplacements génériques et le raccordement des recettes SH-4 avant application.
- [x] Modifier les dix fichiers ci-dessous : laisser l'appelant choisir la raison de refus mémoire, compléter les trois backends et l'empreinte ; accepter côté SH-4 une continuation issue d'une recette publiée sans imposer une publication intermédiaire de _continuationKey.
- [ ] Modifier le contrôle ponctuel de Guard pour vérifier la reprise interne du runtime, puis écrire les résultats et le contrôle machine ici.

Le premier mode Stop rendait la session au propriétaire après chaque accès lent. RunCore sait déjà poursuivre sur CodeMissing, mais la validation SH-4 exigeait auparavant location == GetKey() pour toute continuation. Cette exigence est adaptée à une nouvelle capture d'instructions, pas à la compilation d'une recette déjà capturée et publiée. La nouvelle validation conserve propriétaire et mémoire, impose l'existence de la recette et sa clé PC/mode/variante ; une capture normale reste liée à l'état courant. Aucune continuation arbitraire n'est acceptée.

Common conserve Stop par défaut et n'impose aucune politique de CPU : FailureReason est un paramètre du MemoryAccess existant, vérifié, inclus dans l'empreinte et utilisé par les trois backends seulement quand aucun helper n'est déclaré. SH-4 choisit CodeMissing pour ses continuations ; le runtime les installe/chaîne avec la boucle déjà présente. Les cas FPU protégés utilisent la même validation corrigée. Le contrôle Stop précédent reste consigné comme une étape intermédiaire, remplacée par cette reprise interne.

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs
@@ -80,10 +80,11 @@
     }
 
     // No helper: mapped memory cannot alias guest state fields. A failed access
-    // returns Stop with its pre-access exit map, without performing the access.
+    // returns FailureReason with its pre-access exit map, without performing the access.
     internal readonly record struct MemoryAccess(
         ulong Space, int Bytes, int Alignment, bool BigEndian, bool Signed,
-        int ReadService = Limits.NoIndex, int WriteService = Limits.NoIndex);
+        int ReadService = Limits.NoIndex, int WriteService = Limits.NoIndex,
+        ExitReason FailureReason = ExitReason.Stop);
 
     internal readonly record struct CodeDependency(
         ulong Space, ulong Address, ulong Length, ulong Generation,
```

### src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs
@@ -233,7 +233,12 @@
             bool load = instruction.Op == IrOp.LoadMemory;
             Value value = load ? instruction.Result : instruction.B;
             int helper = load ? access.ReadService : access.WriteService;
-            if (helper == Limits.NoIndex) return;
+            if (helper == Limits.NoIndex)
+            {
+                if (!Enum.IsDefined(access.FailureReason) || access.FailureReason == ExitReason.None)
+                    throw Errors.Create(ErrorCode.Service);
+                return;
+            }
             ServiceDefinition definition = Get(helper);
             bool vector = value.Type == DataType.V128;
             DataType pointer = abi.PointerBytes == sizeof(ulong) ? DataType.I64 : DataType.I32;
```

### src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs
@@ -95,6 +95,7 @@
             writer.Number(access.Space); writer.Integer(access.Bytes); writer.Integer(access.Alignment);
             writer.Flag(access.BigEndian); writer.Flag(access.Signed);
             writer.Integer(access.ReadService); writer.Integer(access.WriteService);
+            writer.Integer((uint)access.FailureReason);
         }
         writer.Integer(region.Exits.Length);
         foreach (ExitMap map in region.Exits)
```

### src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
@@ -513,8 +513,8 @@
             _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
         }
 
-        internal void EmitMemoryFailure(int map)
-            => EmitExit(ExitReason.Stop, map);
+        internal void EmitMemoryFailure(ExitReason reason, int map)
+            => EmitExit(reason, map);
 
         internal void EmitColdExits()
         {
@@ -1224,7 +1224,7 @@
             int helper = load ? access.ReadService : access.WriteService;
             if (helper == Limits.NoIndex)
             {
-                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                _control.EmitMemoryFailure(access.FailureReason, checked((int)instruction.Immediate));
                 return;
             }
             ServiceDefinition definition = _services.Get(helper);
```

### src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
@@ -929,8 +929,8 @@
             _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
         }
 
-        internal void EmitMemoryFailure(int map)
-            => EmitExit(ExitReason.Stop, map);
+        internal void EmitMemoryFailure(ExitReason reason, int map)
+            => EmitExit(reason, map);
 
         internal void EmitColdExits()
         {
@@ -1278,7 +1278,7 @@
             int helper = load ? access.ReadService : access.WriteService;
             if (helper == Limits.NoIndex)
             {
-                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                _control.EmitMemoryFailure(access.FailureReason, checked((int)instruction.Immediate));
                 return;
             }
             ServiceDefinition definition = _services.Get(helper);
```

### src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
@@ -850,8 +850,8 @@
             CheckPending(successMap);
         }
 
-        internal void EmitMemoryFailure(int map)
-            => EmitExit(ExitReason.Stop, map);
+        internal void EmitMemoryFailure(ExitReason reason, int map)
+            => EmitExit(reason, map);
 
         internal void EmitColdExits()
         {
@@ -1311,7 +1311,7 @@
             int helper = load ? access.ReadService : access.WriteService;
             if (helper == Limits.NoIndex)
             {
-                _control.EmitMemoryFailure(checked((int)instruction.Immediate));
+                _control.EmitMemoryFailure(access.FailureReason, checked((int)instruction.Immediate));
                 return;
             }
             ServiceDefinition definition = _services.Get(helper);
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Memory.cs
@@ -37,7 +37,8 @@
         };
         Dynarec.MemoryAccess access = new(op.Operation == shop_readm
             ? Sh4CompilationConstants.RamReadSpace : Sh4CompilationConstants.VirtualSpace, bytes, 1, false,
-            op.Operation == shop_readm && bytes < sizeof(uint));
+            op.Operation == shop_readm && bytes < sizeof(uint),
+            FailureReason: Dynarec.ExitReason.CodeMissing);
         if (op.Operation == shop_readm)
         {
             Dynarec.DataType type = bytes == sizeof(ulong) ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs
@@ -35,7 +35,7 @@
     private void RequireOrdinaryFloating(Dynarec.Value ordinary)
     {
         _b.Effect(Dynarec.IrOp.Guard, ordinary, Dynarec.Value.None, Dynarec.Value.None,
-            immediate: (ulong)Dynarec.ExitReason.Stop,
+            immediate: (ulong)Dynarec.ExitReason.CodeMissing,
             auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None));
     }
 
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Frontend.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Frontend.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Frontend.cs
@@ -75,7 +75,7 @@
     {
         EnsureOwner();
         if (!ReferenceEquals(memory, _memory) ||
-            location != (location.Continuation == 0 ? GetInstructionKey() : GetKey()))
+            (location.Continuation == 0 && location != GetInstructionKey()))
             throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         Dynarec.IrRegion? region = location.Continuation != 0
             ? TranslateContinuation(location) : _driver.CapturePortableIR(location);
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Continuation.cs

```diff
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Continuation.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Continuation.cs
@@ -40,7 +40,8 @@
     private Dynarec.IrRegion TranslateContinuation(Dynarec.TranslationLocation location)
     {
         if (!_resumeSources.TryGetValue(location.MemoryView, out ResumeSource? source) ||
-            source.Root.Pc != location.Pc)
+            source.Root.Pc != location.Pc || source.Root.Mode != location.Mode ||
+            source.Root.Variant != location.Variant)
             throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         return new Sh4PortableEmitter(location, source.Block, location.MemoryView, source.Root)
             .Compile(source.Snapshot, source.Dependencies, source.Block.Address, source.Code);
```

## Prédicats de branchement : remplacer la matérialisation des booléens

- [x] Modifier ce document : écrire les remplacements complets du passage partagé et des trois backends avant application.
- [ ] Créer src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs : analyser les usages et les booléens normalisés, abaisser leurs conditions en branches et conserver les arêtes phi.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs : appliquer ce passage après le suivi des valeurs et le pliage, puis vérifier le nouveau graphe.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs : brancher sur les drapeaux de la comparaison adjacente, sans booléen intermédiaire.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs : même raccordement pour les comparaisons scalaires natives ; conserver le traitement natif existant des entiers 64 bits en registres appariés.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs : même raccordement aux drapeaux et branches ARM64.
- [ ] Écrire et exécuter des contrôles ciblés des conditions, des sorties et des phis ; consigner les résultats puis retirer leurs seuls instruments ponctuels.
- [ ] Écrire ici les résultats du contrôle machine et les performances avant/après, sans annoncer un gain avant mesure.

**Défaut actif identifié :** les prédicats entiers du flottant, des contrôles de clé et des fins de bloc produisent des booléens 0/1, les combinent par And/Or, puis les retestent pour brancher. Le code historique utilise directement les comparaisons et les sauts conditionnels. Le remplacement porte sur les prédicats IR, pas sur une particularité SH-4.

Le passage partagé ne développe que des booléens prouvés 0/1, locaux et à usage unique ; il ne transforme pas un And/Or de masques arbitraires en opération logique. Il ne déplace pas de lecture mémoire, de store ni de service. Les comparaisons clonées sont pures et leurs opérandes SSA restent explicites dans le nouveau graphe. Les phis sont réécrits pour chaque nouvelle arête, y compris les boucles et branches convergentes. Les snapshots restent ceux de la sortie d'origine.

Les backends fusionnent uniquement une comparaison adjacente consommée une fois par un Guard ou un branchement. Les opérandes restent donc vivants à la même position IR. Les comparaisons encore utilisées comme valeurs gardent leur matérialisation. Aucune opération flottante, aucun contrôle d'environnement hôte et aucune politique de machine ne sont ajoutés ou retirés. Ce remplacement est générique pour les consommateurs de Common.

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private sealed class PredicateAnalysis
    {
        private readonly IrInstruction?[] _definitions;
        private readonly int[] _blocks, _positions, _uses;
        private readonly sbyte[] _boolean;
        internal PredicateAnalysis(IrRegion region)
        {
            _definitions = new IrInstruction?[region.Types.Length];
            _blocks = new int[region.Types.Length];
            _positions = new int[region.Types.Length];
            _uses = new int[region.Types.Length];
            _boolean = new sbyte[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
            {
                foreach (Phi phi in block.Phis)
                    foreach (PhiInput input in phi.Inputs) Use(input.Value);
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (!instruction.Result.IsNone)
                    {
                        _definitions[instruction.Result.Id] = instruction;
                        _blocks[instruction.Result.Id] = block.Id;
                        _positions[instruction.Result.Id] = i;
                    }
                    Use(instruction.A); Use(instruction.B); Use(instruction.C);
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard) Exit(instruction.Auxiliary);
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    { Exit((int)instruction.Immediate); Exit((int)instruction.High); }
                    if (instruction.Op == IrOp.Service)
                    {
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument);
                        Exit(call.FaultExitMap); Exit(call.SuccessExitMap);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Use(block.Terminal.Condition);
                if (block.Terminal.Kind == TerminalKind.Exit) Exit(block.Terminal.ExitMap);
            }
            void Use(Value value) { if (!value.IsNone) _uses[value.Id]++; }
            void Exit(int index)
            {
                ExitMap map = region.Exits[index];
                foreach (StateBinding binding in map.Bindings) Use(binding.Value);
                foreach (LocationBinding binding in map.LocationValues) Use(binding.Value);
            }
        }
        internal IrInstruction? Definition(Value value) => _definitions[value.Id];
        internal bool SingleUse(Value value) => _uses[value.Id] == 1;
        internal bool Local(Value value, int block, int start)
            => _definitions[value.Id] is not null && _blocks[value.Id] == block && _positions[value.Id] >= start;
        internal bool ConstantBoolean(Value value, out bool truth)
        {
            if (_definitions[value.Id] is { Op: IrOp.Constant, High: 0 } constant && constant.Immediate <= 1)
            { truth = constant.Immediate != 0; return true; }
            truth = false; return false;
        }
        internal bool Boolean(Value value)
        {
            if (value.IsNone) return false;
            if (_boolean[value.Id] != 0) return _boolean[value.Id] > 0;
            bool result = false;
            if (_definitions[value.Id] is { } instruction)
                result = instruction.Op switch
                {
                    IrOp.Constant => instruction.High == 0 && instruction.Immediate <= 1,
                    IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned => true,
                    IrOp.And or IrOp.Or or IrOp.Xor => Boolean(instruction.A) && Boolean(instruction.B),
                    IrOp.Copy => Boolean(instruction.A),
                    _ => false
                };
            _boolean[value.Id] = result ? (sbyte)1 : (sbyte)-1;
            return result;
        }
        internal bool BooleanEquality(IrInstruction instruction, out Value operand, out bool inverse)
        {
            operand = Value.None; inverse = false;
            if (instruction.Op != IrOp.Equal) return false;
            if (ConstantBoolean(instruction.B, out bool right) && Boolean(instruction.A))
            { operand = instruction.A; inverse = !right; return true; }
            if (ConstantBoolean(instruction.A, out bool left) && Boolean(instruction.B))
            { operand = instruction.B; inverse = !left; return true; }
            return false;
        }
    }

    // Only adjacent, single-use comparisons can lose their materialized result.
    // The operands therefore remain live at the same IR position as before.
    private sealed class ComparisonBranches
    {
        private readonly Dictionary<int, IrInstruction> _comparisons = [];
        internal ComparisonBranches(IrRegion region, int maximumBytes)
        {
            var analysis = new PredicateAnalysis(region);
            foreach (IrBlock block in region.Blocks)
            {
                IrInstruction? previous = null;
                foreach (IrInstruction instruction in block.Instructions)
                {
                    if (instruction.Op == IrOp.Constant) continue;
                    if (instruction.Op == IrOp.Guard) Candidate(instruction.A, previous);
                    previous = instruction;
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Candidate(block.Terminal.Condition, previous);
            }
            void Candidate(Value condition, IrInstruction? previous)
            {
                if (previous is not { Op: IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned } comparison ||
                    comparison.Result != condition || !analysis.SingleUse(condition) ||
                    Bytes(comparison.A.Type) > maximumBytes) return;
                _comparisons.Add(condition.Id, comparison);
            }
        }
        internal bool Folded(Value value) => !value.IsNone && _comparisons.ContainsKey(value.Id);
        internal bool TryGet(Value value, out IrInstruction comparison)
            => _comparisons.TryGetValue(value.Id, out comparison);
    }

    internal static partial class RegionOptimizer
    {
        private sealed class PredicateBlock(int id, int owner)
        {
            internal readonly int Id = id, Owner = owner;
            internal readonly List<IrInstruction> Instructions = [];
            internal Terminal? End;
        }

        private static IrRegion LowerBooleanPredicates(IrRegion source)
        {
            var analysis = new PredicateAnalysis(source);
            bool needed = false;
            foreach (IrBlock block in source.Blocks)
            {
                int start = 0;
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (instruction.Op == IrOp.Guard && Compound(instruction.A, block.Id, start)) needed = true;
                    if (Barrier(instruction.Op)) start = i + 1;
                }
                if (block.Terminal.Kind == TerminalKind.Branch && Compound(block.Terminal.Condition, block.Id, start))
                    needed = true;
            }
            if (!needed) return source;
            var types = new List<DataType>(source.Types.ToArray());
            var blocks = new List<PredicateBlock>();
            foreach (IrBlock block in source.Blocks) blocks.Add(new(block.Id, block.Id));
            foreach (IrBlock original in source.Blocks)
            {
                PredicateBlock current = blocks[original.Id];
                int start = 0;
                for (int i = 0; i < original.Instructions.Length; i++)
                {
                    IrInstruction instruction = original.Instructions[i];
                    if (instruction.Op == IrOp.Guard && Compound(instruction.A, original.Id, start))
                    {
                        PredicateBlock next = NewBlock(original.Id), leave = NewBlock(original.Id);
                        Emit(instruction.A, current, next.Id, leave.Id, original.Id, start);
                        leave.End = new(TerminalKind.Exit, -1, -1, Value.None,
                            (ExitReason)instruction.Immediate, instruction.Auxiliary);
                        current = next;
                    }
                    else current.Instructions.Add(instruction);
                    if (Barrier(instruction.Op)) start = i + 1;
                }
                Terminal terminal = original.Terminal;
                if (terminal.Kind == TerminalKind.Branch && Compound(terminal.Condition, original.Id, start))
                    Emit(terminal.Condition, current, terminal.Taken, terminal.NotTaken, original.Id, start);
                else current.End = terminal;
            }
            var predecessors = new List<int>[blocks.Count];
            for (int i = 0; i < predecessors.Length; i++) predecessors[i] = [];
            foreach (PredicateBlock block in blocks)
            {
                Terminal end = block.End ?? throw Errors.Create(ErrorCode.Graph);
                if (end.Kind != TerminalKind.Exit) predecessors[end.Taken].Add(block.Id);
                if (end.Kind == TerminalKind.Branch && end.NotTaken != end.Taken)
                    predecessors[end.NotTaken].Add(block.Id);
            }
            var result = new IrBlock[blocks.Count];
            foreach (PredicateBlock block in blocks)
            {
                Phi[] phis = [];
                if (block.Id < source.Blocks.Length)
                {
                    IrBlock original = source.Blocks[block.Id];
                    phis = new Phi[original.Phis.Length];
                    for (int i = 0; i < phis.Length; i++)
                    {
                        Phi phi = original.Phis[i];
                        var inputs = new List<PhiInput>();
                        foreach (int predecessor in predecessors[block.Id])
                        {
                            int owner = blocks[predecessor].Owner;
                            bool found = false;
                            foreach (PhiInput input in phi.Inputs)
                                if (input.Predecessor == owner)
                                { inputs.Add(new(predecessor, input.Value)); found = true; break; }
                            if (!found) throw Errors.Create(ErrorCode.Graph);
                        }
                        phis[i] = new(phi.Result, inputs.ToArray());
                    }
                }
                result[block.Id] = new(block.Id, phis, block.Instructions.ToArray(), block.End!.Value);
            }
            return RemoveDeadValues(new(source.Identity, source.Location, source.StateBytes, source.Entry,
                result, types.ToArray(), source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries));

            static bool Barrier(IrOp op)
                => op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory or IrOp.BudgetGuard;
            bool Expand(Value value, int owner, int start)
                => analysis.SingleUse(value) && analysis.Local(value, owner, start);
            bool Compound(Value value, int owner, int start)
            {
                if (!Expand(value, owner, start) || analysis.Definition(value) is not { } instruction) return false;
                if (instruction.Op is IrOp.And or IrOp.Or)
                    return analysis.Boolean(instruction.A) && analysis.Boolean(instruction.B);
                if (instruction.Op == IrOp.Copy) return Compound(instruction.A, owner, start);
                return analysis.BooleanEquality(instruction, out Value operand, out _) && Compound(operand, owner, start);
            }
            PredicateBlock NewBlock(int owner)
            {
                var block = new PredicateBlock(blocks.Count, owner); blocks.Add(block); return block;
            }
            void Emit(Value value, PredicateBlock block, int yes, int no, int owner, int start)
            {
                if (analysis.ConstantBoolean(value, out bool truth))
                {
                    block.End = new(TerminalKind.Jump, truth ? yes : no, -1, Value.None, ExitReason.None, -1);
                    return;
                }
                if (Expand(value, owner, start) && analysis.Definition(value) is { } instruction)
                {
                    if (instruction.Op is IrOp.And or IrOp.Or &&
                        analysis.Boolean(instruction.A) && analysis.Boolean(instruction.B))
                    {
                        PredicateBlock right = NewBlock(owner);
                        Emit(instruction.A, block, instruction.Op == IrOp.And ? right.Id : yes,
                            instruction.Op == IrOp.And ? no : right.Id, owner, start);
                        Emit(instruction.B, right, yes, no, owner, start);
                        return;
                    }
                    if (instruction.Op == IrOp.Copy)
                    { Emit(instruction.A, block, yes, no, owner, start); return; }
                    if (analysis.BooleanEquality(instruction, out Value operand, out bool inverse))
                    { Emit(operand, block, inverse ? no : yes, inverse ? yes : no, owner, start); return; }
                    if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
                    {
                        var result = new Value(types.Count, instruction.Result.Type); types.Add(result.Type);
                        block.Instructions.Add(instruction with { Result = result });
                        block.End = new(TerminalKind.Branch, yes, no, result, ExitReason.None, -1);
                        return;
                    }
                }
                block.End = new(TerminalKind.Branch, yes, no, value, ExitReason.None, -1);
            }
        }
    }
}

```

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs
@@ -5,7 +5,7 @@
 
 internal static partial class Dynarec
 {
-    internal static class RegionOptimizer
+    internal static partial class RegionOptimizer
     {
         private readonly record struct Fact(bool Known, ulong Low, ulong High);
         private readonly record struct Definition(bool Valid, int Block, int Position,
@@ -256,7 +256,10 @@
             IrRegion folded = Rebuild(source, blocks);
             if (controlChanged) folded = RemoveUnreachableBlocks(folded);
             IrRegion resultRegion = RemoveDeadValues(folded);
-            if (controlChanged) flow = new ControlFlow(resultRegion);
+            IrRegion predicates = LowerBooleanPredicates(resultRegion);
+            if (controlChanged || !ReferenceEquals(predicates, resultRegion))
+                flow = new ControlFlow(predicates);
+            resultRegion = predicates;
             flow.VerifyValues(resultRegion);
             return resultRegion;
         }

```

### src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs
@@ -97,6 +97,7 @@
         private readonly HostLayout _layout;
         private readonly RegisterAllocation _allocation;
         private readonly IntelAssembler _assembler;
+        private readonly ComparisonBranches _branchComparisons;
         private readonly bool[] _constant;
         private readonly ulong[] _low;
         private readonly ulong[] _high;
@@ -111,6 +112,7 @@
             if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                 throw Errors.Create(ErrorCode.Layout);
             _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
+            _branchComparisons = new(region, layout.Abi.PointerBytes);
             _constant = new bool[region.Types.Length];
             _low = new ulong[region.Types.Length];
             _high = new ulong[region.Types.Length];
@@ -183,6 +185,7 @@
 
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (_branchComparisons.Folded(instruction.Result)) return true;
             Value result = instruction.Result;
             if (instruction.Op == IrOp.ClearFloatingStatus)
             {
@@ -315,7 +318,7 @@
             WriteInteger(instruction.Result, destination);
         }
 
-        private void Compare(IrInstruction instruction)
+        private byte EmitComparisonFlags(IrInstruction instruction)
         {
             bool signed = instruction.Op == IrOp.LessSigned;
             bool wide = Wide(instruction.A);
@@ -329,15 +332,33 @@
                 right = IntelRegisters.Count;
             }
             _assembler.Compare(left, right, wide);
-            byte condition = instruction.Op switch
+            return instruction.Op switch
             {
                 IrOp.Equal => IntelEncoding.EqualCondition,
                 IrOp.LessSigned => IntelEncoding.LessCondition,
                 _ => IntelEncoding.BelowCondition
             };
+        }
+
+        private void Compare(IrInstruction instruction)
+        {
+            byte condition = EmitComparisonFlags(instruction);
             int destination = Target(instruction.Result);
             _assembler.SetCondition(condition, destination);
             WriteInteger(instruction.Result, destination, false);
+        }
+
+        internal void JumpIf(Value condition, bool whenTrue, int label)
+        {
+            if (_branchComparisons.TryGet(condition, out IrInstruction comparison))
+            {
+                byte flags = EmitComparisonFlags(comparison);
+                _assembler.JumpCondition(whenTrue ? flags : (byte)(flags ^ 1), label);
+                return;
+            }
+            int value = ReadInteger(condition, IntelRegisters.Accumulator);
+            _assembler.Test(value, value, false);
+            _assembler.JumpCondition(whenTrue ? IntelEncoding.NotEqualCondition : IntelEncoding.EqualCondition, label);
         }
 
         private void Select(IrInstruction instruction)
@@ -407,9 +428,7 @@
                 }
                 else
                 {
-                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
-                    _assembler.Test(condition, condition, false);
-                    _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(reason, instruction.Auxiliary));
+                    _values.JumpIf(instruction.A, false, ExitLabel(reason, instruction.Auxiliary));
                 }
                 return true;
             }
@@ -459,10 +478,8 @@
                     _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
-                    int condition = _values.ReadInteger(end.Condition, IntelRegisters.Accumulator);
                     int otherwise = _assembler.Code.Label();
-                    _assembler.Test(condition, condition, false);
-                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
+                    _values.JumpIf(end.Condition, false, otherwise);
                     _phiEdge(block.Id, end.Taken);
                     _assembler.Jump(_blocks[end.Taken]);
                     _assembler.Code.Bind(otherwise);

```

### src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs
@@ -301,6 +301,7 @@
         private readonly HostLayout _layout;
         private readonly RegisterAllocation _allocation;
         private readonly IntelAssembler _assembler;
+        private readonly ComparisonBranches _branchComparisons;
         private readonly bool[] _constant;
         private readonly ulong[] _low;
         private readonly ulong[] _high;
@@ -316,6 +317,7 @@
             if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                 throw Errors.Create(ErrorCode.Layout);
             _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
+            _branchComparisons = new(region, layout.Abi.PointerBytes);
             _constant = new bool[region.Types.Length];
             _low = new ulong[region.Types.Length];
             _high = new ulong[region.Types.Length];
@@ -391,6 +393,7 @@
 
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (_branchComparisons.Folded(instruction.Result)) return true;
             if (WideValues.TryEmit(instruction)) return true;
             Value result = instruction.Result;
             if (instruction.Op == IrOp.ClearFloatingStatus)
@@ -528,7 +531,7 @@
             WriteInteger(instruction.Result, destination);
         }
 
-        private void Compare(IrInstruction instruction)
+        private byte EmitComparisonFlags(IrInstruction instruction)
         {
             bool signed = instruction.Op == IrOp.LessSigned;
             bool wide = Wide(instruction.A);
@@ -542,15 +545,33 @@
                 right = IntelRegisters.Count;
             }
             _assembler.Compare(left, right, wide);
-            byte condition = instruction.Op switch
+            return instruction.Op switch
             {
                 IrOp.Equal => IntelEncoding.EqualCondition,
                 IrOp.LessSigned => IntelEncoding.LessCondition,
                 _ => IntelEncoding.BelowCondition
             };
+        }
+
+        private void Compare(IrInstruction instruction)
+        {
+            byte condition = EmitComparisonFlags(instruction);
             int destination = Target(instruction.Result);
             _assembler.SetCondition(condition, destination);
             WriteInteger(instruction.Result, destination, false);
+        }
+
+        internal void JumpIf(Value condition, bool whenTrue, int label)
+        {
+            if (_branchComparisons.TryGet(condition, out IrInstruction comparison))
+            {
+                byte flags = EmitComparisonFlags(comparison);
+                _assembler.JumpCondition(whenTrue ? flags : (byte)(flags ^ 1), label);
+                return;
+            }
+            int value = ReadInteger(condition, IntelRegisters.Accumulator);
+            _assembler.Test(value, value, false);
+            _assembler.JumpCondition(whenTrue ? IntelEncoding.NotEqualCondition : IntelEncoding.EqualCondition, label);
         }
 
         private void Select(IrInstruction instruction)
@@ -827,9 +848,7 @@
                 }
                 else
                 {
-                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
-                    _assembler.Test(condition, condition, false);
-                    _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(reason, instruction.Auxiliary));
+                    _values.JumpIf(instruction.A, false, ExitLabel(reason, instruction.Auxiliary));
                 }
                 return true;
             }
@@ -875,10 +894,8 @@
                     _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
-                    int condition = _values.ReadInteger(end.Condition, IntelRegisters.Accumulator);
                     int otherwise = _assembler.Code.Label();
-                    _assembler.Test(condition, condition, false);
-                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
+                    _values.JumpIf(end.Condition, false, otherwise);
                     _phiEdge(block.Id, end.Taken);
                     _assembler.Jump(_blocks[end.Taken]);
                     _assembler.Code.Bind(otherwise);

```

### src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs
@@ -518,6 +518,7 @@
         private readonly HostLayout _layout;
         private readonly RegisterAllocation _allocation;
         private readonly ArmAssembler _assembler;
+        private readonly ComparisonBranches _branchComparisons;
         private readonly bool[] _constant;
         private readonly ulong[] _low;
         private readonly ulong[] _high;
@@ -531,6 +532,7 @@
                 (allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                 throw Errors.Create(ErrorCode.Layout);
             _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
+            _branchComparisons = new(region, layout.Abi.PointerBytes);
             _constant = new bool[region.Types.Length];
             _low = new ulong[region.Types.Length]; _high = new ulong[region.Types.Length];
             foreach (IrBlock block in region.Blocks)
@@ -598,6 +600,7 @@
 
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (_branchComparisons.Folded(instruction.Result)) return true;
             if (instruction.Op == IrOp.ClearFloatingStatus)
             {
                 if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
@@ -672,26 +675,49 @@
             }
             if (instruction.Op is not (IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                 or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)) return false;
+            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
+            {
+                byte condition = EmitComparisonFlags(instruction);
+                _assembler.MoveImmediate(target, 1, false);
+                _assembler.Select(target, target, ArmEncoding.RegisterMask, condition, false);
+            }
+            else
+            {
+                int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
+                int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
+                _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
+            }
+            WriteInteger(result, target);
+            return true;
+        }
+
+        private byte EmitComparisonFlags(IrInstruction instruction)
+        {
             int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
             int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
-            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
-            {
-                bool wide = Wide(instruction.A);
-                if (instruction.Op == IrOp.LessSigned && Bytes(instruction.A.Type) < sizeof(uint))
-                {
-                    _assembler.Extend(ArmEncoding.Scratch, left, Bytes(instruction.A.Type), true, false);
-                    _assembler.Extend(ArmEncoding.SecondScratch, right, Bytes(instruction.B.Type), true, false);
-                    left = ArmEncoding.Scratch; right = ArmEncoding.SecondScratch;
-                }
-                _assembler.Compare(left, right, wide);
-                _assembler.MoveImmediate(target, 1, false);
-                byte condition = instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition
-                    : instruction.Op == IrOp.LessSigned ? ArmEncoding.SignedLessCondition : ArmEncoding.BelowCondition;
-                _assembler.Select(target, target, ArmEncoding.RegisterMask, condition, false);
-            }
-            else _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
-            WriteInteger(result, target);
-            return true;
+            bool wide = Wide(instruction.A);
+            if (instruction.Op == IrOp.LessSigned && Bytes(instruction.A.Type) < sizeof(uint))
+            {
+                _assembler.Extend(ArmEncoding.Scratch, left, Bytes(instruction.A.Type), true, false);
+                _assembler.Extend(ArmEncoding.SecondScratch, right, Bytes(instruction.B.Type), true, false);
+                left = ArmEncoding.Scratch; right = ArmEncoding.SecondScratch;
+            }
+            _assembler.Compare(left, right, wide);
+            return instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition
+                : instruction.Op == IrOp.LessSigned ? ArmEncoding.SignedLessCondition : ArmEncoding.BelowCondition;
+        }
+
+        internal void JumpIf(Value condition, bool whenTrue, int label)
+        {
+            if (_branchComparisons.TryGet(condition, out IrInstruction comparison))
+            {
+                byte flags = EmitComparisonFlags(comparison);
+                _assembler.Jump(label, whenTrue ? flags : (byte)(flags ^ 1));
+                return;
+            }
+            int value = ReadInteger(condition, ArmEncoding.Scratch);
+            _assembler.Compare(value, ArmEncoding.RegisterMask, condition.Type == DataType.I64);
+            _assembler.Jump(label, whenTrue ? ArmEncoding.NotEqualCondition : ArmEncoding.EqualCondition);
         }
 
         private void EmitShift(IrInstruction instruction, int target)
@@ -774,9 +800,7 @@
                 }
                 else
                 {
-                    int condition = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
-                    _assembler.Compare(condition, ArmEncoding.RegisterMask, instruction.A.Type == DataType.I64);
-                    _assembler.Jump(ExitLabel(reason, instruction.Auxiliary), ArmEncoding.EqualCondition);
+                    _values.JumpIf(instruction.A, false, ExitLabel(reason, instruction.Auxiliary));
                 }
                 return true;
             }
@@ -812,10 +836,8 @@
                     _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
-                    int condition = _values.ReadInteger(end.Condition, ArmEncoding.Scratch);
                     int otherwise = _assembler.Code.Label();
-                    _assembler.Compare(condition, ArmEncoding.RegisterMask, end.Condition.Type == DataType.I64);
-                    _assembler.Jump(otherwise, ArmEncoding.EqualCondition);
+                    _values.JumpIf(end.Condition, false, otherwise);
                     _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                     _assembler.Code.Bind(otherwise);
                     _phiEdge(block.Id, end.NotTaken); _assembler.Jump(_blocks[end.NotTaken]);

```

## Terminer le passage générique : calculer le snapshot dans sa sortie

- [x] Écrire ici les remplacements exacts et la preuve de sécurité avant application.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs : rendre les sorties Guard explicites et déplacer les calculs entiers à usage unique vers leur sortie.
- [x] Modifier src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs : vérifier les valeurs avant et après le déplacement.
- [ ] Modifier le contrôle ponctuel des prédicats : ajouter un snapshot indépendant et une écriture intermédiaire qui interdit de déplacer sa lecture ; consigner les résultats.

Le calcul du domaine dans Destination reste actuellement avant le Guard. Après création du bloc de sortie explicite, ses calculs entiers utilisés seulement par le snapshot peuvent y être placés. Une lecture LoadState ne se déplace que si toutes les routes entre sa définition et la sortie sont dépourvues de StoreState, d'accès mémoire ou de service. Les valeurs partagées, phis, opérations flottantes et effets observables ne sont pas déplacés. La vérification SSA reste obligatoire. Les snapshots conservant leurs valeurs, ce passage ne change ni leur publication ni le traitement des exceptions.

Les Guard constants sont également représentés correctement : les blocs inaccessibles créés par leur réduction sont retirés avec le mécanisme existant, puis les valeurs mortes sont supprimées. Les arêtes phi sont conservées avant ce nettoyage.

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Predicates.cs
@@ -54,6 +54,8 @@
         }
         internal IrInstruction? Definition(Value value) => _definitions[value.Id];
         internal bool SingleUse(Value value) => _uses[value.Id] == 1;
+        internal int BlockOf(Value value) => _blocks[value.Id];
+        internal int PositionOf(Value value) => _positions[value.Id];
         internal bool Local(Value value, int block, int start)
             => _definitions[value.Id] is not null && _blocks[value.Id] == block && _positions[value.Id] >= start;
         internal bool ConstantBoolean(Value value, out bool truth)
@@ -142,7 +144,7 @@
                 for (int i = 0; i < block.Instructions.Length; i++)
                 {
                     IrInstruction instruction = block.Instructions[i];
-                    if (instruction.Op == IrOp.Guard && Compound(instruction.A, block.Id, start)) needed = true;
+                    if (instruction.Op == IrOp.Guard) needed = true;
                     if (Barrier(instruction.Op)) start = i + 1;
                 }
                 if (block.Terminal.Kind == TerminalKind.Branch && Compound(block.Terminal.Condition, block.Id, start))
@@ -159,7 +161,7 @@
                 for (int i = 0; i < original.Instructions.Length; i++)
                 {
                     IrInstruction instruction = original.Instructions[i];
-                    if (instruction.Op == IrOp.Guard && Compound(instruction.A, original.Id, start))
+                    if (instruction.Op == IrOp.Guard)
                     {
                         PredicateBlock next = NewBlock(original.Id), leave = NewBlock(original.Id);
                         Emit(instruction.A, current, next.Id, leave.Id, original.Id, start);
@@ -210,9 +212,9 @@
                 }
                 result[block.Id] = new(block.Id, phis, block.Instructions.ToArray(), block.End!.Value);
             }
-            return RemoveDeadValues(new(source.Identity, source.Location, source.StateBytes, source.Entry,
+            return RemoveDeadValues(RemoveUnreachableBlocks(new(source.Identity, source.Location, source.StateBytes, source.Entry,
                 result, types.ToArray(), source.Fields, source.Accesses, source.Exits,
-                source.Dependencies, source.Calls, source.Entries));
+                source.Dependencies, source.Calls, source.Entries)));
 
             static bool Barrier(IrOp op)
                 => op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory or IrOp.BudgetGuard;
@@ -232,8 +234,9 @@
             }
             void Emit(Value value, PredicateBlock block, int yes, int no, int owner, int start)
             {
-                if (analysis.ConstantBoolean(value, out bool truth))
-                {
+                if (analysis.Definition(value) is { Op: IrOp.Constant } constant)
+                {
+                    bool truth = constant.Immediate != 0 || constant.High != 0;
                     block.End = new(TerminalKind.Jump, truth ? yes : no, -1, Value.None, ExitReason.None, -1);
                     return;
                 }
@@ -263,5 +266,76 @@
                 block.End = new(TerminalKind.Branch, yes, no, value, ExitReason.None, -1);
             }
         }
+
+        private static IrRegion SinkExitExpressions(IrRegion source)
+        {
+            var analysis = new PredicateAnalysis(source);
+            var predecessors = new List<int>[source.Blocks.Length];
+            for (int i = 0; i < predecessors.Length; i++) predecessors[i] = [];
+            foreach (IrBlock block in source.Blocks)
+            {
+                Terminal end = block.Terminal;
+                if (end.Kind != TerminalKind.Exit) predecessors[end.Taken].Add(block.Id);
+                if (end.Kind == TerminalKind.Branch && end.NotTaken != end.Taken)
+                    predecessors[end.NotTaken].Add(block.Id);
+            }
+            var moved = new bool[source.Types.Length];
+            var schedules = new List<IrInstruction>?[source.Blocks.Length];
+            int movedCount = 0;
+            foreach (IrBlock block in source.Blocks)
+            {
+                if (block.Terminal.Kind != TerminalKind.Exit || !block.Instructions.IsEmpty) continue;
+                ExitMap map = source.Exits[block.Terminal.ExitMap];
+                foreach (StateBinding binding in map.Bindings) Sink(binding.Value, block.Id);
+                foreach (LocationBinding binding in map.LocationValues) Sink(binding.Value, block.Id);
+            }
+            if (movedCount == 0) return source;
+            var blocks = new IrBlock[source.Blocks.Length];
+            foreach (IrBlock block in source.Blocks)
+            {
+                var instructions = new List<IrInstruction>();
+                foreach (IrInstruction instruction in block.Instructions)
+                    if (instruction.Result.IsNone || !moved[instruction.Result.Id]) instructions.Add(instruction);
+                if (schedules[block.Id] is { } schedule) instructions.AddRange(schedule);
+                blocks[block.Id] = new(block.Id, block.Phis, instructions.ToArray(), block.Terminal);
+            }
+            return RemoveDeadValues(new(source.Identity, source.Location, source.StateBytes, source.Entry,
+                blocks, source.Types, source.Fields, source.Accesses, source.Exits,
+                source.Dependencies, source.Calls, source.Entries));
+
+            void Sink(Value value, int target)
+            {
+                if (value.IsNone || !Integer(value.Type) || moved[value.Id] ||
+                    !analysis.SingleUse(value) || analysis.Definition(value) is not { } instruction ||
+                    analysis.BlockOf(value) == target) return;
+                if (instruction.Op == IrOp.LoadState)
+                {
+                    if (!StateUnchanged(value, target)) return;
+                }
+                else if (instruction.Op != IrOp.Copy && !CanReuseValue(instruction.Op)) return;
+                Sink(instruction.A, target); Sink(instruction.B, target); Sink(instruction.C, target);
+                moved[value.Id] = true; movedCount++;
+                (schedules[target] ??= []).Add(instruction);
+            }
+            bool StateUnchanged(Value value, int target)
+            {
+                int definition = analysis.BlockOf(value);
+                var pending = new Stack<int>(); pending.Push(target);
+                var visited = new HashSet<int>();
+                while (pending.TryPop(out int block))
+                {
+                    if (!visited.Add(block)) continue;
+                    ReadOnlySpan<IrInstruction> instructions = source.Blocks[block].Instructions;
+                    int first = block == definition ? analysis.PositionOf(value) + 1 : 0;
+                    for (int i = first; i < instructions.Length; i++)
+                        if (instructions[i].Op is IrOp.StoreState or IrOp.LoadMemory or IrOp.StoreMemory or IrOp.Service)
+                            return false;
+                    if (block == definition) continue;
+                    if (predecessors[block].Count == 0) return false;
+                    foreach (int previous in predecessors[block]) pending.Push(previous);
+                }
+                return true;
+            }
+        }
     }
 }
```

### src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

```diff
--- a/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs
+++ b/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs
@@ -261,7 +261,9 @@
                 flow = new ControlFlow(predicates);
             resultRegion = predicates;
             flow.VerifyValues(resultRegion);
-            return resultRegion;
+            IrRegion snapshots = SinkExitExpressions(resultRegion);
+            if (!ReferenceEquals(snapshots, resultRegion)) flow.VerifyValues(snapshots);
+            return snapshots;
         }
 
         private static IrRegion RemoveUnreachableBlocks(IrRegion region)
```

## Attribution CPU native en cours

- [ ] Terminer l'attribution CPU sans modifier les sources d'émulation.
  - [x] Ajouter ici le statut des collectes noyau : les deux essais exécutés sous le collecteur AMD n'ont fourni aucun événement CPU échantillonné ; ils sont invalides pour attribuer le CPU.
  - [x] Ajouter ici les résultats de `ComparaisonComplete.Release.Kernel`, lancé directement par le worker administrateur Kernel, sans collecte AMD simultanée : 1 660 images en 30,008921 s, soit 55,316884 FPS sous instrumentation ; aucune donnée CPU échantillonnée n'est présente dans l'ETL, y compris hors processus cible.
  - [x] Compléter ici le motif d'invalidité : zéro événement CPU Profile, malgré les événements processus, threads et images ; zéro événement perdu, trace non tronquée. Le retrait du collecteur AMD simultané ne résout pas l'absence de samples. Cette collecte ne fournit donc aucune attribution CPU exploitable et ne remplace pas les profils précédents. La cause de l'absence d'événements Profile reste à déterminer.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Trace.Analyse.cs` : employer le profil CPU de Windows Performance Recorder déjà présent, à la place de l'activation ETW manuelle ; arrêter et libérer uniquement la session créée par ce collecteur dans son `finally`.
  - [x] Ajouter ici le résultat du contrôle de couverture WPR : zéro événement CPU échantillonné également avec le profil CPU standard, malgré 12 033 472 événements, dont les changements de contexte et leurs piles ; zéro événement perdu, trace non tronquée. Les fichiers préexistants sont conservés ; aucun objet temporaire supplémentaire n'a été créé par cette analyse.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Trace.Analyse.cs` : calculer les intervalles CPU par thread à partir des changements de contexte déjà enregistrés, avec le temps hors CPU et les piles de sortie, sans nouvelle collecte.
  - [x] Ajouter ici la répartition CPU/hors CPU et les routes de sortie réellement observées ; ne pas assimiler un intervalle hors CPU à une attente matérielle sans examiner son état.
  - [x] Ajouter ici le contrôle de stabilité des images natives entre les exports de chauffe et de fin, pour vérifier l'attribution des adresses déjà échantillonnées : les 2 418 adresses sont identiques, sans ajout ni retrait ; les octets de chaque image et ses clés CPU/type/PC/mode/variant/continuation sont identiques aux deux bornes dans `ComparaisonComplete.Release.Native`. Ce contrôle ne démontre pas à lui seul l'absence de retrait/réinstallation identique entre les bornes.
  - [x] Ajouter ici le contrôle des bases μProf existantes : la base traduite `cpu.db` ne contient que 1 354 unités CPU_TIME pour le thread 46012, exactement les 1,354 s du CSV ; zéro `JITInstance`, zéro module de type JIT, zéro ligne de module inconnu. Le déficit n'est donc pas un simple filtre d'affichage CSV. Ce contrôle ne prétend pas retrouver les samples absents de la base traduite.
  - [x] Écrire ici la comparaison du chemin flottant émis avec l'ancien backend et Flycast : calculs de prédicats matérialisés, jonctions IR et perte du suivi des registres, détaillés ci-dessous ; la seule présence de contrôles flottants n'est pas nouvelle.
  - [x] Ajouter ici la comparaison WPR interpréteur : 2 364 images en 30,003806 s, soit 78,790004 FPS sous instrumentation. La trace signale 63 678 événements perdus ; les 28 088,799 ms CPU et 1 928,558 ms hors CPU calculés ne sont donc pas retenus comme une référence exacte comparable au dynarec sans perte. Les FPS sans collecteurs restent les références.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Native.Map.cs` : exporter, uniquement sur demande diagnostique et hors fenêtre de mesure, les recettes des blocs SH-4 chauds et leur IR avant/après l'optimiseur existant ; ne pas modifier ni installer du code dans le runtime mesuré.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs` : permettre l'export diagnostique après la chauffe et sortir par le `finally` existant, sans nouveau passage FPS ; reconstruire seulement le banc contre les DLL Release existantes.
  - [x] Ajouter ici les nombres d'instructions invitées, d'accès de validation du code et d'opérations IR des blocs réellement chauds, puis la réponse sur la validation répétée et sa correction nécessaire.
  - [x] Retirer de `Dreamcast.Fps.Native.Map.cs` et `Dreamcast.Fps.Reference.cs` uniquement l'instrumentation IR ajoutée dans cette étape et supprimer son fichier `Native.Hot.IR.json` après transcription des données utiles ; conserver l'export natif et les tests préexistants. Le banc Release est reconstruit sans cette instrumentation : zéro erreur, zéro avertissement. La DLL Chips conserve la même empreinte.
  - [x] Compléter ici la comparaison historique des helpers FIPR/FTRV et la portée des coûts mesurés : distinguer un calcul déjà présent d'un surcoût nouveau de raccordement.
  - [ ] Écrire ici l'attribution restante du parcours normal des blocs chauds, avant de choisir un remplacement de sources.
    - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Native.Map.cs` : exporter les instructions capturées et les offsets réels du contexte SH-4, hors fenêtre mesurée.
    - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Native.Rip.Sample.cs` : relever avec RIP le point d'instruction et le compteur prépayé, uniquement pour une région native SH-4 identifiée, en libérant les handles et en reprenant toujours le thread.
    - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Profile.Run.ps1` : permettre cette collecte PerfMon/EventPipe/adresses sans lancer simultanément AMD ou WPR ; conserver les autres modes existants.
    - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/Profiling/Surcouts/Dynarec/ComparaisonComplete.Release.Chemins/Native.Rip.Execution.Analysis.json` : agréger les positions par compteur prépayé et par opcode à partir des définitions existantes, sans nouvelle exécution de la machine.
    - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Native.Rip.Analyse.py` : repérer dans le désassemblage les séquences du résolveur mémoire, depuis leur chargement de racine jusqu'à l'accès aux données, puis écrire `Native.Memory.Ranges.json` pour attribuer les positions déjà capturées.
    - [x] Ajouter ici les positions réellement observées dans les corps d'instruction et dans l'entrée/fin de bloc, ainsi que l'identité et le surcoût de la collecte.
    - [ ] Retirer des trois fichiers ci-dessus uniquement les instruments ponctuels de cette étape après transcription ; conserver les collecteurs et résultats antérieurs.

Le worker Kernel administrateur est démarré et conservé avec les deux workers précédents. La collecte Release dynarec est terminée ; aucune correction des sources d'émulation n'est appliquée pendant cette étape. Même état initial et même DLL Release que les mesures précédentes ; 2 385 bindings après chauffe et en fin de fenêtre.

Le profil WPR CPU est ensuite enregistré avec succès sur la même charge : **1 695 images en 30,014647 s, soit 56,472429 FPS sous instrumentation**. WPR a confirmé la sauvegarde et ne reste pas en enregistrement. L'analyse confirme l'absence de samples CPU, mais les événements `CSwitch` et leurs piles sont présents ; ils permettent une analyse des intervalles d'exécution/hors CPU, distincte d'un profil d'instructions. Ces FPS ne constituent ni un gain de code ni une nouvelle référence sans collecteurs.

### Le thread d'émulation est-il principalement bloqué ?

**Non sur ce relevé.** Les changements de contexte couvrent la fenêtre complète de 30 044,332 ms entre les marqueurs de collecte. Le thread 51972 totalise 28 087,494 ms sur CPU (**93,49 %**) et 1 956,838 ms hors CPU (**6,51 %**) ; leur somme retrouve la fenêtre. Le processus totalise 31 164,635 ms CPU, tous threads confondus. Ces intervalles proviennent des changements de contexte, pas d'un nombre d'échantillons converti arbitrairement en temps.

| Route présente dans la pile de sortie du thread d'émulation | Temps hors CPU cumulé | Nombre de sorties |
| --- | ---: | ---: |
| `ManagedCore.PublishDreamcastVideo` → D3D11 → pilote NVIDIA | 1 602,855 ms | 5 138 |
| `AdvanceSampleService` → `AdvanceNativeSample` → `AicaSoundGenerator.Sample` → board `GdRom.ReadCddaSector` → attente de tâche | 261,480 ms | 2 314 |
| Autres sorties, préemptions comprises | 92,503 ms | — |

L'extraction utilise la pile du thread sortant (`BlockingStack`), pas la pile du thread entrant (`CallStack`). Le temps hors CPU comprend aussi le délai de remise en exécution : il n'est pas entièrement assimilé à une attente de périphérique. Même supprimer tout cet intervalle ne donnerait qu'un facteur théorique d'environ 1,07 à travail CPU inchangé, très loin du facteur nécessaire pour dépasser 150 FPS. Cela n'exclut pas les coûts CPU du rendu ou d'AICA ; cela exclut une explication dominante par une attente réelle du thread sur ce passage.

### La faible couverture μProf vient-elle simplement du CSV ?

**Non.** Lecture en accès `READ_ONLY` des bases DuckDB avec la bibliothèque déjà fournie par AMD, sans installation ni changement de leurs fichiers. Pour le PID 5396/thread 46012, `UnifiedSampleSeries` contient 1 354 lignes et une somme `CPU_TIME` de 1 354 unités à 1 ms. Les modules dominants sont CoreCLR (630 unités), le noyau (374), NVIDIA (144) et NTDLL (101). `JITInstance` est vide ; aucun module JIT ni ligne de module zéro ne permet de récupérer les adresses de notre code dynamique dans cette base. Les pourcentages du rapport μProf ne peuvent donc pas être présentés comme une décomposition de tout le coût SH-4. L'attribution de ce code repose sur les relevés d'adresses indépendants, avec leur surcoût déjà chiffré.

### Le chemin flottant a-t-il seulement conservé les contrôles de l'ancien backend ?

**Non : leur représentation et la conservation des valeurs ont changé.** L'ancien `ae54dc7f9c`, `Sh4.XbyakBaseCompiler.cs`, possède déjà `GuardTypedFloatingOperand` et la lecture/effacement de MXCSR par opération. Leur existence seule n'explique donc pas une régression nouvelle. En revanche, les contrôles anciens émettent directement les tests et sauts, en utilisant les registres flottants alloués pour le bloc.

Le frontend actuel `OrdinaryFloatingOperand` construit neuf opérations IR entières pour classifier un opérande avec zéro autorisé, hors constantes et chargement. Une addition à deux opérandes en construit donc dix-neuf avant la branche de sélection du chemin natif. Ce décompte décrit l'IR émis avant optimisation, pas un nombre d'instructions hôtes effectivement exécutées. Le backend x64 matérialise les résultats des comparaisons par `Compare`/`SetCondition` ; la fin du bloc IR les teste ensuite à nouveau pour brancher. `Binary` charge également ses deux opérandes, y compris les constantes, dans des registres ; il n'emploie pas ici les formes arithmétiques immédiates pourtant disponibles dans l'assembleur.

Les paires `BeginIf(condition)` / `BeginIf(Zero(condition))` créent deux embranchements et deux jonctions, même lorsque les deux chemins sont complémentaires. `EmitNativeFloating` ajoute son propre découpage pour le résultat et le service protégé. `ForwardLocals` remet le suivi de tous les champs à vide au début de chacun de ces blocs IR : il ne conserve pas les valeurs d'état entre ces frontières. Il faut donc examiner ensemble les prédicats, les frontières de contrôle et la conservation des registres, plutôt que traiter un bit FPSCR isolément.

Flycast (`core/rec-x64/rec_x64.cpp`, `x64_regalloc.h`, `xbyak_base.h`) effectue `DoAlloc` au niveau du bloc, `OpBegin`/`OpEnd` par opération et `Cleanup` après le bloc ; `genBinaryFOp` opère sur les registres flottants alloués. Ce modèle confirme le rôle de la conservation des valeurs sur le bloc, sans autoriser à supprimer les effets FPSCR observables de notre port. Le profil indépendant localise 61,05 % des positions du thread dans le code natif SH-4 ; cette différence structurelle concerne donc une route chaude réelle. Sa contribution chiffrée propre reste à isoler avant toute affirmation de gain.

### La validation des blocs RAM refait-elle un travail coûteux à chaque entrée ?

**Le code émet bien ce travail à chaque entrée normale** : `Sh4.Compilation.Compiler.cs` appelle `CheckCapturedCode` pour un bloc non `ReadOnly` possédant sa copie d'octets. `Sh4.Compilation.Code.Guard.cs` émet une suite de `LoadMemory` de 1/2/4/8 octets, puis leurs comparaisons et l'agrégation des différences. Ce n'est pas le fingerprint calculé seulement lors de l'installation dans Common. Chaque lecture repasse par la résolution mémoire générique du code natif.

L'ancien `ae54dc7f9c`, `Sh4.X64Recompiler.BlockChecks.cs`, possède aussi une vérification conditionnelle, mais elle accède directement au pointeur RAM et compare par SSE2/AVX2/AVX512 suivant le bloc et les capacités hôtes ; sa fin scalaire compare également directement la mémoire. L'invalidation sur écriture existe en parallèle dans `NotifyCodeWrite` / `BeforeCodeWrite`. Il reste à établir la présence et le volume de ces lectures sur les blocs chauds, puis la couverture réelle des écritures avant d'envisager de retirer un contrôle : aucune suppression aveugle n'est appliquée.

**Réponse vérifiée sur les dix blocs chauds : cette validation n'y est pas émise.** Les recettes exportées après chauffe portent toutes `ReadOnly=true` et zéro `LoadMemory` de `CodeSpace`, avant comme après optimisation. La piste est donc écartée pour ces blocs ; aucune suppression ni réécriture de leur validation n'est justifiée par ce relevé. L'analyse générale ci-dessus décrit un chemin existant, pas son activation dans ces blocs.

### Quel volume d'IR portent réellement les blocs chauds ?

Export diagnostique effectué après la chauffe, sans mesure FPS supplémentaire et sans installation de code supplémentaire dans le runtime. Les recettes SH-4 conservées par le frontend sont recompilées en IR séparément, puis traitées par l'optimiseur existant. SHA de la DLL Chips inchangé : `F7A8516B91B9EEDCCF5239D7C7510375AF496CDEC562D372DF43E037824276AE`. Clé de ces recettes : mode `0x40001`, variante `0x60000000`. Les tailles natives proviennent de la collecte d'adresses précédente, pour les mêmes PC/mode/variante et une continuation nulle.

| PC | Instructions invitées | IR optimisé hors constantes | Blocs IR | Branches IR | LoadState | StoreState | Lectures de validation du code | Octets natifs publiés |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 8C1697CE | 16 | 201 | 22 | 10 | 45 | 44 | 0 | 6 172 |
| 8C1697EE | 3 | 210 | 30 | 14 | 51 | 18 | 0 | 4 296 |
| 8C169818 | 16 | 475 | 72 | 35 | 102 | 50 | 0 | 13 356 |
| 8C16983A | 15 | 524 | 72 | 35 | 105 | 55 | 0 | 12 552 |
| 8C16985E | 16 | 267 | 42 | 20 | 55 | 39 | 0 | 9 820 |
| 8C16987E | 15 | 247 | 34 | 16 | 55 | 35 | 0 | 7 336 |
| 8C02C778 | 4 | 67 | 9 | 4 | 16 | 14 | 0 | 2 360 |
| 8C02C780 | 10 | 127 | 19 | 9 | 31 | 21 | 0 | 3 992 |
| 8C16EBC0 | 10 | 245 | 39 | 18 | 58 | 32 | 0 | 8 300 |
| 8C169E48 | 16 | 301 | 48 | 23 | 61 | 45 | 0 | 11 536 |

Ces nombres couvrent **tous les chemins statiques, y compris les services et sorties exceptionnels** ; ils ne sont ni des comptes dynamiques d'exécution ni la preuve que chaque champ est relu autant de fois à chaque passage. Les constantes IR sont exclues de la colonne principale puisqu'elles ne correspondent pas automatiquement à des instructions hôtes émises séparément.

Le bloc `8C1697EE` contient `FCMP/GT` (`F015`), un branchement et une copie de registre ; ses opérations SHIL sont `guard_sr`, `fsetgt`, `jcond`, `mov32`. Son IR optimisé contient 91 constantes, 51 `LoadState`, 18 `StoreState`, 46 `And`, 23 `Or`, 18 `Equal`, 11 `LessUnsigned`, 8 `LessSigned`, 18 extensions, deux sélections et quatre sites de service statiques : `RaiseException`, `FloatProtected` et deux `SynchronizeTime` sur les branches de sortie. L'IR Common n'expose actuellement aucune comparaison flottante : `fsetgt` est développé en opérations entières dans `Sh4.Compilation.Floating.cs`. Ce manque existe réellement ; ces seuls comptes ne prouvent cependant pas qu'il explique toute la perte globale.

Pour `8C16983A`, les trois calculs flottants SHIL sont une multiplication et deux FMAC ; l'IR contient bien un `FloatMultiply` et deux `FloatMultiplyAdd`, mais aussi 116 `And`, 69 égalités et six sites protégés statiques. Le bloc `8C169818` contient une FTRV, une division et une comparaison flottante ; FTRV reste un site de service. Ces recettes relient les observations de profil aux chemins précis à réduire, sans attribuer un gain aux corrections non encore écrites ou mesurées.

### Le calcul géré FIPR/FTRV est-il une régression nouvelle ?

**Le calcul lui-même était déjà géré à `ae54dc7f9c`.** `Sh4.X64.Recompiler.cs`, `GenerateTypedFloatingOpcode`, appelle `Sh4ShilCanonical.Compile` pour FIPR/FTRV sans exceptions activées. Dans `Sh4.ShilCanonical.cs`, `Execute_fipr` et `Execute_ftrv` appellent déjà `Sh4Interpreter.CalculateInnerProduct` avec la même boucle de quatre résultats pour FTRV. Le profil actuel démontre un coût de ce calcul, mais pas qu'il a été ajouté par la refonte. Le nouveau raccordement et ses transferts doivent être distingués du calcul historique ; remplacer ce seul calcul ne constitue pas encore une explication démontrée de la régression globale.

L'écart de référence reste **62,514129 FPS contre 86,781040 FPS** en Release sans collecteurs. Atteindre 150 FPS à charge identique demanderait de retirer environ 58,3 % du temps actuel ; 400 FPS environ 84,4 %. Ces valeurs sont des contraintes arithmétiques sur l'objectif, pas des gains annoncés. Elles interdisent d'attribuer le rétablissement attendu à une modification locale de quelques instructions sans établir un coût de cet ordre.

### Où les positions natives se situent-elles pendant l'exécution réelle ?

Collecte `ComparaisonComplete.Release.Chemins`, Release dynarec, PID 54252/thread 26716 : même DLL Chips `F7A8516B91B9EEDCCF5239D7C7510375AF496CDEC562D372DF43E037824276AE`, même état initial, même protocole de chauffe 10 s et mesure 30 s. AMD et WPR ne sont pas lancés pendant cette collecte : PerfMon et EventPipe fournissent les compteurs/métadonnées ; le lecteur externe relève RIP et, pour une région native SH-4 identifiée, le contexte invité pendant la même suspension. Il reprend le thread dans son `finally` et possède/libère ses handles.

Résultat sous instrumentation : **1 822 images en 30,001876 s, soit 60,729535 FPS**. L'écart au relevé précédent sans collecteurs est de −2,85 % ; une seule paire ne démontre pas à elle seule tout le surcoût causal des outils. Le lecteur compte 1 920 positions en 30,031879 s, soit environ 64 Hz réellement obtenus, et 595,744 ms cumulées dans ses suspensions/reprises. Il n'y a aucune erreur de contexte, aucune erreur de lecture et aucune suspension déjà présente. Les 1 124 positions dans des régions SH-4 possèdent toutes un point d'instruction identifiable ; aucun opcode correspondant ne change entre les exports de chauffe et de fin. Les autres positions sont attribuées séparément aux méthodes JIT et modules ; seules six positions restent non attribuées (0,31 %).

`InstructionPointOffset=400` et `PrepaidCyclesOffset=408` proviennent des constantes du binaire. Le compilateur écrit un compteur prépayé positif pour le corps du bloc, puis zéro avant `FinishGuestBlock`. Le zéro couvre donc l'entrée avant réservation et la fin après les instructions, ainsi que d'éventuelles sorties annulant la réservation ; il ne signifie pas une attente en temps réel.

| Groupe observé | Positions | Part de toutes les positions | Part des régions natives SH-4 |
| --- | ---: | ---: | ---: |
| Compteur prépayé nul : entrée/fin/sortie de bloc | 349 | 18,18 % | 31,05 % |
| Compteur prépayé positif : parcours associé à une instruction | 775 | 40,36 % | 68,95 % |
| Dont instruction mémoire, selon la table d'opcodes existante | 511 | 26,61 % | 45,46 % |
| Dont calcul ou comparaison flottante | 221 | 11,51 % | 19,66 % |
| Dont autres instructions et branchements | 43 | 2,24 % | 3,83 % |

Les sous-groupes par opcode comprennent les contrôles et transferts générés autour de l'instruction, pas seulement son opération utile. Ils ne constituent pas un chronométrage exact de chaque opcode. La méthode capture aussi l'entrée/fin de bloc sans la facturer artificiellement à la dernière instruction.

| Point invité chaud | Opcode | Instruction | Positions avec prépaiement positif |
| --- | --- | --- | ---: |
| 8C169840 | F012 | FMUL | 27 |
| 8C169846 | F12E | FMAC | 26 |
| 8C16984E | F12E | FMAC | 26 |
| 8C169828 | F323 | FDIV | 17 |
| 8C169834 | F135 | FCMP/GT | 16 |
| 8C02C77E | 5431 | MOV.L avec déplacement | 16 |
| 8C169830 | FB2A | FMOV.S vers mémoire | 16 |
| 8C169866 | F81A | FMOV.S vers mémoire | 16 |
| 8C169872 | F81A | FMOV.S vers mémoire | 15 |

### La résolution mémoire générique occupe-t-elle réellement le chemin actif ?

**Oui.** Le désassemblage est recoupé avec ces mêmes positions, sans nouveau test. Les séquences reconnues commencent au chargement de racine mémoire dans R13 et se terminent à l'accès aux données via RAX, conformément à `X64MemoryEmitter.ResolveAddress`. Elles excluent les contrôles d'adresse précédant cette racine et les copies d'état suivantes : elles ne représentent donc pas tout le parcours mémoire.

| Espace SH-4, ordre de `Sh4.Dynarec.Frontend` | Positions dans ces séquences | Instructions hôtes statiques par séquence reconnue |
| --- | ---: | ---: |
| RAM en lecture (`RamReadSpace`, index 1) | 123 | 21 |
| Store queues (`StoreQueueSpace`, index 2) | 99 | 41–42 |
| Espace virtuel, notamment écritures (`VirtualSpace`, index 0) | 64 | 35–36 |
| Espace de validation du code (index 3, hors des dix blocs chauds déjà exclus) | 1 | 33 |

Ces séquences totalisent **287 positions, soit 14,95 % de toutes les positions**, dont 283 avec prépaiement positif. Cinq positions tombent sur l'instruction terminale d'accès aux données elle-même ; cela ne signifie pas que la RAM ne coûte que cinq positions : les dépendances mémoire et la position d'interruption empêchent une telle attribution de latence instruction par instruction.

Le code explique le surplus : chaque accès recharge son adresse, parcourt les niveaux de pages, vérifie permissions et longueur, recharge le backing, puis son pointeur hôte. Les store queues utilisent un espace de 32 bits découpé en pages de 64 octets, d'où quatre niveaux de recherche pour deux buffers totalisant 64 octets. L'ancien backend pouvait accéder directement à ces buffers et à la RAM. La régression ne se réduit donc pas aux opérations flottantes : les accès mémoire et l'entrée/fin des blocs occupent ensemble une part majeure du parcours natif observé. Aucune suppression de permissions, de limites ou de suivi du code n'est appliquée à ce stade.

## Collectes complètes après retrait des changements Common

Rebuilds Debug et DebugOptimized terminés : zéro erreur, avertissement NU1900 sur la consultation des vulnérabilités NuGet. Sources d'émulation inchangées pendant cette campagne. Base `af521cc5b + worktree` ; SHA Chips Debug `CA99E2BDF0D72C76164288AEFB0B13C228E5A6C5963FF5C8850F6E717FCC8042`, DebugOptimized `74F247D2841DDF4C68F35B2D354C78DEC51C2BC64C423ABB05FEEEBB5350BBA0`.

Les quatre configurations sont collectées avec PerfMon, AMD μProf et dotnet-trace. Ces FPS sous profileurs sont distincts des FPS de référence sans instrumentation. L'analyse des piles, de la fenêtre CPU et de la couverture native doit être terminée avant de considérer le diagnostic complet. DebugOptimized active l'optimisation, mais conserve les symboles `DEBUG` et `DEBUG_OPTIMIZED` (`Directory.Build.props`). Les collectes DebugOptimized sont prioritaires pour la comparaison des coûts.

| Configuration | Mode | Images | Durée | FPS sous profileurs | Collectes enregistrées | Attribution vérifiée |
| --- | --- | ---: | ---: | ---: | --- | --- |
| Debug | Interpréteur | 255 | 30,091489 s | 8,474157 | PerfMon, μProf, EventPipe | À analyser |
| DebugOptimized | Interpréteur | 2 350 | 30,005201 s | 78,319755 | PerfMon, μProf, EventPipe | À analyser |
| DebugOptimized | Dynarec | 1 546 | 30,002231 s | 51,529501 | PerfMon, μProf, EventPipe | À analyser |
| Debug | Dynarec | 479 | 30,007655 s | 15,962593 | PerfMon, μProf, EventPipe | À analyser |

Dans cette paire sous profileurs, le dynarec DebugOptimized est **34,21 % plus lent** que l'interpréteur. Les empreintes d'état et d'image initiaux sont identiques. Les relevés du cache SH-4 contiennent 2 385 bindings après chauffe et en fin de fenêtre ; ce sont des cardinalités, pas un compteur exhaustif de compilations. Cette comparaison ne démontre pas à elle seule la cause de l'écart.

| Coût CPU normalisé sur l'intervalle PerfMon mesuré | Debug interpréteur | Debug dynarec | DebugOptimized interpréteur | DebugOptimized dynarec |
| --- | ---: | ---: | ---: | ---: |
| Processus, ms CPU/image | 120,032 | 62,837 | 13,088 | 19,531 |
| Thread principal d'émulation, ms CPU/image | 109,854 | 56,791 | 11,073 | 17,261 |
| Thread identifié | 40328 | 46880 | 43364 | 47368 |

La normalisation utilise les deltas CPU et les timestamps réels des échantillons compris dans la fenêtre ; elle n'est pas un chronométrage individuel de chaque image. Le filtrage final compare des timestamps explicitement UTC. Le premier calcul PowerShell incluait le premier point après la fin : la conversion de `Measured.txt` en heure locale était comparée aux dates UTC du JSON sans normalisation de fuseau. Les chiffres ci-dessus corrigent ce filtre ; les fichiers bruts sont conservés. En DebugOptimized, l'excès CPU du thread d'émulation est d'environ **56 %**. Les parts de piles tous threads ne sont pas utilisées comme parts de CPU : elles comprennent les threads en attente.

| Événements et compteurs runtime pendant les collectes | Debug interpréteur | Debug dynarec | DebugOptimized interpréteur | DebugOptimized dynarec | Release interpréteur | Release dynarec |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Démarrages GC observés | 4 | 22 | 63 | 42 | 53 | 34 |
| Somme des incréments de pauses GC, ms | 14,144 | 16,578 | 24,344 | 17,770 | 24,283 | 16,821 |
| Somme des incréments d'allocation, Mo décimaux | 334,094 | 780,296 | 3 090,452 | 2 041,421 | 2 651,682 | 1 764,742 |
| Démarrages de contention observés | 2 | 6 | 12 | 15 | 24 | 24 |

Les compteurs runtime sont publiés à une seconde ; leurs intervalles peuvent chevaucher légèrement les bornes. Les événements d'allocation ne sont pas interprétés comme un suivi exhaustif objet par objet. Les pauses GC représentent moins de 0,1 % de ces fenêtres : elles ne suffisent pas à expliquer la chute. Cela ne déclare pas nul le CPU de collecte en arrière-plan ni le coût des allocations.

La couverture μProf du code dynamique reste insuffisante prise isolément : en Release dynarec, son rapport attribue 1,354 s au thread 46012, alors que PerfMon mesure 25,922 s CPU sur les 28,726 s encadrées par ses points. La fenêtre μProf est même plus large. Ses pourcentages ne sont donc pas utilisés pour prétendre répartir tout le CPU natif ; l'attribution par adresses JIT/images dynarec complète ce trou.

Les quatre rapports μProf et extractions EventPipe sont produits. Une collecte complémentaire Release conserve les PDB portables, sans symbole `DEBUG`, et associe positions RIP, carte des images natives et métadonnées JIT. Elle conserve GC/contention/compteurs runtime mais retire le SampleProfiler .NET pour ne pas imposer ses suspensions de piles. Le rapprochement des adresses permettra d'attribuer le code dynamique que les seuls rapports μProf ne résolvaient pas. Cette collecte est distincte du protocole à trois profileurs ci-dessus ; ses FPS ne seront pas comparés directement à ceux de ce tableau.

| Release avec symboles, μProf/PerfMon/EventPipe métadonnées/positions RIP | Images | Durée | FPS instrumentés | Attribution |
| --- | ---: | ---: | ---: | --- |
| Interpréteur | 2 019 | 30,005252 s | 67,288219 | À analyser |
| Dynarec | 1 348 | 30,009016 s | 44,919834 | À analyser |

DLL Chips Release : `F7A8516B91B9EEDCCF5239D7C7510375AF496CDEC562D372DF43E037824276AE`. Les quatre traces Debug/DebugOptimized ont zéro événement perdu et ne sont pas tronquées. Cela valide leur intégrité, pas une attribution exhaustive du natif.

| Même DLL Release, sans collecteurs, protocole FPS existant | Images | Durée | FPS |
| --- | ---: | ---: | ---: |
| Interpréteur | 2 604 | 30,006554 s | 86,781040 |
| Dynarec | 1 876 | 30,009216 s | 62,514129 |

Le passage instrumenté interpréteur à 67,288219 FPS est 22,46 % plus bas que cette mesure sans collecteurs. La publication des coûts doit donc préciser cette perturbation ; les FPS instrumentés ne remplacent pas le débit réel sans profilage. Les empreintes initiales et la DLL sont identiques.

Le passage instrumenté dynarec à 44,919834 FPS est 28,14 % plus bas que son passage sans collecteurs. Sans instrumentation, le dynarec est 27,96 % plus lent que l'interpréteur sur ces passages. La collecte est utile à l'attribution, mais sa perturbation diffère entre modes ; les positions relevées ne doivent donc pas être converties arbitrairement en temps exact par instruction.

### Attribution des adresses Release : code JIT et images dynarec

Les métadonnées JIT de la même capture sont maintenant rapprochées des positions RIP du thread d'émulation, en plus de la carte des images natives. Interpréteur : 16 109 positions, zéro erreur de contexte, 684,486 ms cumulées dans les opérations de suspension/reprise. Dynarec : 16 332 positions, zéro erreur, 642,758 ms. Les fréquences effectives sont d'environ 537 et 544 positions/s ; elles ne sont pas supposées identiques à un pas nominal. Aucun SampleProfiler .NET n'est activé dans ces deux traces ; zéro événement perdu, traces non tronquées.

| Adresse attribuée à | Interpréteur | Dynarec |
| --- | ---: | ---: |
| Images natives SH-4 | 0 % | 61,05 % |
| Méthodes JIT SH-4 | 66,13 % | 18,72 % |
| Images natives ARM7 | 0 % | 2,22 % |
| Méthodes JIT ARM7 | 18,75 % | 0,29 % |
| Méthodes JIT Common Dynarec | 0 % | 2,61 % |
| Méthodes JIT AICA hors ARM7/DSP | 0,54 % | 0,31 % |
| Méthodes JIT Holly | 0,92 % | 1,80 % |
| Méthodes JIT board/livraison vidéo | 1,75 % | 1,69 % |
| Adresses non attribuées | 2,27 % | 0,34 % |

Les autres positions appartiennent notamment à ntdll, coreclr et au pilote vidéo. Ce sont des positions du thread, incluant des attentes possibles ; les parts ne sont pas annoncées comme des durées CPU exactes. La couverture native n'est plus masquée entièrement sous `NativeRuntime.Invoke`.

Dans la capture dynarec, les méthodes gérées chaudes comprennent `CalculateInnerProduct` (1 489 positions, 9,12 % de l'ensemble), `FloatInnerProduct` (371, 2,27 %), `FloatTransform` (344, 2,11 %) et `FloatTransformService` (90, 0,55 %). Il s'agit de comptages exclusifs par adresse, pas de pourcentages inclusifs additionnés. Le poste des images natives SH-4 reste le plus grand : le désassemblage doit l'attribuer avant de considérer ces seuls helpers comme l'explication complète.

Les premières images natives chaudes débutent en `8C16983A` (12 552 octets, 1 150 positions), `8C169818` (13 356 octets, 1 018), `8C16985E` (9 820 octets, 717) et `8C16987E` (7 336 octets, 623). Ces tailles comprennent les plages publiées relevées par le banc ; elles ne sont pas des nombres d'instructions invitées.

Le désassemblage couvre **10 374 positions natives sur 10 374**, toutes unités natives confondues dans cette capture. Les objets COFF temporaires supplémentaires ont été supprimés après extraction ; le résultat autonome est `Native.Instructions.Analysis.json`.

| Groupe d'instructions portant les positions natives | Positions | Part des positions natives |
| --- | ---: | ---: |
| Opérations sur registres/immédiats hors calcul flottant | 5 806 | 55,97 % |
| Branches et appels | 1 511 | 14,57 % |
| Accès via RBX, état invité dans le layout x64 | 1 478 | 14,25 % |
| Autres opérandes mémoire | 864 | 8,33 % |
| Accès via R15, contexte runtime dans le layout x64 | 524 | 5,05 % |
| Instructions de contrôle flottant | 184 | 1,77 % |
| Calculs flottants SSE/FMA reconnus | 7 | 0,07 % |

Au total, 5 497 positions portent un `mov` (53,0 % des positions natives), dont 1 707 mouvements d'immédiats et 1 194 mouvements entre registres selon les opérandes désassemblées. Ces comptages ne prouvent pas que chaque mouvement est inutile : il faut distinguer effets architecturaux, préparation des services et mouvements imposés par la sélection/allocation native. Les positions observées ne sont pas des latences individuelles ; une faible part sur les calculs flottants ne signifie pas une absence d'exécution de ces instructions.

Premier relevé : `Profiling/Surcouts/Interpreter/ComparaisonComplete.Debug`. État initial machine `B494C322455011ECE46B6EC88F23F0EA132A69FF6AD6523912D326EC4AFD1078`, image initiale `025332C1BD699CCD48240F02B9A6A9F3E50A0169C9C628586AF2B561E170C895`. Les deux workers administrateurs sont restés ouverts.

## État après le retrait des modifications Common

Le worktree vérifié après le retrait utilisateur ne contient plus les changements de résolution d'adresse constante x64 ni de `ClearFloatingStatus` Intel. Les résultats « Optimisation 2 » à « Optimisation 5 » ci-dessous décrivent des versions historiques ; ils ne sont pas des mesures du worktree après ce retrait. Les différences SH-4 encore présentes concernent la révision frontend, la revalidation après `FloatProtected` et la publication ordinaire du FPSCR. Aucun résultat à 65,80 FPS ne valide cette combinaison après retrait des changements Common.

### Le runtime ferme-t-il sa session à chaque bloc natif déjà disponible ?

**Non : ce mécanisme est correct sur ce point.** `NativeRuntime.RunCore` appelle `Invoke`, qui entre dans la mémoire, l'arène et `ExecutionStorage`, puis appelle la frame native. `DispatchConstant` et `DispatchDynamic` poursuivent les blocs depuis cette frame sans revenir à `RunCore`. Les verrous de l'arène, références SafeHandle et initialisations de session ne sont donc pas répétés à chaque bloc chaîné. Le runtime reprend la boucle gérée sur `CodeMissing`, puis installe une région uniquement si `BindingDomain.TryGet` échoue. Cela n'exclut pas un défaut dans les sorties produites par le frontend ou le backend ; cela exclut l'hypothèse d'une fermeture systématique imposée par cette boucle pour chaque bloc disponible.

### Le cache recalcule-t-il une empreinte et revalide-t-il toutes les dépendances à chaque exécution native ?

**Non : ce parcours n'est pas payé à chaque bloc chaîné.** `Fingerprint` est appelé dans `Install`, et la validation `_validate` des dépendances se trouve dans `BindingDomain.Install`. `TryGet` consulte l'entrée publiée ; les transitions natives utilisent la table d'adresses. L'invalidation parcourt les dépendances lors d'une demande d'invalidation, pas à chaque saut natif. Aucun retrait de ces protections n'est justifié pour accélérer le chemin natif stable.

### La comparaison avec Flycast justifie-t-elle de retirer la publication FPSCR ?

**Non.** La référence locale `core/rec-x64/xbyak_base.h` émet les opérations ordinaires via `genBinaryFOp` et les registres de son allocateur ; `rec_x64.cpp` encadre les opérations d'un bloc par `DoAlloc`, `OpBegin`, `OpEnd`, `Cleanup`. Mais l'ancien RML `ae54dc7f9c`, dans `Sh4.XbyakBaseCompiler.cs`, possédait déjà `EmitScalarInstructionWithStatus` : effacement MXCSR, calcul, lecture des drapeaux et publication des causes FPSCR. Ce travail existait donc dans l'ancien moteur rapide. Sa seule présence actuelle ne prouve pas qu'il explique la régression et ne justifie pas de supprimer les effets observables SH-4.

Ces conclusions ferment seulement les hypothèses indiquées. Le coût dominant visible sous l'invocation native SH-4 reste à attribuer au parcours exécuté ; les anciens rapports μProf ne couvrent pas suffisamment ce code pour constituer cette attribution complète.

## Référence réellement exécutée

- Code : `7192486ef + worktree`, configuration Debug dynarec.
- Banc : `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs`.
- Build : `artifacts/Tests_Machines/Sega/Dreamcast/Current/Debug`.
- DLL Chips du dernier passage dynarec : `B8E1FF8139FC708AFAA3D39F2EE05996BC77B198A5FE95612302460E6300B34B`.
- Scénario : Mortal Kombat Gold PAL, Practice, Cyrax/Baraka, Church ; même sauvegarde et même préparation que le banc FPS.
- Protocole existant : 10 s de chauffe, puis 30 s de mesure.
- Dernier passage sans profileur : 597 images en 30,0167682 s, soit **19,888883 FPS**. Debug interpréteur : 299 images en 30,0257909 s, soit **9,958106 FPS**.
- La campagne FPS des autres configurations a été interrompue à la demande utilisateur pour rechercher le défaut.

Le tableau FPS historique conserve 20,292 FPS en Debug dynarec. Le JSON préexistant `Dreamcast.Blocs16.Debug.Dynarec.json` contient toutefois un autre passage à 19,470324 FPS. Ces références ne sont donc pas interchangeables pour attribuer une variation précise au dernier lot. Le problème de faible débit reste entier.

## Informations déjà présentes dans le dernier résultat

| Observation | Valeur | Portée |
| --- | ---: | --- |
| Images avec dernière exécution SH-4 native positive | 597 | Échantillonnage à chaque image, pas un nombre d'entrées natives |
| Images avec dernière exécution ARM7 native positive | 597 | Même limite |
| Images avec dernière exécution DSP native positive | 0 | DSP arrêté au dernier relevé ; ne prouve pas une absence d'activité pendant tout le passage |
| Bindings SH-4 après chauffe | 2 347 | Cardinalité de `_compiled` |
| Bindings SH-4 en fin de mesure | 2 385 | +38 pendant le passage ; pas un compteur exhaustif de compilations/évictions |
| Domaines SH-4 | 7 | À la chauffe et en fin de mesure |
| Dernière exécution SH-4 | 11 883 | Compteur invité du dernier appel, pas des instructions x64 |
| Dernière exécution ARM7 | 1 172 | Compteur invité du dernier appel |

## Collectes demandées

| Source | Données recherchées | État |
| --- | --- | --- |
| PerfMon | CPU processus et threads, mémoire, fautes de pages, changements de contexte et attentes disponibles | Préparation |
| dotnet-trace / EventPipe | Piles CPU gérées, GC, allocations échantillonnées, contention, événements runtime | Préparation |
| AMD μProf | Piles CPU et code natif, répartition hôte/JIT/code généré selon les symboles disponibles | Préparation |
| Lecture et relevés ciblés | Instructions invitées, blocs, services, reprises, invalidations et routes matérielles | Inventaire des points existants |

## Première collecte synchronisée reçue

- Processus testé : PID 48064 ; début de la mesure : `2026-12-22T01:01:46.2723395Z`.
- Passage instrumenté : **478 images en 30,0021166 s**, soit **15,932209 FPS**. Le résultat sans profileur reste 19,888883 FPS ; les deux valeurs ne sont pas assimilées.
- SHA Chips identique au passage sans profileur : `B8E1FF8139FC708AFAA3D39F2EE05996BC77B198A5FE95612302460E6300B34B`.
- État et image initiaux identiques au banc de référence.
- Exécution native SH-4 et ARM7 observée sur les 478 images ; dernière observation DSP nulle et DSP arrêté au terme du passage.
- μProf : commande de collecte terminée avec succès, statut administrateur `Done`.
- EventPipe : collecte terminée ; profil Windows `dotnet-sampled-thread-time`, runtime GC/contention/threading/JIT/loader et compteurs `System.Runtime`, tampon de 512 Mio.
- Données : `artifacts/Tests_Machines/Sega/Dreamcast/Profiling/Surcouts/Dynarec/Optimisation1/` (`Cpu.nettrace`, `PerfMon.json`, `Bench.Result.json`, `AMD/`).

Les synthèses de piles et les compteurs détaillés seront ajoutés à partir de ces données. La présence des fichiers n'est pas encore une validation de leur qualité ni de la résolution des régions natives générées.

Outils trouvés : `C:\Users\overt\.dotnet\tools\dotnet-trace.exe`, `C:\Program Files\AMD\AMDuProf\bin\AMDuProfCLI.exe`, `logman.exe`, `typeperf.exe`. Le banc dispose déjà de la synchronisation `RML_PROFILE_DIRECTORY` avec les jalons `Ready`, `Go`, `Measured` et `Stopped`, pour démarrer la collecte après chauffe.

Deux PowerShell administrateur sont démarrés et leur jeton élevé est confirmé : PID 41848 pour AMD μProf et PID 54348 pour les compteurs. Leurs commandes et états sont dans `Temporary/Admin.Native` et `Temporary/Admin.Counters`. À la demande utilisateur, ces deux processus restent disponibles entre les tests ; chaque processus de collecte enfant reste borné à sa mesure et est libéré à son terme.

Premier essai de collecte non exploitable : `dotnet-trace` 10.0.750501 refuse `cpu-sampling` avec la commande Windows `collect` (ce profil est réservé à `collect-linux`). Le profil fourni pour Windows est `dotnet-sampled-thread-time`. L'arrêt de cet essai a précédé l'attachement μProf ; son erreur d'attachement ne constitue donc pas une preuve d'indisponibilité du profileur. La synchronisation est corrigée pour attendre un premier relevé de compteurs avant d'armer les deux collecteurs de piles. Les fichiers de compteurs incomplets de cet essai ne sont pas utilisés comme mesures.

## Attribution des temps

Les temps inclusifs et exclusifs seront distingués : le temps d'AICA appelé depuis le SH-4 ne doit pas être additionné une seconde fois au total SH-4 inclusif. Un échantillon de pile n'est pas un nombre exact d'appels. Une instruction ou un bloc non résolu par les symboles ne recevra pas une durée inventée ; les compteurs ou chronométrages ciblés seront distingués de l'échantillonnage, ainsi que leur perturbation.

Les unités à suivre sont le SH-4, l'ARM7DI et le DSP intégrés à AICA, la synthèse AICA hors dynarec, Holly/PowerVR2, les transferts mémoire/DMA, le scheduler, les médias et les sorties hôte. Leur présence dans ce périmètre ne signifie pas qu'elles ont toutes un coût établi.

## Comparaison des modes demandée

La même collecte PerfMon + EventPipe + AMD μProf sera utilisée dans les quatre configurations ci-dessous, avec la même scène, les mêmes durées et le même rendu. Les données détaillées seront attribuées par thread et bornées à la mesure ; les threads en attente ne seront pas assimilés à du CPU consommé.

| Mesure | Debug interpréteur | Debug dynarec | DebugOptimized interpréteur | DebugOptimized dynarec |
| --- | ---: | ---: | ---: | ---: |
| FPS sans profileur disponibles | 9,958106 | 19,888883 | — | — |
| FPS pendant la collecte comparable des trois outils | 8,325637 | 15,653221 | 73,313187 | 50,322285 |
| CPU processus par image, normalisé sur l'intervalle PerfMon | 122,081 ms | 63,308 ms | 13,766 ms | 19,308 ms |
| CPU du thread d'émulation par image, même normalisation | 112,933 ms | 58,440 ms | 11,706 ms | 16,772 ms |
| Mémoire privée moyenne | 353,328 Mio | 272,199 Mio | 233,108 Mio | 250,772 Mio |
| Allocations EventCounter | 328 628 248 octets | 771 575 160 octets | 2 894 028 240 octets | 1 993 845 648 octets |
| Pauses GC cumulées EventCounter | 15,51 ms | 15,10 ms | 21,95 ms | 18,95 ms |
| Contentions Monitor comptées | 4 | 1 | 11 | 15 |

### Première qualité des compteurs

La collecte Debug interpréteur couvre `01:15:40.0709687Z` à `01:16:10.1368949Z` : 250 images en 30,0462398 s. La DLL Chips est identique à celle du passage dynarec. EventPipe contient 435 792 événements, zéro événement perdu et aucune troncature. Le relevé PerfMon de ce passage a échoué sur des chemins de compteurs PDH non disponibles : il n'est pas présenté comme une collecte complète des trois outils. Le collecteur sélectionne désormais les six compteurs processus vérifiés au lieu de demander tous les compteurs du catalogue.

Sur les 19 933 piles du thread d'émulation 53508, un classement exclusif par route donne :

| Route | Debug interpréteur : échantillons | Part du thread |
| --- | ---: | ---: |
| SH-4 interpréteur, accès mémoire et comptabilisation | 16 761 | 84,09 % |
| AICA, ARM7 et synthèse | 2 363 | 11,85 % |
| Holly/PowerVR2 | 791 | 3,97 % |
| Autres | 18 | 0,09 % |

Le SH-4 domine donc aussi le passage interpréteur. La part relative AICA est plus élevée dans ce mode ; ces parts ne constituent pas une comparaison de durées absolues par instruction, puisque les deux passages n'exécutent pas le même nombre d'images. Les premiers postes exclusifs visibles comprennent `Sh4Interpreter.Run` (3 239 piles), `Sh4AddressSpace.Read16` (980), `Sh4Cycles.CountCycles` (680) et `CalculateInnerProduct` (630). Les appels inclusifs imbriqués ne sont pas additionnés à ces postes.

Le passage DebugOptimized interpréteur est terminé : **2 200 images en 30,0082438 s, soit 73,313187 FPS** avec les collecteurs. État et image initiaux identiques ; SHA Chips `39B45A240DAFD2BEB84965A91C1998FF2E570FDF7AF23577D3B3675C984387E8`. PerfMon, EventPipe et μProf ont terminé. Les compteurs et piles restent à extraire. Ces FPS instrumentés ne remplacent pas une mesure sans profileur.

Le passage DebugOptimized dynarec termine à **1 510 images en 30,0065868 s, soit 50,322285 FPS**, avec les mêmes identités initiales et la même DLL Chips DebugOptimized. Le débit est inférieur de **31,36 %** à l'interpréteur sous ce protocole. Les bindings SH-4 restent à 2 385 et les domaines à sept après chauffe et en fin de mesure ; ce relevé de cardinalité ne démontre pas à lui seul zéro compilation ni zéro remplacement. DSP arrêté au terme du passage.

Première extraction PerfMon DebugOptimized interpréteur : 26 relevés, dont 25 dans la fenêtre ; leurs extrémités couvrent 29,8951006 s et 30,171875 s CPU processus. Le thread d'émulation 48244 cumule 25,65625 s CPU sur cet intervalle. Mémoire privée moyenne sur ces relevés : 233,108 Mio. Le pas PDH réel est supérieur à une seconde sur certains relevés : les durées utilisées sont celles enregistrées, pas un pas supposé.

EventPipe DebugOptimized interpréteur : 465 128 événements, zéro perdu, aucune troncature. Sur 19 892 piles du thread d'émulation : SH-4 13 508 (67,91 %), AICA/ARM7/synthèse 4 221 (21,22 %), Holly/PowerVR2 556 (2,80 %), autres 1 607 (8,08 %). Les proportions changent avec la vitesse du SH-4 et ne doivent pas être comparées comme si chaque passage exécutait le même nombre d'images.

EventPipe DebugOptimized dynarec : 463 973 événements, zéro perdu, aucune troncature. Sur 19 852 piles du thread d'émulation : natif SH-4 15 322 (77,18 %), natif ARM7 529 (2,66 %), AICA géré 453 (2,28 %), SH-4 géré 326 (1,64 %), Holly/PowerVR2 871 (4,39 %), autres 2 351 (11,84 %). Le poste natif SH-4 reste dominant avec l'optimisation du JIT ; il n'est donc pas expliqué uniquement par la compilation Debug des couches gérées.

| Compteurs DebugOptimized | Interpréteur | Dynarec |
| --- | ---: | ---: |
| Intervalle entre premiers/derniers relevés retenus | 29,895101 s | 29,991433 s |
| CPU processus sur cet intervalle | 30,171875 s | 29,140625 s |
| CPU thread d'émulation sur cet intervalle | 25,656250 s | 25,312500 s |
| CPU processus normalisé par image | 13,766394 ms | 19,308178 ms |
| CPU émulation normalisé par image | 11,706068 ms | 16,771715 ms |
| Mémoire privée moyenne | 233,108 Mio | 250,772 Mio |
| Allocations EventCounter pendant la fenêtre | 2 894 028 240 octets | 1 993 845 648 octets |
| Pauses GC cumulées EventCounter | 21,95 ms | 18,95 ms |
| Contentions Monitor comptées | 11 | 15 |

Normalisation CPU : delta CPU / durée réelle entre relevés / FPS du passage. Ce n'est pas le chronométrage exact d'une image individuelle. Les allocations ramenées au nombre d'images sont proches dans les deux modes (environ 1,32 Mo/image) ; la seule quantité globale d'allocations ne distingue donc pas le défaut dynarec. Les pauses GC représentent moins de 0,1 % des 30 s de mesure.

Dans ce dépôt, `DebugOptimized` active `Optimize=true` mais conserve les constantes `DEBUG` et `DEBUG_OPTIMIZED` (`Directory.Build.props`). Cette comparaison isole surtout l'effet de l'optimisation du code géré ; elle ne supprime pas tous les diagnostics conditionnels Debug.

Le nouveau passage Debug interpréteur avec PerfMon réparé donne **8,325637 FPS** (250 images en 30,0277308 s), proche du premier passage à 8,320509 FPS. Les traces anciennes restent disponibles ; les valeurs détaillées comparables utiliseront la nouvelle collecte.

Le passage Debug dynarec avec PerfMon réparé donne **15,653221 FPS** (470 images en 30,0257694 s). Intervalle PerfMon retenu : 29,532347 s ; CPU processus : 29,265625 s ; CPU du thread d'émulation 45904 : 27,015625 s. Le passage interpréteur comparable couvre 29,131580 s entre relevés, 29,609375 s CPU processus et 27,390625 s CPU sur le thread 52408.

### Routes des quatre passages comparables

Chaque pile du thread principal est classée une seule fois. L'ordre de classement sépare les invocations natives ARM7 des invocations SH-4, puis les routes AICA, Holly et compilation. Ces pourcentages décrivent les piles observées, pas des compteurs d'appels.

| Route | Debug interpréteur | Debug dynarec | DebugOptimized interpréteur | DebugOptimized dynarec |
| --- | ---: | ---: | ---: | ---: |
| SH-4 géré | 84,27 % | 3,13 % | 67,91 % | 1,64 % |
| SH-4 sous invocation native | — | 73,53 % | — | 77,18 % |
| ARM7 sous invocation native | — | 2,02 % | — | 2,66 % |
| AICA géré, ARM7 interprété inclus | 11,67 % | 1,15 % | 21,22 % | 2,28 % |
| Holly/PowerVR2 | 4,02 % | 11,26 % | 2,80 % | 4,39 % |
| Compilation identifiée | — | 1,54 % | — | 0,00 % |
| Autres | 0,03 % | 7,37 % | 8,08 % | 11,84 % |

Les zéros d'échantillonnage ne prouvent pas zéro appel. Les chemins natifs non résolus restent à détailler. Le gain de DebugOptimized est beaucoup plus fort sur l'interpréteur : environ ×8,81, contre ×3,21 sur le dynarec. Le défaut de débit dynarec subsiste donc lorsque le JIT optimise le code géré.

### Comparaison μProf : couverture insuffisante du code dynamique

Les quatre rapports détaillés `AMD.Report/Full.csv` sont produits. Ils révèlent la même limite dans les deux moteurs : l'agent CLR n'était pas chargé au lancement (`cpuAgentCount=0` dans les sessions), et les rapports n'attribuent qu'une petite fraction du CPU du thread d'émulation.

| Mesure de couverture | Debug interpréteur | Debug dynarec | DebugOptimized interpréteur | DebugOptimized dynarec |
| --- | ---: | ---: | ---: | ---: |
| CPU attribué par le rapport μProf, processus entier | 9,375 s | 10,368 s | 12,438 s | 12,289 s |
| CPU attribué par μProf, thread d'émulation | 0,504 s | 1,096 s | 1,248 s | 1,754 s |
| CPU thread d'émulation relevé par PerfMon, intervalle retenu | 27,391 s | 27,016 s | 25,656 s | 25,313 s |

Les fenêtres μProf incluent une marge autour de la mesure et ne sont pas exactement les intervalles PerfMon ; cet écart de durée ne peut cependant pas expliquer les dizaines de secondes CPU manquantes. Les pourcentages μProf des modules résolus ne seront donc pas utilisés pour attribuer la lenteur à `coreclr.dll` ou au noyau. La collecte est terminée ; la résolution du code JIT et du code produit par Common reste nécessaire pour détailler le poste dominant.

La base SQLite issue de la retraduction du passage DebugOptimized dynarec confirme que le rapport n'a pas simplement masqué une catégorie « inconnue » récupérable : ses 12 289 échantillons pondérés ne contiennent que les modules hôte recensés, dont 1 754 sur le thread principal. Un nouveau relevé ciblé charge donc l'agent CLR installé dès le démarrage du processus, conformément à la [documentation AMD](https://docs.amd.com/r/en-US/57368-uProf-user-guide/8.1.-Profiling-a-.NET/CLR-Application?contentId=Py2YeWAy2SmaAGbRtlBNQQ). Le CLSID est lu dans le registre local : `{5CCA1F53-B548-4D4D-845C-E8C0D86ED5F3}`. Les variables de profilage sont limitées au processus testé, sans modification de l'environnement système. Ce relevé d'attribution supplémentaire restera distinct de la comparaison des quatre configurations ci-dessus.

Résultat de ce contrôle : le module `AMDClrProfAgent.dll` est effectivement chargé dans le PID 33424, vérifié pendant l'exécution. La session μProf conserve néanmoins `cpuAgentCount=0` et le rapport n'attribue toujours pas correctement le code dynamique. Le chargement de la DLL seul ne résout donc pas le problème d'attribution. Ce contrôle donne 43,104085 FPS avec instrumentation supplémentaire et une chauffe moins avancée (1 663 bindings SH-4 après chauffe, 2 385 en fin de passage) ; il n'est pas ajouté à la comparaison équivalente des quatre modes ni présenté comme une régression du moteur. Aucune correction du moteur n'a été appliquée pendant ces comparaisons.

Les quatre collectes comparables, leurs `Comparaison.Summary.json`, piles et rapports μProf sont conservés dans `Profiling/Surcouts/{Interpreter,Dynarec}/Optimisation1.Comparaison/` pour Debug et `Optimisation1.DebugOptimized/` pour DebugOptimized. La comparaison établit le poste principal SH-4 et l'écart de coût par image ; elle ne permet pas encore de nommer une instruction native, une boucle ou un bloc précis responsable des 73–77 % sous invocation SH-4. Ce point reste ouvert et ne constitue pas un correctif achevé.

### Réparation du protocole d'attribution natif

**Le mode d'attachement empêche-t-il l'intégration de l'agent CLR ?** Le chargement manuel a été vérifié mais n'a pas produit de données JIT dans la session. Le contrôle suivant laisse donc μProf lancer `dotnet.exe` et le banc, comme le prévoit sa documentation de lancement .NET. Le banc reçoit son dossier de synchronisation en argument lorsque la variable `RML_PROFILE_DIRECTORY` n'est pas présente ; la scène et la boucle de mesure sont conservées. Seul le banc a été reconstruit en 4,25 s, sans dépendances : aucun changement de puce ou de Common. Le résultat restera un relevé d'attribution séparé (`Optimisation1.DebugOptimized.Launch`).

Le lancement par μProf est effectué. L'invocation initiale a révélé que μProf reconstruit la commande cible : ses chemins contenant des espaces doivent conserver leurs guillemets. Le statut de travail possède désormais un identifiant unique pour ne pas confondre une ancienne réponse avec une nouvelle demande. Le processus lancé par le worker administrateur est élevé ; le collecteur EventPipe non élevé ne peut pas s'y attacher. Ce contrôle supplémentaire est donc limité à μProf et PerfMon, sans modifier la comparaison précédente. Il termine 1 500 images à 49,974897 FPS, avec résultat publié et fermeture effective du processus. Le signal de fin est conservé ; le handle ouvert par PID ne fournit pas un code de sortie exploitable après cette fermeture. La session indique encore zéro agent et son rapport détaillé s'arrête pendant la génération ; les bases traduites sont conservées. Ce mode n'a pas réparé l'attribution et n'est pas assimilé à une nouvelle preuve de coût par instruction.

### Pourquoi traiter la résolution des adresses constantes ?

**Des calculs sont-ils répétés alors que leurs entrées sont fixes ?** Oui : `X64MemoryEmitter.ResolveAddress` relit la constante IR puis émet décalages, masques et additions pour chaque niveau de table. Les adresses de `CheckCapturedCode` sont constantes. Avec un espace de code 32 bits et des pages de 4 Kio, la géométrie comporte trois niveaux ; le chemin émettait une reconstruction d'indice à chaque niveau, pour chaque lecture scalaire du code. L'ancien `CheckBlock` de `ae54dc7f9c` utilisait un pointeur direct et une comparaison vectorielle lorsque possible. Le défaut de calcul répété est établi dans le backend actuel ; sa part dans le temps total n'est pas déduite des échantillons non résolus.

**Peut-on retirer ces calculs sans figer la mémoire ?** Oui : calculer uniquement les indices à la compilation et continuer de charger les pointeurs des tables en natif. Permissions, longueur du backing, drapeau de code observé et repli restent contrôlés. Le remplacement générique complet est écrit dans `Dreamcast.Remplacements.md`, section « Optimisation 2 », avant son application aux sources.

Référence sans profileur avant remplacement : **1 758 images en 30,0031544 s, soit 58,593839 FPS en DebugOptimized dynarec**, SHA Chips `39B45A240DAFD2BEB84965A91C1998FF2E570FDF7AF23577D3B3675C984387E8`. État et image initiaux identiques. Résultat enregistré dans `Results/Dreamcast.Optimisation2.Before.DebugOptimized.Dynarec.json` et ligne « Optimisation 2 — avant » du tableau FPS. Aucun gain du remplacement n'est encore annoncé.

Premier résultat après remplacement : **1 901 images en 30,0112349 s, soit 63,342945 FPS**, **+8,105 %** face aux 58,593839 FPS de référence. SHA Chips `E770188D51A420120D4B364A125E78F1D1288BA65D299C48BEADFF9778F08131`. Les empreintes de l'état et de l'image initiaux restent identiques. Les vingt contrôles ciblés passent avant et après ; tailles natives réduites sur les adresses constantes, inchangées sur les variables. Le résultat est inscrit immédiatement dans la ligne « Optimisation 2 ». La confirmation utilise ensuite le même binaire modifié, puis le binaire précédent (ordre A/B/B/A), sans nouveau changement de source entre ces passages.

Second passage modifié B : **1 835 images en 30,0066445 s, soit 61,153122 FPS**. Même DLL et mêmes empreintes initiales. Le gain de ce passage face à A initial est de 4,37 %, plus faible que le premier ; il est conservé séparément, sans masquer la dispersion. Le contrôle final A utilise ensuite la DLL précédente, puis restaure systématiquement la DLL modifiée dans `Current`.

Contrôle final A : **1 785 images en 30,0135939 s, soit 59,473051 FPS**, empreinte DLL précédente retrouvée. A moyen : **59,033445 FPS** ; B moyen : **62,248034 FPS**, soit **+5,445 %**. Les deux valeurs B dépassent les deux valeurs A, malgré une dispersion B de 61,153 à 63,343 FPS. La DLL modifiée est restaurée dans `Current/DebugOptimized`. Ce gain confirme un coût évitable dans le calcul des adresses constantes, sans prétendre expliquer toute la lenteur native ni rendre le dynarec plus rapide que l'interpréteur.

La résolution des adresses chaudes est poursuivie par un relevé de RIP du thread d'émulation et une carte des images de code de chaque runtime. Ce relevé sera externe au moteur, sans callback par instruction. Le désassembleur `dumpbin.exe` est installé avec Visual Studio ; il servira à rapprocher les adresses échantillonnées des instructions émises. Les prises de contexte seront courtes et leur perturbation mesurée séparément. Les anciens profils et les résultats A/B restent conservés.

### Les adresses chaudes appartiennent-elles réellement aux blocs SH-4 ?

**Oui.** Relevé externe du PID 54736, thread 54020 : **1 923 contextes en 30,019408 s**, zéro échec de lecture, 551,959 ms cumulées pour suspendre/lire/reprendre le thread. Le pas observé est voisin de 15,6 ms, pas de 1 ms malgré la demande `Sleep(1)`. La mesure atteint 57,192198 FPS : ce passage instrumenté est distinct des 61–63 FPS sans échantillonneur et ne sert pas à revendiquer une performance.

| Adresse attribuée à | Échantillons | Part du relevé |
| --- | ---: | ---: |
| Images natives de régions SH-4 | 1 025 | 53,30 % |
| Code JIT ou non cartographié | 522 | 27,15 % |
| ntdll.dll | 255 | 13,26 % |
| Régions ARM7 natives | 39 | 2,03 % |
| coreclr.dll | 37 | 1,92 % |
| Autres modules et frame d'entrée SH-4 | 45 | 2,34 % |

Il s'agit de positions du thread, y compris lorsqu'il attend, et non de temps CPU exacts. La carte et les images sont exportées avant/après la fenêtre, sans callback par instruction. Les huit premières images chaudes ont été désassemblées par `dumpbin` à partir d'objets COFF non exécutés. Données autonomes : `Profiling/Surcouts/Dynarec/Optimisation2.NativeRip/Native.Rip.Analysis.json`, cartes `Native.Code.{Warm,End}.json` et images `.bin`.

Premières régions : `8C16983A` (117 échantillons, 13 420 octets), `8C169818` (99, 13 888), `8C1697CE` (73, 6 224), `8C16985E` (72, 9 820). Mode 262145 (`0x40001`), variante `0x60000000`, continuation zéro. Les instructions observées comprennent des accès à l'état MXCSR et les calculs/contrôles entourant les opérations flottantes ; aucun temps fictif n'est attribué à chaque opcode invité.

### Un repli flottant force-t-il des gardes sur le chemin normal ?

**Oui, dans la génération actuelle.** `CallService(FloatProtected)` positionne `_controlCheckRequired` pendant la compilation d'une branche protégée. Cette variable appartient à l'émetteur entier, sans distinction de chemin : le `Checkpoint` de l'instruction suivante émet donc une destination dynamique et des comparaisons de mode même lorsque la branche protégée n'a pas été prise. Les masques de mode figurent dans les images désassemblées.

**Ce contrôle est-il requis après le succès de FloatProtected ?** Les seuls appels de ce service proviennent de `EmitProtectedFloating`, pour les opérations arithmétiques, conversions, comparaisons et opérations vectorielles marquées dans le décodeur. Elles écrivent résultats, SR.T et causes/drapeaux FPSCR ; elles ne modifient pas les bits de mode ou de variante de la traduction lors d'un succès. `ExecuteProtectedFallback` renvoie un échec après une exception, et `EmitProtectedFloating` quitte déjà le bloc dans ce cas. Le correctif peut donc retirer `FloatProtected` de la liste des services exigeant une revalidation différée, en conservant ses effets écrits complets et sa sortie d'exception. Les services qui changent réellement SR/FPSCR de contrôle gardent leur revalidation.

Remplacement appliqué, révision frontend 10. Les passages fonctionnels de **400 images** avant/après produisent exactement le même état final (`2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824`) et la même image finale (`F2C87C65268374123849236AE7DF41440AF7A88963C27EFA29CEF03E882B1375`). La suppression de la revalidation ne change donc pas ce déroulement invité vérifié. Le passage FPS standard donne **62,672307 FPS** (1 881 images/30,0132561 s), contre une moyenne précédente de 62,248034 FPS : cet écart de 0,68 % reste dans la dispersion déjà observée. Le retrait d'un traitement redondant est conservé conformément à la demande de garder les réductions locales de travail, sans annoncer un gain global établi.

### La conservation des registres a-t-elle régressé entre les branches du bloc ?

**Différence structurelle confirmée à la lecture, contribution globale encore à établir.** Dans `ae54dc7f9c`, `Sh4X64BlockCompiler.Compile` appelle `_allocator.Allocate(block)`, puis `BeginOperation`/`EndOperation` sur les opérations du bloc et `Cleanup` à sa fin. Les valeurs sont conservées par cet allocateur au fil du bloc.

Dans le code actuel, `RegionOptimizer.ForwardLocals` crée un tableau `state` rempli de `Value.None` pour **chaque bloc IR**. Il ne transmet aucune valeur d'état aux successeurs. Or `TryEmitTypedFloating` et `EmitNativeFloating` créent plusieurs branches et jonctions pour une seule instruction invitée. Le chemin natif normal traverse ces frontières : une valeur déjà chargée avant une branche ne peut donc plus remplacer automatiquement une relecture après la jonction. Les services et accès mémoire constituent une autre frontière : leurs effets écrits invalident les valeurs concernées, parfois l'ensemble de l'état. Le défaut de propagation aux jonctions est distinct de ces invalidations nécessaires.

**Peut-on simplement conserver le tableau précédent ? Non.** L'ordre numérique des blocs n'est pas l'ordre d'exécution ; une branche protégée peut modifier des registres et une entrée interne peut être appelée directement. Le remplacement doit calculer les informations par prédécesseur, conserver seulement les valeurs valides sur tous les chemins et traiter les entrées indépendantes comme de nouvelles racines. Une valeur différente selon les prédécesseurs exige une fusion SSA ou une relecture ; elle ne peut pas être remplacée arbitrairement par la dernière valeur compilée. Les écritures physiques nécessaires aux exceptions, callbacks et sorties restent conservées.

La recherche reprend ce point structurel par comparaison du code, sans nouveau banc flottant ciblé. Le banc flottant supplémentaire inachevé a été retiré ; aucun résultat n'en est tiré. Les résultats précédents restent historiques et ne démontrent pas que la régression globale est corrigée.

### L'effacement du statut flottant relit-il inutilement les contrôles hôte ?

Le désassemblage montre les séquences `stmxcsr` puis relecture de `GuestMxcsr`. Dans le mode `GuestFloatingEnvironment`, les contrôles sont déjà conservés dans le contexte : chargés à l'entrée, sauvegardés avant les services et rechargés après eux. Les opérations arithmétiques changent les drapeaux, pas ces contrôles. `ClearFloatingStatus` peut donc effacer les drapeaux à partir du mot conservé et le recharger, sans commencer par `stmxcsr`. La vérification des deux appelants Intel montre qu'en dehors de ce mode, cette opération est déjà rejetée avec `ErrorCode.Layout` : aucune nouvelle branche ni option n'est nécessaire.

Remplacement générique appliqué dans `Dynarec.Intel.cs`, build DebugOptimized réussi (8,45 s, zéro erreur/avertissement). Les vingt cas mémoire et dix cas de contrat flottant passent avant/après ; les résultats flottants JSON sont identiques, y compris les quatre arrondis avec/sans FTZ et le changement de contrôle depuis un service. Le passage Dreamcast de 400 images conserve exactement les mêmes empreintes finales d'état et de vidéo que les versions précédentes. SHA Chips : `036A34ECFAA8BBE19D6C20888E8FBCF3D85871BCF6E29FB997B4F77D63A6C577`. La mesure FPS standard est lancée ; aucun gain global supplémentaire n'est encore attribué à cette suppression.

Résultat standard reçu : **1 814 images en 30,0023505 s, soit 60,461929 FPS**, inférieur de 3,53 % au passage Optimisation 3. Il est inscrit tel quel, sans être présenté comme un gain. Un banc natif isolé répète l'effacement et une addition flottante dans une même entrée compilée, afin de comparer le coût local des deux DLL sans scheduler, rendu ni transitions gérées à chaque itération. Les états et drapeaux restent vérifiés ; la décision de conservation tiendra compte du coût local demandé par l'utilisateur, pas du nombre d'instructions retirées seul.

Le banc utilise un million de passages du même binding, **chaînés en natif dans un seul appel au runtime**. Chaque passage efface les drapeaux, additionne, relève le statut et décrémente le compteur ; le résultat vérifie exactement un million de cycles comptés, compteur final zéro, résultat `0x3F800000` et statut Inexact. Cinq passages de chauffe puis neuf chronométrages par processus. La première forme envisagée, une boucle interne IR, était rejetée par le contrat des régions ; le banc utilise le chaînage existant sans modifier le vérificateur ni ce contrat.

| Série alternée | DLL avant : médiane / million | DLL après : médiane / million |
| --- | ---: | ---: |
| A1 / B1 | 12,9054 ms | 7,6317 ms |
| A2 / B2 | 12,7980 ms | 7,7833 ms |
| Moyenne des deux médianes | 12,8517 ms | 7,7075 ms |

L'économie locale est de **40,03 %** sur cette charge, répétée dans les deux passages modifiés. Le corps comprend aussi le dispatch natif et la comptabilisation, identiques entre versions ; ce chiffre n'est pas le coût d'un seul `stmxcsr` ni un gain Dreamcast. Le changement est conservé pour ce bénéfice local démontré, conformément à la demande utilisateur, malgré le passage FPS global plus bas. Les neuf valeurs brutes de chaque série restent dans `artifacts/Tests_Chips/Common/Dynarec/Results/FloatingClear.Loop.{A1,B1,B2,A2}.json`.

### La publication normale du FPSCR traite-t-elle des cas déjà exclus ?

**Oui.** `EmitNativeFloating` appelle `PublishFloatingStatus` seulement dans la branche qui rejette déjà tous les bits de statut autres qu'Inexact. L'autre appel fournit explicitement zéro pour une comparaison. La conversion générale des cinq causes ne reçoit donc ici que **0 ou Inexact**. Les masques/décalages pour Invalid, DivideByZero, Overflow et Underflow sont du travail redondant sur ce chemin. Le remplacement conservera la publication générale des erreurs dans les services protégés, et simplifiera seulement cette publication normale. Un contrôle du code IR réellement émis comparera toutes les combinaisons de causes et drapeaux antérieurs pour ces deux entrées autorisées.

Remplacement appliqué, révision frontend 11. Les **4 096 combinaisons** avant/après produisent l'empreinte identique `64610AD199ED7D81C9C8D8F4809FC06B54B88DB86D23F8A16E9B1835F93773D3`. L'image native du contrôle passe de **180 à 116 octets**. Les vingt cas mémoire et dix contrats flottants restent valides ; l'état et l'image finale du passage Dreamcast de **400 images** restent identiques à ceux des versions précédentes. Build : 7,22 s, zéro erreur/avertissement.

Passage FPS standard : **1 975 images en 30,0134426 s, soit 65,803848 FPS**, SHA Chips `68A4246D6DB5F3AB1558F22F346A13A72FBC2A154E009D789B0D27DE56E9B485`. C'est +8,83 % face au passage Optimisation 4, et +11,47 % face à la moyenne A initiale de 59,033445 FPS. Ces écarts de passages complets ne remplacent pas une confirmation alternée du lot cumulé. La mesure est inscrite dans sa propre ligne, sans effacer les passages antérieurs. Aucun nouveau commit.

Le premier fichier PerfMon contient seulement quatre relevés espacés d'environ 13,8 secondes : l'interrogation/serialization CIM est trop lente pour le pas d'une seconde demandé. Il ne sera pas présenté comme un relevé à 1 Hz. Sur l'intervalle de 41,3683652 secondes couvert par ses extrémités, le processus cumule 30,71875 secondes CPU et le thread 51436 en cumule 28,078125. L'intervalle comprend de l'attente de préparation et de fin de collecte : ces valeurs ne sont pas déclarées comme exactement les 30 secondes du benchmark. Une collecte de compteurs plus légère est nécessaire pour la comparaison fine.

Le classement EventPipe global contient principalement des attentes de threadpool et de complétion E/S. Ces pourcentages tous threads ne mesurent pas la répartition du CPU de l'émulation. L'extraction suivante filtre la fenêtre de mesure et distingue le thread d'émulation, les threads de travail et leurs temps CPU.

## Attribution EventPipe au thread d'émulation — première fenêtre

Fenêtre filtrée : `01:01:46.2723395Z` à `01:02:16.2827851Z`, PID 48064, thread 51436. **19 819 échantillons** de pile sur ce thread ; aucune pile absente. Trace entière : 447 220 événements, **0 événement perdu**, trace non tronquée. Le découpage ci-dessous classe chaque pile une seule fois ; il ne somme pas les fonctions inclusives imbriquées.

| Route classée | Échantillons | Part du thread |
| --- | ---: | ---: |
| Invocation native SH-4, sans route ARM7 imbriquée visible | 15 163 | 76,51 % |
| Invocation native ARM7 à l'intérieur du callback AICA | 429 | 2,16 % |
| AICA géré hors invocation native | 229 | 1,16 % |
| Routes Holly/PowerVR2 visibles en géré | 2 158 | 10,89 % |
| Compilation/optimisation identifiée | 461 | 2,33 % |
| Autres routes, attente et fonctions non classées | 1 379 | 6,96 % |

Il s'agit de parts d'échantillons du thread, pas de chronométrages exacts de chaque instruction. Le natif SH-4 reste masqué sous `NativeRuntime.Invoke` : cette attribution distingue les deux CPU, mais ne résout pas encore les instructions x64 ou les blocs invités à l'intérieur de ce poste.

**Conséquence pour la recherche :** le poste AICA visible ici ne justifie pas de le traiter comme la cause dominante du faible débit actuel. Le premier poste à détailler est l'exécution native SH-4 : décodage déjà compilé, accès RAM, vérifications de code, registres et dispatch. Les 2,33 % de compilation visibles ne peuvent pas expliquer seuls la lenteur massive.

### Qualité et perturbation de l'échantillonnage

La fenêtre contient 21 débuts et 21 fins de GC, six débuts et six fins de contention. Les 19 849 suspensions du runtime ne sont pas 19 849 GC : les événements consultés indiquent notamment `SuspendOther` depuis le thread de collecte des piles. Elles doivent être séparées du coût du programme. Le rapport μProf initial totalise seulement 12,417 s CPU attribuées aux modules, dont 1,329 s sur le thread 51436, contre environ 28,078 s CPU de ce thread dans les compteurs plus larges. Sa couverture du code dynamique est donc insuffisante pour lire ses pourcentages comme la répartition complète du CPU. L'attribution du code .NET/généré doit être améliorée avant cette conclusion.

### Extension ponctuelle du banc mémoire existant

```diff
--- a/Native.Memory.Constant.Tests.cs
+++ b/Native.Memory.Constant.Tests.cs
@@ -19,7 +19,7 @@
         internal byte* Pointer => (byte*)handle;
         protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
     }
-    private sealed class Frontend(ulong address, bool dynamic, bool write, int alignment) : Dynarec.IRegionFrontend
+    private sealed class Frontend(ulong address, bool dynamic, bool write, int alignment, bool withoutHelper) : Dynarec.IRegionFrontend
     {
         public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
         public Dynarec.TranslationIdentity Identity => new(new Guid("33ef22d1-1b32-4406-8ca1-298b60d94bdd"),1,1,1);
@@ -32,8 +32,8 @@
             int entry=builder.CreateBlock();builder.SelectBlock(entry);
             var pointer=dynamic ? builder.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I64,auxiliary:0)
                 : builder.Constant(Dynarec.DataType.I64,address);
-            int before=builder.AddExit(location,[],false),after=builder.AddExit(location,[],true);
-            int access=builder.AddMemoryAccess(new(1,4,alignment,false,false,0,1));
+            int before=builder.AddExit(withoutHelper ? location with { Pc = 16 } : location,[],false),after=builder.AddExit(location,[],true);
+            int access=builder.AddMemoryAccess(new(1,4,alignment,false,false,withoutHelper?-1:0,withoutHelper?-1:1));
             if(write)
                 builder.Effect(Dynarec.IrOp.StoreMemory,pointer,builder.Constant(Dynarec.DataType.I32,0x76543210),Dynarec.Value.None,
                     immediate:(ulong)before,high:(ulong)after,auxiliary:access);
@@ -64,7 +64,7 @@
         return (int)Member(Member(Member(Member(binding,"Code"),"Code"),"_allocation"),"Bytes");
     }
     private static object Case(string name,int bits,int pageShift,ulong page,ulong address,
-        bool dynamic=false,bool write=false,bool rom=false,bool mapped=true,int alignment=1,int length=4096,bool remap=false)
+        bool dynamic=false,bool write=false,bool rom=false,bool mapped=true,int alignment=1,int length=4096,bool remap=false,bool withoutHelper=false)
     {
         using var state=new State();
         using var execution=new Dynarec.ExecutionStorage();
@@ -78,7 +78,7 @@
         using var services=new Dynarec.ServiceSet([
             new(0,(nint)(delegate* unmanaged<Dynarec.NativeContext*,ulong,uint>)&Read,Dynarec.DataType.I32,[Dynarec.DataType.I64],effects,true),
             new(1,(nint)(delegate* unmanaged<Dynarec.NativeContext*,ulong,uint,void>)&Write,null,[Dynarec.DataType.I64,Dynarec.DataType.I32],effects,true)]);
-        var frontend=new Frontend(address,dynamic,write,alignment);
+        var frontend=new Frontend(address,dynamic,write,alignment,withoutHelper);
         using var runtime=new Dynarec.NativeRuntime(execution,memory,services,frontend,Dynarec.CreateBackend(),new(16,0),4*1024*1024,false,false);
         *(ulong*)state.Pointer=address;
         bool direct=mapped && (!write||!rom) && (bits==64 || (address>>bits)==0)
@@ -87,14 +87,15 @@
         var result=runtime.Run(state,16,null,Location,Dynarec.FloatingEnvironment.Default);
         if(result.Reason!=Dynarec.ExitReason.Stop)throw new Exception(name+": "+result.Reason);
         int callbacks=_reads+_writes;
-        if(callbacks!=(direct?0:1))throw new Exception(name+": callbacks "+callbacks);
-        if(!direct && _address!=address)throw new Exception(name+": fallback address");
+        if(callbacks!=(direct||withoutHelper?0:1))throw new Exception(name+": callbacks "+callbacks);
+        if(!direct && !withoutHelper && _address!=address)throw new Exception(name+": fallback address");
+        if(withoutHelper && result.Location.Pc!=(direct?0UL:16UL))throw new Exception(name+": pre-access location");
         if(write)
         {
             if(direct && BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset,4))!=0x76543210)
                 throw new Exception(name+": write result");
         }
-        else if(*(uint*)(state.Pointer+8)!=(direct?0x12345678:Fallback))throw new Exception(name+": read result");
+        else if(*(uint*)(state.Pointer+8)!=(direct?0x12345678:withoutHelper?0U:Fallback))throw new Exception(name+": read result");
         int bytes=Bytes(runtime);
         if(remap)
         {
@@ -107,25 +108,26 @@
             if(result.Reason!=Dynarec.ExitReason.Stop || *(uint*)(state.Pointer+8)!=0x89ABCDEF || _reads!=0)
                 throw new Exception(name+": remapping");
         }
-        return new {name,dynamic,write,direct,callbacks,bytes,remap};
+        return new {name,dynamic,write,direct,callbacks,bytes,remap,withoutHelper};
     }
     public static void Main(string[] args)
     {
         if(args.Length>1 && args[1]=="loop"){NativeFloatingStatusTests.Benchmark(args[0]);return;}
         var cases=new List<object>();
+        foreach(bool withoutHelper in new[]{false,true})
         foreach(bool dynamic in new[]{false,true})
         {
-            string suffix=dynamic?" variable":" constante";
-            cases.Add(Case("read32"+suffix,32,12,0x8C012000,0x8C012020,dynamic,remap:true));
-            cases.Add(Case("read64"+suffix,64,12,0xF123456789ABC000,0xF123456789ABC020,dynamic));
-            cases.Add(Case("write32"+suffix,32,12,0x8C012000,0x8C012020,dynamic,write:true));
-            cases.Add(Case("ROM write"+suffix,32,12,0x8C012000,0x8C012020,dynamic,write:true,rom:true));
-            cases.Add(Case("unmapped"+suffix,32,12,0,0x20,dynamic,mapped:false));
-            cases.Add(Case("range"+suffix,16,12,0,0x10020,dynamic,mapped:false));
-            cases.Add(Case("alignment"+suffix,32,12,0,0x21,dynamic,alignment:4));
-            cases.Add(Case("page end"+suffix,32,12,0,0xFFE,dynamic));
-            cases.Add(Case("short backing"+suffix,32,12,0,62,dynamic,length:64));
-            cases.Add(Case("large page"+suffix,32,24,0x8C000000,0x8C000020,dynamic,length:4096));
+            string suffix=(dynamic?" variable":" constante")+(withoutHelper?" sans helper":" avec helper");
+            cases.Add(Case("read32"+suffix,32,12,0x8C012000,0x8C012020,dynamic,withoutHelper:withoutHelper,remap:true));
+            cases.Add(Case("read64"+suffix,64,12,0xF123456789ABC000,0xF123456789ABC020,dynamic,withoutHelper:withoutHelper));
+            cases.Add(Case("write32"+suffix,32,12,0x8C012000,0x8C012020,dynamic,withoutHelper:withoutHelper,write:true));
+            cases.Add(Case("ROM write"+suffix,32,12,0x8C012000,0x8C012020,dynamic,withoutHelper:withoutHelper,write:true,rom:true));
+            cases.Add(Case("unmapped"+suffix,32,12,0,0x20,dynamic,withoutHelper:withoutHelper,mapped:false));
+            cases.Add(Case("range"+suffix,16,12,0,0x10020,dynamic,withoutHelper:withoutHelper,mapped:false));
+            cases.Add(Case("alignment"+suffix,32,12,0,0x21,dynamic,withoutHelper:withoutHelper,alignment:4));
+            cases.Add(Case("page end"+suffix,32,12,0,0xFFE,dynamic,withoutHelper:withoutHelper));
+            cases.Add(Case("short backing"+suffix,32,12,0,62,dynamic,withoutHelper:withoutHelper,length:64));
+            cases.Add(Case("large page"+suffix,32,24,0x8C000000,0x8C000020,dynamic,withoutHelper:withoutHelper,length:4096));
         }
         File.WriteAllText(args[0],JsonSerializer.Serialize(cases,new JsonSerializerOptions{WriteIndented=true}));
         Console.WriteLine("PASS "+cases.Count+" cases");
```

Correction du banc : TranslationLocation possède des champs readonly ; la destination de refus est construite par new TranslationLocation(16, location.Mode, location.Variant, location.MemoryView, location.Continuation), au lieu de with. Le build de production est réussi sans erreur ; ce diagnostic concernait seulement le banc.

### Contrôle ponctuel de la remise de continuation

Créer artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Sh4.Guard.Routing.Tests.cs et le raccorder au banc existant, puis le supprimer après transcription. Ce contrôle vérifie le Guard SH-4 réellement émis et son token ; la continuation finale est un témoin natif, pas un oracle des calculs FPU protégés.

```csharp
using System.IO;
using System.Reflection;
using System.Text.Json;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static class NativeSh4GuardRoutingTests
{
    private sealed class Frontend(Dynarec.IrRegion entry, Dynarec.IrRegion resume) : Dynarec.IRegionFrontend
    {
        internal bool Published;
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity => entry.Identity;
        public int StateBytes => entry.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency dependency) => true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location.Continuation == 0) return entry;
            if (!Published) throw new Exception("Continuation installed before owner publication.");
            return resume;
        }
    }
    internal static void Run(string output)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var results = new List<object>();
        foreach (uint ordinary in new[] { 0U, 1U })
        {
            var root = new Dynarec.TranslationLocation(0, 0, 0, 0);
            var emitter = new Sh4PortableEmitter(root, new Sh4RuntimeBlockInfo(), 42, root);
            typeof(Sh4PortableEmitter).GetField("_operationIndex", hidden)!.SetValue(emitter, 3);
            var builder = (Dynarec.RegionBuilder)typeof(Sh4PortableEmitter).GetField("_b", hidden)!.GetValue(emitter)!;
            typeof(Sh4PortableEmitter).GetMethod("RequireOrdinaryFloating", hidden)!.Invoke(emitter,
                [builder.Constant(Dynarec.DataType.I32, ordinary)]);
            int field = (int)typeof(Sh4PortableEmitter).GetMethod("Field", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, [(int)Sh4ContextLayout.Fpscr, Dynarec.DataType.I32])!;
            builder.Effect(Dynarec.IrOp.StoreState, builder.Constant(Dynarec.DataType.I32, 0xBEEF),
                Dynarec.Value.None, Dynarec.Value.None, auxiliary: field);
            builder.Exit(Dynarec.ExitReason.Stop, builder.AddExit(root, [], true));
            var entry = builder.Finish(0);
            uint token = checked((uint)(3 * Sh4CompilationConstants.ResumeKinds + Sh4CompilationConstants.ResumeProtectedFloating + 1));
            var resumeKey = new Dynarec.TranslationLocation(0, 0, 0, 42, token);
            var resumed = new Dynarec.RegionBuilder(entry.Identity, resumeKey, Sh4ContextLayout.Size,
                [new(0, (int)Sh4ContextLayout.Fpscr, Dynarec.DataType.I32)]);
            int block = resumed.CreateBlock(); resumed.SelectBlock(block);
            resumed.Effect(Dynarec.IrOp.StoreState, resumed.Constant(Dynarec.DataType.I32, 0xCAFE),
                Dynarec.Value.None, Dynarec.Value.None, auxiliary: 0);
            resumed.Exit(Dynarec.ExitReason.Stop, resumed.AddExit(new(2, 0, 0, 0), [], true));
            var frontend = new Frontend(entry, resumed.Finish(block));
            using var state = new Dynarec.StateBuffer(Sh4ContextLayout.Size);
            using var execution = new Dynarec.ExecutionStorage();
            using var memory = new Dynarec.GuestMemory(execution, [new(1, 32, 12)]);
            using var services = new Dynarec.ServiceSet([]);
            using var runtime = new Dynarec.NativeRuntime(execution, memory, services, frontend,
                Dynarec.CreateBackend(), new(16, 0), 4 * 1024 * 1024, false, false);
            var first = runtime.Run(state, Sh4ContextLayout.Size, null, root, Dynarec.FloatingEnvironment.Default);
            uint value = System.Runtime.InteropServices.Marshal.ReadInt32(state.DangerousGetHandle(), (int)Sh4ContextLayout.Fpscr) is int word ? unchecked((uint)word) : 0;
            if (first.Reason != Dynarec.ExitReason.Stop || value != (ordinary == 0 ? 0U : 0xBEEFU))
                throw new Exception("Guard did not preserve the ordinary/protected split.");
            if (ordinary == 0)
            {
                if (first.Location != resumeKey) throw new Exception("Incorrect protected operation token.");
                frontend.Published = true;
                var second = runtime.Run(state, Sh4ContextLayout.Size, null, first.Location, first.Floating);
                value = unchecked((uint)System.Runtime.InteropServices.Marshal.ReadInt32(state.DangerousGetHandle(), (int)Sh4ContextLayout.Fpscr));
                if (second.Reason != Dynarec.ExitReason.Stop || second.Location.Pc != 2 || value != 0xCAFE)
                    throw new Exception("Owner continuation did not complete.");
            }
            results.Add(new { Ordinary = ordinary, Token = first.Location.Continuation, FinalValue = value });
        }
        File.WriteAllText(output, JsonSerializer.Serialize(results));
        Console.WriteLine("PASS 2 SH4 protected guard routing cases");
    }
}

```

Correction du contrôle ponctuel : réutiliser par réflexion le SafeHandle State déjà défini par NativeSh4FloatingPublicationTests ; StateBuffer n'existe pas dans l'API actuelle. La lecture du mot FPSCR utilise directement Marshal.ReadInt32.

### Respect du contrat d'absence d'alias d'état

La lecture du constructeur SH-4 montre que StoreQueueSpace pointe vers les 64 premiers octets du contexte CPU. Ce n'est pas une RAM disjointe des champs d'état. Ce chemin conserve donc son helper existant et ses effets déclarés ; seule la RAM de données disjointe utilise le nouveau contrat sans helper. L'accès store queue résolu reste natif, comme auparavant. Aucun accès à l'état n'est déclaré faussement sans effet.

- [x] Modifier Sh4.Compilation.Memory.cs : conserver WriteService pour StoreQueueSpace ; reconstruire et valider avant les FPS.

Code révisé :

```csharp
access with { Space = Sh4CompilationConstants.StoreQueueSpace, WriteService = (int)write }
```

Correction d'invocation du writer d'empreinte : son entrée Integer est int ; écrire writer.Integer((int)access.FailureReason). Le contrôle ponctuel est adapté à la recette déjà publiée : Runtime.Run doit maintenant traiter le chemin protégé et revenir au PC 2 dans le même appel ; le chemin ordinaire reste au PC 0.

### Résultats locaux du lot mémoire et des reprises natives

Build Release : zéro erreur, zéro avertissement. Le banc existant valide 40 cas mémoire (20 avec helper, 20 sans helper) couvrant adresses constantes/variables, RAM, écriture ROM refusée, page absente, dépassement d'espace, alignement, fin de page, backing court et remapping. Les tests existants valident 10 cas de statut flottant et 4 096 publications FPSCR ; le test ponctuel valide deux routages du Guard SH-4, ordinaire et protégé, avec continuation traitée dans le même Run. Ces tests exécutent x64 sur l'hôte actuel ; les branches x86/ARM64 sont implémentées et compilées en C#, mais leur exécution sur leurs hôtes n'est pas affirmée.

Le premier contrôle machine du lot mémoire (DLL 22268635DB2E330D1125C88BE4F0DDAAA3D3B89AFA860BD8FC32643271A1A88C) conserve l'image mais donne un état final E3B5AEA100167B9837CBA2D564F5A937EDBE6EB01E6DCDCE8D1EAC332C9D58F6, différent de la référence. Ses 2 586 bindings/204 domaines incluent de nouvelles continuations. Aucun FPS chauffé n'est retenu pour cette étape. La révision suivante conserve les effets des store queues, qui aliasent le contexte, et permet la compilation interne des recettes publiées ; son contrôle machine est en cours.

Profil du lot flottant précédent : 61,477429 FPS sous instrumentation, 1 913 positions, zéro erreur de contexte, 418,139 ms de suspension/reprise. SH-4 natif : 59,07 % ; SH-4 géré : 20,39 %. Le bloc 8C16983A passe de 12 856 à 10 168 octets et 8C169818 de 13 680 à 11 780 octets. La réduction de code est réelle ; elle ne suffit pas à démontrer la résolution du déficit global de débit.

### Validation du raccordement mémoire final

400 images : état final 2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824 et image finale identiques à la référence avant les lots. Empreinte Chips FFBADE2683B5E2295E7C2FCF2757D97ACB201E92A86F0A6E104FAE11A5EB53A1. 2 583 bindings, 2 383 recettes, 205 domaines après le contrôle. Le nombre de recettes retrouve la référence ; les domaines supplémentaires correspondent aux continuations. Build sans erreur ni avertissement. FPS chauffés en cours.

## Contrôle du gain CPU local de la mémoire

- [ ] Créer artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Memory.State.Loop.cs, le raccorder au banc existant, puis écrire les quatre passages A/B/B/A dans le JSON du résultat et ici. Les deux versions exécutent les mêmes 48 millions de lectures RAM natives, zéro helper, même état final ; seule la déclaration de helper distingue leurs possibilités de suivi d'état.
- [ ] Retirer ce contrôle ponctuel et ses raccordements après transcription, en conservant le banc préexistant.

```csharp
using System.Buffers.Binary;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.IO;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeMemoryStateLoop
{
    private static int _callbacks;
    [UnmanagedCallersOnly]
    private static uint Read(Dynarec.NativeContext* context, ulong address) { _callbacks++; return 0; }
    private sealed class Frontend(bool pure) : Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity => new(new Guid("28d9834d-23a8-4578-84cf-b6d3049b89b6"), 1, 1, 1);
        public int StateBytes => 16;
        public bool IsCurrent(Dynarec.CodeDependency dependency) => true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            var b = new Dynarec.RegionBuilder(Identity, location, 16,
                [new(0, 0, Dynarec.DataType.I32), new(1, 8, Dynarec.DataType.I32)]);
            int body = b.CreateBlock(), done = b.CreateBlock(); b.SelectBlock(body);
            var count = b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: 0);
            int before = b.AddExit(location, [], false), after = b.AddExit(location, [], true);
            int access = b.AddMemoryAccess(new(1, 4, 1, false, false, pure ? -1 : 0));
            for (int i = 0; i < 16; i++)
            {
                var old = b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: 1);
                var value = b.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, b.Constant(Dynarec.DataType.I64, 0),
                    immediate: (ulong)before, high: (ulong)after, auxiliary: access);
                var sum = b.Emit(Dynarec.IrOp.Add, Dynarec.DataType.I32, old, value);
                b.Effect(Dynarec.IrOp.StoreState, sum, Dynarec.Value.None, Dynarec.Value.None, auxiliary: 1);
            }
            var left = b.Emit(Dynarec.IrOp.Subtract, Dynarec.DataType.I32, count, b.Constant(Dynarec.DataType.I32, 1));
            b.Effect(Dynarec.IrOp.StoreState, left, Dynarec.Value.None, Dynarec.Value.None, auxiliary: 0);
            b.Branch(b.Emit(Dynarec.IrOp.LessUnsigned, Dynarec.DataType.I32, b.Constant(Dynarec.DataType.I32, 0), left), body, done);
            b.SelectBlock(done); b.Exit(Dynarec.ExitReason.Stop, after);
            return b.Finish(body);
        }
    }
    private sealed class Bench : IDisposable
    {
        private readonly SafeHandle _state = (SafeHandle)Activator.CreateInstance(
            typeof(NativeMemoryConstantTests).GetNestedType("State", BindingFlags.NonPublic)!, true)!;
        private readonly Dynarec.ExecutionStorage _execution = new();
        private readonly Dynarec.GuestMemory _memory;
        private readonly Dynarec.ServiceSet _services;
        private readonly Dynarec.NativeRuntime _runtime;
        internal Bench(bool pure)
        {
            _memory = new(_execution, [new(1, 32, 24)]);
            byte[] data = new byte[4096]; BinaryPrimitives.WriteUInt32LittleEndian(data, 7);
            _memory.MapRam(1, 0, data);
            var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            _services = new([new(0, (nint)(delegate* unmanaged<Dynarec.NativeContext*, ulong, uint>)&Read,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true)]);
            _runtime = new(_execution, _memory, _services, new Frontend(pure), Dynarec.CreateBackend(),
                new(16, 0), 4 * 1024 * 1024, false, false);
        }
        internal double Run(int count)
        {
            Marshal.WriteInt32(_state.DangerousGetHandle(), 0, count);
            Marshal.WriteInt32(_state.DangerousGetHandle(), 8, 0);
            _callbacks = 0;
            var watch = Stopwatch.StartNew();
            var result = _runtime.Run(_state, 16, null, new(0, 0, 0, 0), Dynarec.FloatingEnvironment.Default);
            watch.Stop();
            uint expected = unchecked((uint)count * 16U * 7U);
            if (result.Reason != Dynarec.ExitReason.Stop || _callbacks != 0 ||
                Marshal.ReadInt32(_state.DangerousGetHandle(), 0) != 0 ||
                unchecked((uint)Marshal.ReadInt32(_state.DangerousGetHandle(), 8)) != expected)
                throw new Exception("Native loop did not execute the same memory operations.");
            return watch.Elapsed.TotalSeconds;
        }
        internal int Bytes => NativeMemoryConstantTests.Bytes(_runtime);
        public void Dispose()
        {
            try { _runtime.Dispose(); } finally {
                try { _services.Dispose(); } finally {
                    try { _memory.Dispose(); } finally { _execution.Dispose(); _state.Dispose(); }
                }
            }
        }
    }
    internal static void Run(string output)
    {
        using var a = new Bench(false); using var b = new Bench(true);
        a.Run(10000); b.Run(10000);
        const int count = 3000000;
        var rows = new List<object>();
        foreach (bool pure in new[] { false, true, true, false })
        {
            double seconds = (pure ? b : a).Run(count);
            rows.Add(new { Pure = pure, Iterations = count, Loads = (long)count * 16, Seconds = seconds });
            Console.WriteLine((pure ? "B pure" : "A helper effects") + ": " + seconds.ToString("F6") + " s");
        }
        File.WriteAllText(output, JsonSerializer.Serialize(new { Rows = rows, ABytes = a.Bytes, BBytes = b.Bytes },
            new JsonSerializerOptions { WriteIndented = true }));
    }
}

```

Le constructeur du contrôle local libère aussi toute acquisition partielle via Dispose dans son catch ; chaque ressource est libérée dans les finally imbriqués. Aucun processus ni thread supplémentaire n'est créé par ce contrôle.

Le premier banc local est rejeté avant toute mesure : sa boucle IR n'avait pas le BudgetGuard requis pour borner les cycles de son graphe. Le banc ajoute le BudgetGuard existant (crédit zéro, aucune charge simulée dans cette boucle) dans les deux versions ; Common n'est pas modifié pour accepter le test. Le point d'entrée du contrôle capture ses exceptions et renvoie un code d'échec sans ouvrir de rapport WER.

Premier contrôle local trop bref : les passages de 48 millions de lectures durent 75 à 95 ms, avec une dispersion qui dépasse l'écart entre versions. Aucune conclusion de gain n'en est tirée. Le contrôle conserve le même A/B/B/A et porte chaque passage à 1,6 milliard de lectures natives (100 millions de tours), sans compilation dans la fenêtre.

## Décision sur le lot mémoire : non conservé

- [x] Modifier uniquement les sept fichiers Common du lot mémoire et les raccordements mémoire SH-4 pour retirer cette expérimentation ; conserver les corrections SH-4 antérieures et les preuves ci-dessous.
- [x] Restaurer le banc mémoire préexistant, supprimer les deux sources ponctuelles Guard/StateLoop et leurs raccordements après transcription, puis reconstruire le banc original.
- [x] Écrire ici la réussite du build et le contrôle fonctionnel de la version conservée.

Machine Release dynarec : 62,820268 FPS contre 67,353615 avant le lot, soit -6,73 % sur les passages sans collecteurs. Profils instrumentés : 61,033486 contre 61,477429 FPS (-0,72 %). Les interpolations PerfMon entre les points encadrant exactement les marqueurs donnent 13,960 contre 14,548 ms CPU du thread principal par image ; il s'agit d'une estimation par interpolation, pas d'un gain local reproductible établi. La part NTDLL et le travail de dispatch ont augmenté ; les continuations supplémentaires ne sont pas gratuites.

Contrôle local prolongé : mêmes 1,6 milliard de lectures natives par passage, zéro callback, compteur épuisé et même résultat arithmétique. A/B/B/A : 2.041316 s, 2.113311 s, 2.039138 s, 2.012386 s. Moyenne A : 2.026851 s ; B : 2.076224 s ; B est 2.44 % plus lent. L'allocation de code passe de 3 568 à 2 980 octets, ce qui ne démontre pas un meilleur débit.

Le bénéfice n'étant pas établi, le complément MemoryAccess sans helper/FailureReason, la sélection des appels à préserver et son raccordement SH-4 sont retirés ensemble. Leur proposition et les corrections intermédiaires restent dans ce document ; aucun gain de vitesse ne leur est attribué. La validation de la recette FPU déjà capturée reste indépendante de cet essai mémoire.

Les sept fichiers Common retrouvent leur état antérieur (aucun diff Common), ainsi que le raccordement mémoire SH-4 antérieur. Les deux sources ponctuelles Guard/StateLoop et leurs raccordements sont retirés ; le banc préexistant est restauré. Les six JSON ponctuels du contrôle local sont supprimés après transcription de leurs résultats ci-dessus. Les résultats machine, FPS, profils et les instruments préexistants sont conservés. Reconstruction de la version conservée en cours.

Version conservée reconstruite : zéro erreur, zéro avertissement. Banc original : 20 cas mémoire, 10 cas de statut flottant et 4 096 publications FPSCR réussis. Contrôle machine : état complet et image finale identiques sur 400 images. DLL Chips 79863AF9C1D7121AAB9FA244DB2C6A5D85502627C882ECD861629F16FD56131D. Aucun commit créé.

### Contrôles ponctuels des prédicats

Créer artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Predicate.Tests.cs et le raccorder au banc existant, puis le retirer après transcription. Oracle C# indépendant : valeurs limites signées/non signées en 8/16/32/64 bits, booléens partagés, masques non booléens, snapshots, jonctions phi et boucle phi bornée par BudgetGuard.

```csharp
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static class NativePredicateTests
{
    private sealed class Frontend(Dynarec.IrRegion region) : Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity => region.Identity;
        public int StateBytes => region.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency dependency) => true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory) => region;
    }
    private static readonly Dynarec.TranslationLocation Root = new(0, 0, 0, 0);
    private static readonly Dynarec.TranslationIdentity Identity = new(new Guid("a3679533-b560-4c63-b13e-0400ee32424e"), 1, 1, 1);
    private static Dynarec.StateField[] Fields(Dynarec.DataType type)
        => [new(0, 0, type), new(1, 8, type), new(2, 16, Dynarec.DataType.I32), new(3, 20, Dynarec.DataType.I32)];
    private static Dynarec.IrRegion Region(Dynarec.DataType type, string shape)
    {
        var b = new Dynarec.RegionBuilder(Identity, Root, 32, Fields(type));
        int entry = b.CreateBlock(); b.SelectBlock(entry);
        var a = b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: 0);
        var x = b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: 1);
        var signed = b.Emit(Dynarec.IrOp.LessSigned, Dynarec.DataType.I32, a, x);
        var unsigned = b.Emit(Dynarec.IrOp.LessUnsigned, Dynarec.DataType.I32, a, b.Constant(type, 17));
        var equal = b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32, a, x);
        var both = b.Emit(Dynarec.IrOp.And, Dynarec.DataType.I32, signed, unsigned);
        var condition = shape == "simple" ? signed : b.Emit(Dynarec.IrOp.Or, Dynarec.DataType.I32, both, equal);
        if (shape == "inverse")
            condition = b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32, condition, b.Constant(Dynarec.DataType.I32, 0));
        if (shape == "masks")
            condition = b.Emit(Dynarec.IrOp.And, Dynarec.DataType.I32,
                b.Emit(Dynarec.IrOp.And, type, a, b.Constant(type, 3)),
                b.Emit(Dynarec.IrOp.And, type, x, b.Constant(type, 6)));
        if (shape == "shared")
            b.Effect(Dynarec.IrOp.StoreState, condition, Dynarec.Value.None, Dynarec.Value.None, auxiliary: 3);
        void Store(uint value) => b.Effect(Dynarec.IrOp.StoreState, b.Constant(Dynarec.DataType.I32, value),
            Dynarec.Value.None, Dynarec.Value.None, auxiliary: 2);
        if (shape == "guard")
        {
            var word = type == Dynarec.DataType.I32 ? a : b.Emit(type == Dynarec.DataType.I64
                ? Dynarec.IrOp.Truncate : Dynarec.IrOp.ZeroExtend, Dynarec.DataType.I32, a);
            int failed = b.AddExit(new(1, 0, 0, 0), [new(2, word), new(3, signed)], true);
            b.Effect(Dynarec.IrOp.Guard, condition, Dynarec.Value.None, Dynarec.Value.None,
                immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: failed);
            Store(7); b.Exit(Dynarec.ExitReason.Stop, b.AddExit(Root, [], true));
        }
        else if (shape == "phi")
        {
            int no = b.CreateBlock(), join = b.CreateBlock();
            var yesValue = b.Constant(Dynarec.DataType.I32, 11);
            b.Branch(condition, join, no);
            b.SelectBlock(no); var noValue = b.Constant(Dynarec.DataType.I32, 13); b.Jump(join);
            b.SelectBlock(join);
            var value = b.Phi(Dynarec.DataType.I32, [new(entry, yesValue), new(no, noValue)]);
            b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: 2);
            b.Exit(Dynarec.ExitReason.Stop, b.AddExit(Root, [], true));
        }
        else
        {
            int yes = b.CreateBlock(), no = b.CreateBlock(); b.Branch(condition, yes, no);
            b.SelectBlock(yes); Store(7); b.Exit(Dynarec.ExitReason.Stop, b.AddExit(Root, [], true));
            b.SelectBlock(no); Store(9); b.Exit(Dynarec.ExitReason.Stop, b.AddExit(Root, [], true));
        }
        return b.Finish(entry);
    }
    private static Dynarec.IrRegion Loop()
    {
        var t = Dynarec.DataType.I32;
        var v = Enumerable.Range(0, 10).Select(i => new Dynarec.Value(i, t)).ToArray();
        Dynarec.IrInstruction C(int id, ulong value) => new(Dynarec.IrOp.Constant, v[id], Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, value);
        var blocks = new Dynarec.IrBlock[]
        {
            new(0, [], [new(Dynarec.IrOp.LoadState, v[0], Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, Auxiliary: 0),
                C(1,0), C(2,1), C(3,10),
                new(Dynarec.IrOp.LoadState,v[4],Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None,Auxiliary:1)],
                new(Dynarec.TerminalKind.Jump,1,-1,Dynarec.Value.None,Dynarec.ExitReason.None,-1)),
            new(1, [new(v[5], [new(0,v[0]),new(1,v[6])])],
                [new(Dynarec.IrOp.BudgetGuard,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None,0,0,0),
                 new(Dynarec.IrOp.Subtract,v[6],v[5],v[2],Dynarec.Value.None),
                 new(Dynarec.IrOp.LessUnsigned,v[7],v[1],v[6],Dynarec.Value.None),
                 new(Dynarec.IrOp.Equal,v[8],v[4],v[3],Dynarec.Value.None),
                 new(Dynarec.IrOp.And,v[9],v[7],v[8],Dynarec.Value.None)],
                new(Dynarec.TerminalKind.Branch,1,2,v[9],Dynarec.ExitReason.None,-1)),
            new(2, [], [new(Dynarec.IrOp.StoreState,Dynarec.Value.None,v[6],Dynarec.Value.None,Dynarec.Value.None,Auxiliary:2),
                new(Dynarec.IrOp.StoreState,Dynarec.Value.None,v[5],Dynarec.Value.None,Dynarec.Value.None,Auxiliary:3)],
                new(Dynarec.TerminalKind.Exit,-1,-1,Dynarec.Value.None,Dynarec.ExitReason.Stop,0))
        };
        return new(Identity, Root, 32, 0, blocks, Enumerable.Repeat(t, 10).ToArray(), Fields(t), [],
            [new(Root, [], true)], [], []);
    }
    private static long Signed(ulong value, int bytes) => bytes switch
    {
        1 => unchecked((sbyte)value), 2 => unchecked((short)value),
        4 => unchecked((int)value), _ => unchecked((long)value)
    };
    internal static void Run(string output)
    {
        int cases = 0;
        var rows = new List<object>();
        ulong[] inputs = [0,1,2,3,7,17,0x7F,0x80,0xFF,0x7FFF,0x8000,0xFFFF,
            0x7FFFFFFF,0x80000000,0xFFFFFFFF,0x7FFFFFFFFFFFFFFF,0x8000000000000000,ulong.MaxValue];
        foreach (var type in new[] { Dynarec.DataType.I8, Dynarec.DataType.I16, Dynarec.DataType.I32, Dynarec.DataType.I64 })
        foreach (string shape in new[] { "simple", "compound", "inverse", "shared", "guard", "phi", "masks", "loop" })
        {
            if ((shape == "masks" || shape == "loop") && type != Dynarec.DataType.I32) continue;
            var region = shape == "loop" ? Loop() : Region(type, shape);
            using var state = (SafeHandle)Activator.CreateInstance(typeof(NativeSh4FloatingPublicationTests)
                .GetNestedType("State", BindingFlags.NonPublic)!, true)!;
            using var execution = new Dynarec.ExecutionStorage();
            using var memory = new Dynarec.GuestMemory(execution, [new(1,32,12)]);
            using var services = new Dynarec.ServiceSet([]);
            var optimized = Dynarec.RegionOptimizer.Optimize(region, services, out _);
            using var runtime = new Dynarec.NativeRuntime(execution, memory, services, new Frontend(region),
                Dynarec.CreateBackend(), new(16,0), 4*1024*1024, false, false);
            int bytes = Dynarec.Bytes(type);
            ulong mask = bytes == 8 ? ulong.MaxValue : (1UL << (bytes*8))-1;
            foreach (ulong rawA in inputs)
            foreach (ulong rawB in inputs)
            {
                ulong a = rawA & mask, b = rawB & mask;
                if (shape == "loop") { a = rawA%12+1; b = rawB%2 == 0 ? 10UL : 11UL; }
                Marshal.WriteInt64(state.DangerousGetHandle(),0,unchecked((long)a));
                Marshal.WriteInt64(state.DangerousGetHandle(),8,unchecked((long)b));
                Marshal.WriteInt32(state.DangerousGetHandle(),16,0); Marshal.WriteInt32(state.DangerousGetHandle(),20,0);
                bool less = Signed(a,bytes) < Signed(b,bytes);
                bool truth = less && a < 17 || a == b;
                if (shape == "simple") truth = less;
                if (shape == "inverse") truth = !truth;
                if (shape == "masks") truth = ((a&3)&(b&6)) != 0;
                uint expected = shape == "loop" ? (uint)(b == 10 ? 0 : a-1)
                    : shape == "guard" ? truth ? 7U : (uint)a
                    : shape == "phi" ? truth ? 11U : 13U : truth ? 7U : 9U;
                var result = runtime.Run(state,32,null,Root,Dynarec.FloatingEnvironment.Default);
                uint actual = unchecked((uint)Marshal.ReadInt32(state.DangerousGetHandle(),16));
                uint second = unchecked((uint)Marshal.ReadInt32(state.DangerousGetHandle(),20));
                uint expectedSecond = shape == "shared" ? truth ? 1U : 0U
                    : shape == "guard" && !truth ? less ? 1U : 0U
                    : shape == "loop" ? (uint)(b == 10 ? 1 : a) : 0;
                if (result.Reason != Dynarec.ExitReason.Stop || actual != expected || second != expectedSecond ||
                    result.Location.Pc != (shape == "guard" && !truth ? 1UL : 0UL))
                    throw new Exception($"Predicate {type}/{shape} {a:X}/{b:X}: {actual:X}/{second:X} != {expected:X}/{expectedSecond:X}");
                cases++;
            }
            rows.Add(new { Type=type.ToString(), Shape=shape, BlocksBefore=region.Blocks.Length,
                BlocksAfter=optimized.Blocks.Length, NativeAllocationBytes=NativeMemoryConstantTests.Bytes(runtime) });
        }
        File.WriteAllText(output,JsonSerializer.Serialize(new{Cases=cases,Rows=rows},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("PASS "+cases+" native predicate/guard/phi cases");
    }
}

```

Premier contrôle du passage de prédicats : build sans erreur ni avertissement, 8 424 cas natifs indépendants réussis, puis 20 cas mémoire, 10 statuts flottants et 4 096 publications FPSCR existants réussis. État complet et image Dreamcast identiques après 400 images. DLL Chips BC1B9A94AF0C71F2356AFF99C78345F33CC76FB72B601DF0D5291F0AD7CC2161. Ces contrôles ne sont pas une mesure de gain.

### Extension du contrôle des snapshots

```diff
--- a/Native.Predicate.Tests.cs
+++ b/Native.Predicate.Tests.cs
@@ -17,13 +17,17 @@
     private static readonly Dynarec.TranslationLocation Root = new(0, 0, 0, 0);
     private static readonly Dynarec.TranslationIdentity Identity = new(new Guid("a3679533-b560-4c63-b13e-0400ee32424e"), 1, 1, 1);
     private static Dynarec.StateField[] Fields(Dynarec.DataType type)
-        => [new(0, 0, type), new(1, 8, type), new(2, 16, Dynarec.DataType.I32), new(3, 20, Dynarec.DataType.I32)];
+        => [new(0, 0, type), new(1, 8, type), new(2, 16, Dynarec.DataType.I32), new(3, 20, Dynarec.DataType.I32), new(4, 24, Dynarec.DataType.I32)];
     private static Dynarec.IrRegion Region(Dynarec.DataType type, string shape)
     {
         var b = new Dynarec.RegionBuilder(Identity, Root, 32, Fields(type));
         int entry = b.CreateBlock(); b.SelectBlock(entry);
         var a = b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: 0);
         var x = b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: 1);
+        var snapshotInput = b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: 4);
+        var snapshot = b.Emit(Dynarec.IrOp.Add, Dynarec.DataType.I32,
+            b.Emit(Dynarec.IrOp.Multiply, Dynarec.DataType.I32, snapshotInput, b.Constant(Dynarec.DataType.I32, 7)),
+            b.Constant(Dynarec.DataType.I32, 11));
         var signed = b.Emit(Dynarec.IrOp.LessSigned, Dynarec.DataType.I32, a, x);
         var unsigned = b.Emit(Dynarec.IrOp.LessUnsigned, Dynarec.DataType.I32, a, b.Constant(type, 17));
         var equal = b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32, a, x);
@@ -37,13 +41,16 @@
                 b.Emit(Dynarec.IrOp.And, type, x, b.Constant(type, 6)));
         if (shape == "shared")
             b.Effect(Dynarec.IrOp.StoreState, condition, Dynarec.Value.None, Dynarec.Value.None, auxiliary: 3);
+        if (shape == "snapshot-barrier")
+            b.Effect(Dynarec.IrOp.StoreState, b.Constant(Dynarec.DataType.I32, 0), Dynarec.Value.None,
+                Dynarec.Value.None, auxiliary: 4);
         void Store(uint value) => b.Effect(Dynarec.IrOp.StoreState, b.Constant(Dynarec.DataType.I32, value),
             Dynarec.Value.None, Dynarec.Value.None, auxiliary: 2);
-        if (shape == "guard")
+        if (shape is "guard" or "snapshot" or "snapshot-barrier")
         {
             var word = type == Dynarec.DataType.I32 ? a : b.Emit(type == Dynarec.DataType.I64
                 ? Dynarec.IrOp.Truncate : Dynarec.IrOp.ZeroExtend, Dynarec.DataType.I32, a);
-            int failed = b.AddExit(new(1, 0, 0, 0), [new(2, word), new(3, signed)], true);
+            int failed = b.AddExit(new(1, 0, 0, 0), [new(2, shape == "guard" ? word : snapshot), new(3, signed)], true);
             b.Effect(Dynarec.IrOp.Guard, condition, Dynarec.Value.None, Dynarec.Value.None,
                 immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: failed);
             Store(7); b.Exit(Dynarec.ExitReason.Stop, b.AddExit(Root, [], true));
@@ -104,7 +111,7 @@
         ulong[] inputs = [0,1,2,3,7,17,0x7F,0x80,0xFF,0x7FFF,0x8000,0xFFFF,
             0x7FFFFFFF,0x80000000,0xFFFFFFFF,0x7FFFFFFFFFFFFFFF,0x8000000000000000,ulong.MaxValue];
         foreach (var type in new[] { Dynarec.DataType.I8, Dynarec.DataType.I16, Dynarec.DataType.I32, Dynarec.DataType.I64 })
-        foreach (string shape in new[] { "simple", "compound", "inverse", "shared", "guard", "phi", "masks", "loop" })
+        foreach (string shape in new[] { "simple", "compound", "inverse", "shared", "guard", "snapshot", "snapshot-barrier", "phi", "masks", "loop" })
         {
             if ((shape == "masks" || shape == "loop") && type != Dynarec.DataType.I32) continue;
             var region = shape == "loop" ? Loop() : Region(type, shape);
@@ -114,6 +121,16 @@
             using var memory = new Dynarec.GuestMemory(execution, [new(1,32,12)]);
             using var services = new Dynarec.ServiceSet([]);
             var optimized = Dynarec.RegionOptimizer.Optimize(region, services, out _);
+            if (shape is "snapshot" or "snapshot-barrier")
+            {
+                bool movedLoad = false;
+                foreach (var block in optimized.Blocks)
+                    if (block.Terminal.Kind == Dynarec.TerminalKind.Exit &&
+                        optimized.Exits[block.Terminal.ExitMap].Location.Pc == 1)
+                        foreach (var instruction in block.Instructions)
+                            if (instruction.Op == Dynarec.IrOp.LoadState && instruction.Auxiliary == 4) movedLoad = true;
+                if (movedLoad != (shape == "snapshot")) throw new Exception("Snapshot load crossed a state mutation.");
+            }
             using var runtime = new Dynarec.NativeRuntime(execution, memory, services, new Frontend(region),
                 Dynarec.CreateBackend(), new(16,0), 4*1024*1024, false, false);
             int bytes = Dynarec.Bytes(type);
@@ -126,22 +143,24 @@
                 Marshal.WriteInt64(state.DangerousGetHandle(),0,unchecked((long)a));
                 Marshal.WriteInt64(state.DangerousGetHandle(),8,unchecked((long)b));
                 Marshal.WriteInt32(state.DangerousGetHandle(),16,0); Marshal.WriteInt32(state.DangerousGetHandle(),20,0);
+                Marshal.WriteInt32(state.DangerousGetHandle(),24,unchecked((int)(a^b)));
                 bool less = Signed(a,bytes) < Signed(b,bytes);
                 bool truth = less && a < 17 || a == b;
                 if (shape == "simple") truth = less;
                 if (shape == "inverse") truth = !truth;
                 if (shape == "masks") truth = ((a&3)&(b&6)) != 0;
                 uint expected = shape == "loop" ? (uint)(b == 10 ? 0 : a-1)
+                    : shape is "snapshot" or "snapshot-barrier" ? truth ? 7U : unchecked((uint)(a^b)*7U+11U)
                     : shape == "guard" ? truth ? 7U : (uint)a
                     : shape == "phi" ? truth ? 11U : 13U : truth ? 7U : 9U;
                 var result = runtime.Run(state,32,null,Root,Dynarec.FloatingEnvironment.Default);
                 uint actual = unchecked((uint)Marshal.ReadInt32(state.DangerousGetHandle(),16));
                 uint second = unchecked((uint)Marshal.ReadInt32(state.DangerousGetHandle(),20));
                 uint expectedSecond = shape == "shared" ? truth ? 1U : 0U
-                    : shape == "guard" && !truth ? less ? 1U : 0U
+                    : (shape is "guard" or "snapshot" or "snapshot-barrier") && !truth ? less ? 1U : 0U
                     : shape == "loop" ? (uint)(b == 10 ? 1 : a) : 0;
                 if (result.Reason != Dynarec.ExitReason.Stop || actual != expected || second != expectedSecond ||
-                    result.Location.Pc != (shape == "guard" && !truth ? 1UL : 0UL))
+                    result.Location.Pc != ((shape is "guard" or "snapshot" or "snapshot-barrier") && !truth ? 1UL : 0UL))
                     throw new Exception($"Predicate {type}/{shape} {a:X}/{b:X}: {actual:X}/{second:X} != {expected:X}/{expectedSecond:X}");
                 cases++;
             }
```

Correction de compilation du déplacement de snapshots : le prédicat Integer est privé à certains émetteurs, pas à RegionOptimizer. Le passage partagé utilise explicitement le groupe DataType.I8/I16/I32/I64. Aucun traitement flottant n'est ainsi déplacé.

Validation du passage prédicats et snapshots : build Release réussi ; 11 016 cas natifs indépendants réussis, ainsi que les 20 cas mémoire, 10 cas flottants et 4 096 publications FPSCR existants. La vérification Dreamcast sur 400 images est terminée ; ses empreintes sont contrôlées avant la mesure FPS chauffée. DLL : 64EF6D4FCD118F1529050EEFB6C2A03D7F059A1E9E0224CF6501B7487228CFC8. Le débit de cette validation à froid n'est pas une référence FPS.

Mesure chauffée des prédicats et snapshots : Release dynarec 63,971202 FPS (1 920 images / 30,0135051 s), contre 67,353615 avant ce passage, soit -5,02 %. Empreintes finales des 400 images strictement identiques à la référence. Le changement est fonctionnel mais aucun gain n'est établi ; attribution native avant décision de conservation.

## Compléter la disposition native des blocs

La transformation des gardes ajoutait des branches mais les émetteurs conservaient systématiquement les sauts, même vers le successeur physique. Correction générique, sans politique invitée : disposer les successeurs avant les sorties, supprimer les sauts vers le bloc immédiatement suivant et conserver les copies phi sur leur seule arête. Les trois backends reçoivent le même mécanisme.

- [x] Modifier Compilation/Dynarec.Predicates.cs : ajouter NativeBlockOrder commun.
- [x] Modifier les émetteurs X64, X86 et Arm64 : utiliser cet ordre et préserver les copies phi lors de la suppression des sauts contigus.
- [ ] Écrire ici les contrôles natifs, les empreintes des 400 images et le résultat FPS ; retirer les instruments ajoutés après transcription.

### src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Predicates.cs
```diff
--- avant
+++ apres
@@ -123,6 +123,36 @@
         internal bool Folded(Value value) => !value.IsNone && _comparisons.ContainsKey(value.Id);
         internal bool TryGet(Value value, out IrInstruction comparison)
             => _comparisons.TryGetValue(value.Id, out comparison);
+    }
+
+    // Physical layout only: keep a successor contiguous and postpone exit blocks.
+    private static int[] NativeBlockOrder(IrRegion region)
+    {
+        var order = new List<int>(region.Blocks.Length);
+        var emitted = new bool[region.Blocks.Length];
+        var pending = new Stack<int>();
+        Visit(region.Entry);
+        for (int id = 0; id < region.Blocks.Length; id++) Visit(id);
+        return order.ToArray();
+
+        void Visit(int first)
+        {
+            pending.Push(first);
+            while (pending.TryPop(out int id))
+            {
+                if (emitted[id]) continue;
+                emitted[id] = true; order.Add(id);
+                Terminal end = region.Blocks[id].Terminal;
+                if (end.Kind == TerminalKind.Jump) pending.Push(end.Taken);
+                else if (end.Kind == TerminalKind.Branch)
+                {
+                    bool preferTaken = region.Blocks[end.Taken].Terminal.Kind != TerminalKind.Exit ||
+                        region.Blocks[end.NotTaken].Terminal.Kind == TerminalKind.Exit;
+                    pending.Push(preferTaken ? end.NotTaken : end.Taken);
+                    pending.Push(preferTaken ? end.Taken : end.NotTaken);
+                }
+            }
+        }
     }
 
     internal static partial class RegionOptimizer
```

### src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
```diff
--- avant
+++ apres
@@ -468,16 +468,28 @@
             return false;
         }
 
-        internal void EndBlock(IrBlock block)
+        internal void EndBlock(IrBlock block, int nextBlock)
         {
             Terminal end = block.Terminal;
             switch (end.Kind)
             {
                 case TerminalKind.Jump:
                     _phiEdge(block.Id, end.Taken);
-                    _assembler.Jump(_blocks[end.Taken]);
+                    if (end.Taken != nextBlock) _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
+                    if (nextBlock == end.Taken && _region.Blocks[end.NotTaken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, false, _blocks[end.NotTaken]);
+                        _phiEdge(block.Id, end.Taken);
+                        break;
+                    }
+                    if (nextBlock == end.NotTaken && _region.Blocks[end.Taken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, true, _blocks[end.Taken]);
+                        _phiEdge(block.Id, end.NotTaken);
+                        break;
+                    }
                     int otherwise = _assembler.Code.Label();
                     _values.JumpIf(end.Condition, false, otherwise);
                     _phiEdge(block.Id, end.Taken);
@@ -1402,9 +1414,10 @@
         var memory = new X64MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
         // Emit the declared entry first without adding a dispatch jump.
         var entryOffsets = new int[region.Blocks.Length];
-        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
-        {
-            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
+        int[] blockOrder = NativeBlockOrder(region);
+        for (int ordinal = 0; ordinal < blockOrder.Length; ordinal++)
+        {
+            int id = blockOrder[ordinal];
             IrBlock block = region.Blocks[id];
             entryOffsets[id] = assembler.Code.Position;
             control.BeginBlock(id);
@@ -1416,7 +1429,7 @@
                     memory.TryEmit(id, i, instruction)) continue;
                 throw Errors.Create(ErrorCode.Graph);
             }
-            control.EndBlock(block);
+            control.EndBlock(block, ordinal + 1 < blockOrder.Length ? blockOrder[ordinal + 1] : Limits.NoIndex);
         }
         memory.EmitColdPaths();
         control.EmitColdExits();
```

### src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
```diff
--- avant
+++ apres
@@ -691,6 +691,18 @@
                     return true;
                 case IrOp.Select:
                     int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
+                    if (nextBlock == end.Taken && _region.Blocks[end.NotTaken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, false, _blocks[end.NotTaken]);
+                        _phiEdge(block.Id, end.Taken);
+                        break;
+                    }
+                    if (nextBlock == end.NotTaken && _region.Blocks[end.Taken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, true, _blocks[end.Taken]);
+                        _phiEdge(block.Id, end.NotTaken);
+                        break;
+                    }
                     int otherwise = _assembler.Code.Label();
                     int done = _assembler.Code.Label();
                     _assembler.Test(condition, condition, false);
@@ -884,14 +896,14 @@
             return false;
         }
 
-        internal void EndBlock(IrBlock block)
+        internal void EndBlock(IrBlock block, int nextBlock)
         {
             Terminal end = block.Terminal;
             switch (end.Kind)
             {
                 case TerminalKind.Jump:
                     _phiEdge(block.Id, end.Taken);
-                    _assembler.Jump(_blocks[end.Taken]);
+                    if (end.Taken != nextBlock) _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
                     int otherwise = _assembler.Code.Label();
@@ -1563,9 +1575,10 @@
         var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
         // Emit the declared entry first without adding a dispatch jump.
         var entryOffsets = new int[region.Blocks.Length];
-        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
-        {
-            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
+        int[] blockOrder = NativeBlockOrder(region);
+        for (int ordinal = 0; ordinal < blockOrder.Length; ordinal++)
+        {
+            int id = blockOrder[ordinal];
             IrBlock block = region.Blocks[id];
             entryOffsets[id] = assembler.Code.Position;
             control.BeginBlock(id);
@@ -1577,7 +1590,7 @@
                     memory.TryEmit(id, i, instruction)) continue;
                 throw Errors.Create(ErrorCode.Graph);
             }
-            control.EndBlock(block);
+            control.EndBlock(block, ordinal + 1 < blockOrder.Length ? blockOrder[ordinal + 1] : Limits.NoIndex);
         }
         memory.EmitColdPaths();
         control.EmitColdExits();
```

### src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
```diff
--- avant
+++ apres
@@ -827,15 +827,28 @@
             return false;
         }
 
-        internal void EndBlock(IrBlock block)
+        internal void EndBlock(IrBlock block, int nextBlock)
         {
             Terminal end = block.Terminal;
             switch (end.Kind)
             {
                 case TerminalKind.Jump:
-                    _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
+                    _phiEdge(block.Id, end.Taken);
+                    if (end.Taken != nextBlock) _assembler.Jump(_blocks[end.Taken]);
                     break;
                 case TerminalKind.Branch:
+                    if (nextBlock == end.Taken && _region.Blocks[end.NotTaken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, false, _blocks[end.NotTaken]);
+                        _phiEdge(block.Id, end.Taken);
+                        break;
+                    }
+                    if (nextBlock == end.NotTaken && _region.Blocks[end.Taken].Phis.IsEmpty)
+                    {
+                        _values.JumpIf(end.Condition, true, _blocks[end.Taken]);
+                        _phiEdge(block.Id, end.NotTaken);
+                        break;
+                    }
                     int otherwise = _assembler.Code.Label();
                     _values.JumpIf(end.Condition, false, otherwise);
                     _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
@@ -1659,9 +1672,10 @@
         var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
         // Emit the declared entry first without adding a dispatch jump.
         var entryOffsets = new int[region.Blocks.Length];
-        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
-        {
-            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
+        int[] blockOrder = NativeBlockOrder(region);
+        for (int ordinal = 0; ordinal < blockOrder.Length; ordinal++)
+        {
+            int id = blockOrder[ordinal];
             IrBlock block = region.Blocks[id];
             entryOffsets[id] = assembler.Code.Position;
             control.BeginBlock(id);
@@ -1673,7 +1687,7 @@
                     memory.TryEmit(id, i, instruction)) continue;
                 throw Errors.Create(ErrorCode.Graph);
             }
-            control.EndBlock(block);
+            control.EndBlock(block, ordinal + 1 < blockOrder.Length ? blockOrder[ordinal + 1] : Limits.NoIndex);
         }
         memory.EmitColdPaths();
         control.EmitColdExits();
```

Correction de l’application x86 : la première occurrence du label otherwise appartient à FloatMultiplyAdd ; le remplacement de disposition doit viser uniquement EndBlock. Le bloc a été déplacé dans EndBlock, sans changement du chemin flottant.

Capture prédicats avant correction de disposition : 59,983672 FPS instrumentés ; 1 915 positions natives, zéro erreur de contexte. SH-4 natif 56,50 %, SH-4 géré 21,36 %, Common géré 2,82 % des positions. Ce sont des positions échantillonnées, pas des durées exactes. Cache stable à 2 385 bindings pendant le relevé. La réduction des images seules ne démontre donc aucun gain de débit.

La disposition native corrigée compile sans avertissement ni erreur. Les 11 016 cas de prédicats/phis/snapshots passent à nouveau, ainsi que les 20 cas mémoire, 10 cas flottants et 4 096 publications FPSCR existants.

Disposition native : contrôle des 400 images réussi, mêmes empreintes complètes état/image. DLL 9D8D52345284E267B9D8168A524DAD34BFF2DDE84D94ED8C9E03988001515D2F. La mesure à froid de ce contrôle n'est pas utilisée comme résultat FPS.

Passage complet avec disposition : Release dynarec 70,096087 FPS, 2 103 images / 30,0016747 s. Écart +9,57 % contre 63,971202 sans la disposition corrigée ; +4,07 % contre 67,353615 avant le passage prédicats. Le gain doit encore être confirmé en comparaison alternée ; ce résultat reste très inférieur à l'objectif. État et image identiques sur 400 images. Aucun changement de contrôle flottant hôte.

## Confirmer le gain du passage complet

- [ ] Écrire la référence sans prédicats/disposition dans Current/ReleaseBaseline à partir des quatre fichiers Common avant ce lot, en restaurant immédiatement leurs contenus de travail dans finally. Les autres corrections SH-4 restent identiques.
- [ ] Écrire ici et dans les JSON du banc les passages alternés A/B/B/A, même scène, 10 s de chauffe et 30 s de mesure.
- [ ] Restaurer les deux fichiers du banc Common et supprimer le seul Native.Predicate.Tests.cs ajouté, après transcription de ses résultats.

Profil disposition : 66,089280 FPS instrumentés, 1 912 positions, zéro erreur de contexte ; SH-4 natif 50,58 %, SH-4 géré 23,22 %. Le bloc 8C16983A passe de 10 168 à 9 356 octets depuis le parcours flottant conservé, mais les spills restent à 144 octets. La comparaison alternée doit établir le gain réel.

La construction A doit aussi neutraliser le nouveau fichier Predicates durant la compilation : sinon sa classe partielle rencontre la classe non partielle historique. Le fichier est restauré avec les quatre autres dans finally.

Comparaison alternée A1 (sans le passage prédicats/disposition) : 63,759216 FPS, 1 913 images / 30,0035055 s ; DLL 2FEEDCB6D30BBB2A252FA72171DEDDEE9D7487D49FC42C20609660407A4AC4ED. Les autres corrections SH-4 sont conservées dans A et B. Capture après disposition : 22,23 % des positions attribuées au corps d'instructions mémoire, 10,51 % au flottant natif, 16,68 % à l'entrée/fin hors corps ; aucune instruction invitée modifiée ni point invité inconnu. CalculateInnerProduct représente 11,87 % des positions, ses deux enveloppes FIPR/FTRV 5,75 %. Ces classes sont échantillonnées, pas des chronométrages exacts par instruction. La comparaison ancien/Flycast confirme l'usage des comparaisons flottantes matérielles ; leur seule suppression actuelle ne peut pas expliquer tout l'écart, elles ne représentent que 16 positions sur 1 912 dans ce relevé.

Comparaison A/B/B/A achevée : 63.759216, 68.931146, 69.389102, 66.073256 FPS. Moyenne A 64.916236, moyenne B 69.160124, gain 6.54 %. Les deux passages B dépassent les deux passages A : le passage générique complet est conservé. Cela ne résout pas la régression globale ni ne démontre 150 FPS. Contrôles natifs exécutés sur x64 ; X86 et Arm64 compilés, sans exécution sur un hôte correspondant.

Les 11 016 contrôles ponctuels et les 4 126 contrôles existants sont transcrits ; retrait du seul fichier Native.Predicate.Tests.cs et restauration des deux fichiers de banc préexistants. Les résultats des mesures machine et profils restent conservés.

## Adresses mémoire : supprimer les calculs déjà résolus par l’IR

La résolution SQ recalcule chaque octet d’index de page depuis une adresse masquée dont ces octets sont fixes. Les adresses étendues depuis I32 subissent aussi un contrôle des bits 32–63 pourtant nuls par construction. Correction uniquement à la compilation : déduire les bits connus des constantes, copies, extensions, troncatures, AND/OR ; charger les mêmes tables à offset constant lorsque l’index est connu. Les permissions, devices, longueurs, remappings et observations de code restent contrôlés à chaque accès. Aucun pointeur de mapping n’est figé.

- [x] Créer Compilation/Dynarec.Address.Bits.cs : déduire les bits connus des seules opérations utilisées, sans règle SH-4.
- [x] Modifier les trois MemoryEmitter X64/X86/Arm64 : supprimer seulement les calculs et tests démontrés redondants.
- [x] Modifier le banc mémoire ponctuellement pour vérifier les adresses masquées, la frontière de page, les permissions et le remapping ; transcrire et retirer ces ajouts.
- [x] Écrire ici les empreintes des 400 images puis les FPS, comparer au passage précédent, conserver ou retirer cette seule étape.

### src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Address.Bits.cs
```diff
--- avant
+++ apres
@@ -0,0 +1,65 @@
+using System;
+
+namespace RetroMediaLab.Chips.Common.Dynarec;
+
+internal static partial class Dynarec
+{
+    // Facts derived solely from integer SSA expressions; no mapping is cached here.
+    private sealed class AddressBits
+    {
+        private readonly record struct Bits(ulong Zero, ulong One);
+        private readonly IrInstruction?[] _definitions;
+        private readonly Bits[] _facts;
+        private readonly byte[] _ready;
+
+        internal AddressBits(IrRegion region)
+        {
+            _definitions = new IrInstruction?[region.Types.Length];
+            _facts = new Bits[region.Types.Length];
+            _ready = new byte[region.Types.Length];
+            foreach (IrBlock block in region.Blocks)
+                foreach (IrInstruction instruction in block.Instructions)
+                    if (!instruction.Result.IsNone)
+                        _definitions[instruction.Result.Id] = instruction;
+        }
+
+        internal bool Zero(Value value, ulong mask) => (Get(value).Zero & mask) == mask;
+
+        internal bool Slice(Value value, int shift, out int index)
+        {
+            Bits bits = Get(value);
+            ulong mask = Limits.DispatchMask << shift;
+            index = (int)((bits.One >> shift) & Limits.DispatchMask);
+            return ((bits.Zero | bits.One) & mask) == mask;
+        }
+
+        private Bits Get(Value value)
+        {
+            int width = Bytes(value.Type) * Limits.ByteBits;
+            ulong mask = width >= Limits.AddressBits ? ulong.MaxValue : (1UL << width) - 1;
+            Bits unknown = new(~mask, 0);
+            if (_ready[value.Id] == 2) return _facts[value.Id];
+            if (_ready[value.Id] == 1) return unknown;
+            _ready[value.Id] = 1;
+            Bits bits = unknown;
+            if (_definitions[value.Id] is { } instruction)
+            {
+                if (instruction.Op == IrOp.Constant)
+                    bits = new(~instruction.Immediate, instruction.Immediate);
+                else if (instruction.Op is IrOp.Copy or IrOp.ZeroExtend or IrOp.Truncate)
+                    bits = Get(instruction.A);
+                else if (instruction.Op is IrOp.And or IrOp.Or)
+                {
+                    Bits first = Get(instruction.A), second = Get(instruction.B);
+                    bits = instruction.Op == IrOp.And
+                        ? new(first.Zero | second.Zero, first.One & second.One)
+                        : new(first.Zero & second.Zero, first.One | second.One);
+                }
+            }
+            bits = new((bits.Zero & mask) | ~mask, bits.One & mask);
+            _facts[value.Id] = bits;
+            _ready[value.Id] = 2;
+            return bits;
+        }
+    }
+}
```

### src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
```diff
--- avant
+++ apres
@@ -754,6 +754,7 @@
         private readonly X64ValueEmitter _values;
         private readonly IntelAssembler _assembler;
         private readonly GuestMemoryLayout _memory;
+        private readonly AddressBits _addressBits;
         private readonly X64FloatingEmitter _floating;
         private readonly Action<int, int, IrInstruction> _slow;
         private readonly List<SlowPath> _paths = [];
@@ -763,6 +764,7 @@
             GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
         {
             _region = region; _layout = layout; _values = values;
+            _addressBits = new(region);
             _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
         }
 
@@ -805,14 +807,15 @@
             MemorySpaceSpec space, bool write, int slow)
         {
             Address(guest);
-            if (space.AddressBits < Limits.AddressBits)
+            if (space.AddressBits < Limits.AddressBits &&
+                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
             {
                 _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                 _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, true);
                 _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                 _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
             }
-            if (access.Alignment != 1)
+            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
             {
                 _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                 _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, true);
@@ -825,8 +828,14 @@
             int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
             for (int level = levels - 1; level >= 0; level--)
             {
+                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
+                if (_addressBits.Slice(guest, shift, out int part))
+                {
+                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
+                        checked(part * sizeof(ulong)), sizeof(ulong), false, true);
+                    continue;
+                }
                 Address(guest);
-                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                 if (shift != 0)
                     _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, checked((byte)shift), true);
                 _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, true);
```

### src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
```diff
--- avant
+++ apres
@@ -1376,6 +1376,7 @@
         private readonly X86ValueEmitter _values;
         private readonly IntelAssembler _assembler;
         private readonly GuestMemoryLayout _memory;
+        private readonly AddressBits _addressBits;
         private readonly X86FloatingEmitter _floating;
         private readonly Action<int, int, IrInstruction> _slow;
         private readonly List<SlowPath> _paths = [];
@@ -1385,6 +1386,7 @@
             GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
         {
             _region = region; _layout = layout; _values = values;
+            _addressBits = new(region);
             _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
         }
 
@@ -1441,7 +1443,8 @@
         private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
             MemorySpaceSpec space, bool write, int slow)
         {
-            if (guest.Type == DataType.I64 && space.AddressBits < Limits.AddressBits)
+            if (guest.Type == DataType.I64 && space.AddressBits < Limits.AddressBits &&
+                !_addressBits.Zero(guest, ulong.MaxValue << Math.Max(space.AddressBits, PackedEncoding.Low32Bits)))
             {
                 _values.WideValues.Part(guest, true, IntelRegisters.Accumulator);
                 if (space.AddressBits > PackedEncoding.Low32Bits)
@@ -1451,14 +1454,15 @@
                 _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
             }
             Address(guest);
-            if (space.AddressBits < PackedEncoding.Low32Bits)
+            if (space.AddressBits < PackedEncoding.Low32Bits &&
+                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
             {
                 _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                 _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, false);
                 _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, false);
                 _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
             }
-            if (access.Alignment != 1)
+            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
             {
                 _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                 _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, false);
@@ -1472,6 +1476,12 @@
             for (int level = levels - 1; level >= 0; level--)
             {
                 int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
+                if (_addressBits.Slice(guest, shift, out int part))
+                {
+                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
+                        checked(part * sizeof(uint)), sizeof(uint), false, false);
+                    continue;
+                }
                 if (guest.Type == DataType.I64)
                 {
                     _values.WideValues.Read(guest, 0);
```

### src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
```diff
--- avant
+++ apres
@@ -1503,6 +1503,7 @@
         private readonly ArmValueEmitter _values;
         private readonly ArmAssembler _assembler;
         private readonly GuestMemoryLayout _memory;
+        private readonly AddressBits _addressBits;
         private readonly ArmFloatingEmitter _floating;
         private readonly Action<int, int, IrInstruction> _slow;
         private readonly List<SlowPath> _paths = [];
@@ -1512,6 +1513,7 @@
             GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
         {
             _region = region; _layout = layout; _values = values;
+            _addressBits = new(region);
             _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
         }
 
@@ -1554,14 +1556,15 @@
             MemorySpaceSpec space, bool write, int slow)
         {
             Address(guest);
-            if (space.AddressBits < Limits.AddressBits)
+            if (space.AddressBits < Limits.AddressBits &&
+                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
             {
                 _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                     ArmEncoding.Scratch, space.AddressBits, true);
                 _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                 _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
             }
-            if (access.Alignment != 1)
+            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
             {
                 _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(access.Alignment - 1), true);
                 _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
@@ -1574,8 +1577,14 @@
             int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
             for (int level = levels - 1; level >= 0; level--)
             {
+                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
+                if (_addressBits.Slice(guest, shift, out int part))
+                {
+                    _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch,
+                        checked(part * sizeof(ulong)), sizeof(ulong), false, true);
+                    continue;
+                }
                 Address(guest);
-                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                 if (shift != 0)
                     _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.Scratch, ArmEncoding.Scratch, shift, true);
                 _assembler.Extend(ArmEncoding.Scratch, ArmEncoding.Scratch, sizeof(byte), false, true);
```

Contrôle ponctuel des adresses : ajout de 60 cas de pages masquées (trois bases, cinq offsets, lecture/écriture et RAM/ROM), avec frontière de page, alignement et remapping. Les 20 cas existants restent exécutés.
```diff
--- 
+++ 
@@ -19,7 +19,7 @@
         internal byte* Pointer => (byte*)handle;
         protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
     }
-    private sealed class Frontend(ulong address, bool dynamic, bool write, int alignment) : Dynarec.IRegionFrontend
+    private sealed class Frontend(ulong address, bool dynamic, bool write, int alignment, bool masked) : Dynarec.IRegionFrontend
     {
         public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
         public Dynarec.TranslationIdentity Identity => new(new Guid("33ef22d1-1b32-4406-8ca1-298b60d94bdd"),1,1,1);
@@ -32,6 +32,13 @@
             int entry=builder.CreateBlock();builder.SelectBlock(entry);
             var pointer=dynamic ? builder.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I64,auxiliary:0)
                 : builder.Constant(Dynarec.DataType.I64,address);
+            if (masked)
+            {
+                pointer=builder.Emit(Dynarec.IrOp.Truncate,Dynarec.DataType.I32,pointer);
+                pointer=builder.Emit(Dynarec.IrOp.And,Dynarec.DataType.I32,pointer,builder.Constant(Dynarec.DataType.I32,63));
+                pointer=builder.Emit(Dynarec.IrOp.Or,Dynarec.DataType.I32,pointer,builder.Constant(Dynarec.DataType.I32,address & ~63UL));
+                pointer=builder.Emit(Dynarec.IrOp.ZeroExtend,Dynarec.DataType.I64,pointer);
+            }
             int before=builder.AddExit(location,[],false),after=builder.AddExit(location,[],true);
             int access=builder.AddMemoryAccess(new(1,4,alignment,false,false,0,1));
             if(write)
@@ -64,7 +71,7 @@
         return (int)Member(Member(Member(Member(binding,"Code"),"Code"),"_allocation"),"Bytes");
     }
     private static object Case(string name,int bits,int pageShift,ulong page,ulong address,
-        bool dynamic=false,bool write=false,bool rom=false,bool mapped=true,int alignment=1,int length=4096,bool remap=false)
+        bool dynamic=false,bool write=false,bool rom=false,bool mapped=true,int alignment=1,int length=4096,bool remap=false,bool masked=false)
     {
         using var state=new State();
         using var execution=new Dynarec.ExecutionStorage();
@@ -78,7 +85,7 @@
         using var services=new Dynarec.ServiceSet([
             new(0,(nint)(delegate* unmanaged<Dynarec.NativeContext*,ulong,uint>)&Read,Dynarec.DataType.I32,[Dynarec.DataType.I64],effects,true),
             new(1,(nint)(delegate* unmanaged<Dynarec.NativeContext*,ulong,uint,void>)&Write,null,[Dynarec.DataType.I64,Dynarec.DataType.I32],effects,true)]);
-        var frontend=new Frontend(address,dynamic,write,alignment);
+        var frontend=new Frontend(address,dynamic,write,alignment,masked);
         using var runtime=new Dynarec.NativeRuntime(execution,memory,services,frontend,Dynarec.CreateBackend(),new(16,0),4*1024*1024,false,false);
         *(ulong*)state.Pointer=address;
         bool direct=mapped && (!write||!rom) && (bits==64 || (address>>bits)==0)
@@ -113,6 +120,13 @@
     {
         if(args.Length>1 && args[1]=="loop"){NativeFloatingStatusTests.Benchmark(args[0]);return;}
         var cases=new List<object>();
+        foreach(ulong page in new ulong[]{0xE0000000,0x8C012000,0xFFFFFFC0})
+            foreach(ulong offset in new ulong[]{0,1,28,60,61})
+                foreach(bool write in new[]{false,true})
+                    foreach(bool rom in new[]{false,true})
+                        cases.Add(Case($"masked {page:X}/{offset}/{write}/{rom}",32,6,page,page+offset,true,write,rom,
+                            alignment:offset==1?4:1,length:64,remap:!write && offset<=60 && offset!=1,masked:true));
+
         foreach(bool dynamic in new[]{false,true})
         {
             string suffix=dynamic?" variable":" constante";
```

Adresses : build Release réussi, zéro avertissement/erreur ; 80 cas mémoire, 10 cas flottants et 4 096 publications FPSCR réussis. Le contrôle Dreamcast sur 400 images conserve les empreintes exactes état/image. DLL 01B202CED66F4936242F815100E3239041094A861D833C38B2A19CD8ED7C8D6E. Aucun gain FPS annoncé avant la mesure chauffée.

Adresses, premier résultat chauffé : 74,760542 FPS (2 243 images / 30,0024576 s), contre 69,160124 de moyenne du passage précédent. Le gain apparent de 8,10 % reste à confirmer par comparaison alternée ; les empreintes des 400 images sont identiques.

- [ ] Créer Temporary/Dreamcast.Adresses.Reference.py pour construire A : la copie compressée dépasse la longueur maximale d'une commande Windows. Le script restaure les émetteurs dans finally ; sa suppression est assurée par le finally du lanceur après construction.

Capture des adresses : 71,594983 FPS instrumentés, 1 928 positions, zéro erreur de contexte. Les 2 385 bindings restent stables. Les adresses de mappings ne sont pas figées : seules les opérations sur les bits de l'adresse invitée sont résolues. Les PowerShell administrateurs 41848, 54348 et 3392 sont toujours ouverts. Le script de référence A a été supprimé après restauration des trois sources.

Adresses A1/B1 : 71,337431 / 74,607344 FPS. Sur le même bloc 8C16985E, les cinq segments de résolution SQ passent de 42/41/41/41/41 à 22/21/21/21/21 instructions natives statiques entre racine mémoire et accès de données. Le nombre d'accès invité ne change pas ; permissions et longueur restent contrôlées. Ce comptage décrit le code généré, pas des latences d'instructions.

Adresses B2 : 72,895673 FPS. Les deux passages B dépassent A1 ; dernier passage A en cours avant décision finale.

Les 60 cas mémoire masqués ajoutés ponctuellement ont été retirés après transcription : restauration du fichier de test préexistant. Les 80 cas testaient les bases E0000000, 8C012000 et FFFFFFC0, offsets 0/1/28/60/61, RAM/ROM, lecture/écriture, alignement, refus et remapping. Les 20 cas préexistants, 10 flottants et 4 096 publications FPSCR restent dans le banc original.

Le dernier A2 à 69,389480 FPS est exclu de la comparaison : la reconstruction du banc ponctuel restauré a chevauché la mesure (DLL de test écrite à 07:55:38, fenêtre commencée à 07:55:19). Il est conservé comme relevé perturbé, et A2 est relancé seul. Aucun gain n'est calculé avec ce passage.

Adresses A/B/B/A valides : 71.337431, 74.607344, 72.895673, 69.050324 FPS. Moyenne A 70.193877, moyenne B 73.751508, gain 5.07 %. Les deux B dépassent les deux A ; cette étape est conservée. Le passage A2 perturbé n’entre pas dans ces valeurs.

## Domaine de sortie connu : ne pas le reconstruire à chaque bloc normal

La route active FinishNativeDestination appelle toujours Destination : lecture FPSCR/SR/clé, masques, extensions, publication et comparaisons de domaine Common, même après un bloc normal dont la clé est restée identique. Correction dans le frontend SH-4, avec l’API AddExit existante : publier uniquement le PC lorsque le domaine est démontré inchangé. Le flag de compilation est capturé avant les branches de fin, pour ne pas confondre le chemin SynchronizeTime et son voisin sans appel.

Les écritures SHIL directes dans FPSCR/SR restent marquées pour tout le bloc (FRCHG/FSCHG peuvent précéder le rafraîchissement de la clé). Les continuations, le MMU actif, les changements de contrôle non vérifiés, UpdateInterrupts et SynchronizeTime conservent Destination complet. Aucun contrôle flottant hôte ni Common modifié.

- [ ] Modifier Sh4.Compilation.Builder.cs : mémoriser les écritures SHIL directes des contrôles, uniquement à la compilation.
- [ ] Modifier Sh4.Compilation.Control.cs : propager séparément la possibilité de changement à chaque chemin de sortie et employer le domaine fixe dans le seul cas démontré.
- [ ] Modifier Constants/Sh4.Compilation.Constants.cs : FrontendRevision 14.
- [ ] Écrire ici les empreintes des 400 images et le résultat FPS ; conserver seulement après vérification.

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
```diff
--- avant
+++ apres
@@ -12,7 +12,7 @@
     private readonly int _entry;
     private readonly Stack<int> _joins = [];
     private uint _chargedCycles;
-    private bool _hasCheckpoint, _controlCheckRequired;
+    private bool _hasCheckpoint, _controlCheckRequired, _directControlWrite;
     private ulong _checkpointPc;
 
     private void BeginIf(Dynarec.Value condition)
@@ -197,6 +197,9 @@
             throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
         int offset = checked((int)parameter.GetRegisterOffset() + lane * sizeof(uint));
         StoreState(offset, value);
+        // SHIL control writes can precede their cached-key refresh (FRCHG/FSCHG).
+        if (offset == Sh4ContextLayout.Fpscr || offset == Sh4ContextLayout.SrStatus)
+            _directControlWrite = true;
     }
 
     private Dynarec.Value Extend(Dynarec.Value value, bool signed)
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Control.cs
```diff
--- avant
+++ apres
@@ -81,6 +81,7 @@
 
     private void FinishGuestBlock()
     {
+        bool controlMayChange = _controlCheckRequired || _directControlWrite;
         Dynarec.Value pc;
         switch (_block.BlockType)
         {
@@ -98,9 +99,9 @@
                 int taken = _b.CreateBlock(), notTaken = _b.CreateBlock();
                 _b.Branch(condition, taken, notTaken);
                 _b.SelectBlock(taken);
-                FinishGuestDestination(U(_block.BranchAddress), false);
+                FinishGuestDestination(U(_block.BranchAddress), false, controlMayChange);
                 _b.SelectBlock(notTaken);
-                FinishGuestDestination(U(_block.NextAddress), false);
+                FinishGuestDestination(U(_block.NextAddress), false, controlMayChange);
                 return;
             }
             case BET_DynamicJump:
@@ -115,14 +116,15 @@
             default:
                 throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         }
-        FinishGuestDestination(pc, _block.BlockType is BET_StaticIntr or BET_DynamicIntr);
+        FinishGuestDestination(pc, _block.BlockType is BET_StaticIntr or BET_DynamicIntr, controlMayChange);
     }
 
-    private void FinishGuestDestination(Dynarec.Value pc, bool updateInterrupts)
+    private void FinishGuestDestination(Dynarec.Value pc, bool updateInterrupts, bool controlMayChange)
     {
         ContextWord(Sh4ContextLayout.Pc, pc);
         if (updateInterrupts)
         {
+            controlMayChange = true;
             CallValue(Sh4CompilationConstants.Helper.UpdateInterrupts, Dynarec.DataType.I64);
             pc = ContextWord(Sh4ContextLayout.Pc);
         }
@@ -150,14 +152,26 @@
 
         _b.SelectBlock(synchronize);
         CallValue(Sh4CompilationConstants.Helper.SynchronizeTime, Dynarec.DataType.I64);
-        FinishNativeDestination(ContextWord(Sh4ContextLayout.Pc));
+        FinishNativeDestination(ContextWord(Sh4ContextLayout.Pc), true);
 
         _b.SelectBlock(dispatch);
-        FinishNativeDestination(pc);
+        FinishNativeDestination(pc, controlMayChange);
     }
 
-    private void FinishNativeDestination(Dynarec.Value pc)
+    private void FinishNativeDestination(Dynarec.Value pc, bool controlMayChange)
     {
+        // A normal entry has a fixed domain unless an instruction or helper changed it.
+        // Resumed entries and directly written controls retain their full publication.
+        if (!controlMayChange && _key.Continuation == 0 &&
+            (_key.Mode & Sh4CompilationConstants.MmuMode) == 0)
+        {
+            int destination = _b.AddExit(
+                new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
+                [new(Dynarec.LocationField.Pc, Extend(pc, false))]);
+            _b.Exit(Dynarec.ExitReason.None, destination);
+            return;
+        }
+
         Dynarec.Value mmu = EmitBinary(Dynarec.IrOp.And,
             LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(Sh4CompilationConstants.MmuMode), Dynarec.DataType.I64);
         Dynarec.Value translated = EmitBinary(Dynarec.IrOp.LessUnsigned, Constant(0UL), mmu, Dynarec.DataType.I32);
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
```diff
--- avant
+++ apres
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 13, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 14, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

Domaines fixes : build Release réussi, zéro avertissement/erreur ; 400 images avec état et image identiques à la référence. DLL 9582B5734DA69EDF5FD8C74F400E84B62668F2DEAAF102A18EB6EC23C507EFF3. Les branches de synchronisation et de changement des contrôles conservent la publication dynamique.

Domaines fixes : premier passage chauffé 77,279585 FPS, 2 319 images / 30,0079252 s. Résultat provisoire, pas de gain isolé confirmé. La suite du même problème de gestion d'état porte sur les écritures InstructionPoint/PrepaidCycles réalisées avant chaque instruction native alors que leurs consommateurs sont les sorties et les services.

## Publication des métadonnées aux frontières observables

InstructionPoint est lu par PrepareService et la correction des exceptions en delay slot ; PrepaidCycles est lu lors de la remise de clé. Le chemin natif les écrivait avant chaque instruction. Le remplacement garde leurs valeurs comme constantes de compilation et les met dans les snapshots de garde/fautes. Common les publie dans le chemin froid avant le helper qui les lit. Après un appel géré, ses valeurs restent autoritaires : aucune restauration ne doit annuler AbandonPrepayment après une exception. Les sorties de succès des services gardent leurs effets déclarés ; elles ne reçoivent pas ces bindings. La publication finale reste réalisée une fois par bloc.

Le champ InstructionPoint ne désignera plus chaque instruction pendant un parcours purement natif : les classements par point invité de l’ancien échantillonneur ne seront plus utilisés après ce changement. Les RIP, régions natives, méthodes gérées et temps globaux restent exploitables. Aucun mode de profilage parasite n’est ajouté au code normal.

- [ ] Modifier Sh4.Compilation.Builder.cs : créer les bindings de métadonnées pour les gardes et les fautes, laisser les helpers propriétaires après appel.
- [ ] Modifier Sh4.Compilation.Compiler.cs : remplacer les stores par instruction par des constantes de compilation et conserver la publication finale.
- [ ] Modifier Sh4.Compilation.Control.cs et Sh4.Compilation.Continuation.cs : raccorder les seules sorties qui nécessitent les métadonnées, sans écraser celles d’un service terminé.
- [ ] Modifier Sh4.Compilation.Floating.Status.cs : publier les métadonnées avant la reprise protégée.
- [ ] Modifier Constants/Sh4.Compilation.Constants.cs : FrontendRevision 15.
- [ ] Écrire ici les états/images après 400 images puis les FPS et les profils ; ne conserver qu’après validation des reprises et exceptions.

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
```diff
--- avant
+++ apres
@@ -12,6 +12,21 @@
     private readonly int _entry;
     private readonly Stack<int> _joins = [];
     private uint _chargedCycles;
+    private ulong _instructionPoint;
+    private uint _pendingPrepaid;
+    private bool _instructionMetadataPending;
+
+    private Dynarec.StateBinding[] InstructionMetadata(ReadOnlySpan<Dynarec.StateBinding> saved = default)
+    {
+        if (!_instructionMetadataPending) return saved.ToArray();
+        var bindings = new Dynarec.StateBinding[saved.Length + 2];
+        saved.CopyTo(bindings);
+        bindings[saved.Length] = new(Field(Sh4CompilationConstants.InstructionPointOffset, Dynarec.DataType.I64),
+            Constant(_instructionPoint));
+        bindings[saved.Length + 1] = new(Field(Sh4CompilationConstants.PrepaidCyclesOffset, Dynarec.DataType.I32),
+            U(_pendingPrepaid));
+        return bindings;
+    }
     private bool _hasCheckpoint, _controlCheckRequired, _directControlWrite;
     private ulong _checkpointPc;
 
@@ -49,7 +64,7 @@
             Dynarec.Value variant = LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64);
             Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal, mode, Constant(_key.Mode), Dynarec.DataType.I32);
             Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal, variant, Constant(_key.Variant), Dynarec.DataType.I32);
-            int exit = Destination(U(checked((uint)pc)));
+            int exit = Destination(U(checked((uint)pc)), publishMetadata: true);
             _b.Effect(Dynarec.IrOp.Guard, Binary(Dynarec.IrOp.And, sameMode, sameVariant),
                 Dynarec.Value.None, Dynarec.Value.None,
                 immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: exit);
@@ -65,7 +80,7 @@
         _b.Branch(condition, leave, next);
         _b.SelectBlock(leave);
         Charge(cycles);
-        _b.Exit(reason, Destination(pc));
+        _b.Exit(reason, Destination(pc, publishMetadata: true));
         _b.SelectBlock(next);
     }
 
@@ -79,8 +94,10 @@
             Sh4CompilationConstants.Helper.SynchronizeTime or
             Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
             _controlCheckRequired = true;
-        int before = _b.AddExit(_key, [], false);
+        int before = _b.AddExit(_key, InstructionMetadata(), false);
         Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
+        // From here the helper owns the published metadata, including exception changes.
+        _instructionMetadataPending = false;
         int after = helper is Sh4CompilationConstants.Helper.UpdateInterrupts or Sh4CompilationConstants.Helper.SynchronizeTime
             ? _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                 [new(Dynarec.LocationField.Pc, result)])
@@ -92,7 +109,7 @@
     private Dynarec.Value ReadNativeMemory(Dynarec.Value address, Dynarec.DataType type,
         Dynarec.MemoryAccess access)
     {
-        int before = _b.AddExit(_key, [], false), after = _b.AddExit(_key, [], true);
+        int before = _b.AddExit(_key, InstructionMetadata(), false), after = _b.AddExit(_key, [], true);
         Dynarec.Value result = _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
             immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
         _memorySuccessExits.Add(result.Id, ResumeExit(type == Dynarec.DataType.I64
@@ -104,7 +121,7 @@
         Dynarec.MemoryAccess access)
     {
         _controlCheckRequired = true;
-        int before = _b.AddExit(_key, [], false), after = ResumeExit(Sh4CompilationConstants.ResumeWrite, Dynarec.Value.None);
+        int before = _b.AddExit(_key, InstructionMetadata(), false), after = ResumeExit(Sh4CompilationConstants.ResumeWrite, Dynarec.Value.None);
         _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
             immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
     }
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Compiler.cs
```diff
--- avant
+++ apres
@@ -22,6 +22,9 @@
             (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
             throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         bool resumed = _key.Continuation != 0;
+        _instructionPoint = _key.Pc;
+        _pendingPrepaid = 0;
+        _instructionMetadataPending = !resumed;
         int firstOperation = 0;
         int previousOffset = -1;
         uint checkpointCycles = 0;
@@ -43,6 +46,9 @@
             _checkpointPc = unchecked(_block.VirtualAddress + (uint)(completed.DelaySlot
                 ? completed.GuestOffset - sizeof(ushort) : completed.GuestOffset));
             _operationIndex = index;
+            _instructionPoint = unchecked(_block.VirtualAddress + (uint)completed.GuestOffset) |
+                (completed.DelaySlot ? 1UL << 32 : 0UL);
+            _pendingPrepaid = _block.GuestCycles - checkpointCycles;
             if (CompleteResumedOperation(completed, kind)) return FinishRegion();
             firstOperation = index + 1;
         }
@@ -50,11 +56,10 @@
         {
             foreach (var dependency in dependencies) _b.AddDependency(dependency);
             Checkpoint(_key.Pc, 0);
-            StoreState(Sh4CompilationConstants.InstructionPointOffset, Constant(_key.Pc));
             if (!_block.ReadOnly && !rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
             ContextWord(Sh4ContextLayout.CycleCounter,
                 Sub(ContextWord(Sh4ContextLayout.CycleCounter), U(_block.GuestCycles)));
-            StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles));
+            _pendingPrepaid = _block.GuestCycles;
         }
         for (int index = firstOperation; index < _block.Opcodes.Count; index++)
         {
@@ -68,16 +73,16 @@
                     int branchOffset = op.GuestOffset - sizeof(ushort);
                     checkpointCycles = InstructionCyclesBefore(branchOffset);
                     uint branchPc = unchecked(_block.VirtualAddress + (uint)branchOffset);
-                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - checkpointCycles));
+                    _pendingPrepaid = _block.GuestCycles - checkpointCycles;
                     Checkpoint(branchPc, checkpointCycles);
                 }
                 uint before = InstructionCyclesBefore(op.GuestOffset);
                 _instructionCycles = before;
-                StoreState(Sh4CompilationConstants.InstructionPointOffset,
-                    Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
+                _instructionPoint = (ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL);
+                _instructionMetadataPending = true;
                 if (!op.DelaySlot)
                 {
-                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - before));
+                    _pendingPrepaid = _block.GuestCycles - before;
                     Checkpoint(pc, before);
                     checkpointCycles = before;
                 }
@@ -98,7 +103,10 @@
                   TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                 throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         }
+        _pendingPrepaid = 0;
+        StoreState(Sh4CompilationConstants.InstructionPointOffset, Constant(_instructionPoint));
         StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(0));
+        _instructionMetadataPending = false;
         Charge(_block.GuestCycles);
         _chargedCycles = _block.GuestCycles;
         FinishGuestBlock();
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Control.cs
```diff
--- avant
+++ apres
@@ -13,7 +13,7 @@
     private Dynarec.Value ContextWord(uint offset) => LoadState(checked((int)offset), Dynarec.DataType.I32);
     private void ContextWord(uint offset, Dynarec.Value value) => StoreState(checked((int)offset), value);
 
-    private int Destination(Dynarec.Value pc)
+    private int Destination(Dynarec.Value pc, bool publishMetadata = false)
     {
         Dynarec.Value mode = EmitBinary(Dynarec.IrOp.Or,
             Extend(And(ContextWord(Sh4ContextLayout.Fpscr), Sh4CompilationConstants.FpscrCodeMask), false),
@@ -23,7 +23,8 @@
             Extend(And(ContextWord(Sh4ContextLayout.SrStatus), Sh4CompilationConstants.StatusCodeMask), false),
             EmitBinary(Dynarec.IrOp.And, LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64),
                 Constant(~(ulong)uint.MaxValue), Dynarec.DataType.I64), Dynarec.DataType.I64);
-        return _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
+        return _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0),
+            publishMetadata ? InstructionMetadata() : [], true,
         [
             new(Dynarec.LocationField.Pc, Extend(pc, false)),
             new(Dynarec.LocationField.Mode, mode),
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Continuation.cs
```diff
--- avant
+++ apres
@@ -7,14 +7,15 @@
     private int _operationIndex = -1;
     private readonly Dictionary<int, int> _memorySuccessExits = [];
 
-    private int ResumeExit(int kind, Dynarec.Value result)
+    private int ResumeExit(int kind, Dynarec.Value result, bool publishMetadata = false)
     {
-        if (_operationIndex < 0) return _b.AddExit(_root, [], true);
+        if (_operationIndex < 0) return _b.AddExit(_root, publishMetadata ? InstructionMetadata() : [], true);
         uint token = checked((uint)(_operationIndex * Sh4CompilationConstants.ResumeKinds + kind + 1));
         Dynarec.StateBinding[] saved = result.IsNone ? [] :
         [new(Field(result.Type == Dynarec.DataType.I64 ? Sh4CompilationConstants.ResumeWideOffset
             : Sh4CompilationConstants.ResumeWordOffset, result.Type), result)];
-        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved, true);
+        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token),
+            publishMetadata ? InstructionMetadata(saved) : saved, true);
     }
 
     private Dynarec.IrRegion FinishRegion()
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Floating.Status.cs
```diff
--- avant
+++ apres
@@ -36,7 +36,7 @@
     {
         _b.Effect(Dynarec.IrOp.Guard, ordinary, Dynarec.Value.None, Dynarec.Value.None,
             immediate: (ulong)Dynarec.ExitReason.CodeMissing,
-            auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None));
+            auxiliary: ResumeExit(Sh4CompilationConstants.ResumeProtectedFloating, Dynarec.Value.None, publishMetadata: true));
     }
 
     private void EmitProtectedFloating(Sh4ShilOpcode op)
```

### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
```diff
--- avant
+++ apres
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 14, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 15, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

Publication différée : build Release réussi, zéro avertissement/erreur ; 400 images avec état et image identiques à la référence. DLL 50B9116D260E10100B5FB5258EA3946C3BAD328A130448896723EC93AA13CCA5. Cela valide ce parcours complet, pas encore tous les cas d'exception isolés. Les anciennes catégories par InstructionPoint ne seront pas réutilisées sur cette version.

Décision sur la publication différée des métadonnées : essai non conservé. Premier relevé 77,748341 FPS contre 77,279585 juste avant, soit +0,61 %, inférieur à la dispersion observée. Le contrôle des 400 images est exact, mais les exceptions isolées ne sont pas toutes couvertes et le changement réduit la précision du profilage par point invité. Aucun bénéfice de débit suffisamment établi pour conserver cette complexité. Les six fichiers reviennent strictement au contenu précédant cet essai (FrontendRevision 14) ; tout le code proposé reste documenté ci-dessus.

## FTRV : calcul groupé des quatre produits scalaires

La route CalculateInnerProduct et ses enveloppes FIPR/FTRV représente une part majeure des positions gérées (environ 18 % du relevé disposition). FTRV appelle quatre fois la boucle scalaire, répétant les contrôles des quatre composantes du même vecteur. Le remplacement calculera quatre lignes avec SIMD double précision, dans le même ordre colonne 0 + colonne 1, puis 2, puis 3. Chaque produit de deux binary32 normaux est exact en binary64 ; aucune réduction horizontale ni réassociation n'est utilisée. Les entrées non finies ou subnormales conservent le calcul scalaire existant. Les résultats restent publiés ensemble après calcul.

- [ ] Écrire Current/ReleaseBaseline avec la version immédiatement antérieure au changement FTRV, sans métadonnées différées.
- [ ] Créer Sh4.Interpreter.Fpu.Transform.cs : calculer le chemin fini normal des quatre lignes ensemble avec Vector128, sans modifier l'environnement flottant.
- [ ] Modifier Sh4.Interpreter.Fpu.cs et Sh4.Dynarec.Floating.cs : réutiliser ce calcul dans les deux modes, conserver le calcul scalaire pour les valeurs spéciales.
- [ ] Créer temporairement Native.Sh4.Transform.Tests.cs et raccorder le banc existant : comparer bits/causes à l'algorithme scalaire inchangé, puis comparer les débits locaux A/B/B/A ; transcrire et supprimer ces seuls ajouts.
- [ ] Écrire les validations machine, les mesures interpréteur et dynarec et les résultats Debug interpréteur après reconstruction si le changement est conservé.

### Code du calcul FTRV groupé

La finalisation des causes et de l’arrondi est extraite sans changement dans FinishInnerProduct, réutilisée par le scalaire et le SIMD. Le chemin spécial d’entrée du produit scalaire reste intact. Le code de Flycast confirme le regroupement matriciel ; ici les produits restent en binary64 pour conserver le calcul déjà établi du port, sans adopter une réduction binary32 différente.

#### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Interpreter.Fpu.Transform.cs
```diff
--- avant
+++ apres
@@ -0,0 +1,62 @@
+using System.Runtime.CompilerServices;
+using System.Runtime.InteropServices;
+using System.Runtime.Intrinsics;
+
+namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;
+
+internal partial class Sh4Interpreter
+{
+    internal static bool TryCalculateTransform(Sh4Context context, ReadOnlySpan<float> vector,
+        ReadOnlySpan<float> matrix, Span<uint> results, out Sh4FpuCause causes)
+    {
+        causes = Sh4FpuCause.None;
+        if (!Vector128.IsHardwareAccelerated || vector.Length < 4 ||
+            matrix.Length < 16 || results.Length < 4)
+            return false;
+
+        Vector128<float> source = Vector128.LoadUnsafe(ref MemoryMarshal.GetReference(vector));
+        ref float first = ref MemoryMarshal.GetReference(matrix);
+        Vector128<float> column0 = Vector128.LoadUnsafe(ref first);
+        Vector128<float> column1 = Vector128.LoadUnsafe(ref first, (nuint)4);
+        Vector128<float> column2 = Vector128.LoadUnsafe(ref first, (nuint)8);
+        Vector128<float> column3 = Vector128.LoadUnsafe(ref first, (nuint)12);
+        Vector128<uint> exceptional = ExceptionalTransformInput(source) |
+            ExceptionalTransformInput(column0) | ExceptionalTransformInput(column1) |
+            ExceptionalTransformInput(column2) | ExceptionalTransformInput(column3);
+        if (!Vector128.EqualsAll(exceptional, Vector128<uint>.Zero))
+            return false;
+
+        Vector128<double> source0 = Vector128.Create((double)vector[0]);
+        Vector128<double> source1 = Vector128.Create((double)vector[1]);
+        Vector128<double> source2 = Vector128.Create((double)vector[2]);
+        Vector128<double> source3 = Vector128.Create((double)vector[3]);
+
+        // Each binary32 product is exact in binary64. Preserve scalar addition order.
+        Vector128<double> low = Vector128.Add(
+            Vector128.Multiply(Vector128.WidenLower(column0), source0),
+            Vector128.Multiply(Vector128.WidenLower(column1), source1));
+        low = Vector128.Add(low, Vector128.Multiply(Vector128.WidenLower(column2), source2));
+        low = Vector128.Add(low, Vector128.Multiply(Vector128.WidenLower(column3), source3));
+        Vector128<double> high = Vector128.Add(
+            Vector128.Multiply(Vector128.WidenUpper(column0), source0),
+            Vector128.Multiply(Vector128.WidenUpper(column1), source1));
+        high = Vector128.Add(high, Vector128.Multiply(Vector128.WidenUpper(column2), source2));
+        high = Vector128.Add(high, Vector128.Multiply(Vector128.WidenUpper(column3), source3));
+
+        results[0] = FinishInnerProduct(context, low.GetElement(0), out Sh4FpuCause row0);
+        results[1] = FinishInnerProduct(context, low.GetElement(1), out Sh4FpuCause row1);
+        results[2] = FinishInnerProduct(context, high.GetElement(0), out Sh4FpuCause row2);
+        results[3] = FinishInnerProduct(context, high.GetElement(1), out Sh4FpuCause row3);
+        causes = row0 | row1 | row2 | row3;
+        return true;
+    }
+
+    [MethodImpl(MethodImplOptions.AggressiveInlining)]
+    private static Vector128<uint> ExceptionalTransformInput(Vector128<float> value)
+    {
+        Vector128<uint> magnitude = value.AsUInt32() & Vector128.Create(0x7fffffffu);
+        Vector128<uint> subnormal = Vector128.LessThan(magnitude, Vector128.Create(0x00800000u)) &
+            Vector128.GreaterThan(magnitude, Vector128<uint>.Zero);
+        return subnormal | Vector128.GreaterThanOrEqual(magnitude, Vector128.Create(0x7f800000u));
+    }
+}
```

#### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Interpreter.Fpu.cs
```diff
--- avant
+++ apres
@@ -904,6 +904,12 @@
         double sum = products[0] + products[1];
         sum += products[2];
         sum += products[3];
+        return FinishInnerProduct(context, sum, out causes);
+    }
+
+    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
+    private static uint FinishInnerProduct(Sh4Context context, double sum, out Sh4FpuCause causes)
+    {
         uint bits = BitConverter.SingleToUInt32Bits((float)sum);
         uint magnitude = bits & 0x7fffffffu;
         causes = Sh4FpuCause.Inexact;
@@ -1150,12 +1156,15 @@
             Execute_iNotImplemented(context, opcode);
         int n = GetN(opcode) & 0xC;
         Span<uint> results = stackalloc uint[4];
-        Sh4FpuCause causes = Sh4FpuCause.None;
-        for (int row = 0; row < 4; row++)
-        {
-            results[row] = CalculateInnerProduct(context, context.FloatingRegisters.Slice(n, 4),
-                context.ExtendedFloatingRegisters[row..], 4, out Sh4FpuCause rowCauses);
-            causes |= rowCauses;
+        if (!TryCalculateTransform(context, context.FloatingRegisters.Slice(n, 4),
+            context.ExtendedFloatingRegisters, results, out Sh4FpuCause causes))
+        {
+            for (int row = 0; row < 4; row++)
+            {
+                results[row] = CalculateInnerProduct(context, context.FloatingRegisters.Slice(n, 4),
+                    context.ExtendedFloatingRegisters[row..], 4, out Sh4FpuCause rowCauses);
+                causes |= rowCauses;
+            }
         }
         PublishFpuCauses(context, causes, context.Fpscr.EnableInvalidOperation || context.Fpscr.EnableOverflow
             || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact);
```

#### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Floating.cs
```diff
--- avant
+++ apres
@@ -50,12 +50,14 @@
         ReadOnlySpan<float> transform = FloatingView(matrix, 16);
         FloatingView(destination, 4);
         Span<uint> results = stackalloc uint[4];
-        Sh4FpuCause causes = Sh4FpuCause.None;
-        for (int row = 0; row < results.Length; row++)
+        if (!Sh4Interpreter.TryCalculateTransform(_context, source, transform, results, out Sh4FpuCause causes))
         {
-            results[row] = Sh4Interpreter.CalculateInnerProduct(_context, source, transform[row..],
-                4, out Sh4FpuCause rowCauses);
-            causes |= rowCauses;
+            for (int row = 0; row < results.Length; row++)
+            {
+                results[row] = Sh4Interpreter.CalculateInnerProduct(_context, source, transform[row..],
+                    4, out Sh4FpuCause rowCauses);
+                causes |= rowCauses;
+            }
         }
         _context.Fpscr.PublishCauses(causes);
         for (int row = 0; row < results.Length; row++)
```

#### src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
```diff
--- avant
+++ apres
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 14, StateRevision = 3, HelperRevision = 7;
+    internal const ulong FrontendRevision = 15, StateRevision = 3, HelperRevision = 7;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

### Vérification indépendante du regroupement FTRV

200 000 matrices/vecteurs répartis sur quatre réglages RM/DN, valeurs normales de toutes magnitudes, zéros signés et entrées spéciales rejetées sans toucher la destination. Pour chaque chemin SIMD accepté : comparer les quatre mots et les causes au calcul scalaire établi. Banc local A/B/B/A de quatre millions de transformations par passage, checksum identique obligatoire, ressources libérées par SafeHandle.

#### artifacts\Tests_Chips\Common\Dynarec\Temporary\Native.Sh4.Transform.Tests.cs
```diff
--- avant
+++ apres
@@ -0,0 +1,128 @@
+using System.Diagnostics;
+using System.IO;
+using System.Runtime.CompilerServices;
+using System.Runtime.InteropServices;
+using System.Runtime.Intrinsics;
+using System.Text.Json;
+using RetroMediaLab.Chips.CPU.Hitachi.SH4;
+
+internal static unsafe class NativeSh4TransformTests
+{
+    private sealed class State : SafeHandle
+    {
+        internal State() : base(0, true) => SetHandle((nint)NativeMemory.AllocZeroed(Sh4ContextLayout.Size));
+        public override bool IsInvalid => handle == 0;
+        protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
+    }
+
+    private static uint _sink;
+    private static bool Ordinary(float value)
+    {
+        uint bits = BitConverter.SingleToUInt32Bits(value) & 0x7fffffffu;
+        return bits == 0 || bits >= 0x00800000u && bits < 0x7f800000u;
+    }
+
+    [MethodImpl(MethodImplOptions.NoInlining)]
+    private static Sh4FpuCause Scalar(Sh4Context context, ReadOnlySpan<float> source,
+        ReadOnlySpan<float> matrix, Span<uint> results)
+    {
+        Sh4FpuCause causes = Sh4FpuCause.None;
+        for (int row = 0; row < 4; row++)
+        {
+            results[row] = Sh4Interpreter.CalculateInnerProduct(context, source, matrix[row..], 4, out var cause);
+            causes |= cause;
+        }
+        return causes;
+    }
+
+    [MethodImpl(MethodImplOptions.NoInlining)]
+    private static double Measure(Sh4Context context, float[] source, float[] matrix, bool simd)
+    {
+        Span<uint> results = stackalloc uint[4];
+        uint checksum = 0;
+        var clock = Stopwatch.StartNew();
+        for (int i = 0; i < 4_000_000; i++)
+        {
+            Sh4FpuCause causes;
+            if (simd)
+            {
+                if (!Sh4Interpreter.TryCalculateTransform(context, source, matrix, results, out causes))
+                    throw new Exception("Normal benchmark rejected");
+            }
+            else causes = Scalar(context, source, matrix, results);
+            checksum = unchecked(checksum + results[0] + results[1] + results[2] + results[3] + (uint)causes);
+        }
+        clock.Stop();
+        Volatile.Write(ref _sink, checksum);
+        return clock.Elapsed.TotalSeconds;
+    }
+
+    internal static void Run(string output)
+    {
+        using var state = new State();
+        var context = new Sh4Context((nuint)state.DangerousGetHandle(), null!);
+        float[] source = new float[4], matrix = new float[16];
+        Span<uint> expected = stackalloc uint[4], actual = stackalloc uint[4];
+        uint[] special = [0, 0x80000000, 1, 0x807fffff, 0x00800000, 0x80800000,
+            0x7f7fffff, 0xff7fffff, 0x7f800000, 0xff800000, 0x7fc00000, 0x7f800001,
+            0x3f800000, 0xbf800000, 0x3f7fffff, 0x3f800001];
+        var random = new Random(0x441001);
+        int cases = 0, accepted = 0, rejected = 0;
+        foreach (uint controls in new uint[] { 0, 1, 1u << 18, (1u << 18) | 1 })
+        {
+            context.Fpscr.Full = controls;
+            for (int sample = 0; sample < 50_000; sample++)
+            {
+                for (int i = 0; i < 20; i++)
+                {
+                    uint bits = (uint)random.NextInt64(0, 1L << 32);
+                    // Ordinary normals span the whole binary32 exponent range.
+                    bits = (bits & 0x807fffffu) | ((uint)random.Next(1, 255) << 23);
+                    if (sample < special.Length || sample % 7 == 0 && i == sample % 20)
+                        bits = special[(sample + i) % special.Length];
+                    float value = BitConverter.UInt32BitsToSingle(bits);
+                    if (i < 4) source[i] = value; else matrix[i - 4] = value;
+                }
+                bool shouldAccept = Vector128.IsHardwareAccelerated &&
+                    source.All(Ordinary) && matrix.All(Ordinary);
+                actual.Fill(0xdeadbeef);
+                bool fast = Sh4Interpreter.TryCalculateTransform(context, source, matrix, actual, out var actualCauses);
+                if (fast != shouldAccept) throw new Exception("Classification mismatch");
+                if (!fast)
+                {
+                    rejected++;
+                    if (actualCauses != Sh4FpuCause.None || actual.ToArray().Any(v => v != 0xdeadbeef))
+                        throw new Exception("Rejected transform modified output");
+                    continue;
+                }
+                var expectedCauses = Scalar(context, source, matrix, expected);
+                if (!actual.SequenceEqual(expected) || actualCauses != expectedCauses)
+                    throw new Exception($"Transform mismatch controls={controls:X} sample={sample} causes={actualCauses}/{expectedCauses}");
+                accepted++; cases++;
+            }
+        }
+        context.Fpscr.Full = 0;
+        for (int i = 0; i < 4; i++) source[i] = (i - 1.25f) * 0.125f;
+        for (int i = 0; i < 16; i++) matrix[i] = (i - 6.125f) * 0.03125f;
+        for (int i = 0; i < 50_000; i++)
+        {
+            Scalar(context, source, matrix, expected);
+            if (!Sh4Interpreter.TryCalculateTransform(context, source, matrix, actual, out _))
+                throw new Exception("Warmup rejected");
+        }
+        var times = new List<object>();
+        uint? checksum = null;
+        foreach (bool simd in new[] { false, true, true, false })
+        {
+            double seconds = Measure(context, source, matrix, simd);
+            if (checksum.HasValue && checksum.Value != _sink) throw new Exception("Benchmark checksum mismatch");
+            checksum = _sink;
+            times.Add(new { Simd = simd, Transforms = 4_000_000, Seconds = seconds, Checksum = _sink });
+            Console.WriteLine($"{(simd ? "SIMD" : "Scalar")} {seconds:F6} s");
+        }
+        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
+        File.WriteAllText(output, JsonSerializer.Serialize(new { Cases = 200_000, Accepted = accepted,
+            Rejected = rejected, MatchingRows = cases * 4, Times = times }, new JsonSerializerOptions { WriteIndented = true }));
+        Console.WriteLine($"PASS {cases * 4} rows, {rejected} rejected special transforms");
+    }
+}
```

#### artifacts\Tests_Chips\Common\Dynarec\Temporary\Native.Memory.Constant.Tests.cs
```diff
--- avant
+++ apres
@@ -111,6 +111,12 @@
     }
     public static void Main(string[] args)
     {
+        if(args.Length>1 && args[1]=="transform")
+        {
+            try { NativeSh4TransformTests.Run(args[0]); }
+            catch(Exception error) { Console.Error.WriteLine(error); Environment.ExitCode=1; }
+            return;
+        }
         if(args.Length>1 && args[1]=="loop"){NativeFloatingStatusTests.Benchmark(args[0]);return;}
         var cases=new List<object>();
         foreach(bool dynamic in new[]{false,true})
```

#### artifacts\Tests_Chips\Common\Dynarec\Temporary\Native.Memory.Constant.Tests.csproj
```diff
--- avant
+++ apres
@@ -14,6 +14,7 @@
     <Compile Include="Native.Memory.Constant.Tests.cs" />
     <Compile Include="Native.Floating.Status.Tests.cs" />
     <Compile Include="Native.Sh4.Floating.Publish.Tests.cs" />
+    <Compile Include="Native.Sh4.Transform.Tests.cs" />
     <Reference Include="RetroMediaLab.Chips"><HintPath>$(ChipLibrary)</HintPath></Reference>
   </ItemGroup>
 </Project>
```

FTRV local : 200 000 transformations examinées ; 189 220 acceptées, 10 780 entrées spéciales rejetées sans modification de destination. Les 756 880 résultats de lignes et les causes correspondent exactement au scalaire pour quatre réglages RM/DN. A/B/B/A : 0.3208757 s, 0.0515867 s, 0.0531640 s, 0.3385547 s pour quatre millions de transformations chacun, checksum identique. Moyenne scalaire 0.3297152 s, SIMD 0.0523754 s, rapport 6.295. Les passages SIMD durent environ 52 ms ; ce banc établit un gain local important, pas un multiplicateur de FPS machine.

Complément utile du contrôle FTRV : appliquer réellement les réglages hôtes RM/DN avec le mécanisme SH-4 existant, puis restaurer le contrôle hôte initial dans finally. Le premier relevé validait les champs FPSCR sous le contrôle hôte par défaut ; le contrôle suivant vérifie aussi le mode utilisé par l’interpréteur. Aucun code de production de l’environnement flottant n’est modifié.
```diff
--- 
+++ 
@@ -15,6 +15,8 @@
         protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
     }
 
+    [DllImport("ucrtbase.dll", EntryPoint = "_controlfp", CallingConvention = CallingConvention.Cdecl)]
+    private static extern uint ControlFloatingPoint(uint value, uint mask);
     private static uint _sink;
     private static bool Ordinary(float value)
     {
@@ -59,6 +61,13 @@
 
     internal static void Run(string output)
     {
+        uint previousControl = ControlFloatingPoint(0, 0);
+        try { RunCases(output); }
+        finally { ControlFloatingPoint(previousControl, 0x03000300); }
+    }
+
+    private static void RunCases(string output)
+    {
         using var state = new State();
         var context = new Sh4Context((nuint)state.DangerousGetHandle(), null!);
         float[] source = new float[4], matrix = new float[16];
@@ -71,6 +80,7 @@
         foreach (uint controls in new uint[] { 0, 1, 1u << 18, (1u << 18) | 1 })
         {
             context.Fpscr.Full = controls;
+            context.RestoreHostRoundingMode();
             for (int sample = 0; sample < 50_000; sample++)
             {
                 for (int i = 0; i < 20; i++)
@@ -102,6 +112,7 @@
             }
         }
         context.Fpscr.Full = 0;
+        context.RestoreHostRoundingMode();
         for (int i = 0; i < 4; i++) source[i] = (i - 1.25f) * 0.125f;
         for (int i = 0; i < 16; i++) matrix[i] = (i - 6.125f) * 0.03125f;
         for (int i = 0; i < 50_000; i++)
```

FTRV : les 400 images en dynarec conservent les empreintes exactes état/image. Le contrôle complémentaire avec les quatre modes hôtes RM/DN réellement appliqués passe aussi : 756 880 lignes identiques, 10 780 entrées spéciales rejetées sans écrire la destination ; contrôle hôte initial restauré dans finally. Second banc local A/B/B/A : 0,570143 / 0,054726 / 0,072028 / 0,495828 s. Le rapport reste important malgré la dispersion ; aucune extrapolation directe aux FPS.

FTRV interpréteur : état complet et image après 400 images strictement identiques avant/après. Le débit à froid de ces vérifications n'est pas utilisé comme comparaison de performances.

FTRV machine : premier passage Release dynarec chauffé 87,350255 FPS, 2 621 images / 30,0056366 s, contre 77,279585 avant le changement matriciel. Écart apparent +13,03 %, à confirmer avec la référence alternée. Le gain local important se retrouve donc dans ce passage machine ; la cible 150 FPS reste non atteinte. SHA DLL 5264D323E6E7A285654D4D300FF521EA8E4014EC4AC8FF29E68E56589A117034.

Le tableau FPS contient aussi les huit passages de contrôle A/B/B/A des optimisations 10 et 11, en plus de leurs synthèses dans ce document. Le relevé A2 perturbé n’est pas utilisé. La ligne Optimisation 14 reçoit les premiers résultats FTRV, complétée au fur et à mesure des modes réellement mesurés.

FTRV référence interpréteur Release : 82,499016 FPS, 2 475 images / 30,0003577 s, DLL 9582B5734DA69EDF5FD8C74F400E84B62668F2DEAAF102A18EB6EC23C507EFF3. Le passage après changement utilise exactement la même charge et le même protocole.

FTRV Release interpréteur : 82,499016 → 86,514191 FPS (+4,87 %), mêmes empreintes état/image sur 400 images. Les résultats restent à consolider selon la dispersion, mais aucun changement de déroulement invité n’est observé. Le contrôle Debug interpréteur demandé est lancé sur le binaire antérieur CA99E2BDF0D72C76164288AEFB0B13C228E5A6C5963FF5C8850F6E717FCC8042 avant sa reconstruction.

FTRV Debug interpréteur avant reconstruction : 9,857609 FPS, 296 images / 30,0275654 s. La reconstruction Debug application et modules suit le script existant ; aucune modification d'émulation supplémentaire pendant cette vérification.

Reconstruction Debug terminée avec succès : application et 24 modules vérifiés, build/Debug/Retro Media Lab/retromedialab.exe. Le banc Debug est ensuite reconstruit dans Current/Debug pour le contrôle FPS interpréteur.

FTRV Debug interpréteur après reconstruction : 10,210744 FPS contre 9,857609 avant (+3,58 %). Application et 24 modules compilés, banc Debug sans avertissement/erreur. Le contrôle ne montre pas de régression dans cette configuration.

### Réutiliser la session administrateur disponible pour AMD

- [ ] Réutiliser les collecteurs existants sans fermer les PowerShell administrateurs.
  - [ ] Modifier Temporary/Dreamcast.Trace.Analyse.cs : lancer AMD depuis le worker Kernel disponible lorsqu’un fichier d’arguments AMD est fourni ; attendre le message réel de démarrage, libérer son seul processus dans finally.
  - [ ] Modifier Temporary/Dreamcast.Profile.Run.ps1 : envoyer cette collecte au worker disponible, avec PerfMon, EventPipe complet et positions natives ; garder les sessions existantes ouvertes.
  - [ ] Écrire dans ce document les résultats et limites du profil FTRV, puis terminer le retrait des seuls tests mathématiques ponctuels.

La session Native reste retenue par le démarrage antérieur du worker Kernel et son flux hérité. Aucun PowerShell n’est fermé. Le worker Kernel disponible peut lancer AMD dans le collecteur existant ; le message Profiling started devient la condition de départ de la fenêtre mesurée. Les seuls enfants créés par ce collecteur sont fermés et attendus dans finally.

#### artifacts\Tests_Machines\Sega\Dreamcast\Temporary\Dreamcast.Trace.Analyse.cs
```diff
--- avant
+++ apres
@@ -66,8 +66,68 @@
             }
         }
     }
+    private static void CollectAmd(string root, string options)
+    {
+        string[] arguments=JsonSerializer.Deserialize<string[]>(File.ReadAllText(options));
+        if(arguments==null || arguments.Length==0 || arguments[0]!="collect")
+            throw new InvalidOperationException("Only AMD collection is allowed.");
+        System.Diagnostics.Process process=null;
+        var output=new System.Text.StringBuilder();
+        var started=new System.Threading.ManualResetEventSlim(false);
+        System.Threading.Tasks.Task<string> error=null;
+        try
+        {
+            var start=new System.Diagnostics.ProcessStartInfo(
+                @"C:\Program Files\AMD\AMDuProf\bin\AMDuProfCLI.exe") {
+                UseShellExecute=false,CreateNoWindow=true,
+                RedirectStandardOutput=true,RedirectStandardError=true};
+            foreach(string argument in arguments)start.ArgumentList.Add(argument);
+            process=new System.Diagnostics.Process {StartInfo=start};
+            process.OutputDataReceived+=(_,line)=>{
+                if(line.Data==null)return;
+                lock(output)output.AppendLine(line.Data);
+                if(line.Data.Contains("Profiling started",StringComparison.OrdinalIgnoreCase))started.Set();
+            };
+            process.Start();
+            error=process.StandardError.ReadToEndAsync();
+            process.BeginOutputReadLine();
+            var clock=System.Diagnostics.Stopwatch.StartNew();
+            while(!started.Wait(100))
+            {
+                if(process.HasExited)throw new InvalidOperationException("AMD exited before profiling readiness.");
+                if(File.Exists(Path.Combine(root,"Abort.txt")))throw new OperationCanceledException();
+                if(clock.Elapsed.TotalSeconds>30)throw new TimeoutException("AMD readiness timeout.");
+            }
+            File.WriteAllText(Path.Combine(root,"Kernel.Ready.json"),JsonSerializer.Serialize(new {
+                Source="AMD uProf",ProcessId=process.Id}));
+            while(!process.WaitForExit(100))
+            {
+                if(File.Exists(Path.Combine(root,"Abort.txt")))throw new OperationCanceledException();
+                if(clock.Elapsed.TotalSeconds>120)throw new TimeoutException("AMD collection timeout.");
+            }
+            process.WaitForExit();
+            if(process.ExitCode!=0)throw new InvalidOperationException("AMD exited "+process.ExitCode);
+        }
+        finally
+        {
+            if(process!=null)
+            {
+                try
+                {
+                    if(!process.HasExited){process.Kill(true);process.WaitForExit();}
+                    lock(output)File.WriteAllText(Path.Combine(root,"AMD.stdout.log"),output.ToString());
+                    if(error!=null)File.WriteAllText(Path.Combine(root,"AMD.stderr.log"),error.GetAwaiter().GetResult());
+                }
+                finally{process.Dispose();}
+            }
+            started.Dispose();
+        }
+    }
+
     private static void CollectKernel(string root)
     {
+        string amdOptions=Path.Combine(root,"Amd.Collect.Arguments.json");
+        if(File.Exists(amdOptions)){CollectAmd(root,amdOptions);return;}
         bool recording=false;
         void Wpr(params string[] arguments)
         {
```

#### artifacts\Tests_Machines\Sega\Dreamcast\Temporary\Dreamcast.Profile.Run.ps1
```diff
--- avant
+++ apres
@@ -6,13 +6,16 @@
     [switch]$NativePositions,
     [switch]$RuntimeMetadataOnly,
     [switch]$KernelCpu,
-    [switch]$NativeDetail)
+    [switch]$NativeDetail,
+    [switch]$AmdOnKernel)
 $ErrorActionPreference = 'Stop'
+if($AmdOnKernel -and ($KernelCpu -or $AmdLaunch)){throw 'AmdOnKernel supports AMD attach only.'}
+$skipAmd=$NativeDetail -and -not $AmdOnKernel
 Set-Location -LiteralPath 'F:\GW GUI'
 $root = 'F:\GW GUI\artifacts\Tests_Machines\Sega\Dreamcast\Profiling\Surcouts\'+$Mode+'\'+$CaptureName
 $jobBase = 'F:\GW GUI\artifacts\Tests_Machines\Sega\Dreamcast\Temporary'
 $requestId=$CaptureName+'.'+[guid]::NewGuid().ToString('N')
-$collectorRole=if($KernelCpu){'Kernel'}else{'Native'}
+$collectorRole=if($KernelCpu -or $AmdOnKernel){'Kernel'}else{'Native'}
 $bench = $null; $trace = $null; $counterProcess=$null; $nativeSampler=$null
 $benchOutput = $null; $benchError = $null; $traceOutput = $null; $traceError = $null
 function Start-OwnedProcess([string]$File, [string[]]$Arguments, [hashtable]$EnvironmentValues) {
@@ -37,7 +40,7 @@
         $path = Join-Path $root $marker
         if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
     }
-    foreach ($generated in @('PerfMon.ndjson','PerfMon.json','Cpu.nettrace','Cpu.etlx','Cpu.Kernel.etl','Cpu.Kernel.etlx','Bench.Result.json')) {
+    foreach ($generated in @('PerfMon.ndjson','PerfMon.json','Cpu.nettrace','Cpu.etlx','Cpu.Kernel.etl','Cpu.Kernel.etlx','Bench.Result.json','Amd.Collect.Arguments.json')) {
         $path = Join-Path $root $generated
         if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
     }
@@ -106,8 +109,14 @@
         $traceOutput=$trace.StandardOutput.ReadToEndAsync(); $traceError=$trace.StandardError.ReadToEndAsync()
         if($KernelCpu){
             Send-Request 'Kernel' @{Id=$requestId;Output=$root}
-        }elseif(-not $NativeDetail){
-            Send-Request 'Native' @{ Id=$requestId; Output=$root; Arguments=@('collect','--config','tbp','--call-graph','1:128:user:fpo','-p',[string]$bench.Id,'-d','45','-o',(Join-Path $root 'AMD')) }
+        }elseif(-not $skipAmd){
+            $amdArguments=@('collect','--config','tbp','--call-graph','1:128:user:fpo','-p',[string]$bench.Id,'-d','45','-o',(Join-Path $root 'AMD'))
+            if($AmdOnKernel){
+                $amdArguments | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'Amd.Collect.Arguments.json') -Encoding utf8
+                Send-Request 'Kernel' @{Id=$requestId;Output=$root}
+            }else{
+                Send-Request 'Native' @{ Id=$requestId; Output=$root; Arguments=$amdArguments }
+            }
         }
         $wait.Restart()
         while (-not (Test-Path -LiteralPath (Join-Path $root 'PerfMon.ndjson')) -or
@@ -116,7 +125,7 @@
             if ($wait.Elapsed.TotalSeconds -gt 30) { throw 'Collector readiness timeout.' }
             Start-Sleep -Milliseconds 150
         }
-        if($KernelCpu){
+        if($KernelCpu -or $AmdOnKernel){
             $wait.Restart()
             while(-not (Test-Path -LiteralPath (Join-Path $root 'Kernel.Ready.json'))){
                 $kernelStatus=Get-Content -Raw (Join-Path $jobBase 'Admin.Kernel/Status.json') | ConvertFrom-Json
@@ -129,7 +138,7 @@
         $traceArguments=@()
     }
     $startUtc=[DateTime]::UtcNow.ToString('O')
-    @{ ProcessId=$bench.Id; StartUtc=$startUtc; Build=('Current/'+$Configuration); Commit='af521cc5b'; TraceArguments=$traceArguments; KernelCpu=[bool]$KernelCpu; NativeDetail=[bool]$NativeDetail } |
+    @{ ProcessId=$bench.Id; StartUtc=$startUtc; Build=('Current/'+$Configuration); Commit='af521cc5b'; TraceArguments=$traceArguments; KernelCpu=[bool]$KernelCpu; NativeDetail=[bool]$NativeDetail; AmdOnKernel=[bool]$AmdOnKernel } |
         ConvertTo-Json -Depth 8 | Set-Content (Join-Path $root 'Capture.json') -Encoding utf8
     [IO.File]::WriteAllText((Join-Path $root 'Go.txt'),$startUtc)
     Write-Output "Collecte démarrée : PID $($bench.Id), $startUtc"
@@ -152,7 +161,7 @@
     }
     if($AmdLaunch){[IO.File]::WriteAllText((Join-Path $root 'Stopped.txt'),[DateTime]::UtcNow.ToString('O'))}
     $wait.Restart()
-    if($NativeDetail){$status=@{State='NotRequested';Reason='Native positions and guest instruction points only'}}else{do {
+    if($skipAmd){$status=@{State='NotRequested';Reason='Native positions and guest instruction points only'}}else{do {
         $status = Get-Content -Raw (Join-Path $jobBase ('Admin.'+$collectorRole+'/Status.json')) | ConvertFrom-Json
         if ($status.Request -eq $requestId -and $status.State -in @('Done','Failed')) { break }
         if ($wait.Elapsed.TotalSeconds -gt 60) { throw 'AMD completion timeout.' }
```

Le finally du collecteur AMD distingue également un objet Process créé d’un processus effectivement lancé : un échec de Start doit tout de même libérer l’objet sans appeler HasExited sur un processus inexistant.

La première relance AMD est exclue : Profiling started reste tamponné dans le flux redirigé. Le flux CPU .prd et session.uprof montrent une collecte démarrée, mais aucun Go du banc n’a été envoyé. La condition de démarrage utilise désormais collection.schedule.start non nul et un flux CPU .prd non vide. Les seuls journaux partiels AMD de cette tentative, dans ComparaisonComplete.Release.Transform/AMD, sont supprimés pour relancer dans le même dossier ; les autres profils restent intacts.
```diff
--- 
+++ 
@@ -93,11 +93,29 @@
             error=process.StandardError.ReadToEndAsync();
             process.BeginOutputReadLine();
             var clock=System.Diagnostics.Stopwatch.StartNew();
-            while(!started.Wait(100))
-            {
+            while(!started.IsSet)
+            {
+                bool recording=false;
+                string session=Path.Combine(root,"AMD","session.uprof");
+                try
+                {
+                    if(File.Exists(session))
+                    {
+                        using var data=JsonDocument.Parse(File.ReadAllText(session));
+                        recording=data.RootElement.GetProperty("collection").GetProperty("schedule")
+                            .GetProperty("start").GetInt64()>0;
+                        string cpu=Path.Combine(root,"AMD","cpu");
+                        recording=recording && Directory.Exists(cpu) &&
+                            Directory.EnumerateFiles(cpu,"*.prd").Any(path=>new FileInfo(path).Length>0);
+                    }
+                }
+                catch(IOException) { }
+                catch(JsonException) { }
+                if(recording)break;
                 if(process.HasExited)throw new InvalidOperationException("AMD exited before profiling readiness.");
                 if(File.Exists(Path.Combine(root,"Abort.txt")))throw new OperationCanceledException();
                 if(clock.Elapsed.TotalSeconds>30)throw new TimeoutException("AMD readiness timeout.");
+                System.Threading.Thread.Sleep(100);
             }
             File.WriteAllText(Path.Combine(root,"Kernel.Ready.json"),JsonSerializer.Serialize(new {
                 Source="AMD uProf",ProcessId=process.Id}));
```


### Collecte complète après calcul matriciel SIMD

- [ ] Attribuer le volume alloué et les coûts restants avant une nouvelle correction.
  - [x] Ajouter les résultats AMD/PerfMon/EventPipe dans `Dreamcast.Optimisation1.Profilage.md` et l’interpolation dans `ComparaisonComplete.Release.Transform/PerfMon.Interpolated.json`.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Trace.Analyse.cs` pour produire `Trace.Allocations.json` avec type, thread, octets signalés et pile des AllocationTick de la fenêtre existante ; aucune nouvelle exécution machine.
  - [x] Compléter ce document avec les routes responsables et distinguer allocations de production et instrumentation.

Collecte Release optimisée avec PDB, sans symbole DEBUG, PID 44956, thread principal 532, fenêtre UTC 07:49:23.5627199–07:49:53.5876364. Les trois outils ont effectivement produit leurs données dans `ComparaisonComplete.Release.Transform`. SHA Chips : `5264D323E6E7A285654D4D300FF521EA8E4014EC4AC8FF29E68E56589A117034`.

| Indicateur | Résultat |
| --- | ---: |
| FPS sous instrumentation complète | 73,299803 |
| CPU processus interpolé sur 30,024917 s | 30,105910 s |
| CPU thread principal interpolé | 23,706446 s |
| Événements EventPipe / perdus | 476 576 / 0 |
| GC démarrés | 56 |
| Octets signalés par AllocationTick | 2 902 835 744 |
| SuspendForGC / SuspendForGCPrep | 14,0034 / 7,5935 ms |
| SuspendOther (inclut le profileur) | 932,4870 ms |
| Somme des durées Contention/Stop | 0,3155 ms |
| Positions RIP externes / erreurs de contexte | 18 310 / 0 |
| Suspension/reprise du collecteur RIP | 673,0669 ms |
| Bindings au début / fin | 2 385 / 2 385 |

AllocationTick est un relevé échantillonné d’allocations, pas un décompte exhaustif des objets. Les pauses GC courtes n’excluent pas un coût de création et de copie. SuspendOther ne doit pas être imputé aux GC. Les valeurs CPU sont interpolées entre relevés encadrant les deux bornes, sans extrapolation.

Le rapport AMD existe (`AMD.Report/Full.csv`), mais ne couvre que 2,002 s d’échantillons du thread principal sur toute sa collecte de 46,144 s, contre déjà 23,706 s CPU dans la seule fenêtre de 30 s. Ses pourcentages de modules ne représentent donc pas la totalité du coût ; les arènes natives/JIT restent sous-couvertes. Les positions RIP externes montrent SH-4 natif 47,51 %, SH-4 géré 13,55 %, Common 2,93 %, ARM natif 2,28 %. Les positions ntdll (23,97 %) ne sont pas assimilées à du temps CPU : l’échantillonnage externe peut observer un thread hors CPU.

Parmi les positions gérées : wrapper FloatInnerProduct 589, TryCalculateTransform 383, publication vidéo 327, wrapper FloatTransform 311, PrefetchService 309, NativeRuntime.Invoke 240. Ce sont des positions échantillonnées, pas des nombres d’appels. Le taux de collecte RIP a changé avec le pilote AMD ; ces nombres ne se comparent pas directement aux collectes NativeDetail seules.

Les 87,350255 FPS sans instrumentation restent le résultat machine retenu ; les 73,299803 FPS instrumentés servent à l’attribution des coûts. Ils ne constituent pas une régression mesurée du code.


#### Les allocations expliquent-elles le déficit restant du dynarec ?

La trace attribue 2 703 411 720 octets signalés (2 200 ticks) à `ManagedCore.PublishDreamcastVideo` → `DreamcastVideoOutput.Capture` → allocation de l’image, et 196 778 768 octets (1 364 ticks) à `GdRom.ReadCddaSector` → session optique → `MediaDriveRandomAccessData.ReadExactlyAsync` → `FileRandomAccessData.ReadUnleasedAsync` → tampon FileStream. Le premier chemin est la capture CPU utilisée par le protocole ; les présentateurs GPU/borrowed existants l’évitent lorsqu’un consommateur les fournit. Le second ouvre un flux sans lease ; un mécanisme de lease et de tampon de 64 Kio existe déjà dans `File.Random.Access.Data.cs`. Les allocations du banc `NativeFrame/Observations` sont minoritaires.

Réponse : ce volume n’établit pas le défaut majeur du dynarec. Les captures vidéo font partie du protocole identique, la route média est aussi commune à l’interpréteur, et les pauses GC totalisent seulement 21,597 ms. Les modifier maintenant ne démontrerait pas la cause du déficit natif. Aucun code vidéo/média n’est modifié dans ce lot. Les piles complètes et octets par type/thread sont conservés dans `Trace.Allocations.json`.

- [ ] Terminer le lot SIMD validé.
  - [x] Restaurer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Memory.Constant.Tests.cs` et son `.csproj` sans le point d’entrée temporaire Transform, supprimer `Native.Sh4.Transform.Tests.cs` et ses deux JSON de test autonomes après transcription ; conserver les résultats machine et profils.


### Réinterprétation de bits et vues d’état superposées

Le backend `ae54dc7f9c`, `Sh4.X64.Recompiler.cs/EmitScalarArithmetic`, utilisait `MoveGeneralToFloat`/`EmitSseRegister(0x66,0x6e)` puis le transfert inverse `0x7e`. Il avait aussi des contrôles d’opérandes et de statut : leur présence actuelle ne suffit pas à démontrer une régression. Le frontend actuel écrit ResumeWord/ResumeWide sous un type, puis les recharge sous un autre. `ForwardLocals` ne conserve les valeurs que par identifiant de champ typé ; une vue F32 et sa vue I32 au même offset ne sont pas reconnues comme les mêmes bits. Il en résulte une dépendance mémoire entre calcul et classification, même si les bits sont déjà dans un registre.

- [ ] Réutiliser les valeurs de mêmes bits sans modifier le modèle flottant.
  - [x] Modifier `Common/Dynarec/Enums/Dynarec.Enums.cs` et `Compilation/Dynarec.Compiler.cs` : opération Bitcast limitée aux paires I32/F32 et I64/F64, aucune conversion numérique.
  - [x] Modifier `Compilation/Dynarec.Optimizations.cs` : forwarding uniquement pour les champs exactement superposés de même largeur ; conserver les invalidations par chevauchement, services et sorties existantes ; éliminer les réinterprétations inverses.
  - [x] Modifier les trois `Services/Compilation/Dynarec.*.cs` x64/x86/ARM64 : réutiliser VectorBits, WideValues et FloatingBits existants, sans nouvelle gestion de MXCSR/FPCR.
  - [x] Ajouter temporairement `artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Bitcast.Tests.cs` et son raccordement au banc : vérifier les motifs binaires, les alias et les barrières de service/écriture ; produire le JSON de résultats.
  - [x] Ajouter dans ce document les résultats locaux, puis vérifier l’état/image des 400 images et les FPS au protocole existant ; inscrire la nouvelle ligne dans `Tests.Machines.FPS.Reference.md`.
  - [x] Supprimer `Native.Bitcast.Tests.cs`, son raccordement et ses résultats temporaires après transcription, restaurer le banc préexistant.

Le bénéfice global reste à mesurer. Aucun contrôle FPSCR, arrondi ou exception n’est supprimé. Cette opération est indépendante de tout CPU invité : elle représente le transfert sans modification d’un motif binaire entre deux classes de registres hôtes.

#### Remplacements complets Bitcast — avant application
```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Enums\Dynarec.Enums.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Enums\Dynarec.Enums.cs
@@ -51,7 +51,9 @@
         Service, BudgetGuard, ChargeCycles, Guard,
         // A * B + C with one rounding in the active floating environment.
         FloatMultiplyAdd,
-        ReadFloatingStatus, ClearFloatingStatus
+        ReadFloatingStatus, ClearFloatingStatus,
+        // Preserve the bit pattern; no arithmetic or floating status changes.
+        Bitcast
     }
 
     [Flags]
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
@@ -5,6 +5,10 @@
 
 internal static partial class Dynarec
 {
+    private static bool BitcastTypes(DataType first, DataType second)
+        => (first, second) is (DataType.I32, DataType.F32) or (DataType.F32, DataType.I32)
+            or (DataType.I64, DataType.F64) or (DataType.F64, DataType.I64);
+
     internal sealed class CompiledRegionImage
     {
         internal IrRegion Region { get; }
@@ -222,6 +226,10 @@
                             break;
                         case IrOp.Copy:
                             Require(!r.IsNone && !a.IsNone && r.Type == a.Type && b.IsNone && c.IsNone);
+                            break;
+                        case IrOp.Bitcast:
+                            Require(!r.IsNone && !a.IsNone && b.IsNone && c.IsNone &&
+                                BitcastTypes(r.Type, a.Type));
                             break;
                         case IrOp.Not:
                         case IrOp.Negate:
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
@@ -16,6 +16,8 @@
 
         private static IrRegion ForwardLocals(IrRegion source, ServiceSet? services)
         {
+            var bitcasts = new Value[source.Types.Length];
+            Array.Fill(bitcasts, Value.None);
             var aliases = new Value[source.Types.Length];
             for (int i = 0; i < aliases.Length; i++) aliases[i] = new(i, source.Types[i]);
             var fieldOverlaps = new int[source.Fields.Length][];
@@ -42,7 +44,20 @@
                         if (!state[field].IsNone) Alias(state[field]);
                         else
                         {
-                            Observe(field);
+                            Value bits = Value.None;
+                            foreach (int candidate in OverlappingFields(field))
+                            {
+                                if (state[candidate].IsNone ||
+                                    source.Fields[candidate].Offset != source.Fields[field].Offset ||
+                                    !BitcastTypes(source.Fields[candidate].Type, instruction.Result.Type))
+                                    continue;
+                                bits = Resolve(state[candidate]);
+                                break;
+                            }
+                            if (bits.IsNone) Observe(field);
+                            else
+                                instruction = new IrInstruction(IrOp.Bitcast, instruction.Result,
+                                    bits, Value.None, Value.None);
                             state[field] = instruction.Result;
                         }
                     }
@@ -95,6 +110,14 @@
                         if (expressions.TryGetValue(key, out Value previous)) Alias(Resolve(previous));
                         else expressions.Add(key, instruction.Result);
                     }
+                    if (instruction.Op == IrOp.Bitcast)
+                    {
+                        Value first = Resolve(instruction.A);
+                        Value original = bitcasts[first.Id];
+                        if (!original.IsNone && Resolve(original).Type == instruction.Result.Type)
+                            Alias(Resolve(original));
+                        else bitcasts[instruction.Result.Id] = first;
+                    }
                     instructions[i] = instruction;
 
                     void Alias(Value previous)
@@ -190,7 +213,7 @@
             => operation is IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                 or IrOp.Not or IrOp.Negate or IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic
                 or IrOp.RotateRight or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select
-                or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate
+                or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast
                 or IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;
 
         internal static IrRegion Optimize(IrRegion source, ServiceSet? services, out ControlFlow flow)
@@ -493,7 +516,7 @@
             IrOp.And or IrOp.Or or IrOp.Xor or IrOp.Not or IrOp.Negate or
             IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight or
             IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select or
-            IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.LoadState or
+            IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.LoadState or
             IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;
 
         private static int IntegerBits(DataType type) => type switch
--- src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
@@ -967,6 +967,24 @@
 
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (instruction.Op == IrOp.Bitcast)
+            {
+                if (Vector(instruction.Result.Type))
+                {
+                    int general = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
+                    _assembler.VectorBits(true, IntelEncoding.VectorScratch, general,
+                        instruction.Result.Type == DataType.F64);
+                    Write(instruction.Result, IntelEncoding.VectorScratch);
+                }
+                else
+                {
+                    int vector = Read(instruction.A, IntelEncoding.VectorScratch);
+                    _assembler.VectorBits(false, vector, IntelRegisters.Accumulator,
+                        instruction.A.Type == DataType.F64);
+                    _values.WriteInteger(instruction.Result, IntelRegisters.Accumulator);
+                }
+                return true;
+            }
             if (instruction.Op == IrOp.StoreState && Vector(instruction.A.Type))
             {
                 int source = Read(instruction.A, IntelEncoding.VectorScratch);
--- src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
@@ -668,6 +668,30 @@
 
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (instruction.Op == IrOp.Bitcast)
+            {
+                if (instruction.Result.Type == DataType.F64)
+                {
+                    _values.WideValues.Read(instruction.A, IntelEncoding.VectorScratch);
+                    Write(instruction.Result, IntelEncoding.VectorScratch);
+                }
+                else if (instruction.A.Type == DataType.F64)
+                    _values.WideValues.Write(instruction.Result,
+                        Read(instruction.A, IntelEncoding.VectorScratch));
+                else if (instruction.Result.Type == DataType.F32)
+                {
+                    int general = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
+                    _assembler.VectorBits(true, IntelEncoding.VectorScratch, general, false);
+                    Write(instruction.Result, IntelEncoding.VectorScratch);
+                }
+                else
+                {
+                    int vector = Read(instruction.A, IntelEncoding.VectorScratch);
+                    _assembler.VectorBits(false, vector, IntelRegisters.Accumulator, false);
+                    _values.WriteInteger(instruction.Result, IntelRegisters.Accumulator);
+                }
+                return true;
+            }
             if (instruction.Op == IrOp.StoreState && Vector(instruction.A.Type))
             {
                 int source = Read(instruction.A, IntelEncoding.VectorScratch);
--- src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
@@ -1098,6 +1098,22 @@
         }
         internal bool TryEmit(IrInstruction instruction)
         {
+            if (instruction.Op == IrOp.Bitcast)
+            {
+                if (Vector(instruction.Result.Type))
+                {
+                    int general = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
+                    _assembler.FloatingBits(false, instruction.Result.Type, 0, general);
+                    Write(instruction.Result, 0);
+                }
+                else
+                {
+                    int vector = Read(instruction.A, 0);
+                    _assembler.FloatingBits(true, instruction.A.Type, ArmEncoding.Scratch, vector);
+                    _values.WriteInteger(instruction.Result, ArmEncoding.Scratch);
+                }
+                return true;
+            }
             if (instruction.Op == IrOp.StoreState)
             {
                 if (!Vector(instruction.A.Type)) return false;
```

- [x] Conserver le binaire SIMD précédent dans `artifacts/Tests_Machines/Sega/Dreamcast/Current/ReleaseBeforeBitcast/`, puis reconstruire `Current/Release/` pour le lot Bitcast et son banc local. La revue automatique a refusé l’écrasement de ReleaseBaseline ; cette référence pré-SIMD reste intacte.

#### Banc temporaire Bitcast
```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeBitcastTests
{
    private sealed class State : SafeHandle
    {
        internal State() : base(0,true) => SetHandle((nint)NativeMemory.AllocZeroed(64));
        public override bool IsInvalid => handle==0;
        internal byte* Pointer => (byte*)handle;
        protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
    }
    private sealed class Frontend(bool wide,int mode) : Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity => new(new Guid("a71183d3-6eb0-441e-a522-f2aece8ca4ed"),1,1,1);
        public int StateBytes => 64;
        public bool IsCurrent(Dynarec.CodeDependency dependency)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location,Dynarec.GuestMemory memory)
        {
            var integer=wide?Dynarec.DataType.I64:Dynarec.DataType.I32;
            var floating=wide?Dynarec.DataType.F64:Dynarec.DataType.F32;
            var b=new Dynarec.RegionBuilder(Identity,location,StateBytes,[
                new(0,0,integer),new(1,0,floating),
                new(2,24,integer),new(3,24,floating),
                new(4,16,floating),new(5,40,integer),
                new(6,26,Dynarec.DataType.I16),new(7,48,Dynarec.DataType.I32)]);
            int entry=b.CreateBlock();b.SelectBlock(entry);
            b.Effect(Dynarec.IrOp.ClearFloatingStatus,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None);
            var input=b.Emit(Dynarec.IrOp.LoadState,integer,auxiliary:0);
            Dynarec.Value value;
            if(mode==0) value=b.Emit(Dynarec.IrOp.Bitcast,floating,input);
            else
            {
                b.Effect(Dynarec.IrOp.StoreState,input,Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
                // Establish both typed views before a partial store or a helper mutates them.
                var old=b.Emit(Dynarec.IrOp.LoadState,floating,auxiliary:3);
                b.Effect(Dynarec.IrOp.StoreState,old,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
                if(mode==2)
                    b.Effect(Dynarec.IrOp.StoreState,b.Constant(Dynarec.DataType.I16,0xA55A),
                        Dynarec.Value.None,Dynarec.Value.None,auxiliary:6);
                if(mode==3)
                    b.Call(0,[],null,b.AddExit(location,[],false),out _);
                value=b.Emit(Dynarec.IrOp.LoadState,floating,auxiliary:3);
            }
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
            var output=b.Emit(Dynarec.IrOp.Bitcast,integer,value);
            b.Effect(Dynarec.IrOp.StoreState,output,Dynarec.Value.None,Dynarec.Value.None,auxiliary:5);
            var status=b.Emit(Dynarec.IrOp.ReadFloatingStatus,Dynarec.DataType.I32);
            b.Effect(Dynarec.IrOp.StoreState,status,Dynarec.Value.None,Dynarec.Value.None,auxiliary:7);
            b.Exit(Dynarec.ExitReason.Stop,b.AddExit(location,[],true));
            return b.Finish(entry);
        }
    }
    [UnmanagedCallersOnly]
    private static void Mutate(Dynarec.NativeContext* context)
    {
        byte* state=(byte*)context->State;
        *(ulong*)(state+24)=*(ulong*)state ^ 0x84320000A175339FUL;
    }
    internal static void Run(string destination)
    {
        int cases=0;
        var random=new Random(876413);
        ulong[] boundary=[0,0x80000000,0x3F800000,0x7F800000,0xFF800000,0x7FA12345,
            0x7FC12345,1,0x007FFFFF,0x00800000,ulong.MaxValue,0x8000000000000000,
            0x3FF0000000000000,0x7FF0000000000000,0x7FF0123456789ABC,0x7FF8123456789ABC];
        foreach(bool wide in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3})
        {
            using var state=new State();
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
            var effects=new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty,new(false,[2]),
                Dynarec.MemoryEffects.None,Dynarec.TimingEffects.None,false,false);
            using var services=new Dynarec.ServiceSet([
                new(0,(nint)(delegate* unmanaged<Dynarec.NativeContext*,void>)&Mutate,
                    null,[],effects,true)]);
            var frontend=new Frontend(wide,mode);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,frontend,
                Dynarec.CreateBackend(),new(16,0),4*1024*1024,true,true);
            for(int i=0;i<4096;i++)
            {
                ulong input=i<boundary.Length?boundary[i]:
                    ((ulong)(uint)random.NextInt64(0,1L<<32)<<32)|(uint)random.NextInt64(0,1L<<32);
                if(!wide)input=(uint)input;
                *(ulong*)state.Pointer=input;
                *(ulong*)(state.Pointer+16)=0;
                *(ulong*)(state.Pointer+40)=0;
                *(uint*)(state.Pointer+48)=uint.MaxValue;
                var result=runtime.Run(state,64,null,new(0,0,0,0),Dynarec.FloatingEnvironment.Default);
                ulong expected=mode switch {2=>(input&~0xFFFF0000UL)|0xA55A0000UL,
                    3=>input^0x84320000A175339FUL,_=>input};
                if(!wide)expected=(uint)expected;
                ulong bits=wide?*(ulong*)(state.Pointer+16):*(uint*)(state.Pointer+16);
                ulong output=wide?*(ulong*)(state.Pointer+40):*(uint*)(state.Pointer+40);
                if(result.Reason!=Dynarec.ExitReason.Stop || bits!=expected || output!=expected ||
                    *(uint*)(state.Pointer+48)!=0)
                    throw new Exception($"Bitcast {wide}/{mode}/{i}: {bits:X16}/{output:X16}, expected {expected:X16}");
                cases++;
            }
        }
        File.WriteAllText(destination,JsonSerializer.Serialize(new{Cases=cases,BitExact=true,
            FloatingStatusUnchanged=true,Widths=new[]{32,64},PartialStoreAndServiceBarriers=true},
            new JsonSerializerOptions{WriteIndented=true}));
    }
}


```

Le premier passage du banc temporaire a été rejeté à la création de son appel de service : sa sortie de succès obligatoire manquait. Le banc est corrigé avec `SetCallSuccessExit(site, AddExit(location, [], true))`. Ce défaut était dans le nouveau test, aucune règle de validation Common n’est retirée. Le point d’entrée attrape aussi ses erreurs pour terminer sans fenêtre de rapport d’erreur Windows.


Bitcast : build Release réussi, zéro avertissement/erreur. 32 768 cas natifs x64 passent, avec motifs exacts et statut flottant inchangé. Les 400 images Dreamcast donnent exactement les empreintes antérieures : état `2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824`, image `F2C87C65268374123849236AE7DF41440AF7A88963C27EFA29CEF03E882B1375`. SHA Chips du lot : `3031CE1694F390B5145DD7F47C5E8C09133912DD2D9B81FE27B6452B18E016C5`. La durée de ce contrôle inclut la compilation à froid et n’est pas une mesure FPS de référence. Les chemins ARM64/x86 sont compilés dans l’assembly, pas exécutés sur cet hôte x64.

Premier passage FPS Bitcast : 82,715358 FPS, 2 482 images/30,0065194 s, état initial conforme. Inférieur au relevé SIMD précédent 87,350255 ; aucune annonce de gain. Contrôle immédiat du binaire `ReleaseBeforeBitcast` nécessaire pour distinguer dispersion et régression.

Le helper du banc Bitcast écrit désormais exactement sa largeur déclarée : uint pour la vue32, ulong pour la vue64, sélectionnée par un argument I32. La première version écrivait aussi les quatre octets supérieurs inutilisés du cas32 ; l’oracle n’en dépendait pas, mais le contrat du test doit lui aussi être exact.


Contrôle immédiat : binaire précédent A1 87,040668 FPS ; second passage Bitcast B2 86,779959 FPS. Le premier B1 (82,715358) n’est pas reproduit, mais aucun gain global Bitcast n’est établi. Il faut donc vérifier son économie locale avant conservation.

- [x] Compléter `Native.Bitcast.Tests.cs` avec une boucle native autonome de quatre millions d’additions et de changements de vue d’état, puis écrire quatre résultats alternés avant/après dans `Results/Dreamcast.Bitcast.Local.*.json`. Aucun changement de programme invité ni de protocole machine ; ce banc sert uniquement à établir le coût local des dépendances supprimées.

#### Version complète finale du banc Bitcast (dont boucle locale)
```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeBitcastTests
{
    private sealed class State : SafeHandle
    {
        internal State() : base(0,true) => SetHandle((nint)NativeMemory.AllocZeroed(64));
        public override bool IsInvalid => handle==0;
        internal byte* Pointer => (byte*)handle;
        protected override bool ReleaseHandle() { NativeMemory.Free((void*)handle); return true; }
    }
    private sealed class Frontend(bool wide,int mode) : Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity => new(new Guid("a71183d3-6eb0-441e-a522-f2aece8ca4ed"),1,1,1);
        public int StateBytes => 64;
        public bool IsCurrent(Dynarec.CodeDependency dependency)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location,Dynarec.GuestMemory memory)
        {
            var integer=wide?Dynarec.DataType.I64:Dynarec.DataType.I32;
            var floating=wide?Dynarec.DataType.F64:Dynarec.DataType.F32;
            var b=new Dynarec.RegionBuilder(Identity,location,StateBytes,[
                new(0,0,integer),new(1,0,floating),
                new(2,24,integer),new(3,24,floating),
                new(4,16,floating),new(5,40,integer),
                new(6,26,Dynarec.DataType.I16),new(7,48,Dynarec.DataType.I32),
                new(8,16,integer),new(9,52,Dynarec.DataType.I32)]);
            int entry=b.CreateBlock();b.SelectBlock(entry);
            if(mode!=4)b.Effect(Dynarec.IrOp.ClearFloatingStatus,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None);
            var input=b.Emit(Dynarec.IrOp.LoadState,integer,auxiliary:0);
            Dynarec.Value value;
            if(mode==0) value=b.Emit(Dynarec.IrOp.Bitcast,floating,input);
            else
            {
                b.Effect(Dynarec.IrOp.StoreState,input,Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
                // Establish both typed views before a partial store or a helper mutates them.
                var old=b.Emit(Dynarec.IrOp.LoadState,floating,auxiliary:3);
                b.Effect(Dynarec.IrOp.StoreState,old,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
                if(mode==2)
                    b.Effect(Dynarec.IrOp.StoreState,b.Constant(Dynarec.DataType.I16,0xA55A),
                        Dynarec.Value.None,Dynarec.Value.None,auxiliary:6);
                if(mode==3)
                {
                    b.Call(0,[b.Constant(Dynarec.DataType.I32,wide?1UL:0UL)],null,b.AddExit(location,[],false),out int site);
                    b.SetCallSuccessExit(site,b.AddExit(location,[],true));
                }
                value=b.Emit(Dynarec.IrOp.LoadState,floating,auxiliary:3);
            }
            if(mode==4)value=b.Emit(Dynarec.IrOp.FloatAdd,floating,value,
                b.Constant(floating,wide?0x3FF0000000000000UL:0x3F800000UL));
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
            var output=mode==4?b.Emit(Dynarec.IrOp.LoadState,integer,auxiliary:8)
                :b.Emit(Dynarec.IrOp.Bitcast,integer,value);
            b.Effect(Dynarec.IrOp.StoreState,output,Dynarec.Value.None,Dynarec.Value.None,auxiliary:5);
            if(mode==4)
            {
                b.Effect(Dynarec.IrOp.StoreState,output,Dynarec.Value.None,Dynarec.Value.None,auxiliary:0);
                var count=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:9);
                var next=b.Emit(Dynarec.IrOp.Subtract,Dynarec.DataType.I32,count,b.Constant(Dynarec.DataType.I32,1));
                b.Effect(Dynarec.IrOp.StoreState,next,Dynarec.Value.None,Dynarec.Value.None,auxiliary:9);
                int done=b.CreateBlock();b.Branch(next,entry,done);b.SelectBlock(done);
            }
            else
            {
                var status=b.Emit(Dynarec.IrOp.ReadFloatingStatus,Dynarec.DataType.I32);
                b.Effect(Dynarec.IrOp.StoreState,status,Dynarec.Value.None,Dynarec.Value.None,auxiliary:7);
            }
            b.Exit(Dynarec.ExitReason.Stop,b.AddExit(location,[],true));
            return b.Finish(entry);
        }
    }
    [UnmanagedCallersOnly]
    private static void Mutate(Dynarec.NativeContext* context,uint wide)
    {
        byte* state=(byte*)context->State;
        if(wide!=0)*(ulong*)(state+24)=*(ulong*)state ^ 0x84320000A175339FUL;
        else *(uint*)(state+24)=*(uint*)state ^ 0xA175339FU;
    }
    internal static void Benchmark(string destination)
    {
        using var state=new State();
        using var execution=new Dynarec.ExecutionStorage();
        using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
        using var services=new Dynarec.ServiceSet([]);
        var frontend=new Frontend(false,4);
        using var runtime=new Dynarec.NativeRuntime(execution,memory,services,frontend,
            Dynarec.CreateBackend(),new(16,0),4*1024*1024,true,true);
        *(uint*)state.Pointer=0x3F800000;*(uint*)(state.Pointer+52)=1000;
        runtime.Run(state,64,null,new(0,0,0,0),Dynarec.FloatingEnvironment.Default);
        *(uint*)state.Pointer=0x3F800000;*(uint*)(state.Pointer+52)=4_000_000;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var result=runtime.Run(state,64,null,new(0,0,0,0),Dynarec.FloatingEnvironment.Default);
        clock.Stop();
        if(result.Reason!=Dynarec.ExitReason.Stop || *(float*)(state.Pointer+40)!=4_000_001f)
            throw new Exception("Local benchmark output mismatch");
        File.WriteAllText(destination,JsonSerializer.Serialize(new{Seconds=clock.Elapsed.TotalSeconds,
            Iterations=4_000_000,Output=*(uint*)(state.Pointer+40),Bytes=NativeMemoryConstantTests.Bytes(runtime)},
            new JsonSerializerOptions{WriteIndented=true}));
    }
    internal static void Run(string destination)
    {
        int cases=0;
        var random=new Random(876413);
        ulong[] boundary=[0,0x80000000,0x3F800000,0x7F800000,0xFF800000,0x7FA12345,
            0x7FC12345,1,0x007FFFFF,0x00800000,ulong.MaxValue,0x8000000000000000,
            0x3FF0000000000000,0x7FF0000000000000,0x7FF0123456789ABC,0x7FF8123456789ABC];
        foreach(bool wide in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3})
        {
            using var state=new State();
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
            var effects=new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty,new(false,[2]),
                Dynarec.MemoryEffects.None,Dynarec.TimingEffects.None,false,false);
            using var services=new Dynarec.ServiceSet([
                new(0,(nint)(delegate* unmanaged<Dynarec.NativeContext*,uint,void>)&Mutate,
                    null,[Dynarec.DataType.I32],effects,true)]);
            var frontend=new Frontend(wide,mode);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,frontend,
                Dynarec.CreateBackend(),new(16,0),4*1024*1024,true,true);
            for(int i=0;i<4096;i++)
            {
                ulong input=i<boundary.Length?boundary[i]:
                    ((ulong)(uint)random.NextInt64(0,1L<<32)<<32)|(uint)random.NextInt64(0,1L<<32);
                if(!wide)input=(uint)input;
                *(ulong*)state.Pointer=input;
                *(ulong*)(state.Pointer+16)=0;
                *(ulong*)(state.Pointer+40)=0;
                *(uint*)(state.Pointer+48)=uint.MaxValue;
                var result=runtime.Run(state,64,null,new(0,0,0,0),Dynarec.FloatingEnvironment.Default);
                ulong expected=mode switch {2=>(input&~0xFFFF0000UL)|0xA55A0000UL,
                    3=>input^0x84320000A175339FUL,_=>input};
                if(!wide)expected=(uint)expected;
                ulong bits=wide?*(ulong*)(state.Pointer+16):*(uint*)(state.Pointer+16);
                ulong output=wide?*(ulong*)(state.Pointer+40):*(uint*)(state.Pointer+40);
                if(result.Reason!=Dynarec.ExitReason.Stop || bits!=expected || output!=expected ||
                    *(uint*)(state.Pointer+48)!=0)
                    throw new Exception($"Bitcast {wide}/{mode}/{i}: {bits:X16}/{output:X16}, expected {expected:X16}");
                cases++;
            }
        }
        File.WriteAllText(destination,JsonSerializer.Serialize(new{Cases=cases,BitExact=true,
            FloatingStatusUnchanged=true,Widths=new[]{32,64},PartialStoreAndServiceBarriers=true},
            new JsonSerializerOptions{WriteIndented=true}));
    }
}


```

La boucle locale possède maintenant le BudgetGuard requis par RegionBudgetPlan pour tout cycle IR ; le premier essai sans garde était rejeté avant exécution. Le même garde est présent avant/après, aucune règle Common n’est modifiée pour le banc.


Boucle locale A/B/B/A, quatre millions d’itérations, mêmes sorties (`1249125380`) : A1 0,0172799 s ; B1 0,0105371 s ; B2 0,0104614 s ; A2 0,0171593 s. Moyennes A 0,0172196 / B 0,01049925 s, soit −39,03 % de temps local (×1,640). Taille native 284 → 288 octets : la longueur du code n’est pas le critère du gain, la dépendance mémoire l’est. Le gain local est conservé ; aucun gain FPS global n’est affirmé.

### Services vectoriels : leurs effets obligent-ils à recharger trop d’état ?

Oui dans le raccordement actuel : FIPR et FTRV déclarent les mêmes effets larges que FloatProtected/FloatCommit, alors que leurs corps mathématiques ne traitent ni interruptions ni mémoire invitée. `PrepareService` écrit PC et `CompleteService` reconstruit les clés de contrôle pour chaque appel. Leurs corps ne modifient que FPSCR et, pour FTRV, les registres flottants destination. Les chemins FloatCommit peuvent réellement appeler le traitement protégé et conservent leurs effets larges.

- [x] Corriger ensemble le contrat et les sorties des services mathématiques.
  - [x] Modifier `Sh4.Compilation.Builder.cs`, `Sh4.Compilation.Continuation.cs` et `Sh4.Dynarec.Services.cs` : effets FIPR/FTRV précis et publication de PC sur sorties fault/pending via les snapshots existants.
  - [x] Modifier `Sh4.Dynarec.Floating.cs` : borner les vues à la banque flottante réelle, remplacer les wrappers mathématiques sans préparation/réfection des clés et conserver les wrappers protégés.
  - [x] Rebuild `Current/Release`, vérifier les 400 images et inscrire le résultat FPS dans ce document et `Tests.Machines.FPS.Reference.md` ; aucune nouvelle modification Common pour ce lot.

Le garde ajouté à la version finale du banc est : `if(mode==4) b.Effect(IrOp.BudgetGuard, Value.None, Value.None, Value.None, immediate:1, auxiliary:b.AddExit(location,[],false));`. Les tests binaires ne sont pas modifiés par ce garde, réservé au mode de boucle locale.

#### Remplacements complets des services vectoriels — avant application
```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
@@ -79,12 +79,18 @@
             Sh4CompilationConstants.Helper.SynchronizeTime or
             Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
             _controlCheckRequired = true;
-        int before = _b.AddExit(_key, [], false);
+        bool vectorMath = helper is Sh4CompilationConstants.Helper.FloatInnerProduct
+            or Sh4CompilationConstants.Helper.FloatTransform;
+        Dynarec.StateBinding[] beforeBindings = vectorMath
+            ? [new(Field((int)Sh4ContextLayout.Pc, Dynarec.DataType.I32),
+                U(unchecked(_block.VirtualAddress + (uint)_block.Opcodes[_operationIndex].GuestOffset + sizeof(ushort))))]
+            : [];
+        int before = _b.AddExit(_key, beforeBindings, false);
         Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
         int after = helper is Sh4CompilationConstants.Helper.UpdateInterrupts or Sh4CompilationConstants.Helper.SynchronizeTime
             ? _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                 [new(Dynarec.LocationField.Pc, result)])
-            : ResumeExit((int)helper, result);
+            : ResumeExit((int)helper, result, vectorMath);
         _b.SetCallSuccessExit(site, after);
         return result;
     }
@@ -113,6 +119,11 @@
     internal static Dynarec.FieldSet HelperWrittenFields()
         => new(false, Fields.Where(field => field.Offset != Sh4CompilationConstants.ResumeWordOffset &&
             field.Offset != Sh4CompilationConstants.ResumeWideOffset).Select(field => field.Id).ToArray());
+    internal static Dynarec.FieldSet FloatingHelperFields(bool includeRegisters)
+        => new(false, Fields.Where(field => field.Offset == Sh4ContextLayout.Fpscr ||
+            includeRegisters && field.Offset >= Sh4ContextLayout.ExtendedFloatingRegisters &&
+            field.Offset < Sh4ContextLayout.GeneralRegisters).Select(field => field.Id).ToArray());
+
     private static Dynarec.StateField[] CreateFields()
     {
         var fields = new List<Dynarec.StateField>();
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Continuation.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Continuation.cs
@@ -7,14 +7,18 @@
     private int _operationIndex = -1;
     private readonly Dictionary<int, int> _memorySuccessExits = [];
 
-    private int ResumeExit(int kind, Dynarec.Value result)
+    private int ResumeExit(int kind, Dynarec.Value result, bool publishPc = false)
     {
         if (_operationIndex < 0) return _b.AddExit(_root, [], true);
         uint token = checked((uint)(_operationIndex * Sh4CompilationConstants.ResumeKinds + kind + 1));
-        Dynarec.StateBinding[] saved = result.IsNone ? [] :
-        [new(Field(result.Type == Dynarec.DataType.I64 ? Sh4CompilationConstants.ResumeWideOffset
-            : Sh4CompilationConstants.ResumeWordOffset, result.Type), result)];
-        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved, true);
+        var saved = new List<Dynarec.StateBinding>();
+        if (!result.IsNone)
+            saved.Add(new(Field(result.Type == Dynarec.DataType.I64 ? Sh4CompilationConstants.ResumeWideOffset
+                : Sh4CompilationConstants.ResumeWordOffset, result.Type), result));
+        if (publishPc)
+            saved.Add(new(Field((int)Sh4ContextLayout.Pc, Dynarec.DataType.I32),
+                U(unchecked(_block.VirtualAddress + (uint)_block.Opcodes[_operationIndex].GuestOffset + sizeof(ushort)))));
+        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved.ToArray(), true);
     }
 
     private Dynarec.IrRegion FinishRegion()
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Services.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Services.cs
@@ -36,6 +36,12 @@
             Dynarec.FieldSet.Every, writtenFields,
             Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
             Dynarec.TimingEffects.None, true, true);
+        Dynarec.FieldSet floatingFields = Sh4PortableEmitter.FloatingHelperFields(true);
+        var innerProductEffects = new Dynarec.ServiceEffects(floatingFields,
+            Sh4PortableEmitter.FloatingHelperFields(false),
+            Dynarec.MemoryEffects.None, Dynarec.TimingEffects.None, false, true);
+        var transformEffects = new Dynarec.ServiceEffects(floatingFields, floatingFields,
+            Dynarec.MemoryEffects.None, Dynarec.TimingEffects.None, false, true);
         return new([
             new((int)Sh4CompilationConstants.Helper.Read8,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read8Service,
@@ -87,10 +93,10 @@
                 Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
             new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
-                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true),
+                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], innerProductEffects, true),
             new((int)Sh4CompilationConstants.Helper.FloatTransform,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
-                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true),
+                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], transformEffects, true),
             new((int)Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint>)&FloatFusedMultiplyAddService,
                 Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
@@ -700,26 +706,13 @@
         try
         {
             owner = Owner(context);
-            return owner.FloatInnerProduct(context, first, second);
-        }
-        catch (Exception error)
-        {
-            if (owner is not null) owner.HandleServiceException(context, error);
-            else Dynarec.ReportFault(context, error);
-            return 0;
-        }
-    }
-
-    private uint FloatInnerProduct(Dynarec.NativeContext* context, uint first, uint second)
-    {
-        PrepareService(Sh4CompilationConstants.Helper.FloatInnerProduct);
-        try
-        {
-            return InnerProduct(first, second);
-        }
-        finally
-        {
-            CompleteService(context);
+            return owner.InnerProduct(first, second);
+        }
+        catch (Exception error)
+        {
+            if (owner is not null) owner.HandleServiceException(context, error);
+            else Dynarec.ReportFault(context, error);
+            return 0;
         }
     }
 
@@ -730,26 +723,13 @@
         try
         {
             owner = Owner(context);
-            owner.FloatTransform(context, first, second, third);
-        }
-        catch (Exception error)
-        {
-            if (owner is not null) owner.HandleServiceException(context, error);
-            else Dynarec.ReportFault(context, error);
-            
-        }
-    }
-
-    private void FloatTransform(Dynarec.NativeContext* context, uint first, uint second, uint third)
-    {
-        PrepareService(Sh4CompilationConstants.Helper.FloatTransform);
-        try
-        {
-            Transform(first, second, third);
-        }
-        finally
-        {
-            CompleteService(context);
+            owner.Transform(first, second, third);
+        }
+        catch (Exception error)
+        {
+            if (owner is not null) owner.HandleServiceException(context, error);
+            else Dynarec.ReportFault(context, error);
+            
         }
     }
 
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Floating.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Floating.cs
@@ -8,8 +8,10 @@
     private ReadOnlySpan<float> FloatingView(uint offset, int count)
     {
         uint bytes = checked((uint)count * sizeof(float));
-        if ((offset & (sizeof(float) - 1)) != 0 || offset > Sh4ContextLayout.Size ||
-            bytes > Sh4ContextLayout.Size - offset)
+        uint relative = unchecked(offset - Sh4ContextLayout.ExtendedFloatingRegisters);
+        const uint bankBytes = Sh4ContextLayout.GeneralRegisters - Sh4ContextLayout.ExtendedFloatingRegisters;
+        if ((offset & (sizeof(float) - 1)) != 0 || relative > bankBytes ||
+            bytes > bankBytes - relative)
             throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
         return new ReadOnlySpan<float>((void*)(_context.NativeAddress + offset), count);
     }
```


La première validation machine du lot services a rejeté le graphe : ResumeExit créait sa constante PC après l’appel, donc trop tard pour le snapshot de succès. Correction dans le nouveau code uniquement : le même SSA PC créé avant l’appel est transmis aux deux snapshots. Signature finale : `ResumeExit(int kind, Dynarec.Value result, Dynarec.Value? publishedPc = null)` ; son ajout est `if (publishedPc is { } pc) saved.Add(new(Field((int)Sh4ContextLayout.Pc, Dynarec.DataType.I32), pc));`. CallService utilise `ResumeExit((int)helper, result, vectorMath ? beforeBindings[0].Value : null)`. Aucune règle du vérificateur n’est modifiée.


Les 400 images du lot services corrigé sont à nouveau exactes : mêmes empreintes état/image que la référence. SHA Chips intermédiaire `87B8694E519457650160CC248B77F91294D32DA1058A18BE128C640168418625`.

- [x] Ajouter `Temporary/Native.Sh4.Vector.Services.Tests.cs` au banc Chips existant pour vérifier les sorties normales, pending et fault des snapshots réellement produits par l’émetteur ; transcrire puis supprimer ce test, son raccordement et son JSON temporaire.
- [x] Modifier `SH4/Constants/Sh4.Compilation.Constants.cs` : FrontendRevision 15→16, HelperRevision 7→8 pour identifier le nouveau contrat des helpers vectoriels ; reconstruire le binaire final.

#### Contrôle autonome des snapshots vectoriels
```csharp
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeSh4VectorServicesTests
{
    private static int _mode;
    private static bool _earlyPc;
    private sealed class State:SafeHandle
    {
        internal State():base(0,true)=>SetHandle((nint)NativeMemory.AllocZeroed(Sh4ContextLayout.Size));
        public override bool IsInvalid=>handle==0;
        internal uint* Words=>(uint*)handle;
        protected override bool ReleaseHandle(){NativeMemory.Free((void*)handle);return true;}
    }
    private sealed class Frontend(Dynarec.IrRegion region):Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel=>Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity=>region.Identity;
        public int StateBytes=>region.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency dependency)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location,Dynarec.GuestMemory memory)=>region;
    }
    private static void Invoke(Dynarec.NativeContext* context)
    {
        var words=(uint*)context->State;
        _earlyPc=words[Sh4ContextLayout.Pc/4]!=0x11223344;
        words[Sh4ContextLayout.Fpscr/4]=0x1004;
        if(_mode==1)context->PendingFlags=(int)Dynarec.Pending.Stop;
        if(_mode==2)context->Reason=Dynarec.ExitReason.Service;
    }
    [UnmanagedCallersOnly(CallConvs=[typeof(CallConvCdecl)])]
    private static uint Product(Dynarec.NativeContext* context,uint first,uint second)
    {Invoke(context);return 0x12345678;}
    [UnmanagedCallersOnly(CallConvs=[typeof(CallConvCdecl)])]
    private static void Transform(Dynarec.NativeContext* context,uint first,uint second,uint third)
    {Invoke(context);}
    internal static void Run(string output)
    {
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var location=new Dynarec.TranslationLocation(0x8C000000,0,0,0);
        using var actual=(Dynarec.ServiceSet)typeof(Sh4PortableFrontend).GetMethod("CreateServices",
            BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,null)!;
        int cases=0;
        foreach(bool transform in new[]{false,true})
        foreach(int mode in new[]{0,1,2})
        {
            _mode=mode;_earlyPc=false;
            var block=new Sh4RuntimeBlockInfo{VirtualAddress=0x8C000000};
            block.Opcodes.Add(new Sh4ShilOpcode{GuestOffset=6});
            var emitter=new Sh4PortableEmitter(location,block,0x1234,location);
            typeof(Sh4PortableEmitter).GetField("_operationIndex",hidden)!.SetValue(emitter,0);
            var b=(Dynarec.RegionBuilder)typeof(Sh4PortableEmitter).GetField("_b",hidden)!.GetValue(emitter)!;
            var helper=transform?Sh4CompilationConstants.Helper.FloatTransform:Sh4CompilationConstants.Helper.FloatInnerProduct;
            var values=transform?new[]{b.Constant(Dynarec.DataType.I32,64),b.Constant(Dynarec.DataType.I32,64),b.Constant(Dynarec.DataType.I32,128)}
                :new[]{b.Constant(Dynarec.DataType.I32,64),b.Constant(Dynarec.DataType.I32,80)};
            if(transform)typeof(Sh4PortableEmitter).GetMethod("Call",hidden)!.Invoke(emitter,[helper,values]);
            else typeof(Sh4PortableEmitter).GetMethod("CallValue",hidden)!.Invoke(emitter,[helper,Dynarec.DataType.I32,values]);
            b.Exit(Dynarec.ExitReason.Stop,b.AddExit(location,[],true));
            var region=b.Finish(0);
            var definitions=new Dynarec.ServiceDefinition[actual.Count];
            for(int i=0;i<definitions.Length;i++)definitions[i]=actual.Get(i);
            var old=definitions[(int)helper];
            definitions[(int)helper]=new((int)helper,transform
                ?(nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*,uint,uint,uint,void>)&Transform
                :(nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*,uint,uint,uint>)&Product,
                old.Result,old.Parameters,old.Effects,old.WithContext);
            using var state=new State();
            state.Words[Sh4ContextLayout.Pc/4]=0x11223344;
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
            using var services=new Dynarec.ServiceSet(definitions);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(region),
                Dynarec.CreateBackend(),new(32,1),4*1024*1024,true,true);
            var result=runtime.Run(state,(int)Sh4ContextLayout.Size,null,location,Dynarec.FloatingEnvironment.Default);
            uint pc=state.Words[Sh4ContextLayout.Pc/4];
            var reason=mode switch{0=>Dynarec.ExitReason.Stop,1=>Dynarec.ExitReason.Pending,_=>Dynarec.ExitReason.Service};
            if(_earlyPc || pc!=(mode==0?0x11223344:0x8C000008) || result.Reason!=reason)
                throw new Exception($"Vector snapshot {transform}/{mode}: {pc:X8} {result.Reason} early={_earlyPc}");
            if(mode==1 && !transform && state.Words[Sh4CompilationConstants.ResumeWordOffset/4]!=0x12345678)
                throw new Exception("Product result lost on pending exit");
            cases++;
        }
        File.WriteAllText(output,JsonSerializer.Serialize(new{Cases=cases,NormalPendingFault=true,
            NoHotPcPublication=true,PendingResultPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}


```

Le contrôle des sorties utilise `ExitReason.Stop` pour Pending.Stop : NativeRuntime.PendingReason normalise explicitement ce cas (Execution.cs:408). Le snapshot PC était déjà correct ; le test attendait à tort Pending. Il vérifie désormais aussi une continuation non nulle sur cet arrêt, pour distinguer la sortie de service de la sortie normale du banc. Aucun code de production n’est changé pour cette attente.


Lot services vectoriels final : 90,264237 FPS, 2 709 images / 30,011886 s ; SHA Chips `679A3914B8C35EE1AE3A8EDFEF7891DA450CE675CF33008C41E5067C780334DD`. Le binaire avant ces services et avec Bitcast avait donné 86,779959 FPS ; écart +4,015 % sur ces passages, pas une attribution indépendante au seul retrait des wrappers. Six cas de snapshots passent (normal/pending/fault pour FIPR et FTRV), dont résultat FIPR préservé sur arrêt et aucune publication PC avant l’appel. Les 400 images avaient été contrôlées bit à bit avant le seul changement de numéros FrontendRevision/HelperRevision. Les bornes de FloatingView et tous les traitements mathématiques étaient déjà ceux du binaire contrôlé.


Contrôle vectoriel final : six cas passent. Le banc remplace uniquement les callbacks mathématiques par des stubs pour forcer chaque sortie, en conservant les vrais effets et les vrais snapshots émis. Il n’atteste pas seul les résultats mathématiques, couverts par les tests SIMD et le contrôle machine séparés. Les dernières corrections du banc sont `mode==1 => ExitReason.Stop` et `if(mode==1 && result.Location.Continuation==0) throw ...`.

Les instruments autonomes Bitcast et vectoriels sont supprimés après transcription ; les résultats machine et profils sont conservés. Le banc Chips préexistant est restauré.

### Les contrôles de contexte sont-ils encore imposés aux écritures store queue ?

Le code les impose après le chemin mémoire joint : `WriteNativeMemory` met systématiquement `_controlCheckRequired=true`, puis `Checkpoint` recharge KeyMode/KeyVariant et vérifie leur égalité. `TryEmitMemory` a pourtant une branche dédiée aux adresses SQ normalisées, MMU désactivée. Le chemin non-SQ compilé dans la même instruction rend le contrôle global, y compris lorsque seule la branche SQ a été exécutée. La branche SQ emploie encore les effets du helper mémoire général. Ce constat est dans le code actif ; son poids propre reste à attribuer, sans conclure que tout l’écart FPS vient de là.

- [ ] Comparer les coûts actuels dans les mêmes conditions optimisées avant une nouvelle modification de production.
  - [ ] Produire `Profiling/Surcouts/Interpreter/ComparaisonComplete.Release.Contrats` et `Profiling/Surcouts/Dynarec/ComparaisonComplete.Release.Contrats` avec le collecteur existant, AMD/PerfMon/EventPipe et positions natives ; mettre ici les résultats à réception.
  - [ ] Ajouter à ce document l’attribution comparée et la conclusion sur les routes réellement dominantes.

La collecte interpréteur a été arrêtée avant Go : NativeDetail exige les offsets du contexte natif SH-4, absents en interpréteur. Relance avec le mode existant NativePositions pour les deux moteurs, afin de comparer les mêmes trois outils et le même prélèvement RIP sans lecture de contexte natif propre au dynarec. Aucun échantillon de cette tentative n’est traité comme mesure.

Collecte complète interpréteur finalisée : 73,937272 FPS sous instrumentation, 2 219 images / 30,0119268 s, SHA Chips `679A3914B8C35EE1AE3A8EDFEF7891DA450CE675CF33008C41E5067C780334DD`, AMD Done. Même scène et empreintes initiales que la référence. Analyse des événements et positions à suivre après le passage dynarec de même protocole.

Collecte complète dynarec finalisée : 74,391591 FPS sous instrumentation, 2 232 images / 30,003391 s, même SHA final que l’interpréteur, AMD Done. Cache 2 385 bindings au début et à la fin, sept domaines. Le relevé n’est pas assimilé à un compteur exact d’installations. Les deux moteurs sont maintenant capturés avec NativePositions, AMD et EventPipe complet.

#### Comparaison complète actuelle, même instrumentation

| Indicateur | Interpréteur Release | Dynarec Release | Différence D−I |
| --- | ---: | ---: | ---: |
| FPS instrumentés | 73.937272 | 74.391591 | +0.454319 |
| CPU processus (s) | 30.192382 | 30.015439 | -0.176943 |
| CPU thread principal (s) | 24.546130 | 23.388754 | -1.157375 |
| GC démarrés | 56.000000 | 58.000000 | +2.000000 |
| Octets AllocationTick | 2922892040.000000 | 2945104848.000000 | +22212808.000000 |
| Contention (ms) | 0.545200 | 0.612500 | +0.067300 |
| Événements perdus | 0.000000 | 0.000000 | +0.000000 |

| Positions RIP par route | Interpréteur | Dynarec | Différence en points |
| --- | ---: | ---: | ---: |
| SH-4, géré + natif | 49.000 % | 60.602 % | +11.602 |
| ARM7, géré + natif | 14.091 % | 2.902 % | -11.189 |
| Common dynarec | 0.000 % | 3.188 % | +3.188 |
| Board | 1.923 % | 1.586 % | -0.337 |
| Holly | 0.871 % | 2.129 % | +1.258 |
| AICA | 0.466 % | 0.346 % | -0.120 |

Les positions RIP ne sont pas un temps CPU exact. Elles localisent le surplus SH-4, tandis que le parcours ARM7 natif réduit fortement sa part. Ni la compilation à froid ni un DSP actif n’expliquent ce passage : cache chaud stable et DSP arrêté. Les mêmes tâches vidéo/média sont présentes dans les deux moteurs. Le profil cible donc le code SH-4 émis et ses transitions, sans justifier une refonte générale de la board. Les deux traces n’ont perdu aucun événement.


AMD : rapports complets générés pour les deux captures (`AMD.Report/Full.csv`). Le thread principal n’y compte que 1 119 échantillons ms en interpréteur et 2 021 en dynarec sur toute la collecte, contre respectivement 24,546 et 23,389 s CPU PerfMon dans la seule fenêtre de 30 s. La sous-couverture JIT/natif est confirmée dans les deux modes, pas corrigée par une présentation en pourcentages. Les données AMD sont conservées et leur limite explicitée.

### Les accès mémoire détruisent-ils des valeurs CPU qui ne changent pas ?

Oui : les huit helpers Read8/16/32/64 et Write8/16/32/64 utilisent `effects.Writes = HelperWrittenFields()`, couvrant les deux banques flottantes et les registres généraux. `ForwardLocals` invalide ces champs pour chaque LoadMemory/StoreMemory, y compris lorsque le backend exécute entièrement l’accès RAM en natif et n’appelle aucun helper. La conséquence est la perte du suivi des registres entre les accès, pas seulement le prix d’un appel C#.

Le parcours réel suivi est `Sh4Context.WriteMemory* / ReadMemory*` → délégués de `Sh4AddressSpace` sélectionnés dans Sh4.Memory.cs → accès direct ou cache/MMU → handlers internes ou cartographie de la board. Les buffers SQ sont les 64 premiers octets du contexte et restent déclarés modifiables. Leur accès franchissant une frontière passe par WriteAcrossMemoryBoundary, qui recalcule le mapping et reboucle dans le buffer ; il ne déborde pas dans la banque flottante. Les helpers publient aussi PC et les clés de contrôle via PrepareService/CompleteService : ces champs restent modifiables. Les traitements de faute lèvent une exception enregistrée pour la sortie, sans exécuter l’instruction de prise d’exception sur le parcours mémoire normal. L’entrée d’exception, les permutations de banques et les changements FPSCR/SR restent dans leurs helpers dédiés, avec effets larges conservés.

Les handlers mémoire/cache/MMU ne réécrivent pas les fichiers de registres FP/GPR. Le chemin mémoire du fichier ancien Dreamcast.Machine.cs est exclu par RetroMediaLab.Emulation.Sega.csproj et n’est pas utilisé pour justifier ce contrat.

- [ ] Conserver le suivi des registres à travers les accès mémoire normaux.
  - [ ] Modifier `Sh4.Compilation.Builder.cs` : paramètre facultatif de HelperWrittenFields pour préserver les champs FP/GPR [64,256), sans exclure SQ, PC, SR, FPSCR, interruptions ou clés.
  - [ ] Modifier `Sh4.Dynarec.Services.cs` : appliquer ce contrat aux huit helpers de données uniquement ; conserver leurs effets mémoire, timing et environnement flottant.
  - [ ] Modifier `Sh4.Compilation.Constants.cs` : FrontendRevision 17 et HelperRevision 9 ; construire `Current/Release`, vérifier état/image et les FPS au protocole existant, documenter immédiatement.

Cette correction réutilise le contrat générique existant de Common ; elle n’ajoute ni nouveau helper mémoire, ni chemin sans contrôle, ni mode particulier à la machine. Les contrôles de domaine après MMIO sont conservés. Leur spécialisation SQ n’est pas appliquée dans ce lot.

#### Contrat mémoire précis — code avant application
```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
@@ -116,9 +116,11 @@
     }
     private static readonly Dynarec.StateField[] Fields = CreateFields();
 
-    internal static Dynarec.FieldSet HelperWrittenFields()
+    internal static Dynarec.FieldSet HelperWrittenFields(bool preservesRegisterFiles = false)
         => new(false, Fields.Where(field => field.Offset != Sh4CompilationConstants.ResumeWordOffset &&
-            field.Offset != Sh4CompilationConstants.ResumeWideOffset).Select(field => field.Id).ToArray());
+            field.Offset != Sh4CompilationConstants.ResumeWideOffset &&
+            (!preservesRegisterFiles || field.Offset < Sh4ContextLayout.ExtendedFloatingRegisters ||
+                field.Offset >= Sh4ContextLayout.Macl)).Select(field => field.Id).ToArray());
     internal static Dynarec.FieldSet FloatingHelperFields(bool includeRegisters)
         => new(false, Fields.Where(field => field.Offset == Sh4ContextLayout.Fpscr ||
             includeRegisters && field.Offset >= Sh4ContextLayout.ExtendedFloatingRegisters &&
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Services.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Dynarec.Services.cs
@@ -28,6 +28,10 @@
             Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
             Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
         var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, writtenFields,
+            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
+            Dynarec.TimingEffects.None, false, true);
+        var memoryEffects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every,
+            Sh4PortableEmitter.HelperWrittenFields(preservesRegisterFiles: true),
             Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
             Dynarec.TimingEffects.None, false, true);
         // Both publication helpers may execute the protected instruction path.
@@ -45,28 +49,28 @@
         return new([
             new((int)Sh4CompilationConstants.Helper.Read8,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read8Service,
-                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
+                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Read16,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read16Service,
-                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
+                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Read32,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read32Service,
-                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
+                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Read64,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&Read64Service,
-                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
+                Dynarec.DataType.I64, [Dynarec.DataType.I64], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Write8,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write8Service,
-                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
+                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Write16,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write16Service,
-                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
+                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Write32,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write32Service,
-                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
+                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.Write64,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong, void>)&Write64Service,
-                null, [Dynarec.DataType.I64, Dynarec.DataType.I64], effects, true),
+                null, [Dynarec.DataType.I64, Dynarec.DataType.I64], memoryEffects, true),
             new((int)Sh4CompilationConstants.Helper.SyncSr,
                 (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncSrService,
                 null, [], effects, true),
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 16, StateRevision = 3, HelperRevision = 8;
+    internal const ulong FrontendRevision = 17, StateRevision = 3, HelperRevision = 9;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

Contrat mémoire : build Release réussi, zéro avertissement/erreur. Contrôle 400 images exact sur état et image (`2632BFBB…D96C824`, `F2C87C65…82B1375`), SHA Chips `B90C5288C9AD05C14CB1443497231B83B36C66364166B26BE1B23FE01646B36C`. Vérification supplémentaire du chemin de faute : Mmu.ReadMemory/WriteMemory et les caches appellent RaiseException (exception levée) ; DoException (entrée CPU immédiate) n’est référencée que par le chemin d’instruction. RefreshControlKey ne modifie que KeyMode/KeyVariant, conservés dans le jeu écrit.


Contrat mémoire seul : 90,819312 FPS, 2 725 images / 30,0046316 s. Écart +0,615 % face au lot services : insuffisant pour prouver un gain global isolé. Le suivi des champs préservés rencontre encore une seconde coupure dans le même parcours : ForwardLocals recrée `state[]` vide pour chaque bloc de contrôle IR. Les branches SQ/non-SQ du frontend interrompent ainsi ce suivi alors que les registres ont été préservés sur les deux routes.

#### Les valeurs préservées franchissent-elles les jonctions du graphe ?

Non actuellement. La correction consiste à transmettre uniquement les faits prouvés identiques à la fin de tous les prédécesseurs déjà traités. Une entrée externe repart de l’état physique. Un retour de boucle non traité repart sans faits. Un champ différent ou inconnu sur une route reste inconnu. Les stores physiques restent en place, le suivi des stores supprimables ne franchit pas les blocs et aucune phi nouvelle n’est inventée. Les effets des services et les chevauchements de champs continuent d’invalider les faits.

- [ ] Compléter la conservation des valeurs sur le graphe existant, pour les trois backends.
  - [ ] Modifier `Common/Dynarec/Compilation/Dynarec.Compiler.cs` : rendre réutilisables à l’intérieur de Common l’ordre inverse déjà calculé et l’identification des entrées externes.
  - [ ] Modifier `Compilation/Dynarec.Optimizations.cs` : enrichir ForwardLocals avec l’intersection des états de sortie des prédécesseurs, en réutilisant ControlFlow, sans nouvelle boucle d’exécution ni nouveau helper.
  - [ ] Ajouter temporairement un banc `Native.State.Flow.Tests.cs` pour les diamants, les états divergents, les boucles, les services et les entrées externes ; documenter ses cas et résultats puis le retirer avec son raccordement.
  - [ ] Construire `Current/Release`, vérifier l’état/image des 400 images puis les FPS et inscrire les résultats immédiatement.

- [ ] Modifier aussi Common/Dynarec/Constants/Dynarec.Constants.cs : NativeCodeRevision 1→2 pour identifier les nouveaux codes générés, avant validation.

#### Suivi des valeurs entre blocs — code avant application
```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
@@ -61,6 +61,10 @@
     internal sealed class ControlFlow
     {
         internal int[][] Predecessors { get; }
+        private readonly int[] _reversePostorder;
+        private readonly HashSet<int> _externalEntries;
+        internal ReadOnlySpan<int> ReversePostorder => _reversePostorder.AsSpan(1);
+        internal bool IsExternalEntry(int block) => _externalEntries.Contains(block);
         private readonly int[] _dominatorStart;
         private readonly int[] _dominatorEnd;
 
@@ -74,6 +78,7 @@
             var incoming = new List<int>[nodes];
             for (int i = 0; i < nodes; i++) incoming[i] = [];
             var roots = new HashSet<int>();
+            _externalEntries = roots;
             AddRoot(region.Entry);
             var locations = new HashSet<TranslationLocation> { region.Location };
             foreach (RegionEntry entry in region.Entries)
@@ -128,6 +133,7 @@
                 if (!visited[successor]) { visited[successor] = true; path.Push(successor); }
             }
             if (orderStart != 0) throw Errors.Create(ErrorCode.Graph);
+            _reversePostorder = reversePostorder;
 
             Predecessors = new int[count][];
             for (int i = 0; i < count; i++)
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
@@ -14,7 +14,7 @@
         private readonly record struct Expression(IrOp Op, DataType Type,
             Value A, Value B, Value C, ulong Immediate, ulong High, int Auxiliary);
 
-        private static IrRegion ForwardLocals(IrRegion source, ServiceSet? services)
+        private static IrRegion ForwardLocals(IrRegion source, ServiceSet? services, ControlFlow flow)
         {
             var bitcasts = new Value[source.Types.Length];
             Array.Fill(bitcasts, Value.None);
@@ -23,13 +23,33 @@
             var fieldOverlaps = new int[source.Fields.Length][];
             var rewritten = new IrInstruction[source.Blocks.Length][];
             var removed = new bool[source.Blocks.Length][];
-            for (int b = 0; b < source.Blocks.Length; b++)
+            var exitStates = new Value[source.Blocks.Length][];
+            foreach (int b in flow.ReversePostorder)
             {
                 IrBlock block = source.Blocks[b];
                 IrInstruction[] instructions = block.Instructions.ToArray();
                 var dropped = new bool[instructions.Length];
                 var state = new Value[source.Fields.Length];
                 Array.Fill(state, Value.None);
+                int[] predecessors = flow.Predecessors[b];
+                if (!flow.IsExternalEntry(b) && predecessors.Length != 0)
+                {
+                    bool complete = true;
+                    foreach (int predecessor in predecessors)
+                        if (exitStates[predecessor] is null) { complete = false; break; }
+                    // An unprocessed predecessor is a backedge. Do not infer a fact
+                    // across it; the loop body can still forward facts from its header.
+                    if (complete)
+                    {
+                        exitStates[predecessors[0]].CopyTo(state, 0);
+                        for (int predecessor = 1; predecessor < predecessors.Length; predecessor++)
+                            for (int field = 0; field < state.Length; field++)
+                                if (Resolve(state[field]) != Resolve(exitStates[predecessors[predecessor]][field]))
+                                    state[field] = Value.None;
+                    }
+                }
+                // Only values cross CFG edges. Store elimination remains local,
+                // so externally visible physical state is still published.
                 var stores = new int[source.Fields.Length];
                 Array.Fill(stores, Limits.NoIndex);
                 var expressions = new Dictionary<Expression, Value>();
@@ -130,6 +150,7 @@
                     }
                 }
                 rewritten[b] = instructions; removed[b] = dropped;
+                exitStates[b] = state;
 
                 void Observe(int field)
                 {
@@ -220,7 +241,7 @@
         {
             flow = new ControlFlow(source);
             flow.VerifyValues(source);
-            source = ForwardLocals(source, services);
+            source = ForwardLocals(source, services, flow);
             var facts = new Fact[source.Types.Length];
             bool changed;
             do
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
@@ -7,7 +7,7 @@
     internal static class Limits
     {
         internal const int NoIndex = -1;
-        internal const uint NativeCodeRevision = 1;
+        internal const uint NativeCodeRevision = 2;
         internal const int GuidBytes = 16;
         internal const int FingerprintBytes = 32;
         internal const int AddressBits = 64;
```

#### Banc de conservation d’état sur le graphe
```csharp
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeStateFlowTests
{
    private static uint _serviceValue;
    private static readonly Dynarec.TranslationLocation Root=new(0,0,0,0);
    private sealed class State:SafeHandle
    {
        internal State():base(0,true)=>SetHandle((nint)NativeMemory.AllocZeroed(32));
        public override bool IsInvalid=>handle==0;
        internal uint* Words=>(uint*)handle;
        protected override bool ReleaseHandle(){NativeMemory.Free((void*)handle);return true;}
    }
    private sealed class Frontend(Dynarec.IrRegion region):Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel=>Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity=>region.Identity;
        public int StateBytes=>region.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency dependency)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location,Dynarec.GuestMemory memory)=>region;
    }
    [UnmanagedCallersOnly]
    private static void Change(Dynarec.NativeContext* context)=>((uint*)context->State)[2]=_serviceValue;
    [UnmanagedCallersOnly]
    private static void Preserve(Dynarec.NativeContext* context){ }
    private static Dynarec.IrRegion Region(string shape)
    {
        var b=new Dynarec.RegionBuilder(new(new Guid("06220e03-a405-43c7-8123-8e90dd0fccd5"),1,1,1),Root,32,
            [new(0,0,Dynarec.DataType.I32),new(1,4,Dynarec.DataType.I32),
             new(2,8,Dynarec.DataType.I32),new(3,12,Dynarec.DataType.I32),
             new(4,16,Dynarec.DataType.I32),new(5,10,Dynarec.DataType.I16),
             new(6,8,Dynarec.DataType.F32),new(7,12,Dynarec.DataType.F32)]);
        int entry=b.CreateBlock(),left=b.CreateBlock(),right=b.CreateBlock(),join=b.CreateBlock();
        b.SelectBlock(entry);
        var input=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:0);
        b.Effect(Dynarec.IrOp.StoreState,input,Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
        var condition=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:1);
        b.Branch(condition,left,right);
        b.SelectBlock(left);
        if(shape=="divergent")
            b.Effect(Dynarec.IrOp.StoreState,b.Emit(Dynarec.IrOp.Xor,Dynarec.DataType.I32,input,
                b.Constant(Dynarec.DataType.I32,1)),Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
        if(shape=="partial")
            b.Effect(Dynarec.IrOp.StoreState,b.Constant(Dynarec.DataType.I16,0xA55A),
                Dynarec.Value.None,Dynarec.Value.None,auxiliary:5);
        if(shape is "service" or "preserved")
        {
            b.Call(shape=="service"?0:1,[],null,b.AddExit(Root,[],false),out int site);
            b.SetCallSuccessExit(site,b.AddExit(Root,[],true));
        }
        b.Jump(join);
        b.SelectBlock(right);
        if(shape=="divergent")
            b.Effect(Dynarec.IrOp.StoreState,b.Emit(Dynarec.IrOp.Xor,Dynarec.DataType.I32,input,
                b.Constant(Dynarec.DataType.I32,2)),Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
        b.Jump(join);
        b.SelectBlock(join);
        if(shape=="entry")b.AddEntry(new(1,0,0,0),join);
        if(shape=="loop")
        {
            b.Effect(Dynarec.IrOp.BudgetGuard,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None,
                immediate:1,auxiliary:b.AddExit(Root,[],false));
            var current=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:2);
            var next=b.Emit(Dynarec.IrOp.Add,Dynarec.DataType.I32,current,b.Constant(Dynarec.DataType.I32,1));
            b.Effect(Dynarec.IrOp.StoreState,next,Dynarec.Value.None,Dynarec.Value.None,auxiliary:2);
            var remaining=b.Emit(Dynarec.IrOp.Subtract,Dynarec.DataType.I32,
                b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:4),b.Constant(Dynarec.DataType.I32,1));
            b.Effect(Dynarec.IrOp.StoreState,remaining,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
            int done=b.CreateBlock();b.Branch(remaining,join,done);b.SelectBlock(done);
        }
        if(shape=="bits")
        {
            var value=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.F32,auxiliary:6);
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:7);
        }
        else
        {
            var value=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:2);
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:3);
        }
        b.Exit(Dynarec.ExitReason.Stop,b.AddExit(Root,[],true));
        return b.Finish(entry);
    }
    internal static void Run(string output)
    {
        using var services=new Dynarec.ServiceSet([
            new(0,(nint)(delegate* unmanaged<Dynarec.NativeContext*,void>)&Change,null,[],
                new(Dynarec.FieldSet.Empty,new(false,[2]),Dynarec.MemoryEffects.None,Dynarec.TimingEffects.None,false,false),true),
            new(1,(nint)(delegate* unmanaged<Dynarec.NativeContext*,void>)&Preserve,null,[],
                new(Dynarec.FieldSet.Empty,Dynarec.FieldSet.Empty,Dynarec.MemoryEffects.None,Dynarec.TimingEffects.None,false,false),true)]);
        int cases=0;var rows=new System.Collections.Generic.List<object>();
        foreach(string shape in new[]{"same","divergent","partial","service","preserved","loop","entry","bits"})
        {
            var region=Region(shape);
            var optimized=Dynarec.RegionOptimizer.Optimize(region,services,out _);
            int before=region.Blocks.ToArray().Sum(x=>x.Instructions.ToArray().Count(i=>i.Op==Dynarec.IrOp.LoadState));
            int after=optimized.Blocks.ToArray().Sum(x=>x.Instructions.ToArray().Count(i=>i.Op==Dynarec.IrOp.LoadState));
            if(shape is "same" or "preserved" or "bits" && after>=before)
                throw new Exception("No state forwarding in "+shape);
            using var state=new State();
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(region),
                Dynarec.CreateBackend(),new(16,0),4*1024*1024,true,true);
            var random=new Random(893442);
            for(int i=0;i<256;i++)
            foreach(uint condition in new[]{0U,1U})
            {
                uint input=(uint)random.NextInt64(0,1L<<32);
                if(i==0)input=0;if(i==1)input=uint.MaxValue;if(i==2)input=0x7FA12345;
                state.Words[0]=input;state.Words[1]=condition;state.Words[2]=0xDEADBEEF;
                state.Words[3]=0;state.Words[4]=7;
                _serviceValue=input^0xCAFEBABE;
                var result=runtime.Run(state,32,null,Root,Dynarec.FloatingEnvironment.Default);
                uint expected=shape switch{
                    "divergent"=>input^(condition!=0?1U:2U),
                    "partial" when condition!=0=>(input&0xFFFF)|0xA55A0000,
                    "service" when condition!=0=>_serviceValue,
                    "loop"=>unchecked(input+7),_=>input};
                if(result.Reason!=Dynarec.ExitReason.Stop || state.Words[3]!=expected)
                    throw new Exception($"State flow {shape}/{condition}/{input:X}: {state.Words[3]:X} != {expected:X}");
                cases++;
                if(shape=="entry")
                {
                    state.Words[2]=input^0x84320000;
                    result=runtime.Run(state,32,null,new(1,0,0,0),Dynarec.FloatingEnvironment.Default);
                    if(result.Reason!=Dynarec.ExitReason.Stop || state.Words[3]!=(input^0x84320000))
                        throw new Exception("External entry reused root state");
                    cases++;
                }
            }
            rows.Add(new{shape,LoadsBefore=before,LoadsAfter=after,NativeBytes=NativeMemoryConstantTests.Bytes(runtime)});
        }
        File.WriteAllText(output,JsonSerializer.Serialize(new{Cases=cases,Rows=rows},new JsonSerializerOptions{WriteIndented=true}));
    }
}


```
Le banc prédicats/guards/phis déjà écrit lors du lot précédent est également réutilisé temporairement, sans modifier ses oracles.


Suivi de graphe : build Release réussi, zéro avertissement/erreur. 4 608 cas natifs passent (diamant identique, états divergents, écriture partielle, helper modifiant/préservant, retour de boucle, entrée externe et alias I32/F32). Charges IR : 3→2 pour same/preserved/bits ; restent 3→3 pour divergent/partial/service/entry ; boucle 5→4, avec lecture d’en-tête conservée. Le banc de prédicats réutilisé comporte 8 424 cas dans sa version restaurée et passe entièrement. Ce nombre est celui de l’exécution présente, pas celui d’une extension historique du banc.

400 images Dreamcast exactes après ce changement Common : état `2632BFBB1A784D3F5E27D1A20D8D0F5FCAC84B9184BB144B5FA76AD43D96C824`, image `F2C87C65268374123849236AE7DF41440AF7A88963C27EFA29CEF03E882B1375`. SHA Chips `5D4C91019FAED12CAA7CE918881ED20120D27CB9D9720A973A3A2D94CE66B274`. Le passage suivant est la mesure FPS, sans autre build concurrent.


Suivi de graphe seul : 90,697217 FPS, 2 721 images / 30,0009207 s. Aucun gain global établi face à 90,819312. Ce passage reste provisoire dans le chantier de conservation des valeurs sur le chemin mémoire ; il n’est pas présenté comme la solution au déficit.

### Le tampon SQ interne doit-il traverser la cartographie de RAM invitée ?

Non pour son stockage interne. Sh4ContextLayout place les deux buffers de 32 octets dans les 64 premiers octets du contexte CPU. Le frontend choisit actuellement StoreQueueSpace et Common relit plusieurs niveaux de tables, permissions et limites pour y accéder. L’ancienne cartographie MapP4 et son traitement de frontière confirment un buffer interne circulaire de 64 octets. L’envoi de ces données par PREF reste une interaction CPU→board→Holly, conservée. Le changement concerne uniquement le remplissage du buffer interne.

- [ ] Représenter les tableaux internes par les accès d’état existants.
  - [ ] Modifier `Compilation/Dynarec.IR.cs`, `Compilation/Dynarec.Compiler.cs`, `Compilation/Dynarec.Address.Bits.cs` : LoadState.A / StoreState.B comme index en octets facultatif ; Immediate comme étendue du tableau ; preuve statique des bornes à partir des bits connus existants, sans nouveau contrôle à l’exécution.
  - [ ] Modifier `Compilation/Dynarec.Optimizations.cs` : lectures et écritures indexées prises en compte sur toute leur étendue, sans éliminer deux écritures à indices différents ; garder les règles de snapshots existantes.
  - [ ] Modifier `Compilation/Dynarec.Intel.cs` et `Constants/Dynarec.Intel.Constants.cs` : réutiliser Load/Store/SseMemory avec index facultatif, encodage SIB et REX.X ; les formes fixes restent identiques.
  - [ ] Modifier les émetteurs x64, x86 et ARM64 `Services/Compilation/Dynarec.*.cs` : accès indexés pour tous les types d’état I8/I16/I32/I64/F32/F64/V128, sans callback ni nouvelle API de lot.
  - [ ] Modifier `Constants/Dynarec.Constants.cs` : NativeCodeRevision 3 pour le contrat d’état indexé.
  - [ ] Modifier SH4 `Sh4.Compilation.Builder.cs`, `Sh4.Compilation.Memory.cs`, `Sh4.Compilation.Constants.cs` : stockage SQ aligné directement dans le tableau d’état ; deux mots de 32 bits pour une écriture 64 bits, avec rebouclage dans 64 octets ; route générale conservée pour les autres cas ; révision frontend 18.
  - [ ] Ajouter temporairement `Native.State.Indexed.Tests.cs` au banc existant : types, bornes refusées, indices masqués, deux écritures distinctes, alias fixes et encodage Intel ; réutiliser les contrôles de graphe et les tests mémoire/flottants préexistants, puis transcrire et supprimer les nouveaux instruments.
  - [ ] Construire `Current/Release`, contrôler 400 images puis les FPS et inscrire les résultats à réception.

Le contrat reste générique : tableau borné dans l’état possédé par l’unité, sans référence à SH-4, SQ, Dreamcast ou une adresse de bus dans Common. Un index dont les bornes ne sont pas prouvées est refusé à la compilation. L’état reste protégé par la durée de vie du SafeHandle déjà emprunté par Run. Aucun mapping RAM ou contrôle MMIO n’est supprimé.

#### État indexé : contrat, optimisation et adressage Intel — avant application
```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.IR.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.IR.cs
@@ -20,6 +20,8 @@
     // Every cycle in the IR control-flow graph must cross a BudgetGuard.
     // Memory operations use Immediate as the fault-map index and High as
     // the success-map index. The latter can contain the load result.
+    // LoadState.A / StoreState.B may be a byte index into a bounded state span.
+    // Immediate is then the span length; the verifier proves every access in bounds.
     internal readonly record struct IrInstruction(
         IrOp Op, Value Result, Value A, Value B, Value C,
         ulong Immediate = 0, ulong High = 0, int Auxiliary = 0);
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Address.Bits.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Address.Bits.cs
@@ -24,6 +24,7 @@
         }
 
         internal bool Zero(Value value, ulong mask) => (Get(value).Zero & mask) == mask;
+        internal ulong Maximum(Value value) => ~Get(value).Zero;
 
         internal bool Slice(Value value, int shift, out int index)
         {
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Compiler.cs
@@ -210,6 +210,15 @@
 
         private static void VerifyOperations(IrRegion region)
         {
+            AddressBits? stateBits = null;
+            void StateIndex(Value index, StateField field, ulong span)
+            {
+                Require(!index.IsNone && index.Type == DataType.I32 &&
+                    (uint)index.Id < (uint)region.Types.Length && region.Types[index.Id] == index.Type);
+                Require(span >= (ulong)Bytes(field.Type) &&
+                    span <= (ulong)(region.StateBytes - field.Offset) &&
+                    (stateBits ??= new AddressBits(region)).Maximum(index) <= span - (ulong)Bytes(field.Type));
+            }
             for (int field = 0; field < region.Fields.Length; field++)
             {
                 Require(region.Fields[field].Id == field);
@@ -277,12 +286,14 @@
                         case IrOp.LoadState:
                             Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                             Require(!r.IsNone && r.Type == region.Fields[instruction.Auxiliary].Type &&
-                                a.IsNone && b.IsNone && c.IsNone);
+                                b.IsNone && c.IsNone);
+                            if (!a.IsNone) StateIndex(a, region.Fields[instruction.Auxiliary], instruction.Immediate);
                             break;
                         case IrOp.StoreState:
                             Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                             Require(r.IsNone && !a.IsNone && a.Type == region.Fields[instruction.Auxiliary].Type &&
-                                b.IsNone && c.IsNone);
+                                c.IsNone);
+                            if (!b.IsNone) StateIndex(b, region.Fields[instruction.Auxiliary], instruction.Immediate);
                             break;
                         case IrOp.LoadMemory:
                         case IrOp.StoreMemory:
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Optimizations.cs
@@ -21,6 +21,7 @@
             var aliases = new Value[source.Types.Length];
             for (int i = 0; i < aliases.Length; i++) aliases[i] = new(i, source.Types[i]);
             var fieldOverlaps = new int[source.Fields.Length][];
+            var spanOverlaps = new Dictionary<(int Field, int Bytes), int[]>();
             var rewritten = new IrInstruction[source.Blocks.Length][];
             var removed = new bool[source.Blocks.Length][];
             var exitStates = new Value[source.Blocks.Length][];
@@ -58,7 +59,7 @@
                     IrInstruction instruction = instructions[i];
                     instruction = instruction with
                     { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) };
-                    if (instruction.Op == IrOp.LoadState)
+                    if (instruction.Op == IrOp.LoadState && instruction.A.IsNone)
                     {
                         int field = instruction.Auxiliary;
                         if (!state[field].IsNone) Alias(state[field]);
@@ -81,12 +82,22 @@
                             state[field] = instruction.Result;
                         }
                     }
-                    else if (instruction.Op == IrOp.StoreState)
+                    else if (instruction.Op == IrOp.LoadState)
+                    {
+                        foreach (int field in SpanFields(instruction.Auxiliary, checked((int)instruction.Immediate)))
+                            stores[field] = Limits.NoIndex;
+                    }
+                    else if (instruction.Op == IrOp.StoreState && instruction.B.IsNone)
                     {
                         int field = instruction.Auxiliary;
                         if (stores[field] >= 0) dropped[stores[field]] = true;
                         Invalidate(field);
                         state[field] = instruction.A; stores[field] = i;
+                    }
+                    else if (instruction.Op == IrOp.StoreState)
+                    {
+                        foreach (int field in SpanFields(instruction.Auxiliary, checked((int)instruction.Immediate)))
+                        { state[field] = Value.None; stores[field] = Limits.NoIndex; }
                     }
                     else if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                     {
@@ -214,6 +225,20 @@
                 return value;
             }
 
+            int[] SpanFields(int field, int bytes)
+            {
+                if (spanOverlaps.TryGetValue((field, bytes), out int[]? cached)) return cached;
+                var matches = new List<int>();
+                int start = source.Fields[field].Offset;
+                for (int candidate = 0; candidate < source.Fields.Length; candidate++)
+                {
+                    StateField other = source.Fields[candidate];
+                    if (other.Offset < (long)start + bytes && start < (long)other.Offset + Bytes(other.Type))
+                        matches.Add(candidate);
+                }
+                return spanOverlaps[(field, bytes)] = matches.ToArray();
+            }
+
             int[] OverlappingFields(int field)
             {
                 if (fieldOverlaps[field] is { } cached) return cached;
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Intel.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Intel.cs
@@ -44,16 +44,16 @@
             => SseRegister(SsePrefix(type), type == DataType.V128
                 ? IntelEncoding.VectorLoad : IntelEncoding.ScalarLoad, destination, source);
 
-        internal void SseMemory(DataType type, bool load, int vector, int address, int displacement)
+        internal void SseMemory(DataType type, bool load, int vector, int address, int displacement, int index = Limits.NoIndex)
         {
             Register(vector); Register(address);
             Code.Byte(type == DataType.V128 ? IntelEncoding.SseUnalignedPrefix : SsePrefix(type));
-            Prefix(false, vector, address);
+            Prefix(false, vector, address, index: index);
             Code.Byte(IntelEncoding.Escape);
             Code.Byte(type == DataType.V128
                 ? (load ? IntelEncoding.VectorLoad : IntelEncoding.VectorStore)
                 : (load ? IntelEncoding.ScalarLoad : IntelEncoding.ScalarStore));
-            MemoryOperand(vector, address, displacement);
+            MemoryOperand(vector, address, displacement, index);
         }
 
         internal void SseLiteral(DataType type, int vector, int label)
@@ -294,7 +294,7 @@
             => RegisterInstruction(IntelEncoding.Test, right, left, wide);
 
         internal void Load(int destination, int address, int displacement,
-            int bytes, bool signed, bool wide)
+            int bytes, bool signed, bool wide, int index = Limits.NoIndex)
         {
             Register(destination);
             Register(address);
@@ -305,7 +305,7 @@
             // A 32-bit MOV zero-extends its result on x64. REX.W here would
             // incorrectly turn an unsigned dword load into an eight-byte read.
             bool rexWide = wide && (bytes != sizeof(int) || signed);
-            Prefix(rexWide, destination, address);
+            Prefix(rexWide, destination, address, index: index);
             if (extend)
             {
                 Code.Byte(IntelEncoding.Escape);
@@ -318,10 +318,10 @@
                 Code.Byte(bytes == sizeof(int) && signed && wide
                     ? IntelEncoding.SignExtendDword : IntelEncoding.Load);
             }
-            MemoryOperand(destination, address, displacement);
-        }
-
-        internal void Store(int source, int address, int displacement, int bytes)
+            MemoryOperand(destination, address, displacement, index);
+        }
+
+        internal void Store(int source, int address, int displacement, int bytes, int index = Limits.NoIndex)
         {
             Register(source);
             Register(address);
@@ -331,9 +331,9 @@
             if (!_x64 && bytes == 1 && source >= IntelEncoding.StackAddress)
                 throw Errors.Create(ErrorCode.Code);
             if (bytes == sizeof(short)) Code.Byte(IntelEncoding.Operand16);
-            Prefix(wide, source, address, bytes == 1 && source >= IntelEncoding.StackAddress);
+            Prefix(wide, source, address, bytes == 1 && source >= IntelEncoding.StackAddress, index);
             Code.Byte(bytes == 1 ? IntelEncoding.StoreByte : IntelEncoding.Store);
-            MemoryOperand(source, address, displacement);
+            MemoryOperand(source, address, displacement, index);
         }
 
         internal void ArithmeticImmediate(IrOp operation, int destination,
@@ -518,24 +518,34 @@
                 (Low(reg) << IntelEncoding.RegFieldShift) | Low(rm)));
         }
 
-        private void MemoryOperand(int reg, int address, int displacement)
-        {
+        private void MemoryOperand(int reg, int address, int displacement, int index = Limits.NoIndex)
+        {
+            if (index >= 0)
+            {
+                Register(index);
+                if (index == IntelEncoding.StackAddress) throw Errors.Create(ErrorCode.Code);
+            }
             int rm = Low(address);
             byte mode = displacement == 0 && rm != IntelEncoding.FrameAddress
                 ? (byte)0 : displacement >= sbyte.MinValue && displacement <= sbyte.MaxValue
                     ? IntelEncoding.ModDisp8 : IntelEncoding.ModDisp32;
-            Code.Byte((byte)(mode | (Low(reg) << IntelEncoding.RegFieldShift) | rm));
-            if (rm == IntelEncoding.StackAddress) Code.Byte(IntelEncoding.StackIndex);
+            bool indexed = index >= 0 || rm == IntelEncoding.StackAddress;
+            Code.Byte((byte)(mode | (Low(reg) << IntelEncoding.RegFieldShift) |
+                (indexed ? IntelEncoding.StackAddress : rm)));
+            if (indexed)
+                Code.Byte((byte)(((index >= 0 ? Low(index) : IntelEncoding.StackAddress) <<
+                    IntelEncoding.RegFieldShift) | rm));
             if (mode == IntelEncoding.ModDisp8) Code.Byte(unchecked((byte)displacement));
             else if (mode == IntelEncoding.ModDisp32) Code.UInt32(unchecked((uint)displacement));
         }
 
-        private void Prefix(bool wide, int reg, int rm, bool force = false)
+        private void Prefix(bool wide, int reg, int rm, bool force = false, int index = Limits.NoIndex)
         {
             if (!_x64) return;
             byte rex = (byte)(IntelEncoding.Rex |
                 (wide ? IntelEncoding.RexW : 0) |
                 (reg >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexR : 0) |
+                (index >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexX : 0) |
                 (rm >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexB : 0));
             if (force || rex != IntelEncoding.Rex) Code.Byte(rex);
         }
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Intel.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Intel.Constants.cs
@@ -29,6 +29,7 @@
         internal const byte Rex = 0x40;
         internal const byte RexW = 0x08;
         internal const byte RexR = 0x04;
+        internal const byte RexX = 0x02;
         internal const byte RexB = 0x01;
         internal const byte Escape = 0x0F;
         internal const byte Operand16 = 0x66;
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
@@ -7,7 +7,7 @@
     internal static class Limits
     {
         internal const int NoIndex = -1;
-        internal const uint NativeCodeRevision = 2;
+        internal const uint NativeCodeRevision = 3;
         internal const int GuidBytes = 16;
         internal const int FingerprintBytes = 32;
         internal const int AddressBits = 64;
```

#### État indexé : trois backends — avant application
```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
@@ -199,7 +199,8 @@
                 if (!Integer(instruction.A.Type)) return false;
                 StateField field = _region.Fields[instruction.Auxiliary];
                 int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
-                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
+                int index = instruction.B.IsNone ? Limits.NoIndex : ReadInteger(instruction.B, IntelRegisters.Count);
+                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type), index);
                 return true;
             }
             if (result.IsNone || !Integer(result.Type)) return false;
@@ -214,7 +215,8 @@
                 case IrOp.LoadState:
                     StateField field = _region.Fields[instruction.Auxiliary];
                     _assembler.Load(target, _layout.State, field.Offset,
-                        Bytes(field.Type), false, Wide(result));
+                        Bytes(field.Type), false, Wide(result),
+                        instruction.A.IsNone ? Limits.NoIndex : ReadInteger(instruction.A, IntelRegisters.Count));
                     WriteInteger(result, target, false);
                     return true;
                 case IrOp.Copy:
@@ -989,7 +991,8 @@
             {
                 int source = Read(instruction.A, IntelEncoding.VectorScratch);
                 _assembler.SseMemory(instruction.A.Type, false, source, _layout.State,
-                    _region.Fields[instruction.Auxiliary].Offset);
+                    _region.Fields[instruction.Auxiliary].Offset,
+                    instruction.B.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.B, IntelRegisters.Count));
                 return true;
             }
             Value result = instruction.Result;
@@ -1003,7 +1006,8 @@
                     return true;
                 case IrOp.LoadState:
                     _assembler.SseMemory(result.Type, true, destination, _layout.State,
-                        _region.Fields[instruction.Auxiliary].Offset);
+                        _region.Fields[instruction.Auxiliary].Offset,
+                        instruction.A.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.A, IntelRegisters.Count));
                     Write(result, destination);
                     return true;
                 case IrOp.Select:
--- src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
@@ -152,7 +152,8 @@
             {
                 StateField field = _region.Fields[instruction.Auxiliary];
                 Read(instruction.A, 0);
-                _assembler.SseMemory(DataType.F64, false, 0, _layout.State, field.Offset);
+                _assembler.SseMemory(DataType.F64, false, 0, _layout.State, field.Offset,
+                    instruction.B.IsNone ? Limits.NoIndex : _read32(instruction.B, IntelRegisters.Count));
                 return true;
             }
             if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned && instruction.A.Type == DataType.I64)
@@ -167,7 +168,8 @@
                     Read(instruction.A, 0); Write(instruction.Result, 0); return true;
                 case IrOp.LoadState:
                     StateField field = _region.Fields[instruction.Auxiliary];
-                    _assembler.SseMemory(DataType.F64, true, 0, _layout.State, field.Offset);
+                    _assembler.SseMemory(DataType.F64, true, 0, _layout.State, field.Offset,
+                        instruction.A.IsNone ? Limits.NoIndex : _read32(instruction.A, IntelRegisters.Count));
                     Write(instruction.Result, 0); return true;
                 case IrOp.ZeroExtend: case IrOp.SignExtend:
                     if (instruction.A.Type == DataType.I64)
@@ -408,7 +410,8 @@
                 if (!Integer(instruction.A.Type)) return false;
                 StateField field = _region.Fields[instruction.Auxiliary];
                 int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
-                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
+                int index = instruction.B.IsNone ? Limits.NoIndex : ReadInteger(instruction.B, IntelRegisters.Count);
+                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type), index);
                 return true;
             }
             if (result.IsNone || !Integer(result.Type)) return false;
@@ -423,7 +426,8 @@
                 case IrOp.LoadState:
                     StateField field = _region.Fields[instruction.Auxiliary];
                     _assembler.Load(target, _layout.State, field.Offset,
-                        Bytes(field.Type), false, Wide(result));
+                        Bytes(field.Type), false, Wide(result),
+                        instruction.A.IsNone ? Limits.NoIndex : ReadInteger(instruction.A, IntelRegisters.Count));
                     WriteInteger(result, target, false);
                     return true;
                 case IrOp.Copy:
@@ -696,7 +700,8 @@
             {
                 int source = Read(instruction.A, IntelEncoding.VectorScratch);
                 _assembler.SseMemory(instruction.A.Type, false, source, _layout.State,
-                    _region.Fields[instruction.Auxiliary].Offset);
+                    _region.Fields[instruction.Auxiliary].Offset,
+                    instruction.B.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.B, IntelRegisters.Count));
                 return true;
             }
             Value result = instruction.Result;
@@ -710,7 +715,8 @@
                     return true;
                 case IrOp.LoadState:
                     _assembler.SseMemory(result.Type, true, destination, _layout.State,
-                        _region.Fields[instruction.Auxiliary].Offset);
+                        _region.Fields[instruction.Auxiliary].Offset,
+                        instruction.A.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.A, IntelRegisters.Count));
                     Write(result, destination);
                     return true;
                 case IrOp.Select:
--- src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
@@ -598,6 +598,14 @@
                 _assembler.Store(target, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
         }
 
+        internal int StateAddress(Value byteIndex)
+        {
+            if (byteIndex.IsNone) return _layout.State;
+            int index = ReadInteger(byteIndex, ArmEncoding.SecondScratch);
+            _assembler.Arithmetic(IrOp.Add, ArmEncoding.ThirdScratch, _layout.State, index, true);
+            return ArmEncoding.ThirdScratch;
+        }
+
         internal bool TryEmit(IrInstruction instruction)
         {
             if (_branchComparisons.Folded(instruction.Result)) return true;
@@ -613,7 +621,7 @@
                 if (!Integer(instruction.A.Type)) return false;
                 StateField field = _region.Fields[instruction.Auxiliary];
                 int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
-                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type));
+                _assembler.Store(source, StateAddress(instruction.B), field.Offset, Bytes(field.Type));
                 return true;
             }
             if (instruction.Result.IsNone || !Integer(instruction.Result.Type)) return false;
@@ -630,7 +638,7 @@
             if (instruction.Op == IrOp.LoadState)
             {
                 StateField field = _region.Fields[instruction.Auxiliary];
-                _assembler.Load(target, _layout.State, field.Offset, Bytes(field.Type), false, Wide(result));
+                _assembler.Load(target, StateAddress(instruction.A), field.Offset, Bytes(field.Type), false, Wide(result));
                 WriteInteger(result, target);
                 return true;
             }
@@ -1118,7 +1126,8 @@
             {
                 if (!Vector(instruction.A.Type)) return false;
                 StateField field = _region.Fields[instruction.Auxiliary];
-                _assembler.VectorMemory(field.Type, false, Read(instruction.A, 0), _layout.State, field.Offset);
+                int source = Read(instruction.A, 0);
+                _assembler.VectorMemory(field.Type, false, source, _values.StateAddress(instruction.B), field.Offset);
                 return true;
             }
             if (instruction.Result.IsNone || !Vector(instruction.Result.Type)) return false;
@@ -1131,7 +1140,7 @@
                     Write(result, Read(instruction.A, target)); return true;
                 case IrOp.LoadState:
                     StateField field = _region.Fields[instruction.Auxiliary];
-                    _assembler.VectorMemory(field.Type, true, target, _layout.State, field.Offset);
+                    _assembler.VectorMemory(field.Type, true, target, _values.StateAddress(instruction.A), field.Offset);
                     Write(result, target); return true;
                 case IrOp.Select:
                     int condition = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
```

#### Remplissage SQ dans l’état propriétaire — avant application
```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
@@ -152,9 +152,10 @@
     }
     private Dynarec.Value LoadState(int offset, Dynarec.DataType type)
         => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));
-    private void StoreState(int offset, Dynarec.Value value)
-        => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
-            auxiliary: Field(offset, value.Type));
+    private void StoreState(int offset, Dynarec.Value value,
+        Dynarec.Value? byteIndex = null, int spanBytes = 0)
+        => _b.Effect(Dynarec.IrOp.StoreState, value, byteIndex ?? Dynarec.Value.None, Dynarec.Value.None,
+            immediate: checked((ulong)spanBytes), auxiliary: Field(offset, value.Type));
     private Dynarec.Value Constant(uint value) => _b.Constant(Dynarec.DataType.I32, value);
     private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
     private Dynarec.Value EmitUnary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Memory.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Memory.cs
@@ -56,11 +56,18 @@
                 Dynarec.Value queue = Binary(Dynarec.IrOp.Equal,
                     Binary(Dynarec.IrOp.ShiftRight, address, U(Sh4CompilationConstants.StoreQueueRegionShift)),
                     U(Sh4CompilationConstants.StoreQueueRegion));
+                // Store queues are CPU-owned state, not an external memory mapping.
+                // Keep unaligned accesses on the established memory path.
+                queue = Binary(Dynarec.IrOp.And, queue, Zero(And(address, sizeof(uint) - 1)));
                 BeginIf(queue);
-                Dynarec.Value queueAddress = Or(And(address, Sh4CompilationConstants.StoreQueueOffsetMask),
-                    U(Sh4CompilationConstants.StoreQueueBase));
-                WriteNativeMemory(Extend(queueAddress, false), value,
-                    access with { Space = Sh4CompilationConstants.StoreQueueSpace });
+                const uint wordMask = Sh4CompilationConstants.StoreQueueOffsetMask & ~(sizeof(uint) - 1u);
+                Dynarec.Value queueOffset = And(address, wordMask);
+                StoreState((int)Sh4ContextLayout.StoreQueueBuffer,
+                    bytes == sizeof(ulong) ? Low(value) : value,
+                    queueOffset, Sh4ContextLayout.StoreQueueSize * 2);
+                if (bytes == sizeof(ulong))
+                    StoreState((int)Sh4ContextLayout.StoreQueueBuffer, High(value),
+                        And(Add(queueOffset, U(sizeof(uint))), wordMask), Sh4ContextLayout.StoreQueueSize * 2);
                 EndIf();
                 BeginIf(Zero(queue));
                 WriteNativeMemory(wideAddress, value, access);
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 17, StateRevision = 3, HelperRevision = 9;
+    internal const ulong FrontendRevision = 18, StateRevision = 3, HelperRevision = 9;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;
```

#### Banc état indexé et routes SQ
```csharp
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text.Json;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeStateIndexedTests
{
    private static int _callbacks;
    private static readonly Dynarec.TranslationLocation Root=new(0,0,0,0);
    private sealed class State:SafeHandle
    {
        internal State():base(0,true)=>SetHandle((nint)NativeMemory.AllocZeroed(512));
        public override bool IsInvalid=>handle==0;
        internal byte* Pointer=>(byte*)handle;
        internal Span<byte> Bytes=>new(Pointer,512);
        protected override bool ReleaseHandle(){NativeMemory.Free((void*)handle);return true;}
    }
    private sealed class Frontend(Dynarec.IrRegion region):Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel=>Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity=>region.Identity;
        public int StateBytes=>region.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency dependency)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location,Dynarec.GuestMemory memory)=>region;
    }
    private static Dynarec.IrRegion Region(Dynarec.DataType type,bool bounded=true)
    {
        int bytes=Dynarec.Bytes(type);
        var b=new Dynarec.RegionBuilder(new(new Guid("972180e7-a893-4594-8e65-3d3256d5f652"),1,1,1),Root,512,
            [new(0,32,type),new(1,0,Dynarec.DataType.I32),new(2,128,type),new(3,144,type),
             new(4,160,type),new(5,192,type)]);
        int entry=b.CreateBlock();b.SelectBlock(entry);
        var raw=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:1);
        var mask=b.Constant(Dynarec.DataType.I32,(uint)(64-bytes));
        var index=bounded?b.Emit(Dynarec.IrOp.And,Dynarec.DataType.I32,raw,mask):raw;
        var second=b.Emit(Dynarec.IrOp.And,Dynarec.DataType.I32,
            b.Emit(Dynarec.IrOp.Xor,Dynarec.DataType.I32,index,b.Constant(Dynarec.DataType.I32,(uint)bytes)),mask);
        b.Emit(Dynarec.IrOp.LoadState,type,auxiliary:0); // A fixed fact must be invalidated by an indexed write.
        var firstValue=b.Emit(Dynarec.IrOp.LoadState,type,auxiliary:2);
        var secondValue=b.Emit(Dynarec.IrOp.LoadState,type,auxiliary:3);
        b.Effect(Dynarec.IrOp.StoreState,firstValue,index,Dynarec.Value.None,immediate:64,auxiliary:0);
        b.Effect(Dynarec.IrOp.StoreState,secondValue,second,Dynarec.Value.None,immediate:64,auxiliary:0);
        var loaded=b.Emit(Dynarec.IrOp.LoadState,type,index,immediate:64,auxiliary:0);
        b.Effect(Dynarec.IrOp.StoreState,loaded,Dynarec.Value.None,Dynarec.Value.None,auxiliary:4);
        var fixedValue=b.Emit(Dynarec.IrOp.LoadState,type,auxiliary:0);
        b.Effect(Dynarec.IrOp.StoreState,fixedValue,Dynarec.Value.None,Dynarec.Value.None,auxiliary:5);
        b.Exit(Dynarec.ExitReason.Stop,b.AddExit(Root,[],true));
        return b.Finish(entry);
    }
    private static int EmitForeign(Dynarec.IrRegion source,bool arm)
    {
        using var services=new Dynarec.ServiceSet([]);
        var region=Dynarec.RegionOptimizer.Optimize(source,services,out var flow);
        var target=new Dynarec.HostTarget(arm?Dynarec.HostArchitecture.Arm64:Dynarec.HostArchitecture.X86,
            arm?Dynarec.HostSystem.Linux:Dynarec.HostSystem.Windows);
        var layout=new Dynarec.HostLayout(target,false,true,timingModel:Dynarec.ExecutionTimingModel.GuestCounter);
        var allocation=new Dynarec.RegisterAllocation(region,flow,
            arm?Dynarec.AbiRegisters.Arm64Values:Dynarec.AbiRegisters.X86Values,
            arm?Dynarec.AbiRegisters.Arm64Vectors:Dynarec.AbiRegisters.X86Vectors,
            layout.ReservedGeneral,layout.ReservedVector,general64:arm);
        var preservation=new Dynarec.CallPreservation(region,allocation,layout.Abi);
        if(arm)
        {
            var a=new Dynarec.ArmAssembler();
            var v=new Dynarec.ArmValueEmitter(region,layout,allocation,a);
            var f=new Dynarec.ArmFloatingEmitter(region,layout,v,preservation.CopyScratchOffset);
            foreach(var block in region.Blocks)
                foreach(var instruction in block.Instructions)
                    if(!v.TryEmit(instruction)&&!f.TryEmit(instruction))throw new Exception("ARM64 indexed emission");
            f.EmitLiterals();return a.Finish().Length;
        }
        else
        {
            var a=new Dynarec.IntelAssembler(false);
            var v=new Dynarec.X86ValueEmitter(region,layout,allocation,a,preservation.CopyScratchOffset);
            var f=new Dynarec.X86FloatingEmitter(region,layout,v,preservation.CopyScratchOffset);
            foreach(var block in region.Blocks)
                foreach(var instruction in block.Instructions)
                    if(!v.TryEmit(instruction)&&!f.TryEmit(instruction))throw new Exception("x86 indexed emission");
            f.EmitLiterals();return a.Code.Finish().Length;
        }
    }
    private static void IntelEncoding()
    {
        var a=new Dynarec.IntelAssembler(true);
        a.Load(0,14,4,8,false,true,12);
        if(!a.Code.Finish().SequenceEqual(new byte[]{0x4B,0x8B,0x44,0x26,0x04}))
            throw new Exception("REX.X indexed load encoding");
        var b=new Dynarec.IntelAssembler(false);
        b.Load(0,6,4,4,false,false,3);
        if(!b.Code.Finish().SequenceEqual(new byte[]{0x8B,0x44,0x1E,0x04}))
            throw new Exception("x86 SIB indexed load encoding");
    }
    [UnmanagedCallersOnly(CallConvs=[typeof(CallConvCdecl)])]
    private static void Write32(Dynarec.NativeContext* context,ulong address,uint data)
        => WriteQueue(context,address,data,4);
    [UnmanagedCallersOnly(CallConvs=[typeof(CallConvCdecl)])]
    private static void Write64(Dynarec.NativeContext* context,ulong address,ulong data)
        => WriteQueue(context,address,data,8);
    private static void WriteQueue(Dynarec.NativeContext* context,ulong address,ulong data,int bytes)
    {
        _callbacks++;
        byte* state=(byte*)context->State;
        for(int i=0;i<bytes;i++)state[(int)((address+(uint)i)&63)]=(byte)(data>>(i*8));
        *(uint*)(state+Sh4ContextLayout.Pc)=0x8C000002;
    }
    private static int Sh4Queues()
    {
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        using var actual=(Dynarec.ServiceSet)typeof(Sh4PortableFrontend).GetMethod("CreateServices",
            BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,null)!;
        var definitions=new Dynarec.ServiceDefinition[actual.Count];
        for(int i=0;i<definitions.Length;i++)definitions[i]=actual.Get(i);
        foreach(int width in new[]{4,8})
        {
            int id=(int)(width==4?Sh4CompilationConstants.Helper.Write32:Sh4CompilationConstants.Helper.Write64);
            var old=definitions[id];
            definitions[id]=new(id,width==4
                ?(nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*,ulong,uint,void>)&Write32
                :(nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*,ulong,ulong,void>)&Write64,
                old.Result,old.Parameters,old.Effects,old.WithContext);
        }
        using var services=new Dynarec.ServiceSet(definitions);
        int cases=0;
        foreach(int width in new[]{4,8})
        foreach(bool mmu in new[]{false,true})
        {
            var key=new Dynarec.TranslationLocation(0x8C000000,mmu?Sh4CompilationConstants.MmuMode:0,0,0);
            var op=new Sh4ShilOpcode{Operation=Sh4ShilOperation.shop_writem,Size=(uint)width,
                Source1=new(Sh4Register.reg_r0),
                Source2=new(width==4?Sh4Register.reg_fr_0:Sh4Register.regv_dr_0)};
            var block=new Sh4RuntimeBlockInfo{VirtualAddress=0x8C000000};
            block.Opcodes.Add(op);
            var emitter=new Sh4PortableEmitter(key,block,0x1234,key);
            typeof(Sh4PortableEmitter).GetField("_operationIndex",hidden)!.SetValue(emitter,0);
            var b=(Dynarec.RegionBuilder)typeof(Sh4PortableEmitter).GetField("_b",hidden)!.GetValue(emitter)!;
            if(!(bool)typeof(Sh4PortableEmitter).GetMethod("TryEmitMemory",hidden)!.Invoke(emitter,[op])!)
                throw new Exception("SH4 queue not translated");
            b.Exit(Dynarec.ExitReason.Stop,b.AddExit(key,[],true));
            var region=b.Finish(0);
            using var state=new State();
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(Sh4CompilationConstants.VirtualSpace,32,12)]);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(region),
                Dynarec.CreateBackend(),new(32,1),4*1024*1024,true,true);
            for(int offset=0;offset<64;offset++)
            {
                state.Bytes.Fill(0xA5);
                *(uint*)(state.Pointer+Sh4ContextLayout.GeneralRegisters)=0xE0000000U+(uint)offset;
                const ulong data=0xFC8432A175339F08UL;
                *(ulong*)(state.Pointer+Sh4ContextLayout.FloatingRegisters)=data;
                var expected=state.Bytes.ToArray();
                for(int i=0;i<width;i++)expected[(offset+i)&63]=(byte)(data>>(i*8));
                bool direct=!mmu&&(offset&3)==0;
                if(!direct)BitConverter.GetBytes(0x8C000002U).CopyTo(expected,(int)Sh4ContextLayout.Pc);
                _callbacks=0;
                var result=runtime.Run(state,512,null,key,Dynarec.FloatingEnvironment.Default);
                if(result.Reason!=Dynarec.ExitReason.Stop||_callbacks!=(direct?0:1)||!state.Bytes.SequenceEqual(expected))
                    throw new Exception($"SH4 queue {width}/{mmu}/{offset}: {result.Reason}, callbacks={_callbacks}");
                cases++;
            }
        }
        return cases;
    }
    internal static void Run(string output)
    {
        IntelEncoding();
        int cases=0,rejected=0;
        var rows=new System.Collections.Generic.List<object>();
        foreach(var type in Enum.GetValues<Dynarec.DataType>())
        {
            int bytes=Dynarec.Bytes(type);
            try{Region(type,false);throw new Exception("Unbounded state access accepted");}
            catch(Dynarec.DynarecException error)when(error.Code==Dynarec.ErrorCode.Graph){rejected++;}
            var region=Region(type);
            int x86Bytes=EmitForeign(region,false),armBytes=EmitForeign(region,true);
            using var state=new State();
            using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);
            using var services=new Dynarec.ServiceSet([]);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(region),
                Dynarec.CreateBackend(),new(16,0),4*1024*1024,true,true);
            var random=new Random(934431);
            for(int i=0;i<256;i++)
            {
                state.Bytes.Fill(0xAA);
                uint input=(uint)random.NextInt64(0,1L<<32);
                if(i<64)input=(uint)i;
                *(uint*)state.Pointer=input;
                random.NextBytes(state.Bytes.Slice(128,bytes));
                random.NextBytes(state.Bytes.Slice(144,bytes));
                if(type==Dynarec.DataType.F32&&i==0)*(uint*)(state.Pointer+128)=0x7FA12345;
                if(type==Dynarec.DataType.F64&&i==0)*(ulong*)(state.Pointer+128)=0x7FF0123456789ABCUL;
                var expected=state.Bytes.ToArray();
                int index=(int)(input&(uint)(64-bytes));
                state.Bytes.Slice(128,bytes).CopyTo(expected.AsSpan(32+index,bytes));
                state.Bytes.Slice(144,bytes).CopyTo(expected.AsSpan(32+(index^bytes),bytes));
                state.Bytes.Slice(128,bytes).CopyTo(expected.AsSpan(160,bytes));
                expected.AsSpan(32,bytes).CopyTo(expected.AsSpan(192,bytes));
                var result=runtime.Run(state,512,null,Root,Dynarec.FloatingEnvironment.Default);
                if(result.Reason!=Dynarec.ExitReason.Stop||!state.Bytes.SequenceEqual(expected))
                    throw new Exception($"Indexed state {type}/{i}/{index}");
                cases++;
            }
            rows.Add(new{Type=type.ToString(),NativeBytes=NativeMemoryConstantTests.Bytes(runtime),
                X86EmissionBytes=x86Bytes,Arm64EmissionBytes=armBytes});
        }
        int queues=Sh4Queues();
        File.WriteAllText(output,JsonSerializer.Serialize(new{Cases=cases,RejectedUnbounded=rejected,
            Sh4QueueCases=queues,IntelSibAndRexX=true,Rows=rows},new JsonSerializerOptions{WriteIndented=true}));
    }
}


```


État indexé : build Release réussi, zéro avertissement/erreur. 1 792 cas natifs x64 passent sur I8/I16/I32/I64/F32/F64/V128, dont deux écritures à indices distincts, lecture indexée, alias fixe et motifs NaN. Sept indices non bornés sont refusés à la compilation. L’émission des sept types a également été exercée via les vrais émetteurs x86 et ARM64, sans exécuter ces architectures étrangères sur l’hôte x64. Deux encodages Intel indépendants SIB/REX.X sont vérifiés octet par octet. 256 cas du vrai frontend SQ passent (32/64 bits, 64 offsets, MMU activée/désactivée) avec callbacks remplacés par des stubs pour contrôler la route et le rebouclage ; cela ne constitue pas un test fonctionnel de traduction MMU.

Les 4 608 cas de graphe et les 8 424 cas de prédicats passent encore. Le banc préexistant confirme aussi 20 cas mémoire, 10 flottants et 4 096 publications FPSCR. Tailles d’émission x86 / ARM64, hors cadre runtime : I8 92/104, I16 98/104, I32 86/104, I64 130/104, F32/F64/V128 90/88 octets.

400 images Dreamcast exactes après le raccordement SQ : mêmes empreintes état/image complètes que la référence. SHA Chips `5A952FA2415790E4C5D96651883CF6349BBB34AE3A44BDD5EF27F61ED95C16DF`.


### La référence historique 156,73 est-elle le même relevé que le banc actuel ?

Non : Sega.Input.Audit.md indique explicitement 156,73 pour la référence Arcade Stick, 50 images de chauffe et 200 mesurées. Le même tableau donne 120,58 pour la manette, avec un autre contexte de départ. Le banc actuel charge la référence Pad, prépare sa scène sauvegardée puis utilise 10 secondes de chauffe et 30 secondes mesurées. Le document historique précise lui-même que les contextes des périphériques diffèrent et ne permet pas de leur attribuer une optimisation. Les valeurs maximales de la ligne Ancien ne constituent donc pas une comparaison A/B d’un contexte identique. La cible utilisateur >150 FPS reste recherchée ; la différence avec 156,73 ne sera pas présentée comme une régression quantifiée de 100 FPS dans ce seul parcours.


### Vérification de l’activité réelle et couverture du profilage

- [ ] Attribution des routes actives sur le binaire optimisé sans DEBUG.
  - [x] Ajouter ici le résultat FPS du dernier lot et les positions mémoire de la capture Contrats.
  - [ ] Ajouter ici les résultats de la collecte avec l’agent CLR AMD, puis déterminer sa couverture effective.
  - [ ] Ajouter ici la conclusion sur les coûts dominants uniquement après confrontation des profils et du code.

État indexé/SQ : Release dynarec **91,054 FPS** (2 732 images / 30,0040276 s), contre 90,697 avant ce lot. Cet écart ne démontre pas un gain global. Les validations fonctionnelles précédentes restent distinctes de cette mesure.

Capture Contrats antérieure : 18 227 positions relevées. Dans les intervalles identifiés des accès mémoire natifs : espace 1 = 1 088 positions ; espace 2 = 526 ; espace 0 = 545 ; espace 3 = 12 ; espace 5 = 5. Ce sont des positions échantillonnées, pas des nombres exacts d’appels. La route SQ est donc bien présente, mais elle ne représente pas à elle seule une explication de la totalité du coût.

Les trois PowerShell administrateurs 41848, 54348 et 3392 restent ouverts. La prochaine collecte active l’agent CLR déjà prévu dans le script existant afin de vérifier si la sous-couverture du rapport AMD provient des méthodes JIT non enregistrées. Aucun changement de production n’est nécessaire pour cette vérification.


Agent CLR AMD activé, même binaire Release `5A952F…16DF` : 1 913 images / 30,0044648 s = **63,757 FPS instrumentés**. Ce résultat ne remplace pas les 91,054 FPS du banc sans profileurs. EventPipe : 468 651 événements, zéro événement perdu, trace non tronquée. Le relevé indépendant des positions contient 17 295 positions sans erreur de contexte ; suspension/reprise cumulée 1 088,525 ms. SH‑4 natif 44,464 %, méthodes gérées SH‑4 12,674 %, Common 4,417 %, ARM7 natif 2,706 %, ARM7 géré 0,491 %, AICA géré 0,358 %. Les positions dans ntdll (23,961 %) incluent les attentes et ne doivent pas être converties en temps CPU consommé.

La capture confirme la priorité SH‑4/chemin natif ; elle ne permet pas de reporter la responsabilité principale sur AICA. Les régions chaudes `8C16983A` et `8C169818` occupent respectivement 7 808 et 8 656 octets natifs pour ce binaire. L’export AMD détaillé est en cours de génération ; sa couverture JIT reste à vérifier avant toute conclusion exhaustive.


L’agent CLR permet désormais de nommer certains services dans AMD (PrefetchService 416 échantillons, Transform 325, FloatTransformService 176, FloatInnerProductService 103, sur l’ensemble de la collecte). Cependant le thread principal n’y totalise que **3 628 échantillons à 1 ms**, alors que PerfMon lui attribue **23,227 secondes CPU dans la seule fenêtre de 30,019 secondes**. Le code natif anonyme reste absent de l’attribution AMD : ce rapport ne peut pas être utilisé comme décomposition complète du coût SH‑4.

PerfMon interpolé aux bornes : processus 31,529 s CPU ; thread principal 23,227 s ; trois autres threads dominants 4,048 s, 2,395 s et 1,114 s. Le temps par thread est établi indépendamment des positions RIP. L’export CSV AMD détaillé a été interrompu après plusieurs minutes de résolution sans progression du fichier ; la collecte brute et les tables CPU/JIT restent présentes et ont été interrogées en lecture seule. La collecte elle-même a terminé normalement. Les PowerShell administrateurs restent ouverts.


### Les gardes empêchent-elles réellement la fusion des écritures dans les régions chaudes ?

Le code de ForwardLocals efface systématiquement la liste des écritures éliminables sur Guard/BudgetGuard, pour préserver l’état physique exposé à la sortie. Les snapshots ExitMap peuvent déjà publier des valeurs précises sur les trois backends. La question est maintenant quantitative : existe-t-il des écritures écrasées après ces gardes dans les régions effectivement chaudes ? Aucun gain n’est présumé.

- [ ] Relever l’IR des recettes SH‑4 déjà capturées, sans modifier la production.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Ir.Diagnostic.cs` : reconstruire et compter l’IR des régions chaudes, en dehors de toute fenêtre FPS.
  - [x] Modifier temporairement `Dreamcast.Fps.Reference.cs` et son `.csproj` pour appeler ce diagnostic uniquement via une variable d’environnement.
  - [x] Ajouter ici les comptes obtenus et la réponse à la question avant toute correction de production.
  - [ ] Restaurer ces deux fichiers et supprimer le diagnostic autonome après transcription des résultats.

Diagnostic IR : banc Release compilé, zéro avertissement/erreur ; aucune bibliothèque de production modifiée. Le relevé reconstruit uniquement les huit régions chaudes à partir des recettes déjà capturées, après la chauffe et sans fenêtre de mesure FPS.


IR des huit régions chaudes : écritures d’état après optimisation / écritures potentiellement redondantes au-delà d’une garde : `8C1697CE` 43/2 ; `8C1697EE` 17/2 ; `8C169818` 50/4 ; `8C16983A` 51/8 ; `8C16985E` 44/4 ; `8C16987E` 38/6 ; `8C169E10` 27/4 ; `8C169E24` 44/8. Le premier relevé après abaissement ne contenait logiquement plus de Guard ; le comptage pertinent a été refait au stade ForwardLocals, avant cette transformation. Cela confirme une possibilité de fusion, mais pas une cause suffisante du manque global : aucune modification de production n’est retenue sur cette seule base.

- [ ] Attribuer les positions natives au dispatch réellement exécuté.
  - [ ] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Dreamcast.Native.Rip.Analyse.py` pour identifier les séquences du chargement de la table de dispatch jusqu’au saut natif et écrire leurs positions échantillonnées dans `Native.Dispatch.Analysis.json`.
  - [ ] Ajouter ici les résultats des captures existantes, sans nouvelle exécution de la machine.


### Sélection des opérandes immédiats dans les trois backends Common

Les opérations entières Add/Subtract/And/Or/Xor et les comparaisons passent actuellement par ReadInteger pour leurs deux opérandes. Une constante est ainsi rechargée dans un registre scratch à chaque utilisation ; les formes immédiates disponibles ne sont pas sélectionnées. Dans les huit IR chauds : 42, 69, 136, 134, 93, 76, 119 et 105 opérations possèdent au moins un opérande constant. Ce décompte est statique ; les branches froides sont incluses et il ne s’agit pas d’un nombre exact d’exécutions.

Le dispatch de la capture Contrats occupe 1 023 positions sur 18 227, soit 5,613 %, entre le chargement de sa racine et le saut natif. Remplacer seulement ce parcours ne peut donc pas expliquer l’intégralité du coût. La correction retenue pour validation porte sur la sélection générique des instructions immédiates disponibles, pour toutes les puces utilisant ces opérations IR.

- [ ] Sélectionner les instructions immédiates sans modifier la sémantique IR.
  - [x] Modifier `Compilation/Dynarec.Intel.cs` et les émetteurs x64/x86 : constantes encodables, commutation des opérations commutatives, comparaisons inversées et extension signée des types étroits.
  - [x] Modifier l’émetteur ARM64 : additions/soustractions immédiates, masques logiques encodables et comparaisons immédiates ; conserver le chemin registre lorsque la constante ne tient pas dans l’encodage.
  - [x] Modifier `Constants/Dynarec.Constants.cs` pour distinguer la révision du code généré.
  - [ ] Ajouter temporairement des cas natifs autonomes aux bancs existants, puis transcrire et supprimer ces ajouts.
  - [ ] Ajouter ici les résultats fonctionnels et FPS du même contexte ; conserver ou retirer uniquement ce changement selon les preuves obtenues.


#### Opérandes immédiats — code complet avant application

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Immediates.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Compilation\Dynarec.Immediates.cs
@@ -0,0 +1,76 @@
+using System;
+
+namespace RetroMediaLab.Chips.Common.Dynarec;
+
+internal static partial class Dynarec
+{
+    internal static class IntegerImmediate
+    {
+        internal static ulong Bits(ulong value, DataType type, bool signed = false)
+        {
+            int bits = Bytes(type) * Limits.ByteBits;
+            if (bits == Limits.AddressBits) return value;
+            value &= (1UL << bits) - 1;
+            return signed ? unchecked((ulong)((long)(value << (64 - bits)) >> (64 - bits))) : value;
+        }
+
+        internal static bool Intel(ulong value, DataType type, bool signed, out int encoded)
+        {
+            value = Bits(value, type, signed);
+            encoded = unchecked((int)value);
+            return type != DataType.I64 || value == unchecked((ulong)(long)encoded);
+        }
+
+        internal static bool ArmAdd(ulong value, bool wide, out uint encoded, out bool negative)
+        {
+            if (!wide) value = (uint)value;
+            negative = wide ? (long)value < 0 : (int)value < 0;
+            ulong magnitude = negative ? unchecked(0UL - value) : value;
+            if (!wide) magnitude = (uint)magnitude;
+            bool shifted = magnitude > ArmEncoding.ImmediateMaximum;
+            if (shifted)
+            {
+                if ((magnitude & ArmEncoding.ImmediateMaximum) != 0)
+                { encoded = 0; return false; }
+                magnitude >>= 12;
+            }
+            if (magnitude > ArmEncoding.ImmediateMaximum)
+            { encoded = 0; return false; }
+            encoded = ((uint)magnitude << ArmEncoding.ImmediateShift) |
+                (shifted ? ArmEncoding.ImmediateShift12 : 0);
+            return true;
+        }
+
+        internal static bool ArmLogical(ulong value, bool wide, out uint encoded)
+        {
+            int width = wide ? 64 : 32;
+            ulong wordMask = wide ? ulong.MaxValue : uint.MaxValue;
+            value &= wordMask;
+            encoded = 0;
+            if (value == 0 || value == wordMask) return false;
+            for (int size = 2; size <= width; size <<= 1)
+            {
+                ulong mask = size == 64 ? ulong.MaxValue : (1UL << size) - 1;
+                ulong element = value & mask;
+                ulong repeated = element;
+                for (int shift = size; shift < width; shift <<= 1)
+                    repeated |= repeated << shift;
+                if ((repeated & wordMask) != value || element == 0 || element == mask) continue;
+                int ones = System.Numerics.BitOperations.PopCount(element);
+                ulong run = (1UL << ones) - 1;
+                for (int rotation = 0; rotation < size; rotation++)
+                {
+                    ulong pattern = rotation == 0 ? run :
+                        ((run >> rotation) | (run << (size - rotation))) & mask;
+                    if (pattern != element) continue;
+                    uint imms = (uint)(((-size << 1) | (ones - 1)) & 63);
+                    encoded = (size == 64 ? ArmEncoding.LogicalN : 0) |
+                        ((uint)rotation << ArmEncoding.SecondRegisterShift) |
+                        (imms << ArmEncoding.ImmediateShift);
+                    return true;
+                }
+            }
+            return false;
+        }
+    }
+}

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Constants.cs
@@ -7,7 +7,7 @@
     internal static class Limits
     {
         internal const int NoIndex = -1;
-        internal const uint NativeCodeRevision = 3;
+        internal const uint NativeCodeRevision = 4;
         internal const int GuidBytes = 16;
         internal const int FingerprintBytes = 32;
         internal const int AddressBits = 64;

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Intel.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Intel.Constants.cs
@@ -60,6 +60,7 @@
         internal const byte CompareMemory = 0x3B;
         internal const byte ByteSwap = 0xC8;
         internal const byte AboveCondition = 7;
+        internal const byte GreaterCondition = 15;
         internal const byte Test = 0x85;
         internal const byte Multiply = 0xAF;
         internal const byte Push = 0x50;

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Arm64.Constants.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Constants\Dynarec.Arm64.Constants.cs
@@ -28,6 +28,12 @@
         internal const uint Xor = 0x4A000000;
         internal const uint Multiply = 0x1B007C00;
         internal const uint AddImmediate = 0x11000000;
+        internal const uint ImmediateShift12 = 1u << 22;
+        internal const uint LogicalN = 1u << 22;
+        internal const uint AndImmediate = 0x12000000;
+        internal const uint OrImmediate = 0x32000000;
+        internal const uint XorImmediate = 0x52000000;
+        internal const byte SignedGreaterCondition = 12;
         internal const uint UnsignedBitfield = 0x53000000;
         internal const uint SignedBitfield = 0x13000000;
         internal const uint Extract = 0x13800000;

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X64\Services\Compilation\Dynarec.X64.cs
@@ -282,6 +282,19 @@
         {
             Value result = instruction.Result;
             bool wide = Wide(result);
+            Value input = instruction.A, constant = instruction.B;
+            if (instruction.Op != IrOp.Subtract && _constant[input.Id] && !_constant[constant.Id])
+                (input, constant) = (constant, input);
+            if (instruction.Op != IrOp.Multiply && _constant[constant.Id] &&
+                IntegerImmediate.Intel(_low[constant.Id], constant.Type, false, out int immediate))
+            {
+                int source = ReadInteger(input, IntelRegisters.Accumulator);
+                int target = Target(result);
+                if (target != source) _assembler.Move(target, source, wide);
+                _assembler.ArithmeticImmediate(instruction.Op, target, immediate, wide);
+                WriteInteger(result, target);
+                return;
+            }
             int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
             int right = ReadInteger(instruction.B, IntelRegisters.Count);
             int destination = Target(result);
@@ -324,6 +337,24 @@
         {
             bool signed = instruction.Op == IrOp.LessSigned;
             bool wide = Wide(instruction.A);
+            Value input = instruction.A, constant = instruction.B;
+            bool swapped = false;
+            if (!_constant[constant.Id] && _constant[input.Id])
+            { (input, constant) = (constant, input); swapped = true; }
+            if (_constant[constant.Id] &&
+                IntegerImmediate.Intel(_low[constant.Id], constant.Type, signed, out int immediate))
+            {
+                int source = ReadInteger(input, IntelRegisters.Accumulator);
+                if (signed && Bytes(input.Type) < sizeof(uint))
+                {
+                    _assembler.ExtendRegister(IntelRegisters.Accumulator, source, Bytes(input.Type), true, false);
+                    source = IntelRegisters.Accumulator;
+                }
+                _assembler.CompareImmediate(source, immediate, wide);
+                return instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition :
+                    signed ? (swapped ? IntelEncoding.GreaterCondition : IntelEncoding.LessCondition) :
+                    (swapped ? IntelEncoding.AboveCondition : IntelEncoding.BelowCondition);
+            }
             int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
             int right = ReadInteger(instruction.B, IntelRegisters.Count);
             if (signed && Bytes(instruction.A.Type) < sizeof(uint))

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\X86\Services\Compilation\Dynarec.X86.cs
@@ -493,6 +493,19 @@
         {
             Value result = instruction.Result;
             bool wide = Wide(result);
+            Value input = instruction.A, constant = instruction.B;
+            if (instruction.Op != IrOp.Subtract && _constant[input.Id] && !_constant[constant.Id])
+                (input, constant) = (constant, input);
+            if (instruction.Op != IrOp.Multiply && _constant[constant.Id] &&
+                IntegerImmediate.Intel(_low[constant.Id], constant.Type, false, out int immediate))
+            {
+                int source = ReadInteger(input, IntelRegisters.Accumulator);
+                int target = Target(result);
+                if (target != source) _assembler.Move(target, source, wide);
+                _assembler.ArithmeticImmediate(instruction.Op, target, immediate, wide);
+                WriteInteger(result, target);
+                return;
+            }
             int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
             int right = ReadInteger(instruction.B, IntelRegisters.Count);
             int destination = Target(result);
@@ -539,6 +552,24 @@
         {
             bool signed = instruction.Op == IrOp.LessSigned;
             bool wide = Wide(instruction.A);
+            Value input = instruction.A, constant = instruction.B;
+            bool swapped = false;
+            if (!_constant[constant.Id] && _constant[input.Id])
+            { (input, constant) = (constant, input); swapped = true; }
+            if (_constant[constant.Id] &&
+                IntegerImmediate.Intel(_low[constant.Id], constant.Type, signed, out int immediate))
+            {
+                int source = ReadInteger(input, IntelRegisters.Accumulator);
+                if (signed && Bytes(input.Type) < sizeof(uint))
+                {
+                    _assembler.ExtendRegister(IntelRegisters.Accumulator, source, Bytes(input.Type), true, false);
+                    source = IntelRegisters.Accumulator;
+                }
+                _assembler.CompareImmediate(source, immediate, wide);
+                return instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition :
+                    signed ? (swapped ? IntelEncoding.GreaterCondition : IntelEncoding.LessCondition) :
+                    (swapped ? IntelEncoding.AboveCondition : IntelEncoding.BelowCondition);
+            }
             int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
             int right = ReadInteger(instruction.B, IntelRegisters.Count);
             if (signed && Bytes(instruction.A.Type) < sizeof(uint))

```

```diff
--- src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
+++ src\RetroMediaLab.Chips\Common\Dynarec\Arm64\Services\Compilation\Dynarec.Arm64.cs
@@ -66,6 +66,36 @@
                 (subtract ? ArmEncoding.SubtractBit : 0) |
                 ((uint)immediate << ArmEncoding.ImmediateShift) |
                 (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
+        }
+
+        internal bool TryArithmeticImmediate(IrOp operation, int destination, int source,
+            ulong value, bool wide)
+        {
+            if (operation is IrOp.Add or IrOp.Subtract)
+            {
+                if (!IntegerImmediate.ArmAdd(value, wide, out uint immediate, out bool negative)) return false;
+                bool subtract = (operation == IrOp.Subtract) != negative;
+                Code.UInt32(ArmEncoding.AddImmediate | Width(wide) | immediate |
+                    (subtract ? ArmEncoding.SubtractBit : 0) |
+                    (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
+                return true;
+            }
+            uint opcode = operation switch {
+                IrOp.And => ArmEncoding.AndImmediate, IrOp.Or => ArmEncoding.OrImmediate,
+                IrOp.Xor => ArmEncoding.XorImmediate, _ => 0 };
+            if (opcode == 0 || !IntegerImmediate.ArmLogical(value, wide, out uint logical)) return false;
+            Code.UInt32(opcode | Width(wide) | logical |
+                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
+            return true;
+        }
+
+        internal bool TryCompareImmediate(int source, ulong value, bool wide)
+        {
+            if (!IntegerImmediate.ArmAdd(value, wide, out uint immediate, out bool negative)) return false;
+            Code.UInt32(ArmEncoding.AddImmediate | Width(wide) | ArmEncoding.SetFlags | immediate |
+                (negative ? 0 : ArmEncoding.SubtractBit) |
+                (Register(source) << ArmEncoding.RegisterShift) | ArmEncoding.RegisterMask);
+            return true;
         }
 
         internal void ShiftImmediate(IrOp operation, int destination,
@@ -691,9 +721,16 @@
             }
             else
             {
-                int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
-                int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
-                _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
+                Value input = instruction.A, constant = instruction.B;
+                if (instruction.Op != IrOp.Subtract && _constant[input.Id] && !_constant[constant.Id])
+                    (input, constant) = (constant, input);
+                int left = ReadInteger(input, ArmEncoding.Scratch);
+                if (!_constant[constant.Id] || !_assembler.TryArithmeticImmediate(instruction.Op,
+                    target, left, _low[constant.Id] & Mask(constant.Type), Wide(result)))
+                {
+                    int right = ReadInteger(constant, ArmEncoding.SecondScratch);
+                    _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
+                }
             }
             WriteInteger(result, target);
             return true;
@@ -701,6 +738,24 @@
 
         private byte EmitComparisonFlags(IrInstruction instruction)
         {
+            Value input = instruction.A, constant = instruction.B;
+            bool swapped = false, signed = instruction.Op == IrOp.LessSigned;
+            if (!_constant[constant.Id] && _constant[input.Id])
+            { (input, constant) = (constant, input); swapped = true; }
+            if (_constant[constant.Id])
+            {
+                int source = ReadInteger(input, ArmEncoding.Scratch);
+                if (signed && Bytes(input.Type) < sizeof(uint))
+                {
+                    _assembler.Extend(ArmEncoding.Scratch, source, Bytes(input.Type), true, false);
+                    source = ArmEncoding.Scratch;
+                }
+                ulong bits = IntegerImmediate.Bits(_low[constant.Id], constant.Type, signed);
+                if (_assembler.TryCompareImmediate(source, bits, Wide(input)))
+                    return instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition :
+                        signed ? (swapped ? ArmEncoding.SignedGreaterCondition : ArmEncoding.SignedLessCondition) :
+                        (swapped ? ArmEncoding.AboveCondition : ArmEncoding.BelowCondition);
+            }
             int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
             int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
             bool wide = Wide(instruction.A);

```


Les calculs de constantes et d’encodages sont mutualisés dans `Compilation/Dynarec.Immediates.cs` ; les encodeurs Intel existants sont réutilisés sans modification. Les constantes non représentables conservent leur chemin registre. Le mode I64 de x86 conserve ses opérations larges existantes, faute d’équivalent immédiat direct de ces instructions SIMD.

Immédiats : les sept fichiers de production et le banc autonome compilent en Release, zéro avertissement/erreur. La validation couvre valeurs signées/non signées, deux ordres d’opérandes et formes de branchement ; les masques ARM64 sont confrontés à un décodeur indépendant et à des mots d’instructions connus.


Immédiats : **76 032 vérifications natives x64** passent dans 48 régions, sur I8/I16/I32/I64, opérations commutatives et non commutatives, constantes signées/non signées, constantes à gauche et à droite, résultats booléens et branches. Le premier lancement du banc avait passé 8 comme taille d’état au lieu de 512 ; cette erreur d’invocation du banc a été corrigée sans changer la production. **6 636 masques ARM64** sont réencodés puis décodés indépendamment, et quatre mots d’instructions sont vérifiés : ADD décalé, AND immédiat, CMP et CMN. Les tests préexistants d’état indexé, de graphe et les 8 424 cas de prédicats passent également. Cela ne représente pas une exécution ARM64 ou x86 sur l’hôte x64.

SHA Chips Release : `5B68CD1966AED817FD5395A413C8718EE013095ED2852F029226DDF87A6236F5`. Le contrôle Dreamcast de 400 images est lancé avant les FPS.

Immédiats : les 400 images produisent exactement les empreintes complètes état `2632BF…C824` et vidéo `F2C87C…1375` de la référence. La mesure FPS chauffée de 30 secondes est lancée, sans profileurs ni analyse concurrente.


Immédiats : premier passage **88,798 FPS** (2 664 / 30,0005073 s), contre 91,054 avant, soit −2,48 %. Aucun gain global n’est confirmé. Ce changement ne résout pas la cause principale ; il ne sera conservé qu’avec une preuve intrinsèque et sans régression significative reproductible.

- [ ] Mesurer le débit intrinsèque des opérations entières sans changer le scénario machine.
  - [ ] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Native.Immediate.Performance.cs` et son projet autonome : même IR de boucle arithmétique, même nombre de cycles, sorties identiques, DLL avant/après sélection immédiate.
  - [ ] Ajouter ici les résultats alternés et le code du banc, puis supprimer ce seul banc et ses sorties temporaires.

Sélection immédiate : l’essai intrinsèque sur 8 millions de tours de 16 opérations donne A/B/B/A = 28,489 / 28,142 / 28,143 / 31,562 ms. La chaîne dépendante masque une partie des chargements de constantes ; ces quatre passages courts ne démontrent pas un gain suffisamment robuste pour expliquer le coût global. La machine n’a pas progressé. Ce lot est donc retiré seul, sans retirer le code antérieur ; son code et ses validations restent ci-dessus.

- [ ] Retirer uniquement l’essai immédiat non concluant.
  - [x] Restaurer les six fichiers modifiés et supprimer `Compilation/Dynarec.Immediates.cs` ajouté par cet essai.
  - [ ] Ajouter ici les résultats et le code des bancs autonomes avant de supprimer leurs seuls ajouts temporaires.

#### Banc autonome retiré — Native.Immediate.Tests.cs

```csharp
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeImmediateTests
{
    private static readonly Dynarec.TranslationLocation Root=new(0,0,0,0);
    private static readonly Dynarec.IrOp[] Ops=[Dynarec.IrOp.Add,Dynarec.IrOp.Subtract,
        Dynarec.IrOp.And,Dynarec.IrOp.Or,Dynarec.IrOp.Xor,Dynarec.IrOp.Equal,
        Dynarec.IrOp.LessSigned,Dynarec.IrOp.LessUnsigned];
    private sealed class State:SafeHandle
    {
        internal State():base(0,true)=>SetHandle((nint)NativeMemory.AllocZeroed(512));
        public override bool IsInvalid=>handle==0;
        internal Span<byte> Bytes=>new((void*)handle,512);
        protected override bool ReleaseHandle(){NativeMemory.Free((void*)handle);return true;}
    }
    private sealed class Frontend(Dynarec.IrRegion region):Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel=>Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity=>region.Identity;
        public int StateBytes=>region.StateBytes;
        public bool IsCurrent(Dynarec.CodeDependency d)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation l,Dynarec.GuestMemory m)=>region;
    }
    private static ulong Mask(Dynarec.DataType t)=>Dynarec.Bytes(t)==8?ulong.MaxValue:(1UL<<(Dynarec.Bytes(t)*8))-1;
    private static long Signed(ulong v,Dynarec.DataType t)
    {int shift=64-Dynarec.Bytes(t)*8;return (long)(v<<shift)>>shift;}
    private static ulong Expected(Dynarec.IrOp op,ulong a,ulong b,Dynarec.DataType t)=>op switch{
        Dynarec.IrOp.Add=>unchecked(a+b)&Mask(t),Dynarec.IrOp.Subtract=>unchecked(a-b)&Mask(t),
        Dynarec.IrOp.And=>a&b,Dynarec.IrOp.Or=>a|b,Dynarec.IrOp.Xor=>a^b,
        Dynarec.IrOp.Equal=>a==b?1UL:0,Dynarec.IrOp.LessUnsigned=>a<b?1UL:0,
        Dynarec.IrOp.LessSigned=>Signed(a,t)<Signed(b,t)?1UL:0,_=>throw new Exception()};
    private static Dynarec.IrRegion Region(Dynarec.DataType type,ulong constant)
    {
        var fields=new System.Collections.Generic.List<Dynarec.StateField>{new(0,0,type)};
        for(int i=0;i<16;i++)fields.Add(new(i+1,16+i*8,i/2>=5?Dynarec.DataType.I32:type));
        for(int i=0;i<6;i++)fields.Add(new(i+17,256+i*8,Dynarec.DataType.I32));
        var b=new Dynarec.RegionBuilder(new(new Guid("D953018F-A685-4DF9-9D67-3AC21B998484"),1,1,1),Root,512,fields.ToArray());
        int entry=b.CreateBlock();b.SelectBlock(entry);
        var input=b.Emit(Dynarec.IrOp.LoadState,type,auxiliary:0);var c=b.Constant(type,constant);
        for(int i=0;i<Ops.Length;i++)for(int swap=0;swap<2;swap++)
        {
            var value=b.Emit(Ops[i],i>=5?Dynarec.DataType.I32:type,swap==0?input:c,swap==0?c:input);
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:1+i*2+swap);
        }
        var branchConstant=b.Constant(type,unchecked(constant+3)&Mask(type));
        for(int i=0;i<3;i++)for(int swap=0;swap<2;swap++)
        {
            var condition=b.Emit(Ops[i+5],Dynarec.DataType.I32,swap==0?input:branchConstant,swap==0?branchConstant:input);
            int yes=b.CreateBlock(),no=b.CreateBlock(),join=b.CreateBlock();b.Branch(condition,yes,no);
            b.SelectBlock(yes);b.Effect(Dynarec.IrOp.StoreState,b.Constant(Dynarec.DataType.I32,1),Dynarec.Value.None,Dynarec.Value.None,auxiliary:17+i*2+swap);b.Jump(join);
            b.SelectBlock(no);b.Effect(Dynarec.IrOp.StoreState,b.Constant(Dynarec.DataType.I32,0),Dynarec.Value.None,Dynarec.Value.None,auxiliary:17+i*2+swap);b.Jump(join);
            b.SelectBlock(join);
        }
        b.Exit(Dynarec.ExitReason.Stop,b.AddExit(Root,[],true));return b.Finish(entry);
    }
    private static ulong DecodeMask(uint encoding,int width)
    {
        int n=(int)(encoding>>22)&1,s=(int)(encoding>>10)&63,r=(int)(encoding>>16)&63;
        int length=31-System.Numerics.BitOperations.LeadingZeroCount((uint)((n<<6)|(~s&63)));
        if(length<1)throw new Exception("Invalid logical element");
        int size=1<<length,levels=size-1;s&=levels;r&=levels;
        if(s==levels||size>width)throw new Exception("Invalid logical mask");
        ulong element=(1UL<<(s+1))-1,mask=size==64?ulong.MaxValue:(1UL<<size)-1;
        if(r!=0)element=((element>>r)|(element<<(size-r)))&mask;
        ulong result=0;for(int bit=0;bit<width;bit+=size)result|=element<<bit;
        return width==64?result:(uint)result;
    }
    private static int ArmEncodings()
    {
        int count=0;
        foreach(int width in new[]{32,64})
        {
            for(int size=2;size<=width;size*=2)for(int ones=1;ones<size;ones++)for(int rotation=0;rotation<size;rotation++)
            {
                ulong run=(1UL<<ones)-1,mask=size==64?ulong.MaxValue:(1UL<<size)-1;
                ulong element=rotation==0?run:((run>>rotation)|(run<<(size-rotation)))&mask;
                ulong value=0;for(int bit=0;bit<width;bit+=size)value|=element<<bit;
                if(width==32)value=(uint)value;
                if(!Dynarec.IntegerImmediate.ArmLogical(value,width==64,out uint encoded)||DecodeMask(encoded,width)!=value)
                    throw new Exception($"ARM logical {width}/{value:X}");
                count++;
            }
            if(Dynarec.IntegerImmediate.ArmLogical(0,width==64,out _)||
                Dynarec.IntegerImmediate.ArmLogical(width==64?ulong.MaxValue:uint.MaxValue,width==64,out _))throw new Exception("ARM empty/full mask");
        }
        var asm=new Dynarec.ArmAssembler();
        if(!asm.TryArithmeticImmediate(Dynarec.IrOp.Add,3,4,4096,true)||
            !asm.TryArithmeticImmediate(Dynarec.IrOp.And,3,4,255,true)||
            !asm.TryCompareImmediate(4,1,true)||!asm.TryCompareImmediate(4,ulong.MaxValue,true))throw new Exception("ARM expected immediate form");
        byte[] code=asm.Finish();uint[] expected=[0x91400483,0x92401C83,0xF100049F,0xB100049F];
        for(int i=0;i<expected.Length;i++)if(BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(i*4))!=expected[i])throw new Exception("ARM encoding oracle "+i);
        return count;
    }
    internal static void Run(string output)
    {
        int masks=ArmEncodings(),cases=0,regions=0;
        ulong[] constants=[0,1,7,127,128,255,256,4095,4096,65535,65536,0x7FFFFFFF,0x80000000,0xFFFFFFFF,0x100000000,0x7FFFFFFFFFFFFFFF,0x8000000000000000,ulong.MaxValue];
        var random=new Random(98626);
        foreach(var type in new[]{Dynarec.DataType.I8,Dynarec.DataType.I16,Dynarec.DataType.I32,Dynarec.DataType.I64})
        foreach(ulong constant in constants.Select(c=>c&Mask(type)).Distinct())
        {
            var region=Region(type,constant);
            using var state=new State();using var execution=new Dynarec.ExecutionStorage();
            using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);using var services=new Dynarec.ServiceSet([]);
            using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(region),Dynarec.CreateBackend(),new(16,0),4*1024*1024,false,true);
            for(int j=0;j<72;j++)
            {
                ulong input=(j switch{0=>0UL,1=>Mask(type),2=>constant,3=>unchecked(constant-1),4=>unchecked(constant+1),5=>1UL<<(Dynarec.Bytes(type)*8-1),6=>127UL,7=>128UL,_=>((ulong)random.NextInt64()<<1)|(uint)random.Next(2)})&Mask(type);
                state.Bytes.Clear();BinaryPrimitives.WriteUInt64LittleEndian(state.Bytes,input);
                var result=runtime.Run(state,512,null,Root,Dynarec.FloatingEnvironment.Default);
                if(result.Reason!=Dynarec.ExitReason.Stop)throw new Exception("Native immediate exit");
                for(int i=0;i<Ops.Length;i++)for(int swap=0;swap<2;swap++)
                {
                    ulong actual=BinaryPrimitives.ReadUInt64LittleEndian(state.Bytes.Slice(16+(i*2+swap)*8));
                    ulong expected=Expected(Ops[i],swap==0?input:constant,swap==0?constant:input,type);
                    if(actual!=expected)throw new Exception($"Immediate {type}/{Ops[i]}/{swap}/{input:X}/{constant:X}: {actual:X}!={expected:X}");
                    cases++;
                }
                ulong branchConstant=unchecked(constant+3)&Mask(type);
                for(int i=0;i<3;i++)for(int swap=0;swap<2;swap++)
                {
                    ulong actual=BinaryPrimitives.ReadUInt64LittleEndian(state.Bytes.Slice(256+(i*2+swap)*8));
                    ulong expected=Expected(Ops[i+5],swap==0?input:branchConstant,swap==0?branchConstant:input,type);
                    if(actual!=expected)throw new Exception($"Immediate branch {type}/{Ops[i+5]}/{swap}/{input:X}/{branchConstant:X}");
                    cases++;
                }
            }
            regions++;
        }
        File.WriteAllText(output,JsonSerializer.Serialize(new{Cases=cases,Regions=regions,ArmLogicalEncodings=masks,ArmInstructionOracles=4},new JsonSerializerOptions{WriteIndented=true}));
    }
}

```

#### Banc autonome retiré — Native.Immediate.Performance.cs

```csharp
using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static unsafe class NativeImmediatePerformance
{
    private const uint Iterations=8000000;
    private sealed class State:SafeHandle
    {
        internal State():base(0,true)=>SetHandle((nint)NativeMemory.AllocZeroed(32));
        public override bool IsInvalid=>handle==0;
        internal uint* Words=>(uint*)handle;
        protected override bool ReleaseHandle(){NativeMemory.Free((void*)handle);return true;}
    }
    private sealed class Frontend:Dynarec.IRegionFrontend
    {
        public Dynarec.ExecutionTimingModel TimingModel=>Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.TranslationIdentity Identity=>new(new Guid("81765FE0-8CF6-4458-AB7A-2F36625BEF9F"),1,1,1);
        public int StateBytes=>32;
        public bool IsCurrent(Dynarec.CodeDependency d)=>true;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation l,Dynarec.GuestMemory m)
        {
            var b=new Dynarec.RegionBuilder(Identity,l,32,[new(0,0,Dynarec.DataType.I32),new(1,4,Dynarec.DataType.I32)]);
            int entry=b.CreateBlock(),again=b.CreateBlock(),done=b.CreateBlock();b.SelectBlock(entry);
            var value=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:0);
            for(int i=0;i<16;i++)
            {
                Dynarec.IrOp op=(i%4) switch{0=>Dynarec.IrOp.Add,1=>Dynarec.IrOp.Xor,2=>Dynarec.IrOp.And,_=>Dynarec.IrOp.Subtract};
                uint c=Constant(i);value=b.Emit(op,Dynarec.DataType.I32,value,b.Constant(Dynarec.DataType.I32,c));
            }
            b.Effect(Dynarec.IrOp.StoreState,value,Dynarec.Value.None,Dynarec.Value.None,auxiliary:0);
            var count=b.Emit(Dynarec.IrOp.LoadState,Dynarec.DataType.I32,auxiliary:1);
            var next=b.Emit(Dynarec.IrOp.Subtract,Dynarec.DataType.I32,count,b.Constant(Dynarec.DataType.I32,1));
            b.Effect(Dynarec.IrOp.StoreState,next,Dynarec.Value.None,Dynarec.Value.None,auxiliary:1);
            b.Effect(Dynarec.IrOp.ChargeCycles,Dynarec.Value.None,Dynarec.Value.None,Dynarec.Value.None,immediate:1);
            b.Branch(b.Emit(Dynarec.IrOp.LessUnsigned,Dynarec.DataType.I32,b.Constant(Dynarec.DataType.I32,0),next),again,done);
            b.SelectBlock(again);b.Exit(Dynarec.ExitReason.None,b.AddExit(l,[],true));
            b.SelectBlock(done);b.Exit(Dynarec.ExitReason.Stop,b.AddExit(l,[],true));return b.Finish(entry);
        }
    }
    private static uint Constant(int i)=>(i%4) switch{0=>0x1234567U+(uint)i,1=>0x9E3779B9U^(uint)i,2=>0x7FFFFFFFU,_=>127U+(uint)i};
    private static uint Expected(uint count)
    {
        uint x=0x87654321;
        for(uint n=0;n<count;n++)for(int i=0;i<16;i++)x=(i%4) switch{0=>unchecked(x+Constant(i)),1=>x^Constant(i),2=>x&Constant(i),_=>unchecked(x-Constant(i))};
        return x;
    }
    public static void Main(string[] args)
    {
        uint expected=Expected(Iterations);
        using var state=new State();using var execution=new Dynarec.ExecutionStorage();
        using var memory=new Dynarec.GuestMemory(execution,[new(1,32,12)]);using var services=new Dynarec.ServiceSet([]);
        using var runtime=new Dynarec.NativeRuntime(execution,memory,services,new Frontend(),Dynarec.CreateBackend(),new(16,0),4*1024*1024,false,false);
        var root=new Dynarec.TranslationLocation(0,0,0,0);
        void Execute(uint count,uint output)
        {
            state.Words[0]=0x87654321;state.Words[1]=count;
            var r=runtime.Run(state,32,null,root,Dynarec.FloatingEnvironment.Default);
            if(r.Reason!=Dynarec.ExitReason.Stop||r.Executed!=count||state.Words[1]!=0||state.Words[0]!=output)throw new Exception("ALU throughput output mismatch");
        }
        Execute(10000,Expected(10000));
        long start=Stopwatch.GetTimestamp();Execute(Iterations,expected);
        double seconds=Stopwatch.GetElapsedTime(start).TotalSeconds;
        File.WriteAllText(args[0],JsonSerializer.Serialize(new{Iterations,OperationsPerIteration=16,Seconds=seconds,Result=state.Words[0]},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine(seconds);
    }
}

```

#### Banc autonome retiré — Native.Immediate.Performance.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems><AssemblyName>RetroMediaLab.LocalEmulationTests</AssemblyName>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="Native.Immediate.Performance.cs" />
    <Reference Include="RetroMediaLab.Chips"><HintPath>$(ChipLibrary)</HintPath></Reference>
  </ItemGroup>
</Project>

```


### Enregistrement explicite des régions natives dans AMD

L’agent JIT natif installé expose Initialize, MethodLoad, MethodUnload, Status et Finalize. Le contrat public AMD a été retrouvé dans CodeXL v2.0 : https://github.com/GPUOpen-Tools/CodeXL/blob/v2.0/CodeXL/Components/CpuProfiling/ProfilingAgents/AMDTJITProfileAgent/inc/AMDTJITProfileAgent.h . L’implémentation associée écrit les métadonnées JCL/JNC sous le répertoire temporaire du processus et copie le code lors de MethodLoad. Ce contrat sera utilisé uniquement dans le banc de profilage ; aucune dépendance AMD n’est ajoutée à Chips ou Common.

- [ ] Rendre le profil natif attribuable sans l’agent CLR qui perturbe les mesures.
  - [ ] Créer `Benchmarks/Dreamcast.Fps.Amd.Jit.cs` : déclarer le contrat officiel et enregistrer les images natives déjà capturées avant la fenêtre, puis finaliser et libérer la bibliothèque dans finally/Dispose.
  - [ ] Modifier `Dreamcast.Fps.Native.Map.cs` et le projet du banc : activer cet enregistrement uniquement via `RML_AMD_JIT`, sans travail ajouté aux instructions invitées.
  - [x] Modifier `Temporary/Dreamcast.Profile.Run.ps1` pour transmettre cette option au seul processus profilé.
  - [ ] Ajouter ici les résultats et la couverture AMD réelle après collecte.
  - [ ] Retirer les ajouts autonomes du banc une fois leur utilisation terminée, sans toucher aux outils préexistants.

#### Diagnostic IR autonome terminé

```csharp
using System.Collections;
using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

internal static partial class DreamcastFpsReference
{
    private static void ExportHotIr(DreamcastEmulator machine, string path)
    {
        object driver=machine.GetSh4Executor().Executor;
        object frontend=Inspect(driver,"_portableFrontend");
        var services=(Dynarec.ServiceSet)Inspect(frontend,"_services");
        var rows=new List<object>();
        var selected=new HashSet<ulong>{0x8C16983A,0x8C169818,0x8C16985E,0x8C16987E,
            0x8C1697CE,0x8C169E24,0x8C169E10,0x8C1697EE};
        foreach(DictionaryEntry recipe in (IDictionary)Inspect(frontend,"_resumeSources"))
        {
            object source=recipe.Value!;
            var root=(Dynarec.TranslationLocation)Inspect(source,"Root");
            if(!selected.Contains(root.Pc))continue;
            var block=(Sh4RuntimeBlockInfo)Inspect(source,"Block");
            var raw=new Sh4PortableEmitter(root,block,(ulong)recipe.Key,root).Compile(
                (byte[])Inspect(source,"Snapshot"),(Dynarec.CodeDependency[])Inspect(source,"Dependencies"),
                block.Address,(byte[])Inspect(source,"Code"));
            var optimized=Dynarec.RegionOptimizer.Optimize(raw,services,out _);
            var forwarded=(Dynarec.IrRegion)typeof(Dynarec.RegionOptimizer)
                .GetMethod("ForwardLocals",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!
                .Invoke(null,[raw,services,new Dynarec.ControlFlow(raw)])!;
            int candidates=0,guards=0;
            foreach(var irBlock in forwarded.Blocks)
            {
                var previous=new Dictionary<int,int>();
                foreach(var op in irBlock.Instructions)
                {
                    if(op.Op is Dynarec.IrOp.Service or Dynarec.IrOp.LoadMemory or Dynarec.IrOp.StoreMemory)
                        previous.Clear();
                    else if(op.Op is Dynarec.IrOp.Guard or Dynarec.IrOp.BudgetGuard)guards++;
                    else if(op.Op==Dynarec.IrOp.LoadState)
                    {
                        if(!op.A.IsNone){previous.Clear();continue;}
                        foreach(int field in previous.Keys.ToArray())
                            if(Overlap(optimized.Fields[field],optimized.Fields[op.Auxiliary]))previous.Remove(field);
                    }
                    else if(op.Op==Dynarec.IrOp.StoreState)
                    {
                        if(!op.B.IsNone){previous.Clear();continue;}
                        if(previous.TryGetValue(op.Auxiliary,out int before)&&before!=guards)candidates++;
                        foreach(int field in previous.Keys.ToArray())
                            if(Overlap(optimized.Fields[field],optimized.Fields[op.Auxiliary]))previous.Remove(field);
                        previous[op.Auxiliary]=guards;
                    }
                }
            }
            rows.Add(new{Pc=root.Pc.ToString("X"),root.Mode,root.Variant,
                GuestInstructions=block.GuestCodeSize/2,Guards=guards,StoresAcrossGuards=candidates,
                Raw=Counts(raw),Forwarded=Counts(forwarded),Optimized=Counts(optimized),
                Blocks=optimized.Blocks.ToArray().Select(b=>new{b.Id,Instructions=b.Instructions.ToArray()
                    .Select(i=>new{Op=i.Op.ToString(),Result=i.Result.Id,A=i.A.Id,B=i.B.Id,C=i.C.Id,
                        i.Immediate,i.High,i.Auxiliary})})});
        }
        File.WriteAllText(path,JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
        static bool Overlap(Dynarec.StateField a,Dynarec.StateField b)
            =>a.Offset<(long)b.Offset+Dynarec.Bytes(b.Type)&&b.Offset<(long)a.Offset+Dynarec.Bytes(a.Type);
        static object Counts(Dynarec.IrRegion r)=>r.Blocks.ToArray().SelectMany(b=>b.Instructions.ToArray())
            .GroupBy(i=>i.Op).ToDictionary(g=>g.Key.ToString(),g=>g.Count());
    }
}

```

Les bancs temporaires de vérification immédiate, de débit ALU, de graphe, d’état indexé et de prédicats sont maintenant retirés après transcription. Le banc mémoire/flottant préexistant est conservé. Le diagnostic IR est retiré ; le raccordement AMD reste uniquement dans le banc de profilage en cours.


Raccordement AMD JIT : le banc et la version de production conservée sont reconstruits, zéro avertissement/erreur. La bibliothèque de production ne contient aucune dépendance au profileur. SHA de la reconstruction après retrait de l’essai : `5C03BFD50BB851CDC8115C945B29C7B83A3100BAC7B76F53A9D9C6ABD78B7F0A` ; la révision native est revenue à 3. Les bancs autonomes temporaires ont été supprimés ; le banc préexistant a été reconstruit.

La collecte JitNatif utilise Release optimisé sans DEBUG, AMD, PerfMon, EventPipe et les positions natives. L’agent CLR est désactivé ; les images déjà compilées sont annoncées à AMD avant le début de la fenêtre. La couverture des compilations plus tardives restera à contrôler, car cet enregistrement avant fenêtre ne doit pas être présenté comme un suivi exhaustif des nouvelles installations.

#### Raccordement du catalogue AMD dans le seul banc

```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;

internal static partial class DreamcastFpsReference
{
    private sealed unsafe class AmdNativeCatalog:IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Method
        {
            internal nint Address;
            internal uint Bytes;
            internal nint Name,Class,Source;
            internal uint LineCount;
            internal nint Lines,Information;
        }
        private nint _library;
        private delegate* unmanaged[Cdecl]<Method*,int> _load;
        private delegate* unmanaged[Cdecl]<int> _finalize;
        internal AmdNativeCatalog()
        {
            try
            {
                if(Marshal.SizeOf<Method>()!=64||Marshal.OffsetOf<Method>(nameof(Method.Lines)).ToInt32()!=48)
                    throw new InvalidOperationException("AMD JIT x64 layout mismatch");
                _library=NativeLibrary.Load(@"C:\Program Files\AMD\AMDuProf\bin\ProfileAgents\x64\AMDJITProfileAgent.dll",
                    typeof(AmdNativeCatalog).Assembly,DllImportSearchPath.UseDllDirectoryForDependencies|DllImportSearchPath.SafeDirectories);
                var initialize=(delegate* unmanaged[Cdecl]<nint,int>)NativeLibrary.GetExport(_library,"AMDTJitProfileInitialize");
                _finalize=(delegate* unmanaged[Cdecl]<int>)NativeLibrary.GetExport(_library,"AMDTJitProfileFinalize");
                _load=(delegate* unmanaged[Cdecl]<Method*,int>)NativeLibrary.GetExport(_library,"AMDTJitProfileMethodLoad");
                int status=initialize(0);
                if(status<0)throw new InvalidOperationException("AMD JIT initialize "+status);
            }
            catch{Dispose();throw;}
        }
        internal void Add(nint address,int bytes,string cpu,string kind,ulong pc)
        {
            string method=kind+"_"+pc.ToString("X")+"_"+((ulong)(nuint)address).ToString("X");
            fixed(char* name=method,owner=cpu)
            {
                var info=new Method{Address=address,Bytes=checked((uint)bytes),Name=(nint)name,Class=(nint)owner};
                int status=_load(&info);
                if(status<0)throw new InvalidOperationException("AMD JIT MethodLoad "+status+" "+method);
            }
        }
        public void Dispose()
        {
            if(_library==0)return;
            try{if(_finalize!=null)_finalize();}
            finally{NativeLibrary.Free(_library);_library=0;_load=null;_finalize=null;}
        }
    }
}

```

Le catalogue vérifie son alignement x64, initialise l’API officielle, annonce chaque image existante avec une identité unique par adresse, puis finalise et libère la bibliothèque hors de la fenêtre chronométrée. Le passage à Ready confirme que les appels MethodLoad n’ont pas retourné d’erreur. La couverture réelle reste à vérifier dans les tables AMD après collecte.


JitNatif : collecte terminée, 2 322 images / 30,0139466 s = **77,364 FPS instrumentés**. EventPipe : 476 913 événements, zéro événement perdu, trace non tronquée. Le catalogue officiel contient 2 418 fichiers JNC et un JCL avant la collecte, mais le premier rapport AMD n’en a importé aucun : JITInstance = 0. Le fait que MethodLoad réussisse ne suffisait donc pas à établir l’attribution des échantillons ; cette limite est maintenant confirmée.

- [ ] Vérifier l’import du catalogue officiel sur la collecte brute déjà réalisée.
  - [ ] Copier les seuls JCL/JNC du processus 45304 dans son dossier `ComparaisonComplete.Release.JitNatif/AMD/cpu/45304`, sans modifier les données de mesure.
  - [ ] Régénérer les trois bases dérivées AMD et écrire ici si leurs tables JIT prennent effectivement ces informations en compte.


L’import manuel du catalogue officiel n’a pas changé la table AMD : zéro JITInstance, 2 044 échantillons seulement pour le thread principal. L’enregistrement est accepté par la bibliothèque, mais ces fichiers personnalisés ne sont pas consommés par le traducteur installé dans ce protocole. Ce raccordement n’est donc pas annoncé comme une résolution de couverture ; les mesures RIP/EventPipe/PerfMon restent les données exploitables.

### Le frontend redémontre-t-il des propriétés flottantes déjà acquises dans le bloc ?

Oui : après une garde réussie sur les entrées, puis une garde réussie sur un résultat natif ordinaire, le frontend relit et reclassifie néanmoins ces mêmes registres lorsqu’ils servent à l’opération suivante. Les captures attribuent une part importante des positions natives à FMAC/FMUL/FDIV ; il faut réduire la chaîne de contrôles, pas seulement les chargements de constantes que l’hôte peut masquer.

Le remplacement conserve, uniquement pendant la construction de l’IR, les registres dont le contenu normal ou nul est déjà prouvé sur le chemin poursuivi. Toute écriture recouvrante invalide cette connaissance ; tout helper ou embranchement structuré l’efface conservativement. Les régions et continuations nouvelles repartent sans connaissance. Aucun champ d’état invité ni contrôle flottant n’est supprimé. La classification inconnue est également ramenée à l’intervalle exact des magnitudes finies normales, avec traitement explicite des deux zéros.

- [ ] Réutiliser les propriétés flottantes acquises dans un bloc SH‑4.
  - [ ] Modifier `Sh4.Compilation.Floating.Status.cs` : classification par intervalle, mémorisation après gardes et résultats natifs validés.
  - [ ] Modifier `Sh4.Compilation.Builder.cs` : invalider ces seules connaissances de compilation sur les écritures, appels et jonctions concernés.
  - [ ] Modifier `Sh4.Compilation.Constants.cs` pour distinguer la révision du frontend.
  - [ ] Créer un banc autonome de classification et de réutilisation, puis transcrire et supprimer ce seul ajout.
  - [ ] Ajouter ici le contrôle des 400 images puis les FPS du même contexte avant décision de conservation.


#### Propriétés flottantes de bloc — code avant application

```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Floating.Status.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Floating.Status.cs
@@ -6,19 +6,71 @@
 
 internal sealed partial class Sh4PortableEmitter
 {
+    private uint _ordinarySingles, _ordinaryDoubles;
+
+    private static uint OrdinaryRegisterBit(Sh4ShilParameter parameter, bool wide)
+    {
+        if (!parameter.IsRegister) return 0;
+        int offset = checked((int)parameter.GetRegisterOffset());
+        int bytes = wide ? sizeof(ulong) : sizeof(uint);
+        if (offset < Sh4ContextLayout.ExtendedFloatingRegisters ||
+            offset + bytes > Sh4ContextLayout.GeneralRegisters ||
+            (offset & (bytes - 1)) != 0) return 0;
+        return 1u << ((offset - (int)Sh4ContextLayout.ExtendedFloatingRegisters) / bytes);
+    }
+
+    private void RememberOrdinaryOperand(Sh4ShilParameter parameter, bool wide)
+    {
+        uint bit = OrdinaryRegisterBit(parameter, wide);
+        if (wide) _ordinaryDoubles |= bit;
+        else _ordinarySingles |= bit;
+    }
+
+    private void ForgetOrdinary(int offset, int bytes)
+    {
+        long end = (long)offset + bytes;
+        int start = (int)Sh4ContextLayout.ExtendedFloatingRegisters;
+        int limit = (int)Sh4ContextLayout.GeneralRegisters;
+        if (end <= start || offset >= limit) return;
+        int first = Math.Max(offset, start) - start;
+        int last = checked((int)Math.Min(end, limit)) - start;
+        int singleFirst = first / sizeof(uint), singleLast = (last + sizeof(uint) - 1) / sizeof(uint);
+        int doubleFirst = first / sizeof(ulong), doubleLast = (last + sizeof(ulong) - 1) / sizeof(ulong);
+        _ordinarySingles &= ~(uint)(((1UL << (singleLast - singleFirst)) - 1) << singleFirst);
+        _ordinaryDoubles &= ~(uint)(((1UL << (doubleLast - doubleFirst)) - 1) << doubleFirst);
+    }
+
+    private void ForgetOrdinary()
+        => _ordinarySingles = _ordinaryDoubles = 0;
+
+    private Dynarec.Value OrdinaryFloatingBits(Dynarec.Value bits, bool wide, bool allowZero)
+    {
+        Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
+        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits,
+            wide ? Constant(Sh4CompilationConstants.DoubleMagnitude) : U(Sh4CompilationConstants.FloatMagnitude), integer);
+        ulong minimum = 1UL << (wide ? Sh4CompilationConstants.DoubleFractionBits : Sh4CompilationConstants.FloatFractionBits);
+        ulong infinity = wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatInfinity;
+        Dynarec.Value lower = wide ? Constant(minimum) : U((uint)minimum);
+        Dynarec.Value length = wide ? Constant(infinity - minimum) : U((uint)(infinity - minimum));
+        Dynarec.Value ordinary = EmitBinary(Dynarec.IrOp.LessUnsigned,
+            EmitBinary(Dynarec.IrOp.Subtract, magnitude, lower, integer), length, Dynarec.DataType.I32);
+        return allowZero ? Or(ordinary, EmitBinary(Dynarec.IrOp.Equal, magnitude,
+            wide ? Constant(0UL) : U(0), Dynarec.DataType.I32)) : ordinary;
+    }
+
     private Dynarec.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
     {
-        Dynarec.Value bits = FloatingBits(parameter, wide);
-        Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
-        Dynarec.Value mask = wide ? Constant(0x7FFFFFFFFFFFFFFFUL) : U(Sh4CompilationConstants.FloatMagnitude);
-        Dynarec.Value exponentMask = wide ? Constant(0x7FF0000000000000UL) : U(Sh4CompilationConstants.FloatInfinity);
-        Dynarec.Value zero = wide ? Constant(0UL) : U(0);
-        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits, mask, integer);
-        Dynarec.Value exponent = EmitBinary(Dynarec.IrOp.And, magnitude, exponentMask, integer);
-        Dynarec.Value nonzeroExponent = Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, zero, Dynarec.DataType.I32));
-        Dynarec.Value finite = Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, exponentMask, Dynarec.DataType.I32));
-        Dynarec.Value ordinary = Binary(Dynarec.IrOp.And, nonzeroExponent, finite);
-        return allowZero ? Or(ordinary, EmitBinary(Dynarec.IrOp.Equal, magnitude, zero, Dynarec.DataType.I32)) : ordinary;
+        uint bit = OrdinaryRegisterBit(parameter, wide);
+        if (((wide ? _ordinaryDoubles : _ordinarySingles) & bit) != 0)
+        {
+            if (allowZero) return U(1);
+            Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, FloatingBits(parameter, wide),
+                wide ? Constant(Sh4CompilationConstants.DoubleMagnitude) : U(Sh4CompilationConstants.FloatMagnitude),
+                wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32);
+            return EmitBinary(Dynarec.IrOp.LessUnsigned, wide ? Constant(0UL) : U(0),
+                magnitude, Dynarec.DataType.I32);
+        }
+        return OrdinaryFloatingBits(FloatingBits(parameter, wide), wide, allowZero);
     }
 
     // Called only for status 0/Inexact; all other causes take the protected path.
@@ -97,15 +149,7 @@
         StoreState(scratch, result);
         Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
         Dynarec.Value bits = LoadState(scratch, integer);
-        Dynarec.Value mask = wide ? Constant(Sh4CompilationConstants.DoubleMagnitude) : U(Sh4CompilationConstants.FloatMagnitude);
-        Dynarec.Value exponentMask = wide ? Constant(Sh4CompilationConstants.DoubleInfinity) : U(Sh4CompilationConstants.FloatExponent);
-        Dynarec.Value zero = wide ? Constant(0UL) : U(0);
-        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits, mask, integer);
-        Dynarec.Value exponent = EmitBinary(Dynarec.IrOp.And, magnitude, exponentMask, integer);
-        Dynarec.Value ordinary = Or(EmitBinary(Dynarec.IrOp.Equal, magnitude, zero, Dynarec.DataType.I32),
-            Binary(Dynarec.IrOp.And,
-                Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, zero, Dynarec.DataType.I32)),
-                Zero(EmitBinary(Dynarec.IrOp.Equal, exponent, exponentMask, Dynarec.DataType.I32))));
+        Dynarec.Value ordinary = OrdinaryFloatingBits(bits, wide, true);
         Dynarec.Value precision = NonZero(And(status, (uint)Dynarec.FloatingStatus.Inexact));
         Dynarec.Value protectedPath = Or(Zero(ordinary), Or(
             NonZero(And(status, ~(uint)Dynarec.FloatingStatus.Inexact)),
@@ -113,6 +157,7 @@
         RequireOrdinaryFloating(Zero(protectedPath));
         PublishOrdinaryFloatingStatus(status);
         WriteFloatingBits(op.Destination, bits, wide);
+        RememberOrdinaryOperand(op.Destination, wide);
     }
 
     private bool TryEmitTypedFloating(Sh4ShilOpcode op)
@@ -133,6 +178,9 @@
                     OrdinaryFloatingOperand(op.Source2, false, true),
                     OrdinaryFloatingOperand(op.Source3, false, true)));
             RequireOrdinaryFloating(ordinary);
+            RememberOrdinaryOperand(op.Source1, false);
+            RememberOrdinaryOperand(op.Source2, false);
+            RememberOrdinaryOperand(op.Source3, false);
             EmitNativeFloating(op);
             return true;
         }
@@ -151,6 +199,7 @@
                 OrdinaryFloatingOperand(op.Source1, false, false),
                 Zero(And(bits, Sh4CompilationConstants.FloatSign)));
             RequireOrdinaryFloating(ordinary);
+            RememberOrdinaryOperand(op.Source1, false);
             EmitNativeFloating(op);
             return true;
         }
@@ -162,6 +211,8 @@
                 ordinary = Binary(Dynarec.IrOp.And, ordinary,
                     OrdinaryFloatingOperand(op.Source2, wideArithmetic, true));
             RequireOrdinaryFloating(ordinary);
+            RememberOrdinaryOperand(op.Source1, wideArithmetic);
+            if (op.Operation != shop_fsqrt) RememberOrdinaryOperand(op.Source2, wideArithmetic);
             EmitNativeFloating(op);
             return true;
         }
@@ -176,6 +227,8 @@
             OrdinaryFloatingOperand(op.Source1, wide, true),
             OrdinaryFloatingOperand(op.Source2, wide, true));
         RequireOrdinaryFloating(safe);
+        RememberOrdinaryOperand(op.Source1, wide);
+        RememberOrdinaryOperand(op.Source2, wide);
         if (!TryEmitFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
         PublishOrdinaryFloatingStatus(U(0));
         return true;

```
```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Compilation.Builder.cs
@@ -17,6 +17,7 @@
 
     private void BeginIf(Dynarec.Value condition)
     {
+        ForgetOrdinary();
         int taken = _b.CreateBlock(), next = _b.CreateBlock();
         _b.Branch(condition, taken, next);
         _joins.Push(next);
@@ -25,6 +26,7 @@
 
     private void EndIf()
     {
+        ForgetOrdinary();
         int next = _joins.Pop();
         _b.Jump(next);
         _b.SelectBlock(next);
@@ -72,6 +74,7 @@
     private Dynarec.Value CallService(Sh4CompilationConstants.Helper helper,
         Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
     {
+        ForgetOrdinary();
         if (helper is Sh4CompilationConstants.Helper.SyncSr or Sh4CompilationConstants.Helper.SyncFpscr or
             Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
             Sh4CompilationConstants.Helper.RaiseException or Sh4CompilationConstants.Helper.Fallback or
@@ -154,8 +157,11 @@
         => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));
     private void StoreState(int offset, Dynarec.Value value,
         Dynarec.Value? byteIndex = null, int spanBytes = 0)
-        => _b.Effect(Dynarec.IrOp.StoreState, value, byteIndex ?? Dynarec.Value.None, Dynarec.Value.None,
+    {
+        ForgetOrdinary(offset, byteIndex is null ? Dynarec.Bytes(value.Type) : spanBytes);
+        _b.Effect(Dynarec.IrOp.StoreState, value, byteIndex ?? Dynarec.Value.None, Dynarec.Value.None,
             immediate: checked((ulong)spanBytes), auxiliary: Field(offset, value.Type));
+    }
     private Dynarec.Value Constant(uint value) => _b.Constant(Dynarec.DataType.I32, value);
     private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
     private Dynarec.Value EmitUnary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)

```
```diff
--- src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
+++ src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Compilation.Constants.cs
@@ -65,7 +65,7 @@
     internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
     internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
     internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
-    internal const ulong FrontendRevision = 18, StateRevision = 3, HelperRevision = 9;
+    internal const ulong FrontendRevision = 19, StateRevision = 3, HelperRevision = 9;
     internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
     internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
     internal const uint HostMxcsrFlushOutput = 1u << 15;

```


Propriétés flottantes : build Release réussi, zéro avertissement/erreur. La classification native F32/F64, avec et sans zéro admis, et la reclassification après écriture d’un registre déjà connu ont été comparées à l’ancien critère par exposant. Les plages d’exposant, signes et frontières de mantisse ainsi que des motifs aléatoires sont couverts. L’invalidation des connaissances est vérifiée par recouvrement des 32 registres simples et des 16 paires. SHA Chips : `958B4081E265C324536F11B6451AD70D9B98EBACAE229C4B141DDA1A0DD027CF`. Contrôle machine de 400 images en cours, avant les FPS.

Propriétés flottantes : **237 568 cas natifs** et **2 984 recouvrements d’invalidation** passent. Les 400 images donnent exactement les empreintes état/image complètes de la référence. La mesure FPS chauffée de 30 secondes est lancée, sans analyse ou compilation concurrente.


Propriétés flottantes : **95,141 FPS** (2 855 / 30,0081902 s), contre 91,054 avant, soit +4,49 % sur ces passages. La cible utilisateur n’est pas atteinte. Le changement est conservé pour la suite, avec contrôle fonctionnel exact ; un contrôle alterné restera nécessaire pour attribuer précisément tout l’écart.

### Compter les véritables reprises et chronométrer les unités

Les positions natives ne constituent ni un compteur d’entrées ni un chronométrage exact par instruction. Le catalogue AMD n’a pas résolu sa sous-couverture. Le complément suivant est une instrumentation temporaire de diagnostic, indépendante des FPS de référence : compteurs exacts d’Invoke/Install et motifs de retour, comptage des callbacks et échantillonnage de leurs cycles CPU, temps des lots AICA et de la livraison vidéo. Les sommes inclusives et les estimations de callbacks seront présentées comme telles ; elles ne seront pas additionnées abusivement.

- [ ] Compléter la mesure des reprises et des composants dans un build de diagnostic.
  - [ ] Créer temporairement `Common/Dynarec/Runtime/Dynarec.Profiling.cs` : compteurs par contexte et cycles du thread Windows, export uniquement après la fenêtre.
  - [ ] Modifier temporairement `Dynarec.Execution.cs` et les callbacks Dreamcast pour compter Invoke, Install, les motifs de retour et les appels réels ; aucune logique d’émulation modifiée.
  - [ ] Modifier temporairement les points d’entrée de lots AICA et de publication vidéo pour leurs durées inclusives.
  - [ ] Modifier le seul banc pour remettre les compteurs à zéro après chauffe et écrire leur export après chronométrage.
  - [ ] Ajouter ici les résultats des deux moteurs, puis retirer entièrement l’instrumentation de production et reconstruire avant toute nouvelle mesure FPS.


### Rétablir les tableaux FPS Markdown

- [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : retirer les lignes vides entre deux lignes de tableau, sans changer le contenu des cellules.

Réparation : 158 séparations vides supprimées ; 195 lignes de tableau vérifiées à huit colonnes. Tous les contenus non vides sont strictement conservés.


### Compléter la comparaison sur le build actuel, sans changer Common

L’instrumentation Common proposée ci-dessus n’est pas appliquée. Les sources d’émulation restent inchangées pendant la comparaison.

- [x] Modifier `Temporary/Dreamcast.Profile.Run.ps1` : identifier explicitement les collectes comme diagnostics, sans publication dans les références FPS.
- [ ] Créer les relevés `Profiling/Surcouts/Interpreter/ComparaisonComplete.Release.Actuel` : PerfMon, AMD et EventPipe sur le build actuel.
- [ ] Ajouter ici les premiers résultats interpréteur dès leur disponibilité.
- [ ] Créer les relevés `Profiling/Surcouts/Dynarec/ComparaisonComplete.Release.Actuel` avec le même build et protocole.
- [ ] Ajouter ici les analyses comparées et leur attribution aux routes effectivement actives.


### Vérifier l’utilité de ResumeProtectedFloating, sans modification des sources

- [x] Ajouter ici la comparaison avant/après du chemin protégé et les observations des images natives déjà capturées.

**Effet concret dans le code :** avant, les opérations ordinaires et protégées étaient émises dans deux branches BeginIf/EndIf avec une jonction. Le helper FloatProtected déclare des écritures étendues de l’état invité. L’ancien ForwardLocals perdait les valeurs à toute frontière de bloc ; le suivi entre blocs ajouté depuis reste conservateur à une jonction dont une branche appelle ce helper. Avec RequireOrdinaryFloating, le chemin ordinaire continue dans le même bloc IR ; seul le refus publie la continuation qui exécute le traitement protégé puis la suite. Cette transformation retire donc des branches/jonctions et des pertes d’informations du parcours courant ; elle ne supprime pas le traitement protégé nécessaire aux cas flottants particuliers.

**Présence réelle dans le relevé existant :** `ComparaisonComplete.Release.JitNatif`, 2 385 images SH-4 de type region aux deux bornes. Avec le codage actuel (ResumeKinds=34, ResumeProtectedFloating=33), deux continuations de type ResumeWrite et **zéro continuation ResumeProtectedFloating**, après chauffe comme en fin de fenêtre. La liste EventPipe Trace.Functions ne contient pas FloatProtected. L’absence d’échantillon ne constitue pas un compteur exact, mais l’absence d’une image protégée aux deux bornes, dans ce cache stable, confirme que ce relevé ne montre pas de reprise protégée installée/conservée. Ce sont les effets sur le chemin ordinaire, et non une accélération du helper protégé, qui pourraient y bénéficier.

**Limite de la démonstration de performance :** le premier lot flottant avait donné 67,354 contre 66,286 FPS (+1,61 %), sans comparaison alternée isolant cette transformation. Le bénéfice structurel est établi dans le code ; le gain FPS attribuable à ces constantes et au mécanisme associé n’est pas établi. Ce changement ne peut pas être présenté comme la solution à l’écart restant. Aucun contrôle FPSCR ni cas protégé n’est supprimé ici. Aucun fichier source ni build modifié lors de cette vérification.


### Audit demandé : tables d’opcodes et calculs précalculables

- [x] Compléter cet audit dans ce document, sans changement Common.
  - [x] Ajouter les usages vérifiés des tables SH-4, ARM7DI, DSP et synthèse AICA, en distinguant initialisation, compilation et exécution répétée.
  - [x] Ajouter pour chaque calcul borné manquant le remplacement possible et son coût mémoire ; écarter explicitement les calculs dynamiques ou déjà déplacés hors de l’exécution.
  - [x] Ajouter la conclusion sur les remplacements justifiés par les chemins réellement utilisés, avant toute modification des sources.

Premières vérifications : SH-4 possède une table complète de 65 536 descripteurs construite une seule fois, utilisée dans l’interpréteur et le décodeur dynarec. FSCA lit une table de 65 536 couples sinus/cosinus ; MathF.Sin/Cos n’est présent que derrière NATIVE_FSCA. Dans la synthèse AICA, les Pow repérés construisent VolumeLut, TlLut et PlfoScales dans le constructeur statique : ils ne sont pas recalculés à chaque échantillon. ARM7DI utilise des conditions et comptages précalculés dans l’interpréteur ; les rotations d’immédiats et PopCount du frontend dynarec sont calculés pendant la compilation, pas à chaque exécution native. Les entrées FTRV (matrice/vecteur) sont dynamiques : une table de résultats n’est pas justifiée par cette lecture.


#### Résultat de l’audit des tables : usages et remplacements possibles

| Chemin vérifié | Travail déjà évité | Travail encore présent / décision |
|---|---|---|
| SH-4, `Sh4.Opcode.Table.cs`, `Sh4.Interpreter.Execution.cs`, `Sh4.Decoder.cs` | Les 65 536 opcodes ont un descripteur construit à l’initialisation. L’interpréteur indexe directement ce tableau ; le décodeur dynarec lit le même descripteur. | Pas de nouvelle table de décodage identique à ajouter. Les opérandes et effets d’exécution dépendent des registres/mémoire courants. |
| SH-4 FSCA, `Sh4.Rom.cs`, `Sh4.Interpreter.Fpu.cs`, `Sh4.Dynarec.Frontend.cs` | 65 536 couples binaires32 sinus/cosinus, soit 512 Kio de données, exposés aussi à la lecture native. | Les appels trigonométriques repérés sont conditionnés par NATIVE_FSCA ; aucun DefineConstants de ce nom trouvé dans le projet Chips et ses props/targets examinés. La route normale lit la table existante. |
| SH-4 FTRV, `Sh4.Interpreter.Fpu.Transform.cs` | Calcul regroupé SIMD, pas de nouveau décodage d’opcode dans la routine. | Matrice et vecteur dynamiques. Une table exhaustive de leurs résultats n’est pas une alternative bornée raisonnable. |
| ARM7DI interpréteur, `Arm7Di.cs`, `Arm7Di.Interpreter.cs` | ConditionMasks et CpuBitsSet sont utilisés ; le décodage utilise une empreinte de 12 bits de l’opcode et des dispatchers groupés. | Une table de 4 096 pointeurs de handlers coûterait 32 Kio en x64, hors objets délégués. Elle pourrait retirer des étages de dispatch mais ajouterait un appel indirect ; aucun gain établi sans examiner le code JIT et mesurer ce chemin. Ce n’est pas une table de résultats des calculs ARM. |
| ARM7DI dynarec, `Arm7Di.Compilation.Compiler.cs`, `.Shifter.cs`, `.Transfers.cs` | Les rotations des immédiats et PopCount des listes de registres sont calculés dans le frontend, à la compilation. Le code natif reçoit leurs constantes. | Mettre ces calculs dans une table ne retirerait aucune opération de l’exécution native chauffée. Ne pas les présenter comme un goulot d’exécution. |
| AICA DSP décodage, `Aica.Dsp.cs`, `Aica.Dsp.Interpreter.cs` | Les 128 instructions sont décodées dans DecodedProgram lorsque State.Dirty est vrai ; l’interpréteur réutilise cette représentation et le compilateur la consomme. | Aucun décodage complet renouvelé par instruction et par échantillon dans la route vérifiée. |
| AICA volumes/enveloppes/modulation, `Aica.Sound.Generator.cs`, `.Tables.cs`, `.Mixer.cs`, `.Envelope.cs`, `.Lfo.cs` | VolumeLut, TlLut, PlfoScales, AegAttackSamples, AegDsrSamples et QTable évitent puissances et conversions répétées ; les constructions coûteuses sont statiques. | Ne pas recopier ces tables ni remplacer leur initialisation par une nouvelle couche. UpdatePitch ne fait que masques/décalages à la mise à jour des paramètres. |

**Calculs bornés encore exécutés, sans table complète :**

1. **DSP Unpack** (`Aica.Dsp.Sample.Format.cs/Unpack`, `.Compilation.Program.cs/UnpackSample`) : l’entrée est un ushort et le résultat ne dépend que de ses 16 bits. Une table exacte de 65 536 int coûterait **256 Kio** ; elle remplacerait l’extraction signe/exposant/mantisse, les sélections et décalages par une lecture indexée. Le frontend dynarec devrait lire ce même tableau dans un espace mémoire immuable propre à AICA, sans callback ni ajout Common. Le DSP est arrêté dans le contexte MK Gold examiné : cette amélioration ne peut pas expliquer les FPS de ce passage. Le gain ne peut être affirmé sans tenir compte de la localité des lectures de la table.
2. **DSP Pack / CountLeadingZeros** : l’interpréteur emploie BitOperations.LeadingZeroCount ; le frontend construit cinq étapes de comparaison/sélection. Une table complète des valeurs 24 bits coûterait **32 Mio** en ushort : disproportionnée. Une table de 256 comptes de zéros peut réduire ce sous-calcul mais exige encore de sélectionner l’octet ; cela relève du chemin DSP actif, pas d’une justification pour modifier Common maintenant.
3. **Formes d’onde LFO** (`Aica.Sound.Generator.Lfo.cs/CalcAlfo`, `CalcPlfo`) : quatre fonctions de phase byte, dont le pseudo-aléatoire déterministe `(State * RandomFactor + RandomTerm) & 255`. Une table brute complète coûte **1 Kio** ; une table de pas PLFO combinant 8 profondeurs × 4 formes × 256 phases coûte **32 Kio**. Elle retire les calculs des formes mais pas l’avancement de phase, les échéances et la lecture du pas. Les méthodes sont déjà sélectionnées par les tableaux de délégués existants. L’indexation supplémentaire et le coût mémoire doivent être comparés au petit calcul actuel avant de retenir un changement.
4. **ADPCM** (`Aica.Sound.Generator.Adpcm.cs/DecodeAdpcm`) : les coefficients sont déjà en table de huit entrées. Le delta et le prochain quantificateur dépendent de 8 codes et du quantificateur borné 127..24 576 : **195 600 couples** précalculables, soit **782 400 octets** avec deux ushort. Restent le signe, l’échantillon précédent et le clamp final. Ce remplacement échange deux multiplications entières contre une table d’environ 764 Kio ; il ne constitue donc pas un gain automatiquement acquis.

**Conclusion de cet audit :** les tables d’opcodes SH-4 et les tables numériques audio usuelles ne manquent pas. Des conversions/formes bornées supplémentaires sont précalculables ; elles sont identifiées ci-dessus avec leurs coûts au lieu de déclarer arbitrairement qu’elles seront plus rapides. Aucune table géante de résultats dynamiques, aucune modification Common et aucune nouvelle optimisation de production n’ont été ajoutées. Les remplacements possibles ne sont pas déclarés solutions à la régression globale ; leur activité dans le profil est une condition avant de les prioriser.


### Application demandée des tables AICA, puis campagne Optimisation 1

- [x] Appliquer les tables AICA sans changer Common.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Sample.Format.cs` selon le remplacement complet ci-dessous.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs` selon le remplacement complet ci-dessous.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs` selon le remplacement complet ci-dessous.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Program.cs` selon le remplacement complet ci-dessous.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/SoundGenerator/Aica.Sound.Generator.Lfo.cs` selon le remplacement complet ci-dessous.
  - [x] Modifier ou créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Sound.Generator.Lfo.Tables.cs` selon le remplacement complet ci-dessous.
- [x] Modifier `Tests.Machines.FPS.Reference.md` : retirer les lignes d’essais Dreamcast, conserver les références et remettre les six résultats Optimisation 1 en attente.
- [x] Construire les configurations Debug, DebugOptimized et Release dans Current.
- [x] Écrire chaque mesure des six modes dans Optimisation 1, au fur et à mesure.

La table DSP est partagée immuable entre instances, mappée en lecture seule dans chaque runtime propriétaire. Son adressage est borné au ushort et elle utilise LoadMemory existant, sans nouveau service C# ni changement Common. Les vues empruntées sont libérées par la durée de vie existante du frontend ; le tableau managé épinglé reste propriétaire de son stockage. Les formes LFO sont identiques aux quatre formules précédentes ; la phase, les échéances et les facteurs de profondeur restent inchangés. Aucun format de sauvegarde modifié.

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Sample.Format.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Sample.Format.cs
@@ -16,7 +16,26 @@
         return (ushort)value;
     }
 
-    internal static int Unpack(ushort value)
+    internal static int Unpack(ushort value) => SampleUnpackTable.Values[value];
+
+    private static class SampleUnpackTable
+    {
+        internal static readonly int[] Values = Create();
+        internal static nint Address
+        {
+            get { fixed (int* values = Values) return (nint)values; }
+        }
+
+        private static int[] Create()
+        {
+            var values = GC.AllocateArray<int>(ushort.MaxValue + 1, pinned: true);
+            for (int value = 0; value < values.Length; value++)
+                values[value] = UnpackValue((ushort)value);
+            return values;
+        }
+    }
+
+    private static int UnpackValue(ushort value)
     {
         int sign = (value >> 15) & 1;
         int exponent = (value >> 11) & 0xf;

```

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs
@@ -7,10 +7,11 @@
     private const int PortableBlockSteps = 16;
     private const int PortableServiceStride = 2;
 
-    private enum PortableSpace : ulong { State = 1, Data, Ram, Program }
+    private enum PortableSpace : ulong { State = 1, Data, Ram, Program, SampleUnpack }
     private const int PortableSteps = 128;
     private const int PortableProgramBytes = PortableSteps * 4 * sizeof(uint);
     private const int PortablePageShift = 12;
+    private const int PortableSampleTableBits = 18;
     private const string PortableFrontendId = "8c0618da-d383-4283-bda4-d750f4c20948";
     private const string PortableStateError = "Invalid AICA DSP native state.";
 }

```

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs
@@ -12,7 +12,7 @@
     {
         private readonly AicaDsp _owner;
         internal static readonly Dynarec.TranslationIdentity FrontendIdentity =
-            new(new Guid(PortableFrontendId), 5, 3, 1);
+            new(new Guid(PortableFrontendId), 6, 3, 1);
         private readonly record struct View(BorrowedMemory Storage, bool Word);
         private readonly Dictionary<PortableSpace, View> _views = [];
         private readonly int _thread = Environment.CurrentManagedThreadId;
@@ -39,23 +39,32 @@
                 AddView(PortableSpace.State, (nint)_owner.StateAddress, sizeof(DspState), false);
                 AddView(PortableSpace.Data, (nint)_owner._aica.Memory.DspData, sizeof(AicaDspData), false);
                 AddView(PortableSpace.Ram, (nint)_owner._aica.Port.Ram, checked((int)(_ramMask + 1)), true);
+                AddView(PortableSpace.SampleUnpack, SampleUnpackTable.Address,
+                    (ushort.MaxValue + 1) * sizeof(int), false);
                 _execution = new();
                 _memory = new(_execution,
                 [
                     new((ulong)PortableSpace.State, PortablePageShift, PortablePageShift),
                     new((ulong)PortableSpace.Data, PortableDataAddressBits, PortableDataAddressBits),
                     new((ulong)PortableSpace.Ram, ramBits, PortablePageShift),
-                    new((ulong)PortableSpace.Program, PortablePageShift, PortablePageShift)
+                    new((ulong)PortableSpace.Program, PortablePageShift, PortablePageShift),
+                    new((ulong)PortableSpace.SampleUnpack, PortableSampleTableBits, PortableSampleTableBits)
                 ]);
                 foreach (var pair in _views)
                 {
-                    int pageShift = pair.Key == PortableSpace.Data
-                        ? PortableDataAddressBits : PortablePageShift;
+                    int pageShift = pair.Key == PortableSpace.SampleUnpack
+                        ? PortableSampleTableBits : pair.Key == PortableSpace.Data
+                            ? PortableDataAddressBits : PortablePageShift;
                     int pageBytes = 1 << pageShift;
                     Memory<byte> memory = pair.Value.Storage.Memory;
                     for (int offset = 0; offset < memory.Length; offset += pageBytes)
-                        _memory.MapRam((ulong)pair.Key, (ulong)offset,
-                            memory.Slice(offset, Math.Min(pageBytes, memory.Length - offset)));
+                    {
+                        Memory<byte> page = memory.Slice(offset, Math.Min(pageBytes, memory.Length - offset));
+                        if (pair.Key == PortableSpace.SampleUnpack)
+                            _memory.MapRom((ulong)pair.Key, (ulong)offset, page);
+                        else
+                            _memory.MapRam((ulong)pair.Key, (ulong)offset, page);
+                    }
                 }
                 _services = CreateServices();
                 _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),

```

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Program.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Compilation.Program.cs
@@ -149,14 +149,12 @@
         }
         private Dynarec.Value UnpackSample(Dynarec.Value value)
         {
-            Dynarec.Value sign = And(Shr(value, 15), 1);
-            Dynarec.Value exponent = And(Shr(value, 11), 15);
-            Dynarec.Value result = Or(Shl(And(value, 0x7FF), 11), Shl(sign, 22));
-            Dynarec.Value large = B(Dynarec.IrOp.LessUnsigned, U(11), exponent);
-            result = Choose(large, result, Xor(result, U(1u << 22)));
-            exponent = Choose(large, U(11), exponent);
-            result = Sign(Or(result, Shl(sign, 23)), 24);
-            return B(Dynarec.IrOp.ShiftArithmetic, result, exponent);
+            Dynarec.Value index = Shl(And(value, ushort.MaxValue), 2);
+            Dynarec.Value address = Unary(Dynarec.IrOp.ZeroExtend, index, Dynarec.DataType.I64);
+            return _builder.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, address,
+                immediate: (ulong)Snapshot(false), high: (ulong)Snapshot(true),
+                auxiliary: _builder.AddMemoryAccess(new(
+                    (ulong)PortableSpace.SampleUnpack, sizeof(int), sizeof(int), false, false)));
         }
 
         internal Dynarec.IrRegion Compile(ReadOnlySpan<Instruction> program, ReadOnlySpan<byte> snapshot)

```

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/SoundGenerator/Aica.Sound.Generator.Lfo.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/SoundGenerator/Aica.Sound.Generator.Lfo.cs
@@ -59,48 +59,12 @@
         internal void SetStartValue(uint value) => StartValue = value;
 
         internal void CalcAlfo(LfoType type)
-        {
-            uint value = 0;
-            switch (type)
-            {
-                case LfoType.Sawtooth:
-                    value = State;
-                    break;
-                case LfoType.Square:
-                    value = (State & 0x80) != 0 ? 255u : 0u;
-                    break;
-                case LfoType.Triangle:
-                    value = (uint)((State & 0x7f) ^ ((State & 0x80) != 0 ? 0x7f : 0));
-                    value <<= 1;
-                    break;
-                case LfoType.Random:
-                    value = (State * RandomFactor + RandomTerm) & 0xff;
-                    break;
-            }
-            Alfo = (byte)(value >> AlfoShift);
-        }
+            => Alfo = (byte)(LfoWaveforms[((int)type << 8) | State] >> AlfoShift);
 
         internal void CalcPlfo(LfoType type)
-        {
-            uint value = 0;
-            switch (type)
-            {
-                case LfoType.Sawtooth:
-                    value = State;
-                    break;
-                case LfoType.Square:
-                    value = (State & 0x80) != 0 ? 0xffu : 0u;
-                    break;
-                case LfoType.Triangle:
-                    value = (uint)((State & 0x7f) ^ ((State & 0x80) != 0 ? 0x7f : 0));
-                    value <<= 1;
-                    break;
-                case LfoType.Random:
-                    value = (State * RandomFactor + RandomTerm) & 0xff;
-                    break;
-            }
-            PlfoStep.Full = (uint)PlfoScales[(int)PlfoScale, (byte)value];
-        }
+            => PlfoStep.Full = (uint)PlfoScales[(int)PlfoScale,
+                LfoWaveforms[((int)type << 8) | State]];
+
     }
 }
 

```

```diff
--- src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Sound.Generator.Lfo.Tables.cs
+++ src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Sound.Generator.Lfo.Tables.cs
@@ -0,0 +1,21 @@
+namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;
+
+internal sealed unsafe partial class AicaSoundGenerator
+{
+    private static readonly byte[] LfoWaveforms = CreateLfoWaveforms();
+
+    private static byte[] CreateLfoWaveforms()
+    {
+        var values = new byte[4 * 256];
+        for (int phase = 0; phase < 256; phase++)
+        {
+            values[((int)LfoType.Sawtooth << 8) | phase] = (byte)phase;
+            values[((int)LfoType.Square << 8) | phase] = (byte)((phase & 0x80) != 0 ? 255 : 0);
+            values[((int)LfoType.Triangle << 8) | phase] =
+                (byte)(((phase & 0x7f) ^ ((phase & 0x80) != 0 ? 0x7f : 0)) << 1);
+            values[((int)LfoType.Random << 8) | phase] =
+                unchecked((byte)((uint)phase * RandomFactor + RandomTerm));
+        }
+        return values;
+    }
+}

```

Table FPS Dreamcast nettoyée à la demande : 33 lignes d’essais retirées de ce tableau. Leurs mesures et corrections restent dans ce document et les résultats JSON existants. Optimisation 1 attend les six nouveaux passages après build.


### Classement demandé de PortableSpace

- [x] Supprimer la déclaration de l’enum dans `Constants/Aica.Dsp.Portable.Constants.cs`.
- [x] Créer `Enums/Aica.Dsp.Portable.Space.cs` avec le même enum privé dans la classe partielle AicaDsp, sans changer ses valeurs.
- [x] Reconstruire les builds de campagne après ce déplacement.

Enum PortableSpace déplacé dans Enums/Aica.Dsp.Portable.Space.cs, privé et avec les mêmes valeurs.

Les trois builds après déplacement réussissent sans avertissement ni erreur.

Debug : SHA Chips `85337EB88B753F1A2571AF2D49D74BDCD9B638F2463DCF44B40BB70D8CBADE32`.
DebugOptimized : SHA Chips `778C0C9D5BE9566E9D800B4E4EFEA130539576101BF9A9A7B19F27DBDF89714E`.
Release : SHA Chips `6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C`.

Enum classé dans `Enums/Aica.Dsp.Portable.Space.cs` :
```csharp
namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private enum PortableSpace : ulong { State = 1, Data, Ram, Program, SampleUnpack }
}
```

Tables AICA, Optimisation 1 : **Debug Interpreter : 10.683 FPS**, 321 images / 30.048711599999997 s. SHA Chips : 85337EB88B753F1A2571AF2D49D74BDCD9B638F2463DCF44B40BB70D8CBADE32. Résultat : Dreamcast.Optimisation1.Tables.Debug.Interpreter.json. Case inscrite immédiatement après le passage.

Tables AICA, Optimisation 1 : **Debug Dynarec : 30.671 FPS**, 921 images / 30.0288036 s. SHA Chips : 85337EB88B753F1A2571AF2D49D74BDCD9B638F2463DCF44B40BB70D8CBADE32. Résultat : Dreamcast.Optimisation1.Tables.Debug.Dynarec.json. Case inscrite immédiatement après le passage.

Tables AICA, Optimisation 1 : **DebugOptimized Interpreter : 85.509 FPS**, 2566 images / 30.008605199999998 s. SHA Chips : 778C0C9D5BE9566E9D800B4E4EFEA130539576101BF9A9A7B19F27DBDF89714E. Résultat : Dreamcast.Optimisation1.Tables.DebugOptimized.Interpreter.json. Case inscrite immédiatement après le passage.

Tables AICA, Optimisation 1 : **DebugOptimized Dynarec : 84.398 FPS**, 2532 images / 30.0008499 s. SHA Chips : 778C0C9D5BE9566E9D800B4E4EFEA130539576101BF9A9A7B19F27DBDF89714E. Résultat : Dreamcast.Optimisation1.Tables.DebugOptimized.Dynarec.json. Case inscrite immédiatement après le passage.

Tables AICA, Optimisation 1 : **Release Interpreter : 90.802 FPS**, 2725 images / 30.010402999999997 s. SHA Chips : 6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C. Résultat : Dreamcast.Optimisation1.Tables.Release.Interpreter.json. Case inscrite immédiatement après le passage.

Tables AICA, Optimisation 1 : **Release Dynarec : 90.864 FPS**, 2726 images / 30.0008171 s. SHA Chips : 6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C. Résultat : Dreamcast.Optimisation1.Tables.Release.Dynarec.json. Case inscrite immédiatement après le passage.

Campagne Optimisation 1 terminée : six résultats écrits successivement, mêmes empreintes initiales état/image et même DLL pour les deux moteurs de chaque configuration. Trois builds sans avertissement ni erreur. Release dynarec 90,864 FPS, contre 95,141 sur le passage précédent (environ −4,49 % entre ces passages) ; aucun gain global des tables n’est donc revendiqué. Ces relevés uniques ne suffisent pas à attribuer l’écart aux tables. Le DSP est arrêté dans les six résultats ; sa nouvelle table ne peut pas accélérer le programme DSP sur ce contexte. Les lignes d’essais ont été retirées uniquement du tableau FPS, leurs traces restent dans ce document. Aucun commit.

- [x] Modifier `Tests.Machines.FPS.Reference.md` : retirer la ligne vide terminale signalée par git diff --check.


## Deux chantiers demandés après Optimisation 1 — ordre strict

- [ ] 1. Corriger les pertes du circuit complet en interpréteur, dont Debug.
  - [x] Ajouter ici la route active vérifiée depuis ManagedCore.RunFrame : ExecuteDreamcastFrame → DreamcastEmulator.Render → Run/RunInternal → exécuteur interpréteur ; les échéances passent par UpdateSystemInterrupts → Sh4Scheduler.Tick/HandleCallback → callbacks board, dont DreamcastAudioClock.AdvanceTo → API Aica.AdvanceArm7 → ARM7DI/timers/synthèse/DSP. Après retour d’exécution : livraison audio puis publication de l’image dans ManagedCore.
  - [x] Modifier temporairement `Benchmarks/Dreamcast.Fps.Reference.cs` pour séparer le temps réel d’exécution de la machine et la publication finale via le callback IEmulatorCore existant ; écrire les agrégats après mesure, sans changer l’émulation ni Common.
  - [ ] Ajouter ici les résultats des configurations interpréteur et l’analyse des routes complètes ; compléter les profils existants là où l’attribution reste insuffisante.
  - [ ] Ajouter ici les corrections complètes justifiées par les coûts et la comparaison avec l’ancien commit/Flycast, puis appliquer uniquement ces corrections dans les fichiers concernés.
  - [ ] Ajouter ici les builds et résultats demandés après correction, puis restaurer le banc et retirer ses seuls instruments temporaires.
- [ ] 2. Reprendre Common Dynarec dans son ensemble, après le circuit interpréteur.
  - [ ] Ajouter ici l’examen complet compilation/optimisation/allocation/émission/exécution/cache/dispatch et des trois backends, en distinguant ses coûts de ceux des frontends et de la board.
  - [ ] Écrire puis appliquer les remplacements génériques complets nécessaires, réutilisant les mécanismes existants ; aucune politique de machine ou puce dans Common.
  - [ ] Ajouter ici les validations et comparaisons interpréteur/dynarec à protocole identique, sans déclarer une reconstruction terminée tant que son bénéfice et son fonctionnement restent non établis.

### 1.1. La publication de l’image fait-elle attendre ou recalculer une part importante du circuit ?

**Pourquoi cette question est ouverte :** dans l’ancien profil interpréteur Contrats, 2 749 des 19 765 échantillons EventPipe du thread principal ont PublishDreamcastVideo comme feuille (environ 13,91 %). Ce sont des positions de pile, pas un temps CPU exact ni un nombre d’appels. Le profil de positions machine ne donne qu’environ 1,92 % dans la catégorie Board ; la différence interdit d’attribuer directement ces 13,91 % à du calcul géré.

**Route vérifiée, toutes les étapes :** banc Frame → ManagedCore.RunFrame → exécution complète de la machine → ManagedCore.PublishDreamcastVideo → aucun presenter partagé dans ce banc → DreamcastVideoOutput.Capture → ReadPixels (_directXrgb) → API Holly.FrameOutput.ReadVideoFrame → module PowerVR2 PvrDx11Renderer.ReadVideoFrame → TryMapFrame → CopyCaptureToStaging → DeviceContext.CopyResource (ou DrawCaptureTexture + CopyResource) → Map(Read, MapFlags.None) → CopyMappedFrame → Unmap dans finally → VideoFrame. CopyMappedFrame alloue le tampon destination si absent et parcourt les pixels en scalaire pour forcer l’alpha à 255. MapFlags.None peut attendre la fin de la copie GPU. Il reste à séparer ce temps réel de celui de l’exécution des puces ; aucune suppression de rendu ou lecture d’image n’est appliquée.

### Lecture des autres indices, sans les transformer en défauts acquis

L’ancien profil mentionne Monitor.Enter_Slowpath sous ARM7DI.RunSelected, mais les événements de contention ne totalisent que 0,5452 ms : ces échantillons ne prouvent pas des secondes d’attente sur PortableGate. Le callback audio est synchronisé et groupé par 16 échantillons ; il inclut ARM7DI, les timers, la synthèse et éventuellement le DSP. Le DSP est arrêté dans le contexte mesuré. Aucune de ces unités n’est déclarée correcte ou responsable sur cette seule base.

Instrumentation temporaire du seul banc :
```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
@@ -1,4 +1,5 @@
 using System.IO;
+using RetroMediaLab.Emulation.Interfaces;
 using System.Diagnostics;
 using System.Globalization;
 using System.Reflection;
@@ -20,6 +21,12 @@
     private const string Root = "artifacts/Tests_Machines/Sega/Dreamcast";
     private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
     private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
+    private static readonly bool MeasureCircuitPhases =
+        Environment.GetEnvironmentVariable("RML_MEASURE_PHASES") == "1";
+    private static bool _phaseCollect;
+    private static long _phaseExecutionTicks, _phaseVideoTicks, _phaseFrames, _phaseBoundary;
+    private static readonly Action MarkVideoBoundary = static () => _phaseBoundary = Stopwatch.GetTimestamp();
+
     private static T Private<T>(object instance, string name)
         => (T)instance.GetType().GetField(name, Hidden)!.GetValue(instance)!;
 
@@ -86,7 +93,18 @@
     private static object? _deadlineDiagnostic;
     private static void Frame(ManagedCore core)
     {
-        core.RunFrame();
+        if (MeasureCircuitPhases && _phaseCollect)
+        {
+            long begin = Stopwatch.GetTimestamp();
+            _phaseBoundary = 0;
+            ((IEmulatorCore)core).RunFrame(MarkVideoBoundary);
+            long end = Stopwatch.GetTimestamp();
+            if (_phaseBoundary == 0) throw new InvalidOperationException("Missing video boundary.");
+            _phaseExecutionTicks += _phaseBoundary - begin;
+            _phaseVideoTicks += end - _phaseBoundary;
+            _phaseFrames++;
+        }
+        else core.RunFrame();
         if(Volatile.Read(ref _deadlineExpired)!=0)
             throw new TimeoutException("Dreamcast benchmark deadline: "+JsonSerializer.Serialize(_deadlineDiagnostic));
         while(core.TryDequeueAudio(out _)) {}
@@ -205,10 +223,13 @@
                     Thread.Sleep(20);
                 }
             }
+            _phaseExecutionTicks = _phaseVideoTicks = _phaseFrames = 0;
+            _phaseCollect = MeasureCircuitPhases;
             var timer=Stopwatch.StartNew();
             if(fixedFrames>0){for(int i=0;i<fixedFrames;i++)Frame(core);}
             else while(timer.Elapsed.TotalSeconds<30)Frame(core);
             timer.Stop();
+            _phaseCollect = false;
             _collectNative = false;
             if (profileDirectory is not null)
             {
@@ -230,6 +251,12 @@
             double fps=frames/timer.Elapsed.TotalSeconds;
             Capture(core.LatestVideoFrame!,$"Dreamcast.MortalKombatGold.Optimisation1.Final.{configuration}.{mode}");
             var result=new {Machine="Dreamcast",Commit=commit,Configuration=configuration,Mode=mode,Frames=frames,Seconds=timer.Elapsed.TotalSeconds,Fps=fps,WarmupSeconds=fixedFrames>0?0:10,ValidForReference=fixedFrames<=0 && (args.Length<=3 || args[3]!="diagnostic"),
+                CircuitPhases = MeasureCircuitPhases ? new {
+                    Frames = _phaseFrames, Frequency = Stopwatch.Frequency,
+                    ExecutionSeconds = (double)_phaseExecutionTicks / Stopwatch.Frequency,
+                    PublicationSeconds = (double)_phaseVideoTicks / Stopwatch.Frequency,
+                    Kind = "Wall time; execution includes audio delivery before video; publication includes GPU waits and copying; not CPU-exclusive"
+                } : null,
                 ValidationFrames=fixedFrames,
                 FinalMachineStateSha256=fixedFrames>0?GuestStateHash(core,ownedMachine,expected.RootElement.GetProperty("StateVersion").GetInt32()):null,
                 FinalVideoSha256=fixedFrames>0?Hash(core.LatestVideoFrame.Pixels.Span):null,
@@ -256,6 +283,7 @@
         catch(Exception error){File.WriteAllText(resultPath+".Failure.json",JsonSerializer.Serialize(new{Machine="Dreamcast",Configuration=configuration,Mode=mode,Commit=commit,ChipsSha256=Hash(File.ReadAllBytes(typeof(Sh4Machine).Assembly.Location)),Error=error.ToString()}));Console.Error.WriteLine(error);return 1;}
         finally
         {
+            _phaseCollect = false;
             _collectNative = false;
             _observedMachine = null;
             try { if(watchdog is not null) watchdog.DisposeAsync().AsTask().GetAwaiter().GetResult(); }

```

Correction du banc temporaire : IEmulatorCore appartient à `RetroMediaLab.Emulation.Sega.Common.Interfaces`, et non au namespace Interfaces du SDK. Import corrigé ; aucun contrat ni accès rendu public.

Diagnostic de frontière Release interpréteur (pas une référence FPS) : {"Frames": 2582, "Frequency": 10000000, "ExecutionSeconds": 25.7974155, "PublicationSeconds": 4.206094599999999, "Kind": "Wall time; execution includes audio delivery before video; publication includes GPU waits and copying; not CPU-exclusive"}. Temps total 30.0055122 s ; SHA Chips 6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C.


- [ ] Compléter la mesure du circuit dans le seul banc.
  - [x] Créer temporairement `Benchmarks/Dreamcast.Fps.Circuit.Routes.cs` : entourer les callbacks déjà enregistrés du scheduler par des compteurs/durées, préserver arguments, retours, ordre et génération ; restaurer les délégués dans Dispose/finally.
  - [x] Modifier le projet du banc et son Main pour installer ces sondes avant chauffe, remettre les compteurs à zéro après chauffe et exporter après mesure ; aucune modification des puces ni de Common.
  - [ ] Ajouter ici les résultats des routes interpréteur ; distinguer durées inclusives et temps hors callbacks, sans additionner les imbrications.
  - [ ] Retirer le nouveau fichier temporaire, restaurer le projet et le banc, puis reconstruire leurs exécutables après transcription des résultats.

```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Circuit.Routes.cs
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Circuit.Routes.cs
@@ -0,0 +1,109 @@
+using System.Collections;
+using System.Diagnostics;
+using System.Reflection;
+using System.Runtime.InteropServices;
+using RetroMediaLab.Chips.Common.Timing;
+using RetroMediaLab.Chips.CPU.Hitachi.SH4;
+
+internal static partial class DreamcastFpsReference
+{
+    private sealed class CircuitRoutes : IDisposable
+    {
+        private sealed class Route
+        {
+            internal required int Slot;
+            internal required string Name;
+            internal required ChipSchedulerCallback Original;
+            internal ChipSchedulerCallback Wrapped = null!;
+            internal long Calls, Ticks, MaximumTicks, CpuFailures;
+            internal ulong CpuCycles;
+        }
+        private readonly IList _entries;
+        private readonly PropertyInfo _callback;
+        private readonly List<Route> _routes = [];
+        private int _depth;
+        private long _outerTicks;
+
+        [DllImport("kernel32.dll")]
+        [return: MarshalAs(UnmanagedType.Bool)]
+        private static extern bool QueryThreadCycleTime(nint thread, out ulong cycles);
+
+        internal CircuitRoutes(Sh4Machine cpu)
+        {
+            var scheduler = cpu.Runtime.Context.Scheduler;
+            _entries = (IList)scheduler.GetType().GetField("_entries", Hidden)!.GetValue(scheduler)!;
+            _callback = _entries.GetType().GenericTypeArguments[0].GetProperty("Callback")!;
+            try
+            {
+                for (int slot = 0; slot < _entries.Count; slot++)
+                {
+                    object entry = _entries[slot]!;
+                    if (_callback.GetValue(entry) is not ChipSchedulerCallback original) continue;
+                    var route = new Route { Slot = slot, Original = original,
+                        Name = original.Method.DeclaringType!.FullName + "." + original.Method.Name };
+                    route.Wrapped = (tag, cycles, jitter, argument) => Invoke(route, tag, cycles, jitter, argument);
+                    _routes.Add(route);
+                    _callback.SetValue(entry, route.Wrapped);
+                    _entries[slot] = entry;
+                }
+            }
+            catch { Dispose(); throw; }
+        }
+
+        private int Invoke(Route route, int tag, int cycles, int jitter, nint argument)
+        {
+            if (!_phaseCollect) return route.Original(tag, cycles, jitter, argument);
+            bool cpuValid = QueryThreadCycleTime((nint)(-2), out ulong cpuBegin);
+            long begin = Stopwatch.GetTimestamp();
+            bool outer = _depth++ == 0;
+            try { return route.Original(tag, cycles, jitter, argument); }
+            finally
+            {
+                long ticks = Stopwatch.GetTimestamp() - begin;
+                _depth--;
+                route.Calls++;
+                route.Ticks += ticks;
+                route.MaximumTicks = Math.Max(route.MaximumTicks, ticks);
+                if (outer) _outerTicks += ticks;
+                if (QueryThreadCycleTime((nint)(-2), out ulong cpuEnd) && cpuValid && cpuEnd >= cpuBegin)
+                    route.CpuCycles += cpuEnd - cpuBegin;
+                else route.CpuFailures++;
+            }
+        }
+
+        internal void Reset()
+        {
+            _outerTicks = 0;
+            foreach (Route route in _routes)
+            {
+                route.Calls = route.Ticks = route.MaximumTicks = route.CpuFailures = 0;
+                route.CpuCycles = 0;
+            }
+        }
+
+        internal object Export() => new {
+            Kind = "Inclusive callback wall times and thread CPU cycles; CPU brackets include probe overhead; do not sum nested callbacks",
+            OuterCallbackSeconds = (double)_outerTicks / Stopwatch.Frequency,
+            ExecutionOutsideCallbacksSeconds = (double)(_phaseExecutionTicks - _outerTicks) / Stopwatch.Frequency,
+            Slots = _routes.Select(route => new {
+                route.Slot, route.Name, route.Calls,
+                Seconds = (double)route.Ticks / Stopwatch.Frequency,
+                MaximumMilliseconds = (double)route.MaximumTicks * 1000 / Stopwatch.Frequency,
+                route.CpuCycles, route.CpuFailures
+            }).ToArray()
+        };
+
+        public void Dispose()
+        {
+            foreach (Route route in _routes)
+            {
+                if (route.Slot >= _entries.Count) continue;
+                object entry = _entries[route.Slot]!;
+                if (!ReferenceEquals(_callback.GetValue(entry), route.Wrapped)) continue;
+                _callback.SetValue(entry, route.Original);
+                _entries[route.Slot] = entry;
+            }
+            _routes.Clear();
+        }
+    }
+}

```

```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
@@ -134,6 +134,7 @@
         int fixedFrames=int.TryParse(Environment.GetEnvironmentVariable("RML_VALIDATE_FRAMES"),out int requestedFrames)?requestedFrames:0;
         if(configuration is not ("Debug" or "DebugOptimized" or "Release" or "Prepare" or "Replay")) throw new ArgumentException(nameof(configuration));
         if(mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
+        CircuitRoutes? circuitRoutes = null;
         ManagedCore? core=null;
         System.Threading.Timer? watchdog=null;
         Directory.CreateDirectory(Root+"/Results");
@@ -205,6 +206,7 @@
             ownedMachine.AicaChip.ConfigureArm7(native);
             ownedMachine.AicaChip.ConfigureDsp(true, native);
             audioClock.SamplesPerBatch = DreamcastAudioClockConstants.AicaSamplesPerBatch;
+            if (MeasureCircuitPhases) circuitRoutes = new(ownedMachine.Sh4);
             var warm=Stopwatch.StartNew(); while(fixedFrames<=0 && warm.Elapsed.TotalSeconds<10) Frame(core);
             long sequence=core.LatestVideoFrame!.Sequence;
             object? cacheAfterWarmup = native ? CacheObservation(ownedMachine) : null;
@@ -223,6 +225,7 @@
                     Thread.Sleep(20);
                 }
             }
+            circuitRoutes?.Reset();
             _phaseExecutionTicks = _phaseVideoTicks = _phaseFrames = 0;
             _phaseCollect = MeasureCircuitPhases;
             var timer=Stopwatch.StartNew();
@@ -251,6 +254,7 @@
             double fps=frames/timer.Elapsed.TotalSeconds;
             Capture(core.LatestVideoFrame!,$"Dreamcast.MortalKombatGold.Optimisation1.Final.{configuration}.{mode}");
             var result=new {Machine="Dreamcast",Commit=commit,Configuration=configuration,Mode=mode,Frames=frames,Seconds=timer.Elapsed.TotalSeconds,Fps=fps,WarmupSeconds=fixedFrames>0?0:10,ValidForReference=fixedFrames<=0 && (args.Length<=3 || args[3]!="diagnostic"),
+                CircuitRoutes = circuitRoutes?.Export(),
                 CircuitPhases = MeasureCircuitPhases ? new {
                     Frames = _phaseFrames, Frequency = Stopwatch.Frequency,
                     ExecutionSeconds = (double)_phaseExecutionTicks / Stopwatch.Frequency,
@@ -287,7 +291,7 @@
             _collectNative = false;
             _observedMachine = null;
             try { if(watchdog is not null) watchdog.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
-            finally { core?.Dispose(); }
+            finally { try { circuitRoutes?.Dispose(); } finally { core?.Dispose(); } }
         }
     }
 }

```

```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.csproj
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.csproj
@@ -12,6 +12,7 @@
   </PropertyGroup>
   <ItemGroup>
     <Compile Include="Dreamcast.Fps.Reference.cs" />
+    <Compile Include="Dreamcast.Fps.Circuit.Routes.cs" />
     <Compile Include="Dreamcast.Fps.Native.Map.cs" />
     <Compile Include="Dreamcast.Fps.Amd.Jit.cs" />
     <ProjectReference Condition="'$(FpsReferenceLibraries)' == ''" Include="../../../../../src/RetroMediaLab.Emulation.Sega/RetroMediaLab.Emulation.Sega.csproj" />

```

### Collecte complète du circuit interpréteur actuel : premières durées

Configuration Release interpréteur, mêmes empreintes initiales que la campagne FPS, SHA Chips `6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C`. PerfMon, AMD et dotnet-trace collectés ; AMD terminé (Done). Fenêtre instrumentée 30.0126082 s, 2243 images. Ce passage diagnostique ne remplace aucune référence FPS.

| Route | Appels exacts | Temps réel inclusif (s) | Cycles CPU du thread entre sondes |
|---|---:|---:|---:|
| 0 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 1 — RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRenderer.EndRender | 747 | 0.000479 | 3097029 |
| 2 — RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrScanGenerator.LineScheduleCallback | 11215 | 0.015836 | 69738851 |
| 3 — RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastAudioClock.DreamcastSecond | 37 | 0.000039 | 204997 |
| 4 — RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastAudioClock.AicaUpdate | 103135 | 6.550670 | 20557937071 |
| 5 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyG1Port.Service | 0 | 0.000000 | 0 |
| 6 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 7 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyMapleDma.Schedule | 2243 | 0.001305 | 8502989 |
| 8 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyG2Dma.DmaEndScheduled | 0 | 0.000000 | 0 |
| 9 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 10 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyPvrDma.RunChannel2 | 1494 | 0.001245 | 6752349 |
| 11 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4SerialFifoPort.ScheduledCallback | 0 | 0.000000 | 0 |
| 12 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4SerialFifoPort.ScheduledCallback | 0 | 0.000000 | 0 |
| 13 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 38 | 0.000097 | 425950 |
| 14 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 0 | 0.000000 | 0 |
| 15 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 0 | 0.000000 | 0 |
| 16 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4FirmwareContext+TimerCallback.Invoke | 0 | 0.000000 | 0 |

Publication finale image : 3.6909211999999996 s ; exécution avant publication : 26.319732 s ; ensemble des callbacks extérieurs : 6.569672199999999 s ; exécution hors callbacks : 19.7500598 s. Les durées de callbacks sont incluses dans l’exécution, et ne doivent pas lui être additionnées. Aucune erreur de lecture des cycles CPU dans les callbacks. Ces cycles incluent le coût des sondes ; ils ne sont pas convertis en secondes via une fréquence arbitraire.

AICAUpdate prend 6,550671 s (21,83 % de la fenêtre) sur 103 135 demandes ; sa route ARM7DI/timers/synthèse/CDDA doit maintenant être ventilée. La génération vidéo du scheduler ne doit pas être confondue avec la publication finale : la lecture GPU/CPU de cette dernière prend 3,690921 s (12,30 %). Les autres événements enregistrés sont conservés dans le tableau, y compris les routes non appelées pendant ce passage. Les 19,750060 s hors callbacks ne sont pas qualifiées de « CPU SH-4 pur » : elles incluent tous les appels synchrones mémoire/TA faits par le CPU et l’enrobage de frame.

### Collecte Debug interpréteur actuelle : premières durées et comparaison

PerfMon, AMD et dotnet-trace collectés ; AMD Done. Même état initial, SHA Chips `85337EB88B753F1A2571AF2D49D74BDCD9B638F2463DCF44B40BB70D8CBADE32`. Fenêtre 30.054269299999998 s / 249 images. Résultat diagnostique, aucune case FPS remplacée.

| Route | Appels exacts | Temps inclusif (s) | Cycles CPU du thread entre sondes |
|---|---:|---:|---:|
| 0 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 1 — RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRenderer.EndRender | 83 | 0.000490 | 1877899 |
| 2 — RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrScanGenerator.LineScheduleCallback | 1245 | 0.025259 | 84788250 |
| 3 — RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastAudioClock.DreamcastSecond | 4 | 0.000002 | 16293 |
| 4 — RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastAudioClock.AicaUpdate | 11449 | 3.819178 | 12127942854 |
| 5 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyG1Port.Service | 0 | 0.000000 | 0 |
| 6 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 7 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyMapleDma.Schedule | 249 | 0.001539 | 5944929 |
| 8 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyG2Dma.DmaEndScheduled | 0 | 0.000000 | 0 |
| 9 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Machine+<>c__DisplayClass115_0.<RegisterPeripheralEvent>b__0 | 0 | 0.000000 | 0 |
| 10 — RetroMediaLab.Chips.Controllers.NEC.Holly.HollyPvrDma.RunChannel2 | 166 | 0.000819 | 3136400 |
| 11 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4SerialFifoPort.ScheduledCallback | 0 | 0.000000 | 0 |
| 12 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4SerialFifoPort.ScheduledCallback | 0 | 0.000000 | 0 |
| 13 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 4 | 0.000012 | 49553 |
| 14 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 0 | 0.000000 | 0 |
| 15 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4TimerRegisters.ScheduledCallback | 0 | 0.000000 | 0 |
| 16 — RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4FirmwareContext+TimerCallback.Invoke | 0 | 0.000000 | 0 |

| Portion du circuit | Release ms/image | Debug ms/image | Rapport Debug/Release |
|---|---:|---:|---:|
| Publication image | 1.6455 | 2.4783 | 1.506 |
| Exécution avant publication | 11.7342 | 118.2201 | 10.075 |
| Hors callbacks scheduler | 8.8052 | 102.7691 | 11.671 |
| AicaUpdate | 2.9205 | 15.3381 | 5.252 |
| LineScheduleCallback | 0.0071 | 0.1014 | 14.368 |

En Debug, la publication vidéo ne représente que 2,05 % du temps réel ; l’exécution hors callbacks représente 85,14 %. L’optimiser seule ne peut donc pas résoudre la perte Debug. Ce reste inclut les instructions SH-4, leurs appels mémoire/TA synchrones et l’enrobage de frame : il ne prouve pas que le cœur seul est responsable. AICA représente 12,71 % et ne doit pas être ignorée. La comparaison par image porte sur le même état de départ, mais sur des durées fixes qui parcourent des nombres d’images différents ; les rapports ne sont pas un oracle de travail invité identique. Aucune source d’émulation modifiée pendant ce diagnostic.


### 1.2. Pourquoi la route CDDA rouvre-t-elle les fichiers malgré une session optique ?

**Défaut confirmé :** `OpticalDiscSession` acquiert des FileRandomAccessData.LeaseForOpticalSession, mais sa sélection ne retire que l’enveloppe OpticalSubchannelData, pas MediaDriveRandomAccessData. Une source FileRandomAccessData enveloppée est donc rejetée par OfType<FileRandomAccessData> et ne reçoit pas de lease. La pile de la collecte actuelle montre exactement MediaDriveRandomAccessData.ReadExactlyAsync → FileRandomAccessData.ReadUnleasedAsync → création/lecture/fermeture de FileStream. Le cache de fichier de 64 Kio prévu dans FileRandomAccessData n’est alors pas utilisé.

**Route complète :** AicaSoundGenerator.Sample → callback AicaMachine.ReadExternalAudio fourni par la board → GdRomMedia.ReadAudioSample → GdRom.ReadCddaSample → ReadCddaSector → GdRomMedia.ReadSector → callback DreamcastDiscDrive.ReadSector → contrat SDK IEmulationGdRomDisc / EmulationMediaProcessingService.GdRom → MediaEngine.GdRomDisc.ReadAudioSectorAsync → OpticalDiscSession.ReadRawSectorAsync → source MediaDriveRandomAccessData → FileRandomAccessData. La session possède les leases et les libère dans son finally de Dispose ; aucune puce n’appelle directement une autre puce.

**Correction prévue :** réutiliser le déroulage déjà présent dans OpticalReadSession, qui retire successivement les enveloppes MediaDriveRandomAccessData et OpticalSubchannelData. La source enveloppée reste utilisée pour les lectures : suivi du lecteur, positions, découpages et BeginRead/EndAccess ne sont pas contournés. Seule l’acquisition des handles/cache de session vise désormais correctement la source fichier sous-jacente. Aucun nouveau cache ou contrat public, aucune copie complète du disque.

- [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Read.Session.cs` : rendre Unwrap accessible dans le seul assembly MediaEngine.
- [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : réutiliser cette méthode lors de la sélection des sources de leases.
- [ ] Ajouter ici le contrôle des 400 images avant/après, puis le profil de la même route et ses allocations après correction ; ne pas attribuer tout le déficit à ce seul défaut.

```diff
--- Optical.Read.Session.cs
+++ Optical.Read.Session.cs
@@
-    private static RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? Unwrap(RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? source)
+    internal static RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? Unwrap(RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? source)
--- Optical.Disc.Session.cs
+++ Optical.Disc.Session.cs
@@
-                .Select(source => source is OpticalSubchannelData separated
-                    ? separated.Source
-                    : source)
+                .Select(OpticalReadSession.Unwrap)
```

Correction de la route média appliquée dans MediaEngine : déroulage existant réutilisé. Aucun fichier Chips, SH-4, AICA ou Common modifié dans ce lot. Ce raccordement de lease n’est pas présenté comme la refonte complète des routes board demandée.

SHA MediaEngine avant build : `2867EA98D1AD3A70A41906F19625B6702DA03140DCCC66AEAFA1177A62E2111C`.

Raccordement des leases média : build Release réussi, zéro avertissement/erreur. Contrôle 400 images interprétées : état complet et image avant/après identiques = True.
FinalMachineStateSha256 : 459E5C2BE0BDA767265AFE61A7301071AE075AE569E207A34E795074354FD185
FinalVideoSha256 : 5FC5843EC218540D9A1848213811B6CF9F6B304C7C8F09F3101DF38A17A0C32D
InitialMachineStateSha256 : B494C322455011ECE46B6EC88F23F0EA132A69FF6AD6523912D326EC4AFD1078
InitialVideoSha256 : 025332C1BD699CCD48240F02B9A6A9F3E50A0169C9C628586AF2B561E170C895
Frames : 400
SHA MediaEngine après : CB663F01293FE277A185D0B1B8CB74CC1EEA075CDF3B23A95C9921818A99A86A


### Recentrage explicite sur l’émulateur Dreamcast

- [x] Retirer uniquement les deux modifications MediaEngine de ce lot : Optical.Read.Session.cs/Unwrap redevient privé ; Optical.Disc.Session.cs retrouve sa sélection précédente. Aucun autre changement utilisateur annulé.
- [ ] Restaurer le banc et son projet après transcription des diagnostics, retirer le fichier temporaire de sondes, puis reconstruire afin de ne pas conserver de binaires issus de la proposition MediaEngine retirée.
- [ ] Modifier les routes du projet Emulation.Sega/Dreamcast à partir de leurs lots, attentes et dépendances observées, en réutilisant les API extérieures existantes ; ne pas adapter les bibliothèques extérieures pour conserver le pilotage actuel de Dreamcast.

La proposition de lease reste consignée comme proposition retirée/hors périmètre. Son contrôle de 400 images était positif, mais aucun gain FPS isolé n’a été établi. Les deux fichiers MediaEngine sont revenus à leur contenu d’avant ce lot. Le diagnostic et les changements à suivre concernent l’émulateur et sa board : le code existant ne vaut pas validation de ses routes, de son ordonnancement ou de ses échanges.


### Vérifier le contrat de temps du circuit avant de comparer les moteurs

- [x] Ajouter temporairement dans le Main du banc un affichage des facteurs de cycles réellement compilés, sans exécuter une machine et sans modifier les facteurs.
- [ ] Ajouter ici les valeurs obtenues et leur conséquence sur la comparabilité, puis retirer cette instrumentation avec les autres sondes.

La lecture montre `InterpreterCpuRatio = 8` hors SH4_STRICT_MODE, contre `Sh4Decoder._cycles = new Sh4Cycles()` dont le facteur par défaut est 1. Le cycle de frame est fourni par la même machine/scheduler et le décodeur adapte ensuite les cycles à Sh4Clock. Flycast documente explicitement son CPU_RATIO=8 comme un underclock de l’interpréteur pour le rendre utilisable. Ce point doit être vérifié dans la DLL et distingué de la vitesse intrinsèque de Common : un même nombre de frames ne prouve pas un même nombre d’instructions invitées exécutées. Il ne justifie ni de gonfler les cycles natifs pour augmenter artificiellement les FPS ni de considérer les pertes actuelles comme résolues.


## Vérifications demandées : version 95 FPS et facteurs de cycles
- [x] Restaurer le banc et le projet avant les sondes de circuit, et supprimer uniquement Dreamcast.Fps.Circuit.Routes.cs dont le code est transcrit ci-dessus.
- [x] Construire Release sur les sources MediaEngine rétablies, conserver une copie temporaire de la DLL Chips avec tables et vérifier l’ancienne DLL de SHA 958B4081.
- [x] Écrire chaque passage alterné A/B/B/A Release dynarec dans ce document : A=avant tables, B=avec tables ; conserver les références FPS.
- [x] Ajouter temporairement au seul banc une sélection du facteur de cycles interpréteur via réflexion, vérifier sa valeur effective et l’exporter ; aucune modification des puces.
- [x] Ajouter ici les mesures interpréteur à facteurs 16/32 par rapport au facteur 8, sans les confondre avec une optimisation à travail invité identique.
- [x] Restaurer la version avec tables pour les fichiers binaires pendant l’analyse des résultats, puis retirer le sélecteur temporaire et ses copies après transcription ; aucun commit.

La reprise complète de Common reste un chantier entier (pipeline, exécution et trois backends), après le circuit/interpréteur ; les deux vérifications ajoutées par l’utilisateur ne la remplacent pas.

Préparation A/B : ancien binaire exact 958B4081 retrouvé dans le banc de puce existant ; nouveau binaire 61067570 sauvegardé temporairement. Release reconstruit avec MediaEngine rétabli. Seule la DLL Chips et son PDB seront alternés ; tout le reste du build reste identique.

Comparaison tables — **A1 : 90.689 FPS**, 2721 images / 30.0036985 s ; SHA Chips 958B4081E265C324536F11B6451AD70D9B98EBACAE229C4B141DDA1A0DD027CF. Résultat Dreamcast.Tables.AB.A1.json. Même banc, médias, état, configuration Release dynarec ; source ancienne 958B4081 (A), source avec tables 61067570 (B).

Comparaison tables — **B1 : 93.455 FPS**, 2804 images / 30.003590399999997 s ; SHA Chips 6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C. Résultat Dreamcast.Tables.AB.B1.json. Même banc, médias, état, configuration Release dynarec ; source ancienne 958B4081 (A), source avec tables 61067570 (B).

Comparaison tables — **B2 : 94.798 FPS**, 2844 images / 30.0006678 s ; SHA Chips 6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C. Résultat Dreamcast.Tables.AB.B2.json. Même banc, médias, état, configuration Release dynarec ; source ancienne 958B4081 (A), source avec tables 61067570 (B).

Comparaison tables — **A2 : 96.950 FPS**, 2909 images / 30.0053083 s ; SHA Chips 958B4081E265C324536F11B6451AD70D9B98EBACAE229C4B141DDA1A0DD027CF. Résultat Dreamcast.Tables.AB.A2.json. Même banc, médias, état, configuration Release dynarec ; source ancienne 958B4081 (A), source avec tables 61067570 (B).

Conclusion A/B/B/A : moyenne A=93.819 FPS ; moyenne B=94.127 FPS ; écart B/A=0.328 %. La dispersion de A (90,689 à 96,950) dépasse largement cet écart. Ni une perte de 5 FPS imputable aux tables ni un gain global fiable ne sont démontrés. Le binaire ancien reproduit même 96,950 FPS au dernier passage, et le nouveau atteint 94,798. Les causes exactes de la variation entre passages ne sont pas isolées.


Essais de facteur interpréteur : références inchangées 8 (Debug 10,683 ; Release 90,802), même DLL Chips 61067570/85337EB8 et mêmes états initiaux. Le seul banc applique 16 ou 32 au champ de facteur du compteur de cycles après les trois frames communes de préparation, avant chauffe. Les exceptions SH-4 sont comptées : le test est refusé si une exception apparaît, car son coût additionnel conserve le facteur compilé 8. Aucun résultat n’est présenté comme un gain à charge CPU invitée identique. Le facteur reste limité au processus de test et n’est pas écrit dans les options, les sauvegardes ou les sources des puces.

Sélecteur temporaire du seul banc :
```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
@@ -116,6 +116,9 @@
         int fixedFrames=int.TryParse(Environment.GetEnvironmentVariable("RML_VALIDATE_FRAMES"),out int requestedFrames)?requestedFrames:0;
         if(configuration is not ("Debug" or "DebugOptimized" or "Release" or "Prepare" or "Replay")) throw new ArgumentException(nameof(configuration));
         if(mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
+        int? cycleRatioReported = null;
+        int ratioExceptions = 0;
+        EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs>? ratioExceptionProbe = null;
         ManagedCore? core=null;
         System.Threading.Timer? watchdog=null;
         Directory.CreateDirectory(Root+"/Results");
@@ -187,6 +190,20 @@
             ownedMachine.AicaChip.ConfigureArm7(native);
             ownedMachine.AicaChip.ConfigureDsp(true, native);
             audioClock.SamplesPerBatch = DreamcastAudioClockConstants.AicaSamplesPerBatch;
+            if (Environment.GetEnvironmentVariable("RML_INTERPRETER_CYCLE_RATIO") is { } ratioText)
+            {
+                if (native || !int.TryParse(ratioText, out int requestedRatio) || requestedRatio <= 0)
+                    throw new ArgumentException("Invalid interpreter cycle ratio test.");
+                object cycles = Private<Sh4Cycles>(ownedMachine.GetSh4Executor().Executor, "_cycles");
+                FieldInfo factor = cycles.GetType().GetField("_cpuRatio", Hidden)!;
+                factor.SetValue(cycles, requestedRatio);
+                cycleRatioReported = (int)factor.GetValue(cycles)!;
+                if (cycleRatioReported != requestedRatio) throw new InvalidOperationException("Cycle ratio not applied.");
+                ratioExceptionProbe = (_, eventArgs) => {
+                    if (eventArgs.Exception is Sh4InstructionException) Interlocked.Increment(ref ratioExceptions);
+                };
+                AppDomain.CurrentDomain.FirstChanceException += ratioExceptionProbe;
+            }
             var warm=Stopwatch.StartNew(); while(fixedFrames<=0 && warm.Elapsed.TotalSeconds<10) Frame(core);
             long sequence=core.LatestVideoFrame!.Sequence;
             object? cacheAfterWarmup = native ? CacheObservation(ownedMachine) : null;
@@ -227,9 +244,12 @@
             NativeObservation?[] after = Observations(ownedMachine);
             if(frames<=0 || native && _nativeObservedFrames[0]==0)
                 throw new InvalidOperationException("Missing video/native activity.");
+            if (cycleRatioReported is not null && ratioExceptions != 0)
+                throw new InvalidOperationException("Cycle ratio experiment encountered SH-4 exceptions; exception scaling is unchanged.");
             double fps=frames/timer.Elapsed.TotalSeconds;
             Capture(core.LatestVideoFrame!,$"Dreamcast.MortalKombatGold.Optimisation1.Final.{configuration}.{mode}");
             var result=new {Machine="Dreamcast",Commit=commit,Configuration=configuration,Mode=mode,Frames=frames,Seconds=timer.Elapsed.TotalSeconds,Fps=fps,WarmupSeconds=fixedFrames>0?0:10,ValidForReference=fixedFrames<=0 && (args.Length<=3 || args[3]!="diagnostic"),
+                InterpreterCycleRatio=cycleRatioReported, RatioSh4Exceptions=ratioExceptions,
                 ValidationFrames=fixedFrames,
                 FinalMachineStateSha256=fixedFrames>0?GuestStateHash(core,ownedMachine,expected.RootElement.GetProperty("StateVersion").GetInt32()):null,
                 FinalVideoSha256=fixedFrames>0?Hash(core.LatestVideoFrame.Pixels.Span):null,
@@ -256,6 +276,8 @@
         catch(Exception error){File.WriteAllText(resultPath+".Failure.json",JsonSerializer.Serialize(new{Machine="Dreamcast",Configuration=configuration,Mode=mode,Commit=commit,ChipsSha256=Hash(File.ReadAllBytes(typeof(Sh4Machine).Assembly.Location)),Error=error.ToString()}));Console.Error.WriteLine(error);return 1;}
         finally
         {
+            if (ratioExceptionProbe is not null)
+                AppDomain.CurrentDomain.FirstChanceException -= ratioExceptionProbe;
             _collectNative = false;
             _observedMachine = null;
             try { if(watchdog is not null) watchdog.DisposeAsync().AsTask().GetAwaiter().GetResult(); }

```

Les captures des facteurs sont écrites sous des noms distincts `Dreamcast.MortalKombatGold.Cycles.<configuration>.Interpreter.<facteur>.bmp`, afin de préserver les captures Optimisation 1.

Facteur interpréteur **Debug / 16 : 17.079 FPS**, facteur effectif 16, zéro exception SH-4, 513 images / 30.0376467 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Debug.16.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Debug / 32 : 27.731 FPS**, facteur effectif 32, zéro exception SH-4, 832 images / 30.002391 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Debug.32.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Release / 16 : 134.387 FPS**, facteur effectif 16, zéro exception SH-4, 4032 images / 30.002893299999997 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Release.16.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Release / 32 : 189.324 FPS**, facteur effectif 32, zéro exception SH-4, 5680 images / 30.0015437 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Release.32.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

### Résultat des facteurs interpréteur demandés

| Configuration | Facteur 8, référence précédente | Facteur 16 | Facteur 32 |
|---|---:|---:|---:|
| Debug | 10.683 | 17.079 | 27.731 |
| Release | 90.802 | 134.387 | 189.324 |

Les facteurs 16/32 augmentent bien les FPS sur ce passage. Le code multiplie le coût débité des instructions ordinaires : augmenter ce facteur fait atteindre l’échéance avec moins d’instructions invitées. Ce résultat porte donc sur un compromis de cadence CPU émulée, pas sur une exécution native plus efficace à travail identique. Les mêmes états/images initiaux ont été vérifiés ; les captures finales distinctes sont conservées. Le comportement complet et la vitesse du jeu ne sont pas validés par les seuls FPS et l’absence d’exception. Aucun facteur par défaut, aucune option machine et aucun Common n’ont été modifiés.

Sélecteur de facteur et sondes du circuit retirés : banc et projet restaurés exactement, copies temporaires DLL/PDB supprimées après vérification de la restauration de B. Les résultats JSON, profils et captures demandés sont conservés. Le binaire ancien de SHA 958B4081, préexistant dans le banc de puce, reste intact.

Après nettoyage : exécutables Debug et Release du banc reconstruits sans avertissement ni erreur. Facteur permanent toujours 8 ; tests de facteurs absents du banc restauré. Aucune modification MediaEngine retenue. La reprise du circuit et la refonte complète Common restent inachevées : ces essais ne les déclarent pas terminées.


## Essais demandés 64/128 et comparaison visuelle alignée
- [x] Réinstaller temporairement le sélecteur de facteur dans le seul banc ; ajouter les captures à 0/30/60/120/180 trames depuis le même état, leurs cycles émulés et le compteur de contextes de rendu traités.
- [ ] Ajouter ici chaque mesure Debug/Release interpréteur aux facteurs 64/128, au protocole 10 s + 30 s, sans captures intermédiaires dans la mesure FPS.
- [ ] Ajouter ici les comparaisons de captures Release aux facteurs 8/16/32/64/128 sur 180 trames sans chauffe : mêmes trames ordinales, cycles relevés, captures nommées séparément.
- [ ] Restaurer le banc et reconstruire ses exécutables, conserver les résultats et captures demandés ; attendre la valeur choisie par l’utilisateur pour son build de test.

Le compteur PvrRenderer.FrameCount augmente dans PvrTaRenderQueue.DequeueRender lorsqu’un contexte de rendu est présent. Il ne prouve pas l’unicité des pixels ; il permet de distinguer le défilement des trames du traitement de nouveaux contextes graphiques. Les captures alignées sont hors protocole FPS de référence et ne remplacent pas la ligne Optimisation 1.

Instrumentation temporaire des essais et captures :
```diff
--- artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
+++ artifacts\Tests_Machines\Sega\Dreamcast\Benchmarks\Dreamcast.Fps.Reference.cs
@@ -116,6 +116,10 @@
         int fixedFrames=int.TryParse(Environment.GetEnvironmentVariable("RML_VALIDATE_FRAMES"),out int requestedFrames)?requestedFrames:0;
         if(configuration is not ("Debug" or "DebugOptimized" or "Release" or "Prepare" or "Replay")) throw new ArgumentException(nameof(configuration));
         if(mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
+        int? cycleRatioReported = null;
+        int ratioExceptions = 0;
+        EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs>? ratioExceptionProbe = null;
+        var alignedSnapshots = new List<object>();
         ManagedCore? core=null;
         System.Threading.Timer? watchdog=null;
         Directory.CreateDirectory(Root+"/Results");
@@ -187,6 +191,20 @@
             ownedMachine.AicaChip.ConfigureArm7(native);
             ownedMachine.AicaChip.ConfigureDsp(true, native);
             audioClock.SamplesPerBatch = DreamcastAudioClockConstants.AicaSamplesPerBatch;
+            if (Environment.GetEnvironmentVariable("RML_INTERPRETER_CYCLE_RATIO") is { } ratioText)
+            {
+                if (native || !int.TryParse(ratioText, out int requestedRatio) || requestedRatio <= 0)
+                    throw new ArgumentException("Invalid interpreter cycle ratio test.");
+                object cycles = Private<Sh4Cycles>(ownedMachine.GetSh4Executor().Executor, "_cycles");
+                FieldInfo factor = cycles.GetType().GetField("_cpuRatio", Hidden)!;
+                factor.SetValue(cycles, requestedRatio);
+                cycleRatioReported = (int)factor.GetValue(cycles)!;
+                if (cycleRatioReported != requestedRatio) throw new InvalidOperationException("Cycle ratio not applied.");
+                ratioExceptionProbe = (_, eventArgs) => {
+                    if (eventArgs.Exception is Sh4InstructionException) Interlocked.Increment(ref ratioExceptions);
+                };
+                AppDomain.CurrentDomain.FirstChanceException += ratioExceptionProbe;
+            }
             var warm=Stopwatch.StartNew(); while(fixedFrames<=0 && warm.Elapsed.TotalSeconds<10) Frame(core);
             long sequence=core.LatestVideoFrame!.Sequence;
             object? cacheAfterWarmup = native ? CacheObservation(ownedMachine) : null;
@@ -205,8 +223,39 @@
                     Thread.Sleep(20);
                 }
             }
+            bool compareFrames = Environment.GetEnvironmentVariable("RML_COMPARE_FRAMES") == "1";
+            ulong clockOrigin = ownedMachine.Sh4.GetClockCycles();
+            object? rendered = null;
+            uint renderOrigin = 0;
+            if (compareFrames)
+            {
+                if (fixedFrames <= 0) throw new InvalidOperationException("Aligned captures require fixed frames.");
+                object graphics = Private<object>(ownedMachine.Holly, "_graphicsModule");
+                rendered = graphics.GetType().GetProperty("Renderer", Hidden)!.GetValue(graphics)!;
+                renderOrigin = Private<uint>(rendered, "FrameCount");
+            }
+            void AlignedSnapshot(int frame)
+            {
+                string name = $"Dreamcast.Cycles.Aligned.{configuration}.{mode}.{cycleRatioReported ?? 8}.F{frame:D3}";
+                VideoFrame image = core.LatestVideoFrame!;
+                Capture(image, name);
+                alignedSnapshots.Add(new {
+                    Frame = frame, image.Sequence,
+                    Cycles = unchecked(ownedMachine.Sh4.GetClockCycles() - clockOrigin),
+                    RenderContexts = unchecked(Private<uint>(rendered!, "FrameCount") - renderOrigin),
+                    VideoSha256 = Hash(image.Pixels.Span), Screenshot = name + ".bmp"
+                });
+            }
+            if (compareFrames) AlignedSnapshot(0);
             var timer=Stopwatch.StartNew();
-            if(fixedFrames>0){for(int i=0;i<fixedFrames;i++)Frame(core);}
+            if(fixedFrames>0)
+            {
+                for(int i=0;i<fixedFrames;i++)
+                {
+                    Frame(core);
+                    if (compareFrames && i + 1 is 30 or 60 or 120 or 180) AlignedSnapshot(i + 1);
+                }
+            }
             else while(timer.Elapsed.TotalSeconds<30)Frame(core);
             timer.Stop();
             _collectNative = false;
@@ -227,9 +276,15 @@
             NativeObservation?[] after = Observations(ownedMachine);
             if(frames<=0 || native && _nativeObservedFrames[0]==0)
                 throw new InvalidOperationException("Missing video/native activity.");
+            if (cycleRatioReported is not null && ratioExceptions != 0)
+                throw new InvalidOperationException("Cycle ratio experiment encountered SH-4 exceptions; exception scaling is unchanged.");
             double fps=frames/timer.Elapsed.TotalSeconds;
-            Capture(core.LatestVideoFrame!,$"Dreamcast.MortalKombatGold.Optimisation1.Final.{configuration}.{mode}");
+            Capture(core.LatestVideoFrame!, cycleRatioReported is { } testedRatio
+                ? $"Dreamcast.MortalKombatGold.Cycles.{configuration}.{mode}.{testedRatio}"
+                : $"Dreamcast.MortalKombatGold.Optimisation1.Final.{configuration}.{mode}");
             var result=new {Machine="Dreamcast",Commit=commit,Configuration=configuration,Mode=mode,Frames=frames,Seconds=timer.Elapsed.TotalSeconds,Fps=fps,WarmupSeconds=fixedFrames>0?0:10,ValidForReference=fixedFrames<=0 && (args.Length<=3 || args[3]!="diagnostic"),
+                InterpreterCycleRatio=cycleRatioReported, RatioSh4Exceptions=ratioExceptions,
+                AlignedSnapshots=alignedSnapshots.Count == 0 ? null : alignedSnapshots.ToArray(),
                 ValidationFrames=fixedFrames,
                 FinalMachineStateSha256=fixedFrames>0?GuestStateHash(core,ownedMachine,expected.RootElement.GetProperty("StateVersion").GetInt32()):null,
                 FinalVideoSha256=fixedFrames>0?Hash(core.LatestVideoFrame.Pixels.Span):null,
@@ -256,6 +311,8 @@
         catch(Exception error){File.WriteAllText(resultPath+".Failure.json",JsonSerializer.Serialize(new{Machine="Dreamcast",Configuration=configuration,Mode=mode,Commit=commit,ChipsSha256=Hash(File.ReadAllBytes(typeof(Sh4Machine).Assembly.Location)),Error=error.ToString()}));Console.Error.WriteLine(error);return 1;}
         finally
         {
+            if (ratioExceptionProbe is not null)
+                AppDomain.CurrentDomain.FirstChanceException -= ratioExceptionProbe;
             _collectNative = false;
             _observedMachine = null;
             try { if(watchdog is not null) watchdog.DisposeAsync().AsTask().GetAwaiter().GetResult(); }

```


### Captures alignées — facteurs interpréteur 8/16/32/64/128

- [x] Produire les captures aux trames 0, 30, 60, 120 et 180 depuis la même sauvegarde, puis examiner les cinq images de la trame 180.

Même binaire Chips `6106757086A0BB02B769CE8106EF9877C93F1AF50B7154DE382A4E2BFAA4B89C`, Release interpréteur. Les états et images initiaux sont identiques ; aucune exception SH-4 observée. Après 180 trames : 600 547 584 cycles dans chaque cas. Ces passages courts avec captures ne constituent pas des mesures FPS de référence.

| Facteur | Contextes de rendu reçus après 180 trames | Capture |
| --- | ---: | --- |
| 8 | 60 | `Dreamcast.Cycles.Aligned.Release.Interpreter.8.F180.bmp` |
| 16 | 30 | `Dreamcast.Cycles.Aligned.Release.Interpreter.16.F180.bmp` |
| 32 | 15 | `Dreamcast.Cycles.Aligned.Release.Interpreter.32.F180.bmp` |
| 64 | 6 | `Dreamcast.Cycles.Aligned.Release.Interpreter.64.F180.bmp` |
| 128 | 2 | `Dreamcast.Cycles.Aligned.Release.Interpreter.128.F180.bmp` |

Les poses des personnages diffèrent à la même trame. Les pixels de facteur 8/trame 30, facteur 16/trame 60 et facteur 32/trame 120 sont strictement identiques (SHA-256 EFC13B5D5B9BEB46EFD7469E7DADA324AEE79794DD125BABDB3A77CF4A4FF469). Au facteur 128, les captures 120 et 180 sont également strictement identiques : aucune nouvelle image entre ces deux bornes. Le compteur de contextes mesure les travaux de rendu reçus, pas un nombre garanti d’images distinctes.

Conclusion : augmenter ce facteur réduit effectivement la progression du jeu par trame émulée ; les FPS supplémentaires ne démontrent pas une accélération à travail identique. Aucun facteur permanent adopté. Captures conservées dans `artifacts/Tests_Machines/Sega/Dreamcast/ScreenShots`, relevés dans `Results/Dreamcast.Cycles.Aligned.Release.*.json`.

Facteur interpréteur **Debug / 64 : 38.871 FPS**, facteur effectif 64, zéro exception SH-4, 1167 images / 30.022663599999998 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Debug.64.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Debug / 128 : 48.169 FPS**, facteur effectif 128, zéro exception SH-4, 1446 images / 30.019362599999997 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Debug.128.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Release / 64 : 225.068 FPS**, facteur effectif 64, zéro exception SH-4, 6753 images / 30.0042281 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Release.64.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

Facteur interpréteur **Release / 128 : 252.931 FPS**, facteur effectif 128, zéro exception SH-4, 7588 images / 30.000317799999998 s ; mêmes empreintes initiales. Résultat Dreamcast.Cycles.Release.128.json. Ce changement de facteur réduit le travail CPU invité par temps émulé ; il ne constitue pas un gain à charge identique. Capture distincte conservée.

- [x] Mesurer les facteurs 64 et 128 en Debug et Release, consigner chaque résultat et conserver les captures.
- [x] Restaurer les deux fichiers du banc après les expériences ; aucun changement permanent du facteur 8.


### Build utilisateur Release — facteur interpréteur 64

- [x] Préparer le build de jeu demandé.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs` : passer `InterpreterCpuRatio` de 8 à 64 dans la branche non stricte.
  - [x] Générer `build/Release/Retro Media Lab/retromedialab.exe` et le module Sega par `scripts/local-building.cmd --building=release --modules=sega`, puis consigner la réussite et les chemins dans ce document.

Build normal terminé avec code de sortie 0 : `scripts/local-building.cmd --building=release --modules=sega`. Exécutable : `F:/GW GUI/build/Release/Retro Media Lab/retromedialab.exe`. Module Sega présent. Facteur interpréteur SH-4 64 enregistré avant compilation, branche stricte conservée à 1. Aucun commit.


### Retour utilisateur — abandon des essais de ratio

- [x] Fixer le facteur interpréteur SH-4 à 1.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs` : remplacer les branches 1/64 par la constante unique `InterpreterCpuRatio = 1`.
  - [x] Ajouter dans ce document les défauts observés lors du test utilisateur et distinguer les sources du build déjà livré.

Test manuel du build Release au facteur 64 : l’utilisateur signale des redémarrages répétés de Mortal Kombat en dynarec, un affichage corrompu ou vide en dynarec (captures fournies), et une progression lente en interpréteur. Ces défauts dynarec ne sont pas corrigés ; leur cause n’est pas établie. Les essais de ratio sont abandonnés sur instruction utilisateur. Les sources utilisent désormais le facteur 1 ; le build Release déjà livré reste au facteur 64 tant qu’une nouvelle compilation n’a pas été effectuée. Aucun nouveau build ni test lancé pour ce changement de constante.


### Suppression du ratio SH-4

- [x] Supprimer le multiplicateur logiciel ; comptabilisation inchangée à facteur 1.
  - [x] Modifier `Sh4.Cycles.Contracts.cs` : supprimer le constructeur paramétré et `_cpuRatio`, retirer le facteur des accès mémoire.
  - [x] Modifier `Sh4.Cycles.cs` : retourner directement les cycles.
  - [x] Modifier `Sh4.Interpreter.Contracts.cs` et `Sh4.Interpreter.Execution.cs` : constructeur sans ratio, exceptions à 5 cycles, supprimer la constante.
  - [x] Modifier `Sh4.Recompiler.Driver.cs` et `Constants/Sh4.Compilation.Constants.cs` : supprimer le ratio natif fixé à 1.
  - [x] Consigner dans ce document la vérification des références restantes.

Multiplicateurs supprimés dans les chemins interpréteur, exceptions, accès mémoire et initialisation du dynarec SH-4. Facteur effectif 1 pour tous ces chemins. Aucun build demandé ou lancé ; le build Release précédent reste au facteur 64.


### Commit du worktree demandé

- [x] Mettre à jour ce document avec le statut de la sauvegarde Git : instantané du travail actuel demandé par l’utilisateur, sans validation fonctionnelle du dynarec ; redémarrages et affichage incorrect toujours ouverts. Ratio SH-4 supprimé, facteur effectif 1.


### Suppression de la police embarquée demandée

- [x] Retirer la ressource et ses raccordements.
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/RetroMediaLab.Emulation.Sega.csproj` : supprimer la ressource embarquée biosfont.
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Reios.cs` : supprimer son chargement et sa copie.
  - [x] Supprimer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Resources/fonts/biosfont.bin.zip`, puis les dossiers parents devenus vides sous Dreamcast.

La table de police Reios reste initialisée à zéro ; aucune police de remplacement ajoutée. Pas de build lancé.


### Rangement et découpage DCNet

- [x] Séparer les responsabilités du service réseau logiciel, hors Hardware.
  - [x] Créer `Network/DcNet/DcNet.Service.cs`, `DcNet.Discovery.cs`, `DcNet.Send.Buffer.cs`, `DcNet.Capture.cs` et `DcNet.Constants.cs` sous le dossier Dreamcast : déplacer les membres existants sans changer les traitements, avec namespace `.Network.DcNet`.
  - [x] Modifier `Dreamcast.Network.cs` : importer le nouveau namespace, puis supprimer le fichier racine `DcNet.Service.cs`.
  - [x] Vérifier le découpage et consigner le résultat dans ce document.

Les classes imbriquées restent privées et les traitements sont conservés. Le service DCNet est un transport logiciel, pas un composant matériel. Les fichiers déplacés conservent explicitement `using System.IO;`.

Vérification : les cinq groupes de membres déplacés sont textuellement identiques au fichier d’origine. Compilation ciblée Release du module Sega réussie, zéro avertissement et zéro erreur. Aucun test réseau ni mesure de performances exécuté pour ce rangement.


### Rangement de la sortie audio Dreamcast

- [x] Déplacer la sortie audio sans modifier son fonctionnement.
  - [x] Déplacer `Dreamcast.Audio.Output.cs` vers `Audio/Dreamcast.Audio.Output.cs` sous le dossier Dreamcast, avec contenu inchangé.

Contenu et namespace conservés ; inclusion automatique par le projet SDK, aucune référence de chemin explicite dans le projet. Aucun build nécessaire pour ce déplacement seul.


### Nettoyage du traitement de sortie audio

- [x] Retirer les opérations inutiles sans modifier les échantillons livrés.
  - [x] Modifier `Audio/Dreamcast.Audio.Output.cs` : supprimer SetVolume et VolumeScale sans appelant, écrire directement les valeurs short, utiliser gauche/droite et ne mixer le bip VMU que lorsqu’il est non nul.
  - [x] Ajouter dans ce document la vérification d’équivalence des valeurs et le résultat de compilation ciblée.

Vérification exhaustive des 65 536 valeurs short : la multiplication par 1 et la saturation après addition de zéro ne changent aucune valeur. Le mixage saturé reste identique pour un bip non nul ; les sorties restent entrelacées gauche puis droite. Aucun gain FPS annoncé.

Compilation ciblée Release du module Sega réussie : zéro avertissement, zéro erreur.


### Suppression de la branche Libretro de la sortie audio

- [x] Retirer le code conditionnel étranger à la sortie Retro Media Lab.
  - [x] Modifier `Audio/Dreamcast.Audio.Output.cs` : supprimer `#if LIBRETRO`, sa branche et les directives associées ; conserver le contrôle FastForwardMode ou MuteAudio.

Le traitement actif du build normal est conservé textuellement. Aucun changement de comportement ni nouvelle compilation nécessaire pour retirer cette branche inactive.


### Vérification des relais de la route audio

- [x] Retirer le relais privé inutile de la sortie audio.
  - [x] Modifier `Audio/Dreamcast.Audio.Output.cs` : réunir WriteSample avec son unique appelant ReceiveAicaSample, sans modifier l’ordre des écritures et de la livraison.
  - [x] Compléter ce document avec les limites et vérifications des fichiers raccordés.

Le callback AICA reçoit gauche/droite et conserve cet ordre dans le tampon. Le tampon de 1024 short est réutilisé ; le reste incomplet est conservé entre trames. La livraison reste à 512 paires. Sauvegarde : uniquement les données utilisées. Restauration : compte pair inférieur à la capacité, lecture temporaire avant modification du tampon ; pas de modification partielle en cas de flux tronqué. Reset invalide seulement la position ; effacer les anciennes valeurs serait inutile puisqu’elles ne sont plus livrées.

Route suivie : Aica.Sound.Generator.Mixer.cs → SampleOutput de Aica.Machine.cs → Dreamcast.Audio.Output.cs → CollectDreamcastAudio dans ManagedCore.Dreamcast.Audio.cs → ExecuteDreamcastFrame/ManagedCore.RunFrame → AudioChunk → collecte de sortie Machine.Commands.cs → AudioOutputController.Write → interface du contrôleur audio SDK. Le gain utilisateur est géré par ce contrôleur ; aucun gain local nécessaire. Le callback CollectDreamcastAudio est un point de raccordement réel, pas une simple méthode privée interchangeable avec celle de la machine.

Maple.Vmu.Audio.cs représente le mixage des bips des périphériques Maple, donc reste sous Hardware/Maple. SoundEnabled n’a aucun affectateur trouvé dans les sources : le bip est actuellement inactif. Sa remise en service constitue un sujet fonctionnel séparé ; aucune fonctionnalité supprimée arbitrairement pendant cette vérification.

Points d’intégration constatés : CollectDreamcastAudio tronque au remplissage de son tampon de 9600 short. Cela établit un chemin de perte possible, pas une perte démontrée pendant une trame normale. ManagedCore.RunFrame copie les données vers un tableau possédé par AudioChunk ; le tampon de travail est réutilisé à la trame suivante, donc remplacer cette copie par une vue directe serait incorrect avec le contrat actuel. La file limite les blocs à huit et compte les débordements ; ce n’est pas une boucle infinie. Pas de refonte du contrat partagé pendant la vérification de ce fichier.

En mode rendu multi configuré par ManagedCore, VblankPacing est activé et RenderVblankBudget rejoint le producteur avant le retour de Render ; la collecte de la trame ne lit donc pas ce tampon pendant la production dans ce parcours. Les modes internes hors de ce raccordement ne sont pas déclarés validés.

Après réunion des deux méthodes : compilation ciblée Release réussie, zéro avertissement, zéro erreur. Aucun résultat de performance déduit de cette compilation.
