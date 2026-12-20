# Dynarec commun — corrections

Commit `f933fe0268`. Constat de compilation du 21 décembre 2026 pendant la préparation du banc BBC Micro Model A. Les anciennes propositions relatives au moteur remplacé sont retirées de ce document. La correction suivante est appliquée sur instruction utilisateur ; la nouvelle compilation suit le commit demandé.

## Pourquoi NativeCallArgument produit-il cinq erreurs de compilation ?

Les deux fichiers suivants déclarent exactement le même record imbriqué dans la même classe partielle `Dynarec` :

- `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs` : ligne 751.
- `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs` : ligne 1010.

Ils sont compilés dans le même projet. Les messages CS0102, CS8863 et les trois CS0111 sont les conséquences de ce seul doublon. Le contenu des deux déclarations est identique ; il ne s'agit pas de deux conventions d'appel différentes.

## Quel code supprimer ?

Supprimer uniquement cette déclaration du fichier x86 :

```csharp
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
```

Aucun code ne remplace ce bloc. Conserver intégralement la déclaration identique du fichier x64 : les émetteurs x86 et x64 emploient alors l'unique type `Dynarec.NativeCallArgument` déjà disponible dans leur classe partielle commune. Le fichier x64 contenant cette déclaration fait partie des sources du projet pour toutes les architectures ; son contenu n'est pas protégé par une condition de compilation x64.

Les méthodes `From`, `Context` et `Buffer`, la sélection de taille du pointeur par `HostAbi` et tous les appels des deux émetteurs restent inchangés. Cette suppression de doublon ne demande aucun changement des puces ni des conventions d'appel.

Correction appliquée ; la nouvelle compilation doit encore la vérifier. D'autres erreurs pourront devenir visibles après correction des premières déclarations ; aucun fonctionnement ou gain de performance n'est revendiqué.


## Corrections faites avant reprise du build

Les remplacements de signatures Builder par RegionBuilder dans le 6502 et le 6809, la déclaration IM68000NativeServices dans le frontend 68000 et le retrait du doublon x86 NativeCallArgument sont appliqués. La déclaration partagée existante reste inchangée. Aucun autre algorithme ni opération du moteur n’est modifié dans ce lot. La compilation et les mesures suivent le commit demandé.
