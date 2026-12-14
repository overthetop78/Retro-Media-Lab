# Maple — sécurisation et copies groupées des trames

Les mesures du premier lot sont conservées ci-dessous. Le complément au contrôle de `0245ea4ca`, en fin de document, supprime ensuite les 104 octets par lecture de `MapleSegaController` et traite la réponse DMA vide en mode strict.

## Référence et périmètre

Validation du 14 décembre 2026. Référence avant modification : `5aad9d47b6ec284d1d2f66b1df75a56d735dc0a8`. Après : worktree issu de cette référence, décrit ci-dessous ; aucun commit automatique.

Les propositions des lots 1 et 1.2 sont conservées dans `Maple.Frames.Plan.md`. L'architecture reste inchangée : contrôleur DMA dans Holly, bus et périphériques Maple/MIE/JVS/RFID dans SegaEmu. Aucun fichier SH-4 n'est modifié.

## Corrections réalisées

- `MapleMessage` conserve sa disposition de 1 024 octets et son payload maximal de 1 020 octets. Les écritures et lectures typées sont bornées ; le remplissage d'alignement est remis à zéro.
- Les primitives de lecture et d'écriture contrôlent leurs capacités avant de déplacer les pointeurs ou compteurs. Les copies de blocs et le remplissage des chaînes sont groupés. La conversion historique de chaque caractère vers un octet est conservée.
- Les longueurs DMA nulles, tronquées, excessives ou non alignées sont rejetées. Une véritable structure entrante de 1 Ko, initialisée sur la pile, protège les consommateurs qui transmettent la structure entière. Le décodeur ne reçoit que le payload annoncé et présent. Les pointeurs temporaires sont détachés dans les blocs finally.
- Holly contrôle la longueur de réponse avant toute lecture de son buffer. Les callbacks Raw, externes et stateful sont contrôlés, y compris les longueurs négatives. Les deux derniers écrivent directement dans le buffer borné sans copie intermédiaire.
- Le MIE initialise lui aussi les limites, conserve ses réponses multiples et contrôle les fragments et adresses du firmware avant copie. Le firmware mutable devient propre à chaque instance ; l'identifiant constant reste partagé.
- Le validateur MIE vérifie les accès directs, les commandes groupées et l'EEPROM avant les effets de ces commandes. Les envois JVS simples évitent la copie temporaire ; les répétitions combinées sont bornées. Les capacités des en-têtes JVS de deux ou trois octets sont distinguées.
- Les réponses RFID sont contrôlées avant leur permutation. La permutation par masques est conservée après comparaison locale avec la version par octets.
- Les diagnostics techniques et les constantes ajoutées sont regroupés sous Constants. Aucun texte d'interface ni traduction supplémentaire n'est introduit.

Le choix de `MDRE_TransmitAgain` pour une trame malformée et la remise à zéro des octets de remplissage sont les stratégies de sécurisation proposées. Leur conformité matérielle exacte n'est pas certifiée par ces tests. La signature unsafe de RawDma impose toujours au raccordement de fournir un véritable buffer de réponse de 1 024 octets ; un contrôle après callback ne peut pas empêcher un callback externe unsafe d'écrire au-delà de cette mémoire.

## Correction des cinq échecs DMA

Le test synthétique démarrait le DMA sans initialiser SB_MDAPRO. Au reset, la valeur `0x7F00` conserve une plage fermée ; le rejet MapleOverrun était donc cohérent avec les protections actives.

Le test programme désormais `0x6155007F` dans SB_MDAPRO avant de lancer les commandes, comme la séquence d'initialisation du manuel Sega. Les résultats attendus, contrôles d'interruption, changements d'état et tests de dépassement en fin de mémoire restent inchangés. Aucun fallback ni assouplissement de protection n'est ajouté au contrôleur.

Un test Holly autonome vérifie que la plage de reset interdit encore l'écriture, qu'une signature incorrecte ne la modifie pas et qu'une programmation valide permet ensuite le transfert. Les tests utilisant les états matériels statiques Sega sont réunis dans la collection Dreamcast boot, non parallèle, pour éviter leurs interférences. La refonte des états statiques de production ne fait pas partie de cette correction des tests.

Sources : [manuel Sega Dreamcast/Dev.Box System Architecture, p. 79](https://segaretro.org/images/7/78/DreamcastDevBoxSystemArchitecture.pdf#page=79), [contrôle de protection et reset de Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/maple/maple_if.cpp).

## Validation fonctionnelle

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation Emulation.Sega | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests Holly | 58/58 | 58/58 |
| Tests Maple, VMU et routage hôte | 191/191 | 191/191 |

Les 41 nouveaux cas Maple couvrent la taille binaire, les bornes, l'alignement, les lectures et écritures invalides, les callbacks externes, les longueurs annoncées, la structure entrante complète, les réponses MIE multiples, le firmware par instance et les commandes JVS tronquées. Les cas de capacité maximale utilisent une véritable carte JVS existante. Les tests évitent tout fichier EEPROM en configurant le raccordement de test et restaurent les paramètres empruntés. Quatre nouveaux cas Holly couvrent les longueurs retournées et la protection au reset.

Les avertissements existants du projet LocalEmulationTests sont distincts des compilations de production ci-dessus. Aucun diagnostic ou test n'est désactivé. Les difficultés de montage initial des nouveaux tests ont été corrigées dans leurs fixtures : le MIE ne dispose pas automatiquement d'un stockage hôte et une configuration esclave n'instancie pas de carte JVS.

## Protocole des mesures

Windows 10.0.26300, AMD Ryzen 7 5700X, processus x64, SDK .NET 10.0.401. Le runtime de test annoncé par VSTest est .NET 10.0.16. Même exécutable de mesure et mêmes références de configuration avant/après ; les DLL de production sont échangées entre les processus, sans reconstruire la référence.

`DOTNET_TieredCompilation=0` dans les deux versions. Pour chaque configuration : ordre A/B/B/A, un processus par passage, 20 000 appels de chauffe par opération, puis sept échantillons de 100 000 appels. Les deux passages de chaque version fournissent quatorze échantillons. Les tableaux rapportent la médiane de ces quatorze échantillons ; le gain de temps vaut `(avant - après) / avant × 100`. Une valeur négative est un surcoût.

Le banc utilise les vraies primitives Maple et le contrôleur Holly par instance. Pour les primitives unitaires, un périphérique de mesure initialise des buffers épinglés et remet les compteurs à zéro ; ces coûts font partie de chaque mesure. L'identification et la lecture d'état utilisent le contrôleur Sega existant avec le même état d'entrée. Les mesures Holly exécutent des tables de une ou quatre demandes d'identification, publient les réponses à travers le callback planifié et vérifient l'absence d'erreur DMA. Le temps hôte de la vérification et de l'empreinte est inclus.

Les 33 résultats comparés concordent avant/après dans les deux configurations. Les réponses RawDma, MIE et RFID sont empreintées sur l'intégralité des octets retournés ; les primitives vérifient leurs valeurs et compteurs observés. Cela ne constitue pas un oracle exhaustif pour toutes les cartes JVS. La première validation était intrinsèque ; le complément machine demandé ensuite est consigné à la fin de ce document.

Le banc et ses références temporaires ont été classés sous `artifacts/Tests_Chips/Controllers/Sega/Holly/Maple`, avec Baseline/Debug, Baseline/Release, Current/Debug, Current/Release, Benchmarks et Results. Ils sont supprimés après consolidation du présent document. Aucun fichier temporaire n'est nécessaire pour lire les résultats ci-dessous.

## Résultats avant/après

### Debug

| Opération | Avant (ns) | Après (ns) | Gain de temps | Octets/op avant → après |
| --- | ---: | ---: | ---: | ---: |
| PushData.4 | 55.77 | 68.65 | -23.11 % | 0.00 → 0.00 |
| PushData.32 | 55.77 | 67.69 | -21.38 % | 0.00 → 0.00 |
| PushData.128 | 63.16 | 77.33 | -22.43 % | 0.00 → 0.00 |
| PushData.512 | 73.01 | 76.28 | -4.47 % | 0.00 → 0.00 |
| PushData.1020 | 76.72 | 81.91 | -6.77 % | 0.00 → 0.00 |
| ReadData.8 | 31.20 | 44.27 | -41.88 % | 0.00 → 0.00 |
| ReadData.16 | 35.57 | 43.23 | -21.53 % | 0.00 → 0.00 |
| ReadData.32 | 34.61 | 43.49 | -25.65 % | 0.00 → 0.00 |
| ReadData.64 | 35.36 | 44.85 | -26.85 % | 0.00 → 0.00 |
| Read.8 | 23.58 | 22.73 | 3.58 % | 0.00 → 0.00 |
| Write.8 | 25.84 | 25.54 | 1.16 % | 0.00 → 0.00 |
| Read.16 | 22.33 | 23.62 | -5.81 % | 0.00 → 0.00 |
| Write.16 | 26.08 | 26.27 | -0.72 % | 0.00 → 0.00 |
| Read.32 | 21.85 | 23.51 | -7.59 % | 0.00 → 0.00 |
| Write.32 | 25.04 | 25.99 | -3.79 % | 0.00 → 0.00 |
| RBytes.16 | 128.79 | 43.12 | 66.52 % | 0.00 → 0.00 |
| WBytes.16 | 112.50 | 50.34 | 55.25 % | 0.00 → 0.00 |
| RBytes.32 | 232.45 | 44.23 | 80.97 % | 0.00 → 0.00 |
| WBytes.32 | 202.69 | 50.13 | 75.27 % | 0.00 → 0.00 |
| RBytes.128 | 730.76 | 46.87 | 93.59 % | 0.00 → 0.00 |
| WBytes.128 | 639.58 | 54.84 | 91.43 % | 0.00 → 0.00 |
| RBytes.512 | 2774.70 | 65.02 | 97.66 % | 0.00 → 0.00 |
| WBytes.512 | 2401.97 | 73.90 | 96.92 % | 0.00 → 0.00 |
| RBytes.1020 | 5487.56 | 61.73 | 98.88 % | 0.00 → 0.00 |
| WBytes.1020 | 4783.11 | 68.43 | 98.57 % | 0.00 → 0.00 |
| WString.30 | 147.94 | 59.71 | 59.64 % | 0.00 → 0.00 |
| WString.60 | 229.25 | 56.84 | 75.20 % | 0.00 → 0.00 |
| RawDma.Identification | 836.01 | 737.26 | 11.81 % | 0.00 → 0.00 |
| RawDma.Condition | 307.14 | 372.88 | -21.40 % | 104.00 → 104.00 |
| Mie.Identity | 4500.94 | 4443.29 | 1.28 % | 120.00 → 120.00 |
| Rfid.Unknown | 4190.31 | 4370.55 | -4.30 % | 184.00 → 184.00 |
| Holly.1 | 1600.53 | 1554.06 | 2.90 % | 0.00 → 0.00 |
| Holly.4 | 4416.90 | 4154.51 | 5.94 % | 0.00 → 0.00 |

Dispersion : minimum / moyenne / maximum des quatorze échantillons (ns/op).

| Opération | Avant | Après |
| --- | ---: | ---: |
| PushData.4 | 55.27 / 62.67 / 138.85 | 58.19 / 70.40 / 99.88 |
| PushData.32 | 55.03 / 59.64 / 85.34 | 58.10 / 71.27 / 109.76 |
| PushData.128 | 62.58 / 63.93 / 71.87 | 63.13 / 79.53 / 131.68 |
| PushData.512 | 70.40 / 75.39 / 88.42 | 71.14 / 78.71 / 100.70 |
| PushData.1020 | 76.01 / 79.50 / 97.77 | 75.44 / 83.83 / 101.56 |
| ReadData.8 | 31.15 / 33.91 / 48.88 | 42.21 / 45.79 / 62.37 |
| ReadData.16 | 34.46 / 38.20 / 50.26 | 42.44 / 47.52 / 63.15 |
| ReadData.32 | 34.24 / 36.71 / 55.98 | 42.63 / 50.60 / 124.72 |
| ReadData.64 | 34.22 / 38.43 / 57.91 | 43.29 / 46.51 / 58.69 |
| Read.8 | 22.85 / 23.65 / 25.43 | 22.34 / 24.51 / 40.54 |
| Write.8 | 23.76 / 26.51 / 33.44 | 24.48 / 25.62 / 27.76 |
| Read.16 | 21.99 / 24.63 / 43.70 | 22.97 / 25.58 / 41.60 |
| Write.16 | 23.10 / 27.06 / 36.36 | 24.53 / 28.86 / 41.37 |
| Read.32 | 21.74 / 23.61 / 40.24 | 22.72 / 26.03 / 44.98 |
| Write.32 | 23.15 / 26.43 / 34.90 | 24.60 / 26.64 / 30.78 |
| RBytes.16 | 116.40 / 130.01 / 159.13 | 42.61 / 46.89 / 69.26 |
| WBytes.16 | 109.17 / 117.86 / 144.48 | 49.16 / 53.45 / 65.11 |
| RBytes.32 | 204.65 / 259.93 / 441.31 | 43.22 / 47.83 / 69.09 |
| WBytes.32 | 179.96 / 202.98 / 223.29 | 49.06 / 54.08 / 66.64 |
| RBytes.128 | 699.46 / 731.74 / 775.58 | 43.92 / 67.58 / 171.60 |
| WBytes.128 | 600.85 / 642.03 / 696.19 | 52.71 / 60.40 / 80.69 |
| RBytes.512 | 2714.32 / 2816.80 / 3229.12 | 55.17 / 65.08 / 81.93 |
| WBytes.512 | 2332.16 / 2421.18 / 2522.21 | 60.07 / 88.00 / 236.07 |
| RBytes.1020 | 5400.50 / 5503.12 / 5637.68 | 59.15 / 64.63 / 83.56 |
| WBytes.1020 | 4709.31 / 4855.02 / 5859.55 | 65.70 / 71.11 / 86.41 |
| WString.30 | 136.19 / 149.80 / 177.34 | 58.35 / 64.28 / 91.82 |
| WString.60 | 219.28 / 237.92 / 284.15 | 54.23 / 58.62 / 79.16 |
| RawDma.Identification | 802.02 / 856.39 / 930.10 | 710.12 / 744.62 / 802.15 |
| RawDma.Condition | 262.99 / 319.34 / 424.51 | 337.75 / 375.99 / 413.69 |
| Mie.Identity | 4407.68 / 4534.60 / 4805.81 | 4341.40 / 4494.01 / 4943.27 |
| Rfid.Unknown | 4109.75 / 4250.95 / 4525.02 | 4268.81 / 4405.01 / 4761.95 |
| Holly.1 | 1500.32 / 1615.70 / 1909.80 | 1507.41 / 1561.74 / 1636.73 |
| Holly.4 | 4203.72 / 4518.66 / 5317.74 | 4027.77 / 4161.14 / 4496.95 |

### Release

| Opération | Avant (ns) | Après (ns) | Gain de temps | Octets/op avant → après |
| --- | ---: | ---: | ---: | ---: |
| PushData.4 | 15.90 | 15.60 | 1.88 % | 0.00 → 0.00 |
| PushData.32 | 15.97 | 18.13 | -13.50 % | 0.00 → 0.00 |
| PushData.128 | 15.88 | 16.75 | -5.47 % | 0.00 → 0.00 |
| PushData.512 | 21.23 | 22.29 | -4.97 % | 0.00 → 0.00 |
| PushData.1020 | 28.08 | 28.90 | -2.93 % | 0.00 → 0.00 |
| ReadData.8 | 14.51 | 14.53 | -0.14 % | 0.00 → 0.00 |
| ReadData.16 | 18.68 | 17.15 | 8.18 % | 0.00 → 0.00 |
| ReadData.32 | 17.77 | 17.16 | 3.46 % | 0.00 → 0.00 |
| ReadData.64 | 17.80 | 17.05 | 4.21 % | 0.00 → 0.00 |
| Read.8 | 4.67 | 4.73 | -1.24 % | 0.00 → 0.00 |
| Write.8 | 5.65 | 5.74 | -1.53 % | 0.00 → 0.00 |
| Read.16 | 4.86 | 4.75 | 2.32 % | 0.00 → 0.00 |
| Write.16 | 5.54 | 5.74 | -3.52 % | 0.00 → 0.00 |
| Read.32 | 5.32 | 4.77 | 10.29 % | 0.00 → 0.00 |
| Write.32 | 5.45 | 5.66 | -3.85 % | 0.00 → 0.00 |
| RBytes.16 | 22.16 | 8.10 | 63.46 % | 0.00 → 0.00 |
| WBytes.16 | 26.22 | 8.92 | 65.98 % | 0.00 → 0.00 |
| RBytes.32 | 39.98 | 8.15 | 79.61 % | 0.00 → 0.00 |
| WBytes.32 | 40.13 | 8.18 | 79.61 % | 0.00 → 0.00 |
| RBytes.128 | 148.89 | 9.98 | 93.30 % | 0.00 → 0.00 |
| WBytes.128 | 150.60 | 9.83 | 93.47 % | 0.00 → 0.00 |
| RBytes.512 | 624.67 | 16.02 | 97.43 % | 0.00 → 0.00 |
| WBytes.512 | 611.10 | 14.19 | 97.68 % | 0.00 → 0.00 |
| RBytes.1020 | 1231.68 | 21.02 | 98.29 % | 0.00 → 0.00 |
| WBytes.1020 | 1228.60 | 19.66 | 98.40 % | 0.00 → 0.00 |
| WString.30 | 39.65 | 11.40 | 71.25 % | 0.00 → 0.00 |
| WString.60 | 73.66 | 9.55 | 87.03 % | 0.00 → 0.00 |
| RawDma.Identification | 214.64 | 150.35 | 29.95 % | 0.00 → 0.00 |
| RawDma.Condition | 72.07 | 96.31 | -33.65 % | 104.00 → 104.00 |
| Mie.Identity | 107.52 | 74.77 | 30.46 % | 0.00 → 0.00 |
| Rfid.Unknown | 14.40 | 38.98 | -170.71 % | 0.00 → 0.00 |
| Holly.1 | 300.86 | 204.73 | 31.95 % | 0.00 → 0.00 |
| Holly.4 | 833.51 | 562.95 | 32.46 % | 0.00 → 0.00 |

Dispersion : minimum / moyenne / maximum des quatorze échantillons (ns/op).

| Opération | Avant | Après |
| --- | ---: | ---: |
| PushData.4 | 13.60 / 18.85 / 27.41 | 15.53 / 16.37 / 19.25 |
| PushData.32 | 14.04 / 17.43 / 26.36 | 15.40 / 20.27 / 31.73 |
| PushData.128 | 15.53 / 16.15 / 19.91 | 15.95 / 17.10 / 20.80 |
| PushData.512 | 20.95 / 24.00 / 55.05 | 21.39 / 22.88 / 25.57 |
| PushData.1020 | 27.85 / 29.24 / 38.51 | 28.28 / 32.48 / 50.25 |
| ReadData.8 | 14.24 / 14.89 / 17.75 | 14.02 / 14.86 / 17.85 |
| ReadData.16 | 17.00 / 20.15 / 33.22 | 16.65 / 17.35 / 21.12 |
| ReadData.32 | 17.08 / 18.95 / 26.68 | 16.67 / 19.73 / 34.27 |
| ReadData.64 | 16.90 / 18.57 / 21.59 | 16.68 / 17.12 / 18.37 |
| Read.8 | 4.53 / 4.71 / 5.09 | 4.68 / 4.76 / 5.13 |
| Write.8 | 5.48 / 6.08 / 9.20 | 5.72 / 5.77 / 5.98 |
| Read.16 | 4.59 / 5.84 / 9.86 | 4.69 / 4.81 / 5.49 |
| Write.16 | 5.43 / 6.29 / 10.05 | 5.70 / 5.78 / 6.29 |
| Read.32 | 4.78 / 5.34 / 5.97 | 4.65 / 6.22 / 10.18 |
| Write.32 | 5.42 / 6.27 / 8.83 | 5.62 / 5.72 / 6.27 |
| RBytes.16 | 21.20 / 23.59 / 27.20 | 7.82 / 9.13 / 16.76 |
| WBytes.16 | 21.48 / 25.90 / 34.24 | 7.98 / 8.69 / 9.79 |
| RBytes.32 | 39.26 / 41.54 / 58.44 | 7.99 / 9.09 / 14.75 |
| WBytes.32 | 39.66 / 42.72 / 57.97 | 8.00 / 8.57 / 10.20 |
| RBytes.128 | 148.20 / 153.08 / 175.45 | 9.84 / 10.38 / 13.67 |
| WBytes.128 | 149.06 / 154.86 / 171.82 | 9.16 / 11.88 / 23.85 |
| RBytes.512 | 592.55 / 623.02 / 657.49 | 15.86 / 18.42 / 32.68 |
| WBytes.512 | 591.68 / 617.82 / 665.56 | 13.68 / 14.17 / 15.45 |
| RBytes.1020 | 1179.45 / 1247.29 / 1433.05 | 20.59 / 20.99 / 21.49 |
| WBytes.1020 | 1189.10 / 1240.82 / 1310.66 | 19.05 / 21.47 / 35.23 |
| WString.30 | 38.63 / 42.55 / 58.02 | 11.12 / 11.64 / 14.47 |
| WString.60 | 73.09 / 76.67 / 96.20 | 9.23 / 9.86 / 12.04 |
| RawDma.Identification | 199.17 / 214.33 / 244.06 | 143.22 / 154.22 / 177.53 |
| RawDma.Condition | 58.74 / 74.32 / 100.18 | 81.36 / 96.42 / 116.52 |
| Mie.Identity | 100.90 / 111.30 / 131.17 | 74.10 / 76.77 / 88.87 |
| Rfid.Unknown | 14.28 / 14.98 / 17.82 | 34.63 / 37.82 / 44.19 |
| Holly.1 | 246.99 / 325.39 / 610.49 | 188.78 / 207.48 / 229.94 |
| Holly.4 | 789.99 / 856.44 / 1206.57 | 527.42 / 592.93 / 921.91 |

### Permutation RFID isolée

Sept échantillons de 100 000 appels, mêmes valeurs et résultats, fonctions non inlinées. Cette comparaison mesure la permutation seule, sans le coût de sécurisation de RawDma.

| Configuration | Octets (ns) | Masques (ns) | Gain de temps |
| --- | ---: | ---: | ---: |
| Debug | 9.88 | 4.66 | 52.84 % |
| Release | 5.22 | 2.62 | 49.71 % |

## Interprétation et limites

Les copies groupées apportent les gains les plus nets. En Release, RBytes(512) passe de 624,67 à 16,02 ns et WBytes(512) de 611,10 à 14,19 ns. Le DMA Holly à quatre trames d'identification passe de 833,51 à 562,95 ns. Ces gains ne signifient pas que tous les chemins sont plus rapides.

La lecture d'état d'une manette passe de 72,07 à 96,31 ns en Release (+33,65 % de temps, soit +24,25 ns) et de 307,14 à 372,88 ns en Debug (+21,40 %). Le rejet RFID d'une commande inconnue passe de 14,40 à 38,98 ns en Release (+170,71 %, soit environ +24,58 ns). Ce sont des surcoûts du chemin désormais sécurisé, incluant la structure entrante complète, les bornes et le nettoyage des pointeurs. La contribution individuelle de chaque protection n'a pas été isolée ; aucune n'est retirée pour améliorer artificiellement les mesures.

La permutation RFID isolée par masques est plus rapide dans les deux configurations ; elle est conservée. Ce résultat ne masque pas le surcoût du traitement complet RFID. Les petits écarts, notamment sur l'identification MIE en Debug, ne constituent pas une démonstration de gain hors de la dispersion relevée.

Les primitives, l'identification et les transferts Holly restent sans allocation managée mesurée. La lecture d'état conserve ses 104 octets/op préexistants, dus au chemin existant de l'état de manette ; ce lot n'en ajoute pas. En Debug, les diagnostics MIE/RFID conservent leurs allocations mesurées de 120 et 184 octets/op ; en Release elles disparaissent avec les diagnostics conditionnels. Aucun gain d'allocation n'est revendiqué pour ces chemins.

Restent hors de ce lot : la validation interne exhaustive de JvsIoBoard.Commands, l'isolation de tous les états statiques de production et la certification matérielle du code de réponse aux trames malformées. Aucun de ces points n'est présenté comme terminé. Tous les tests ciblés exécutés à la clôture sont réussis.

## Complément demandé — validation de la machine Dreamcast

La référence n'est ni reconstruite ni rejouée : les FPS et empreintes sont repris du tableau Taxi 2 PAL de `docs/chips/Controllers/Sega/Holly/Holly.Dma.Audit.md` (valeurs Après du lot Holly). Ce sont des valeurs historiques, pas une référence isolée du seul commit `5aad9d47`. Les écarts ne peuvent donc pas être attribués aux seules corrections Maple. La nouvelle comparaison A/B/B/A initialement prévue est remplacée par cette réutilisation, conformément à la décision utilisateur.

Version actuelle uniquement : quatre processus, un par configuration. Même sauvegarde permanente `AAE776AD054A3BE7EE3827A11D1A1197B2C385F29F746AFE583787649656F580`, même image Taxi 2 PAL française du corpus `G:/Retro/Consoles/SEGA/Dreamcast`, BIOS `dc_boot.bin` et `dc_flash.bin` du dossier utilisateur `sega/Firmware`, masque hôte 1 maintenu, axes et gâchettes nuls. 50 images de chauffe et 200 mesurées. D3D11 sans OIT, rendu synchrone, aucune limitation ; tiering .NET par défaut. La session temporaire est vide au démarrage de chaque processus, donc sans cache applicatif initial. Les premiers passages partageant leur cache ont été écartés.

Le banc Dreamcast existant est réutilisé. Aucun code de production n'est modifié pour cette mesure. Le chronomètre inclut les appels de trame et la collecte des empreintes vidéo/PCM. Les minimum et maximum sont ceux de dix fenêtres de vingt images. Un seul passage actuel par configuration : ce n'est pas une campagne statistique appariée permettant d'isoler une causalité.

Aucune exception de cœur, de chargement ou de rendu pendant les passages complets. Chaque passage actuel publie 200 images, 667 274 944 cycles SH-4 et 146 944 échantillons audio stéréo, identiques aux compteurs historiques. Les quatre empreintes PCM concordent avec la référence. Les séquences vidéo concordent avec les empreintes historiques dans les deux modes dynarec et en Release interpréteur. La vidéo Debug interpréteur ne peut pas être déclarée identique : la référence signalait déjà une séquence variable et ne fournit pas d'empreinte stable pour ce mode.

SH-4 : type effectif `Sh4Interpreter` ou `Sh4RecompilerDriver` conformément au mode. ARM7 : `UseDynarec=true`, chemin `RunDynarec` vers `ArmMainLoop` vérifié dans le code. DSP AICA : `UseDynarec=true`, `NativeBackend=X64`, `Stopped=false`. Rendu effectif `PvrDx11Renderer` pour les quatre passages. Aucun compteur par instruction ni nouvelle sonde de production : le nombre exact de blocs recompilés exécutés n'est pas instrumenté. Les assemblies Sega chargées en Debug annoncent `IsJITOptimizerDisabled=true`, celles de Release false.

Les captures natives sont dans le dossier Captures du banc machine. Les scènes Release dynarec et Debug interpréteur ont été inspectées visuellement : cockpit et scène 3D visibles, aucune image noire ou de menu. La capture Release dynarec termine au chrono 6 ; celle du Debug interpréteur au chrono 10, ce dernier mode restant soumis à la réserve vidéo ci-dessus. Cela ne valide pas tous les jeux ou tous les périphériques Dreamcast.

Les mesures d'accès aux composants figurent plus haut en ns/op : le DMA Holly complet à quatre trames est à 0,563 µs en Release, contre 0,834 µs avant, et à 4,155 µs en Debug, contre 4,417 µs avant. Le surcoût local de lecture de manette reste explicitement conservé dans le bilan.

Les fichiers préexistants du banc sont restaurés après utilisation ; les sources de référence abandonnées, le parcours temporaire et sa session sont supprimés. La sauvegarde permanente et ses entrées sont préservées. Aucun nouveau commit.

### FPS et temps par image

| Configuration | FPS documentés | FPS actuels | Écart | Min. / max. actuels | ms/image actuels |
| --- | ---: | ---: | ---: | ---: | ---: |
| Debug Interpreter | 5.445 | 5.626 | 3.324 % | 5.506 / 5.729 | 177.746 |
| Debug Dynarec | 26.937 | 31.616 | 17.372 % | 30.761 / 32.197 | 31.629 |
| Release Interpreter | 39.746 | 50.924 | 28.123 % | 47.706 / 52.772 | 19.637 |
| Release Dynarec | 69.077 | 81.114 | 17.425 % | 43.809 / 113.236 | 12.328 |

Aucune baisse observée sur ces passages. La dispersion Release dynarec et la distance entre les révisions limitent toute attribution du gain aux seules modifications Maple.

| Configuration | Vidéo SHA-256 | PCM SHA-256 |
| --- | --- | --- |
| Debug Interpreter | E5B7599843F71BBE3BBD7F053DACF9E8BDBF59869B4905257F4E19E5978BD58D | F22435425A986B3C913D0BE1276E692DC2CF1D88757E493963612EFF1F536B3D |
| Debug Dynarec | 44AC5550C915B058703E9439AC03564ED1BD4DC3F94DEA5DDBAD3EC101822A03 | CDBF2CD7D1FA793DEDEDC33FABE2DF7B4DFAF5C6862D0FD7A5F81FFF794F0794 |
| Release Interpreter | 7D647865C69B6DB4D3E13518CFEC54B14B15C14A408585338B0D6908E499CA57 | F22435425A986B3C913D0BE1276E692DC2CF1D88757E493963612EFF1F536B3D |
| Release Dynarec | 44AC5550C915B058703E9439AC03564ED1BD4DC3F94DEA5DDBAD3EC101822A03 | CDBF2CD7D1FA793DEDEDC33FABE2DF7B4DFAF5C6862D0FD7A5F81FFF794F0794 |

| Build | SHA-256 assembly Sega chargée | Optimisation JIT désactivée |
| --- | --- | --- |
| Debug | 1660E8F86DE98BF51AE8A9F33AFC3C6FDD24AC4949478EC79053D86225DEE52F | True |
| Release | CA4C0F2FCC33E61FAC358B3DE0D3AF29326A54386D445ABCD7B0FDFC3CEA1A81 | False |

## Complément — contrôle de 0245ea4ca

Revue fournie conservée dans `Maple.Controller.Review.md`. Ce complément se limite à la lecture de manette sans allocation, à la réponse DMA vide sous STRICT_MODE et à l'examen des états statiques ; les copies mémoire et les timings DMA ne sont pas remaniés.

### État de manette réutilisé

Chaque `MapleSegaController` possède son propre `PlainJoystickState`. Cette instance et ses deux tableaux sont créés une seule fois avec le périphérique. `Reset()` rétablit les touches à `uint.MaxValue`, tous les axes à la valeur neutre et toutes les gâchettes à zéro avant chaque `GetInput()`. Les tableaux sont conservés ; l'état temporaire ne rejoint ni un stockage statique ni le format de contexte.

Les tests permanents vérifient le reset intégral sans remplacement des tableaux, l'indépendance de deux périphériques et les axes/gâchettes non renseignés par une configuration partielle Atomiswave. Le paquet neutre GetCondition conserve son en-tête, ses boutons, ses gâchettes et ses axes ; il reste identique après 700 000 lectures.

### Temps et allocations

La référence est reprise du bilan existant, sans reconstruction ni nouvelle campagne avant. Mesure actuelle dans le projet de tests existant, `DOTNET_TieredCompilation=0`, 20 000 appels de chauffe puis sept échantillons de 100 000 appels. Le chemin complet RawDma est exécuté avec buffers épinglés et empreinte de tous les octets retournés. Aucun seuil de temps n'est imposé au test ; seule l'absence d'allocation est une assertion permanente.

| Build | Référence documentée | Actuel médiane | Réduction du temps | Allocations avant → après |
| --- | ---: | ---: | ---: | ---: |
| Debug | 372,880 ns | 329,971 ns | 11,51 % | 104 → 0 octet/op |
| Release | 96,310 ns | 68,974 ns | 28,38 % | 104 → 0 octet/op |

| Build | Minimum | Moyenne | Maximum |
| --- | ---: | ---: | ---: |
| Debug | 311,006 ns | 333,841 ns | 360,730 ns |
| Release | 67,635 ns | 72,012 ns | 83,468 ns |

Les pourcentages comparent ces relevés actuels aux valeurs documentées du précédent banc. Le contrôle permanent réemploie la même opération, les mêmes tailles et les mêmes règles de chauffe et de tiering ; il ne constitue pas un nouveau passage A/B apparié avec l'ancien exécutable. La suppression des 104 octets est directement vérifiée par `GC.GetAllocatedBytesForCurrentThread()` sur chaque échantillon.

Le raccordement Dreamcast normal sélectionne `DreamcastMapleController.Reply` via `MapleExternalPeripheral`. Le chemin optimisé `MapleSegaController` est notamment utilisé par `MapleAtomiswaveController`. Il ne faut donc pas présenter ce gain local comme un gain FPS Taxi 2. La campagne machine précédente et ses réserves restent acquises ; elle n'est pas rejouée pour ce complément.

### Réponse DMA vide

Sous STRICT_MODE, le calcul du dernier octet protégé n'est effectué que si `outputLength != 0`. Les bornes de réponse et les autres contrôles mémoire restent actifs.

Le test permanent place une réponse vide exactement au début de la plage autorisée : l'adresse fictive de dernier octet aurait été juste avant cette plage. Il vérifie l'absence de MapleOverrun, une réponse en attente de zéro mot, l'absence d'écriture RAM et la publication de la fin DMA. Le même test est exécuté avec et sans STRICT_MODE.

### Validation du complément

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips ordinaire | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation SegaEmu | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation Chips STRICT_MODE | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests Holly ordinaires | 59/59 | 59/59 |
| Tests Holly STRICT_MODE | 59/59 | 59/59 |
| Tests Maple, VMU et routage | 194/194 | 194/194 |

Les builds stricts conservent DEBUG/TRACE en Debug et TRACE en Release. Les binaires ordinaires sont reconstruits après ce contrôle ; le worktree ne reste pas avec un build strict imposé. Aucun fichier de GameInput, du CPU SH-4 ou des cartes JVS n'est modifié. Aucun nouveau projet ni outil temporaire n'est créé : les cas et la mesure d'allocation sont permanents dans les projets existants.

### Examen des états statiques SegaEmu

| Fichier ou groupe | État observé | Conséquence |
| --- | --- | --- |
| `Maple.Configuration.cs` | `InputState` et ses tableaux par port sont statiques | Entrées partagées à l'échelle de l'assemblage machine |
| `Maple.Interface.cs` | Table `Devices` et échéance `_reconnectTime` statiques | Topologie et reconnexion non isolées entre deux machines |
| `Maple.Bus.cs` | Bus singleton ; son instance garde `LastKeys` | Historique des touches arcade attaché au bus partagé ; Reset délègue à MapleInterface sans effacement explicite de ce tableau |
| `Maple.Settings.cs` | Types de périphériques, extensions, indicateurs, digests et fournisseur de réglages globaux | Configuration de machine partagée |
| `Maple.Machine.Binding.cs`, `Maple.Host.Storage.cs`, `Maple.Haptics.cs`, `Maple.Network.Output.cs` | Résolveurs et callbacks statiques | Raccordements hôtes globaux ; le cycle de vie ManagedCore détache plusieurs de ces raccordements lors de DisposeDreamcast |
| `Maple.Link.Registry.cs`, `Maple.Link.cs`, `Maple.Link.Events.cs`, `Maple.Link.Host.cs` | Registre des liens, événements, état de démarrage et callbacks statiques | Liaisons partagées ; le verrou du registre protège ses accès, pas une séparation par machine |
| `Dreamcast.Maple.Vmu.Audio.cs` | `Beep` et `SoundEnabled` statiques | État sonore VMU partagé ; les tables d'atténuation et de forme d'onde sont en lecture après leur construction |
| `Maple.Mie.Base.Firmware.cs` | Firmware mutable propre à chaque instance ; identifiant constant partagé | L'isolation du firmware du lot précédent est conservée |
| `Maple.Sega.Controller.cs` | `_joystickState` propre à chaque périphérique | Pas de nouvel état statique introduit par ce complément |

Le garde `_dreamcastInUse` de ManagedCore interdit actuellement deux cœurs Dreamcast simultanés. Il ne rend pas les états précédents indépendants. Leur isolation complète nécessiterait un chantier de raccordement de machine distinct ; elle n'est ni réalisée ni déclarée acquise ici. Le contrôle n'a pas établi un nouveau défaut fonctionnel à corriger dans ces états en dehors de cette limite architecturale. Holly conserve ses propres instances, sans dépendance vers ces états SegaEmu.

Tous les tests ciblés du complément sont réussis. Aucun commit créé automatiquement.

## Organisation complète après bda652200 — 14 décembre 2026

La demande est conservée dans `Maple.Organization.Plan.md`. La référence de code est `bda652200` ; la version après correspond au worktree restructuré, non commité. Les 103 fichiers Maple deviennent 123 fichiers : responsabilités communes, Arcade, Input et Link séparées ; MIE regroupé sous Devices/MIE ; variantes Dreamcast réparties par périphérique ; VMU locale et VMU liée séparées. Les services de configuration, de contexte et les digests communs restent à leur emplacement demandé.

Le namespace commun est conservé. Aucun alias, adaptateur de compatibilité ou nouvel algorithme n'est ajouté. Les types partiels nécessaires aux extractions restent les mêmes types. Les constantes MIE, identités et diagnostics sont répartis sans changer leurs symboles ni leurs valeurs. Le diagnostic `MDRS_JVSNone` reste commun.

Une comparaison Roslyn des séquences de tokens, indexées par type propriétaire, retrouve exactement les **681 membres** avant/après : méthodes, constructeurs, champs, propriétés et énumérations. Elle couvre notamment les réponses et méthodes de sérialisation ; les constructeurs primaires et héritages VMU sont conservés lors de l'extraction de la classe entière. Les valeurs des énumérations et formats de contexte ne changent pas. Les branches conditionnelles sont déplacées avec leur texte original. Les imports inutilisés sont retirés après diagnostic sémantique CS8019, avec conservation explicite de System.IO pour le dump optionnel du firmware MIE et le nouveau fichier VMU lié. Les anciens dossiers vides disparaissent.

Le diff de production reste exclusivement sous SegaEmu/Hardware/Maple : aucune modification de Holly, SH-4, GameInput, JVS ou RFID. Holly ne reçoit aucune dépendance vers SegaEmu.

### Validation ciblée

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation SegaEmu | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests Holly ordinaires | 59/59 | 59/59 |
| Tests Holly STRICT_MODE | 59/59 | 59/59 |
| Tests Maple, VMU, routage hôte | 194/194 | 194/194 |
| Lecture manette | 0 octet/appel | 0 octet/appel |

Le mode strict conserve DEBUG/TRACE en Debug et TRACE en Release ; les binaires Chips ordinaires sont reconstruits après ce contrôle. Les avertissements préexistants du projet LocalEmulationTests sont inchangés. Aucun test permanent n'est supprimé ou modifié. Les tests existants vérifient les paquets, contextes, bornes et raccordements concernés ; les quatre réponses d'identification publiées par Holly sont également comparées sur tous leurs octets à la réponse RawDma attendue. Cela ne constitue pas un oracle matériel exhaustif de tous les périphériques.

### Mesures de la seule version restructurée

Références historiques conservées, sans reconstruction ni nouvelle exécution avant modification. Même environnement .NET/x64, tiering désactivé ; deux processus par configuration, 20 000 appels de chauffe puis sept séries de 100 000 appels. Chaque valeur P1/P2 ci-dessous est une médiane indépendante. Le gain de temps est `(référence − courant) / référence × 100` ; une valeur négative indique un coût supérieur.

| Opération | Configuration | Référence (ns) | Courant P1 / P2 (ns) | Gain P1 / P2 | Octets/appel |
| --- | --- | ---: | ---: | ---: | ---: |
| Lecture manette | Debug | 329,971 | 341,861 / 329,506 | −3,60 % / +0,14 % | 0 |
| Lecture manette | Release | 68,974 | 77,049 / 69,268 | −11,71 % / −0,43 % | 0 |
| Holly quatre trames | Debug | 4 154,51 | 3 863,284 / 3 927,545 | +7,01 % / +5,46 % | 0 |
| Holly quatre trames | Release | 562,95 | 529,528 / 539,491 | +5,94 % / +4,17 % | 0 |
| RBytes 512 | Debug | 65,02 | 46,830 / 44,927 | +27,98 % / +30,90 % | 0 |
| RBytes 512 | Release | 16,02 | 12,304 / 12,081 | +23,20 % / +24,59 % | 0 |

| Opération | Configuration | Minimum P1 / P2 (ns) | Moyenne P1 / P2 (ns) | Maximum P1 / P2 (ns) |
| --- | --- | ---: | ---: | ---: |
| Lecture manette | Debug | 316,534 / 303,048 | 338,622 / 328,676 | 361,608 / 349,196 |
| Lecture manette | Release | 69,594 / 67,976 | 77,996 / 72,105 | 91,954 / 82,940 |
| Holly quatre trames | Debug | 3 778,898 / 3 872,153 | 3 876,342 / 3 956,481 | 3 970,469 / 4 029,626 |
| Holly quatre trames | Release | 520,779 / 510,829 | 542,317 / 541,113 | 583,134 / 589,992 |
| RBytes 512 | Debug | 43,957 / 43,443 | 49,434 / 46,755 | 61,646 / 55,595 |
| RBytes 512 | Release | 12,173 / 11,824 | 12,627 / 12,090 | 14,146 / 12,601 |

La lecture manette réutilise le test permanent et son empreinte complète : `3279279980370915456`, identique aux mesures de référence. Le paquet neutre reste identique octet par octet. Les deux autres mesures réutilisent les projets et fixtures existants avec une méthode temporaire : vraie primitive RBytes, buffers épinglés, remise des compteurs et contrôle des 512 octets ; vrai DMA Holly avec quatre demandes d'identification, callback de publication et vérification des quatre réponses complètes. Empreintes de travail stables P1/P2 : `536900000` pour RBytes, `1315333748400000` pour les en-têtes Holly. Les contrôles complets des copies et réponses sont hors de leur boucle chronométrée.

**Limite de comparaison :** l'ancien exécutable temporaire de mesure RBytes/Holly a été supprimé au lot précédent. Ces deux mesures reprennent sa charge décrite mais pas son exécutable exact : les différences d'enveloppe, d'empreinte et de fixture interdisent d'attribuer leurs écarts à la réorganisation. Elles ne démontrent donc aucun gain d'optimisation. Pour la lecture manette, le premier passage Release est plus lent ; le second rejoint la référence à 0,43 % près. La dispersion et l'absence de passage contemporain de l'ancienne version ne permettent pas d'affirmer une régression reproductible, ni de garantir une égalité stricte des performances. Aucun algorithme n'est modifié pour compenser ces écarts.

Une première mise au point de la méthode temporaire Holly utilisait Assert.Equal dans la boucle et mesurait ses allocations : ce résultat est exclu. Le contrôle sans allocation le remplace dans le banc uniquement. Les sources temporaires de mesure et d'analyse sont supprimées après consolidation. Aucune campagne de jeux n'est relancée pour ce lot architectural ; les résultats machine précédents restent disponibles plus haut.
