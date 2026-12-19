# Dynarec commun — remplacement complet

Proposition de remplacement de `Common/Dynarec`, rédigée sur la base `osd-support` / `973acc91bfc09f605cda80abc0fb989b316ab8c4`. Le code des fichiers, le runtime et les backends x86, x64 et ARM64 figurent ci-dessous. Aucun fichier source n’est modifié. Ce code n’a été ni compilé, ni exécuté, ni mesuré pendant cette rédaction.

## 1. Fichiers à supprimer au remplacement

Supprimer les anciennes sources suivantes lorsque leurs remplacements et consommateurs sont raccordés. Ces suppressions ne sont pas exécutées pendant l’écriture du document. Les états, références binaires et médias restent conservés.

```text
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Frame.Encoding.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Jit.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Simd.Common.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Enums/Arm64.Condition.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Enums/Arm64.Register.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Arithmetic.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Frame.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Jit.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Relocations.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Simd.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Calls.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Compiler.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Entry.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Floating.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Integer.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Links.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.State.cs
src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Jit.Arm64.Values.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Integer.Division.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Callback.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Compilation.Policy.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.IR.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.IR.Diagnostics.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Memory.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Register.Pools.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Code.Mapping.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Conversion.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Floating.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Fma.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Leading.Zeros.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Allocation.Contracts.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Block.Links.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Callback.Effect.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Execution.Frame.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Memory.Layout.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Runtime.Policy.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Machine.Image.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Relocation.cs
src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Unavailable.cs
src/RetroMediaLab.Chips/Common/Dynarec/Enums/Native.Architecture.cs
src/RetroMediaLab.Chips/Common/Dynarec/Enums/Native.CallingConvention.cs
src/RetroMediaLab.Chips/Common/Dynarec/Interfaces/Native.CodeBuffer.Interface.cs
src/RetroMediaLab.Chips/Common/Dynarec/Interfaces/Native.ExecutableMemory.Interface.cs
src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.Arm64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.Code.Mapping.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.Unwind.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.X64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.X86.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Arm64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Code.Mapping.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.X64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Arm64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Code.Mapping.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Unwind.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.X64.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.X86.Abi.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Block.Binding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Dependency.Index.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Link.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Pool.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Queue.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Entry.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Helper.State.Synchronization.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Compilation.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Diagnostics.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Engine.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Floating.Environment.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Frame.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/IR/Jit.IR.Builder.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/IR/Jit.IR.Optimization.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/IR/Jit.IR.State.Forwarding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/IR/Jit.IR.Verification.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Memory/Jit.Memory.Context.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Memory/Jit.Memory.Value.Codec.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Memory/Jit.Native.Memory.Kernel.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Memory/Jit.Native.Page.Table.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Availability.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Code.Mapping.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Code.Owner.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Code.Pool.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.CodeBuffer.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.ExecutableMemory.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Floating.Probe.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Pending.Releases.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Platform.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Region.Allocator.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Relocations.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Shared.Code.Cache.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Unwind/Native.Dwarf.Registration.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Unwind/Native.Dwarf.Unwind.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Unwind/Native.Windows.Unwind.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Registers/Jit.Liveness.cs
src/RetroMediaLab.Chips/Common/Dynarec/Services/Registers/Jit.Register.Allocator.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Constants/X64.CodeBuffer.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Arithmetic.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Bit.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Condition.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Register.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Shift.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Unary.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Enums/X64.Width.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Calls.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Compiler.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Entry.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Floating.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Integer.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Links.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.State.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Values.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.CodeBuffer.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Arithmetic.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Relocations.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Simd.cs
src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Instruction.Encoding.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Jit.Encoding.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Simd.Encoding.Constants.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Arithmetic.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Condition.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Register.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Shift.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Calls.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Compiler.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Entry.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Floating.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Integer.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Links.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Shifts.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.State.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Jit.X86.Values.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Arithmetic.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Control.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Jit.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Memory.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Relocations.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Simd.cs
src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.cs
```

## 2. Fichiers conservés

Le pont macOS ci-dessous est indépendant des anciens contrats Jit/ExecutionFrame. Il fournit le mapping exécutable et la copie native sous protection d’écriture. Le nouveau propriétaire de code doit utiliser une arène partagée : le pont actuel n’accepte qu’une région active.

```text
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.c
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.h
src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.targets
```

L’import de `Native.Jit.Mapping.targets` dans `RetroMediaLab.Chips.csproj` reste valide à ce chemin. Aucun appel vers l’ancien moteur C# n’est conservé.

## 3. Nouvelle arborescence

```text
src/RetroMediaLab.Chips/Common/Dynarec/
├── Constants/
│   ├── Dynarec.Constants.cs
│   ├── Dynarec.Diagnostics.Constants.cs
│   ├── Dynarec.Platform.Constants.cs
│   ├── Dynarec.Intel.Constants.cs
│   ├── Dynarec.Arm64.Constants.cs
│   ├── Dynarec.Memory.Constants.cs
│   ├── Dynarec.Unwind.Constants.cs
│   └── Dynarec.Floating.Constants.cs
├── Enums/
│   └── Dynarec.Enums.cs
├── Diagnostics/
│   └── Dynarec.Errors.cs
├── Contracts/
│   ├── Dynarec.Contracts.cs
│   ├── Dynarec.Diagnostic.Contracts.cs
│   ├── Dynarec.Memory.Contracts.cs
│   └── Dynarec.Execution.Contracts.cs
├── Platforms/
│   ├── Dynarec.Abi.cs
│   ├── Dynarec.Unwind.cs
│   └── MacOS/Native/Native.Jit.Mapping.{c,h,targets}
├── Compilation/
│   ├── Dynarec.IR.cs
│   ├── Dynarec.Compiler.cs
│   ├── Dynarec.Budget.cs
│   ├── Dynarec.Optimizations.cs
│   ├── Dynarec.Moves.cs
│   ├── Dynarec.Buffer.cs
│   ├── Dynarec.Intel.cs
│   └── Dynarec.Registers.cs
├── Runtime/
│   ├── Dynarec.Runtime.cs
│   ├── Dynarec.Execution.cs
│   ├── Dynarec.Clock.cs
│   ├── Dynarec.Code.cs
│   ├── Dynarec.Cache.cs
│   ├── Dynarec.Bindings.cs
│   ├── Dynarec.Memory.cs
│   ├── Dynarec.Guest.Memory.cs
│   └── Dynarec.Services.cs
├── X64/Services/Compilation/Dynarec.X64.cs
├── X86/Services/Compilation/Dynarec.X86.cs
└── Arm64/Services/Compilation/Dynarec.Arm64.cs
```

Les constantes et diagnostics ne sont pas dupliqués dans chaque backend. Les erreurs exposent un identifiant stable, une clé de traduction et des paramètres. Les traductions futures appartiennent au catalogue commun de l’application appelante ; Chips ne référence pas l’application et ne choisit pas sa langue. Le message invariant reste un diagnostic technique. Aucun traitement ne doit traduire en analysant sa phrase.

Les frontends des puces doivent produire le nouveau graphe et déclarer leurs effets. L’ancien `Jit.IFrontend` et l’ancien runtime ne sont pas conservés derrière un adaptateur.

Le backend x86 décrit les ABI Windows et Linux ; `HostTarget` rejette macOS x86 32 bits. Les backends x64 et ARM64 distinguent Windows, Linux et macOS. Cette couverture du code ne constitue pas une validation des plateformes. La migration des frontends des puces vers les nouveaux contrats reste distincte de ce remplacement de Common.

## 4. Références de code

- Dynarmic fourni avec Azahar : `backend/x64/block_of_code.cpp`, `GenRunCode` ; `reg_alloc.cpp`, `HostCall`. Les passes `ir/opt/identity_removal_pass.cpp` et `a32_get_set_elimination_pass.cpp` servent aussi à la réécriture SSA et à l’élimination des Get/Set redondants.
- DuckStation : `src/core/cpu_recompiler_x64.cpp`, `CodeCache::EmitASMFunctions` et `GenerateLoad` ; `cpu_code_cache.cpp`, publication et invalidation LUT.
- Flycast : `core/hw/sh4/dyna/ssa_regalloc.h` et `core/rec-x64/x64_regalloc.h`.
- Beebjit : `jit.c`, `jit_enter` et invalidation de plages.
- Ryubing : `src/ARMeilleure/Translation/Translator.cs`, `FunctionTable` et `Stubs.DispatchLoop` ; `State/NativeContext.cs`.
- PCSX2 : `common/emitter/simd.cpp`, définitions `xPADD`, `xPSUB`, `xPMUL`, `xPSRL`, `xPSLL` et `xPSHUF`.
- RPCS3 : `rpcs3/Emu/Cell/SPULLVMRecompiler.cpp`, chaînage terminal vers `spu_dispatcher`, conventions internes et pipeline `EarlyCSEPass`, `InstCombinePass`, `DSEPass`, `ADCEPass`. Le remplacement contient ses passes locales ; il n’intègre pas LLVM.
- shadPS4 : `src/core/cpu_patches.cpp`, `RegisterPatchModule`, `UnregisterPatchModule` et `PrePatchInstructions` ; Kyty : `source/emulator/include/Emulator/Loader/Jit.h` et `src/Loader/RuntimeLinker.cpp`. Leurs patchs et trampolines ciblent l’exécution x64 du programme invité. Ils ne constituent pas une traduction universelle des autres jeux d’instructions.
- PCem : `src/codegen/arm64/codegen_backend_arm64.c` et `codegen_backend_arm64_ops.c`, séparation des accès directs et routines mémoire, encodages AArch64.
- Windows ARM64 : SDK local `Windows Kits/10/Include/10.0.28000.0/shared/kxarm64unw.h` ; [format officiel des trames et fragments](https://learn.microsoft.com/en-us/cpp/build/arm64-exception-handling?view=msvc-170). Le corps chaîné utilise un prologue hérité décrit par `end_c` ; l’entrée décrit son prologue et son épilogue physiques.

Sources locales sous `artifacts/References/Machines/`. Les mécanismes de ces fichiers fondent le remplacement ; les instructions propres à leurs CPU ne deviennent pas du code générique Common.

## 5. Code des fichiers

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Constants.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class Limits
    {
        internal const int NoIndex = -1;
        internal const uint NativeCodeRevision = 1;
        internal const int GuidBytes = 16;
        internal const int FingerprintBytes = 32;
        internal const int AddressBits = 64;
        internal const int ByteBits = 8;
        internal const int DispatchIndexBits = 8;
        internal const int MaximumGuestPageShift = 30;
        internal const int CopyScratchBytes = 16;
        internal const int StorageAlignmentBytes = 16;
        internal const ulong VectorScratchMask = 0b11;
        internal const int DispatchEntries = 1 << DispatchIndexBits;
        internal const ulong DispatchMask = DispatchEntries - 1;
        internal const int Int32Bytes = sizeof(int);
        internal const int Int64Bytes = sizeof(long);
        internal const int StackAlignment = 16;
        internal const nuint StorageAlignment = StorageAlignmentBytes;
        internal const int Pointer32 = sizeof(uint);
        internal const int Pointer64 = sizeof(ulong);
        internal const int Pointer64Shift = 3;
        internal const int Pointer32Shift = 2;
        internal const int WindowsX64ShadowBytes = 32;
        internal const int X64PreservedVectorBytes = 16;
        internal const int Arm64PreservedVectorBytes = 8;
        internal const int X86StackRegister = 4;
        internal const int X86FrameRegister = 5;
        internal const int Arm64PlatformRegister = 18;
        internal const int Arm64FrameRegister = 29;
        internal const int Arm64LinkRegister = 30;
        internal const int Arm64StackRegister = 31;
        internal const int X86Context = 6, X86Spills = 7, X86State = 3, X86Budget = NoIndex;
        internal const int X64Context = 15, X64Spills = 14, X64State = 3;
        internal const int X64Budget = 12, X64Executed = 5, X64Memory = 13;
        internal const int Arm64Context = 28, Arm64Spills = 27, Arm64State = 26;
        internal const int Arm64Budget = 25, Arm64Executed = 23, Arm64Memory = 24;
    }

    internal static class AbiRegisters
    {
        internal static ReadOnlySpan<int> X86Values => [2];
        internal static ReadOnlySpan<int> X86Vectors => [2, 3, 4, 5, 6, 7];
        internal static ReadOnlySpan<int> Arm64Values
            => [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 19, 20, 21, 22];
        internal static ReadOnlySpan<int> Arm64Vectors
            => [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
                16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31];
        internal static ReadOnlySpan<int> X64Values => [2, 6, 7, 8, 9, 10, 11];
        internal static ReadOnlySpan<int> X64Vectors => [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> X86Saved => [3, 5, 6, 7];
        internal static ReadOnlySpan<int> WindowsX64Arguments => [1, 2, 8, 9];
        internal static ReadOnlySpan<int> SysVX64Arguments => [7, 6, 2, 1, 8, 9];
        internal static ReadOnlySpan<int> FirstFour => [0, 1, 2, 3];
        internal static ReadOnlySpan<int> FirstEight => [0, 1, 2, 3, 4, 5, 6, 7];
        internal static ReadOnlySpan<int> WindowsX64Saved => [3, 5, 6, 7, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> SysVX64Saved => [3, 5, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> WindowsX64Vectors => [6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> Arm64Saved => [19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29];
        internal static ReadOnlySpan<int> Arm64SavedVectors => [8, 9, 10, 11, 12, 13, 14, 15];
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Platform.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class PlatformConstants
    {
        internal const string WindowsLibrary = "kernel32.dll";
        internal const string LibC = "libc";
        internal const string LibGcc = "libgcc_s.so.1";
        internal const string MacLibrary = "retromedialab.chips.dynarec.macos";
        internal const string DarwinLibrary = "/usr/lib/libSystem.B.dylib";
        internal const string RegisterFrame = "__register_frame";
        internal const string DeregisterFrame = "__deregister_frame";
        internal const string RegionName = "RML.NativeCode";
        internal const string CreateRegion = "rml_jit_region_create";
        internal const string WriteRegion = "rml_jit_region_write";
        internal const string DestroyRegion = "rml_jit_region_destroy";
        internal const string MemfdCreate = "memfd_create";
        internal const string Truncate = "ftruncate64";
        internal const string Map = "mmap";
        internal const string Unmap = "munmap";
        internal const string Close = "close";
        internal const string ClearCache = "__clear_cache";
        internal static readonly nint InvalidMapping = -1;
        internal static readonly nint AnonymousFile = -1;
        internal const uint WindowsMaximumProtection = 0x40;
        internal const uint WindowsReadWriteView = 0x0004 | 0x0002;
        internal const uint WindowsReadExecuteView = 0x0004 | 0x0020;
        internal const uint LinuxCloseOnExec = 0x0001;
        internal const int UnixReadWrite = 0x01 | 0x02;
        internal const int UnixReadExecute = 0x01 | 0x04;
        internal const int UnixShared = 0x01;
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Intel.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class IntelRegisters
    {
        internal const int Accumulator = 0;
        internal const int Count = 1;
        internal const int Data = 2;
    }

    internal static class IntelEncoding
    {
        internal const int LowRegisterMask = 7;
        internal const int ExtendedRegister = 8;
        internal const int RegisterLimit32 = 8;
        internal const int RegisterLimit64 = 16;
        internal const int ConditionCount = 16;
        internal const byte Rex = 0x40;
        internal const byte RexW = 0x08;
        internal const byte RexR = 0x04;
        internal const byte RexB = 0x01;
        internal const byte Escape = 0x0F;
        internal const byte Operand16 = 0x66;
        internal const byte ModRegister = 0xC0;
        internal const byte ModDisp8 = 0x40;
        internal const byte ModDisp32 = 0x80;
        internal const int RegFieldShift = 3;
        internal const int StackAddress = 4;
        internal const int FrameAddress = 5;
        internal const byte StackIndex = 0x24;
        internal const byte MoveImmediate = 0xB8;
        internal const byte MoveRegister = 0x89;
        internal const byte Load = 0x8B;
        internal const byte Address = 0x8D;
        internal const byte Store = 0x89;
        internal const byte StoreByte = 0x88;
        internal const byte ZeroExtendByte = 0xB6;
        internal const byte ZeroExtendWord = 0xB7;
        internal const byte SignExtendByte = 0xBE;
        internal const byte SignExtendWord = 0xBF;
        internal const byte SignExtendDword = 0x63;
        internal const byte Add = 0x01;
        internal const byte Or = 0x09;
        internal const byte And = 0x21;
        internal const byte Subtract = 0x29;
        internal const byte Xor = 0x31;
        internal const byte Compare = 0x39;
        internal const byte CompareMemory = 0x3B;
        internal const byte ByteSwap = 0xC8;
        internal const byte AboveCondition = 7;
        internal const byte Test = 0x85;
        internal const byte Multiply = 0xAF;
        internal const byte Push = 0x50;
        internal const byte Pop = 0x58;
        internal const byte Indirect = 0xFF;
        internal const int CallGroup = 2;
        internal const int JumpGroup = 4;
        internal const byte Jump = 0xE9;
        internal const byte ConditionalJump = 0x80;
        internal const byte SetCondition = 0x90;
        internal const byte Return = 0xC3;
        internal const byte ImmediateGroup = 0x81;
        internal const byte ImmediateGroup8 = 0x83;
        internal const int AddGroup = 0;
        internal const int OrGroup = 1;
        internal const int AndGroup = 4;
        internal const int SubtractGroup = 5;
        internal const int XorGroup = 6;
        internal const int CompareGroup = 7;
        internal const byte UnaryGroup = 0xF7;
        internal const int NotGroup = 2;
        internal const int NegateGroup = 3;
        internal const byte ShiftImmediate = 0xC1;
        internal const byte ShiftCl = 0xD3;
        internal const byte ShiftByteImmediate = 0xC0;
        internal const byte ShiftByteCl = 0xD2;
        internal const byte EqualCondition = 4;
        internal const byte NotEqualCondition = 5;
        internal const byte BelowCondition = 2;
        internal const byte AboveOrEqualCondition = 3;
        internal const byte LessCondition = 12;
        internal const int RotateRightGroup = 1;
        internal const int ShiftLeftGroup = 4;
        internal const int ShiftRightGroup = 5;
        internal const int ShiftArithmeticGroup = 7;
        internal const byte ConditionalMove = 0x40;
        internal const byte SseUnalignedPrefix = 0xF3;
        internal const byte VectorLoad = 0x6F;
        internal const byte VectorStore = 0x7F;
        internal const byte FloatingControl = 0xAE;
        internal const byte Scalar32 = 0xF3;
        internal const byte Scalar64 = 0xF2;
        internal const byte ScalarLoad = 0x10;
        internal const byte ScalarStore = 0x11;
        internal const byte AddFloat = 0x58;
        internal const byte SubtractFloat = 0x5C;
        internal const byte MultiplyFloat = 0x59;
        internal const byte DivideFloat = 0x5E;
        internal const byte SqrtFloat = 0x51;
        internal const byte VectorAnd = 0xDB;
        internal const byte VectorOr = 0xEB;
        internal const byte VectorXor = 0xEF;
        internal const byte BitsToVector = 0x6E;
        internal const byte BitsFromVector = 0x7E;
        internal const byte MoveHighToLow = 0x12;
        internal const byte UnpackLowQuadwords = 0x6C;
        internal const byte RipRelative = 0x05;
        internal const int VectorScratch = 0;
        internal const int SecondVectorScratch = 1;
        internal const int LoadMxcsrGroup = 2;
        internal const int StoreMxcsrGroup = 3;
    }
    internal static class PackedEncoding
    {
        internal const byte Add64 = 0xD4, Subtract64 = 0xFB, MultiplyUnsigned32 = 0xF4;
        internal const byte And = 0xDB, Or = 0xEB, Xor = 0xEF;
        internal const byte ShiftWord = 0x71, ShiftDword = 0x72, ShiftQuadword = 0x73;
        internal const byte ShiftLeft64 = 0xF3, ShiftRight64 = 0xD3;
        internal const int LeftGroup = 6, RightGroup = 2, ArithmeticGroup = 4;
        internal const byte Shuffle = 0x70;
        internal const byte ReverseWords = 0x1B, ReversePairWords = 0xB1;
        internal const byte SwapQuadwords = 0x4E, BroadcastHighDword = 0x55;
        internal const byte Fstp32 = 0xD9, Fstp64 = 0xDD;
        internal const int FstpGroup = 3;
        internal const int Low32Bits = sizeof(uint) * Limits.ByteBits;
        internal const int QuadwordBits = sizeof(ulong) * Limits.ByteBits;
        internal const int QuadwordCountMask = QuadwordBits - 1;
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Arm64.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class ArmEncoding
    {
        internal const int RegisterMask = 31;
        internal const int RegisterShift = 5;
        internal const int SecondRegisterShift = 16;
        internal const int ImmediateShift = 10;
        internal const int HalfwordShift = 21;
        internal const int HalfwordBits = 16;
        internal const ulong HalfwordMask = 0xFFFF;
        internal const uint Wide = 0x80000000;
        internal const uint WideBitfield = 0x80400000;
        internal const uint SetFlags = 0x20000000;
        internal const uint SubtractBit = 0x40000000;
        internal const uint MoveRegister = 0x2A0003E0;
        internal const uint MoveZero = 0x52800000;
        internal const uint MoveKeep = 0x72800000;
        internal const uint Add = 0x0B000000;
        internal const uint Subtract = 0x4B000000;
        internal const uint And = 0x0A000000;
        internal const uint Or = 0x2A000000;
        internal const uint Xor = 0x4A000000;
        internal const uint Multiply = 0x1B007C00;
        internal const uint AddImmediate = 0x11000000;
        internal const uint UnsignedBitfield = 0x53000000;
        internal const uint SignedBitfield = 0x13000000;
        internal const uint Extract = 0x13800000;
        internal const uint ShiftLeftVariable = 0x1AC02000;
        internal const uint ShiftRightVariable = 0x1AC02400;
        internal const uint ShiftArithmeticVariable = 0x1AC02800;
        internal const uint RotateRightVariable = 0x1AC02C00;
        internal const uint LoadScaled = 0x39400000;
        internal const uint StoreScaled = 0x39000000;
        internal const uint SignedLoadScaled = 0x39800000;
        internal const uint LoadUnscaled = 0x38400000;
        internal const uint StoreUnscaled = 0x38000000;
        internal const uint SignedLoadUnscaled = 0x38800000;
        internal const uint SignedResult32 = 0x00400000;
        internal const int SizeShift = 30;
        internal const int UnscaledImmediateShift = 12;
        internal const uint UnscaledImmediateMask = 0x1FF;
        internal const int UnscaledMinimum = -256;
        internal const int UnscaledMaximum = 255;
        internal const int ImmediateMaximum = 4095;
        internal const int ConditionCount = 16;
        internal const int BranchBits = 26;
        internal const int ConditionalBranchBits = 19;
        internal const uint Branch = 0x14000000;
        internal const uint ConditionalBranch = 0x54000000;
        internal const uint BranchMask = 0x03FFFFFF;
        internal const uint ConditionalBranchMask = 0x00FFFFE0;
        internal const uint CallRegister = 0xD63F0000;
        internal const uint JumpRegister = 0xD61F0000;
        internal const uint Return = 0xD65F03C0;
        internal const int InstructionBytes = sizeof(uint);
        internal const uint LiteralLoad64 = 0x58000000;
        internal const int LiteralDataWords = 2;
        internal const int LiteralSkipWords = 3;
        internal const uint StorePairPre = 0xA9800000;
        internal const uint LoadPairPost = 0xA8C00000;
        internal const uint StoreDoublePair = 0x6D000000;
        internal const uint LoadDoublePair = 0x6D400000;
        internal const int PairScale = sizeof(ulong);
        internal const int PairImmediateShift = 15;
        internal const int PairSecondShift = 10;
        internal const uint PairMask = 0x7F;
        internal const int PairMinimum = -64;
        internal const int PairMaximum = 63;
        internal const uint ReadFpcr = 0xD53B4400;
        internal const uint WriteFpcr = 0xD51B4400;
        internal const uint ReadFpsr = 0xD53B4420;
        internal const uint WriteFpsr = 0xD51B4420;
        internal const int Scratch = 16;
        internal const int SecondScratch = 17;
        internal const int ThirdScratch = 15;
        internal const uint ConditionalSelect = 0x1A800000;
        internal const uint Reverse16 = 0x5AC00400;
        internal const uint Reverse32 = 0x5AC00800;
        internal const uint Reverse64 = 0xDAC00C00;
        internal const int SelectConditionShift = 12;
        internal const byte EqualCondition = 0, NotEqualCondition = 1;
        internal const byte BelowCondition = 3, AboveCondition = 8, SignedLessCondition = 11;
        internal const uint ScalarMove32 = 0x1E204000, ScalarDoubleBit = 0x00400000;
        internal const uint VectorMove128 = 0x4EA01C00;
        internal const uint FloatAdd32 = 0x1E202800, FloatSubtract32 = 0x1E203800;
        internal const uint FloatMultiply32 = 0x1E200800, FloatDivide32 = 0x1E201800;
        internal const uint FloatSqrt32 = 0x1E21C000;
        internal const uint VectorAnd128 = 0x4E201C00, VectorOr128 = 0x4EA01C00, VectorXor128 = 0x6E201C00;
        internal const uint FloatLoad32 = 0xBD400000, FloatStore32 = 0xBD000000;
        internal const uint FloatLoad64 = 0xFD400000, FloatStore64 = 0xFD000000;
        internal const uint VectorLoad128 = 0x3DC00000, VectorStore128 = 0x3D800000;
        internal const uint FloatingUnscaledBit = 0x01000000;
        internal const uint GeneralToFloat32 = 0x1E270000, FloatToGeneral32 = 0x1E260000;
        internal const uint GeneralToFloat64 = 0x9E670000, FloatToGeneral64 = 0x9E660000;
        internal const uint VectorReverse64 = 0x4E200800, VectorExtract = 0x6E000000;
        internal const int VectorExtractByteShift = 11;
        internal const int FirstCalleeSaved = 19;
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Memory.Constants.cs`

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class MemoryOffsets
    {
        internal static readonly int SpaceBytes = Marshal.SizeOf<NativeMemorySpace>();
        internal static readonly int Root = checked((int)Marshal.OffsetOf<NativeMemorySpace>(nameof(NativeMemorySpace.Root)));
        internal static readonly int Backing = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.Backing)));
        internal static readonly int Permissions = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.Permissions)));
        internal static readonly int Host = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Host)));
        internal static readonly int Length = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Length)));
        internal static readonly int Flags = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Flags)));
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Unwind.Constants.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class UnwindEncoding
    {
        internal const byte WindowsVersion = 1;
        internal const int PushNonvolatile = 0;
        internal const int AllocateLarge = 1;
        internal const int AllocateSmall = 2;
        internal const int SaveVector128 = 8;
        internal const int SaveVector128Far = 9;
        internal const int OperationShift = 8;
        internal const int InformationShift = 12;
        internal const int RegisterCount = 16;
        internal const int SmallAllocationMaximum = 128;
        internal const int GeneralScale = sizeof(ulong);
        internal const int VectorScale = 16;
        internal const int RecordAlignment = sizeof(uint);
        internal const uint SingleFunction = 1;
        internal const byte CieVersion = 1;
        internal static ReadOnlySpan<byte> CieAugmentation => [(byte)'z', (byte)'R', 0];
        internal const byte AbsolutePointer = 0;
        internal const byte DefineCfa = 0x0C;
        internal const byte SavedRegister = 0x05;
        internal const byte RestoreRegister = 0x06;
        internal const byte SameValue = 0x08;
        internal const byte AdvanceBase = 0x40;
        internal const byte Advance1 = 0x02;
        internal const byte Advance2 = 0x03;
        internal const byte Advance4 = 0x04;
        internal const int CompactAdvanceLimit = 64;
        internal const int LebShift = 7;
        internal const byte LebMask = 0x7F;
        internal const byte LebSign = 0x40;
        internal const byte LebContinuation = 0x80;
        internal const int X86Return = 8;
        internal const int X64Return = 16;
        internal const int X86VectorBase = 21;
        internal const int X64VectorBase = 17;
        internal const int ArmVectorBase = 64;
        internal static ReadOnlySpan<int> X64DwarfRegisters => [0, 2, 1, 3, 7, 6, 4, 5, 8, 9, 10, 11, 12, 13, 14, 15];
    }
    internal static class ArmUnwindEncoding
    {
        internal const int MaximumFunctionWords = 0x3FFFF;
        internal const int EpilogCountShift = 22, CodeWordsShift = 27;
        internal const int MaximumInlineCodeWords = 31, MaximumExtendedCodeWords = 255;
        internal const int ExtendedCodeWordsShift = 16;
        internal const int MaximumEpilogIndex = 0x3FF;
        internal const int FirstInteger = 19, LastIntegerPair = 27, FirstVector = 8, LastVectorPair = 14;
        internal const int RegisterHighShift = 2, RegisterLowShift = 6, RegisterLowMask = 3;
        internal const int MaximumPairOffset = 63, MediumUnits = 0x800, LargeUnits = 0x1000000;
        internal const int SmallUnits = 0x20, UnitBytes = 16, HighByteShift = 8, HighWordShift = 16;
        internal const int MediumHighMask = 7;
        internal const byte AllocateMedium = 0xC0, AllocateLarge = 0xE0;
        internal const byte SaveFpLrPre = 0x80, SaveIntegerPairPre = 0xCC, SaveVectorPair = 0xD8;
        internal const byte SetFrame = 0xE1, Nop = 0xE3, End = 0xE4, EndChain = 0xE5;
        internal const int PdataBytes = sizeof(uint) * 2;
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Floating.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class FloatingEncoding
    {
        internal const uint MxcsrDefault = 0x1F80;
        internal const uint MxcsrBaselineMask = 0xFFBF;
        internal const uint MxcsrExceptionMasks = 0x1F80;
        internal const ulong FpcrBaselineMask = 0x03C00000;
        internal const ulong FpsrBaselineMask = 0x0800009F;
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Diagnostics.Constants.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class ErrorCatalog
    {
        internal static readonly ErrorDefinition Target =
            new(ErrorCode.Target, "DYN0001", "Dynarec.Error.Target", "No native backend is available for this process ABI.");
        internal static readonly ErrorDefinition Layout =
            new(ErrorCode.Layout, "DYN0002", "Dynarec.Error.Layout", "Invalid native execution layout.");
        internal static readonly ErrorDefinition State =
            new(ErrorCode.State, "DYN0003", "Dynarec.Error.State", "Invalid guest state description.");
        internal static readonly ErrorDefinition Service =
            new(ErrorCode.Service, "DYN0004", "Dynarec.Error.Service", "Invalid native service contract.");
        internal static readonly ErrorDefinition Code =
            new(ErrorCode.Code, "DYN0005", "Dynarec.Error.Code", "Invalid compiled code or translation dependency.");
        internal static readonly ErrorDefinition Session =
            new(ErrorCode.Session, "DYN0006", "Dynarec.Error.Session", "The native session is active or belongs to another thread.");
        internal static readonly ErrorDefinition Capacity =
            new(ErrorCode.Capacity, "DYN0007", "Dynarec.Error.Capacity", "The native execution capacity is insufficient.");
        internal static readonly ErrorDefinition Graph =
            new(ErrorCode.Graph, "DYN0008", "Dynarec.Error.Graph", "Invalid intermediate representation.");
        internal static readonly ErrorDefinition Unwind =
            new(ErrorCode.Unwind, "DYN0010", "Dynarec.Error.Unwind", "Invalid native unwind information or registration.");
        internal static readonly ErrorDefinition SystemFailure =
            new(ErrorCode.SystemFailure, "DYN0009", "Dynarec.Error.SystemFailure", "A system error interrupted native execution.");

        internal static ErrorDefinition Get(ErrorCode code) => code switch
        {
            ErrorCode.Target => Target,
            ErrorCode.Layout => Layout,
            ErrorCode.State => State,
            ErrorCode.Service => Service,
            ErrorCode.Code => Code,
            ErrorCode.Session => Session,
            ErrorCode.Capacity => Capacity,
            ErrorCode.Graph => Graph,
            ErrorCode.SystemFailure => SystemFailure,
            ErrorCode.Unwind => Unwind,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        };
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Enums/Dynarec.Enums.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal enum DataType : byte { I8, I16, I32, I64, F32, F64, V128 }

    internal enum ExitReason : uint
    {
        None, Budget, Stop, Interrupt, CodeMissing, Invalidated,
        Service, Fault, Unsupported, Pending
    }

    [Flags]
    internal enum Pending : int
    {
        None = 0, Stop = 1, Interrupt = 2, Invalidated = 4, Deadline = 8
    }

    [Flags]
    internal enum MemoryEffects : byte
    {
        None = 0, Read = 1, Write = 2, Mapping = 4, Observable = 8
    }

    [Flags]
    internal enum TimingEffects : byte
    {
        None = 0, Observe = 1, Advance = 2, Reschedule = 4
    }

    internal enum HostArchitecture : byte { X86, X64, Arm64 }

    internal enum HostSystem : byte { Windows, Linux, MacOS }
    [Flags]
    internal enum PageAccess : uint { None = 0, Read = 1, Write = 2, Device = 4 }
    [Flags]
    internal enum BackingFlags : uint { None = 0, ObservedCode = 1 }

    internal enum IrOp : byte
    {
        Constant, Copy, Add, Subtract, Multiply, And, Or, Xor, Not, Negate,
        ShiftLeft, ShiftRight, ShiftArithmetic, RotateRight,
        Equal, LessSigned, LessUnsigned, Select, ZeroExtend, SignExtend, Truncate,
        LoadState, StoreState, LoadMemory, StoreMemory,
        FloatAdd, FloatSubtract, FloatMultiply, FloatDivide, FloatSqrt,
        VectorAnd, VectorOr, VectorXor,
        Service, BudgetGuard, ChargeCycles, Guard
    }

    internal enum TerminalKind : byte { Jump, Branch, Exit }
    internal enum LocationField : byte { Pc, Mode, Variant, MemoryView, Continuation }
    internal enum CallArgumentKind : byte { Value, Context, SpillAddress }
    internal enum CacheImageKind : byte { Region, Entry, MissingCode }
    internal enum FrameActionKind : byte
    {
        PushGeneral, Allocate, SaveVector, SetFrame, PushPairGeneral, SaveVectorPair,
        RestoreGeneral, RestoreVector, Release, PopGeneral, PopPairGeneral,
        RestoreVectorPair, SetStackFromFrame
    }

    internal enum ErrorCode : ushort
    {
        Target = 1, Layout = 2, State = 3, Service = 4, Code = 5,
        Session = 6, Capacity = 7, Graph = 8, SystemFailure = 9, Unwind = 10
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Diagnostic.Contracts.cs`

```csharp
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

public interface IDynarecDiagnostic
{
    string DiagnosticId { get; }
    string LocalizationKey { get; }
    IReadOnlyList<object?> Arguments { get; }
}
```

Le consommateur traduit `LocalizationKey` dans sa langue puis applique `Arguments`
au format traduit. Il utilise `Exception.Message` comme diagnostic technique de
secours lorsqu’une clé manque. `DiagnosticId` reste identique dans toutes les
langues. Les paramètres contiennent les valeurs techniques, pas des morceaux de
phrases à traduire. Le contrat public permet cette présentation sans exposer les
types internes du compilateur et sans analyser le texte anglais de l’exception.
Les ressources linguistiques restent dans la couche de présentation ; aucune
résolution de langue n’intervient dans le chemin d’exécution natif.

### `src/RetroMediaLab.Chips/Common/Dynarec/Diagnostics/Dynarec.Errors.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ErrorDefinition(
        ErrorCode Code, string Id, string LocalizationKey, string InvariantFormat);

    internal sealed class DynarecException : Exception, IDynarecDiagnostic
    {
        private readonly object?[] _arguments;
        private readonly IReadOnlyList<object?> _view;
        internal ErrorDefinition Definition { get; }
        internal ErrorCode Code => Definition.Code;
        public string DiagnosticId => Definition.Id;
        public string LocalizationKey => Definition.LocalizationKey;
        public IReadOnlyList<object?> Arguments => _view;

        internal DynarecException(ErrorDefinition definition, Exception? inner,
            params object?[] arguments)
            : base(string.Format(CultureInfo.InvariantCulture,
                definition.InvariantFormat, arguments), inner)
        {
            Definition = definition;
            _arguments = (object?[])arguments.Clone();
            _view = Array.AsReadOnly(_arguments);
        }
    }

    internal static class Errors
    {
        internal static DynarecException Create(ErrorCode code,
            params object?[] arguments)
            => new(ErrorCatalog.Get(code), null, arguments);

        internal static DynarecException Wrap(Exception error)
        {
            ArgumentNullException.ThrowIfNull(error);
            return error as DynarecException ??
                new DynarecException(ErrorCatalog.SystemFailure, error);
        }
    }
    internal sealed class FaultSink : IDisposable
    {
        private nint _handle;
        private Exception? _error;
        internal FaultSink() => _handle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        internal nint Address => _handle;
        internal void Capture(Exception error) => Interlocked.CompareExchange(ref _error, error, null);
        internal Exception? Take() => Interlocked.Exchange(ref _error, null);
        public void Dispose()
        {
            nint handle = Interlocked.Exchange(ref _handle, 0);
            if (handle != 0) GCHandle.FromIntPtr(handle).Free();
        }
    }

    // Called only from the catch of a typed managed helper. Never throw across
    // the unmanaged call boundary, including while recording the original error.
    internal static unsafe void ReportFault(NativeContext* context, Exception error)
    {
        if (context == null) return;
        try
        {
            if (context->FaultOwner != 0 &&
                GCHandle.FromIntPtr(context->FaultOwner).Target is FaultSink sink)
                sink.Capture(error);
        }
        catch { }
        finally { context->Reason = ExitReason.Fault; }
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Contracts.cs`

```csharp
using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static int Bytes(DataType type) => type switch
    {
        DataType.I8 => sizeof(byte),
        DataType.I16 => sizeof(ushort),
        DataType.I32 or DataType.F32 => sizeof(uint),
        DataType.I64 or DataType.F64 => sizeof(ulong),
        DataType.V128 => 2 * sizeof(ulong),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct TranslationLocation
    {
        internal readonly ulong Pc;
        internal readonly ulong Mode;
        internal readonly ulong Variant;
        internal readonly ulong MemoryView;
        internal readonly uint Continuation;
        internal TranslationLocation(ulong pc, ulong mode, ulong variant,
            ulong memoryView, uint continuation = 0)
        {
            Pc = pc; Mode = mode; Variant = variant; MemoryView = memoryView;
            Continuation = continuation;
        }
    }

    internal readonly record struct TranslationIdentity(
        Guid Frontend, ulong Revision, ulong StateLayout, ulong ServiceLayout);

    internal readonly record struct StateField(int Id, int Offset, DataType Type)
    {
        internal void Validate(int stateBytes)
        {
            int bytes = Bytes(Type);
            if (Id < 0 || Offset < 0 || stateBytes < bytes || Offset > stateBytes - bytes)
                throw Errors.Create(ErrorCode.State);
        }
    }

    internal sealed class FieldSet
    {
        private readonly int[] _fields;
        internal bool All { get; }
        internal ReadOnlySpan<int> Fields => _fields;
        internal static FieldSet Empty { get; } = new(false, []);
        internal static FieldSet Every { get; } = new(true, []);

        internal FieldSet(bool all, ReadOnlySpan<int> fields)
        {
            if (all && !fields.IsEmpty)
                throw Errors.Create(ErrorCode.Service);
            _fields = fields.ToArray();
            Array.Sort(_fields);
            for (int i = 0; i < _fields.Length; i++)
                if (_fields[i] < 0 || i != 0 && _fields[i] == _fields[i - 1])
                    throw Errors.Create(ErrorCode.Service);
            All = all;
        }

        internal bool Contains(int id)
            => All || Array.BinarySearch(_fields, id) >= 0;
    }

    internal sealed class ServiceEffects
    {
        internal FieldSet Reads { get; }
        internal FieldSet Writes { get; }
        internal MemoryEffects Memory { get; }
        internal TimingEffects Timing { get; }
        internal bool MayExit { get; }
        internal bool ChangesFloatingEnvironment { get; }

        internal ServiceEffects(FieldSet reads, FieldSet writes,
            MemoryEffects memory, TimingEffects timing, bool mayExit,
            bool changesFloatingEnvironment)
        {
            ArgumentNullException.ThrowIfNull(reads);
            ArgumentNullException.ThrowIfNull(writes);
            if ((memory & ~(MemoryEffects.Read | MemoryEffects.Write |
                MemoryEffects.Mapping | MemoryEffects.Observable)) != 0 ||
                (timing & ~(TimingEffects.Observe | TimingEffects.Advance |
                TimingEffects.Reschedule)) != 0)
                throw Errors.Create(ErrorCode.Service);
            Reads = reads;
            Writes = writes;
            Memory = memory;
            Timing = timing;
            MayExit = mayExit;
            ChangesFloatingEnvironment = changesFloatingEnvironment;
        }

        internal bool IsPure => !Reads.All && Reads.Fields.IsEmpty &&
            !Writes.All && Writes.Fields.IsEmpty && Memory == MemoryEffects.None &&
            Timing == TimingEffects.None && !MayExit && !ChangesFloatingEnvironment;
    }


    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeContext
    {
        internal nint State;
        internal nint Memory;
        internal nint Dispatch;
        internal nint Spills;
        internal nint ReturnAddress;
        internal nint DispatchAddress;
        internal nint ServiceOwner;
        internal nint FaultOwner;
        internal nuint SpillBytes;
        internal ulong Budget;
        internal ulong RunLimit;
        internal ulong Executed;
        internal ulong Committed;
        internal TranslationLocation Location;
        internal int PendingFlags;
        internal ExitReason Reason;
        internal uint ExitMap;
        internal uint HostMxcsr;
        internal uint GuestMxcsr;
        internal ulong HostFpcr;
        internal ulong HostFpsr;
        internal ulong GuestFpcr;
        internal ulong GuestFpsr;
    }

    internal static class LocationOffsets
    {
        internal static readonly int Pc = Offset(nameof(TranslationLocation.Pc));
        internal static readonly int Mode = Offset(nameof(TranslationLocation.Mode));
        internal static readonly int Variant = Offset(nameof(TranslationLocation.Variant));
        internal static readonly int MemoryView = Offset(nameof(TranslationLocation.MemoryView));
        internal static readonly int Continuation = Offset(nameof(TranslationLocation.Continuation));
        private static int Offset(string field)
            => checked((int)Marshal.OffsetOf<TranslationLocation>(field));
    }

    internal static class ContextOffsets
    {
        internal static readonly int State = Offset(nameof(NativeContext.State));
        internal static readonly int Memory = Offset(nameof(NativeContext.Memory));
        internal static readonly int Dispatch = Offset(nameof(NativeContext.Dispatch));
        internal static readonly int Spills = Offset(nameof(NativeContext.Spills));
        internal static readonly int ReturnAddress = Offset(nameof(NativeContext.ReturnAddress));
        internal static readonly int DispatchAddress = Offset(nameof(NativeContext.DispatchAddress));
        internal static readonly int Budget = Offset(nameof(NativeContext.Budget));
        internal static readonly int Executed = Offset(nameof(NativeContext.Executed));
        internal static readonly int Location = Offset(nameof(NativeContext.Location));
        internal static readonly int Pending = Offset(nameof(NativeContext.PendingFlags));
        internal static readonly int Reason = Offset(nameof(NativeContext.Reason));
        internal static readonly int ExitMap = Offset(nameof(NativeContext.ExitMap));
        internal static readonly int HostMxcsr = Offset(nameof(NativeContext.HostMxcsr));
        internal static readonly int GuestMxcsr = Offset(nameof(NativeContext.GuestMxcsr));
        internal static readonly int HostFpcr = Offset(nameof(NativeContext.HostFpcr));
        internal static readonly int HostFpsr = Offset(nameof(NativeContext.HostFpsr));
        internal static readonly int GuestFpcr = Offset(nameof(NativeContext.GuestFpcr));
        internal static readonly int GuestFpsr = Offset(nameof(NativeContext.GuestFpsr));

        private static int Offset(string name)
            => checked((int)Marshal.OffsetOf<NativeContext>(name));
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Memory.Contracts.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct MemorySpaceSpec(ulong Id, int AddressBits, int PageShift)
    {
        internal int PageBytes => 1 << PageShift;
        internal ulong PageMask => (ulong)PageBytes - 1;
        internal void Validate()
        {
            new DispatchGeometry(AddressBits, PageShift).Validate();
            if (PageShift < 0 || PageShift > Limits.MaximumGuestPageShift)
                throw Errors.Create(ErrorCode.Layout);
        }
    }


    internal interface ICodeInvalidationTarget
    {
        void Invalidate(ulong space, ulong address, ulong bytes);
    }

    internal sealed class GuestMemoryLayout
    {
        private readonly MemorySpaceSpec[] _spaces;
        private readonly Dictionary<ulong, int> _indices;
        internal int Count => _spaces.Length;
        internal GuestMemoryLayout(ReadOnlySpan<MemorySpaceSpec> spaces)
        {
            if (spaces.IsEmpty) throw Errors.Create(ErrorCode.Layout);
            _spaces = spaces.ToArray();
            _indices = new Dictionary<ulong, int>(_spaces.Length);
            for (int i = 0; i < _spaces.Length; i++)
            {
                _spaces[i].Validate();
                if (!_indices.TryAdd(_spaces[i].Id, i)) throw Errors.Create(ErrorCode.Layout);
            }
        }
        internal int SpaceIndex(ulong id)
            => _indices.TryGetValue(id, out int index) ? index : throw Errors.Create(ErrorCode.Layout);
        internal bool TrySpaceIndex(ulong id, out int index) => _indices.TryGetValue(id, out index);
        internal MemorySpaceSpec Space(int index)
            => (uint)index < (uint)_spaces.Length ? _spaces[index] : throw Errors.Create(ErrorCode.Layout);
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Execution.Contracts.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static INativeBackend CreateBackend()
    {
        HostTarget target = HostTarget.Current;
        return target.Architecture switch
        {
            HostArchitecture.X86 => new X86Backend(target),
            HostArchitecture.X64 => new X64Backend(target),
            HostArchitecture.Arm64 => new Arm64Backend(target),
            _ => throw Errors.Create(ErrorCode.Target)
        };
    }

    internal interface IRegionFrontend
    {
        TranslationIdentity Identity { get; }
        int StateBytes { get; }
        IrRegion Translate(TranslationLocation location, GuestMemory memory);
        bool IsCurrent(CodeDependency dependency);
    }

    internal interface INativeBackend
    {
        HostTarget Target { get; }
        NativeImage CreateEntry(HostLayout layout);
        NativeImage CreateMissing(HostLayout layout, NativeImage entry);
        CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services,
            DispatchGeometry dispatch, NativeImage entry);
        PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services);
    }

    internal readonly record struct FloatingEnvironment(uint Mxcsr, ulong Fpcr, ulong Fpsr)
    {
        internal static FloatingEnvironment Default
            => new(FloatingEncoding.MxcsrDefault, 0, 0);

        internal void Validate(HostTarget target)
        {
            if (target.Architecture == HostArchitecture.Arm64)
            {
                if ((Fpcr & ~FloatingEncoding.FpcrBaselineMask) != 0 ||
                    (Fpsr & ~FloatingEncoding.FpsrBaselineMask) != 0)
                    throw Errors.Create(ErrorCode.State);
            }
            else if ((Mxcsr & ~FloatingEncoding.MxcsrBaselineMask) != 0 ||
                (Mxcsr & FloatingEncoding.MxcsrExceptionMasks) != FloatingEncoding.MxcsrExceptionMasks)
                throw Errors.Create(ErrorCode.State);
        }
    }

    internal readonly record struct NativeExecutionResult(
        TranslationLocation Location, ExitReason Reason,
        ulong Executed, ulong Committed, ulong Remaining,
        uint ExitMap, Pending Pending, FloatingEnvironment Floating)
    {
        internal ulong Uncommitted => checked(Executed - Committed);
    }
}
```

L’interface du frontend est appelée pour compiler un bloc absent et vérifier ses sources lors de son installation. Elle n’intervient pas entre les instructions natives. Les effets flottants invités qui exigent des exceptions sont produits explicitement par la traduction ; les traps matériels hôtes restent masqués. Les valeurs de contrôle ne sont jamais chargées depuis un contexte initialisé à zéro sans validation.

### `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Dynarec.Abi.cs`

```csharp
using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct HostTarget(HostArchitecture Architecture, HostSystem System)
    {
        internal static HostTarget Current
        {
            get
            {
                HostSystem system = OperatingSystem.IsWindows() ? HostSystem.Windows
                    : OperatingSystem.IsLinux() ? HostSystem.Linux
                    : OperatingSystem.IsMacOS() ? HostSystem.MacOS
                    : throw Errors.Create(ErrorCode.Target);
                HostArchitecture architecture = RuntimeInformation.ProcessArchitecture switch
                {
                    System.Runtime.InteropServices.Architecture.X86 => HostArchitecture.X86,
                    System.Runtime.InteropServices.Architecture.X64 => HostArchitecture.X64,
                    System.Runtime.InteropServices.Architecture.Arm64 => HostArchitecture.Arm64,
                    _ => throw Errors.Create(ErrorCode.Target)
                };
                if (architecture == HostArchitecture.X86 && system == HostSystem.MacOS)
                    throw Errors.Create(ErrorCode.Target);
                return new(architecture, system);
            }
        }
    }

    internal readonly record struct ArgumentLocation(
        int Register, bool Vector, int StackOffset, int Bytes);

    internal sealed class HostAbi
    {
        private readonly int[] _integerArguments;
        private readonly int[] _vectorArguments;
        private readonly int[] _savedGeneral;
        private readonly int[] _savedVectors;
        internal HostTarget Target { get; }
        internal int PointerBytes { get; }
        internal int StackAlignment { get; }
        internal int ReturnAddressBytes { get; }
        internal int ShadowBytes { get; }
        internal int PreservedVectorBytes { get; }
        internal ReadOnlySpan<int> SavedGeneral => _savedGeneral;
        internal ReadOnlySpan<int> SavedVectors => _savedVectors;
        internal ulong GeneralSaveMask { get; }
        internal ulong VectorSaveMask { get; }

        internal HostAbi(HostTarget target)
        {
            if (!Enum.IsDefined(target.Architecture) || !Enum.IsDefined(target.System))
                throw Errors.Create(ErrorCode.Target);
            Target = target;
            StackAlignment = Limits.StackAlignment;
            switch (target.Architecture)
            {
                case HostArchitecture.X86:
                    if (target.System == HostSystem.MacOS)
                        throw Errors.Create(ErrorCode.Target);
                    PointerBytes = Limits.Pointer32;
                    ReturnAddressBytes = Limits.Pointer32;
                    ShadowBytes = 0;
                    _integerArguments = [];
                    _vectorArguments = [];
                    _savedGeneral = AbiRegisters.X86Saved.ToArray();
                    _savedVectors = [];
                    PreservedVectorBytes = 0;
                    break;
                case HostArchitecture.X64:
                    PointerBytes = Limits.Pointer64;
                    ReturnAddressBytes = Limits.Pointer64;
                    bool windows = target.System == HostSystem.Windows;
                    ShadowBytes = windows ? Limits.WindowsX64ShadowBytes : 0;
                    _integerArguments = (windows ? AbiRegisters.WindowsX64Arguments : AbiRegisters.SysVX64Arguments).ToArray();
                    _vectorArguments = (windows ? AbiRegisters.FirstFour : AbiRegisters.FirstEight).ToArray();
                    _savedGeneral = (windows ? AbiRegisters.WindowsX64Saved : AbiRegisters.SysVX64Saved).ToArray();
                    _savedVectors = windows ? AbiRegisters.WindowsX64Vectors.ToArray() : [];
                    PreservedVectorBytes = windows ? Limits.X64PreservedVectorBytes : 0;
                    break;
                case HostArchitecture.Arm64:
                    PointerBytes = 8;
                    ReturnAddressBytes = 0;
                    ShadowBytes = 0;
                    _integerArguments = AbiRegisters.FirstEight.ToArray();
                    _vectorArguments = AbiRegisters.FirstEight.ToArray();
                    _savedGeneral = AbiRegisters.Arm64Saved.ToArray();
                    _savedVectors = AbiRegisters.Arm64SavedVectors.ToArray();
                    PreservedVectorBytes = Limits.Arm64PreservedVectorBytes;
                    break;
                default:
                    throw Errors.Create(ErrorCode.Target);
            }
            GeneralSaveMask = Mask(_savedGeneral);
            VectorSaveMask = Mask(_savedVectors);
        }

        internal ArgumentLocation[] Layout(ReadOnlySpan<DataType> arguments)
        {
            var locations = new ArgumentLocation[arguments.Length];
            int integer = 0, vector = 0, stack = ShadowBytes;
            bool windowsX64 = Target.Architecture == HostArchitecture.X64 &&
                Target.System == HostSystem.Windows;
            bool darwinArm64 = Target.Architecture == HostArchitecture.Arm64 &&
                Target.System == HostSystem.MacOS;
            for (int i = 0; i < arguments.Length; i++)
            {
                DataType type = arguments[i];
                if (type == DataType.V128)
                    throw Errors.Create(ErrorCode.Service);
                int bytes = Bytes(type);
                bool floating = type is DataType.F32 or DataType.F64;
                int register = -1;
                if (windowsX64)
                {
                    if (i < _integerArguments.Length)
                        register = floating ? _vectorArguments[i] : _integerArguments[i];
                }
                else if (Target.Architecture != HostArchitecture.X86)
                {
                    if (floating && vector < _vectorArguments.Length)
                        register = _vectorArguments[vector++];
                    else if (!floating && integer < _integerArguments.Length)
                        register = _integerArguments[integer++];
                }
                if (register >= 0)
                {
                    locations[i] = new(register, floating, -1, bytes);
                    continue;
                }
                int alignment = darwinArm64 ? bytes : PointerBytes;
                int occupied = darwinArm64 ? bytes : Align(bytes, PointerBytes);
                stack = Align(stack, alignment);
                locations[i] = new(-1, false, checked(ReturnAddressBytes + stack), bytes);
                stack = checked(stack + occupied);
            }
            return locations;
        }

        internal int CallFrameBytes(int payloadBytes, int alreadyPushed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(payloadBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(alreadyPushed);
            int payload = Math.Max(payloadBytes, ShadowBytes);
            int padding = (int)((-(long)ReturnAddressBytes - alreadyPushed - payload)
                & (StackAlignment - 1));
            return checked(payload + padding);
        }

        internal static int Align(int value, int alignment)
        {
            if (value < 0 || alignment <= 0 || (alignment & (alignment - 1)) != 0)
                throw Errors.Create(ErrorCode.Layout);
            return checked(value + alignment - 1) & -alignment;
        }

        private static ulong Mask(ReadOnlySpan<int> registers)
        {
            ulong mask = 0;
            foreach (int register in registers) mask |= 1UL << register;
            return mask;
        }
    }

    internal readonly record struct HostLayoutKey(HostTarget Target,
        bool GuestFloatingEnvironment, bool UsesVectorRegisters, int OutgoingBytes);

    internal sealed class HostLayout
    {
        internal HostTarget Target { get; }
        internal HostLayoutKey Key => new(Target, GuestFloatingEnvironment, UsesVectorRegisters, OutgoingBytes);
        internal HostAbi Abi { get; }
        internal int Context { get; }
        internal int Spills { get; }
        internal int State { get; }
        internal int Budget { get; }
        internal int Executed { get; }
        internal int Memory { get; }
        internal ulong ReservedGeneral { get; }
        internal ulong ReservedVector => Limits.VectorScratchMask;
        internal int OutgoingBytes { get; }
        internal bool GuestFloatingEnvironment { get; }
        internal bool UsesVectorRegisters { get; }

        internal HostLayout(HostTarget target, bool guestFloatingEnvironment,
            bool usesVectorRegisters, int outgoingBytes = 0)
        {
            Target = target;
            Abi = new HostAbi(target);
            if (outgoingBytes < 0) throw Errors.Create(ErrorCode.Layout);
            OutgoingBytes = HostAbi.Align(Math.Max(Abi.ShadowBytes, outgoingBytes), Limits.StackAlignment);
            GuestFloatingEnvironment = guestFloatingEnvironment;
            UsesVectorRegisters = usesVectorRegisters;
            (Context, Spills, State, Budget, Executed, Memory) = target.Architecture switch
            {
                HostArchitecture.X86 => (Limits.X86Context, Limits.X86Spills, Limits.X86State, Limits.X86Budget, Limits.NoIndex, Limits.NoIndex),
                HostArchitecture.X64 => (Limits.X64Context, Limits.X64Spills, Limits.X64State, Limits.X64Budget, Limits.X64Executed, Limits.X64Memory),
                HostArchitecture.Arm64 => (Limits.Arm64Context, Limits.Arm64Spills, Limits.Arm64State, Limits.Arm64Budget, Limits.Arm64Executed, Limits.Arm64Memory),
                _ => throw Errors.Create(ErrorCode.Target)
            };
            ulong reserved = target.Architecture == HostArchitecture.Arm64
                ? (1UL << Limits.Arm64PlatformRegister) | (1UL << Limits.Arm64FrameRegister) | (1UL << Limits.Arm64LinkRegister) | (1UL << Limits.Arm64StackRegister)
                : (1UL << Limits.X86StackRegister) |
                    (target.Architecture == HostArchitecture.X86 ? 1UL << Limits.X86FrameRegister : 0);
            reserved |= target.Architecture == HostArchitecture.Arm64
                ? (1UL << ArmEncoding.Scratch) | (1UL << ArmEncoding.SecondScratch) | (1UL << ArmEncoding.ThirdScratch)
                : (1UL << IntelRegisters.Accumulator) | (1UL << IntelRegisters.Count);
            ulong selected = 0;
            foreach (int register in new[] { Context, Spills, State, Budget, Executed, Memory })
            {
                if (register < 0) continue;
                ulong bit = 1UL << register;
                if ((selected & bit) != 0 || (Abi.GeneralSaveMask & bit) == 0)
                    throw Errors.Create(ErrorCode.Layout);
                selected |= bit;
            }
            ReservedGeneral = reserved | selected;
        }
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Memory.cs`

Les deux vues RW/RX reprennent les appels système déjà utilisés par les mappings
RML. Le pont macOS conservé assure la copie protégée et la synchronisation du
cache d’instructions. Une instance représente une arène, partagée par plusieurs
blocs ; le pont macOS impose une seule arène vivante dans le processus.

```csharp
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class ExecutableMemory : SafeHandle
    {
        private readonly HostSystem _system;
        private nint _mapping;
        private nint _writable;
        private nint _executable;
        private nint _region;
        internal int Length { get; }
        public override bool IsInvalid => handle == 0;
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return _executable;
            }
        }

        private ExecutableMemory(HostSystem system, int length) : base(0, true)
        {
            _system = system;
            Length = length;
            // An ownership token also covers partially initialized mappings.
            SetHandle(1);
        }

        internal static ExecutableMemory Create(int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            HostTarget target = HostTarget.Current;
            var memory = new ExecutableMemory(target.System, length);
            try
            {
                memory.Initialize();
                if (memory._executable == 0 || memory._writable == 0)
                    throw Errors.Create(ErrorCode.Code);
                return memory;
            }
            catch
            {
                memory.Dispose();
                throw;
            }
        }

        private void Initialize()
        {
            if (_system == HostSystem.Windows)
            {
                _mapping = CreateFileMappingW(PlatformConstants.AnonymousFile, 0,
                    PlatformConstants.WindowsMaximumProtection, 0, (uint)Length, 0);
                if (_mapping == 0) SystemError();
                _writable = MapViewOfFile(_mapping,
                    PlatformConstants.WindowsReadWriteView, 0, 0, (nuint)Length);
                if (_writable == 0) SystemError();
                _executable = MapViewOfFile(_mapping,
                    PlatformConstants.WindowsReadExecuteView, 0, 0, (nuint)Length);
                if (_executable == 0) SystemError();
                return;
            }
            if (_system == HostSystem.MacOS)
            {
                _region = CreateRegion(Length, out _executable, out int error);
                if (_region == 0) throw Errors.Wrap(new Win32Exception(error));
                _writable = _executable;
                return;
            }

            int descriptor = MemfdCreate(PlatformConstants.RegionName,
                PlatformConstants.LinuxCloseOnExec);
            if (descriptor < 0) SystemError();
            try
            {
                if (Truncate(descriptor, Length) != 0) SystemError();
                nint writable = Map(0, (nuint)Length, PlatformConstants.UnixReadWrite,
                    PlatformConstants.UnixShared, descriptor, 0);
                if (writable == PlatformConstants.InvalidMapping) SystemError();
                _writable = writable;
                nint executable = Map(0, (nuint)Length, PlatformConstants.UnixReadExecute,
                    PlatformConstants.UnixShared, descriptor, 0);
                if (executable == PlatformConstants.InvalidMapping) SystemError();
                _executable = executable;
            }
            finally { Close(descriptor); }
        }

        // The arena owner only writes unpublished ranges, never live blocks.
        internal void Write(int offset, ReadOnlySpan<byte> code)
        {
            if (offset < 0 || offset > Length || code.Length > Length - offset)
                throw Errors.Create(ErrorCode.Capacity);
            bool borrowed = false;
            try
            {
                DangerousAddRef(ref borrowed);
                if (code.IsEmpty) return;
                if (_system == HostSystem.MacOS)
                {
                    fixed (byte* source = code)
                    {
                        int error = WriteRegion(_region, offset, source, code.Length);
                        if (error != 0) throw Errors.Wrap(new Win32Exception(error));
                    }
                }
                else
                {
                    code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));
                    if (_system == HostSystem.Windows)
                    {
                        if (!FlushInstructionCache(GetCurrentProcess(),
                            _executable + offset, (nuint)code.Length)) SystemError();
                    }
                    else if (RuntimeInformation.ProcessArchitecture ==
                        System.Runtime.InteropServices.Architecture.Arm64)
                    {
                        ClearCache(_writable + offset, _writable + offset + code.Length);
                        ClearCache(_executable + offset, _executable + offset + code.Length);
                    }
                }
                Thread.MemoryBarrier();
            }
            finally { if (borrowed) DangerousRelease(); }
        }

        protected override bool ReleaseHandle()
        {
            bool success = true;
            if (_system == HostSystem.MacOS)
            {
                if (_region != 0)
                {
                    success = DestroyRegion(_region) == 0;
                    if (success) _region = 0;
                }
                return success;
            }
            if (_system == HostSystem.Windows)
            {
                if (_executable != 0)
                {
                    if (UnmapViewOfFile(_executable)) _executable = 0;
                    else success = false;
                }
                if (_writable != 0)
                {
                    if (UnmapViewOfFile(_writable)) _writable = 0;
                    else success = false;
                }
                if (_mapping != 0)
                {
                    if (CloseHandle(_mapping)) _mapping = 0;
                    else success = false;
                }
                return success;
            }
            if (_executable != 0)
            {
                if (Unmap(_executable, (nuint)Length) == 0) _executable = 0;
                else success = false;
            }
            if (_writable != 0)
            {
                if (Unmap(_writable, (nuint)Length) == 0) _writable = 0;
                else success = false;
            }
            return success;
        }

        private static void SystemError()
            => throw Errors.Wrap(new Win32Exception(Marshal.GetLastPInvokeError()));

        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint CreateFileMappingW(nint file, nint attributes,
            uint protection, uint high, uint low, nint name);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint MapViewOfFile(nint mapping, uint access,
            uint high, uint low, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint address);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(nint process, nint address, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary)]
        private static extern nint GetCurrentProcess();
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.MemfdCreate,
            SetLastError = true)]
        private static extern int MemfdCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Truncate,
            SetLastError = true)]
        private static extern int Truncate(int descriptor, long bytes);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Map,
            SetLastError = true)]
        private static extern nint Map(nint address, nuint bytes, int protection,
            int flags, int descriptor, nint offset);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Unmap,
            SetLastError = true)]
        private static extern int Unmap(nint address, nuint bytes);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Close)]
        private static extern int Close(int descriptor);
        [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.ClearCache)]
        private static extern void ClearCache(nint begin, nint end);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.CreateRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern nint CreateRegion(int bytes, out nint executable, out int error);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.WriteRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int WriteRegion(nint region, int offset, byte* source, int bytes);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.DestroyRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int DestroyRegion(nint region);
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Dynarec.Unwind.cs`

L’encodage Windows x64 suit les trois pseudo-opérations traitées dans Ryubing,
`ARMeilleure/Translation/Cache/JitUnwindWindows.cs`, `FunctionTableHandler()` et
`PackUnwindOp()`, notamment les variantes longues des allocations et sauvegardes
XMM. La publication utilise ici une table fixe par image plutôt que son callback
de recherche de fonctions.

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static class WindowsUnwind
    {
        internal static byte[] EncodeX64(NativeImage image)
        {
            if (image.Layout.Target.Architecture != HostArchitecture.X64 ||
                image.PrologueBytes < 0 || image.PrologueBytes > byte.MaxValue)
                throw Errors.Create(ErrorCode.Unwind);
            var slots = new List<ushort>();
            int allocationBytes = 0, pushedBytes = 0;
            foreach (FrameAction action in image.Frame)
            {
                if (action.Kind == FrameActionKind.Allocate) allocationBytes = checked(allocationBytes + action.Bytes);
                if (action.Kind == FrameActionKind.PushGeneral) pushedBytes = checked(pushedBytes + action.Bytes);
            }
            if (checked(allocationBytes + pushedBytes) != image.StackBytes)
                throw Errors.Create(ErrorCode.Unwind);
            for (int i = image.Frame.Length - 1; i >= 0; i--)
            {
                FrameAction action = image.Frame[i];
                if ((uint)action.CodeOffset > (uint)image.PrologueBytes)
                    throw Errors.Create(ErrorCode.Unwind);
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        if (action.Bytes != UnwindEncoding.GeneralScale) throw Errors.Create(ErrorCode.Unwind);
                        slots.Add(Pack(action.CodeOffset, UnwindEncoding.PushNonvolatile, action.Register));
                        break;
                    case FrameActionKind.Allocate:
                        int bytes = action.Bytes;
                        if (bytes <= 0 || bytes % UnwindEncoding.GeneralScale != 0)
                            throw Errors.Create(ErrorCode.Unwind);
                        if (bytes <= UnwindEncoding.SmallAllocationMaximum)
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateSmall,
                                bytes / UnwindEncoding.GeneralScale - 1));
                        else if (bytes / UnwindEncoding.GeneralScale <= ushort.MaxValue)
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateLarge, 0));
                            slots.Add((ushort)(bytes / UnwindEncoding.GeneralScale));
                        }
                        else
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateLarge, 1));
                            Dword(slots, checked((uint)bytes));
                        }
                        break;
                    case FrameActionKind.SaveVector:
                        int offset = action.StackOffset;
                        if (action.Bytes != UnwindEncoding.VectorScale || offset < 0 ||
                            offset % UnwindEncoding.VectorScale != 0 ||
                            offset > allocationBytes - UnwindEncoding.VectorScale)
                            throw Errors.Create(ErrorCode.Unwind);
                        if (offset / UnwindEncoding.VectorScale <= ushort.MaxValue)
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.SaveVector128, action.Register));
                            slots.Add((ushort)(offset / UnwindEncoding.VectorScale));
                        }
                        else
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.SaveVector128Far, action.Register));
                            Dword(slots, checked((uint)offset));
                        }
                        break;
                    default: throw Errors.Create(ErrorCode.Unwind);
                }
            }
            if (slots.Count > byte.MaxValue) throw Errors.Create(ErrorCode.Unwind);
            var buffer = new CodeBuffer();
            buffer.Byte(UnwindEncoding.WindowsVersion);
            buffer.Byte((byte)image.PrologueBytes);
            buffer.Byte((byte)slots.Count);
            buffer.Byte(0);
            foreach (ushort slot in slots) buffer.UInt16(slot);
            buffer.Align(UnwindEncoding.RecordAlignment);
            return buffer.Finish();
        }

        private static ushort Pack(int offset, int operation, int information)
        {
            if ((uint)offset > byte.MaxValue || (uint)information >= UnwindEncoding.RegisterCount)
                throw Errors.Create(ErrorCode.Unwind);
            return (ushort)(offset | (operation << UnwindEncoding.OperationShift) |
                (information << UnwindEncoding.InformationShift));
        }
        private static void Dword(List<ushort> slots, uint value)
        {
            slots.Add(unchecked((ushort)value));
            slots.Add((ushort)(value >> (sizeof(ushort) * Limits.ByteBits)));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RuntimeFunction
        {
            internal uint Begin;
            internal uint End;
            internal uint Unwind;
        }

        internal sealed class Registration : IDisposable
        {
            private RuntimeFunction* _table;
            private bool _registered;
            private Registration() { }

            internal static Registration RegisterX64(nint code, int codeBytes, int unwindOffset)
            {
                if (!OperatingSystem.IsWindows() || HostTarget.Current.Architecture != HostArchitecture.X64 ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0)
                    throw Errors.Create(ErrorCode.Unwind);
                var registration = new Registration();
                try
                {
                    registration._table = (RuntimeFunction*)NativeMemory.AllocZeroed((nuint)sizeof(RuntimeFunction));
                    if (registration._table == null) throw new OutOfMemoryException();
                    *registration._table = new() { Begin = 0, End = (uint)codeBytes, Unwind = (uint)unwindOffset };
                    if (!RtlAddFunctionTable((nint)registration._table, UnwindEncoding.SingleFunction,
                        unchecked((ulong)(nuint)code))) throw Errors.Create(ErrorCode.Unwind);
                    registration._registered = true;
                    return registration;
                }
                catch
                {
                    registration.Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                if (_table == null) return;
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable((nint)_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free(_table);
                _table = null;
            }
        }

        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlDeleteFunctionTable(nint table);
    }
    internal readonly record struct DwarfData(byte[] Bytes, int FdeOffset);

    internal static class DwarfUnwind
    {
        internal static DwarfData Encode(NativeImage image, nuint address)
        {
            if (address == 0 || image.Bytes <= 0) throw Errors.Create(ErrorCode.Unwind);
            HostArchitecture architecture = image.Layout.Target.Architecture;
            int word = architecture == HostArchitecture.X86 ? sizeof(uint) : sizeof(ulong);
            int stack = architecture == HostArchitecture.Arm64 ? Limits.Arm64StackRegister : Limits.X86StackRegister;
            int returnBytes = architecture == HostArchitecture.Arm64 ? 0 : word;
            int returnRegister = architecture switch
            {
                HostArchitecture.X86 => UnwindEncoding.X86Return,
                HostArchitecture.X64 => UnwindEncoding.X64Return,
                HostArchitecture.Arm64 => Limits.Arm64LinkRegister,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
            var buffer = new CodeBuffer();
            buffer.UInt32(0); buffer.UInt32(0);
            buffer.Byte(UnwindEncoding.CieVersion);
            foreach (byte value in UnwindEncoding.CieAugmentation) buffer.Byte(value);
            Uleb(buffer, 1);
            Sleb(buffer, -word);
            buffer.Byte((byte)returnRegister);
            Uleb(buffer, 1);
            buffer.Byte(UnwindEncoding.AbsolutePointer);
            Cfa(stack, returnBytes);
            var saved = new HashSet<int>();
            foreach (FrameAction action in image.Frame)
            {
                if (action.Kind is FrameActionKind.PushGeneral or FrameActionKind.PushPairGeneral)
                    Initial(action.Register, false);
                if (action.Kind == FrameActionKind.PushPairGeneral) Initial(action.OtherRegister, false);
                if (action.Kind is FrameActionKind.SaveVector or FrameActionKind.SaveVectorPair)
                    Initial(action.Register, true);
                if (action.Kind == FrameActionKind.SaveVectorPair) Initial(action.OtherRegister, true);
            }
            if (returnBytes != 0) SaveDwarf(returnRegister, returnBytes);
            else if (saved.Add(returnRegister))
            {
                buffer.Byte(UnwindEncoding.SameValue); Uleb(buffer, (ulong)returnRegister);
            }
            buffer.Align(word);
            buffer.PatchUInt32(0, checked((uint)(buffer.Position - sizeof(uint))));
            int fde = buffer.Position;
            buffer.UInt32(0);
            buffer.UInt32(checked((uint)(fde + sizeof(uint))));
            Pointer(address);
            Pointer(checked((nuint)image.Bytes));
            Uleb(buffer, 0);
            int previous = 0;
            int depth = returnBytes;
            int cfa = stack;
            foreach (FrameAction action in image.Frame) Apply(action);
            foreach (FrameAction action in image.Epilogue) Apply(action);
            buffer.Align(word);
            buffer.PatchUInt32(fde, checked((uint)(buffer.Position - fde - sizeof(uint))));
            buffer.UInt32(0);
            return new(buffer.Finish(), fde);

            void Initial(int register, bool vector)
            {
                int number = Register(architecture, register, vector);
                if (!saved.Add(number)) return;
                buffer.Byte(UnwindEncoding.SameValue); Uleb(buffer, (ulong)number);
            }
            void Pointer(nuint value)
            {
                if (word == sizeof(ulong)) buffer.UInt64((ulong)value);
                else buffer.UInt32(checked((uint)value));
            }
            void Cfa(int register, int offset)
            {
                if (offset < 0) throw Errors.Create(ErrorCode.Unwind);
                buffer.Byte(UnwindEncoding.DefineCfa);
                Uleb(buffer, (ulong)Register(architecture, register, false));
                Uleb(buffer, (ulong)offset);
            }
            void SaveDwarf(int register, int offset)
            {
                if (offset < 0 || offset % word != 0) throw Errors.Create(ErrorCode.Unwind);
                buffer.Byte(UnwindEncoding.SavedRegister);
                Uleb(buffer, (ulong)register);
                Uleb(buffer, (ulong)(offset / word));
            }
            void Save(int register, bool vector, int offset)
                => SaveDwarf(Register(architecture, register, vector), offset);
            void Restore(int register, bool vector)
            {
                buffer.Byte(UnwindEncoding.RestoreRegister);
                Uleb(buffer, (ulong)Register(architecture, register, vector));
            }
            void Apply(FrameAction action)
            {
                if (action.CodeOffset < previous || action.CodeOffset >= image.Bytes)
                    throw Errors.Create(ErrorCode.Unwind);
                Advance(buffer, action.CodeOffset - previous);
                previous = action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        Save(action.Register, false, depth);
                        break;
                    case FrameActionKind.PushPairGeneral:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        Save(action.Register, false, depth);
                        Save(action.OtherRegister, false, checked(depth - word));
                        break;
                    case FrameActionKind.Allocate:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.SetFrame:
                        cfa = action.Register;
                        Cfa(cfa, depth);
                        break;
                    case FrameActionKind.SaveVector:
                        Save(action.Register, true, checked(depth - action.StackOffset));
                        break;
                    case FrameActionKind.SaveVectorPair:
                        Save(action.Register, true, checked(depth - action.StackOffset));
                        Save(action.OtherRegister, true, checked(depth - action.StackOffset - word));
                        break;
                    case FrameActionKind.RestoreGeneral: Restore(action.Register, false); break;
                    case FrameActionKind.RestoreVector: Restore(action.Register, true); break;
                    case FrameActionKind.RestoreVectorPair:
                        Restore(action.Register, true); Restore(action.OtherRegister, true);
                        break;
                    case FrameActionKind.Release:
                        depth = checked(depth - action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.SetStackFromFrame:
                        depth = action.StackOffset;
                        cfa = stack;
                        Cfa(stack, depth);
                        break;
                    case FrameActionKind.PopGeneral:
                        Restore(action.Register, false);
                        depth = checked(depth - action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.PopPairGeneral:
                        Restore(action.Register, false); Restore(action.OtherRegister, false);
                        depth = checked(depth - action.Bytes);
                        if (cfa == action.Register || cfa == action.OtherRegister) cfa = stack;
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    default: throw Errors.Create(ErrorCode.Unwind);
                }
            }
        }

        private static int Register(HostArchitecture architecture, int register, bool vector)
        {
            if (register < 0) throw Errors.Create(ErrorCode.Unwind);
            if (vector) return architecture switch
            {
                HostArchitecture.X86 when register < IntelEncoding.RegisterLimit32 => UnwindEncoding.X86VectorBase + register,
                HostArchitecture.X64 when register < IntelEncoding.RegisterLimit64 => UnwindEncoding.X64VectorBase + register,
                HostArchitecture.Arm64 when register <= ArmEncoding.RegisterMask => UnwindEncoding.ArmVectorBase + register,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
            return architecture switch
            {
                HostArchitecture.X86 when register < IntelEncoding.RegisterLimit32 => register,
                HostArchitecture.X64 when register < IntelEncoding.RegisterLimit64 => UnwindEncoding.X64DwarfRegisters[register],
                HostArchitecture.Arm64 when register <= ArmEncoding.RegisterMask => register,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
        }

        private static void Uleb(CodeBuffer buffer, ulong value)
        {
            do
            {
                byte part = (byte)(value & UnwindEncoding.LebMask);
                value >>= UnwindEncoding.LebShift;
                buffer.Byte(value == 0 ? part : (byte)(part | UnwindEncoding.LebContinuation));
            } while (value != 0);
        }
        private static void Sleb(CodeBuffer buffer, long value)
        {
            bool more;
            do
            {
                byte part = (byte)(value & UnwindEncoding.LebMask);
                value >>= UnwindEncoding.LebShift;
                more = !((value == 0 && (part & UnwindEncoding.LebSign) == 0) ||
                    (value == -1 && (part & UnwindEncoding.LebSign) != 0));
                buffer.Byte(more ? (byte)(part | UnwindEncoding.LebContinuation) : part);
            } while (more);
        }
        private static void Advance(CodeBuffer buffer, int bytes)
        {
            if (bytes == 0) return;
            if (bytes < UnwindEncoding.CompactAdvanceLimit) buffer.Byte((byte)(UnwindEncoding.AdvanceBase | bytes));
            else if (bytes <= byte.MaxValue) { buffer.Byte(UnwindEncoding.Advance1); buffer.Byte((byte)bytes); }
            else if (bytes <= ushort.MaxValue) { buffer.Byte(UnwindEncoding.Advance2); buffer.UInt16((ushort)bytes); }
            else { buffer.Byte(UnwindEncoding.Advance4); buffer.UInt32((uint)bytes); }
        }

        internal sealed class Registration : IDisposable
        {
            private readonly object _gate = new();
            private nint _storage;
            private nint _registered;
            private readonly bool _darwin;

            internal Registration(DwarfData data)
            {
                _darwin = OperatingSystem.IsMacOS();
                if (!_darwin && !OperatingSystem.IsLinux()) throw Errors.Create(ErrorCode.Target);
                if (data.Bytes.Length == 0 || (uint)data.FdeOffset >= (uint)data.Bytes.Length)
                    throw Errors.Create(ErrorCode.Unwind);
                nint storage = (nint)NativeMemory.Alloc((nuint)data.Bytes.Length);
                if (storage == 0) throw new OutOfMemoryException();
                bool adopted = false;
                try
                {
                    data.Bytes.AsSpan().CopyTo(new Span<byte>((void*)storage, data.Bytes.Length));
                    nint registered = _darwin ? storage + data.FdeOffset : storage;
                    if (_darwin) DarwinRegister(registered); else LinuxRegister(registered);
                    _storage = storage; _registered = registered;
                    adopted = true;
                }
                finally { if (!adopted) NativeMemory.Free((void*)storage); }
            }

            public void Dispose()
            {
                lock (_gate)
                {
                    if (_storage == 0) return;
                    if (_darwin) DarwinDeregister(_registered); else LinuxDeregister(_registered);
                    NativeMemory.Free((void*)_storage);
                    _storage = 0; _registered = 0;
                }
            }
            [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.RegisterFrame)]
            private static extern void LinuxRegister(nint address);
            [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.DeregisterFrame)]
            private static extern void LinuxDeregister(nint address);
            [DllImport(PlatformConstants.DarwinLibrary, EntryPoint = PlatformConstants.RegisterFrame)]
            private static extern void DarwinRegister(nint address);
            [DllImport(PlatformConstants.DarwinLibrary, EntryPoint = PlatformConstants.DeregisterFrame)]
            private static extern void DarwinDeregister(nint address);
        }
    }

    internal static class WindowsArmUnwind
    {
        internal static byte[] Encode(NativeImage image)
        {
            if (image.Layout.Target.Architecture != HostArchitecture.Arm64 || image.Bytes <= 0 ||
                image.Bytes % ArmEncoding.InstructionBytes != 0 ||
                image.Bytes / ArmEncoding.InstructionBytes > ArmUnwindEncoding.MaximumFunctionWords)
                throw Errors.Create(ErrorCode.Unwind);
            var codes = new CodeBuffer();
            if (image.PrologueBytes == 0)
            {
                // No physical prolog in a linked region: describe its inherited frame.
                codes.Byte(ArmUnwindEncoding.EndChain);
                for (int i = image.Frame.Length - 1; i >= 0; i--) Action(codes, image.Frame[i]);
            }
            else
            {
                int next = image.PrologueBytes;
                for (int i = image.Frame.Length - 1; i >= 0; i--)
                {
                    FrameAction action = image.Frame[i];
                    if (action.CodeOffset <= 0 || action.CodeOffset > next ||
                        action.CodeOffset % ArmEncoding.InstructionBytes != 0) throw Errors.Create(ErrorCode.Unwind);
                    while (next > action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
                    Action(codes, action); next -= ArmEncoding.InstructionBytes;
                }
                while (next > 0) { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
            }
            codes.Byte(ArmUnwindEncoding.End);
            int epilogIndex = codes.Position;
            bool epilog = image.EpilogueOffset >= 0;
            if (epilog)
            {
                if (image.EpilogueOffset % ArmEncoding.InstructionBytes != 0 || image.EpilogueOffset >= image.Bytes ||
                    epilogIndex > ArmUnwindEncoding.MaximumEpilogIndex) throw Errors.Create(ErrorCode.Unwind);
                int next = image.EpilogueOffset + ArmEncoding.InstructionBytes;
                foreach (FrameAction action in image.Epilogue)
                {
                    if (action.CodeOffset < next || action.CodeOffset % ArmEncoding.InstructionBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    while (next < action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                    Action(codes, action); next += ArmEncoding.InstructionBytes;
                }
                // RET is the final instruction of the entry image.
                while (next < image.Bytes)
                { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                if (next != image.Bytes) throw Errors.Create(ErrorCode.Unwind);
                codes.Byte(ArmUnwindEncoding.End);
            }
            codes.Align(UnwindEncoding.RecordAlignment);
            byte[] operations = codes.Finish();
            int words = operations.Length / UnwindEncoding.RecordAlignment;
            if (words > ArmUnwindEncoding.MaximumExtendedCodeWords) throw Errors.Create(ErrorCode.Unwind);
            bool extended = words > ArmUnwindEncoding.MaximumInlineCodeWords;
            var data = new CodeBuffer();
            uint header = checked((uint)(image.Bytes / ArmEncoding.InstructionBytes));
            if (!extended)
                header |= ((epilog ? 1u : 0u) << ArmUnwindEncoding.EpilogCountShift) |
                    ((uint)words << ArmUnwindEncoding.CodeWordsShift);
            data.UInt32(header);
            if (extended)
                data.UInt32((epilog ? 1u : 0u) | ((uint)words << ArmUnwindEncoding.ExtendedCodeWordsShift));
            if (epilog)
                data.UInt32((uint)(image.EpilogueOffset / ArmEncoding.InstructionBytes) |
                    ((uint)epilogIndex << ArmUnwindEncoding.EpilogCountShift));
            foreach (byte value in operations) data.Byte(value);
            return data.Finish();
        }

        private static void Action(CodeBuffer data, FrameAction action)
        {
            switch (action.Kind)
            {
                case FrameActionKind.SetFrame:
                    if (action.Register != Limits.Arm64FrameRegister || action.StackOffset != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    data.Byte(ArmUnwindEncoding.SetFrame); return;
                case FrameActionKind.PushPairGeneral:
                case FrameActionKind.PopPairGeneral:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1)
                        throw Errors.Create(ErrorCode.Unwind);
                    if (action.Register == Limits.Arm64FrameRegister)
                        data.Byte((byte)(ArmUnwindEncoding.SaveFpLrPre |
                            (action.Bytes / sizeof(ulong) - 1)));
                    else
                    {
                        if (action.Register < ArmUnwindEncoding.FirstInteger || action.Register > ArmUnwindEncoding.LastIntegerPair)
                            throw Errors.Create(ErrorCode.Unwind);
                        int register = action.Register - ArmUnwindEncoding.FirstInteger;
                        data.Byte((byte)(ArmUnwindEncoding.SaveIntegerPairPre | (register >> ArmUnwindEncoding.RegisterHighShift)));
                        data.Byte((byte)(((register & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                            (action.Bytes / sizeof(ulong) - 1)));
                    }
                    return;
                case FrameActionKind.SaveVectorPair:
                case FrameActionKind.RestoreVectorPair:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1 ||
                        action.Register < ArmUnwindEncoding.FirstVector || action.Register > ArmUnwindEncoding.LastVectorPair ||
                        action.StackOffset < 0 || action.StackOffset % sizeof(ulong) != 0 ||
                        action.StackOffset / sizeof(ulong) > ArmUnwindEncoding.MaximumPairOffset)
                        throw Errors.Create(ErrorCode.Unwind);
                    int vector = action.Register - ArmUnwindEncoding.FirstVector;
                    data.Byte((byte)(ArmUnwindEncoding.SaveVectorPair | (vector >> ArmUnwindEncoding.RegisterHighShift)));
                    data.Byte((byte)(((vector & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                        (action.StackOffset / sizeof(ulong))));
                    return;
                case FrameActionKind.Allocate:
                case FrameActionKind.Release:
                    if (action.Bytes <= 0 || action.Bytes % ArmUnwindEncoding.UnitBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    int units = action.Bytes / ArmUnwindEncoding.UnitBytes;
                    if (units < ArmUnwindEncoding.SmallUnits) data.Byte((byte)units);
                    else if (units < ArmUnwindEncoding.MediumUnits)
                    {
                        data.Byte((byte)(ArmUnwindEncoding.AllocateMedium | (units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else if (units < ArmUnwindEncoding.LargeUnits)
                    {
                        data.Byte(ArmUnwindEncoding.AllocateLarge);
                        data.Byte((byte)(units >> ArmUnwindEncoding.HighWordShift));
                        data.Byte(unchecked((byte)(units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else throw Errors.Create(ErrorCode.Unwind);
                    return;
                default: throw Errors.Create(ErrorCode.Unwind);
            }
        }

        internal sealed class Registration : IDisposable
        {
            private nint _table;
            private bool _registered;
            internal Registration(nint code, int codeBytes, int unwindOffset)
            {
                if (HostTarget.Current != new HostTarget(HostArchitecture.Arm64, HostSystem.Windows) ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0) throw Errors.Create(ErrorCode.Unwind);
                try
                {
                    _table = (nint)NativeMemory.AllocZeroed(ArmUnwindEncoding.PdataBytes);
                    if (_table == 0) throw new OutOfMemoryException();
                    ((uint*)_table)[0] = 0; ((uint*)_table)[1] = (uint)unwindOffset;
                    if (!RtlAddFunctionTable(_table, UnwindEncoding.SingleFunction, unchecked((ulong)(nuint)code)))
                        throw Errors.Create(ErrorCode.Unwind);
                    _registered = true;
                }
                catch { Dispose(); throw; }
            }
            public void Dispose()
            {
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable(_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free((void*)_table); _table = 0;
            }
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlDeleteFunctionTable(nint table);
        }
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Runtime.cs`

```csharp
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class ExecutionStorage : SafeHandle
    {
        private const nuint Alignment = Limits.StorageAlignment;
        private readonly int _ownerThread;
        private nint _spills;
        private nuint _spillBytes;
        private FaultSink? _fault;
        private ulong _epoch;
        private bool _active;

        internal ExecutionStorage() : base(0, ownsHandle: true)
        {
            _ownerThread = Environment.CurrentManagedThreadId;
            nuint bytes = Align(checked((nuint)sizeof(NativeContext)));
            void* context = NativeMemory.AlignedAlloc(bytes, Alignment);
            if (context == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(context, bytes);
            SetHandle((nint)context);
            try
            {
                _fault = new FaultSink();
                ((NativeContext*)context)->FaultOwner = _fault.Address;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;

        internal bool IsExecuting
        {
            get { EnsureOwner(); return _active; }
        }

        internal void EnsureSpillCapacity(nuint spillBytes)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_active)
                throw Errors.Create(ErrorCode.Session);
            Grow(ref _spills, ref _spillBytes, spillBytes);
            NativeContext* context = (NativeContext*)handle;
            context->Spills = _spills;
            context->SpillBytes = _spillBytes;
        }

        internal Session Enter(nint state, nint memory, nint dispatch,
            nint serviceOwner, TranslationLocation location, ulong budget)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_active || state == 0 || dispatch == 0 || budget > long.MaxValue)
                throw Errors.Create(ErrorCode.Session);
            bool reference = false;
            try
            {
                DangerousAddRef(ref reference);
                ulong epoch = checked(_epoch + 1);
                Exception? previous = _fault?.Take();
                if (previous is not null) throw Errors.Wrap(previous);
                NativeContext* context = (NativeContext*)handle;
                context->State = state;
                context->Memory = memory;
                context->Dispatch = dispatch;
                context->ServiceOwner = serviceOwner;
                context->Location = location;
                context->Budget = budget;
                context->RunLimit = budget;
                context->Executed = 0;
                context->Committed = 0;
                context->Reason = ExitReason.None;
                context->ExitMap = 0;
                context->ReturnAddress = 0;
                context->DispatchAddress = 0;
                // PendingFlags is not cleared: another thread may have posted Stop.
                _epoch = epoch;
                _active = true;
                return new Session(this, context, epoch);
            }
            catch
            {
                if (reference) DangerousRelease();
                throw;
            }
        }

        internal void Signal(Pending pending)
        {
            if ((pending & ~(Pending.Stop | Pending.Interrupt | Pending.Invalidated | Pending.Deadline)) != 0)
                throw new ArgumentOutOfRangeException(nameof(pending));
            bool reference = false;
            try
            {
                DangerousAddRef(ref reference);
                NativeContext* context = (NativeContext*)DangerousGetHandle();
                Interlocked.Or(ref context->PendingFlags, (int)pending);
            }
            finally
            {
                if (reference) DangerousRelease();
            }
        }

        internal Pending TakePending()
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            NativeContext* context = (NativeContext*)handle;
            ref int pending = ref context->PendingFlags;
            return Volatile.Read(ref pending) == 0 ? Pending.None
                : (Pending)Interlocked.Exchange(ref pending, 0);
        }

        private void Leave(ulong epoch)
        {
            EnsureOwner();
            if (!_active || epoch != _epoch)
                return;
            _active = false;
            NativeContext* context = (NativeContext*)handle;
            context->State = 0;
            context->Memory = 0;
            context->Dispatch = 0;
            context->ServiceOwner = 0;
            DangerousRelease();
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw Errors.Create(ErrorCode.Session);
        }

        private static nuint Align(nuint bytes)
            => checked(bytes + Alignment - 1) & ~(Alignment - 1);

        private static void Grow(ref nint address, ref nuint capacity, nuint requested)
        {
            if (requested <= capacity)
                return;
            nuint bytes = Align(requested);
            void* replacement = NativeMemory.AlignedAlloc(bytes, Alignment);
            if (replacement == null)
                throw new OutOfMemoryException();
            // No session is active, so old temporary values are not live.
            nint old = address;
            address = (nint)replacement;
            capacity = bytes;
            NativeMemory.AlignedFree((void*)old);
        }

        internal Exception? TakeFault()
        {
            EnsureOwner();
            return _fault?.Take();
        }

        protected override bool ReleaseHandle()
        {
            bool success = true;
            try { _fault?.Dispose(); }
            catch { success = false; }
            finally
            {
                _fault = null;
                NativeMemory.AlignedFree((void*)_spills);
                NativeMemory.AlignedFree((void*)handle);
                _spills = 0;
                handle = 0;
            }
            return success;
        }

        internal ref struct Session
        {
            private ExecutionStorage? _owner;
            private readonly ulong _epoch;
            private readonly NativeContext* _pointer;

            internal Session(ExecutionStorage owner, NativeContext* pointer, ulong epoch)
            {
                _owner = owner;
                _pointer = pointer;
                _epoch = epoch;
            }

            internal NativeContext* Pointer
            {
                get
                {
                    ExecutionStorage owner = _owner ??
                        throw new ObjectDisposedException(nameof(Session));
                    if (!owner._active || owner._epoch != _epoch)
                        throw new ObjectDisposedException(nameof(Session));
                    return _pointer;
                }
            }

            public void Dispose()
            {
                ExecutionStorage? owner = _owner;
                _owner = null;
                owner?.Leave(_epoch);
            }
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Code.cs`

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

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Guest.Memory.cs`

```csharp
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMemorySpace
    {
        internal ulong Id;
        internal nint Root;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePage
    {
        internal nint Backing;
        internal PageAccess Permissions;
        internal ulong MappingVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeBacking
    {
        internal nint Host;
        internal int Length;
        internal BackingFlags Flags;
        internal ulong ContentVersion;
    }

    internal sealed class GuestMemory : IDisposable
    {
        private sealed class Backing : IDisposable
        {
            private readonly ReadOnlyMemory<byte> _memory;
            private MemoryHandle _pin;
            internal NativeBacking* Native;
            internal int References;
            internal Backing(ReadOnlyMemory<byte> memory, MemoryHandle pin, ulong version)
            {
                _memory = memory;
                Native = (NativeBacking*)NativeMemory.AllocZeroed((nuint)sizeof(NativeBacking));
                if (Native == null) throw new OutOfMemoryException();
                Native->Host = (nint)pin.Pointer;
                Native->Length = memory.Length;
                Native->ContentVersion = version;
                _pin = pin;
            }
            public void Dispose()
            {
                if (Native == null) return;
                NativeBacking* native = Native;
                Native = null;
                try { _pin.Dispose(); }
                finally
                {
                    NativeMemory.Free(native);
                    GC.KeepAlive(_memory);
                }
            }
        }

        private sealed class Page
        {
            internal readonly int Space;
            internal readonly ulong Address;
            internal readonly Backing Owner;
            internal NativePage* Native;
            internal Page(int space, ulong address, Backing owner, NativePage* native)
            {
                Space = space;
                Address = address;
                Owner = owner;
                Native = native;
            }
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemoryLayout _layout;
        internal GuestMemoryLayout Layout => _layout;
        private readonly NativeAddressTable?[] _tables;
        private readonly Dictionary<(int Space, ulong Address), Page> _pages = [];
        private readonly Dictionary<(nint Host, int Length), Backing> _backings = [];
        private readonly List<Page> _retired = [];
        private readonly List<WeakReference<ICodeInvalidationTarget>> _observers = [];
        private readonly List<WeakReference<ExecutionLease>> _executions = [];
        private int _activeExecutions;
        private NativeMemorySpace* _native;
        private NativePage* _missing;
        private ulong _version;
        private bool _disposed;
        internal nint Address { get { EnsureOwner(); return (nint)_native; } }
        internal ulong Generation => _version;

        internal GuestMemory(ExecutionStorage execution, ReadOnlySpan<MemorySpaceSpec> specs)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            _execution = execution;
            _ = _pages.Values; _ = _backings.Values;
            _layout = new GuestMemoryLayout(specs);
            _tables = new NativeAddressTable?[specs.Length];
            try
            {
                if (specs.IsEmpty) throw Errors.Create(ErrorCode.Layout);
                _native = (NativeMemorySpace*)NativeMemory.AllocZeroed(
                    checked((nuint)specs.Length * (nuint)sizeof(NativeMemorySpace)));
                _missing = (NativePage*)NativeMemory.AllocZeroed((nuint)sizeof(NativePage));
                if (_native == null || _missing == null) throw new OutOfMemoryException();
                for (int i = 0; i < specs.Length; i++)
                {
                    specs[i].Validate();
                    var table = new NativeAddressTable(execution,
                        new(specs[i].AddressBits, specs[i].PageShift), (nint)_missing);
                    _tables[i] = table;
                    _native[i] = new() { Id = specs[i].Id, Root = table.Address };
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal ExecutionLease RegisterExecution(ExecutionStorage execution)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(execution);
            if (execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            var lease = new ExecutionLease(this, execution);
            _executions.Add(lease.Weak);
            return lease;
        }

        internal sealed class ExecutionLease : IDisposable
        {
            private GuestMemory? _owner;
            private readonly ExecutionStorage _execution;
            private bool _active;
            internal WeakReference<ExecutionLease> Weak { get; }
            internal ExecutionLease(GuestMemory owner, ExecutionStorage execution)
            { _owner = owner; _execution = execution; Weak = new(this); }
            internal void Enter()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (_active) throw Errors.Create(ErrorCode.Session);
                owner._activeExecutions = checked(owner._activeExecutions + 1);
                _active = true;
            }
            internal void Leave()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (!_active) throw Errors.Create(ErrorCode.Session);
                _active = false; owner._activeExecutions--;
            }
            internal void Signal()
            {
                if (_active && _execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            }
            public void Dispose()
            {
                GuestMemory? owner = _owner;
                if (owner is null) return;
                if (owner._thread != Environment.CurrentManagedThreadId || _active)
                    throw Errors.Create(ErrorCode.Session);
                owner._executions.Remove(Weak); _owner = null;
            }
        }

        internal IDisposable Subscribe(ICodeInvalidationTarget target)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(target);
            var weak = new WeakReference<ICodeInvalidationTarget>(target);
            var subscription = new ChangeSubscription(this, weak);
            _observers.Add(weak);
            return subscription;
        }

        private void NotifyChanged(ulong space, ulong address, ulong bytes)
        {
            Exception? first = null;
            for (int i = 0; i < _observers.Count; i++)
            {
                if (!_observers[i].TryGetTarget(out ICodeInvalidationTarget? target))
                {
                    _observers.RemoveAt(i--);
                    continue;
                }
                try { target.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private sealed class ChangeSubscription(GuestMemory owner,
            WeakReference<ICodeInvalidationTarget> target) : IDisposable
        {
            private GuestMemory? _owner = owner;
            public void Dispose()
            {
                GuestMemory? current = _owner;
                if (current is null) return;
                if (current._thread != Environment.CurrentManagedThreadId)
                    throw Errors.Create(ErrorCode.Session);
                current._observers.Remove(target);
                _owner = null;
            }
        }

        internal int SpaceIndex(ulong id)
        {
            EnsureOwner();
            return _layout.SpaceIndex(id);
        }
        internal MemorySpaceSpec Space(int index)
        {
            EnsureOwner();
            if ((uint)index >= (uint)_layout.Count) throw Errors.Create(ErrorCode.Layout);
            return _layout.Space(index);
        }
        internal void MapRam(ulong space, ulong address, Memory<byte> memory)
            => Map(space, address, memory, PageAccess.Read | PageAccess.Write);
        internal void MapRom(ulong space, ulong address, ReadOnlyMemory<byte> memory)
            => Map(space, address, memory, PageAccess.Read);

        private void Map(ulong space, ulong address, ReadOnlyMemory<byte> memory, PageAccess access)
        {
            int index = SpaceIndex(space);
            MemorySpaceSpec spec = _layout.Space(index);
            if ((address & spec.PageMask) != 0 || memory.IsEmpty || memory.Length > spec.PageBytes)
                throw Errors.Create(ErrorCode.Layout);
            nint slot = _tables[index]!.SlotAddress(address);
            _pages.EnsureCapacity(checked(_pages.Count + 1));
            _backings.EnsureCapacity(checked(_backings.Count + 1));
            _retired.EnsureCapacity(checked(_retired.Count + 1));
            MemoryHandle pin = memory.Pin();
            bool adopted = false;
            Backing? backing = null;
            NativePage* native = null;
            try
            {
                if (pin.Pointer == null) throw Errors.Create(ErrorCode.State);
                var physical = ((nint)pin.Pointer, memory.Length);
                if (!_backings.TryGetValue(physical, out backing))
                {
                    backing = new Backing(memory, pin, NextVersion());
                    adopted = true;
                    foreach (Backing existing in _backings.Values)
                        if ((existing.Native->Flags & BackingFlags.ObservedCode) != 0 &&
                            Overlap(existing.Native->Host, existing.Native->Length,
                                backing.Native->Host, backing.Native->Length))
                            backing.Native->Flags |= BackingFlags.ObservedCode;
                    try { _backings.Add(physical, backing); }
                    catch { backing.Dispose(); backing = null; throw; }
                }
                native = (NativePage*)NativeMemory.AllocZeroed((nuint)sizeof(NativePage));
                if (native == null) throw new OutOfMemoryException();
                *native = new() { Backing = (nint)backing.Native, Permissions = access,
                    MappingVersion = NextVersion() };
                var page = new Page(index, address, backing, native);
                _pages.TryGetValue((index, address), out Page? old);
                int references = checked(backing.References + 1);
                _pages[(index, address)] = page;
                backing.References = references;
                System.Threading.Volatile.Write(ref *(nint*)slot, (nint)native);
                native = null;
                Signal();
                if (old is not null) Retire(old);
                NotifyChanged(space, address, (ulong)spec.PageBytes);
            }
            finally
            {
                if (native != null) NativeMemory.Free(native);
                if (!adopted) pin.Dispose();
                if (backing is not null && backing.References == 0)
                {
                    _backings.Remove((backing.Native->Host, backing.Native->Length));
                    backing.Dispose();
                }
            }
        }

        internal void Unmap(ulong space, ulong address)
        {
            int index = SpaceIndex(space);
            MemorySpaceSpec spec = _layout.Space(index);
            if ((address & spec.PageMask) != 0) throw Errors.Create(ErrorCode.Layout);
            if (!_pages.TryGetValue((index, address), out Page? page)) return;
            _retired.EnsureCapacity(checked(_retired.Count + 1));
            _tables[index]!.Revoke(address);
            _pages.Remove((index, address));
            NextVersion();
            Signal();
            Retire(page);
            NotifyChanged(space, address, (ulong)spec.PageBytes);
        }

        internal bool TryReadCode(ulong space, ulong address, out byte value, out CodeDependency dependency)
        {
            EnsureOwner();
            value = 0;
            dependency = default;
            // Another core can be paused in an owner-thread helper here.
            // Reading code does not retire or replace a mapping.
            if (!TryPage(space, address, out Page? page, out int offset) ||
                (page.Native->Permissions & PageAccess.Device) != 0) return false;
            foreach (Backing backing in _backings.Values)
                if (Overlap(page.Owner.Native->Host, page.Owner.Native->Length,
                    backing.Native->Host, backing.Native->Length))
                    backing.Native->Flags |= BackingFlags.ObservedCode;
            NativeBacking* native = page.Owner.Native;
            value = ((byte*)native->Host)[offset];
            dependency = new(space, address, 1, page.Native->MappingVersion, native->ContentVersion);
            return true;
        }

        internal bool IsCurrent(CodeDependency dependency)
        {
            EnsureOwner();
            if (!TryPage(dependency.Space, dependency.Address, out Page? page, out int offset)) return false;
            return dependency.Length != 0 && dependency.Length <= (ulong)(page.Owner.Native->Length - offset) &&
                dependency.Generation == page.Native->MappingVersion &&
                dependency.ContentGeneration == page.Owner.Native->ContentVersion;
        }

        // Called after a write to an observed backing, including writes by DMA.
        internal void NotifyWrite(ulong space, ulong address, int bytes)
        {
            EnsureOwner();
            if (bytes < 0 || (bytes != 0 && address > ulong.MaxValue - (ulong)(bytes - 1)))
                throw Errors.Create(ErrorCode.Code);
            while (bytes != 0)
            {
                if (!TryPage(space, address, out Page? page, out int offset))
                    throw Errors.Create(ErrorCode.State);
                int count = Math.Min(bytes, page.Owner.Native->Length - offset);
                nint start = (nint)((byte*)page.Owner.Native->Host + offset);
                foreach (Backing backing in _backings.Values)
                    if ((backing.Native->Flags & BackingFlags.ObservedCode) != 0 &&
                        Overlap(start, count, backing.Native->Host, backing.Native->Length))
                    {
                        backing.Native->ContentVersion = NextVersion();
                        foreach (Page alias in _pages.Values)
                            if (ReferenceEquals(alias.Owner, backing))
                            {
                                nuint begin = (nuint)start > (nuint)backing.Native->Host
                                    ? (nuint)start : (nuint)backing.Native->Host;
                                nuint writeEnd = checked((nuint)start + (nuint)count);
                                nuint backingEnd = checked((nuint)backing.Native->Host + (nuint)backing.Native->Length);
                                nuint end = writeEnd < backingEnd ? writeEnd : backingEnd;
                                ulong offset = (ulong)(begin - (nuint)backing.Native->Host);
                                NotifyChanged(_layout.Space(alias.Space).Id,
                                    checked(alias.Address + offset), (ulong)(end - begin));
                            }
                    }
                bytes -= count;
                if (bytes != 0) address += (ulong)count;
            }
        }

        internal void CollectRetired()
        {
            EnsureOwner();
            if (_execution.IsExecuting || _activeExecutions != 0) return;
            Exception? first = null;
            foreach (Page page in _retired)
                try { Release(page); } catch (Exception error) { first ??= error; }
            _retired.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }

        private bool TryPage(ulong space, ulong address,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Page? page, out int offset)
        {
            page = null;
            offset = 0;
            if (!_layout.TrySpaceIndex(space, out int index)) return false;
            MemorySpaceSpec spec = _layout.Space(index);
            if (spec.AddressBits < Limits.AddressBits && (address >> spec.AddressBits) != 0) return false;
            offset = (int)(address & spec.PageMask);
            return _pages.TryGetValue((index, address & ~spec.PageMask), out page) &&
                offset < page.Owner.Native->Length && (page.Native->Permissions & PageAccess.Read) != 0;
        }
        private void Retire(Page page)
        {
            if (_execution.IsExecuting || _activeExecutions != 0) _retired.Add(page);
            else Release(page);
        }
        private void Release(Page page)
        {
            NativePage* native = page.Native;
            page.Native = null;
            NativeMemory.Free(native);
            Backing backing = page.Owner;
            if (--backing.References == 0)
            {
                _backings.Remove((backing.Native->Host, backing.Native->Length));
                backing.Dispose();
            }
        }
        private void Signal()
        {
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            for (int i = 0; i < _executions.Count; i++)
                if (_executions[i].TryGetTarget(out ExecutionLease? lease)) lease.Signal();
                else _executions.RemoveAt(i--);
        }
        private ulong NextVersion() => _version = checked(_version + 1);
        private static bool Overlap(nint a, int aBytes, nint b, int bBytes)
            => (nuint)a < checked((nuint)b + (nuint)bBytes) &&
                (nuint)b < checked((nuint)a + (nuint)aBytes);
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread) throw Errors.Create(ErrorCode.Session);
        }

        ~GuestMemory() { try { ReleaseResources(false); } catch { } }
        public void Dispose()
        {
            ReleaseResources(true);
            GC.SuppressFinalize(this);
        }
        private void ReleaseResources(bool checkThread)
        {
            if (_disposed) return;
            if (checkThread)
            {
                EnsureOwner();
                if (_execution.IsExecuting || _activeExecutions != 0) throw Errors.Create(ErrorCode.Session);
            }
            Exception? first = null;
            try
            {
                if (_tables is not null)
                    foreach (NativeAddressTable? table in _tables)
                        try
                        {
                            if (checkThread) table?.Dispose();
                            else table?.ReleaseAllocations();
                        }
                        catch (Exception error) { first ??= error; }
                foreach (Page page in _pages.Values)
                    try { Release(page); } catch (Exception error) { first ??= error; }
                foreach (Page page in _retired)
                    try { Release(page); } catch (Exception error) { first ??= error; }
            }
            finally
            {
                _pages.Clear(); _retired.Clear(); _backings.Clear(); _observers.Clear(); _executions.Clear();
                NativeMemory.Free(_native); NativeMemory.Free(_missing);
                _native = null; _missing = null; _disposed = true;
            }
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Services.cs`

Dynarmic `RegAlloc::HostCall()` affecte les arguments aux registres de l’ABI et
ne sauvegarde que les registres requis. Ici les signatures sont connues pendant
la compilation. Les fonctions ciblées utilisent une convention C non variadique,
avec un pointeur `NativeContext*` initial seulement si `WithContext` est vrai.
Les petits entiers sont explicitement étendus en I32 par l’IR avant l’appel.
Les vecteurs sont transmis par une adresse de tampon explicite, pas par une
convention vectorielle supposée commune aux plateformes.

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ServiceDefinition
    {
        private readonly DataType[] _parameters;
        internal int Id { get; }
        internal nint Address { get; }
        internal DataType? Result { get; }
        internal ReadOnlySpan<DataType> Parameters => _parameters;
        internal ServiceEffects Effects { get; }
        internal bool WithContext { get; }
        // Lifetime protects only the function's executable code/library.
        // Per-CPU owners are borrowed by NativeRuntime.Run, never retained by the shared image.
        internal SafeHandle? Lifetime { get; }

        internal ServiceDefinition(int id, nint address, DataType? result,
            ReadOnlySpan<DataType> parameters, ServiceEffects effects,
            bool withContext, SafeHandle? lifetime = null)
        {
            if (id < 0 || address == 0) throw Errors.Create(ErrorCode.Service);
            ArgumentNullException.ThrowIfNull(effects);
            if (result is { } type) Scalar(type);
            foreach (DataType parameter in parameters) Scalar(parameter);
            Id = id;
            Address = address;
            Result = result;
            _parameters = parameters.ToArray();
            Effects = effects;
            WithContext = withContext;
            Lifetime = lifetime;
        }

        internal DataType[] NativeArguments(HostAbi abi)
        {
            var types = new DataType[_parameters.Length + (WithContext ? 1 : 0)];
            int first = WithContext ? 1 : 0;
            if (WithContext)
                types[0] = abi.PointerBytes == sizeof(long) ? DataType.I64 : DataType.I32;
            _parameters.CopyTo(types, first);
            return types;
        }

        private static void Scalar(DataType type)
        {
            if (type is not (DataType.I32 or DataType.I64 or DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Service);
        }
    }

    internal sealed class ServiceCallSite
    {
        private readonly Value[] _arguments;
        internal int Service { get; }
        internal int FaultExitMap { get; }
        internal int SuccessExitMap { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;

        internal ServiceCallSite(int service, ReadOnlySpan<Value> arguments,
            int faultExitMap, int successExitMap)
        {
            if (service < 0 || faultExitMap < 0 || successExitMap < Limits.NoIndex)
                throw Errors.Create(ErrorCode.Service);
            Service = service;
            FaultExitMap = faultExitMap;
            SuccessExitMap = successExitMap;
            _arguments = arguments.ToArray();
        }
    }

    internal sealed class ServiceSet : IDisposable
    {
        private readonly object _gate = new();
        private readonly ServiceDefinition[] _definitions;
        private readonly List<SafeHandle> _lifetimes = [];
        private int _references = 1;
        private bool _ownerReleased;

        internal ServiceSet(ReadOnlySpan<ServiceDefinition> definitions)
        {
            _definitions = definitions.ToArray();
            _lifetimes.EnsureCapacity(_definitions.Length);
            try
            {
                for (int i = 0; i < _definitions.Length; i++)
                {
                    ServiceDefinition definition = _definitions[i];
                    if (definition is null || definition.Id != i)
                        throw Errors.Create(ErrorCode.Service);
                    if (definition.Lifetime is not { } lifetime) continue;
                    bool acquired = false;
                    try
                    {
                        lifetime.DangerousAddRef(ref acquired);
                        _lifetimes.Add(lifetime);
                        acquired = false;
                    }
                    finally { if (acquired) lifetime.DangerousRelease(); }
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // A cache entry retains this lease while its code can call a service.
        internal ServiceLease Retain()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int references = checked(_references + 1);
                var lease = new ServiceLease(this);
                _references = references;
                return lease;
            }
        }

        internal ServiceDefinition Get(int id)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                if ((uint)id >= (uint)_definitions.Length)
                    throw Errors.Create(ErrorCode.Service);
                return _definitions[id];
            }
        }

        internal int Count
        {
            get
            {
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_references == 0, this);
                    return _definitions.Length;
                }
            }
        }

        internal int MaximumArgumentCount()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = 0;
                foreach (ServiceDefinition definition in _definitions)
                    maximum = Math.Max(maximum, checked(definition.Parameters.Length +
                        (definition.WithContext ? 1 : 0)));
                return maximum;
            }
        }

        internal int MaximumOutgoingBytes(HostAbi abi)
        {
            ArgumentNullException.ThrowIfNull(abi);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = abi.ShadowBytes;
                foreach (ServiceDefinition definition in _definitions)
                    foreach (ArgumentLocation argument in abi.Layout(definition.NativeArguments(abi)))
                        if (argument.Register < 0)
                            maximum = Math.Max(maximum, checked(argument.StackOffset -
                                abi.ReturnAddressBytes + argument.Bytes));
                return HostAbi.Align(maximum, Limits.StackAlignment);
            }
        }

        internal void Verify(IrRegion region, HostAbi abi)
        {
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                {
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        VerifyMemory(region, instruction, abi);
                        continue;
                    }
                    if (instruction.Op != IrOp.Service) continue;
                    if ((uint)instruction.Auxiliary >= (uint)region.Calls.Length)
                        throw Errors.Create(ErrorCode.Service);
                    ServiceCallSite call = region.Calls[instruction.Auxiliary];
                    ServiceDefinition definition = Get(call.Service);
                    if ((uint)call.FaultExitMap >= (uint)region.Exits.Length ||
                        (uint)call.SuccessExitMap >= (uint)region.Exits.Length ||
                        region.Exits[call.FaultExitMap].EffectCommitted ||
                        !region.Exits[call.SuccessExitMap].EffectCommitted ||
                        call.Arguments.Length != definition.Parameters.Length ||
                        (definition.Result is { } result
                            ? instruction.Result.IsNone || instruction.Result.Type != result
                            : !instruction.Result.IsNone))
                        throw Errors.Create(ErrorCode.Service);
                    for (int i = 0; i < call.Arguments.Length; i++)
                        if (call.Arguments[i].Type != definition.Parameters[i])
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Reads.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Writes.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    // The service owns fields that it writes. An exit snapshot
                    // must not overwrite those fields with pre-call SSA values.
                    foreach (StateBinding binding in region.Exits[call.SuccessExitMap].Bindings)
                        if (definition.Effects.Writes.Contains(binding.Field))
                            throw Errors.Create(ErrorCode.Service);
                }
        }

        private void VerifyMemory(IrRegion region, IrInstruction instruction, HostAbi abi)
        {
            MemoryAccess access = region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = Get(load ? access.ReadService : access.WriteService);
            bool vector = value.Type == DataType.V128;
            DataType pointer = abi.PointerBytes == sizeof(ulong) ? DataType.I64 : DataType.I32;
            DataType scalar = value.Type is DataType.F32 or DataType.F64 ? value.Type
                : access.Bytes <= sizeof(uint) ? DataType.I32 : DataType.I64;
            int parameters = load && !vector ? 1 : 2;
            if (!definition.WithContext || definition.Parameters.Length != parameters ||
                definition.Parameters[0] != DataType.I64 ||
                definition.Result != (load && !vector ? scalar : (DataType?)null))
                throw Errors.Create(ErrorCode.Service);
            if (parameters == 2 && definition.Parameters[1] != (vector ? pointer : scalar))
                throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Reads.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Writes.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (StateBinding binding in region.Exits[(int)instruction.High].Bindings)
                if (definition.Effects.Writes.Contains(binding.Field)) throw Errors.Create(ErrorCode.Service);
        }

        ~ServiceSet() { try { Dispose(); } catch { } }
        public void Dispose()
        {
            lock (_gate)
            {
                if (_ownerReleased) return;
                _ownerReleased = true;
            }
            try { Release(); }
            finally { GC.SuppressFinalize(this); }
        }

        private void Release()
        {
            lock (_gate)
            {
                if (--_references != 0) return;
            }
            Exception? first = null;
            foreach (SafeHandle lifetime in _lifetimes)
                try { lifetime.DangerousRelease(); }
                catch (Exception error) { first ??= error; }
            _lifetimes.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }

        internal sealed class ServiceLease : IDisposable
        {
            private ServiceSet? _owner;
            internal ServiceLease(ServiceSet owner) => _owner = owner;
            ~ServiceLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose() { ReleaseOnce(); GC.SuppressFinalize(this); }
            private void ReleaseOnce() => Interlocked.Exchange(ref _owner, null)?.Release();
        }
    }
}
```

Une fonction appelée depuis le natif ne laisse aucune exception C# traverser la
frontière ABI. Les helpers gérés interceptent leurs exceptions, conservent le
diagnostic dans le propriétaire d’exécution et positionnent `Reason = Fault`.
Une erreur utilise `FaultExitMap`, sans lire un résultat non produit. Un arrêt
après l’appel utilise `SuccessExitMap`, qui peut inclure le résultat SSA et une
continuation après l’effet matériel. Les champs écrits par le service restent
ceux du contexte et ne sont pas remplacés par leurs anciennes valeurs SSA.
Cette convention doit être respectée par les frontends qui déclarent les helpers.

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{

    internal readonly record struct Value(int Id, DataType Type)
    {
        internal static Value None => new(-1, default);
        internal bool IsNone => Id < 0;
    }

    // Guard and BudgetGuard use Auxiliary as the exit-map index.
    // The map describes the state before this instruction's effects.
    // Guard tests A != 0; Immediate carries a nonzero ExitReason on failure.
    // BudgetGuard starts a group with Immediate approved cycles.
    // ChargeCycles consumes only cycles approved by that group's guard.
    // Every cycle in the IR control-flow graph must cross a BudgetGuard.
    // Memory operations use Immediate as the fault-map index and High as
    // the success-map index. The latter can contain the load result.
    internal readonly record struct IrInstruction(
        IrOp Op, Value Result, Value A, Value B, Value C,
        ulong Immediate = 0, ulong High = 0, int Auxiliary = 0);

    internal readonly record struct PhiInput(int Predecessor, Value Value);

    internal sealed class Phi
    {
        private readonly PhiInput[] _inputs;
        internal Value Result { get; }
        internal ReadOnlySpan<PhiInput> Inputs => _inputs;
        internal Phi(Value result, ReadOnlySpan<PhiInput> inputs)
        {
            Result = result;
            _inputs = inputs.ToArray();
        }
    }


    internal readonly record struct Terminal(
        TerminalKind Kind, int Taken, int NotTaken, Value Condition,
        ExitReason Reason, int ExitMap);

    internal readonly record struct StateBinding(int Field, Value Value);

    internal readonly record struct LocationBinding(LocationField Field, Value Value);

    internal sealed class ExitMap
    {
        private readonly StateBinding[] _bindings;
        private readonly LocationBinding[] _locationValues;
        internal ReadOnlySpan<LocationBinding> LocationValues => _locationValues;
        internal TranslationLocation Location { get; }
        internal ReadOnlySpan<StateBinding> Bindings => _bindings;
        internal bool EffectCommitted { get; }
        internal ExitMap(TranslationLocation location,
            ReadOnlySpan<StateBinding> bindings, bool effectCommitted,
            ReadOnlySpan<LocationBinding> locationValues = default)
        {
            Location = location;
            _bindings = bindings.ToArray();
            EffectCommitted = effectCommitted;
            _locationValues = locationValues.ToArray();
            var fields = new HashSet<LocationField>();
            foreach (LocationBinding binding in _locationValues)
                if (!Enum.IsDefined(binding.Field) || !fields.Add(binding.Field) ||
                    binding.Value.IsNone || binding.Value.Type !=
                        (binding.Field == LocationField.Continuation ? DataType.I32 : DataType.I64))
                    throw Errors.Create(ErrorCode.Graph);
        }

        internal Value Dynamic(LocationField field)
        {
            foreach (LocationBinding binding in _locationValues)
                if (binding.Field == field) return binding.Value;
            return Value.None;
        }
    }

    internal readonly record struct MemoryAccess(
        ulong Space, int Bytes, int Alignment, bool BigEndian, bool Signed,
        int ReadService = Limits.NoIndex, int WriteService = Limits.NoIndex);

    internal readonly record struct CodeDependency(
        ulong Space, ulong Address, ulong Length, ulong Generation,
        ulong ContentGeneration = 0)
    {
        internal void Validate()
        {
            if (Length == 0 || Address > ulong.MaxValue - (Length - 1))
                throw Errors.Create(ErrorCode.Code);
        }
    }

    internal sealed class IrBlock
    {
        private readonly Phi[] _phis;
        private readonly IrInstruction[] _instructions;
        internal int Id { get; }
        internal ReadOnlySpan<Phi> Phis => _phis;
        internal ReadOnlySpan<IrInstruction> Instructions => _instructions;
        internal Terminal Terminal { get; }
        internal IrBlock(int id, ReadOnlySpan<Phi> phis,
            ReadOnlySpan<IrInstruction> instructions, Terminal terminal)
        {
            Id = id;
            _phis = phis.ToArray();
            _instructions = instructions.ToArray();
            Terminal = terminal;
        }
    }

    internal sealed class IrRegion
    {
        private readonly IrBlock[] _blocks;
        private readonly DataType[] _types;
        private readonly StateField[] _fields;
        private readonly MemoryAccess[] _accesses;
        private readonly ExitMap[] _exits;
        private readonly CodeDependency[] _dependencies;
        private readonly ServiceCallSite[] _calls;
        internal TranslationIdentity Identity { get; }
        internal TranslationLocation Location { get; }
        internal int StateBytes { get; }
        internal int Entry { get; }
        internal ReadOnlySpan<IrBlock> Blocks => _blocks;
        internal ReadOnlySpan<DataType> Types => _types;
        internal ReadOnlySpan<StateField> Fields => _fields;
        internal ReadOnlySpan<MemoryAccess> Accesses => _accesses;
        internal ReadOnlySpan<ExitMap> Exits => _exits;
        internal ReadOnlySpan<CodeDependency> Dependencies => _dependencies;
        internal ReadOnlySpan<ServiceCallSite> Calls => _calls;

        internal IrRegion(TranslationIdentity identity, TranslationLocation location,
            int stateBytes, int entry, ReadOnlySpan<IrBlock> blocks,
            ReadOnlySpan<DataType> types, ReadOnlySpan<StateField> fields,
            ReadOnlySpan<MemoryAccess> accesses, ReadOnlySpan<ExitMap> exits,
            ReadOnlySpan<CodeDependency> dependencies, ReadOnlySpan<ServiceCallSite> calls)
        {
            Identity = identity;
            Location = location;
            StateBytes = stateBytes;
            Entry = entry;
            _blocks = blocks.ToArray();
            _types = types.ToArray();
            _fields = fields.ToArray();
            _accesses = accesses.ToArray();
            _exits = exits.ToArray();
            _dependencies = dependencies.ToArray();
            _calls = calls.ToArray();
        }
    }

    internal sealed class RegionBuilder
    {
        private sealed class BlockBuilder(int id)
        {
            internal readonly int Id = id;
            internal readonly List<Phi> Phis = [];
            internal readonly List<IrInstruction> Instructions = [];
            internal Terminal? Terminal;
        }

        private readonly TranslationIdentity _identity;
        private readonly TranslationLocation _location;
        private readonly int _stateBytes;
        private readonly StateField[] _fields;
        private readonly List<BlockBuilder> _blocks = [];
        private readonly List<DataType> _types = [];
        private readonly List<MemoryAccess> _accesses = [];
        private readonly List<ExitMap> _exits = [];
        private readonly List<CodeDependency> _dependencies = [];
        private readonly List<ServiceCallSite> _calls = [];
        private int _current = -1;
        private bool _finished;

        internal RegionBuilder(TranslationIdentity identity, TranslationLocation location,
            int stateBytes, ReadOnlySpan<StateField> fields)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stateBytes);
            _identity = identity;
            _location = location;
            _stateBytes = stateBytes;
            _fields = fields.ToArray();
            for (int i = 0; i < _fields.Length; i++)
            {
                _fields[i].Validate(stateBytes);
                if (_fields[i].Id != i) throw Errors.Create(ErrorCode.State);
            }
        }

        internal int CreateBlock()
        {
            EnsureOpen();
            int id = _blocks.Count;
            _blocks.Add(new BlockBuilder(id));
            return id;
        }

        internal void SelectBlock(int id)
        {
            EnsureOpen();
            if ((uint)id >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            _current = id;
        }

        internal Value Phi(DataType type, ReadOnlySpan<PhiInput> inputs)
        {
            BlockBuilder block = Current();
            if (block.Instructions.Count != 0) throw Errors.Create(ErrorCode.Graph);
            Value result = NewValue(type);
            block.Phis.Add(new Phi(result, inputs));
            return result;
        }

        internal void SetPhiInputs(int blockId, Value phi, ReadOnlySpan<PhiInput> inputs)
        {
            EnsureOpen();
            if ((uint)blockId >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            BlockBuilder block = _blocks[blockId];
            for (int i = 0; i < block.Phis.Count; i++)
            {
                if (block.Phis[i].Result != phi) continue;
                block.Phis[i] = new Phi(phi, inputs);
                return;
            }
            throw Errors.Create(ErrorCode.Graph);
        }

        internal Value Emit(IrOp op, DataType type, Value? a = null,
            Value? b = null, Value? c = null, ulong immediate = 0,
            ulong high = 0, int auxiliary = 0)
        {
            BlockBuilder block = Current();
            Value result = NewValue(type);
            block.Instructions.Add(new(op, result, a ?? Value.None, b ?? Value.None,
                c ?? Value.None, immediate, high, auxiliary));
            return result;
        }

        internal void Effect(IrOp op, Value a, Value b, Value c,
            ulong immediate = 0, int auxiliary = 0)
            => Current().Instructions.Add(new(op, Value.None, a, b, c, immediate, 0, auxiliary));

        internal Value Constant(DataType type, ulong low, ulong high = 0)
            => Emit(IrOp.Constant, type, Value.None, Value.None, Value.None, low, high);

        internal int AddMemoryAccess(MemoryAccess access)
        {
            EnsureOpen();
            int id = _accesses.Count;
            _accesses.Add(access);
            return id;
        }

        internal int AddExit(TranslationLocation location,
            ReadOnlySpan<StateBinding> bindings, bool effectCommitted,
            ReadOnlySpan<LocationBinding> locationValues = default)
        {
            EnsureOpen();
            int id = _exits.Count;
            _exits.Add(new ExitMap(location, bindings, effectCommitted, locationValues));
            return id;
        }

        internal Value Call(int service, ReadOnlySpan<Value> arguments,
            DataType? resultType, int faultExitMap, out int site)
        {
            EnsureOpen();
            site = _calls.Count;
            _calls.Add(new ServiceCallSite(service, arguments, faultExitMap, Limits.NoIndex));
            if (resultType is { } type)
                return Emit(IrOp.Service, type, auxiliary: site);
            Effect(IrOp.Service, Value.None, Value.None, Value.None, auxiliary: site);
            return Value.None;
        }

        // The returned SSA value can now appear in this after-call snapshot.
        internal void SetCallSuccessExit(int site, int successExitMap)
        {
            EnsureOpen();
            if ((uint)site >= (uint)_calls.Count || (uint)successExitMap >= (uint)_exits.Count)
                throw Errors.Create(ErrorCode.Service);
            ServiceCallSite call = _calls[site];
            _calls[site] = new(call.Service, call.Arguments, call.FaultExitMap, successExitMap);
        }

        internal void AddDependency(CodeDependency dependency)
        {
            EnsureOpen();
            dependency.Validate();
            _dependencies.Add(dependency);
        }

        internal void Jump(int target)
            => End(new(TerminalKind.Jump, target, -1, Value.None, ExitReason.None, -1));

        internal void Branch(Value condition, int taken, int notTaken)
            => End(new(TerminalKind.Branch, taken, notTaken, condition, ExitReason.None, -1));

        internal void Exit(ExitReason reason, int exitMap)
            => End(new(TerminalKind.Exit, -1, -1, Value.None, reason, exitMap));

        internal IrRegion Finish(int entry)
        {
            EnsureOpen();
            if ((uint)entry >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            var blocks = new IrBlock[_blocks.Count];
            for (int i = 0; i < blocks.Length; i++)
            {
                BlockBuilder block = _blocks[i];
                Terminal terminal = block.Terminal ?? throw Errors.Create(ErrorCode.Graph);
                blocks[i] = new IrBlock(i, block.Phis.ToArray(),
                    block.Instructions.ToArray(), terminal);
            }
            var region = new IrRegion(_identity, _location, _stateBytes, entry,
                blocks, _types.ToArray(), _fields, _accesses.ToArray(),
                _exits.ToArray(), _dependencies.ToArray(), _calls.ToArray());
            var flow = new ControlFlow(region);
            flow.VerifyValues(region);
            _finished = true;
            return region;
        }

        private void End(Terminal terminal)
        {
            BlockBuilder block = Current();
            block.Terminal = terminal;
        }

        private Value NewValue(DataType type)
        {
            _ = Bytes(type);
            int id = _types.Count;
            _types.Add(type);
            return new(id, type);
        }

        private BlockBuilder Current()
        {
            EnsureOpen();
            if ((uint)_current >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            BlockBuilder block = _blocks[_current];
            if (block.Terminal.HasValue) throw Errors.Create(ErrorCode.Graph);
            return block;
        }

        private void EnsureOpen()
            => ObjectDisposedException.ThrowIf(_finished, this);
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Buffer.cs`

```csharp
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CodeBuffer
    {
        private readonly record struct Reference(int Position, int Label);
        private readonly record struct AbsoluteReference(int Position, int Label, int Bytes);
        private readonly List<AbsoluteReference> _absolute = [];
        private readonly List<byte> _bytes = [];
        private readonly List<int> _labels = [];
        private readonly List<Reference> _branches = [];
        private bool _finished;
        internal int Position => _bytes.Count;

        internal void Byte(byte value)
        {
            EnsureOpen();
            _bytes.Add(value);
        }

        internal void UInt16(ushort value)
        {
            int position = Reserve(sizeof(ushort));
            BinaryPrimitives.WriteUInt16LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(ushort)), value);
        }

        internal void UInt32(uint value)
        {
            int position = Reserve(sizeof(uint));
            BinaryPrimitives.WriteUInt32LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(uint)), value);
        }

        internal void UInt64(ulong value)
        {
            int position = Reserve(sizeof(ulong));
            BinaryPrimitives.WriteUInt64LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(ulong)), value);
        }

        internal int Label()
        {
            EnsureOpen();
            int label = _labels.Count;
            _labels.Add(Limits.NoIndex);
            return label;
        }

        internal void Bind(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || _labels[label] != Limits.NoIndex)
                throw Errors.Create(ErrorCode.Code);
            _labels[label] = Position;
        }

        internal void Relative32(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count)
                throw Errors.Create(ErrorCode.Code);
            _branches.Add(new(Position, label));
            UInt32(0);
        }

        internal void Align(int alignment)
        {
            EnsureOpen();
            int end = HostAbi.Align(Position, alignment);
            while (Position < end) Byte(0);
        }

        internal int LabelOffset(int label)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || _labels[label] == Limits.NoIndex)
                throw Errors.Create(ErrorCode.Code);
            return _labels[label];
        }

        internal void PatchUInt32(int position, uint value)
        {
            EnsureOpen();
            if (position < 0 || position > _bytes.Count - sizeof(uint))
                throw Errors.Create(ErrorCode.Code);
            BinaryPrimitives.WriteUInt32LittleEndian(
                CollectionsMarshal.AsSpan(_bytes).Slice(position, sizeof(uint)), value);
        }

        internal void AbsoluteLabel(int label, int bytes)
        {
            EnsureOpen();
            if ((uint)label >= (uint)_labels.Count || bytes is not (sizeof(uint) or sizeof(ulong)))
                throw Errors.Create(ErrorCode.Code);
            _absolute.Add(new(Position, label, bytes));
            Reserve(bytes);
        }

        internal byte[] Finish(nint baseAddress = 0)
        {
            EnsureOpen();
            if (_absolute.Count != 0 && baseAddress == 0)
                throw Errors.Create(ErrorCode.Code);
            foreach (AbsoluteReference reference in _absolute)
            {
                int destination = LabelOffset(reference.Label);
                ulong address = checked((ulong)(nuint)baseAddress + (uint)destination);
                Span<byte> target = CollectionsMarshal.AsSpan(_bytes).Slice(reference.Position, reference.Bytes);
                if (reference.Bytes == sizeof(ulong))
                    BinaryPrimitives.WriteUInt64LittleEndian(target, address);
                else
                    BinaryPrimitives.WriteUInt32LittleEndian(target, checked((uint)address));
            }
            foreach (Reference branch in _branches)
            {
                int destination = _labels[branch.Label];
                if (destination == Limits.NoIndex) throw Errors.Create(ErrorCode.Code);
                int displacement = checked(destination - branch.Position - sizeof(int));
                BinaryPrimitives.WriteInt32LittleEndian(
                    CollectionsMarshal.AsSpan(_bytes).Slice(branch.Position, sizeof(int)),
                    displacement);
            }
            byte[] result = _bytes.ToArray();
            _finished = true;
            return result;
        }

        private int Reserve(int bytes)
        {
            EnsureOpen();
            int position = _bytes.Count;
            int capacity = checked(position + bytes);
            _bytes.EnsureCapacity(capacity);
            while (_bytes.Count < capacity) _bytes.Add(0);
            return position;
        }

        private void EnsureOpen()
            => ObjectDisposedException.ThrowIf(_finished, this);
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Intel.cs`

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class IntelAssembler
    {
        internal CodeBuffer Code { get; } = new();
        private readonly bool _x64;
        internal IntelAssembler(bool x64) => _x64 = x64;

        internal void MoveImmediate(int destination, ulong value, bool wide)
        {
            Register(destination);
            Width(wide);
            if (!wide && value > uint.MaxValue) throw Errors.Create(ErrorCode.Code);
            Prefix(wide, 0, destination);
            Code.Byte((byte)(IntelEncoding.MoveImmediate + Low(destination)));
            if (wide) Code.UInt64(value);
            else Code.UInt32((uint)value);
        }

        internal void LoadAddress(int destination, int label)
        {
            Register(destination);
            Prefix(_x64, 0, destination);
            Code.Byte((byte)(IntelEncoding.MoveImmediate + Low(destination)));
            Code.AbsoluteLabel(label, _x64 ? sizeof(ulong) : sizeof(uint));
        }

        internal void VectorMemory(bool load, int vector, int address, int displacement)
        {
            Register(vector);
            Register(address);
            Code.Byte(IntelEncoding.SseUnalignedPrefix);
            Prefix(false, vector, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(load ? IntelEncoding.VectorLoad : IntelEncoding.VectorStore);
            MemoryOperand(vector, address, displacement);
        }

        internal void SseMove(DataType type, int destination, int source)
            => SseRegister(SsePrefix(type), type == DataType.V128
                ? IntelEncoding.VectorLoad : IntelEncoding.ScalarLoad, destination, source);

        internal void SseMemory(DataType type, bool load, int vector, int address, int displacement)
        {
            Register(vector); Register(address);
            Code.Byte(type == DataType.V128 ? IntelEncoding.SseUnalignedPrefix : SsePrefix(type));
            Prefix(false, vector, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(type == DataType.V128
                ? (load ? IntelEncoding.VectorLoad : IntelEncoding.VectorStore)
                : (load ? IntelEncoding.ScalarLoad : IntelEncoding.ScalarStore));
            MemoryOperand(vector, address, displacement);
        }

        internal void SseLiteral(DataType type, int vector, int label)
        {
            Register(vector);
            Code.Byte(type == DataType.V128 ? IntelEncoding.SseUnalignedPrefix : SsePrefix(type));
            Prefix(false, vector, 0);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(type == DataType.V128 ? IntelEncoding.VectorLoad : IntelEncoding.ScalarLoad);
            Code.Byte((byte)((Low(vector) << IntelEncoding.RegFieldShift) | IntelEncoding.RipRelative));
            if (_x64) Code.Relative32(label);
            else Code.AbsoluteLabel(label, sizeof(uint));
        }

        internal void SseArithmetic(IrOp operation, DataType type, int destination, int source)
        {
            byte opcode = operation switch
            {
                IrOp.FloatAdd => IntelEncoding.AddFloat,
                IrOp.FloatSubtract => IntelEncoding.SubtractFloat,
                IrOp.FloatMultiply => IntelEncoding.MultiplyFloat,
                IrOp.FloatDivide => IntelEncoding.DivideFloat,
                IrOp.FloatSqrt => IntelEncoding.SqrtFloat,
                IrOp.VectorAnd => IntelEncoding.VectorAnd,
                IrOp.VectorOr => IntelEncoding.VectorOr,
                IrOp.VectorXor => IntelEncoding.VectorXor,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            SseRegister(SsePrefix(type), opcode, destination, source);
        }

        internal void VectorBits(bool toVector, int vector, int general, bool wide)
        {
            Register(vector); Register(general); Width(wide);
            Code.Byte(IntelEncoding.Operand16);
            Prefix(wide, vector, general);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(toVector ? IntelEncoding.BitsToVector : IntelEncoding.BitsFromVector);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(vector) << IntelEncoding.RegFieldShift) | Low(general)));
        }

        internal void CombineLowHalves(int destination, int source)
            => SseRegister(IntelEncoding.Operand16, IntelEncoding.UnpackLowQuadwords, destination, source);

        internal void VectorHighToLow(int destination, int source)
            => SseRegister(0, IntelEncoding.MoveHighToLow, destination, source);

        internal void PackedRegister(byte opcode, int destination, int source)
            => SseRegister(IntelEncoding.Operand16, opcode, destination, source);

        internal void PackedMemory(byte opcode, int destination, int address, int displacement)
        {
            Register(destination); Register(address);
            Code.Byte(IntelEncoding.Operand16); Prefix(false, destination, address);
            Code.Byte(IntelEncoding.Escape); Code.Byte(opcode);
            MemoryOperand(destination, address, displacement);
        }

        internal void PackedShift(byte opcode, int group, int vector, byte count)
        {
            Register(vector);
            if ((uint)group > IntelEncoding.LowRegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.Byte(IntelEncoding.Operand16); Prefix(false, group, vector);
            Code.Byte(IntelEncoding.Escape); Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister | (group << IntelEncoding.RegFieldShift) | Low(vector)));
            Code.Byte(count);
        }

        internal void PackedShuffle(byte prefix, int destination, int source, byte control)
        {
            SseRegister(prefix, PackedEncoding.Shuffle, destination, source);
            Code.Byte(control);
        }

        internal void StoreX87Return(DataType type, int address, int displacement)
        {
            if (_x64 || type is not (DataType.F32 or DataType.F64)) throw Errors.Create(ErrorCode.Target);
            Register(address);
            Code.Byte(type == DataType.F32 ? PackedEncoding.Fstp32 : PackedEncoding.Fstp64);
            MemoryOperand(PackedEncoding.FstpGroup, address, displacement);
        }

        private void SseRegister(byte prefix, byte opcode, int destination, int source)
        {
            Register(destination); Register(source);
            if (prefix != 0) Code.Byte(prefix);
            Prefix(false, destination, source);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(source)));
        }

        private static byte SsePrefix(DataType type) => type switch
        {
            DataType.F32 => IntelEncoding.Scalar32,
            DataType.F64 => IntelEncoding.Scalar64,
            DataType.V128 => IntelEncoding.Operand16,
            _ => throw Errors.Create(ErrorCode.Code)
        };

        internal void FloatingControl(bool load, int address, int displacement)
        {
            Register(address);
            int group = load ? IntelEncoding.LoadMxcsrGroup : IntelEncoding.StoreMxcsrGroup;
            Prefix(false, group, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.FloatingControl);
            MemoryOperand(group, address, displacement);
        }

        internal void Move(int destination, int source, bool wide)
            => RegisterInstruction(IntelEncoding.MoveRegister, source, destination, wide);

        internal void Arithmetic(IrOp operation, int destination, int source, bool wide)
        {
            byte opcode = operation switch
            {
                IrOp.Add => IntelEncoding.Add,
                IrOp.Subtract => IntelEncoding.Subtract,
                IrOp.And => IntelEncoding.And,
                IrOp.Or => IntelEncoding.Or,
                IrOp.Xor => IntelEncoding.Xor,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            RegisterInstruction(opcode, source, destination, wide);
        }

        internal void Multiply(int destination, int source, bool wide)
            => RegisterInstruction(IntelEncoding.Multiply, destination, source, wide, true);

        internal void Compare(int left, int right, bool wide)
            => RegisterInstruction(IntelEncoding.Compare, right, left, wide);

        internal void Address(int destination, int address, int displacement, bool wide)
        {
            Register(destination); Register(address); Width(wide);
            Prefix(wide, destination, address);
            Code.Byte(IntelEncoding.Address);
            MemoryOperand(destination, address, displacement);
        }

        internal void CompareMemory(int left, int address, int displacement, bool wide)
        {
            Register(left); Register(address); Width(wide);
            Prefix(wide, left, address);
            Code.Byte(IntelEncoding.CompareMemory);
            MemoryOperand(left, address, displacement);
        }

        internal void TestMemory(int address, int displacement, uint mask)
        {
            Register(address);
            Prefix(false, 0, address);
            Code.Byte(IntelEncoding.UnaryGroup);
            MemoryOperand(0, address, displacement);
            Code.UInt32(mask);
        }

        internal void SwapBytes(int register, int bytes)
        {
            Register(register);
            if (bytes == sizeof(byte)) return;
            if (bytes == sizeof(ushort))
            {
                ShiftNarrow(IrOp.RotateRight, register, bytes, Limits.ByteBits);
                return;
            }
            if (bytes is not (sizeof(uint) or sizeof(ulong)))
                throw Errors.Create(ErrorCode.Code);
            Width(bytes == sizeof(ulong));
            Prefix(bytes == sizeof(ulong), 0, register);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.ByteSwap + Low(register)));
        }

        internal void Test(int left, int right, bool wide)
            => RegisterInstruction(IntelEncoding.Test, right, left, wide);

        internal void Load(int destination, int address, int displacement,
            int bytes, bool signed, bool wide)
        {
            Register(destination);
            Register(address);
            Width(wide);
            if (bytes is not (1 or 2 or 4 or 8) || (bytes == 8 && !wide))
                throw Errors.Create(ErrorCode.Code);
            bool extend = bytes < sizeof(int);
            // A 32-bit MOV zero-extends its result on x64. REX.W here would
            // incorrectly turn an unsigned dword load into an eight-byte read.
            bool rexWide = wide && (bytes != sizeof(int) || signed);
            Prefix(rexWide, destination, address);
            if (extend)
            {
                Code.Byte(IntelEncoding.Escape);
                Code.Byte(bytes == 1
                    ? (signed ? IntelEncoding.SignExtendByte : IntelEncoding.ZeroExtendByte)
                    : (signed ? IntelEncoding.SignExtendWord : IntelEncoding.ZeroExtendWord));
            }
            else
            {
                Code.Byte(bytes == sizeof(int) && signed && wide
                    ? IntelEncoding.SignExtendDword : IntelEncoding.Load);
            }
            MemoryOperand(destination, address, displacement);
        }

        internal void Store(int source, int address, int displacement, int bytes)
        {
            Register(source);
            Register(address);
            bool wide = bytes == sizeof(long);
            Width(wide);
            if (bytes is not (1 or 2 or 4 or 8)) throw Errors.Create(ErrorCode.Code);
            if (!_x64 && bytes == 1 && source >= IntelEncoding.StackAddress)
                throw Errors.Create(ErrorCode.Code);
            if (bytes == sizeof(short)) Code.Byte(IntelEncoding.Operand16);
            Prefix(wide, source, address, bytes == 1 && source >= IntelEncoding.StackAddress);
            Code.Byte(bytes == 1 ? IntelEncoding.StoreByte : IntelEncoding.Store);
            MemoryOperand(source, address, displacement);
        }

        internal void ArithmeticImmediate(IrOp operation, int destination,
            int immediate, bool wide)
        {
            int group = operation switch
            {
                IrOp.Add => IntelEncoding.AddGroup,
                IrOp.Subtract => IntelEncoding.SubtractGroup,
                IrOp.And => IntelEncoding.AndGroup,
                IrOp.Or => IntelEncoding.OrGroup,
                IrOp.Xor => IntelEncoding.XorGroup,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Immediate(group, destination, immediate, wide);
        }

        internal void CompareImmediate(int register, int immediate, bool wide)
            => Immediate(IntelEncoding.CompareGroup, register, immediate, wide);

        internal void Unary(IrOp operation, int register, bool wide)
            => RegisterInstruction(IntelEncoding.UnaryGroup, operation switch
            {
                IrOp.Not => IntelEncoding.NotGroup,
                IrOp.Negate => IntelEncoding.NegateGroup,
                _ => throw Errors.Create(ErrorCode.Code)
            }, register, wide);

        internal void ShiftImmediate(IrOp operation, int register, byte count, bool wide)
        {
            RegisterInstruction(IntelEncoding.ShiftImmediate,
                ShiftGroup(operation), register, wide);
            Code.Byte(count);
        }

        // The compiler places the count in CL and protects any live RCX value.
        internal void ShiftCl(IrOp operation, int register, bool wide)
            => RegisterInstruction(IntelEncoding.ShiftCl,
                ShiftGroup(operation), register, wide);

        internal void SetCondition(byte condition, int destination)
        {
            Register(destination);
            if (condition >= IntelEncoding.ConditionCount ||
                (!_x64 && destination >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            Prefix(false, 0, destination,
                destination >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.SetCondition + condition));
            Code.Byte((byte)(IntelEncoding.ModRegister | Low(destination)));
            // MOVZX keeps the comparison flags and clears the unused bits.
            Prefix(false, destination, destination,
                destination >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.ZeroExtendByte);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(destination)));
        }

        internal void ConditionalMove(byte condition, int destination, int source, bool wide)
        {
            if (condition >= IntelEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            RegisterInstruction((byte)(IntelEncoding.ConditionalMove + condition),
                destination, source, wide, true);
        }

        private void Immediate(int group, int register, int value, bool wide)
        {
            bool compact = value >= sbyte.MinValue && value <= sbyte.MaxValue;
            RegisterInstruction(compact ? IntelEncoding.ImmediateGroup8 :
                IntelEncoding.ImmediateGroup, group, register, wide);
            if (compact) Code.Byte(unchecked((byte)value));
            else Code.UInt32(unchecked((uint)value));
        }

        private static int ShiftGroup(IrOp operation) => operation switch
        {
            IrOp.ShiftLeft => IntelEncoding.ShiftLeftGroup,
            IrOp.ShiftRight => IntelEncoding.ShiftRightGroup,
            IrOp.ShiftArithmetic => IntelEncoding.ShiftArithmeticGroup,
            IrOp.RotateRight => IntelEncoding.RotateRightGroup,
            _ => throw Errors.Create(ErrorCode.Code)
        };

        internal void ExtendRegister(int destination, int source,
            int sourceBytes, bool signed, bool wide)
        {
            Register(destination); Register(source); Width(wide);
            if (sourceBytes == sizeof(ulong))
            {
                if (!wide) throw Errors.Create(ErrorCode.Code);
                Move(destination, source, true);
                return;
            }
            if (sourceBytes == sizeof(uint))
            {
                if (signed && wide)
                    RegisterInstruction(IntelEncoding.SignExtendDword, destination, source, true);
                else Move(destination, source, false);
                return;
            }
            if (sourceBytes is not (sizeof(byte) or sizeof(ushort)) ||
                (!_x64 && sourceBytes == sizeof(byte) && source >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            Prefix(wide, destination, source, sourceBytes == sizeof(byte) && source >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(sourceBytes == sizeof(byte)
                ? (signed ? IntelEncoding.SignExtendByte : IntelEncoding.ZeroExtendByte)
                : (signed ? IntelEncoding.SignExtendWord : IntelEncoding.ZeroExtendWord));
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(source)));
        }

        internal void ShiftNarrow(IrOp operation, int register, int bytes, byte? count)
        {
            Register(register);
            if (bytes is not (sizeof(byte) or sizeof(ushort)) ||
                (!_x64 && bytes == sizeof(byte) && register >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            if (bytes == sizeof(ushort)) Code.Byte(IntelEncoding.Operand16);
            int group = ShiftGroup(operation);
            Prefix(false, group, register, bytes == sizeof(byte) && register >= IntelEncoding.StackAddress);
            Code.Byte(bytes == sizeof(byte)
                ? (count.HasValue ? IntelEncoding.ShiftByteImmediate : IntelEncoding.ShiftByteCl)
                : (count.HasValue ? IntelEncoding.ShiftImmediate : IntelEncoding.ShiftCl));
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (group << IntelEncoding.RegFieldShift) | Low(register)));
            if (count is { } immediate) Code.Byte(immediate);
        }

        internal void Push(int register)
        {
            Register(register);
            Prefix(false, 0, register);
            Code.Byte((byte)(IntelEncoding.Push + Low(register)));
        }

        internal void Pop(int register)
        {
            Register(register);
            Prefix(false, 0, register);
            Code.Byte((byte)(IntelEncoding.Pop + Low(register)));
        }

        internal void Call(int register)
            => RegisterInstruction(IntelEncoding.Indirect,
                IntelEncoding.CallGroup, register, false);

        internal void JumpRegister(int register)
            => RegisterInstruction(IntelEncoding.Indirect,
                IntelEncoding.JumpGroup, register, false);

        internal void Jump(int label)
        {
            Code.Byte(IntelEncoding.Jump);
            Code.Relative32(label);
        }

        internal void JumpCondition(byte condition, int label)
        {
            if (condition >= IntelEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.ConditionalJump + condition));
            Code.Relative32(label);
        }

        internal void Return() => Code.Byte(IntelEncoding.Return);

        private void RegisterInstruction(byte opcode, int reg, int rm,
            bool wide, bool escaped = false)
        {
            Register(reg);
            Register(rm);
            Width(wide);
            Prefix(wide, reg, rm);
            if (escaped) Code.Byte(IntelEncoding.Escape);
            Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(reg) << IntelEncoding.RegFieldShift) | Low(rm)));
        }

        private void MemoryOperand(int reg, int address, int displacement)
        {
            int rm = Low(address);
            byte mode = displacement == 0 && rm != IntelEncoding.FrameAddress
                ? (byte)0 : displacement >= sbyte.MinValue && displacement <= sbyte.MaxValue
                    ? IntelEncoding.ModDisp8 : IntelEncoding.ModDisp32;
            Code.Byte((byte)(mode | (Low(reg) << IntelEncoding.RegFieldShift) | rm));
            if (rm == IntelEncoding.StackAddress) Code.Byte(IntelEncoding.StackIndex);
            if (mode == IntelEncoding.ModDisp8) Code.Byte(unchecked((byte)displacement));
            else if (mode == IntelEncoding.ModDisp32) Code.UInt32(unchecked((uint)displacement));
        }

        private void Prefix(bool wide, int reg, int rm, bool force = false)
        {
            if (!_x64) return;
            byte rex = (byte)(IntelEncoding.Rex |
                (wide ? IntelEncoding.RexW : 0) |
                (reg >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexR : 0) |
                (rm >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexB : 0));
            if (force || rex != IntelEncoding.Rex) Code.Byte(rex);
        }

        private void Width(bool wide)
        {
            if (wide && !_x64) throw Errors.Create(ErrorCode.Code);
        }

        private void Register(int register)
        {
            if ((uint)register >= (_x64 ? IntelEncoding.RegisterLimit64 : IntelEncoding.RegisterLimit32))
                throw Errors.Create(ErrorCode.Code);
        }

        private static int Low(int register) => register & IntelEncoding.LowRegisterMask;
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CompiledRegionImage
    {
        internal IrRegion Region { get; }
        internal NativeImage Image { get; }
        internal int SpillBytes { get; }
        internal CompiledRegionImage(IrRegion region, NativeImage image, int spillBytes)
            => (Region, Image, SpillBytes) = (region, image, spillBytes);
    }

    internal readonly record struct FrameAction(
        int CodeOffset, FrameActionKind Kind, int Register, int Bytes, int StackOffset,
        int OtherRegister = Limits.NoIndex);

    internal sealed class NativeImage
    {
        private readonly Func<nint, byte[]> _finish;
        private readonly FrameAction[] _frame;
        private readonly FrameAction[] _epilogue;
        internal HostLayoutKey Layout { get; }
        internal int Bytes { get; }
        internal int PrologueBytes { get; }
        internal int EpilogueOffset { get; }
        internal int StackBytes { get; }
        internal ReadOnlySpan<FrameAction> Frame => _frame;
        internal ReadOnlySpan<FrameAction> Epilogue => _epilogue;

        internal NativeImage(HostLayout layout, int bytes, int prologueBytes, int epilogueOffset,
            int stackBytes, ReadOnlySpan<FrameAction> frame, Func<nint, byte[]> finish,
            ReadOnlySpan<FrameAction> epilogue = default)
        {
            Layout = layout.Key;
            Bytes = bytes;
            PrologueBytes = prologueBytes;
            EpilogueOffset = epilogueOffset;
            StackBytes = stackBytes;
            _frame = frame.ToArray();
            _epilogue = epilogue.ToArray();
            _finish = finish;
        }

        internal byte[] Finish(nint address) => _finish(address);
    }

    internal sealed class ControlFlow
    {
        internal int[][] Predecessors { get; }
        private readonly bool[][] _dominators;

        internal ControlFlow(IrRegion region)
        {
            int count = region.Blocks.Length;
            if (count == 0 || (uint)region.Entry >= (uint)count)
                throw Errors.Create(ErrorCode.Graph);
            if (!region.Blocks[region.Entry].Phis.IsEmpty)
                throw Errors.Create(ErrorCode.Graph);

            var incoming = new List<int>[count];
            for (int i = 0; i < count; i++) incoming[i] = [];
            for (int i = 0; i < count; i++)
            {
                IrBlock block = region.Blocks[i];
                if (block.Id != i) throw Errors.Create(ErrorCode.Graph);
                Terminal end = block.Terminal;
                switch (end.Kind)
                {
                    case TerminalKind.Jump:
                        Edge(i, end.Taken);
                        break;
                    case TerminalKind.Branch:
                        Edge(i, end.Taken);
                        Edge(i, end.NotTaken);
                        break;
                    case TerminalKind.Exit:
                        if ((uint)end.ExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Graph);
                        break;
                    default:
                        throw Errors.Create(ErrorCode.Graph);
                }
            }

            // A region contains only blocks reachable from its entry.
            var reachable = new bool[count];
            var work = new Stack<int>();
            work.Push(region.Entry);
            while (work.TryPop(out int current))
            {
                if (reachable[current]) continue;
                reachable[current] = true;
                Terminal end = region.Blocks[current].Terminal;
                if (end.Kind != TerminalKind.Exit) work.Push(end.Taken);
                if (end.Kind == TerminalKind.Branch) work.Push(end.NotTaken);
            }
            foreach (bool live in reachable)
                if (!live) throw Errors.Create(ErrorCode.Graph);

            Predecessors = new int[count][];
            _dominators = new bool[count][];
            for (int i = 0; i < count; i++)
            {
                Predecessors[i] = incoming[i].ToArray();
                _dominators[i] = new bool[count];
                if (i == region.Entry) _dominators[i][i] = true;
                else Array.Fill(_dominators[i], true);
            }

            bool changed;
            do
            {
                changed = false;
                for (int block = 0; block < count; block++)
                {
                    if (block == region.Entry) continue;
                    for (int candidate = 0; candidate < count; candidate++)
                    {
                        bool dominates = candidate == block;
                        if (!dominates)
                        {
                            dominates = true;
                            foreach (int predecessor in Predecessors[block])
                                dominates &= _dominators[predecessor][candidate];
                        }
                        if (_dominators[block][candidate] == dominates) continue;
                        _dominators[block][candidate] = dominates;
                        changed = true;
                    }
                }
            } while (changed);

            void Edge(int source, int destination)
            {
                if ((uint)destination >= (uint)count)
                    throw Errors.Create(ErrorCode.Graph);
                if (!incoming[destination].Contains(source))
                    incoming[destination].Add(source);
            }
        }

        internal bool Dominates(int definition, int use)
            => _dominators[use][definition];

        private static void VerifyOperations(IrRegion region)
        {
            for (int field = 0; field < region.Fields.Length; field++)
            {
                Require(region.Fields[field].Id == field);
                region.Fields[field].Validate(region.StateBytes);
            }
            foreach (IrBlock block in region.Blocks)
            {
                foreach (IrInstruction instruction in block.Instructions)
                {
                    Value r = instruction.Result, a = instruction.A,
                        b = instruction.B, c = instruction.C;
                    switch (instruction.Op)
                    {
                        case IrOp.Constant:
                            Require(!r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            Require(r.Type == DataType.V128 || instruction.High == 0);
                            int bytes = Bytes(r.Type);
                            if (bytes < sizeof(ulong))
                                Require((instruction.Immediate >> (bytes * Limits.ByteBits)) == 0);
                            break;
                        case IrOp.Copy:
                            Require(!r.IsNone && !a.IsNone && r.Type == a.Type && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Not:
                        case IrOp.Negate:
                            Require(!r.IsNone && !a.IsNone && Integer(r.Type) &&
                                a.Type == r.Type && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Add:
                        case IrOp.Subtract:
                        case IrOp.Multiply:
                        case IrOp.And:
                        case IrOp.Or:
                        case IrOp.Xor:
                            Require(Binary(r, a, b, c) && Integer(r.Type));
                            break;
                        case IrOp.ShiftLeft:
                        case IrOp.ShiftRight:
                        case IrOp.ShiftArithmetic:
                        case IrOp.RotateRight:
                            Require(!r.IsNone && !a.IsNone && !b.IsNone && c.IsNone &&
                                Integer(r.Type) && Integer(b.Type) && r.Type == a.Type);
                            break;
                        case IrOp.Equal:
                        case IrOp.LessSigned:
                        case IrOp.LessUnsigned:
                            Require(!r.IsNone && r.Type == DataType.I32 && !a.IsNone &&
                                !b.IsNone && a.Type == b.Type && Integer(a.Type) && c.IsNone);
                            break;
                        case IrOp.Select:
                            Require(!r.IsNone && !a.IsNone && a.Type == DataType.I32 &&
                                !b.IsNone && !c.IsNone && b.Type == r.Type && c.Type == r.Type);
                            break;
                        case IrOp.SignExtend:
                        case IrOp.ZeroExtend:
                        case IrOp.Truncate:
                            Require(!r.IsNone && !a.IsNone && Integer(r.Type) && Integer(a.Type) &&
                                b.IsNone && c.IsNone && (instruction.Op == IrOp.Truncate
                                    ? Bytes(r.Type) <= Bytes(a.Type) : Bytes(r.Type) >= Bytes(a.Type)));
                            break;
                        case IrOp.LoadState:
                            Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                            Require(!r.IsNone && r.Type == region.Fields[instruction.Auxiliary].Type &&
                                a.IsNone && b.IsNone && c.IsNone);
                            break;
                        case IrOp.StoreState:
                            Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                            Require(r.IsNone && !a.IsNone && a.Type == region.Fields[instruction.Auxiliary].Type &&
                                b.IsNone && c.IsNone);
                            break;
                        case IrOp.LoadMemory:
                        case IrOp.StoreMemory:
                            Require((uint)instruction.Auxiliary < (uint)region.Accesses.Length);
                            MemoryAccess access = region.Accesses[instruction.Auxiliary];
                            Require(!a.IsNone && Integer(a.Type) && c.IsNone &&
                                access.Bytes is 1 or 2 or 4 or 8 or 16 && access.Alignment > 0 &&
                                (access.Alignment & (access.Alignment - 1)) == 0);
                            bool load = instruction.Op == IrOp.LoadMemory;
                            Value value = load ? r : b;
                            Require(!value.IsNone && (load ? b.IsNone : r.IsNone));
                            Require(Integer(value.Type)
                                ? access.Bytes <= Bytes(value.Type) : access.Bytes == Bytes(value.Type));
                            Require(!load || !access.Signed || Integer(value.Type));
                            Require(instruction.Immediate < (ulong)region.Exits.Length &&
                                instruction.High < (ulong)region.Exits.Length);
                            Require(!region.Exits[(int)instruction.Immediate].EffectCommitted &&
                                region.Exits[(int)instruction.High].EffectCommitted);
                            break;
                        case IrOp.FloatAdd:
                        case IrOp.FloatSubtract:
                        case IrOp.FloatMultiply:
                        case IrOp.FloatDivide:
                            Require(Binary(r, a, b, c) && Floating(r.Type));
                            break;
                        case IrOp.FloatSqrt:
                            Require(!r.IsNone && !a.IsNone && r.Type == a.Type &&
                                Floating(r.Type) && b.IsNone && c.IsNone);
                            break;
                        case IrOp.VectorAnd:
                        case IrOp.VectorOr:
                        case IrOp.VectorXor:
                            Require(Binary(r, a, b, c) && r.Type == DataType.V128);
                            break;
                        case IrOp.Service:
                            Require(a.IsNone && b.IsNone && c.IsNone);
                            Require((uint)instruction.Auxiliary < (uint)region.Calls.Length);
                            break;
                        case IrOp.Guard:
                            Require(r.IsNone && !a.IsNone && a.Type == DataType.I32 && b.IsNone && c.IsNone);
                            break;
                        case IrOp.BudgetGuard:
                        case IrOp.ChargeCycles:
                            Require(r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            break;
                        default:
                            throw Errors.Create(ErrorCode.Graph);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch)
                    Require(!block.Terminal.Condition.IsNone && block.Terminal.Condition.Type == DataType.I32);
            }
            foreach (ExitMap map in region.Exits)
            {
                var seen = new HashSet<int>();
                foreach (StateBinding binding in map.Bindings)
                    Require(seen.Add(binding.Field));
            }

            static bool Integer(DataType type)
                => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            static bool Floating(DataType type) => type is DataType.F32 or DataType.F64;
            static bool Binary(Value r, Value a, Value b, Value c)
                => !r.IsNone && !a.IsNone && !b.IsNone && c.IsNone &&
                    r.Type == a.Type && r.Type == b.Type;
            static void Require(bool valid)
            {
                if (!valid) throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void VerifyValues(IrRegion region)
        {
            VerifyOperations(region);
            var blocks = new int[region.Types.Length];
            var positions = new int[blocks.Length];
            Array.Fill(blocks, Limits.NoIndex);
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                foreach (Phi phi in block.Phis) Define(phi.Result, b, Limits.NoIndex);
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    Value result = block.Instructions[i].Result;
                    if (!result.IsNone) Define(result, b, i);
                }
            }
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                foreach (Phi phi in block.Phis)
                {
                    if (phi.Inputs.Length != Predecessors[b].Length)
                        throw Errors.Create(ErrorCode.Graph);
                    var seen = new HashSet<int>();
                    foreach (PhiInput input in phi.Inputs)
                    {
                        if (Array.IndexOf(Predecessors[b], input.Predecessor) < 0 ||
                            !seen.Add(input.Predecessor) ||
                            input.Value.Type != phi.Result.Type)
                            throw Errors.Create(ErrorCode.Graph);
                        Use(input.Value, input.Predecessor,
                            region.Blocks[input.Predecessor].Instructions.Length);
                    }
                }
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    Optional(instruction.A, b, i);
                    Optional(instruction.B, b, i);
                    Optional(instruction.C, b, i);
                    if (instruction.Op == IrOp.Service)
                    {
                        if ((uint)instruction.Auxiliary >= (uint)region.Calls.Length)
                            throw Errors.Create(ErrorCode.Service);
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument, b, i);
                        if ((uint)call.FaultExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Service);
                        foreach (StateBinding binding in region.Exits[call.FaultExitMap].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i);
                        }
                        foreach (LocationBinding binding in region.Exits[call.FaultExitMap].LocationValues)
                            Use(binding.Value, b, i);
                        if ((uint)call.SuccessExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Service);
                        foreach (StateBinding binding in region.Exits[call.SuccessExitMap].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i + 1);
                        }
                        foreach (LocationBinding binding in region.Exits[call.SuccessExitMap].LocationValues)
                            Use(binding.Value, b, i + 1);
                    }
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Snapshot((int)instruction.Immediate, b, i);
                        Snapshot((int)instruction.High, b, i + 1);
                    }
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                    {
                        if ((uint)instruction.Auxiliary >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Graph);
                        foreach (StateBinding binding in region.Exits[instruction.Auxiliary].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i);
                        }
                        foreach (LocationBinding binding in region.Exits[instruction.Auxiliary].LocationValues)
                            Use(binding.Value, b, i);
                    }
                }
                Terminal end = block.Terminal;
                int after = block.Instructions.Length;
                if (end.Kind == TerminalKind.Branch) Use(end.Condition, b, after);
                if (end.Kind == TerminalKind.Exit)
                    foreach (StateBinding binding in region.Exits[end.ExitMap].Bindings)
                    {
                        if ((uint)binding.Field >= (uint)region.Fields.Length ||
                            region.Fields[binding.Field].Type != binding.Value.Type)
                            throw Errors.Create(ErrorCode.Graph);
                        Use(binding.Value, b, after);
                    }
                if (end.Kind == TerminalKind.Exit)
                    foreach (LocationBinding binding in region.Exits[end.ExitMap].LocationValues)
                        Use(binding.Value, b, after);
            }

            void Snapshot(int mapIndex, int block, int position)
            {
                foreach (StateBinding binding in region.Exits[mapIndex].Bindings)
                {
                    if ((uint)binding.Field >= (uint)region.Fields.Length ||
                        region.Fields[binding.Field].Type != binding.Value.Type)
                        throw Errors.Create(ErrorCode.Graph);
                    Use(binding.Value, block, position);
                }
                foreach (LocationBinding binding in region.Exits[mapIndex].LocationValues)
                    Use(binding.Value, block, position);
            }

            void Define(Value value, int block, int position)
            {
                Validate(value);
                if (blocks[value.Id] != Limits.NoIndex)
                    throw Errors.Create(ErrorCode.Graph);
                blocks[value.Id] = block;
                positions[value.Id] = position;
            }
            void Optional(Value value, int block, int position)
            {
                if (!value.IsNone) Use(value, block, position);
            }
            void Use(Value value, int block, int position)
            {
                Validate(value);
                int definition = blocks[value.Id];
                if (definition == Limits.NoIndex || !Dominates(definition, block) ||
                    (definition == block && positions[value.Id] >= position))
                    throw Errors.Create(ErrorCode.Graph);
            }
            void Validate(Value value)
            {
                if ((uint)value.Id >= (uint)region.Types.Length ||
                    region.Types[value.Id] != value.Type)
                    throw Errors.Create(ErrorCode.Graph);
            }
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs`

La référence Flycast `ssa_regalloc.h`, `OpBegin()` et `OpEnd()`, distingue les
valeurs SSA et les registres hôtes, et limite les synchronisations aux effets qui
les exigent. Le code ci-dessous utilise un graphe d’interférence sur le graphe de
contrôle de cette IR ; ce n’est pas un portage de l’allocateur Flycast.

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ValueLocation(int Register, int SpillOffset)
    {
        internal bool IsSpilled => Register == Limits.NoIndex;
    }

    internal sealed class RegisterAllocation
    {
        private readonly ValueLocation[] _locations;
        private readonly Dictionary<(int Block, int Instruction), Value[]> _callLive = [];
        internal ReadOnlySpan<Value> CallLive(int block, int instruction)
            => _callLive.TryGetValue((block, instruction), out Value[]? values)
                ? values : ReadOnlySpan<Value>.Empty;
        internal int SpillBytes { get; }
        internal ulong UsedGeneral { get; }
        internal ulong UsedVector { get; }
        internal ValueLocation this[Value value] => _locations[value.Id];

        internal RegisterAllocation(IrRegion region, ControlFlow flow,
            ReadOnlySpan<int> generalRegisters, ReadOnlySpan<int> vectorRegisters,
            ulong reservedGeneral, ulong reservedVector, bool general64 = true)
        {
            int values = region.Types.Length;
            int count = region.Blocks.Length;
            var incoming = Sets(count);
            var outgoing = Sets(count);
            var interference = Sets(values);

            // Phi operands are read on their incoming edge, not in the successor.
            bool changed;
            do
            {
                changed = false;
                for (int b = count - 1; b >= 0; b--)
                {
                    var next = new HashSet<int>();
                    Terminal end = region.Blocks[b].Terminal;
                    if (end.Kind != TerminalKind.Exit) Successor(end.Taken);
                    if (end.Kind == TerminalKind.Branch) Successor(end.NotTaken);
                    var live = new HashSet<int>(next);
                    TerminalUses(region, end, live);
                    ReadOnlySpan<IrInstruction> instructions = region.Blocks[b].Instructions;
                    for (int i = instructions.Length - 1; i >= 0; i--)
                    {
                        IrInstruction instruction = instructions[i];
                        AfterExitUses(region, instruction, live);
                        if (!instruction.Result.IsNone) live.Remove(instruction.Result.Id);
                        Add(instruction.A, live);
                        Add(instruction.B, live);
                        Add(instruction.C, live);
                        InstructionExitUses(region, instruction, live);
                    }
                    foreach (Phi phi in region.Blocks[b].Phis) live.Remove(phi.Result.Id);
                    if (!next.SetEquals(outgoing[b]) || !live.SetEquals(incoming[b]))
                    {
                        outgoing[b] = next;
                        incoming[b] = live;
                        changed = true;
                    }

                    void Successor(int successor)
                    {
                        next.UnionWith(incoming[successor]);
                        foreach (Phi phi in region.Blocks[successor].Phis)
                            foreach (PhiInput input in phi.Inputs)
                                if (input.Predecessor == b) next.Add(input.Value.Id);
                    }
                }
            } while (changed);

            for (int b = 0; b < count; b++)
            {
                var live = new HashSet<int>(outgoing[b]);
                TerminalUses(region, region.Blocks[b].Terminal, live);
                Clique(live);
                ReadOnlySpan<IrInstruction> instructions = region.Blocks[b].Instructions;
                for (int i = instructions.Length - 1; i >= 0; i--)
                {
                    IrInstruction instruction = instructions[i];
                    AfterExitUses(region, instruction, live);
                    if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        var preserved = new List<Value>();
                        foreach (int value in live)
                            if (instruction.Result.IsNone || value != instruction.Result.Id)
                                preserved.Add(new(value, region.Types[value]));
                        _callLive.Add((b, i), preserved.ToArray());
                    }
                    if (!instruction.Result.IsNone)
                    {
                        int definition = instruction.Result.Id;
                        foreach (int other in live) Conflict(definition, other);
                        live.Remove(definition);
                    }
                    Add(instruction.A, live);
                    Add(instruction.B, live);
                    Add(instruction.C, live);
                    InstructionExitUses(region, instruction, live);
                    Clique(live);
                }
                foreach (Phi phi in region.Blocks[b].Phis)
                    foreach (int other in live) Conflict(phi.Result.Id, other);
            }

            int[] general = ValidatePool(generalRegisters, reservedGeneral);
            int[] vector = ValidatePool(vectorRegisters, reservedVector);
            var candidates = new List<int>();
            foreach (IrBlock block in region.Blocks)
            {
                foreach (Phi phi in block.Phis) candidates.Add(phi.Result.Id);
                foreach (IrInstruction instruction in block.Instructions)
                    if (!instruction.Result.IsNone && instruction.Op != IrOp.Constant)
                        candidates.Add(instruction.Result.Id);
            }
            int[] order = candidates.ToArray();
            Array.Sort(order, (a, b) =>
            {
                int degree = interference[b].Count.CompareTo(interference[a].Count);
                return degree != 0 ? degree : a.CompareTo(b);
            });
            _locations = new ValueLocation[values];
            Array.Fill(_locations, new ValueLocation(Limits.NoIndex, Limits.NoIndex));
            int spillBytes = 0;
            ulong usedGeneral = 0, usedVector = 0;
            foreach (int value in order)
            {
                bool vectorValue = IsVector(region.Types[value]);
                int[] pool = vectorValue ? vector : !general64 && region.Types[value] == DataType.I64 ? [] : general;
                ulong occupied = 0;
                foreach (int neighbor in interference[value])
                {
                    ValueLocation location = _locations[neighbor];
                    if (location.Register >= 0)
                        occupied |= 1UL << location.Register;
                }
                int selected = Limits.NoIndex;
                foreach (int register in pool)
                    if ((occupied & (1UL << register)) == 0)
                    {
                        selected = register;
                        break;
                    }
                if (selected >= 0)
                {
                    _locations[value] = new(selected, Limits.NoIndex);
                    if (vectorValue) usedVector |= 1UL << selected;
                    else usedGeneral |= 1UL << selected;
                }
                else
                {
                    int bytes = Bytes(region.Types[value]);
                    spillBytes = HostAbi.Align(spillBytes, bytes);
                    _locations[value] = new(Limits.NoIndex, spillBytes);
                    spillBytes = checked(spillBytes + bytes);
                }
            }
            SpillBytes = HostAbi.Align(spillBytes, Limits.StackAlignment);
            UsedGeneral = usedGeneral;
            UsedVector = usedVector;

            void Clique(HashSet<int> live)
            {
                foreach (int a in live)
                    foreach (int b in live)
                        if (a < b) Conflict(a, b);
            }
            void Conflict(int a, int b)
            {
                if (a == b || IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
                interference[a].Add(b);
                interference[b].Add(a);
            }
        }

        private static bool IsVector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;

        private static HashSet<int>[] Sets(int count)
        {
            var sets = new HashSet<int>[count];
            for (int i = 0; i < count; i++) sets[i] = [];
            return sets;
        }

        private static void Add(Value value, HashSet<int> live)
        {
            if (!value.IsNone) live.Add(value.Id);
        }

        private static void InstructionExitUses(IrRegion region,
            IrInstruction instruction, HashSet<int> live)
        {
            if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                ExitUses(region.Exits[instruction.Auxiliary], live);
            if (instruction.Op == IrOp.Service)
            {
                ServiceCallSite call = region.Calls[instruction.Auxiliary];
                foreach (Value argument in call.Arguments) Add(argument, live);
                ExitUses(region.Exits[call.FaultExitMap], live);
            }
            if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                ExitUses(region.Exits[(int)instruction.Immediate], live);
        }

        private static void TerminalUses(IrRegion region, Terminal end, HashSet<int> live)
        {
            if (end.Kind == TerminalKind.Branch) Add(end.Condition, live);
            if (end.Kind == TerminalKind.Exit) ExitUses(region.Exits[end.ExitMap], live);
        }

        private static void AfterExitUses(IrRegion region, IrInstruction instruction, HashSet<int> live)
        {
            if (instruction.Op == IrOp.Service)
            {
                ServiceCallSite call = region.Calls[instruction.Auxiliary];
                ExitUses(region.Exits[call.FaultExitMap], live);
                ExitUses(region.Exits[call.SuccessExitMap], live);
            }
            if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
            {
                ExitUses(region.Exits[(int)instruction.Immediate], live);
                ExitUses(region.Exits[(int)instruction.High], live);
            }
        }

        private static void ExitUses(ExitMap map, HashSet<int> live)
        {
            foreach (StateBinding binding in map.Bindings) Add(binding.Value, live);
            foreach (LocationBinding binding in map.LocationValues) Add(binding.Value, live);
        }

        private static int[] ValidatePool(ReadOnlySpan<int> pool, ulong reserved)
        {
            ulong seen = reserved;
            foreach (int register in pool)
            {
                if ((uint)register >= Limits.AddressBits ||
                    (seen & (1UL << register)) != 0)
                    throw Errors.Create(ErrorCode.Layout);
                seen |= 1UL << register;
            }
            return pool.ToArray();
        }
    }
    internal readonly record struct SavedRegister(bool Vector, int Register, int Offset);

    internal sealed class CallPreservation
    {
        private readonly Dictionary<(int Block, int Instruction), SavedRegister[]> _calls = [];
        internal int CopyScratchOffset { get; }
        internal int MemoryBufferOffset { get; }
        internal int SpillBytes { get; }
        internal ReadOnlySpan<SavedRegister> At(int block, int instruction)
            => _calls.TryGetValue((block, instruction), out SavedRegister[]? registers)
                ? registers : ReadOnlySpan<SavedRegister>.Empty;

        internal CallPreservation(IrRegion region, RegisterAllocation allocation, HostAbi abi)
        {
            CopyScratchOffset = HostAbi.Align(allocation.SpillBytes, Limits.CopyScratchBytes);
            MemoryBufferOffset = checked(CopyScratchOffset + Limits.CopyScratchBytes);
            int offset = checked(MemoryBufferOffset + Limits.CopyScratchBytes);
            var slots = new Dictionary<(bool Vector, int Register), int>();
            for (int b = 0; b < region.Blocks.Length; b++)
                for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                {
                    if (region.Blocks[b].Instructions[i].Op is not
                        (IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)) continue;
                    var saved = new List<SavedRegister>();
                    var seen = new HashSet<(bool Vector, int Register)>();
                    foreach (Value value in allocation.CallLive(b, i))
                    {
                        ValueLocation location = allocation[value];
                        if (location.IsSpilled) continue;
                        bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
                        ulong mask = vector ? abi.VectorSaveMask : abi.GeneralSaveMask;
                        if ((mask & (1UL << location.Register)) != 0 &&
                            (!vector || abi.PreservedVectorBytes >= Bytes(value.Type))) continue;
                        var key = (vector, location.Register);
                        if (!seen.Add(key)) continue;
                        if (!slots.TryGetValue(key, out int slot))
                        {
                            int bytes = vector ? Limits.CopyScratchBytes : abi.PointerBytes;
                            offset = HostAbi.Align(offset, bytes);
                            slot = offset;
                            offset = checked(offset + bytes);
                            slots.Add(key, slot);
                        }
                        saved.Add(new(vector, location.Register, slot));
                    }
                    if (saved.Count != 0) _calls.Add((b, i), saved.ToArray());
                }
            SpillBytes = HostAbi.Align(offset, Limits.StorageAlignmentBytes);
        }
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Moves.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CopyRequest(Value Source, Value Destination);
    internal readonly record struct PhysicalCopy(DataType Type, Value Constant,
        ValueLocation Source, ValueLocation Destination);

    internal static class ParallelCopies
    {
        private sealed class PendingCopy(DataType type, Value constant,
            ValueLocation source, ValueLocation destination)
        {
            internal readonly DataType Type = type;
            internal readonly Value Constant = constant;
            internal ValueLocation Source = source;
            internal readonly ValueLocation Destination = destination;
            internal PhysicalCopy Emit() => new(Type, Constant, Source, Destination);
        }

        internal static PhysicalCopy[] Schedule(ReadOnlySpan<CopyRequest> requests,
            RegisterAllocation allocation, Func<Value, bool> isConstant, int scratchOffset)
        {
            ArgumentNullException.ThrowIfNull(isConstant);
            if (scratchOffset < allocation.SpillBytes ||
                scratchOffset % Limits.CopyScratchBytes != 0)
                throw Errors.Create(ErrorCode.Layout);
            var pending = new List<PendingCopy>(requests.Length);
            foreach (CopyRequest request in requests)
            {
                if (request.Source.IsNone || request.Destination.IsNone ||
                    request.Source.Type != request.Destination.Type || isConstant(request.Destination))
                    throw Errors.Create(ErrorCode.Graph);
                Value constant = isConstant(request.Source) ? request.Source : Value.None;
                ValueLocation source = constant.IsNone ? allocation[request.Source] : default;
                ValueLocation destination = allocation[request.Destination];
                if (constant.IsNone && Same(source, request.Source.Type, destination, request.Destination.Type))
                    continue;
                foreach (PendingCopy other in pending)
                    if (Aliases(destination, request.Destination.Type, other.Destination, other.Type))
                        throw Errors.Create(ErrorCode.Layout);
                pending.Add(new(request.Source.Type, constant, source, destination));
            }
            return Solve(pending, scratchOffset);
        }

        internal static PhysicalCopy[] SchedulePhysical(ReadOnlySpan<PhysicalCopy> copies, int scratchOffset)
        {
            if (scratchOffset < 0 || scratchOffset % Limits.CopyScratchBytes != 0)
                throw Errors.Create(ErrorCode.Layout);
            var pending = new List<PendingCopy>(copies.Length);
            foreach (PhysicalCopy copy in copies)
            {
                if (copy.Constant.IsNone && Same(copy.Source, copy.Type, copy.Destination, copy.Type)) continue;
                foreach (PendingCopy other in pending)
                    if (Aliases(copy.Destination, copy.Type, other.Destination, other.Type))
                        throw Errors.Create(ErrorCode.Layout);
                pending.Add(new(copy.Type, copy.Constant, copy.Source, copy.Destination));
            }
            return Solve(pending, scratchOffset);
        }

        private static PhysicalCopy[] Solve(List<PendingCopy> pending, int scratchOffset)
        {
            var result = new List<PhysicalCopy>(pending.Count);
            var temporary = new ValueLocation(Limits.NoIndex, scratchOffset);
            while (pending.Count != 0)
            {
                bool emitted = false;
                for (int i = 0; i < pending.Count; i++)
                {
                    PendingCopy copy = pending[i];
                    bool needed = false;
                    for (int j = 0; j < pending.Count; j++)
                    {
                        PendingCopy reader = pending[j];
                        if (reader.Constant.IsNone &&
                            Aliases(copy.Destination, copy.Type, reader.Source, reader.Type))
                        {
                            needed = true;
                            break;
                        }
                    }
                    if (needed) continue;
                    result.Add(copy.Emit());
                    pending.RemoveAt(i);
                    emitted = true;
                    break;
                }
                if (emitted) continue;
                PendingCopy cycle = pending[0];
                if (!cycle.Constant.IsNone) throw Errors.Create(ErrorCode.Graph);
                result.Add(new(cycle.Type, Value.None, cycle.Source, temporary));
                ValueLocation saved = cycle.Source;
                foreach (PendingCopy reader in pending)
                    if (reader.Constant.IsNone && Same(reader.Source, reader.Type, saved, cycle.Type))
                        reader.Source = temporary;
            }
            return result.ToArray();
        }

        internal static CopyRequest[] PhiEdge(IrRegion region, int predecessor, int successor)
        {
            if ((uint)predecessor >= (uint)region.Blocks.Length ||
                (uint)successor >= (uint)region.Blocks.Length)
                throw Errors.Create(ErrorCode.Graph);
            var copies = new List<CopyRequest>();
            foreach (Phi phi in region.Blocks[successor].Phis)
            {
                bool found = false;
                foreach (PhiInput input in phi.Inputs)
                    if (input.Predecessor == predecessor)
                    {
                        if (found) throw Errors.Create(ErrorCode.Graph);
                        copies.Add(new(input.Value, phi.Result));
                        found = true;
                    }
                if (!found) throw Errors.Create(ErrorCode.Graph);
            }
            return copies.ToArray();
        }

        private static bool Same(ValueLocation a, DataType aType, ValueLocation b, DataType bType)
            => a.IsSpilled == b.IsSpilled && (a.IsSpilled
                ? a.SpillOffset == b.SpillOffset && Bytes(aType) == Bytes(bType)
                : a.Register == b.Register && Vector(aType) == Vector(bType));
        private static bool Aliases(ValueLocation a, DataType aType, ValueLocation b, DataType bType)
        {
            if (a.IsSpilled != b.IsSpilled) return false;
            if (!a.IsSpilled) return a.Register == b.Register && Vector(aType) == Vector(bType);
            return a.SpillOffset < (long)b.SpillOffset + Bytes(bType) &&
                b.SpillOffset < (long)a.SpillOffset + Bytes(aType);
        }
        private static bool Vector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;
    }
}
```

Les services mémoire reçoivent une adresse invitée I64. Une lecture scalaire
renvoie I32 pour 1/2/4 octets, I64 pour 8 octets, ou le type F32/F64 demandé.
Une écriture scalaire reçoit ce même type en second argument. Le résultat est
la valeur logique de l’accès du bus : le chemin lent ne la réinverse pas.
Pour V128, le second argument est l’adresse du tampon de 16 octets, dans l’ordre
binaire de l’IR ; le service ne conserve pas cette adresse après son retour.
Le pointeur `NativeContext*` initial est ajouté par l’ABI, séparément des
paramètres déclarés. `Immediate` identifie l’état avant accès, `High` l’état
après accès ; ce dernier conserve le résultat et la continuation appropriée.

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Budget.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class RegionBudgetPlan
    {
        private readonly int[] _offsets;
        private readonly ulong[] _credits;
        internal ulong At(int block, int instruction) => _credits[checked(_offsets[block] + instruction)];

        internal RegionBudgetPlan(IrRegion region)
        {
            _offsets = new int[region.Blocks.Length];
            int count = 0;
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                _offsets[b] = count;
                count = checked(count + region.Blocks[b].Instructions.Length + 1);
            }
            var guards = new bool[count];
            var instructions = new IrInstruction?[count];
            var edges = new List<int>[count];
            var incoming = new int[count];
            _credits = new ulong[count];
            Array.Fill(_credits, ulong.MaxValue);
            for (int i = 0; i < count; i++) edges[i] = [];
            int guardCount = 0;
            for (int b = 0; b < region.Blocks.Length; b++)
                for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                {
                    IrInstruction instruction = region.Blocks[b].Instructions[i];
                    int node = _offsets[b] + i;
                    instructions[node] = instruction;
                    if (instruction.Op == IrOp.BudgetGuard)
                    {
                        if (instruction.Immediate > long.MaxValue) throw Errors.Create(ErrorCode.Graph);
                        guards[node] = true;
                        guardCount++;
                        _credits[node + 1] = instruction.Immediate;
                    }
                }
            _credits[_offsets[region.Entry]] = 0;
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                for (int i = 0; i < block.Instructions.Length; i++)
                    Edge(_offsets[b] + i, _offsets[b] + i + 1);
                int terminal = _offsets[b] + block.Instructions.Length;
                if (block.Terminal.Kind != TerminalKind.Exit)
                    Edge(terminal, _offsets[block.Terminal.Taken]);
                if (block.Terminal.Kind == TerminalKind.Branch)
                    Edge(terminal, _offsets[block.Terminal.NotTaken]);
            }
            var work = new Queue<int>();
            for (int i = 0; i < count; i++)
                if (!guards[i] && incoming[i] == 0) work.Enqueue(i);
            int visited = 0;
            while (work.TryDequeue(out int node))
            {
                visited++;
                ulong credit = _credits[node];
                if (credit == ulong.MaxValue) throw Errors.Create(ErrorCode.Graph);
                if (instructions[node] is { Op: IrOp.ChargeCycles } charge)
                {
                    if (charge.Immediate > credit) throw Errors.Create(ErrorCode.Graph);
                    credit -= charge.Immediate;
                }
                foreach (int target in edges[node])
                {
                    _credits[target] = Math.Min(_credits[target], credit);
                    if (--incoming[target] == 0) work.Enqueue(target);
                }
            }
            if (visited != count - guardCount) throw Errors.Create(ErrorCode.Graph);

            void Edge(int source, int target)
            {
                if (guards[source] || guards[target] || edges[source].Contains(target)) return;
                edges[source].Add(target);
                incoming[target] = checked(incoming[target] + 1);
            }
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class RegionOptimizer
    {
        private readonly record struct Fact(bool Known, ulong Low, ulong High);
        private readonly record struct Definition(bool Valid, int Block, int Position,
            bool Phi, bool Removable);

        private readonly record struct Expression(IrOp Op, DataType Type,
            Value A, Value B, Value C, ulong Immediate, ulong High, int Auxiliary);

        private static IrRegion ForwardLocals(IrRegion source)
        {
            var aliases = new Value[source.Types.Length];
            for (int i = 0; i < aliases.Length; i++) aliases[i] = new(i, source.Types[i]);
            var rewritten = new IrInstruction[source.Blocks.Length][];
            var removed = new bool[source.Blocks.Length][];
            for (int b = 0; b < source.Blocks.Length; b++)
            {
                IrBlock block = source.Blocks[b];
                IrInstruction[] instructions = block.Instructions.ToArray();
                var dropped = new bool[instructions.Length];
                var state = new Value[source.Fields.Length];
                Array.Fill(state, Value.None);
                var stores = new int[source.Fields.Length];
                Array.Fill(stores, Limits.NoIndex);
                var expressions = new Dictionary<Expression, Value>();
                for (int i = 0; i < instructions.Length; i++)
                {
                    IrInstruction instruction = instructions[i];
                    instruction = instruction with
                    { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) };
                    if (instruction.Op == IrOp.LoadState)
                    {
                        int field = instruction.Auxiliary;
                        if (!state[field].IsNone) Alias(state[field]);
                        else
                        {
                            Observe(field);
                            state[field] = instruction.Result;
                        }
                    }
                    else if (instruction.Op == IrOp.StoreState)
                    {
                        int field = instruction.Auxiliary;
                        if (stores[field] >= 0) dropped[stores[field]] = true;
                        Invalidate(field);
                        state[field] = instruction.A; stores[field] = i;
                    }
                    else if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Array.Fill(state, Value.None); Array.Fill(stores, Limits.NoIndex);
                    }
                    else if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                    {
                        // A conditional exit may expose physical state omitted from its explicit map.
                        Array.Fill(stores, Limits.NoIndex);
                    }
                    else if (instruction.Op == IrOp.Copy)
                        Alias(instruction.A);
                    else if (!instruction.Result.IsNone && CanReuseValue(instruction.Op))
                    {
                        Value first = instruction.A, second = instruction.B;
                        if (Commutative(instruction.Op) && first.Id > second.Id) (first, second) = (second, first);
                        var key = new Expression(instruction.Op, instruction.Result.Type,
                            first, second, instruction.C, instruction.Immediate, instruction.High, instruction.Auxiliary);
                        if (expressions.TryGetValue(key, out Value previous)) Alias(Resolve(previous));
                        else expressions.Add(key, instruction.Result);
                    }
                    instructions[i] = instruction;

                    void Alias(Value previous)
                    {
                        previous = Resolve(previous);
                        if (previous.Type != instruction.Result.Type) throw Errors.Create(ErrorCode.Graph);
                        aliases[instruction.Result.Id] = previous;
                        instruction = new IrInstruction(IrOp.Copy, instruction.Result,
                            previous, Value.None, Value.None);
                    }
                }
                rewritten[b] = instructions; removed[b] = dropped;

                void Observe(int field)
                {
                    StateField observed = source.Fields[field];
                    for (int f = 0; f < stores.Length; f++)
                        if (Overlap(observed, source.Fields[f])) stores[f] = Limits.NoIndex;
                }
                void Invalidate(int field)
                {
                    StateField written = source.Fields[field];
                    for (int f = 0; f < state.Length; f++)
                        if (Overlap(written, source.Fields[f]))
                        { state[f] = Value.None; stores[f] = Limits.NoIndex; }
                }
            }
            var blocks = new IrBlock[source.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = source.Blocks[b];
                var phis = new Phi[block.Phis.Length];
                for (int i = 0; i < phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    PhiInput[] inputs = phi.Inputs.ToArray();
                    for (int j = 0; j < inputs.Length; j++) inputs[j] = inputs[j] with { Value = Resolve(inputs[j].Value) };
                    phis[i] = new(phi.Result, inputs);
                }
                var instructions = new List<IrInstruction>(rewritten[b].Length);
                for (int i = 0; i < rewritten[b].Length; i++)
                {
                    if (removed[b][i]) continue;
                    IrInstruction instruction = rewritten[b][i];
                    instructions.Add(instruction with
                    { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) });
                }
                blocks[b] = new(block.Id, phis, instructions.ToArray(),
                    block.Terminal with { Condition = Resolve(block.Terminal.Condition) });
            }
            var exits = new ExitMap[source.Exits.Length];
            for (int i = 0; i < exits.Length; i++)
            {
                ExitMap map = source.Exits[i];
                StateBinding[] fields = map.Bindings.ToArray();
                LocationBinding[] locations = map.LocationValues.ToArray();
                for (int j = 0; j < fields.Length; j++) fields[j] = fields[j] with { Value = Resolve(fields[j].Value) };
                for (int j = 0; j < locations.Length; j++) locations[j] = locations[j] with { Value = Resolve(locations[j].Value) };
                exits[i] = new(map.Location, fields, map.EffectCommitted, locations);
            }
            var calls = new ServiceCallSite[source.Calls.Length];
            for (int i = 0; i < calls.Length; i++)
            {
                ServiceCallSite site = source.Calls[i];
                Value[] arguments = site.Arguments.ToArray();
                for (int j = 0; j < arguments.Length; j++) arguments[j] = Resolve(arguments[j]);
                calls[i] = new(site.Service, arguments, site.FaultExitMap, site.SuccessExitMap);
            }
            return new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, exits, source.Dependencies, calls);

            Value Resolve(Value value)
            {
                if (value.IsNone) return value;
                while (aliases[value.Id] != value) value = aliases[value.Id];
                return value;
            }
        }
        private static bool Overlap(StateField first, StateField second)
            => first.Offset < (long)second.Offset + Bytes(second.Type) &&
                second.Offset < (long)first.Offset + Bytes(first.Type);
        private static bool Commutative(IrOp operation)
            => operation is IrOp.Add or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Equal or IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;
        private static bool CanReuseValue(IrOp operation)
            => operation is IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Not or IrOp.Negate or IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic
                or IrOp.RotateRight or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select
                or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate
                or IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;

        internal static IrRegion Optimize(IrRegion source)
        {
            var flow = new ControlFlow(source);
            flow.VerifyValues(source);
            source = ForwardLocals(source);
            var facts = new Fact[source.Types.Length];
            bool changed;
            do
            {
                changed = false;
                foreach (IrBlock block in source.Blocks)
                {
                    foreach (Phi phi in block.Phis)
                    {
                        if (facts[phi.Result.Id].Known || phi.Inputs.IsEmpty) continue;
                        Fact candidate = facts[phi.Inputs[0].Value.Id];
                        if (!candidate.Known) continue;
                        bool equal = true;
                        foreach (PhiInput input in phi.Inputs)
                            equal &= facts[input.Value.Id] == candidate;
                        if (!equal) continue;
                        facts[phi.Result.Id] = candidate;
                        changed = true;
                    }
                    foreach (IrInstruction instruction in block.Instructions)
                    {
                        if (instruction.Result.IsNone || facts[instruction.Result.Id].Known) continue;
                        if (!Fold(instruction, facts, out Fact result)) continue;
                        facts[instruction.Result.Id] = result;
                        changed = true;
                    }
                }
            } while (changed);

            var blocks = new IrBlock[source.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = source.Blocks[b];
                var phis = new List<Phi>();
                var instructions = new List<IrInstruction>();
                foreach (Phi phi in block.Phis)
                {
                    Fact fact = facts[phi.Result.Id];
                    if (fact.Known) instructions.Add(Constant(phi.Result, fact));
                    else phis.Add(phi);
                }
                foreach (IrInstruction instruction in block.Instructions)
                    instructions.Add(!instruction.Result.IsNone && facts[instruction.Result.Id].Known
                        ? Constant(instruction.Result, facts[instruction.Result.Id]) : instruction);
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), block.Terminal);
            }
            var folded = Rebuild(source, blocks);
            IrRegion resultRegion = RemoveDeadValues(folded);
            new ControlFlow(resultRegion).VerifyValues(resultRegion);
            return resultRegion;
        }

        private static IrInstruction Constant(Value result, Fact fact)
            => new(IrOp.Constant, result, Value.None, Value.None, Value.None, fact.Low, fact.High);

        private static bool Fold(IrInstruction instruction, Fact[] facts, out Fact result)
        {
            result = default;
            if (instruction.Op == IrOp.Constant)
            {
                result = new(true, instruction.Immediate, instruction.High);
                return true;
            }
            Fact a = instruction.A.IsNone ? default : facts[instruction.A.Id];
            Fact b = instruction.B.IsNone ? default : facts[instruction.B.Id];
            Fact c = instruction.C.IsNone ? default : facts[instruction.C.Id];
            if (!a.Known) return false;
            if (instruction.Op == IrOp.Copy)
            {
                result = a;
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                result = a.Low != 0 ? b : c;
                return result.Known;
            }
            int bits = IntegerBits(instruction.Result.Type);
            if (bits == 0) return false;
            ulong mask = Mask(bits);
            int inputBits = IntegerBits(instruction.A.Type);
            if (inputBits == 0) return false;
            ulong x = a.Low & Mask(inputBits);
            ulong y = b.Low;
            ulong value;
            switch (instruction.Op)
            {
                case IrOp.Not: value = ~x; break;
                case IrOp.Negate: value = unchecked(0UL - x); break;
                case IrOp.ZeroExtend:
                case IrOp.Truncate: value = x; break;
                case IrOp.SignExtend: value = unchecked((ulong)Signed(x, inputBits)); break;
                default:
                    if (!b.Known) return false;
                    y &= Mask(IntegerBits(instruction.B.Type));
                    int count = (int)(y & (uint)(inputBits - 1));
                    switch (instruction.Op)
                    {
                        case IrOp.Add: value = unchecked(x + y); break;
                        case IrOp.Subtract: value = unchecked(x - y); break;
                        case IrOp.Multiply: value = unchecked(x * y); break;
                        case IrOp.And: value = x & y; break;
                        case IrOp.Or: value = x | y; break;
                        case IrOp.Xor: value = x ^ y; break;
                        case IrOp.ShiftLeft: value = x << count; break;
                        case IrOp.ShiftRight: value = x >> count; break;
                        case IrOp.ShiftArithmetic: value = unchecked((ulong)(Signed(x, inputBits) >> count)); break;
                        case IrOp.RotateRight:
                            value = count == 0 ? x : (x >> count) | (x << (inputBits - count));
                            break;
                        case IrOp.Equal: value = x == y ? 1UL : 0; break;
                        case IrOp.LessUnsigned: value = x < y ? 1UL : 0; break;
                        case IrOp.LessSigned: value = Signed(x, inputBits) < Signed(y, inputBits) ? 1UL : 0; break;
                        default: return false;
                    }
                    break;
            }
            result = new(true, value & mask, 0);
            return true;
        }

        private static IrRegion RemoveDeadValues(IrRegion region)
        {
            int count = region.Types.Length;
            var uses = new int[count];
            var definitions = new Definition[count];
            var keepInstructions = new bool[region.Blocks.Length][];
            var keepPhis = new bool[region.Blocks.Length][];
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                keepInstructions[b] = new bool[block.Instructions.Length];
                keepPhis[b] = new bool[block.Phis.Length];
                Array.Fill(keepInstructions[b], true);
                Array.Fill(keepPhis[b], true);
                for (int i = 0; i < block.Phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    definitions[phi.Result.Id] = new(true, b, i, true, true);
                    foreach (PhiInput input in phi.Inputs) Use(input.Value);
                }
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (!instruction.Result.IsNone)
                        definitions[instruction.Result.Id] = new(true, b, i, false, Pure(instruction.Op));
                    Use(instruction.A); Use(instruction.B); Use(instruction.C);
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard) Exit(instruction.Auxiliary);
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Exit((int)instruction.Immediate);
                        Exit((int)instruction.High);
                    }
                    if (instruction.Op == IrOp.Service)
                    {
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument);
                        Exit(call.FaultExitMap);
                        Exit(call.SuccessExitMap);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Use(block.Terminal.Condition);
                if (block.Terminal.Kind == TerminalKind.Exit) Exit(block.Terminal.ExitMap);
            }
            var work = new Queue<int>();
            for (int i = 0; i < count; i++)
                if (definitions[i].Valid && definitions[i].Removable && uses[i] == 0) work.Enqueue(i);
            while (work.TryDequeue(out int value))
            {
                Definition definition = definitions[value];
                if (definition.Phi)
                {
                    if (!keepPhis[definition.Block][definition.Position]) continue;
                    keepPhis[definition.Block][definition.Position] = false;
                    foreach (PhiInput input in region.Blocks[definition.Block].Phis[definition.Position].Inputs)
                        Drop(input.Value);
                }
                else
                {
                    if (!keepInstructions[definition.Block][definition.Position]) continue;
                    keepInstructions[definition.Block][definition.Position] = false;
                    IrInstruction instruction = region.Blocks[definition.Block].Instructions[definition.Position];
                    Drop(instruction.A); Drop(instruction.B); Drop(instruction.C);
                }
            }
            var blocks = new IrBlock[region.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                var phis = new List<Phi>();
                var instructions = new List<IrInstruction>();
                for (int i = 0; i < block.Phis.Length; i++)
                    if (keepPhis[b][i]) phis.Add(block.Phis[i]);
                for (int i = 0; i < block.Instructions.Length; i++)
                    if (keepInstructions[b][i]) instructions.Add(block.Instructions[i]);
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), block.Terminal);
            }
            return Rebuild(region, blocks);

            void Use(Value value)
            {
                if (!value.IsNone) uses[value.Id] = checked(uses[value.Id] + 1);
            }
            void Exit(int index)
            {
                foreach (StateBinding binding in region.Exits[index].Bindings) Use(binding.Value);
                foreach (LocationBinding binding in region.Exits[index].LocationValues) Use(binding.Value);
            }
            void Drop(Value value)
            {
                if (value.IsNone) return;
                int id = value.Id;
                if (--uses[id] == 0 && definitions[id].Valid && definitions[id].Removable)
                    work.Enqueue(id);
            }
        }

        private static bool Pure(IrOp operation) => operation is
            IrOp.Constant or IrOp.Copy or IrOp.Add or IrOp.Subtract or IrOp.Multiply or
            IrOp.And or IrOp.Or or IrOp.Xor or IrOp.Not or IrOp.Negate or
            IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight or
            IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select or
            IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.LoadState or
            IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;

        private static int IntegerBits(DataType type) => type switch
        {
            DataType.I8 => sizeof(byte) * Limits.ByteBits,
            DataType.I16 => sizeof(ushort) * Limits.ByteBits,
            DataType.I32 => sizeof(uint) * Limits.ByteBits,
            DataType.I64 => sizeof(ulong) * Limits.ByteBits,
            _ => 0
        };
        private static ulong Mask(int bits)
            => bits == Limits.AddressBits ? ulong.MaxValue : (1UL << bits) - 1;
        private static long Signed(ulong value, int bits)
            => unchecked((long)(value << (Limits.AddressBits - bits))) >> (Limits.AddressBits - bits);
        private static IrRegion Rebuild(IrRegion source, IrBlock[] blocks)
            => new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls);
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX86Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X86)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(false);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.X86StackRegister;
        int frame = Limits.X86FrameRegister;
        assembler.Push(frame);
        actions.Add(new(code.Position, FrameActionKind.PushGeneral, frame, sizeof(uint), 0));
        assembler.Move(frame, stack, false);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, frame, 0, 0));
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral, register, sizeof(uint), 0));
        }
        // Keep a conventional EBP chain and align independently of the caller.
        assembler.ArithmeticImmediate(IrOp.And, stack, -Limits.StackAlignment, false);
        if (layout.OutgoingBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, layout.OutgoingBytes, false);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, layout.OutgoingBytes, 0));
        }
        int prologueBytes = code.Position;
        assembler.Load(layout.Context, frame, checked(sizeof(uint) * 2), sizeof(uint), false, false);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(uint), false, false);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(uint), false, false);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        int saved = 0;
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            saved = checked(saved + sizeof(uint));
            assembler.Load(register, frame, -saved, sizeof(uint), false, false);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreGeneral, register, sizeof(uint), 0));
        }
        assembler.Move(stack, frame, false);
        epilogueActions.Add(new(code.Position, FrameActionKind.SetStackFromFrame,
            stack, 0, checked(sizeof(uint) * 2)));
        assembler.Pop(frame);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, frame, sizeof(uint), 0));
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(saved + sizeof(uint) + Limits.StackAlignment - 1 + layout.OutgoingBytes),
            actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }
    internal sealed class X86WideEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly Func<Value, int, int> _read32;
        private readonly Action<Value, int> _write32;
        private readonly int _temporary;
        private readonly Dictionary<int, ulong> _constants = [];
        private readonly Dictionary<ulong, int> _literals = [];

        internal X86WideEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler,
            Func<Value, int, int> read32, Action<Value, int> write32, int temporary)
        {
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _read32 = read32; _write32 = write32; _temporary = temporary;
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant && instruction.Result.Type == DataType.I64)
                        _constants.Add(instruction.Result.Id, instruction.Immediate);
        }
        internal void Constant(ulong value, int vector)
        {
            if (!_literals.TryGetValue(value, out int label))
            { label = _assembler.Code.Label(); _literals.Add(value, label); }
            _assembler.SseLiteral(DataType.F64, vector, label);
        }
        internal void Read(Value value, int vector)
        {
            if (value.Type != DataType.I64) throw Errors.Create(ErrorCode.Graph);
            if (_constants.TryGetValue(value.Id, out ulong constant)) { Constant(constant, vector); return; }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.SseMemory(DataType.F64, true, vector, _layout.Spills, location.SpillOffset);
        }
        internal void Write(Value value, int vector)
        {
            ValueLocation location = _allocation[value];
            if (value.Type != DataType.I64 || !location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.SseMemory(DataType.F64, false, vector, _layout.Spills, location.SpillOffset);
        }
        internal void Part(Value value, bool high, int register)
        {
            if (value.Type != DataType.I64) throw Errors.Create(ErrorCode.Graph);
            if (_constants.TryGetValue(value.Id, out ulong constant))
                _assembler.MoveImmediate(register, high ? constant >> PackedEncoding.Low32Bits : (uint)constant, false);
            else
            {
                ValueLocation location = _allocation[value];
                if (!location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
                _assembler.Load(register, _layout.Spills,
                    checked(location.SpillOffset + (high ? sizeof(uint) : 0)), sizeof(uint), false, false);
            }
        }
        internal void Test(Value value)
        {
            Part(value, false, IntelRegisters.Accumulator); Part(value, true, IntelRegisters.Count);
            _assembler.Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
        }
        internal void Copy(PhysicalCopy copy)
        {
            if (copy.Type != DataType.I64 || !copy.Destination.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            if (!copy.Constant.IsNone) Read(copy.Constant, 0);
            else
            {
                if (!copy.Source.IsSpilled) throw Errors.Create(ErrorCode.Layout);
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Spills, copy.Source.SpillOffset);
            }
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, copy.Destination.SpillOffset);
        }
        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState && instruction.A.Type == DataType.I64)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                Read(instruction.A, 0);
                _assembler.SseMemory(DataType.F64, false, 0, _layout.State, field.Offset);
                return true;
            }
            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned && instruction.A.Type == DataType.I64)
            { Compare(instruction); return true; }
            if (instruction.Op == IrOp.Truncate && instruction.A.Type == DataType.I64 && instruction.Result.Type != DataType.I64)
            { Part(instruction.A, false, IntelRegisters.Accumulator); _write32(instruction.Result, IntelRegisters.Accumulator); return true; }
            if (instruction.Result.IsNone || instruction.Result.Type != DataType.I64) return false;
            switch (instruction.Op)
            {
                case IrOp.Constant: return true;
                case IrOp.Copy: case IrOp.Truncate:
                    Read(instruction.A, 0); Write(instruction.Result, 0); return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.SseMemory(DataType.F64, true, 0, _layout.State, field.Offset);
                    Write(instruction.Result, 0); return true;
                case IrOp.ZeroExtend: case IrOp.SignExtend:
                    if (instruction.A.Type == DataType.I64)
                    { Read(instruction.A, 0); Write(instruction.Result, 0); return true; }
                    int source = _read32(instruction.A, IntelRegisters.Accumulator);
                    if (source != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, source, false);
                    if (instruction.Op == IrOp.SignExtend && Bytes(instruction.A.Type) < sizeof(uint))
                        _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                            Bytes(instruction.A.Type), true, false);
                    ValueLocation target = _allocation[instruction.Result];
                    _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, target.SpillOffset, sizeof(uint));
                    if (instruction.Op == IrOp.SignExtend)
                        _assembler.ShiftImmediate(IrOp.ShiftArithmetic, IntelRegisters.Accumulator,
                            PackedEncoding.Low32Bits - 1, false);
                    else _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                    _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, target.SpillOffset + sizeof(uint), sizeof(uint));
                    return true;
                case IrOp.Select:
                    if (instruction.A.Type == DataType.I64) Test(instruction.A);
                    else
                    {
                        int condition = _read32(instruction.A, IntelRegisters.Accumulator);
                        _assembler.Test(condition, condition, false);
                    }
                    int otherwise = _assembler.Code.Label(), done = _assembler.Code.Label();
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Read(instruction.B, 0); _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise); Read(instruction.C, 0);
                    _assembler.Code.Bind(done); Write(instruction.Result, 0); return true;
                case IrOp.Not:
                    Read(instruction.A, 0); Constant(ulong.MaxValue, 1);
                    _assembler.PackedRegister(PackedEncoding.Xor, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Negate:
                    Read(instruction.A, 1); _assembler.PackedRegister(PackedEncoding.Xor, 0, 0);
                    _assembler.PackedRegister(PackedEncoding.Subtract64, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Add: case IrOp.Subtract: case IrOp.And: case IrOp.Or: case IrOp.Xor:
                    Read(instruction.A, 0); Read(instruction.B, 1);
                    _assembler.PackedRegister(instruction.Op switch
                    {
                        IrOp.Add => PackedEncoding.Add64, IrOp.Subtract => PackedEncoding.Subtract64,
                        IrOp.And => PackedEncoding.And, IrOp.Or => PackedEncoding.Or, IrOp.Xor => PackedEncoding.Xor,
                        _ => throw Errors.Create(ErrorCode.Graph)
                    }, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Multiply:
                    Multiply(instruction); Write(instruction.Result, 0); return true;
                case IrOp.ShiftLeft: case IrOp.ShiftRight: case IrOp.ShiftArithmetic: case IrOp.RotateRight:
                    Shift(instruction); Write(instruction.Result, 0); return true;
                default: return false;
            }
        }
        private void Compare(IrInstruction instruction)
        {
            int different = _assembler.Code.Label(), done = _assembler.Code.Label();
            Part(instruction.A, true, IntelRegisters.Accumulator); Part(instruction.B, true, IntelRegisters.Count);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
            Part(instruction.A, false, IntelRegisters.Accumulator); Part(instruction.B, false, IntelRegisters.Count);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.SetCondition(instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition : IntelEncoding.BelowCondition,
                IntelRegisters.Accumulator);
            _assembler.Jump(done);
            _assembler.Code.Bind(different);
            _assembler.SetCondition(instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition
                : instruction.Op == IrOp.LessSigned ? IntelEncoding.LessCondition : IntelEncoding.BelowCondition,
                IntelRegisters.Accumulator);
            _assembler.Code.Bind(done);
            _write32(instruction.Result, IntelRegisters.Accumulator);
        }
        private void Multiply(IrInstruction instruction)
        {
            Read(instruction.A, 0); Read(instruction.B, 1);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 1, PackedEncoding.Low32Bits);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 1, 0);
            _assembler.SseMemory(DataType.F64, false, 1, _layout.Spills, _temporary);
            Read(instruction.A, 0);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, PackedEncoding.Low32Bits);
            Read(instruction.B, 1);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Add64, 0, _layout.Spills, _temporary);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup, 0, PackedEncoding.Low32Bits);
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, _temporary);
            Read(instruction.A, 0); Read(instruction.B, 1);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Add64, 0, _layout.Spills, _temporary);
        }
        private void Shift(IrInstruction instruction)
        {
            if (instruction.B.Type == DataType.I64) Part(instruction.B, false, IntelRegisters.Accumulator);
            else
            {
                int count = _read32(instruction.B, IntelRegisters.Accumulator);
                if (count != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, count, false);
            }
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, PackedEncoding.QuadwordCountMask, false);
            _assembler.VectorBits(true, 1, IntelRegisters.Accumulator, false);
            Read(instruction.A, 0);
            _assembler.PackedRegister(instruction.Op == IrOp.ShiftLeft
                ? PackedEncoding.ShiftLeft64 : PackedEncoding.ShiftRight64, 0, 1);
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight) return;
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, _temporary);
            Read(instruction.A, 0);
            if (instruction.Op == IrOp.ShiftArithmetic)
            {
                _assembler.PackedShift(PackedEncoding.ShiftDword, PackedEncoding.ArithmeticGroup,
                    0, PackedEncoding.Low32Bits - 1);
                _assembler.PackedShuffle(IntelEncoding.Operand16, 0, 0, PackedEncoding.BroadcastHighDword);
            }
            _assembler.Unary(IrOp.Negate, IntelRegisters.Accumulator, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, PackedEncoding.QuadwordBits, false);
            _assembler.VectorBits(true, 1, IntelRegisters.Accumulator, false);
            _assembler.PackedRegister(PackedEncoding.ShiftLeft64, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Or, 0, _layout.Spills, _temporary);
        }
        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Limits.CopyScratchBytes);
                _assembler.Code.Bind(literal.Value);
                _assembler.Code.UInt64(literal.Key); _assembler.Code.UInt64(0);
            }
        }
    }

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

    internal sealed class X86FloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        internal X86FloatingEmitter(IrRegion region, HostLayout layout, X86ValueEmitter values)
        {
            if ((values.Allocation.UsedVector & ((1UL << IntelEncoding.VectorScratch) |
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
        }

        internal int Read(Value value, int scratch)
        {
            if (!Vector(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_values.IsConstant(value, out ulong low, out ulong high))
            {
                var key = (value.Type, low, high);
                if (!_literals.TryGetValue(key, out int label))
                {
                    label = _assembler.Code.Label();
                    _literals.Add(key, label);
                }
                _assembler.SseLiteral(value.Type, scratch, label);
                return scratch;
            }
            ValueLocation location = _values.Allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.SseMemory(value.Type, true, scratch, _layout.Spills, location.SpillOffset);
            return scratch;
        }

        internal void Write(Value value, int source)
        {
            ValueLocation location = _values.Allocation[value];
            if (location.IsSpilled)
                _assembler.SseMemory(value.Type, false, source, _layout.Spills, location.SpillOffset);
            else if (location.Register != source) _assembler.SseMove(value.Type, location.Register, source);
        }

        internal void Copy(PhysicalCopy copy)
        {
            if (!Vector(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelEncoding.VectorScratch : copy.Destination.Register;
            if (!copy.Constant.IsNone) source = Read(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.SseMemory(copy.Type, true, scratch, _layout.Spills, copy.Source.SpillOffset);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.SseMemory(copy.Type, false, source, _layout.Spills, copy.Destination.SpillOffset);
            else if (copy.Destination.Register != source)
                _assembler.SseMove(copy.Type, copy.Destination.Register, source);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState && Vector(instruction.A.Type))
            {
                int source = Read(instruction.A, IntelEncoding.VectorScratch);
                _assembler.SseMemory(instruction.A.Type, false, source, _layout.State,
                    _region.Fields[instruction.Auxiliary].Offset);
                return true;
            }
            Value result = instruction.Result;
            if (result.IsNone || !Vector(result.Type)) return false;
            int destination = Target(result);
            switch (instruction.Op)
            {
                case IrOp.Constant: return true;
                case IrOp.Copy:
                    Write(result, Read(instruction.A, IntelEncoding.VectorScratch));
                    return true;
                case IrOp.LoadState:
                    _assembler.SseMemory(result.Type, true, destination, _layout.State,
                        _region.Fields[instruction.Auxiliary].Offset);
                    Write(result, destination);
                    return true;
                case IrOp.Select:
                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    int otherwise = _assembler.Code.Label();
                    int done = _assembler.Code.Label();
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Write(result, Read(instruction.B, IntelEncoding.VectorScratch));
                    _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise);
                    Write(result, Read(instruction.C, IntelEncoding.VectorScratch));
                    _assembler.Code.Bind(done);
                    return true;
                case IrOp.FloatSqrt:
                    int source = Read(instruction.A, IntelEncoding.VectorScratch);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, source);
                    Write(result, destination);
                    return true;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                    int left = Read(instruction.A, IntelEncoding.VectorScratch);
                    int right = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (destination == right && destination != left)
                        destination = IntelEncoding.VectorScratch;
                    if (destination != left) _assembler.SseMove(result.Type, destination, left);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, right);
                    Write(result, destination);
                    return true;
                default: return false;
            }
        }

        internal void LoadHost(Value result, int address, MemoryAccess access)
        {
            int target = Target(result);
            _assembler.SseMemory(result.Type, true, target, address, 0);
            if (access.BigEndian) Reverse(result.Type, target, target);
            Write(result, target);
        }
        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, IntelEncoding.VectorScratch);
            if (access.BigEndian) { Reverse(value.Type, source, IntelEncoding.VectorScratch); source = IntelEncoding.VectorScratch; }
            _assembler.SseMemory(value.Type, false, source, address, 0);
        }
        internal void Reverse(DataType type, int source, int target)
        {
            _assembler.SseMove(DataType.V128, IntelEncoding.VectorScratch, source);
            _assembler.SseMove(DataType.V128, IntelEncoding.SecondVectorScratch, source);
            _assembler.PackedShift(PackedEncoding.ShiftWord, PackedEncoding.LeftGroup,
                IntelEncoding.VectorScratch, Limits.ByteBits);
            _assembler.PackedShift(PackedEncoding.ShiftWord, PackedEncoding.RightGroup,
                IntelEncoding.SecondVectorScratch, Limits.ByteBits);
            _assembler.PackedRegister(PackedEncoding.Or, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
            _assembler.PackedShuffle(IntelEncoding.Scalar64, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch,
                type == DataType.F32 ? PackedEncoding.ReversePairWords : PackedEncoding.ReverseWords);
            if (type == DataType.V128)
            {
                _assembler.PackedShuffle(IntelEncoding.Scalar32, IntelEncoding.VectorScratch,
                    IntelEncoding.VectorScratch, PackedEncoding.ReverseWords);
                _assembler.PackedShuffle(IntelEncoding.Operand16, IntelEncoding.VectorScratch,
                    IntelEncoding.VectorScratch, PackedEncoding.SwapQuadwords);
            }
            if (target != IntelEncoding.VectorScratch) _assembler.SseMove(type, target, IntelEncoding.VectorScratch);
        }

        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Bytes(literal.Key.Type));
                _assembler.Code.Bind(literal.Value);
                if (literal.Key.Type == DataType.F32) _assembler.Code.UInt32((uint)literal.Key.Low);
                else
                {
                    _assembler.Code.UInt64(literal.Key.Low);
                    if (literal.Key.Type == DataType.V128) _assembler.Code.UInt64(literal.Key.High);
                }
            }
        }

        private int Target(Value value)
        {
            ValueLocation location = _values.Allocation[value];
            return location.IsSpilled ? IntelEncoding.VectorScratch : location.Register;
        }
        private static bool Vector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal readonly record struct NativeCallArgument(CallArgumentKind Kind,
        DataType Type, Value Value, int Offset = 0)
    {
        internal static NativeCallArgument From(Value value, DataType type)
            => new(CallArgumentKind.Value, type, value);
        internal static NativeCallArgument Context(HostAbi abi)
            => new(CallArgumentKind.Context, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None);
        internal static NativeCallArgument Buffer(HostAbi abi, int offset)
            => new(CallArgumentKind.SpillAddress, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None, offset);
    }


    internal sealed class X86ControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal X86ControlEmitter(IrRegion region, HostLayout layout,
            X86ValueEmitter values, DispatchGeometry dispatch,
            Action<StateBinding> materialize, Action<int, int> phiEdge)
        {
            dispatch.Validate();
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _dispatch = dispatch;
            _materialize = materialize; _phiEdge = phiEdge;
            _blocks = new int[region.Blocks.Length];
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = _assembler.Code.Label();
        }

        internal void BeginBlock(int block) => _assembler.Code.Bind(_blocks[block]);

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Guard)
            {
                ExitReason reason = (ExitReason)instruction.Immediate;
                if (instruction.Immediate > uint.MaxValue || !Enum.IsDefined(reason) || reason == ExitReason.None)
                    throw Errors.Create(ErrorCode.Graph);
                if (_values.IsConstant(instruction.A, out ulong value, out _))
                {
                    if (value == 0) _assembler.Jump(ExitLabel(reason, instruction.Auxiliary));
                }
                else
                {
                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(reason, instruction.Auxiliary));
                }
                return true;
            }
            if (instruction.Op == IrOp.BudgetGuard)
            {
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    ContextOffsets.Pending, sizeof(uint), false, false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                    ExitLabel(ExitReason.Pending, instruction.Auxiliary));
                CompareBudget(instruction.Immediate);
                _assembler.JumpCondition(IntelEncoding.BelowCondition,
                    ExitLabel(ExitReason.Budget, instruction.Auxiliary));
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate != 0)
                {
                    _values.WideValues.Constant(instruction.Immediate, IntelEncoding.SecondVectorScratch);
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                    _assembler.PackedRegister(PackedEncoding.Subtract64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Executed);
                    _assembler.PackedRegister(PackedEncoding.Add64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Executed);
                }
                return true;
            }
            return false;
        }

        internal void EndBlock(IrBlock block)
        {
            Terminal end = block.Terminal;
            switch (end.Kind)
            {
                case TerminalKind.Jump:
                    _phiEdge(block.Id, end.Taken);
                    _assembler.Jump(_blocks[end.Taken]);
                    break;
                case TerminalKind.Branch:
                    int condition = _values.ReadInteger(end.Condition, IntelRegisters.Accumulator);
                    int otherwise = _assembler.Code.Label();
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    _phiEdge(block.Id, end.Taken);
                    _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken);
                    _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default:
                    throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.JumpCondition(IntelEncoding.BelowCondition,
                ExitLabel(ExitReason.Budget, successMap));
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)ExitReason.Fault, false);
            _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(ExitReason.Fault, faultMap));
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            {
                label = _assembler.Code.Label();
                _serviceExits.Add(successMap, label);
            }
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, label);
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(pair.Key.Reason, pair.Key.Map);
            }
            foreach (var pair in _serviceExits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(ExitReason.Service, pair.Key, true);
            }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label();
            _exits.Add((reason, map), label);
            return label;
        }

        private void CompareBudget(ulong cycles)
        {
            int done = _assembler.Code.Label();
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Budget + sizeof(uint), sizeof(uint), false, false);
            _assembler.MoveImmediate(IntelRegisters.Count, cycles >> PackedEncoding.Low32Bits, false);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, done);
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Budget, sizeof(uint), false, false);
            _assembler.MoveImmediate(IntelRegisters.Count, (uint)cycles, false);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.Code.Bind(done);
        }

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

        private void StoreDynamicLocation(LocationField field, Value value)
        {
            int offset = checked(ContextOffsets.Location + LocationOffset(field));
            if (field == LocationField.Continuation)
            {
                int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.Context, offset, sizeof(uint));
            }
            else
            {
                _values.WideValues.Part(value, false, IntelRegisters.Accumulator);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context, offset, sizeof(uint));
                _values.WideValues.Part(value, true, IntelRegisters.Accumulator);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context, offset + sizeof(uint), sizeof(uint));
            }
        }

        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc,
            LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant,
            LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void ReturnToHost(ExitReason reason, int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)reason, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            ReturnWithExistingReason(mapIndex);
        }

        private void ReturnWithExistingReason(int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)mapIndex, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.ReturnAddress, sizeof(uint), false, false);
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }

        private void DispatchDynamic(int map)
        {
            int invalid = _assembler.Code.Label();
            int pc = checked(ContextOffsets.Location + LocationOffsets.Pc);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context, pc + sizeof(uint), sizeof(uint), false, false);
                if (_dispatch.AddressBits > PackedEncoding.Low32Bits)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator,
                        (byte)(_dispatch.AddressBits - PackedEncoding.Low32Bits), false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                if (_dispatch.AddressBits < PackedEncoding.Low32Bits)
                {
                    _assembler.Load(IntelRegisters.Accumulator, _layout.Context, pc, sizeof(uint), false, false);
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, (byte)_dispatch.AddressBits, false);
                    _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                }
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Context, pc);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup,
                    0, (byte)(PackedEncoding.QuadwordBits - _dispatch.AlignmentShift));
                _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, PackedEncoding.Low32Bits);
                _assembler.VectorBits(false, 0, IntelRegisters.Count, false);
                _assembler.Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Context, ContextOffsets.Dispatch, sizeof(uint), false, false);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Context, pc);
                int shift = checked(_dispatch.AlignmentShift + level * Limits.DispatchIndexBits);
                if (shift != 0)
                    _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, (byte)shift);
                _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, false);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer32Shift, false);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(uint), false, false);
            }
            _assembler.JumpRegister(IntelRegisters.Count);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.Unsupported, map);
        }
        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)value, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                checked(ContextOffsets.Location + offset), sizeof(uint));
            if (bytes == sizeof(ulong))
            {
                _assembler.MoveImmediate(IntelRegisters.Accumulator, value >> PackedEncoding.Low32Bits, false);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                    checked(ContextOffsets.Location + offset + sizeof(uint)), sizeof(uint));
            }
        }
        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0) throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Dispatch, sizeof(uint), false, false);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                    checked(part * sizeof(uint)), sizeof(uint), false, false);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }
    }


    internal sealed class X86CallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly X86ValueEmitter _values;
        private readonly X86FloatingEmitter _floating;
        private readonly X86ControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly IntelAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes => _preservation.SpillBytes;
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal X86CallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            X86ValueEmitter values, X86FloatingEmitter floating,
            X86ControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
        }
        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            if (instruction.Op != IrOp.Service) return false;
            ServiceCallSite site = _region.Calls[instruction.Auxiliary];
            ServiceDefinition definition = _services.Get(site.Service);
            var arguments = new NativeCallArgument[site.Arguments.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = NativeCallArgument.From(site.Arguments[i], definition.Parameters[i]);
            Emit(block, position, definition, arguments, instruction.Result,
                site.FaultExitMap, site.SuccessExitMap);
            return true;
        }
        internal void Emit(int block, int position, ServiceDefinition definition,
            ReadOnlySpan<NativeCallArgument> arguments, Value result, int faultMap, int successMap,
            int integerResultBytes = 0, bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length || (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length) throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i]) throw Errors.Create(ErrorCode.Service);
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector) _assembler.VectorMemory(false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(uint));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.FloatingControl(false, _layout.Context, ContextOffsets.GuestMxcsr);
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.HostMxcsr);
            }
            _assembler.MoveImmediate(IntelRegisters.Accumulator, unchecked((uint)(nuint)definition.Address), false);
            _assembler.Call(IntelRegisters.Accumulator);
            if (_layout.GuestFloatingEnvironment)
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.GuestMxcsr);
            if (!result.IsNone) Capture(definition, result, integerResultBytes, signedResult);
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector) _assembler.VectorMemory(true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(uint), false, false);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
        }
        private void Capture(ServiceDefinition definition, Value result, int bytes, bool signed)
        {
            if (result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
                _assembler.StoreX87Return(result.Type, _layout.Spills, BufferOffset);
                _assembler.SseMemory(result.Type, true, 0, _layout.Spills, BufferOffset);
                _floating.Write(result, 0); return;
            }
            if (definition.Result is not (DataType.I32 or DataType.I64)) throw Errors.Create(ErrorCode.Service);
            if (bytes != 0 && bytes <= sizeof(uint))
                _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator, bytes, signed, false);
            if (result.Type != DataType.I64)
            { _values.WriteInteger(result, IntelRegisters.Accumulator); return; }
            ValueLocation destination = _values.Allocation[result];
            if (!destination.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, destination.SpillOffset, sizeof(uint));
            if (definition.Result == DataType.I64 && (bytes == 0 || bytes == sizeof(ulong)))
                _assembler.Store(IntelRegisters.Data, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            else
            {
                if (signed && bytes != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftArithmetic, IntelRegisters.Accumulator,
                        PackedEncoding.Low32Bits - 1, false);
                else _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            }
        }
        internal void EmitMemory(int block, int position, IrInstruction instruction)
        {
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
            var arguments = new NativeCallArgument[definition.Parameters.Length];
            arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
            Action? capture = null;
            Value result = load ? instruction.Result : Value.None;
            if (value.Type == DataType.V128)
            {
                result = Value.None;
                arguments[1] = NativeCallArgument.Buffer(_layout.Abi, BufferOffset);
                if (load)
                    capture = () =>
                    {
                        _assembler.SseMemory(DataType.V128, true, 0, _layout.Spills, BufferOffset);
                        _floating.Write(value, 0);
                    };
                else
                    _assembler.SseMemory(DataType.V128, false, _floating.Read(value, 0), _layout.Spills, BufferOffset);
            }
            else if (!load) arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }
        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            for (int i = 0; i < types.Length; i++)
            {
                ArgumentLocation target = locations[i];
                int offset = checked(target.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (target.Register >= 0 || offset < 0 || offset > _layout.OutgoingBytes - target.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (definition.WithContext && i == 0)
                { _assembler.Store(_layout.Context, Limits.X86StackRegister, offset, sizeof(uint)); continue; }
                NativeCallArgument argument = arguments[i - (definition.WithContext ? 1 : 0)];
                if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                    _assembler.Address(IntelRegisters.Accumulator, _layout.Spills, argument.Offset, false);
                    _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, sizeof(uint));
                }
                else if (argument.Kind != CallArgumentKind.Value) throw Errors.Create(ErrorCode.Service);
                else if (types[i] is DataType.F32 or DataType.F64)
                    _assembler.SseMemory(types[i], false, _floating.Read(argument.Value, 0), Limits.X86StackRegister, offset);
                else if (types[i] == DataType.I64 && argument.Value.Type == DataType.I64)
                {
                    _values.WideValues.Read(argument.Value, 0);
                    _assembler.SseMemory(DataType.F64, false, 0, Limits.X86StackRegister, offset);
                }
                else
                {
                    int source = _values.ReadInteger(argument.Value, IntelRegisters.Accumulator);
                    _assembler.Store(source, Limits.X86StackRegister, offset, sizeof(uint));
                    if (types[i] == DataType.I64)
                    {
                        _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                        _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset + sizeof(uint), sizeof(uint));
                    }
                }
            }
        }
    }

    internal sealed class X86MemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly X86FloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal X86MemoryEmitter(IrRegion region, HostLayout layout,
            X86ValueEmitter values, X86FloatingEmitter floating,
            GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
        {
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            bool load = instruction.Op == IrOp.LoadMemory;
            if (!load && instruction.Op != IrOp.StoreMemory) return false;
            Value value = load ? instruction.Result : instruction.B;
            bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            int spaceIndex = _memory.SpaceIndex(access.Space);
            MemorySpaceSpec space = _memory.Space(spaceIndex);
            int slow = _assembler.Code.Label();
            int resume = _assembler.Code.Label();
            _paths.Add(new(slow, resume, block, position, instruction));
            ResolveAddress(instruction.A, access, spaceIndex, space, !load, slow);
            if (value.Type == DataType.I64 && access.Bytes == sizeof(ulong))
            {
                if (load)
                {
                    _assembler.SseMemory(DataType.F64, true, 0, IntelRegisters.Accumulator, 0);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, 0, 0);
                    _values.WideValues.Write(value, 0);
                }
                else
                {
                    _values.WideValues.Read(value, 0);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, 0, 0);
                    _assembler.SseMemory(DataType.F64, false, 0, IntelRegisters.Accumulator, 0);
                }
            }
            else if (vector)
            {
                if (load) _floating.LoadHost(instruction.Result, IntelRegisters.Accumulator, access);
                else _floating.StoreHost(instruction.B, IntelRegisters.Accumulator, access);
            }
            else if (load) Load(instruction.Result, access);
            else Store(instruction.B, access);
            _assembler.Code.Bind(resume);
            return true;
        }

        internal void EmitColdPaths()
        {
            foreach (SlowPath path in _paths)
            {
                _assembler.Code.Bind(path.Label);
                _slow(path.Block, path.Position, path.Instruction);
                _assembler.Jump(path.Resume);
            }
        }

        // EAX is the resolved host address; ECX holds the current table or backing.
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            if (guest.Type == DataType.I64 && space.AddressBits < Limits.AddressBits)
            {
                _values.WideValues.Part(guest, true, IntelRegisters.Accumulator);
                if (space.AddressBits > PackedEncoding.Low32Bits)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator,
                        (byte)(space.AddressBits - PackedEncoding.Low32Bits), false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            Address(guest);
            if (space.AddressBits < PackedEncoding.Low32Bits)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, false);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (access.Alignment != 1)
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, false);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Context, ContextOffsets.Memory, sizeof(uint), false, false);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root), sizeof(uint), false, false);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (guest.Type == DataType.I64)
                {
                    _values.WideValues.Read(guest, 0);
                    if (shift != 0) _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, (byte)shift);
                    _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
                }
                else if (shift >= PackedEncoding.Low32Bits) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                else
                {
                    Address(guest);
                    if (shift != 0) _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, (byte)shift, false);
                }
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, false);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer32Shift, false);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(uint), false, false);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Backing, sizeof(uint), false, false);
            Address(guest);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(uint), false, false);
            _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, false);
        }
        private void Address(Value value)
        {
            if (value.Type == DataType.I64) _values.WideValues.Part(value, false, IntelRegisters.Accumulator);
            else
            {
                int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
                if (source != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, source, false);
            }
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? IntelRegisters.Count : destination.Register;
            _assembler.Load(register, IntelRegisters.Accumulator, 0, access.Bytes, false, false);
            if (access.BigEndian && access.Bytes > sizeof(byte)) _assembler.SwapBytes(register, access.Bytes);
            if (access.Signed) _assembler.ExtendRegister(register, register, access.Bytes, true, false);
            if (result.Type == DataType.I64)
            {
                _assembler.Store(register, _layout.Spills, destination.SpillOffset, sizeof(uint));
                if (access.Signed) _assembler.ShiftImmediate(IrOp.ShiftArithmetic, register, PackedEncoding.Low32Bits - 1, false);
                else _assembler.MoveImmediate(register, 0, false);
                _assembler.Store(register, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            }
            else _values.WriteInteger(result, register);
        }
        private void Store(Value value, MemoryAccess access)
        {
            int source;
            if (value.Type == DataType.I64)
            { _values.WideValues.Part(value, false, IntelRegisters.Count); source = IntelRegisters.Count; }
            else source = _values.ReadInteger(value, IntelRegisters.Count);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, source, false);
                source = IntelRegisters.Count; _assembler.SwapBytes(source, access.Bytes);
            }
            _assembler.Store(source, IntelRegisters.Accumulator, 0, access.Bytes);
        }
    }

    internal static CompiledRegionImage CompileX86Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 ||
            HostTarget.Current.Architecture != HostArchitecture.X86 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X86Values, AbiRegisters.X86Vectors,
            layout.ReservedGeneral, layout.ReservedVector, general64: false);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(false);
        var values = new X86ValueEmitter(region, layout, allocation, assembler, preservation.CopyScratchOffset);
        var floating = new X86FloatingEmitter(region, layout, values);
        var control = new X86ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X86CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        values.WideValues.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address));
        return new(region, image, calls.SpillBytes);

        void Materialize(StateBinding binding)
        {
            var store = new IrInstruction(IrOp.StoreState, Value.None, binding.Value,
                Value.None, Value.None, Auxiliary: binding.Field);
            if (!values.TryEmit(store) && !floating.TryEmit(store))
                throw Errors.Create(ErrorCode.Graph);
        }
        void Phi(int predecessor, int successor)
        {
            CopyRequest[] copies = ParallelCopies.PhiEdge(region, predecessor, successor);
            foreach (PhysicalCopy copy in ParallelCopies.Schedule(copies, allocation,
                value => values.IsConstant(value, out _, out _), preservation.CopyScratchOffset))
            {
                if (copy.Type is DataType.F32 or DataType.F64 or DataType.V128) floating.Copy(copy);
                else values.CopyInteger(copy);
            }
        }
    }

    internal static NativeImage EmitX86Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(false);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context, ContextOffsets.ReturnAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }

    internal sealed class X86Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X86Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X86)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX86Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX86Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX86Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }


}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX64Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(true);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        ReadOnlySpan<int> general = layout.Abi.SavedGeneral;
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int pushed = checked(general.Length * layout.Abi.PointerBytes);
        int payload = checked(layout.OutgoingBytes +
            vectors.Length * Limits.X64PreservedVectorBytes);
        int frameBytes = layout.Abi.CallFrameBytes(payload, pushed);
        int stack = Limits.X86StackRegister;
        foreach (int register in general)
        {
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral,
                register, layout.Abi.PointerBytes, 0));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, frameBytes, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate,
                Limits.NoIndex, frameBytes, 0));
        }
        for (int i = 0; i < vectors.Length; i++)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(false, vectors[i], stack, offset);
            actions.Add(new(code.Position, FrameActionKind.SaveVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        for (int i = vectors.Length - 1; i >= 0; i--)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(true, vectors[i], stack, offset);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Add, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int i = general.Length - 1; i >= 0; i--)
        {
            assembler.Pop(general[i]);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, general[i], sizeof(ulong), 0));
        }
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(pushed + frameBytes), actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }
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

    internal sealed class X64ControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal X64ControlEmitter(IrRegion region, HostLayout layout,
            X64ValueEmitter values, DispatchGeometry dispatch,
            Action<StateBinding> materialize, Action<int, int> phiEdge)
        {
            dispatch.Validate();
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _dispatch = dispatch;
            _materialize = materialize; _phiEdge = phiEdge;
            _blocks = new int[region.Blocks.Length];
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = _assembler.Code.Label();
        }

        internal void BeginBlock(int block) => _assembler.Code.Bind(_blocks[block]);

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Guard)
            {
                ExitReason reason = (ExitReason)instruction.Immediate;
                if (instruction.Immediate > uint.MaxValue || !Enum.IsDefined(reason) || reason == ExitReason.None)
                    throw Errors.Create(ErrorCode.Graph);
                if (_values.IsConstant(instruction.A, out ulong value, out _))
                {
                    if (value == 0) _assembler.Jump(ExitLabel(reason, instruction.Auxiliary));
                }
                else
                {
                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(reason, instruction.Auxiliary));
                }
                return true;
            }
            if (instruction.Op == IrOp.BudgetGuard)
            {
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    ContextOffsets.Pending, sizeof(uint), false, false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                    ExitLabel(ExitReason.Pending, instruction.Auxiliary));
                CompareBudget(instruction.Immediate);
                _assembler.JumpCondition(IntelEncoding.BelowCondition,
                    ExitLabel(ExitReason.Budget, instruction.Auxiliary));
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate <= int.MaxValue)
                {
                    int cycles = (int)instruction.Immediate;
                    if (cycles != 0)
                    {
                        _assembler.ArithmeticImmediate(IrOp.Subtract, _layout.Budget, cycles, true);
                        _assembler.ArithmeticImmediate(IrOp.Add, _layout.Executed, cycles, true);
                    }
                }
                else
                {
                    _assembler.MoveImmediate(IntelRegisters.Accumulator, instruction.Immediate, true);
                    _assembler.Arithmetic(IrOp.Subtract, _layout.Budget, IntelRegisters.Accumulator, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed, IntelRegisters.Accumulator, true);
                }
                return true;
            }
            return false;
        }

        internal void EndBlock(IrBlock block)
        {
            Terminal end = block.Terminal;
            switch (end.Kind)
            {
                case TerminalKind.Jump:
                    _phiEdge(block.Id, end.Taken);
                    _assembler.Jump(_blocks[end.Taken]);
                    break;
                case TerminalKind.Branch:
                    int condition = _values.ReadInteger(end.Condition, IntelRegisters.Accumulator);
                    int otherwise = _assembler.Code.Label();
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    _phiEdge(block.Id, end.Taken);
                    _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken);
                    _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default:
                    throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.JumpCondition(IntelEncoding.BelowCondition,
                ExitLabel(ExitReason.Budget, successMap));
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)ExitReason.Fault, false);
            _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(ExitReason.Fault, faultMap));
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            {
                label = _assembler.Code.Label();
                _serviceExits.Add(successMap, label);
            }
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, label);
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(pair.Key.Reason, pair.Key.Map);
            }
            foreach (var pair in _serviceExits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(ExitReason.Service, pair.Key, true);
            }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label();
            _exits.Add((reason, map), label);
            return label;
        }

        private void CompareBudget(ulong cycles)
        {
            if (cycles <= int.MaxValue)
                _assembler.CompareImmediate(_layout.Budget, (int)cycles, true);
            else
            {
                _assembler.MoveImmediate(IntelRegisters.Accumulator, cycles, true);
                _assembler.Compare(_layout.Budget, IntelRegisters.Accumulator, true);
            }
        }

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

        private void StoreDynamicLocation(LocationField field, Value value)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
            _assembler.Store(source, _layout.Context,
                checked(ContextOffsets.Location + LocationOffset(field)),
                field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
        }

        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc,
            LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant,
            LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void ReturnToHost(ExitReason reason, int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)reason, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            ReturnWithExistingReason(mapIndex);
        }

        private void ReturnWithExistingReason(int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)mapIndex, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }

        private void DispatchDynamic(int mapIndex)
        {
            int invalid = _assembler.Code.Label();
            _assembler.Load(IntelRegisters.Count, _layout.Context,
                checked(ContextOffsets.Location + LocationOffsets.Pc), sizeof(ulong), false, true);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Data, (byte)_dispatch.AddressBits, true);
                _assembler.Test(IntelRegisters.Data, IntelRegisters.Data, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Data,
                    (byte)(Limits.AddressBits - _dispatch.AlignmentShift), true);
                _assembler.Test(IntelRegisters.Data, IntelRegisters.Data, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)_dispatch.AlignmentShift, true);
            }
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                if (level != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Data,
                        checked((byte)(level * Limits.DispatchIndexBits)), true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Data, (int)Limits.DispatchMask, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Data, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Data, true);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator, 0, sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.CodeMissing, mapIndex);
        }

        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, value, bytes == sizeof(ulong));
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                checked(ContextOffsets.Location + offset), bytes);
        }

        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                    checked(part * sizeof(ulong)), sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }
    }

    internal sealed class X64MemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly X64FloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal X64MemoryEmitter(IrRegion region, HostLayout layout,
            X64ValueEmitter values, X64FloatingEmitter floating,
            GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
        {
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            bool load = instruction.Op == IrOp.LoadMemory;
            if (!load && instruction.Op != IrOp.StoreMemory) return false;
            Value value = load ? instruction.Result : instruction.B;
            bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            int spaceIndex = _memory.SpaceIndex(access.Space);
            MemorySpaceSpec space = _memory.Space(spaceIndex);
            int slow = _assembler.Code.Label();
            int resume = _assembler.Code.Label();
            _paths.Add(new(slow, resume, block, position, instruction));
            ResolveAddress(instruction.A, access, spaceIndex, space, !load, slow);
            if (vector)
            {
                if (load) _floating.LoadHost(instruction.Result, IntelRegisters.Accumulator, access);
                else _floating.StoreHost(instruction.B, IntelRegisters.Accumulator, access);
            }
            else if (load) Load(instruction.Result, access);
            else Store(instruction.B, access);
            _assembler.Code.Bind(resume);
            return true;
        }

        internal void EmitColdPaths()
        {
            foreach (SlowPath path in _paths)
            {
                _assembler.Code.Bind(path.Label);
                _slow(path.Block, path.Position, path.Instruction);
                _assembler.Jump(path.Resume);
            }
        }

        // The returned host address is in RAX. Only RAX/RCX are temporary here.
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

        private void Address(Value value)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
            if (source != IntelRegisters.Accumulator)
                _assembler.Move(IntelRegisters.Accumulator, source, value.Type == DataType.I64);
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? IntelRegisters.Count : destination.Register;
            _assembler.Load(register, IntelRegisters.Accumulator, 0, access.Bytes, false, result.Type == DataType.I64);
            if (access.BigEndian) _assembler.SwapBytes(register, access.Bytes);
            if (access.Signed)
                _assembler.ExtendRegister(register, register, access.Bytes, true, result.Type == DataType.I64);
            _values.WriteInteger(result, register);
        }

        private void Store(Value value, MemoryAccess access)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Count);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != IntelRegisters.Count)
                    _assembler.Move(IntelRegisters.Count, source, value.Type == DataType.I64);
                source = IntelRegisters.Count;
                _assembler.SwapBytes(source, access.Bytes);
            }
            _assembler.Store(source, IntelRegisters.Accumulator, 0, access.Bytes);
        }
    }

    internal sealed class X64FloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        internal X64FloatingEmitter(IrRegion region, HostLayout layout, X64ValueEmitter values)
        {
            if ((values.Allocation.UsedVector & ((1UL << IntelEncoding.VectorScratch) |
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
        }

        internal int Read(Value value, int scratch)
        {
            if (!Vector(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_values.IsConstant(value, out ulong low, out ulong high))
            {
                var key = (value.Type, low, high);
                if (!_literals.TryGetValue(key, out int label))
                {
                    label = _assembler.Code.Label();
                    _literals.Add(key, label);
                }
                _assembler.SseLiteral(value.Type, scratch, label);
                return scratch;
            }
            ValueLocation location = _values.Allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.SseMemory(value.Type, true, scratch, _layout.Spills, location.SpillOffset);
            return scratch;
        }

        internal void Write(Value value, int source)
        {
            ValueLocation location = _values.Allocation[value];
            if (location.IsSpilled)
                _assembler.SseMemory(value.Type, false, source, _layout.Spills, location.SpillOffset);
            else if (location.Register != source) _assembler.SseMove(value.Type, location.Register, source);
        }

        internal void Copy(PhysicalCopy copy)
        {
            if (!Vector(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelEncoding.VectorScratch : copy.Destination.Register;
            if (!copy.Constant.IsNone) source = Read(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.SseMemory(copy.Type, true, scratch, _layout.Spills, copy.Source.SpillOffset);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.SseMemory(copy.Type, false, source, _layout.Spills, copy.Destination.SpillOffset);
            else if (copy.Destination.Register != source)
                _assembler.SseMove(copy.Type, copy.Destination.Register, source);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState && Vector(instruction.A.Type))
            {
                int source = Read(instruction.A, IntelEncoding.VectorScratch);
                _assembler.SseMemory(instruction.A.Type, false, source, _layout.State,
                    _region.Fields[instruction.Auxiliary].Offset);
                return true;
            }
            Value result = instruction.Result;
            if (result.IsNone || !Vector(result.Type)) return false;
            int destination = Target(result);
            switch (instruction.Op)
            {
                case IrOp.Constant: return true;
                case IrOp.Copy:
                    Write(result, Read(instruction.A, IntelEncoding.VectorScratch));
                    return true;
                case IrOp.LoadState:
                    _assembler.SseMemory(result.Type, true, destination, _layout.State,
                        _region.Fields[instruction.Auxiliary].Offset);
                    Write(result, destination);
                    return true;
                case IrOp.Select:
                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    int otherwise = _assembler.Code.Label();
                    int done = _assembler.Code.Label();
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Write(result, Read(instruction.B, IntelEncoding.VectorScratch));
                    _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise);
                    Write(result, Read(instruction.C, IntelEncoding.VectorScratch));
                    _assembler.Code.Bind(done);
                    return true;
                case IrOp.FloatSqrt:
                    int source = Read(instruction.A, IntelEncoding.VectorScratch);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, source);
                    Write(result, destination);
                    return true;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                    int left = Read(instruction.A, IntelEncoding.VectorScratch);
                    int right = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (destination == right && destination != left)
                        destination = IntelEncoding.VectorScratch;
                    if (destination != left) _assembler.SseMove(result.Type, destination, left);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, right);
                    Write(result, destination);
                    return true;
                default: return false;
            }
        }

        internal void LoadHost(Value result, int address, MemoryAccess access)
        {
            int destination = Target(result);
            if (!access.BigEndian)
                _assembler.SseMemory(result.Type, true, destination, address, 0);
            else if (result.Type != DataType.V128)
            {
                _assembler.Load(IntelRegisters.Count, address, 0, access.Bytes, false, access.Bytes == sizeof(ulong));
                _assembler.SwapBytes(IntelRegisters.Count, access.Bytes);
                _assembler.VectorBits(true, destination, IntelRegisters.Count, access.Bytes == sizeof(ulong));
            }
            else
            {
                // The low numeric half comes from the second half of a BE value.
                _assembler.Load(IntelRegisters.Count, address, sizeof(ulong), sizeof(ulong), false, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.VectorBits(true, destination, IntelRegisters.Count, true);
                _assembler.Load(IntelRegisters.Count, address, 0, sizeof(ulong), false, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.VectorBits(true, IntelEncoding.SecondVectorScratch, IntelRegisters.Count, true);
                _assembler.CombineLowHalves(destination, IntelEncoding.SecondVectorScratch);
            }
            Write(result, destination);
        }

        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, IntelEncoding.VectorScratch);
            if (!access.BigEndian)
                _assembler.SseMemory(value.Type, false, source, address, 0);
            else if (value.Type != DataType.V128)
            {
                _assembler.VectorBits(false, source, IntelRegisters.Count, access.Bytes == sizeof(ulong));
                _assembler.SwapBytes(IntelRegisters.Count, access.Bytes);
                _assembler.Store(IntelRegisters.Count, address, 0, access.Bytes);
            }
            else
            {
                _assembler.VectorHighToLow(IntelEncoding.SecondVectorScratch, source);
                _assembler.VectorBits(false, IntelEncoding.SecondVectorScratch, IntelRegisters.Count, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.Store(IntelRegisters.Count, address, 0, sizeof(ulong));
                _assembler.VectorBits(false, source, IntelRegisters.Count, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.Store(IntelRegisters.Count, address, sizeof(ulong), sizeof(ulong));
            }
        }

        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Bytes(literal.Key.Type));
                _assembler.Code.Bind(literal.Value);
                if (literal.Key.Type == DataType.F32) _assembler.Code.UInt32((uint)literal.Key.Low);
                else
                {
                    _assembler.Code.UInt64(literal.Key.Low);
                    if (literal.Key.Type == DataType.V128) _assembler.Code.UInt64(literal.Key.High);
                }
            }
        }

        private int Target(Value value)
        {
            ValueLocation location = _values.Allocation[value];
            return location.IsSpilled ? IntelEncoding.VectorScratch : location.Register;
        }
        private static bool Vector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal readonly record struct NativeCallArgument(CallArgumentKind Kind,
        DataType Type, Value Value, int Offset = 0)
    {
        internal static NativeCallArgument From(Value value, DataType type)
            => new(CallArgumentKind.Value, type, value);
        internal static NativeCallArgument Context(HostAbi abi)
            => new(CallArgumentKind.Context, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None);
        internal static NativeCallArgument Buffer(HostAbi abi, int offset)
            => new(CallArgumentKind.SpillAddress, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None, offset);
    }

    internal sealed class X64CallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly X64ValueEmitter _values;
        private readonly X64FloatingEmitter _floating;
        private readonly X64ControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly IntelAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes { get; }
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal X64CallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            X64ValueEmitter values, X64FloatingEmitter floating,
            X64ControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
            SpillBytes = HostAbi.Align(checked(preservation.SpillBytes +
                services.MaximumArgumentCount() * sizeof(ulong)), Limits.StorageAlignmentBytes);
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            if (instruction.Op != IrOp.Service) return false;
            ServiceCallSite site = _region.Calls[instruction.Auxiliary];
            ServiceDefinition definition = _services.Get(site.Service);
            var arguments = new NativeCallArgument[site.Arguments.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = NativeCallArgument.From(site.Arguments[i], definition.Parameters[i]);
            Emit(block, position, definition, arguments, instruction.Result,
                site.FaultExitMap, site.SuccessExitMap);
            return true;
        }

        internal void Emit(int block, int position, ServiceDefinition definition,
            ReadOnlySpan<NativeCallArgument> arguments, Value result,
            int faultMap, int successMap, int integerResultBytes = 0,
            bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length ||
                (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length)
                throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i])
                    throw Errors.Create(ErrorCode.Service);
            if (!result.IsNone && result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
            }
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector)
                    _assembler.VectorMemory(false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(ulong));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            bool timing = definition.Effects.Timing != TimingEffects.None;
            if (timing)
            {
                _assembler.Store(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong));
                _assembler.Store(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong));
            }
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.FloatingControl(false, _layout.Context, ContextOffsets.GuestMxcsr);
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.HostMxcsr);
            }
            _assembler.MoveImmediate(IntelRegisters.Accumulator, unchecked((ulong)definition.Address), true);
            _assembler.Call(IntelRegisters.Accumulator);
            if (_layout.GuestFloatingEnvironment)
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.GuestMxcsr);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
            {
                _assembler.Load(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
                _assembler.Load(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
            }
            if (!result.IsNone)
            {
                if (result.Type is DataType.F32 or DataType.F64)
                    _floating.Write(result, IntelEncoding.VectorScratch);
                else
                {
                    if (definition.Result is not (DataType.I32 or DataType.I64))
                        throw Errors.Create(ErrorCode.Service);
                    if (integerResultBytes != 0)
                        _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                            integerResultBytes, signedResult, result.Type == DataType.I64);
                    else if (definition.Result == DataType.I32 && result.Type == DataType.I64)
                        _assembler.Move(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                    _values.WriteInteger(result, IntelRegisters.Accumulator);
                }
            }
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector)
                    _assembler.VectorMemory(true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(ulong), false, true);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
        }

        internal void EmitMemory(int block, int position, IrInstruction instruction)
        {
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
            var arguments = new NativeCallArgument[definition.Parameters.Length];
            arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
            Action? capture = null;
            Value result = load ? instruction.Result : Value.None;
            if (value.Type == DataType.V128)
            {
                result = Value.None;
                arguments[1] = NativeCallArgument.Buffer(_layout.Abi, BufferOffset);
                if (load)
                {
                    capture = () =>
                    {
                        ValueLocation target = _values.Allocation[value];
                        int register = target.IsSpilled ? IntelEncoding.VectorScratch : target.Register;
                        _assembler.SseMemory(DataType.V128, true, register, _layout.Spills, BufferOffset);
                        _floating.Write(value, register);
                    };
                }
                else
                {
                    int source = _floating.Read(value, IntelEncoding.VectorScratch);
                    _assembler.SseMemory(DataType.V128, false, source, _layout.Spills, BufferOffset);
                }
            }
            else if (!load)
                arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }

        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            var sources = new NativeCallArgument[types.Length];
            int first = definition.WithContext ? 1 : 0;
            if (definition.WithContext) sources[0] = NativeCallArgument.Context(_layout.Abi);
            arguments.CopyTo(sources.AsSpan(first));
            var physical = new PhysicalCopy[types.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                NativeCallArgument argument = sources[i];
                if (argument.Kind == CallArgumentKind.Context)
                    physical[i] = new(types[i], Value.None, new(_layout.Context, Limits.NoIndex), default);
                else if (argument.Kind == CallArgumentKind.Value)
                {
                    Value value = argument.Value;
                    if (value.IsNone) throw Errors.Create(ErrorCode.Service);
                    if (value.Type != types[i])
                    {
                        if (Vector(value.Type) || Vector(types[i])) throw Errors.Create(ErrorCode.Service);
                        int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
                        int offset = checked(_preservation.SpillBytes + i * sizeof(ulong));
                        _assembler.Store(source, _layout.Spills, offset, Bytes(types[i]));
                        physical[i] = new(types[i], Value.None, new(Limits.NoIndex, offset), default);
                    }
                    else
                    {
                        Value constant = _values.IsConstant(value, out _, out _) ? value : Value.None;
                        physical[i] = new(types[i], constant,
                            constant.IsNone ? _values.Allocation[value] : default, default);
                    }
                }
                else if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                }
                else throw Errors.Create(ErrorCode.Service);
            }

            // Stack arguments are written before any argument register is overwritten.
            for (int i = 0; i < sources.Length; i++)
            {
                ArgumentLocation location = locations[i];
                if (location.Register >= 0) continue;
                int offset = checked(location.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (offset < 0 || offset > _layout.OutgoingBytes - location.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (sources[i].Kind == CallArgumentKind.SpillAddress)
                {
                    _assembler.Address(IntelRegisters.Accumulator, _layout.Spills, sources[i].Offset, true);
                    _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, sizeof(ulong));
                }
                else
                {
                    PhysicalCopy source = physical[i];
                    if (Vector(types[i]))
                    {
                        ReadVectorSource(source, IntelEncoding.VectorScratch);
                        _assembler.SseMemory(types[i], false, IntelEncoding.VectorScratch, Limits.X86StackRegister, offset);
                    }
                    else
                    {
                        ReadIntegerSource(source, IntelRegisters.Accumulator);
                        _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, Bytes(types[i]));
                    }
                }
            }
            var moves = new List<PhysicalCopy>();
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind != CallArgumentKind.SpillAddress)
                    moves.Add(physical[i] with { Destination = new(locations[i].Register, Limits.NoIndex) });
            foreach (PhysicalCopy copy in ParallelCopies.SchedulePhysical(moves.ToArray(), _preservation.CopyScratchOffset))
            {
                if (Vector(copy.Type)) _floating.Copy(copy);
                else _values.CopyInteger(copy);
            }
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind == CallArgumentKind.SpillAddress)
                    _assembler.Address(locations[i].Register, _layout.Spills, sources[i].Offset, true);
        }

        private void ReadIntegerSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _values.ReadInteger(source.Constant, target);
                if (register != target) _assembler.Move(target, register, source.Type == DataType.I64);
            }
            else if (source.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, source.Source.SpillOffset,
                    Bytes(source.Type), false, source.Type == DataType.I64);
            else _assembler.Move(target, source.Source.Register, source.Type == DataType.I64);
        }
        private void ReadVectorSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _floating.Read(source.Constant, target);
                if (register != target) _assembler.SseMove(source.Type, target, register);
            }
            else if (source.Source.IsSpilled)
                _assembler.SseMemory(source.Type, true, target, _layout.Spills, source.Source.SpillOffset);
            else _assembler.SseMove(source.Type, target, source.Source.Register);
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal static CompiledRegionImage CompileX64Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 ||
            HostTarget.Current.Architecture != HostArchitecture.X64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X64Values, AbiRegisters.X64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(true);
        var values = new X64ValueEmitter(region, layout, allocation, assembler);
        var floating = new X64FloatingEmitter(region, layout, values);
        var control = new X64ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X64CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X64MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address));
        return new(region, image, calls.SpillBytes);

        void Materialize(StateBinding binding)
        {
            var store = new IrInstruction(IrOp.StoreState, Value.None, binding.Value,
                Value.None, Value.None, Auxiliary: binding.Field);
            if (!values.TryEmit(store) && !floating.TryEmit(store))
                throw Errors.Create(ErrorCode.Graph);
        }
        void Phi(int predecessor, int successor)
        {
            CopyRequest[] copies = ParallelCopies.PhiEdge(region, predecessor, successor);
            foreach (PhysicalCopy copy in ParallelCopies.Schedule(copies, allocation,
                value => values.IsConstant(value, out _, out _), preservation.CopyScratchOffset))
            {
                if (copy.Type is DataType.F32 or DataType.F64 or DataType.V128) floating.Copy(copy);
                else values.CopyInteger(copy);
            }
        }
    }

    internal static NativeImage EmitX64Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(true);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }

    internal sealed class X64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX64Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX64Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX64Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmAssembler
    {
        private readonly record struct Reference(int Position, int Label, uint Opcode, bool Conditional);
        private readonly List<Reference> _branches = [];
        internal CodeBuffer Code { get; } = new();

        internal void Move(int destination, int source, bool wide)
        {
            Code.UInt32(ArmEncoding.MoveRegister | Width(wide) |
                (Register(source) << ArmEncoding.SecondRegisterShift) | Register(destination));
        }

        internal void MoveImmediate(int destination, ulong value, bool wide)
        {
            if (!wide && value > uint.MaxValue) throw Errors.Create(ErrorCode.Code);
            uint rd = Register(destination);
            Code.UInt32(ArmEncoding.MoveZero | Width(wide) |
                ((uint)(value & ArmEncoding.HalfwordMask) << ArmEncoding.RegisterShift) | rd);
            int chunks = (wide ? sizeof(ulong) : sizeof(uint)) / sizeof(ushort);
            for (int i = 1; i < chunks; i++)
            {
                uint part = (uint)((value >> (i * ArmEncoding.HalfwordBits)) & ArmEncoding.HalfwordMask);
                if (part != 0)
                    Code.UInt32(ArmEncoding.MoveKeep | Width(wide) |
                        ((uint)i << ArmEncoding.HalfwordShift) |
                        (part << ArmEncoding.RegisterShift) | rd);
            }
        }

        internal void Arithmetic(IrOp operation, int destination,
            int left, int right, bool wide, bool flags = false)
        {
            uint opcode = operation switch
            {
                IrOp.Add => ArmEncoding.Add,
                IrOp.Subtract => ArmEncoding.Subtract,
                IrOp.And => ArmEncoding.And,
                IrOp.Or => ArmEncoding.Or,
                IrOp.Xor => ArmEncoding.Xor,
                IrOp.Multiply => ArmEncoding.Multiply,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            if (flags && operation is not (IrOp.Add or IrOp.Subtract))
                throw Errors.Create(ErrorCode.Code);
            Three(opcode | (flags ? ArmEncoding.SetFlags : 0),
                destination, left, right, wide);
        }

        internal void Compare(int left, int right, bool wide)
            => Arithmetic(IrOp.Subtract, ArmEncoding.RegisterMask, left, right, wide, true);

        // Register 31 denotes SP in this encoding, rather than the zero register.
        internal void AddImmediate(int destination, int source, int immediate,
            bool wide, bool subtract = false)
        {
            if ((uint)immediate > ArmEncoding.ImmediateMaximum)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.AddImmediate | Width(wide) |
                (subtract ? ArmEncoding.SubtractBit : 0) |
                ((uint)immediate << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ShiftImmediate(IrOp operation, int destination,
            int source, int count, bool wide)
        {
            int bits = (wide ? sizeof(ulong) : sizeof(uint)) * Limits.ByteBits;
            if ((uint)count >= (uint)bits) throw Errors.Create(ErrorCode.Code);
            uint opcode;
            uint rotate;
            uint last;
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    opcode = ArmEncoding.UnsignedBitfield;
                    rotate = (uint)((bits - count) & (bits - 1));
                    last = (uint)(bits - count - 1);
                    break;
                case IrOp.ShiftRight:
                    opcode = ArmEncoding.UnsignedBitfield;
                    rotate = (uint)count;
                    last = (uint)(bits - 1);
                    break;
                case IrOp.ShiftArithmetic:
                    opcode = ArmEncoding.SignedBitfield;
                    rotate = (uint)count;
                    last = (uint)(bits - 1);
                    break;
                case IrOp.RotateRight:
                    Code.UInt32(ArmEncoding.Extract |
                        (wide ? ArmEncoding.WideBitfield : 0) |
                        (Register(source) << ArmEncoding.SecondRegisterShift) |
                        ((uint)count << ArmEncoding.ImmediateShift) |
                        (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
                    return;
                default:
                    throw Errors.Create(ErrorCode.Code);
            }
            Code.UInt32(opcode | (wide ? ArmEncoding.WideBitfield : 0) |
                (rotate << ArmEncoding.SecondRegisterShift) |
                (last << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Select(int destination, int whenTrue, int whenFalse, byte condition, bool wide)
        {
            if (condition >= ArmEncoding.ConditionCount) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.ConditionalSelect | Width(wide) |
                (Register(whenFalse) << ArmEncoding.SecondRegisterShift) |
                ((uint)condition << ArmEncoding.SelectConditionShift) |
                (Register(whenTrue) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Extend(int destination, int source, int bytes, bool signed, bool wide)
        {
            int resultBytes = wide ? sizeof(ulong) : sizeof(uint);
            if (bytes == resultBytes) { Move(destination, source, wide); return; }
            if (bytes is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)) || bytes > resultBytes)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32((signed ? ArmEncoding.SignedBitfield : ArmEncoding.UnsignedBitfield) |
                (wide ? ArmEncoding.WideBitfield : 0) |
                ((uint)(bytes * Limits.ByteBits - 1) << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Reverse(int destination, int source, int bytes)
        {
            uint opcode = bytes switch
            {
                sizeof(ushort) => ArmEncoding.Reverse16,
                sizeof(uint) => ArmEncoding.Reverse32,
                sizeof(ulong) => ArmEncoding.Reverse64,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ShiftVariable(IrOp operation, int destination,
            int source, int count, bool wide)
            => Three(operation switch
            {
                IrOp.ShiftLeft => ArmEncoding.ShiftLeftVariable,
                IrOp.ShiftRight => ArmEncoding.ShiftRightVariable,
                IrOp.ShiftArithmetic => ArmEncoding.ShiftArithmeticVariable,
                IrOp.RotateRight => ArmEncoding.RotateRightVariable,
                _ => throw Errors.Create(ErrorCode.Code)
            }, destination, source, count, wide);

        internal void Load(int destination, int address, int displacement,
            int bytes, bool signed, bool wide)
            => Memory(true, destination, address, displacement, bytes, signed, wide);

        internal void Store(int source, int address, int displacement, int bytes)
            => Memory(false, source, address, displacement, bytes, false, bytes == sizeof(ulong));

        private void Memory(bool load, int value, int address, int displacement,
            int bytes, bool signed, bool wide)
        {
            uint size = bytes switch
            {
                sizeof(byte) => 0,
                sizeof(ushort) => 1,
                sizeof(uint) => 2,
                sizeof(ulong) => 3,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            if (bytes == sizeof(ulong) && !wide) throw Errors.Create(ErrorCode.Code);
            bool signExtend = load && signed && bytes < sizeof(ulong) &&
                (bytes < sizeof(uint) || wide);
            bool scaled = displacement >= 0 && displacement % bytes == 0 &&
                displacement / bytes <= ArmEncoding.ImmediateMaximum;
            uint opcode;
            uint immediate;
            if (scaled)
            {
                opcode = load ? (signExtend ? ArmEncoding.SignedLoadScaled : ArmEncoding.LoadScaled)
                    : ArmEncoding.StoreScaled;
                immediate = (uint)(displacement / bytes) << ArmEncoding.ImmediateShift;
            }
            else
            {
                if (displacement < ArmEncoding.UnscaledMinimum || displacement > ArmEncoding.UnscaledMaximum)
                    throw Errors.Create(ErrorCode.Code);
                opcode = load ? (signExtend ? ArmEncoding.SignedLoadUnscaled : ArmEncoding.LoadUnscaled)
                    : ArmEncoding.StoreUnscaled;
                immediate = (unchecked((uint)displacement) & ArmEncoding.UnscaledImmediateMask)
                    << ArmEncoding.UnscaledImmediateShift;
            }
            if (signExtend && !wide) opcode |= ArmEncoding.SignedResult32;
            Code.UInt32(opcode | (size << ArmEncoding.SizeShift) | immediate |
                (Register(address) << ArmEncoding.RegisterShift) | Register(value));
        }

        internal void Jump(int label, byte? condition = null)
        {
            if (condition is { } cc && cc >= ArmEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            uint opcode = condition is { } c ? ArmEncoding.ConditionalBranch | c : ArmEncoding.Branch;
            _branches.Add(new(Code.Position, label, opcode, condition.HasValue));
            Code.UInt32(opcode);
        }

        internal void Call(int register)
        {
            if ((uint)register >= ArmEncoding.RegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.CallRegister | (Register(register) << ArmEncoding.RegisterShift));
        }

        internal void JumpRegister(int register)
        {
            if ((uint)register >= ArmEncoding.RegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.JumpRegister | (Register(register) << ArmEncoding.RegisterShift));
        }

        internal void Return() => Code.UInt32(ArmEncoding.Return);

        internal void LoadAddress(int destination, int label)
        {
            Code.UInt32(ArmEncoding.LiteralLoad64 |
                ((uint)ArmEncoding.LiteralDataWords << ArmEncoding.RegisterShift) | Register(destination));
            Code.UInt32(ArmEncoding.Branch | ArmEncoding.LiteralSkipWords);
            Code.AbsoluteLabel(label, sizeof(ulong));
        }

        internal void PushPair(int first, int second)
            => Pair(ArmEncoding.StorePairPre, first, second,
                Limits.Arm64StackRegister, -Limits.StackAlignment);

        internal void PopPair(int first, int second)
        {
            if (first == second) throw Errors.Create(ErrorCode.Code);
            Pair(ArmEncoding.LoadPairPost, first, second,
                Limits.Arm64StackRegister, Limits.StackAlignment);
        }

        internal void DoublePair(bool load, int first, int second, int address, int offset)
        {
            if (load && first == second) throw Errors.Create(ErrorCode.Code);
            Pair(load ? ArmEncoding.LoadDoublePair : ArmEncoding.StoreDoublePair,
                first, second, address, offset);
        }

        internal void VectorMove(DataType type, int destination, int source)
        {
            uint opcode = type switch
            {
                DataType.F32 => ArmEncoding.ScalarMove32,
                DataType.F64 => ArmEncoding.ScalarMove32 | ArmEncoding.ScalarDoubleBit,
                DataType.V128 => ArmEncoding.VectorMove128 | (Register(source) << ArmEncoding.SecondRegisterShift),
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void FloatingArithmetic(IrOp operation, DataType type, int destination, int left, int right)
        {
            bool vector = type == DataType.V128;
            uint opcode;
            if (vector)
                opcode = operation switch
                {
                    IrOp.VectorAnd => ArmEncoding.VectorAnd128,
                    IrOp.VectorOr => ArmEncoding.VectorOr128,
                    IrOp.VectorXor => ArmEncoding.VectorXor128,
                    _ => throw Errors.Create(ErrorCode.Code)
                };
            else
            {
                if (type is not (DataType.F32 or DataType.F64)) throw Errors.Create(ErrorCode.Code);
                opcode = operation switch
                {
                    IrOp.FloatAdd => ArmEncoding.FloatAdd32,
                    IrOp.FloatSubtract => ArmEncoding.FloatSubtract32,
                    IrOp.FloatMultiply => ArmEncoding.FloatMultiply32,
                    IrOp.FloatDivide => ArmEncoding.FloatDivide32,
                    IrOp.FloatSqrt => ArmEncoding.FloatSqrt32,
                    _ => throw Errors.Create(ErrorCode.Code)
                };
                if (type == DataType.F64) opcode |= ArmEncoding.ScalarDoubleBit;
            }
            if (operation != IrOp.FloatSqrt) opcode |= Register(right) << ArmEncoding.SecondRegisterShift;
            Code.UInt32(opcode | (Register(left) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void VectorMemory(DataType type, bool load, int value, int address, int displacement)
        {
            int bytes = Bytes(type);
            uint opcode = type switch
            {
                DataType.F32 => load ? ArmEncoding.FloatLoad32 : ArmEncoding.FloatStore32,
                DataType.F64 => load ? ArmEncoding.FloatLoad64 : ArmEncoding.FloatStore64,
                DataType.V128 => load ? ArmEncoding.VectorLoad128 : ArmEncoding.VectorStore128,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            uint immediate;
            if (displacement >= 0 && displacement % bytes == 0 && displacement / bytes <= ArmEncoding.ImmediateMaximum)
                immediate = (uint)(displacement / bytes) << ArmEncoding.ImmediateShift;
            else
            {
                if (displacement < ArmEncoding.UnscaledMinimum || displacement > ArmEncoding.UnscaledMaximum)
                    throw Errors.Create(ErrorCode.Code);
                opcode &= ~ArmEncoding.FloatingUnscaledBit;
                immediate = (unchecked((uint)displacement) & ArmEncoding.UnscaledImmediateMask)
                    << ArmEncoding.UnscaledImmediateShift;
            }
            Code.UInt32(opcode | immediate | (Register(address) << ArmEncoding.RegisterShift) | Register(value));
        }

        internal void FloatingBits(bool toGeneral, DataType type, int destination, int source)
        {
            uint opcode = type switch
            {
                DataType.F32 => toGeneral ? ArmEncoding.FloatToGeneral32 : ArmEncoding.GeneralToFloat32,
                DataType.F64 => toGeneral ? ArmEncoding.FloatToGeneral64 : ArmEncoding.GeneralToFloat64,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ReverseVector(int destination, int source)
        {
            Code.UInt32(ArmEncoding.VectorReverse64 |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
            Code.UInt32(ArmEncoding.VectorExtract |
                (Register(destination) << ArmEncoding.SecondRegisterShift) |
                ((uint)sizeof(ulong) << ArmEncoding.VectorExtractByteShift) |
                (Register(destination) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void FloatingControl(bool write, bool status, int register)
            => Code.UInt32((status
                ? (write ? ArmEncoding.WriteFpsr : ArmEncoding.ReadFpsr)
                : (write ? ArmEncoding.WriteFpcr : ArmEncoding.ReadFpcr)) | Register(register));

        private void Pair(uint opcode, int first, int second, int address, int offset)
        {
            int scaled = offset / ArmEncoding.PairScale;
            if (offset % ArmEncoding.PairScale != 0 ||
                scaled < ArmEncoding.PairMinimum || scaled > ArmEncoding.PairMaximum)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32(opcode |
                ((unchecked((uint)scaled) & ArmEncoding.PairMask) << ArmEncoding.PairImmediateShift) |
                (Register(second) << ArmEncoding.PairSecondShift) |
                (Register(address) << ArmEncoding.RegisterShift) | Register(first));
        }

        internal byte[] Finish(nint baseAddress = 0)
        {
            foreach (Reference branch in _branches)
            {
                long delta = (long)Code.LabelOffset(branch.Label) - branch.Position;
                int bits = branch.Conditional ? ArmEncoding.ConditionalBranchBits : ArmEncoding.BranchBits;
                long words = delta / ArmEncoding.InstructionBytes;
                if (delta % ArmEncoding.InstructionBytes != 0 ||
                    words < -(1L << (bits - 1)) || words >= (1L << (bits - 1)))
                    throw Errors.Create(ErrorCode.Code);
                uint mask = branch.Conditional ? ArmEncoding.ConditionalBranchMask : ArmEncoding.BranchMask;
                int shift = branch.Conditional ? ArmEncoding.RegisterShift : 0;
                uint immediate = (unchecked((uint)words) << shift) & mask;
                Code.PatchUInt32(branch.Position, branch.Opcode | immediate);
            }
            return Code.Finish(baseAddress);
        }

        private void Three(uint opcode, int destination, int left, int right, bool wide)
            => Code.UInt32(opcode | Width(wide) |
                (Register(right) << ArmEncoding.SecondRegisterShift) |
                (Register(left) << ArmEncoding.RegisterShift) | Register(destination));

        private static uint Width(bool wide) => wide ? ArmEncoding.Wide : 0;
        private static uint Register(int register)
            => (uint)register <= ArmEncoding.RegisterMask ? (uint)register
                : throw Errors.Create(ErrorCode.Code);
    }
    internal static NativeImage EmitArmEntry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new ArmAssembler();
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.Arm64StackRegister;
        assembler.PushPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.AddImmediate(Limits.Arm64FrameRegister, stack, 0, true);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, Limits.Arm64FrameRegister, 0, 0));
        for (int first = ArmEncoding.FirstCalleeSaved; first < Limits.Arm64FrameRegister; first += 2)
        {
            assembler.PushPair(first, first + 1);
            actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int vectorBytes = checked(vectors.Length * Limits.Arm64PreservedVectorBytes);
        int frameBytes = checked(vectorBytes + layout.OutgoingBytes);
        if (frameBytes != 0)
        {
            assembler.AddImmediate(stack, stack, frameBytes, true, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, frameBytes, 0));
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(false, vectors[i], vectors[i + 1], stack, offset);
                actions.Add(new(code.Position, FrameActionKind.SaveVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, true);
        int epilogue = code.Label();
        assembler.LoadAddress(ArmEncoding.Scratch, epilogue);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, false);
        if (frameBytes != 0)
        {
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(true, vectors[i], vectors[i + 1], stack, offset);
                epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
            assembler.AddImmediate(stack, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int first = Limits.Arm64FrameRegister - 2; first >= ArmEncoding.FirstCalleeSaved; first -= 2)
        {
            assembler.PopPair(first, first + 1);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        assembler.PopPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.Return();
        int generalBytes = checked((Limits.Arm64LinkRegister - ArmEncoding.FirstCalleeSaved + 1) * sizeof(ulong));
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(generalBytes + frameBytes), actions.ToArray(), assembler.Finish, epilogueActions.ToArray());
    }

    private static void SwapArmEnvironment(ArmAssembler assembler, int context, bool enter)
    {
        int scratch = ArmEncoding.Scratch;
        assembler.FloatingControl(false, false, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpcr : ContextOffsets.GuestFpcr, sizeof(ulong));
        assembler.FloatingControl(false, true, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpsr : ContextOffsets.GuestFpsr, sizeof(ulong));
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpcr : ContextOffsets.HostFpcr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, false, scratch);
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpsr : ContextOffsets.HostFpsr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, true, scratch);
    }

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

    internal sealed class ArmControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal ArmControlEmitter(IrRegion region, HostLayout layout,
            ArmValueEmitter values, DispatchGeometry dispatch,
            Action<StateBinding> materialize, Action<int, int> phiEdge)
        {
            dispatch.Validate();
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _dispatch = dispatch;
            _materialize = materialize; _phiEdge = phiEdge;
            _blocks = new int[region.Blocks.Length];
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = _assembler.Code.Label();
        }

        internal void BeginBlock(int block) => _assembler.Code.Bind(_blocks[block]);

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Guard)
            {
                ExitReason reason = (ExitReason)instruction.Immediate;
                if (instruction.Immediate > uint.MaxValue || !Enum.IsDefined(reason) || reason == ExitReason.None)
                    throw Errors.Create(ErrorCode.Graph);
                if (_values.IsConstant(instruction.A, out ulong value, out _))
                {
                    if (value == 0) _assembler.Jump(ExitLabel(reason, instruction.Auxiliary));
                }
                else
                {
                    int condition = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
                    _assembler.Compare(condition, ArmEncoding.RegisterMask, instruction.A.Type == DataType.I64);
                    _assembler.Jump(ExitLabel(reason, instruction.Auxiliary), ArmEncoding.EqualCondition);
                }
                return true;
            }
            if (instruction.Op == IrOp.BudgetGuard)
            {
                CheckPending(instruction.Auxiliary);
                CompareBudget(instruction.Immediate);
                _assembler.Jump(ExitLabel(ExitReason.Budget, instruction.Auxiliary), ArmEncoding.BelowCondition);
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate != 0)
                {
                    _assembler.MoveImmediate(ArmEncoding.Scratch, instruction.Immediate, true);
                    _assembler.Arithmetic(IrOp.Subtract, _layout.Budget,
                        _layout.Budget, ArmEncoding.Scratch, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed,
                        _layout.Executed, ArmEncoding.Scratch, true);
                }
                return true;
            }
            return false;
        }

        internal void EndBlock(IrBlock block)
        {
            Terminal end = block.Terminal;
            switch (end.Kind)
            {
                case TerminalKind.Jump:
                    _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                    break;
                case TerminalKind.Branch:
                    int condition = _values.ReadInteger(end.Condition, ArmEncoding.Scratch);
                    int otherwise = _assembler.Code.Label();
                    _assembler.Compare(condition, ArmEncoding.RegisterMask, end.Condition.Type == DataType.I64);
                    _assembler.Jump(otherwise, ArmEncoding.EqualCondition);
                    _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken); _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default: throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.Jump(ExitLabel(ExitReason.Budget, successMap), ArmEncoding.BelowCondition);
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.MoveImmediate(ArmEncoding.SecondScratch, (uint)ExitReason.Fault, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            _assembler.Jump(ExitLabel(ExitReason.Fault, faultMap), ArmEncoding.EqualCondition);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            { label = _assembler.Code.Label(); _serviceExits.Add(successMap, label); }
            _assembler.Jump(label, ArmEncoding.NotEqualCondition);
            CheckPending(successMap);
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            { _assembler.Code.Bind(pair.Value); EmitExit(pair.Key.Reason, pair.Key.Map); }
            foreach (var pair in _serviceExits)
            { _assembler.Code.Bind(pair.Value); EmitExit(ExitReason.Service, pair.Key, true); }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label(); _exits.Add((reason, map), label); return label;
        }
        private void CompareBudget(ulong required)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, required, true);
            _assembler.Compare(_layout.Budget, ArmEncoding.Scratch, true);
        }
        private void CheckPending(int map)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            _assembler.Jump(ExitLabel(ExitReason.Pending, map), ArmEncoding.NotEqualCondition);
        }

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

        private void ReturnToHost(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if (!preserveReason)
            {
                _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)reason, false);
                _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            }
            _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)mapIndex, false);
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }
        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, value, bytes == sizeof(ulong));
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, checked(ContextOffsets.Location + offset), bytes);
        }
        private void StoreDynamic(LocationField field, Value value)
        {
            int source = _values.ReadInteger(value, ArmEncoding.Scratch);
            _assembler.Store(source, _layout.Context, checked(ContextOffsets.Location + LocationOffset(field)),
                field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
        }
        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc, LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant, LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0) throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, checked(part * sizeof(ulong)), sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }

        private void DispatchDynamic(int map)
        {
            int invalid = _assembler.Code.Label();
            _assembler.Load(ArmEncoding.SecondScratch, _layout.Context,
                checked(ContextOffsets.Location + LocationOffsets.Pc), sizeof(ulong), false, true);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, _dispatch.AddressBits, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (1UL << _dispatch.AlignmentShift) - 1, true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.SecondScratch,
                    ArmEncoding.SecondScratch, _dispatch.AlignmentShift, true);
            }
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, level * Limits.DispatchIndexBits, true);
                _assembler.Extend(ArmEncoding.ThirdScratch, ArmEncoding.ThirdScratch, sizeof(byte), false, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch,
                    ArmEncoding.ThirdScratch, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, 0, sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.Unsupported, map);
        }
    }

    internal sealed class ArmFloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        internal ArmFloatingEmitter(IrRegion region, HostLayout layout, ArmValueEmitter values)
        {
            if ((values.Allocation.UsedVector & Limits.VectorScratchMask) != 0) throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
        }
        internal int Read(Value value, int scratch)
        {
            if (!Vector(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_values.IsConstant(value, out ulong low, out ulong high))
            {
                var key = (value.Type, low, high);
                if (!_literals.TryGetValue(key, out int label))
                { label = _assembler.Code.Label(); _literals.Add(key, label); }
                _assembler.LoadAddress(ArmEncoding.ThirdScratch, label);
                _assembler.VectorMemory(value.Type, true, scratch, ArmEncoding.ThirdScratch, 0);
                return scratch;
            }
            ValueLocation location = _values.Allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.VectorMemory(value.Type, true, scratch, _layout.Spills, location.SpillOffset);
            return scratch;
        }
        internal void Write(Value value, int source)
        {
            ValueLocation location = _values.Allocation[value];
            if (location.IsSpilled)
                _assembler.VectorMemory(value.Type, false, source, _layout.Spills, location.SpillOffset);
            else if (location.Register != source) _assembler.VectorMove(value.Type, location.Register, source);
        }
        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Vector(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                _assembler.VectorMemory(field.Type, false, Read(instruction.A, 0), _layout.State, field.Offset);
                return true;
            }
            if (instruction.Result.IsNone || !Vector(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation location = _values.Allocation[result];
            int target = location.IsSpilled ? 0 : location.Register;
            switch (instruction.Op)
            {
                case IrOp.Copy:
                    Write(result, Read(instruction.A, target)); return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.VectorMemory(field.Type, true, target, _layout.State, field.Offset);
                    Write(result, target); return true;
                case IrOp.Select:
                    int condition = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
                    _assembler.Compare(condition, ArmEncoding.RegisterMask, instruction.A.Type == DataType.I64);
                    int yes = Read(instruction.B, 0), no = Read(instruction.C, 1);
                    int otherwise = _assembler.Code.Label(), done = _assembler.Code.Label();
                    _assembler.Jump(otherwise, ArmEncoding.EqualCondition);
                    _assembler.VectorMove(result.Type, target, yes); _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise); _assembler.VectorMove(result.Type, target, no);
                    _assembler.Code.Bind(done); Write(result, target); return true;
                case IrOp.FloatAdd: case IrOp.FloatSubtract: case IrOp.FloatMultiply: case IrOp.FloatDivide:
                case IrOp.FloatSqrt: case IrOp.VectorAnd: case IrOp.VectorOr: case IrOp.VectorXor:
                    int left = Read(instruction.A, 0);
                    int right = instruction.B.IsNone ? 0 : Read(instruction.B, 1);
                    _assembler.FloatingArithmetic(instruction.Op, result.Type, target, left, right);
                    Write(result, target); return true;
                default: return false;
            }
        }
        internal void Copy(PhysicalCopy copy)
        {
            int target = copy.Destination.IsSpilled ? 0 : copy.Destination.Register;
            if (!copy.Constant.IsNone)
            {
                int source = Read(copy.Constant, target);
                if (source != target) _assembler.VectorMove(copy.Type, target, source);
            }
            else if (copy.Source.IsSpilled)
                _assembler.VectorMemory(copy.Type, true, target, _layout.Spills, copy.Source.SpillOffset);
            else if (copy.Source.Register != target) _assembler.VectorMove(copy.Type, target, copy.Source.Register);
            if (copy.Destination.IsSpilled)
                _assembler.VectorMemory(copy.Type, false, target, _layout.Spills, copy.Destination.SpillOffset);
        }
        internal void LoadHost(Value result, int address, MemoryAccess access)
        {
            ValueLocation location = _values.Allocation[result];
            int target = location.IsSpilled ? 0 : location.Register;
            _assembler.VectorMemory(result.Type, true, target, address, 0);
            if (access.BigEndian)
            {
                if (result.Type == DataType.V128) _assembler.ReverseVector(target, target);
                else
                {
                    _assembler.FloatingBits(true, result.Type, ArmEncoding.SecondScratch, target);
                    _assembler.Reverse(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, access.Bytes);
                    _assembler.FloatingBits(false, result.Type, target, ArmEncoding.SecondScratch);
                }
            }
            Write(result, target);
        }
        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, 0);
            if (access.BigEndian)
            {
                if (value.Type == DataType.V128)
                { _assembler.ReverseVector(0, source); source = 0; }
                else
                {
                    _assembler.FloatingBits(true, value.Type, ArmEncoding.SecondScratch, source);
                    _assembler.Reverse(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, access.Bytes);
                    _assembler.Store(ArmEncoding.SecondScratch, address, 0, access.Bytes);
                    return;
                }
            }
            _assembler.VectorMemory(value.Type, false, source, address, 0);
        }
        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Bytes(literal.Key.Type));
                _assembler.Code.Bind(literal.Value);
                if (literal.Key.Type == DataType.F32) _assembler.Code.UInt32((uint)literal.Key.Low);
                else
                {
                    _assembler.Code.UInt64(literal.Key.Low);
                    if (literal.Key.Type == DataType.V128) _assembler.Code.UInt64(literal.Key.High);
                }
            }
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal sealed class ArmCallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly ArmValueEmitter _values;
        private readonly ArmFloatingEmitter _floating;
        private readonly ArmControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly ArmAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes { get; }
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal ArmCallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            ArmValueEmitter values, ArmFloatingEmitter floating,
            ArmControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
            SpillBytes = HostAbi.Align(checked(preservation.SpillBytes +
                services.MaximumArgumentCount() * sizeof(ulong)), Limits.StorageAlignmentBytes);
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            if (instruction.Op != IrOp.Service) return false;
            ServiceCallSite site = _region.Calls[instruction.Auxiliary];
            ServiceDefinition definition = _services.Get(site.Service);
            var arguments = new NativeCallArgument[site.Arguments.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = NativeCallArgument.From(site.Arguments[i], definition.Parameters[i]);
            Emit(block, position, definition, arguments, instruction.Result,
                site.FaultExitMap, site.SuccessExitMap);
            return true;
        }

        internal void Emit(int block, int position, ServiceDefinition definition,
            ReadOnlySpan<NativeCallArgument> arguments, Value result,
            int faultMap, int successMap, int integerResultBytes = 0,
            bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length ||
                (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length)
                throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i])
                    throw Errors.Create(ErrorCode.Service);
            if (!result.IsNone && result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
            }
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(ulong));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            bool timing = definition.Effects.Timing != TimingEffects.None;
            if (timing)
            {
                _assembler.Store(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong));
                _assembler.Store(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong));
            }
            if (_layout.GuestFloatingEnvironment) SwapArmEnvironment(_assembler, _layout.Context, false);
            _assembler.MoveImmediate(ArmEncoding.Scratch, unchecked((ulong)definition.Address), true);
            _assembler.Call(ArmEncoding.Scratch);
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpcr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, false, ArmEncoding.Scratch);
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpsr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, true, ArmEncoding.Scratch);
            }
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
            {
                _assembler.Load(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
                _assembler.Load(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
            }
            if (!result.IsNone)
            {
                if (result.Type is DataType.F32 or DataType.F64)
                    _floating.Write(result, 0);
                else
                {
                    if (definition.Result is not (DataType.I32 or DataType.I64))
                        throw Errors.Create(ErrorCode.Service);
                    if (integerResultBytes != 0)
                        _assembler.Extend(0, 0, integerResultBytes, signedResult, result.Type == DataType.I64);
                    else if (definition.Result == DataType.I32 && result.Type == DataType.I64)
                        _assembler.Move(0, 0, false);
                    _values.WriteInteger(result, 0);
                }
            }
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(ulong), false, true);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
        }

        internal void EmitMemory(int block, int position, IrInstruction instruction)
        {
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
            var arguments = new NativeCallArgument[definition.Parameters.Length];
            arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
            Action? capture = null;
            Value result = load ? instruction.Result : Value.None;
            if (value.Type == DataType.V128)
            {
                result = Value.None;
                arguments[1] = NativeCallArgument.Buffer(_layout.Abi, BufferOffset);
                if (load)
                {
                    capture = () =>
                    {
                        ValueLocation target = _values.Allocation[value];
                        int register = target.IsSpilled ? 0 : target.Register;
                        _assembler.VectorMemory(DataType.V128, true, register, _layout.Spills, BufferOffset);
                        _floating.Write(value, register);
                    };
                }
                else
                {
                    int source = _floating.Read(value, 0);
                    _assembler.VectorMemory(DataType.V128, false, source, _layout.Spills, BufferOffset);
                }
            }
            else if (!load)
                arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }

        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            var sources = new NativeCallArgument[types.Length];
            int first = definition.WithContext ? 1 : 0;
            if (definition.WithContext) sources[0] = NativeCallArgument.Context(_layout.Abi);
            arguments.CopyTo(sources.AsSpan(first));
            var physical = new PhysicalCopy[types.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                NativeCallArgument argument = sources[i];
                if (argument.Kind == CallArgumentKind.Context)
                    physical[i] = new(types[i], Value.None, new(_layout.Context, Limits.NoIndex), default);
                else if (argument.Kind == CallArgumentKind.Value)
                {
                    Value value = argument.Value;
                    if (value.IsNone) throw Errors.Create(ErrorCode.Service);
                    if (value.Type != types[i])
                    {
                        if (Vector(value.Type) || Vector(types[i])) throw Errors.Create(ErrorCode.Service);
                        int source = _values.ReadInteger(value, ArmEncoding.Scratch);
                        int offset = checked(_preservation.SpillBytes + i * sizeof(ulong));
                        _assembler.Store(source, _layout.Spills, offset, Bytes(types[i]));
                        physical[i] = new(types[i], Value.None, new(Limits.NoIndex, offset), default);
                    }
                    else
                    {
                        Value constant = _values.IsConstant(value, out _, out _) ? value : Value.None;
                        physical[i] = new(types[i], constant,
                            constant.IsNone ? _values.Allocation[value] : default, default);
                    }
                }
                else if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                }
                else throw Errors.Create(ErrorCode.Service);
            }

            // Stack arguments are written before any argument register is overwritten.
            for (int i = 0; i < sources.Length; i++)
            {
                ArgumentLocation location = locations[i];
                if (location.Register >= 0) continue;
                int offset = checked(location.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (offset < 0 || offset > _layout.OutgoingBytes - location.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (sources[i].Kind == CallArgumentKind.SpillAddress)
                {
                    ArgumentAddress(ArmEncoding.Scratch, sources[i].Offset);
                    _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, sizeof(ulong));
                }
                else
                {
                    PhysicalCopy source = physical[i];
                    if (Vector(types[i]))
                    {
                        ReadVectorSource(source, 0);
                        _assembler.VectorMemory(types[i], false, 0, Limits.Arm64StackRegister, offset);
                    }
                    else
                    {
                        ReadIntegerSource(source, ArmEncoding.Scratch);
                        _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, Bytes(types[i]));
                    }
                }
            }
            var moves = new List<PhysicalCopy>();
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind != CallArgumentKind.SpillAddress)
                    moves.Add(physical[i] with { Destination = new(locations[i].Register, Limits.NoIndex) });
            foreach (PhysicalCopy copy in ParallelCopies.SchedulePhysical(moves.ToArray(), _preservation.CopyScratchOffset))
            {
                if (Vector(copy.Type)) _floating.Copy(copy);
                else _values.CopyInteger(copy);
            }
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind == CallArgumentKind.SpillAddress)
                    ArgumentAddress(locations[i].Register, sources[i].Offset);
        }

        private void ArgumentAddress(int destination, int offset)
        {
            if (offset <= ArmEncoding.ImmediateMaximum)
                _assembler.AddImmediate(destination, _layout.Spills, offset, true);
            else
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)offset, true);
                _assembler.Arithmetic(IrOp.Add, destination, _layout.Spills, ArmEncoding.ThirdScratch, true);
            }
        }

        private void ReadIntegerSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _values.ReadInteger(source.Constant, target);
                if (register != target) _assembler.Move(target, register, source.Type == DataType.I64);
            }
            else if (source.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, source.Source.SpillOffset,
                    Bytes(source.Type), false, source.Type == DataType.I64);
            else _assembler.Move(target, source.Source.Register, source.Type == DataType.I64);
        }
        private void ReadVectorSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _floating.Read(source.Constant, target);
                if (register != target) _assembler.VectorMove(source.Type, target, register);
            }
            else if (source.Source.IsSpilled)
                _assembler.VectorMemory(source.Type, true, target, _layout.Spills, source.Source.SpillOffset);
            else _assembler.VectorMove(source.Type, target, source.Source.Register);
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }


    internal sealed class ArmMemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly ArmFloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal ArmMemoryEmitter(IrRegion region, HostLayout layout,
            ArmValueEmitter values, ArmFloatingEmitter floating,
            GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
        {
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            bool load = instruction.Op == IrOp.LoadMemory;
            if (!load && instruction.Op != IrOp.StoreMemory) return false;
            Value value = load ? instruction.Result : instruction.B;
            bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            int spaceIndex = _memory.SpaceIndex(access.Space);
            MemorySpaceSpec space = _memory.Space(spaceIndex);
            int slow = _assembler.Code.Label();
            int resume = _assembler.Code.Label();
            _paths.Add(new(slow, resume, block, position, instruction));
            ResolveAddress(instruction.A, access, spaceIndex, space, !load, slow);
            if (vector)
            {
                if (load) _floating.LoadHost(instruction.Result, ArmEncoding.Scratch, access);
                else _floating.StoreHost(instruction.B, ArmEncoding.Scratch, access);
            }
            else if (load) Load(instruction.Result, access);
            else Store(instruction.B, access);
            _assembler.Code.Bind(resume);
            return true;
        }

        internal void EmitColdPaths()
        {
            foreach (SlowPath path in _paths)
            {
                _assembler.Code.Bind(path.Label);
                _slow(path.Block, path.Position, path.Instruction);
                _assembler.Jump(path.Resume);
            }
        }

        // X16 returns the host address. X17 and X15 are reserved temporary registers.
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            Address(guest);
            if (space.AddressBits < Limits.AddressBits)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.Scratch, space.AddressBits, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            if (access.Alignment != 1)
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(access.Alignment - 1), true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
                    ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            _assembler.Load(ArmEncoding.SecondScratch, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root), sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                Address(guest);
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (shift != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.Scratch, ArmEncoding.Scratch, shift, true);
                _assembler.Extend(ArmEncoding.Scratch, ArmEncoding.Scratch, sizeof(byte), false, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.Scratch,
                    ArmEncoding.Scratch, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, ArmEncoding.SecondScratch,
                    ArmEncoding.SecondScratch, ArmEncoding.Scratch, true);
                _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, 0, sizeof(ulong), false, true);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(ArmEncoding.Scratch, ArmEncoding.SecondScratch, MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(required | PageAccess.Device), false);
            _assembler.Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)required, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, MemoryOffsets.Backing, sizeof(ulong), false, true);
            Address(guest);
            if (space.PageMask == 0) _assembler.MoveImmediate(ArmEncoding.Scratch, 0, false);
            else
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, space.PageMask, true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
            }
            _assembler.AddImmediate(ArmEncoding.Scratch, ArmEncoding.Scratch, access.Bytes, true);
            _assembler.Load(ArmEncoding.ThirdScratch, ArmEncoding.SecondScratch, MemoryOffsets.Length, sizeof(uint), false, true);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
            _assembler.Jump(slow, ArmEncoding.AboveCondition);
            _assembler.AddImmediate(ArmEncoding.Scratch, ArmEncoding.Scratch, access.Bytes, true, subtract: true);
            if (write)
            {
                _assembler.Load(ArmEncoding.ThirdScratch, ArmEncoding.SecondScratch, MemoryOffsets.Flags, sizeof(uint), false, false);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, false);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, MemoryOffsets.Host, sizeof(ulong), false, true);
            _assembler.Arithmetic(IrOp.Add, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, true);
        }

        private void Address(Value value)
        {
            int source = _values.ReadInteger(value, ArmEncoding.Scratch);
            if (source != ArmEncoding.Scratch)
                _assembler.Move(ArmEncoding.Scratch, source, value.Type == DataType.I64);
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? ArmEncoding.SecondScratch : destination.Register;
            _assembler.Load(register, ArmEncoding.Scratch, 0, access.Bytes, false, result.Type == DataType.I64);
            if (access.BigEndian && access.Bytes > sizeof(byte)) _assembler.Reverse(register, register, access.Bytes);
            if (access.Signed)
                _assembler.Extend(register, register, access.Bytes, true, result.Type == DataType.I64);
            _values.WriteInteger(result, register);
        }

        private void Store(Value value, MemoryAccess access)
        {
            int source = _values.ReadInteger(value, ArmEncoding.SecondScratch);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != ArmEncoding.SecondScratch)
                    _assembler.Move(ArmEncoding.SecondScratch, source, value.Type == DataType.I64);
                source = ArmEncoding.SecondScratch;
                _assembler.Reverse(source, source, access.Bytes);
            }
            _assembler.Store(source, ArmEncoding.Scratch, 0, access.Bytes);
        }
    }

    internal static CompiledRegionImage CompileArmRegion(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 ||
            HostTarget.Current.Architecture != HostArchitecture.Arm64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.Arm64Values, AbiRegisters.Arm64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new ArmAssembler();
        var values = new ArmValueEmitter(region, layout, allocation, assembler);
        var floating = new ArmFloatingEmitter(region, layout, values);
        var control = new ArmControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new ArmCallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, assembler.Finish);
        return new(region, image, calls.SpillBytes);

        void Materialize(StateBinding binding)
        {
            var store = new IrInstruction(IrOp.StoreState, Value.None, binding.Value,
                Value.None, Value.None, Auxiliary: binding.Field);
            if (!values.TryEmit(store) && !floating.TryEmit(store))
                throw Errors.Create(ErrorCode.Graph);
        }
        void Phi(int predecessor, int successor)
        {
            CopyRequest[] copies = ParallelCopies.PhiEdge(region, predecessor, successor);
            foreach (PhysicalCopy copy in ParallelCopies.Schedule(copies, allocation,
                value => values.IsConstant(value, out _, out _), preservation.CopyScratchOffset))
            {
                if (copy.Type is DataType.F32 or DataType.F64 or DataType.V128) floating.Copy(copy);
                else values.CopyInteger(copy);
            }
        }
    }

    internal static NativeImage EmitArmMissing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new ArmAssembler();
        assembler.MoveImmediate(ArmEncoding.Scratch, (uint)ExitReason.CodeMissing, false);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, assembler.Finish);
    }


    internal sealed class Arm64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal Arm64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.Arm64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitArmEntry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitArmMissing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileArmRegion(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }

}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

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

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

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

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Clock.cs`

```csharp
using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static class ExecutionClock
    {
        internal static ulong Uncommitted(NativeContext* context)
        {
            Check(context);
            if (context->Committed > context->Executed) throw Errors.Create(ErrorCode.State);
            return context->Executed - context->Committed;
        }

        // The frontend first advances its hardware by this many CPU cycles.
        internal static void MarkCommitted(NativeContext* context, ulong cycles)
        {
            if (cycles > Uncommitted(context)) throw Errors.Create(ErrorCode.State);
            context->Committed = checked(context->Committed + cycles);
        }

        internal static void AddCycles(NativeContext* context, ulong cycles)
        {
            Check(context);
            context->Executed = checked(context->Executed + cycles);
            context->Budget = cycles >= context->Budget ? 0 : context->Budget - cycles;
            SetDeadline(context, context->Budget == 0);
        }

        // Distance is supplied by the frontend after handling observable events.
        // Its unit is the CPU-cycle unit used by the emitted IR.
        internal static void Schedule(NativeContext* context, ulong distance)
        {
            Check(context);
            ulong caller = context->Executed >= context->RunLimit
                ? 0 : context->RunLimit - context->Executed;
            context->Budget = Math.Min(caller, distance);
            SetDeadline(context, context->Budget == 0);
        }

        private static void SetDeadline(NativeContext* context, bool required)
        {
            ref int flags = ref context->PendingFlags;
            bool pending = (Volatile.Read(ref flags) & (int)Pending.Deadline) != 0;
            if (pending == required) return;
            if (required) Interlocked.Or(ref flags, (int)Pending.Deadline);
            else Interlocked.And(ref flags, ~(int)Pending.Deadline);
        }

        private static void Check(NativeContext* context)
        {
            if (context == null) throw Errors.Create(ErrorCode.Session);
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IDisposable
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
        private bool _running;
        private bool _disposed;

        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters)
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
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi));
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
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
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(state);
            if (_running || _execution.IsExecuting || stateBytes != _stateBytes ||
                budget > long.MaxValue || _frontend.Identity != _identity || _frontend.StateBytes != _stateBytes)
                throw Errors.Create(ErrorCode.Session);
            if (_layout.GuestFloatingEnvironment) floating.Validate(_layout.Target);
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
                return _backend.Publish(_arena!, compiled.Image, compiled.SpillBytes, _services);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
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

        internal void Signal(Pending pending) => _execution.Signal(pending);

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

Le retour expose les cycles exécutés et ceux déjà transmis au matériel. Le propriétaire de la puce applique les cycles restants à son ordonnanceur avant la prochaine exécution. Le runtime conserve les compteurs lors d’une compilation à froid entre deux entrées natives. Ses domaines indexent directement les blocs par PC ; un changement de mode, de variante, de vue mémoire ou de continuation sélectionne un autre domaine. Les handles empruntés restent la propriété de l’appelant et sont uniquement retenus pendant `Run()`.

