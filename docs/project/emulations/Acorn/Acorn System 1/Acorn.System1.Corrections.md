# Acorn System 1 — limites du protocole FPS

Statut au 19 décembre 2026 : machine exclue de la campagne FPS actuelle sur décision utilisateur. Sa ligne reste conservée dans le tableau. Les constats ci-dessous constituent l historique ; aucun test ni média supplémentaire n est attendu pour cette campagne.

Le montage Keypad6502 possède le moniteur 512 octets, 1 Kio de RAM CPU, l'INS8154, le clavier et l'afficheur à huit chiffres. `AcornSystemMachine` instancie `SystemHexDisplay`, pas `SystemVideo`. `RunFrame()` utilise alors `_clock / PresentationRate` et renvoie le rendu des LED ; ce compteur de présentations logicielles n'est pas un compteur de champs CRTC. `VideoFramesPerSecond` est nul.

Sources : `AcornSystemMachine.cs`, `SystemHexDisplay.cs` et `docs/machines/Acorn/Acorn System/System 1/validation.md`. Les anciennes mesures sont explicitement nommées présentations/s, pas FPS vidéo.

Le code courant est revérifié : Keypad6502 instancie SystemHexDisplay, sans SystemVideo, et VideoFramesPerSecond ne fournit pas de cadence vidéo. Les six cellules FPS sont donc N/A (métrique vidéo non applicable), et non une panne technique. Aucun compteur de présentations LED n est substitué aux images émulées. Aucun défaut d'émulation ni correction de production n'est déduit de cette absence de CRTC. Une campagne cycles/s ou présentations LED/s serait une mesure distincte.
