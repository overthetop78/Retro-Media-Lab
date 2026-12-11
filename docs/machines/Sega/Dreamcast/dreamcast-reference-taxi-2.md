# Taxi 2 — préparation de la scène de référence

Le disque utilisé est l’édition française PAL de *Taxi 2 – Le Jeu* (v1.000). Le banc a relevé un signal de **59,945 Hz** au démarrage et après restauration de la nouvelle sauvegarde en course. Le tableau historique contient des mesures prises à **50 Hz** sur une autre sauvegarde.

## Essais préparatoires

| Étape | Observation |
| --- | --- |
| Démarrage, Debug, dynarec SH‑4, Vulkan OIT natif | Le banc a accepté des images GPU. L’essai court n’a produit aucun relevé FPS. |
| Reprise, Debug, dynarec SH‑4, Direct3D 11 WPF | Le moteur actif est `PvrDx11Renderer`. Le comparateur a rejeté une différence de région et une différence d’état initial du cache. |
| Sélection de la première mission, Debug, dynarec SH‑4, Direct3D 11 WPF, synchrone | La cinématique s’est terminée et le taxi est apparu en course. À la fin du passage, le chrono était à zéro. Les **29,29 / 41,62 / 59,81 FPS** (min. / moy. / max.) couvrent la transition et la course. Ils sont conservés comme résultat préparatoire. |
| Reprise plus tôt dans la première mission, mêmes réglages | La capture finale affiche le cockpit et un chrono à **8 secondes**. Le banc compte 1 020 publications sur 17 fenêtres de 60 appels après 300 appels de chauffe, soit **32,29 / 46,28 / 64,64 FPS** (min. / moy. / max.). La fenêtre commence pendant la cinématique. |

Le dossier de Taxi 2 est `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2`. Les séquences d’entrées sont dans `inputs/`, les sauvegardes dans `states/` et les captures dans `screenshots/`. `taxi2-cockpit-candidate.state` reprend pendant la cinématique. `taxi2-after-film.state` reprend en course avec le chrono à zéro.

Le point `taxi2-early-race.state` reprend en course avec huit secondes au chrono. Son SHA-256 est `E19E4363B4C22D86E511AC3CCE08479DF8E84C61BA4BF38233AB52D6E6D09D81`.

## Mesure sur la sauvegarde en course

En Debug, dynarecs SH‑4 et ARM7, DSP désactivé, Direct3D 11 WPF sans OIT, rendu synchrone et sans limiteur hôte, le banc a exécuté 420 appels sans entrée. Après 300 appels de chauffe, il a publié **120 images** en deux fenêtres de 60 appels, à **41,96 / 41,97 / 41,97 FPS** (min. / moy. / max.). La capture de fin de passage se trouve dans `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/screenshots/final.png`.

## Contrôle de comparabilité

Référence historique utilisée pour les FPS : [tableau Taxi 2 dans Cadence Dreamcast par jeu](dreamcast-fps-par-jeu.md#taxi-2---le-jeu-v1000-2000ubi-softpalfr). La cellule correspondante est **Debug Dyn.**, Direct3D 11, sans OIT, WPF, synchrone.

| Relevé | Signal | FPS min. / moy. / max. | Chauffe et mesure |
| --- | ---: | ---: | --- |
| Historique, tableau par jeu | 50 Hz | 29,21 / 30,71 / 31,57 | 50 appels de chauffe, 10 fenêtres de 20 appels |
| Actuel, `taxi2-early-race-pal.state` | 50 Hz | 29,99 / 30,72 / 31,94 | 50 appels de chauffe, 10 fenêtres de 20 appels |

Le passage préparatoire à 59,945 Hz est exclu de ce comparatif.

La copie PAL utilise les registres vidéo d’une sauvegarde de *Skies of Arcadia* vérifiée à 50 Hz. Le banc a vérifié la cadence après restauration et pendant toute la fenêtre mesurée. Il a compté 200 images. La moyenne actuelle est supérieure de **0,01 FPS** à la moyenne historique. La scène a été reconstruite et le savestate historique reste indisponible, ce qui empêche d’attribuer cet écart au code.

SHA-256 de `states/taxi2-early-race-pal.state` : `C3BA83193D4EA5C282F733B1879A4E2CDCE3DC4ACF29BC79C7DFDC64F56DF942`.

## Validation des compteurs

Sur la sauvegarde à 50 Hz, le banc exécute 37 appels, dont 12 de chauffe et deux fenêtres complètes de 12 appels. Le dernier appel est hors mesure. Dans les deux essais, les fenêtres contiennent 24 appels, 24 VBlank et 96 000 128 cycles SH‑4.

| Essai | Images CPU | Publications GPU |
| --- | ---: | ---: |
| Lecture normale | 24 | 0 |
| Une lecture répétée et une présentation sautée | 23 | 0 |

Le doublon conserve le même identifiant de trame et compte une seule fois. La présentation sautée fait baisser d’une unité le compteur vidéo. La source et la DLL normales du banc ont été rétablies après l’essai. Le banc rejette aussi `vulkan` en minuscules et `none`, la capture restant active dans les modes disponibles.

Avec les mêmes réglages et le même état en course à 59,945 Hz, le comparateur a rejeté le passage de 37 appels lorsqu’il a reçu la référence de 36 appels. Le champ rejeté est `totalCalls`. Les relevés historiques à 50 Hz restent des références distinctes, car le savestate et la fenêtre de mesure diffèrent.

## Revalidation du point 1.1 sur la machine complète

Taxi 2 PAL à 50 Hz, Debug, dynarecs SH-4, ARM7 et DSP AICA, Direct3D 11 WPF synchrone sans OIT. Le banc SegaEmu a compilé la version courante. Sur 200 appels mesurés après 50 de chauffe, il compte 200 VBlank, 200 images CPU, 799 999 872 cycles SH-4 et 176 640 trames audio. Débit min. / moy. / max. de 24,78 / 27,70 / 30,90 FPS. Le DSP diffère du précédent relevé à DSP désactivé.

Le journal revalidation-machine-1.1.log contient les SHA-256, MVID, chemins des DLL chargées et réglages effectifs. En remplaçant le backend de référence par PvrVulkanRenderer et en relançant la même configuration, SegaEmu a rejeté le champ effective.backend avant la mesure. Journal revalidation-machine-1.1-reject.log.

Le passage court de revalidation sur la machine complète publie les empreintes des douze pistes et les modes JIT des cinq assemblages. Le banc refuse séparément une identité de référence modifiée sur la région effective, le nombre d’appels, le backend effectif ou le cache applicatif initial. Il accepte ensuite la même identité lorsque le cache est déclaré comme seule variable testée. Les journaux correspondants commencent par revalidation-1.1-.

Le contrôle du cache a aussi été rejoué sans modifier la référence. Une nouvelle session dépourvue du cache de shaders applicatif a été comparée à la session Direct3D 11 avec cache existant. Le banc a refusé la comparaison sur cache.application.initial. Journal revalidation-1.1-reject-real-cold-cache.log.

## Revalidation du point 1.2 sur la machine complète

Taxi 2 PAL à 50 Hz, Debug, Direct3D 11 WPF, dynarecs SH-4, ARM7 et DSP. Sur 37 appels, le banc compte uniquement deux fenêtres complètes de 12 après 12 appels de chauffe. Les deux passages totalisent 24 VBlank et 96 000 128 cycles SH-4. Le passage normal publie 24 images. Avec une lecture répétée et une publication sautée, il en compte 23. Le banc d’origine a été reconstruit après retrait de la sonde. Les journaux revalidation-1.2-* consignent aussi le rejet de vulkan et none.


## Nouvelle référence permanente — audit Holly

**Ne pas supprimer ce dossier ni cette sauvegarde lors des nettoyages.**
Cette référence est explicitement conservée par l’utilisateur pour les futurs audits Dreamcast.

État : sauvegarde créée et relue avec succès par la référence `aace0b6f8` et le worktree Holly.
Fichier : `artifacts/Tests_Machines/Sega/Dreamcast/References/Taxi2.Pal.Reference.state`.
SHA-256 : `AAE776AD054A3BE7EE3827A11D1A1197B2C385F29F746AFE583787649656F580`.
Entrées : `References/Taxi2.Pal.Reference.Input.json` dans le même dossier machine ; contrôleur 0, masque hôte `1` (bouton A Dreamcast), maintenu pendant la chauffe et la mesure, axes et gâchettes à zéro.
Scène : mission « La femme enceinte », vue intérieure, au début de la mission, avant expiration du délai. La capture native est de 640 × 480 pixels, pitch source 2 560 octets, sans redimensionnement. La scène 3D a été ouverte et vérifiée visuellement. Le jeu est démarré par son BIOS et ses menus, sans modification de registres vidéo ni emprunt de registres d’un autre jeu.

- Média : Taxi 2 — Le Jeu PAL français, image GDI locale.
- BIOS : fichiers d’origine de `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware`.
- Comparaisons : mêmes octets de sauvegarde et mêmes entrées avant/après.
- Chauffe : 50 images ; mesure : 200 images.
- SH-4 : interpréteur ou dynarec selon la configuration ; ARM7 et DSP : dynarec.
- Rendu : D3D11 WPF, sans OIT, synchrone, sans limitation de vitesse.
- Tiering .NET identique dans chaque paire.
- Tiering par défaut du runtime ; cache applicatif initial vide dans chaque nouveau processus, même chemin de session temporaire. Ordre alterné A/B/B/A.
- Builds : Debug et Release.
- Capturer cycles, images et PCM ; vérifier les moteurs réellement exécutés.

Les FPS de cette nouvelle scène ne seront pas directement comparables aux anciennes mesures utilisant `taxi2-early-race-pal.state`.
L’édition PAL ne suffit pas à imposer une sortie 50 Hz : la nouvelle scène produit environ 59,95 images/s émulées (667 274 944 cycles SH-4 pour 200 images à 200 MHz). Aucune valeur vidéo n’est forcée pour reproduire artificiellement l’ancienne cadence.
