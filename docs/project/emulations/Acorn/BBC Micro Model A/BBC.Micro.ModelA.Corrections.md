# BBC Micro Model A — corrections à effectuer

## Pourquoi le passage Debug dynarec est-il interrompu ?

Le build Debug du commit `3f5bed545` réussit sans erreur ni avertissement. L’interpréteur a produit son résultat dans le référentiel. Le dynarec franchit la chauffe puis échoue pendant la mesure : `The native execution capacity is insufficient` dans CodeArena.Allocate, appelé par NativeRuntime.Install.

Le [document Common](../../../../chips/Common/Dynarec.Common.Problemes.Corrections.md) décrit le défaut de récupération et le code appliqué. Le [document 6502](../../../../chips/CPU/MOS/Mos6502/Mos6502.Compilation.Corrections.md) distingue la capacité fournie par la puce de sa limite en nombre de bindings. Aucune modification de la board n’est proposée.

La récupération de capacité Common est appliquée sur autorisation utilisateur. La case FPS Debug dynarec reste vide ; un nouveau build et les passages FPS doivent valider la correction. Aucune modification de la board pour ce lot.
