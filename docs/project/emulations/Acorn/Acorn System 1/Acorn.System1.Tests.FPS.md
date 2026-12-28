# Acorn System 1 — FPS et temps d’exécution

[Référentiel Acorn · AcornSystem1](../../Tests.Machines.FPS.Reference.md#acornsystem1) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

Acorn System 1, carte Keypad6502, RAM 1 Kio, moniteur 512 octets et afficheur hexadécimal à huit chiffres.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | N/A | N/A | N/A | N/A | N/A | N/A |
| Astra 6.3 · afficheur sans trame vidéo | 40bec9730f + worktree | N/A | N/A | N/A | N/A | N/A | N/A |

## Temps par puce et par circuit

Cette carte utilise un afficheur numérique. Un relevé par trame vidéo est sans objet.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Carte | Afficheur à huit chiffres | ms/trame | N/A | N/A |
| 6502, INS8154 | Temps individuel non isolé | — | — | — |
