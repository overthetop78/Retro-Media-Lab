# VLSI VL86C310 — VIDC

## Identification et classement

Le fabricant est **VLSI Technology**, le concepteur Acorn. Le manuel constructeur identifie le contrôleur vidéo et audio sous la référence **VL86C310 (VIDC)** : [VLSI, Acorn RISC Machine Family Data Manual, 1990](https://bitsavers.org/pdf/acorn/VTI_ARM_Databook_1990.pdf). Archimedes désigne les machines utilisatrices.

Le composant est déplacé de `Video/Acorn/Archimedes/VIDC/` vers `Video/VLSI/VIDC/`. Types : `Vidc`, `VidcFifo`, `VidcConstants`, `IVidc`, `IVidcFifo`. Les noms de fichiers suivent la convention à points ; les consommateurs ARM250 et AcornEmu et les tests utilisent le nouveau namespace. Les valeurs et le format du contexte sauvegardé restent identiques. Les noms figurant dans les anciennes piles de profilage décrivent le binaire historique.

## A1 — Tables audio et vidéo

Référence source : `757c535b0`. Quatre tableaux privés initialisés une fois remplacent la matérialisation répétée des quatre spans. L’API expose toujours des spans en lecture seule. Le DAC, les poids, les divisions signées et le pipeline ne sont pas modifiés.

### Mesure intrinsèque initiale

Windows x64, .NET 10 ; même exécutable de mesure Release, delegates liés aux vraies méthodes des DLL Chips Debug/Release. Réflexion utilisée seulement pour préparer les delegates et les oracles, hors chronométrage. Neuf fenêtres de 1 000 000 appels après 100 000 appels de chauffe ; médianes ci-dessous. Le coût inclut l’appel du delegate. Charge hôte non contrôlée.

| Opération | Debug avant | Debug après | Release avant | Release après |
|---|---:|---:|---:|---:|
| PixelHalfClocks | 74,961 ns | 11,722 ns | 11,112 ns | 5,855 ns |
| DisplayOffsets | 71,252 ns | 10,832 ns | 10,915 ns | 5,423 ns |
| LeftStereoWeights | 71,139 ns | 10,418 ns | 10,927 ns | 4,955 ns |
| RightStereoWeights | 70,734 ns | 9,502 ns | 4,563 ns | 5,271 ns |
| SampleSound | 162,093 ns | 39,925 ns | 3,252 ns | 4,240 ns |

Allocations mesurées en Debug : **72 → 0 octet/getter**, **144 → 0 octet/SampleSound** ; zéro dans les deux versions Release. Les quatre tableaux sont alloués une fois à l’initialisation, hors boucle.

Le premier relevé Release montre une transition de tiering parmi les fenêtres. Un contrôle A/B/B/A avec `DOTNET_TieredCompilation=0` donne pour SampleSound : A1 4,052 ns, B1 4,545 ns, B2 4,600 ns, A2 4,424 ns. Le gain Debug est net (**−75,37 %** pour SampleSound), mais **aucun gain Release n’est établi** : ce contrôle indique au contraire un surcoût intrinsèque possible d’environ 8 % entre moyennes A et B. La décision définitive attend la comparaison machine ; ces chiffres ne sont pas des gains FPS.

### Validation

- 2 048 combinaisons code DAC/position stéréo : résultats gauche et droite exacts avant et après.
- Tests VIDC existants : **18/18 Debug et 18/18 Release**, incluant audio, DMA, palette, timing vidéo et changement de profondeur.
- Compilation AcornEmu Debug après déplacement : réussie, zéro avertissement et zéro erreur.
- Le projet Chips.Tests complet est bloqué par des références SH-2 obsolètes (`SH2.Compilation`/`Sh2NativeDispatch`) indépendantes de cette intervention. Les mêmes tests VIDC ont été compilés isolément, sans modifier leurs assertions ni les fichiers SH-2.

Restent : validation après déplacement en Release, comparaison machine Archimedes/A3010, décision de conservation et nettoyage des nouveaux instruments temporaires.
