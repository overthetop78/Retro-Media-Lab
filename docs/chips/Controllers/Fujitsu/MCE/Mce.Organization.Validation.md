# MCE — organisation, état et validation

Référence : `6f3e5738e`, branche `osd-support`. Après : worktree issu de la demande conservée dans `Mce.Organization.Plan.md`. Aucun commit automatique.

## Réorganisation appliquée

`MceGraphics` devient `Mce`, `IMceGraphicsBus` devient `IMceBus`. Le namespace `RetroMediaLab.Chips.Controllers.Fujitsu.MCE` est conservé. Les fichiers suivent les destinations demandées : Control, Dma, Graphics, Memory/Cell, Memory/Dot, Memory/ProgramRam, Memory/WordRam, Registers, Interrupts, Timers, State et Tables. Les anciens fichiers remplacés sont retirés, sans alias de compatibilité.

Le MCE possède maintenant ses registres, Program RAM, deux représentations Word RAM, état graphique, interruptions en attente, DMNA, timer, chronomètre et compteur temporel associé. Les registres accessibles aux deux processeurs, la protection Program RAM, le DMA Program RAM et l'arbitrage Word RAM sont extraits des corps existants. Les accès secondaires sont raccordés directement au MCE : les quatre relais `scd_read/write_*` ne subsistent pas. Les branches Mega-CD du bus principal sont également extraites ; les branches des autres machines et périphériques restent dans SegaEmu.

Scd conserve l'assemblage, l'exécution et la synchronisation des CPU, la cartographie de leurs espaces d'adressage, le CDC, le PCM et le lecteur. IMceBus fournit les raccordements externes nécessaires ; Chips ne référence aucun de ces projets ou types concrets. Le décodage PCM reste effectué par le MCE avec un raccordement vers le PCM externe : sa RAM et son comportement ne sont pas transférés au MCE. Même distinction pour l'adresse source et la RAM du CDC.

Les réinitialisations matérielles sont réparties en phases appelées aux mêmes emplacements dans Scd. `Mce.Reset()` conserve strictement la remise à zéro des seuls cycles graphiques. Les horloges, masques, débordements et ordre des opérations sont repris du code existant ; aucune nouvelle précision temporelle n'est introduite.

Les constantes existantes sont réparties entre Graphics, Memory, Register et Context. Les capacités des nouvelles tables et plusieurs adresses/masques sont nommés ; le diagnostic de contexte est conservé dans une constante technique, sans localisation dans Chips. Le nettoyage sémantique du compilateur retire 35 imports inutilisés et 167 conversions dont les types source et destination sont identiques. Les conversions de représentation et les portées `unchecked` nécessaires sont conservées.

Le DMA Word RAM conserve son transfert groupé, l'inversion d'endianness et les bouclages. Les trois wrappers redondants sont fusionnés avec leurs implémentations. Trente délégués de cartographie sont créés une fois par instance Scd et réutilisés ; leurs méthodes et cibles restent identiques. Cela retire les 512 octets alloués auparavant lors d'un aller-retour 1M/2M, sans modifier la conversion mémoire.

Aucune modification des implémentations CPU, CDC, PCM ou des moteurs tiers portés. Les modifications de SegaEmu hors Scd sont limitées aux raccordements, à l'extraction des branches Mega-CD et au nommage des fichiers concernés.

## Tables et mémoire

Les quatre tableaux sont privés, statiques et en lecture après leur construction. Leurs calculs sont ceux fournis dans la demande. Les tests comparent tous leurs octets aux empreintes du moteur original :

| Table | Entrées | Octets | SHA-256 |
| --- | ---: | ---: | --- |
| Cell Address | 32 768 | 65 536 | `62AE0DF66D539268617A8801CE9017B83FD09137F28484AB0BB2EACDD3DDF87D` |
| Pixel Priority | 262 144 | 262 144 | `68C86A4144279CB0942D9EDA73EC023FCCB313866AB233DCECB58876B715D139` |
| Stamp Pixel | 512 | 512 | `F7FC7C427F5D1F61B9CC2703D53A4D29114FD65456C03D2E549E99B290B0A59C` |
| Stamp Cell | 256 | 256 | `10C0ABEC877AEA850D9A791EE0F163D4AE6E0DA33E87EED079B26FFA8E18BAF8` |

328 448 octets utiles de LUT, plus les en-têtes de quatre tableaux, ne sont plus alloués pour chaque instance. Leur construction demeure un coût partagé de première utilisation, hors des mesures d'initialisation répétée.

L'ancien objet graphique allouait 328 712 octets lors de sa construction. Le nouveau MCE alloue 1 049 424 octets dans le même contrôle, car il possède désormais aussi les 1 048 576 octets de RAM et les 512 octets de registres auparavant détenus par Scd. Ces deux chiffres n'ont donc pas le même périmètre : ils ne constituent pas une augmentation de RAM de la machine. Les anciennes allocations correspondantes dans Scd sont retirées. Les tables seules ont une allocation partagée ; aucun état matériel mutable n'est partagé.

## Contextes et contrôles permanents

Le contexte graphique reste exactement de 28 octets, aux offsets demandés : cycles 0, cycles par ligne 4, masque Dot 8, stamp shift 12, map shift 13, buffer offset 14, buffer start 16, trace pointer 20 et map pointer 24. Les masques de restauration des pointeurs sont conservés. Le test utilise des pointeurs valides et alignés ; un premier jeu de données arbitraires a été corrigé parce que le lecteur d'origine normalise déjà ces pointeurs.

Les autres états du MCE restent représentés aux mêmes positions dans le contexte Mega-CD : 512 octets de registres, puis cycles/chronomètre/timer, interruptions et DMNA, puis les 28 octets graphiques. Aucun format ni migration n'est ajouté. Un test contrôle ces offsets et l'identité de la capture complète après restauration. Les sauvegardes permanentes de Final Fight chargent également sans migration.

| Validation | Debug | Release |
| --- | --- | --- |
| Compilation Chips | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation Emulation.Sega | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests intrinsèques MCE | 17/17 | 17/17 |
| Tests Scd / MCE / raccordement CDC | 5/5 | 5/5 |

Les tests couvrent les tables complètes, l'isolation des instances, l'initialisation et le reset graphique, les contextes, les conversions 1M/2M, Cell/Dot RAM, les priorités, les trois routes DMA Word RAM avec longueurs impaires et bouclages, le DMA/protection Program RAM, les registres des deux processeurs, les communications, les interruptions, les échéances du timer et la stabilité sans allocation de toutes les opérations de cartographie. Les avertissements préexistants du projet LocalEmulationTests sont hors de ce lot ; aucun diagnostic ni test n'est désactivé.

## Mesures intrinsèques

Windows x64, Ryzen 7 5700X, SDK .NET 10.0.401, runtime de tests .NET 10.0.16. Tiering désactivé. Mesures courantes sans compilation ou autre campagne simultanée : chauffe jusqu'à 20 000 appels, sept échantillons de 100 000 appels ; 100 appels par échantillon pour l'initialisation et la conversion mémoire complète, 10 000 pour la ligne graphique. Les écritures Cell/Dot comprennent une relecture de contrôle ; les registres écrits sont relus. Le rendu synthétique traite une ligne de 64 pixels avec stamps vides : aucune généralisation à toutes les textures.

La référence historique du DMA est reprise de `MegaCd.Gaps.Corrections.1ed6bfa.md`, valeurs après optimisation, banque 2M, transfert complet de 2 048 octets. L'ancien binaire n'est ni reconstruit ni rejoué. Les enveloppes des bancs diffèrent ; les écarts historiques ne sont pas attribués à une nouvelle optimisation du transfert.

Un lancement redondant de mesures avant a été interrompu après le rappel utilisateur. Les autres valeurs avant ci-dessous sont celles qui étaient déjà terminées lors de ce lancement, identifiées comme complément local ; elles ne sont pas présentées comme provenant des anciens audits. Aucun autre passage avant n'a été exécuté. Le complément Release des registres et de l'arbitrage n'a pas été mesuré avant l'interruption et reste absent.

Le gain de temps est `(avant − après) / avant × 100` ; une valeur négative indique un coût supérieur.

| Opération | Debug avant → après | Gain | Release avant → après | Gain |
| --- | ---: | ---: | ---: | ---: |
| Initialize répétée, µs | 1 024,889 → 0,022 | +99,9979 % | 197,088 → 0,003 | +99,9985 % |
| Reset graphique, ns | 6,852 → 7,305 | −6,61 % | 1,509 → 1,509 | 0,00 % |
| Cell lecture, ns | 124,003 → 103,314 | +16,68 % | 3,448 → 3,233 | +6,24 % |
| Cell écriture + lecture, ns | 238,654 → 211,862 | +11,23 % | 6,373 → 6,310 | +0,99 % |
| Dot lecture, ns | 67,138 → 68,329 | −1,77 % | 2,813 → 3,564 | −26,70 % |
| Dot écriture + lecture, ns | 95,084 → 83,135 | +12,57 % | 6,387 → 5,182 | +18,87 % |
| DMA 2 048 octets, ns, référence historique | 213,550 → 167,563 | +21,53 % | 84,949 → 74,314 | +12,52 % |
| Rendu 64 pixels, µs | 9,75213 → 8,99499 | +7,76 % | 0,50866 → 0,37325 | +26,62 % |
| Lecture registre, ns | 12,886 → 12,434 | +3,51 % | non disponible → 3,075 | — |
| Écriture registre, ns | 39,102 → 31,433 | +19,61 % | non disponible → 4,507 | — |
| Conversion 1M puis 2M, µs | 14 678,251 → 13 756,588 | +6,28 % | non disponible → 586,443 | — |

Tous ces chemins mesurés sont à 0 octet/appel après correction des délégués. La conversion 1M/2M passe de 512 à 0 octet par aller-retour. L'allocation des RAM et du cache de délégués appartient à la construction, hors fonctionnement courant.

La lecture Dot Release a été recontrôlée seule dans deux processus, sans nouvelle référence : médianes 3,407 et 2,704 ns, minima 3,378 et 2,654 ns, moyennes 3,419 et 2,711 ns, maxima 3,575 et 2,770 ns. Le surcoût initial de 0,751 ns n'est donc pas reproductible ; ni un gain ni une régression stable ne sont établis. Les écarts sous la nanoseconde, notamment Reset, ne justifient pas de complexification supplémentaire.

Une première extraction conservait un relais Scd devant chaque accès registre : lecture Debug médiane 22,754 ns, contre 12,886 ns avant. Ce relais est supprimé ; le CPU appelle directement le MCE. Avant le cache de délégués, l'aller-retour mémoire allouait toujours 512 octets ; cette version intermédiaire est également retirée.

Statistiques courantes supplémentaires (ns, minimum / moyenne / maximum) :

| Opération | Debug | Release |
| --- | --- | --- |
| Initialize | 20 / 23,143 / 34 | 3 / 3,286 / 4 |
| Reset | 6,862 / 8,638 / 13,369 | 1,509 / 1,564 / 1,706 |
| Cell lecture | 101,469 / 105,306 / 117,259 | 3,232 / 3,713 / 5,007 |
| Cell écriture + lecture | 210,105 / 212,618 / 218,649 | 6,149 / 6,764 / 8,148 |
| Dot lecture, première mesure | 66,461 / 68,365 / 70,878 | 3,529 / 3,607 / 3,824 |
| Dot écriture + lecture | 82,353 / 83,425 / 84,638 | 5,140 / 5,194 / 5,345 |
| DMA | 165,651 / 168,221 / 171,721 | 73,638 / 84,146 / 127,081 |
| Rendu | 8 835,410 / 9 047,960 / 9 571,410 | 365,330 / 374,450 / 390,910 |
| Lecture registre | 12,297 / 13,574 / 16,113 | 3,017 / 3,076 / 3,141 |
| Écriture registre | 26,466 / 99,715 / 290,703 | 4,352 / 4,647 / 5,360 |
| Conversion 1M/2M | 13 697 522 / 13 776 496,571 / 13 888 706 | 584 630 / 691 088,571 / 1 309 338 |

La forte dispersion des écritures Debug et de certains maxima est conservée. Aucun profileur supplémentaire ni réglage système n'est utilisé pour tenter de faire disparaître ces écarts.

## Mega-CD II — Final Fight CD PAL

Référence permanente `Input.McdII.FinalFight.Reference.state`, SHA-256 `68DA44A386C22AF2EDE7D35B5B3CF2041C9EB32D3A54D985D64E83FD40434826`. Scène de combat Guy/Bred du banc existant, image optique originale montée par MediaEngine. BIOS original `Mega CD - M2 V2.00.bin`, lu au chemin utilisateur `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware`, SHA-256 `FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB`. Les empreintes du BIOS et de la sauvegarde sont contrôlées avant chargement.

Carte SegaEmu, mêmes options de la référence, 50 images de chauffe et 200 mesurées depuis la même sauvegarde, un passage préalable écarté puis cinq reprises par configuration. Chronométrage limité à RunFrame ; empreintes calculées hors intervalle. Les références FPS sont reprises de `Sega.Input.Audit.md`, section Mega-CD II — Final Fight CD, Guy.

| Configuration | Historique → courant, FPS médians | Écart historique | Courant min / moyenne / max |
| --- | ---: | ---: | ---: |
| Debug interpréteur | 39,13 → 39,43 | +0,76 % | 39,07 / 39,37 / 39,60 |
| Debug dynarec | 49,62 → 50,85 | +2,49 % | 49,93 / 50,70 / 51,50 |
| Release interpréteur | 308,33 → 678,11 | +119,93 % | 647,80 / 676,25 / 701,19 |
| Release dynarec | 267,76 → 515,09 | +92,37 % | 425,97 / 497,05 / 518,27 |

Ces écarts historiques ne prouvent pas un gain imputable au MCE : la référence est éloignée du commit de départ et l'ancien exécutable de mesure n'est plus présent. L'enveloppe courante réutilise le projet local et les données du banc, avec tiering explicitement désactivé ; elle ne reconstitue pas à l'identique toutes les conditions de l'ancien exécutable. Aucun ancien module n'est reconstruit. Les grands écarts Release restent donc indicatifs.

Les cinq reprises de chaque configuration retrouvent exactement le même état final, la même vidéo et le même PCM. Les quatre configurations concordent également :

- 200 images et 214 092 000 cycles.
- État SHA-256 `F5D045EEA8CD9BF3C5CD4F6CDDFE7B0EE8B400F6F53D265A4B9191D6D565CAC3`.
- Framebuffer SHA-256 `C70255D0E7C9555D126A26E99627CE14AFAE1741E49A10C5C7F99CE549A6C9EC`.
- PCM SHA-256 `7EFAF88477CE8A4CD1BA845145A6BC380CF7DE90DB85B1FB7A124688DFE81DA0`.

En interprétation, aucun bloc natif 68000 n'est exécuté. En dynarec, les compteurs relevés sont 5 536 551 entrées sur le 68000 principal et 841 812 sur le secondaire dans chacun des deux builds, pour l'ensemble des six passages, dont le passage préalable écarté. Aucun dynarec n'est ajouté au MCE.

Un contrôle complémentaire de 120 images avec une entrée constante 36 a aussi été essayé sur la version courante. Il retrouve 128 455 200 cycles et les mêmes empreintes dans les quatre modes (`430A6F5BD309CA037DBFA8F25E0F7AC3997E4AF4D42996CEDD08E310C0C011DD` vidéo, `3EF628633A491CD822D75BE8D8CEEE69F3E9D950DF8FFECEBEDFFBDCDC36FBDF` PCM), mais pas celles de l'ancien scénario fonctionnel. La séquence historique `Input(true, frame)` n'a pas été reproduite exactement par cette entrée constante ; cette tentative ne constitue donc pas une comparaison avant/après valide et n'est pas comptée comme preuve d'identité historique. Aucune modification de production n'est faite pour adapter le résultat à ce contrôle. L'identité avec les anciennes empreintes de ce scénario reste non certifiée ; l'identité entre les quatre configurations et les restaurations courantes est, elle, vérifiée.

Les sources temporaires de mesures, leur inclusion dans le projet de tests et leurs résultats de travail ont été retirés après consolidation. Les sauvegardes, BIOS, médias et références historiques sont conservés.

## Correctif de l'audit c539b960 — identification et raccordements

Les résultats précédents restent les références historiques du lot initial. Le présent correctif ne relance ni leurs mesures de référence ni la campagne FPS.

### Révisions physiques

Le constructeur `Mce(IMceBus, MceRevision)` exige une révision explicite, exposée par `Revision`. Aucun choix générique ne figure dans l'énumération ni dans le catalogue. Le moteur demeure commun : aucune différence d'algorithme, de fréquence, de registre ou de temporisation n'est inventée entre les révisions. La révision décrit l'assemblage sélectionné et n'est pas ajoutée au contexte graphique de 28 octets.

| Carte | MCE | Référence MCE | CDC sélectionné | Autres composants identifiés |
| --- | --- | --- | --- | --- |
| 837-8015 | MCE1 | 315-5477 | LC8951 | PCM 315-5476 |
| 837-8015-01 | MCE2 | 315-5548 | LC8951 | PCM 315-5476A |
| 837-8952, montage MCE2 | MCE2 | 315-5548 | LC8951 | PCM 315-5476A ; bascule externe IC17 |
| 837-8952, montage MCE3 | MCE3 | 315-5632 | LC8951 | PCM 315-5476A ; IC17 absent |
| BE2200G02A01 | MCE2 | 315-5548 | LC89515 | PCM 315-5476A, carte auxiliaire |
| BE2200G02A02 | MCE3 | 315-5632 | LC89515 | Carte auxiliaire PCM |
| BE2200G02B02 | MCE3 | 315-5632 | LC89515 | Carte auxiliaire PCM |
| BE2200G02C02 | MCE3 | 315-5632 | LC89515 | Logique auxiliaire intégrée à la carte |
| BE2200G02C22 | MCE3 | 315-5632 | LC89515 | Consolidation des DAC/amplificateurs, 315-5619 |
| 171-6528C | MCE3 | 315-5632 | LC89515 | Carte de contrôle du lecteur séparée |

Le choix CDC conserve les deux profils déjà pris en charge : LC8951 pour les cartes de première génération et LC89515 pour celles de seconde génération. Le PCM continue d'utiliser l'implémentation RF5C164 existante : aucun nouveau profil PCM ou modèle de DAC n'est inventé. Les références exactes non établies pour chaque processeur, lecteur ou sous-carte ne sont pas ajoutées au catalogue.

Sources :

- [Board-Folk, schémas et tableau comparatif des cartes Mega-CD](https://github.com/Board-Folk/MegaCD-Main-BD) : quatre montages des cartes 837-8015, 837-8015-01 et 837-8952, références MCE/PCM et logique externe. L'adaptation hypothétique MCE3 sur 837-8015, donnée comme non confirmée par cette source, n'est pas enregistrée.
- [ConsoleMods, révisions de cartes Sega CD](https://consolemods.org/wiki/Genesis:Sega_CD_Model_Differences) : cinq cartes FUNAI et la carte Sega 171-6528C, exception MCE2 de BE2200G02A01, consolidation et organisation du lecteur.
- [Manuel Sega CD, liste des composants de la carte export](https://retrotechwiki.com/Sega_CD_Service_Manual) : LC8951, MCE2 315-5548 et RF5C164A.
- [Identification des composants Sega CD 2](https://retrotechwiki.com/Sega_CD_%28Model_2%29) : tableau des circuits, dont le décodeur LC89515 à IC106.
- [Manuel Sega CD 2 et suppléments](https://consolemods.org/wiki/images/2/27/Model_2_Sega_CD_Service_Manual_and_Supplements.pdf) : référence documentaire des profils de seconde génération déjà utilisés par le catalogue CDC ; ce PDF n'a pas pu être rouvert par l'outil web pendant ce correctif.

Les identifiants `mega-cd-original`, `mega-cd-ii-funai` et `mega-cd-ii-sony` sont supprimés sans alias ni migration, conformément à la dernière instruction utilisateur. Un identifiant absent, ancien, inconnu ou appartenant à l'autre famille de cartes est refusé. Le champ SDK porte RequiresExplicitSelection = true. L'affichage commun respecte cette exigence, dans les listes comme les boutons radio, au lieu de choisir la première carte quand l'identifiant ne correspond à aucun choix. Les autres champs conservent leur comportement existant. Une révision précise doit être sélectionnée avant le démarrage.

Le chemin configuration → paramètres SegaEmu → assemblage Scd → Mce transmet la révision choisie. Il couvre les machines déjà présentes : Mega-CD, Mega-CD II, Mega-CD + 32X, Mega Drive, Mega Drive II et 32X avec extension Mega-CD activée. Les familles intégrées CDX, Wondermega, X'Eye ou LaserActive ne sont pas ajoutées : aucun modèle correspondant n'est présent dans le catalogue SegaEmu examiné. Pour chaque famille compatible, le sous-modèle de l'extension détermine les cartes disponibles ; aucune région de BIOS ne sert à deviner le MCE.

### Raccordements et nettoyage

Les seize délégués Cell/Dot mis en cache ciblent directement les méthodes MCE, sans relais Scd. Le cache reste propre à chaque instance. Les seize méthodes de transmission sont supprimées. Les références `gfx_init/reset/update`, `gfx_cycles`, `scd_regs`, `stopwatch`, `timer`, `pending` et `dmna` dans les partials Scd sont remplacées par les accès directs au MCE ; les alias privés correspondants disparaissent.

La destruction détache les délégués Z80 ciblant Scd ou son MCE, comme sur le bus principal. Les conversions identitaires, parenthèses redondantes et variable de boucle partagée de `Scd.Mce.Memory.Mapping.cs` sont retirées sans modifier les pages ni les données transférées.

### Validation ciblée du correctif

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips et Emulation.Sega | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation SDK et App, raccordement de la sélection explicite | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests permanents MCE, filtre des deux classes MCE | 16/16 | 16/16 |
| Tests Scd / CDC / MCE | 7/7 | 7/7 |
| Tests du contrôle de réglages Windows31SettingsFieldsTests | 5/5 | 5/5 |
| Allocation pendant les changements de cartographie | 0 octet | 0 octet |

Les 16 cas sont le décompte réellement exécuté des deux classes permanentes MCE dans ce correctif ; le chiffre 17 du bilan initial n'est pas réutilisé comme résultat courant. Les sept tests de raccordement vérifient les profils CDC, les dix variantes de cartes, leur transmission pour les six configurations de machines, les contextes, la stabilité des délégués et les accès directs Cell/Dot des deux banques. Ils vérifient aussi la suppression des références de délégués principaux et Z80 après `Dispose()`.

Aucune campagne de jeu, mesure de référence, optimisation du moteur MCE, modification de traduction ou modification d'un moteur tiers n'est effectuée. Les nouveaux libellés sont des références matérielles invariantes, servies par le mécanisme de noms invariants existant. Aucun gain de performances supplémentaire n'est annoncé sans mesure. Les avertissements préexistants du projet général LocalEmulationTests sont conservés sans suppression de diagnostics.
Le contrôle d'affichage a nécessité un ajout limité au contrat SDK : `EmulationSettingsField.RequiresExplicitSelection`, désactivé par défaut. Seul le champ de révision Mega-CD l'active. `CreateSelection()` laisse alors les listes et les boutons radio sans choix lorsque la valeur est absente ou invalide. Les réglages non concernés continuent de sélectionner leur premier choix selon leur comportement précédent. Les fichiers SDK, App et test concernés sont renommés à points.

La classe existante `Windows31SettingsFieldsTests` vérifie les valeurs absentes, anciennes et valides, sous forme de liste et de boutons radio, avec et sans sélection explicite. Aucun projet de test ni acquisition physique n'est ajouté. Les contrôles construits par le nouveau test sont détachés dans un bloc `finally` ; le Dispatcher et l'application de ressources restent gérés par la fixture STA existante.

Commandes de validation ciblée, exécutées avec `Debug` puis `Release` :

```powershell
dotnet build src/RetroMediaLab.Emulation.Sega/RetroMediaLab.Emulation.Sega.csproj -c <configuration> --no-restore -v quiet
dotnet build src/RetroMediaLab.App/RetroMediaLab.App.csproj -c <configuration> --no-restore -p:BuildProjectReferences=false -v quiet
dotnet test tests/RetroMediaLab.Chips.Tests/RetroMediaLab.Chips.Tests.csproj -c <configuration> --no-restore -p:BuildProjectReferences=false --filter 'FullyQualifiedName~MceStateTablesTests|FullyQualifiedName~MceWordRamDmaTests' -v quiet
dotnet test tests/RetroMediaLab.LocalEmulationTests/RetroMediaLab.LocalEmulationTests.csproj -c <configuration> --no-restore -p:BuildProjectReferences=false --filter FullyQualifiedName~ScdCdcBindingTests -v quiet
dotnet test tests/RetroMediaLab.Tests/RetroMediaLab.Tests.csproj -c <configuration> --no-restore -p:BuildProjectReferences=false --filter FullyQualifiedName~Windows31SettingsFieldsTests -v quiet
```

Les projets de tests réutilisent les dépendances compilées dans la même configuration. Aucun build global de tous les modules n'est lancé. Les campagnes MCE et Scd réussies ne sont pas relancées après le seul raccordement graphique du champ ; ce raccordement utilise ses propres tests.
## Dernières corrections — audit 5a7fd66e

Le constructeur MCE refuse désormais toute révision autre que MCE1, MCE2 ou MCE3 avec `ArgumentOutOfRangeException(nameof(revision))`. Ce contrôle est limité à la construction. Le moteur, les contextes et les algorithmes restent inchangés.

`FillSettings()` résout la révision une seule fois pour renseigner le CDC et le MCE. Lorsque l'extension Mega-CD n'est plus active, il remet `CdMceRevision` à `null`, y compris si l'objet de paramètres conserve une ancienne sélection.

Le test existant des six configurations compatibles traverse maintenant `BoardFactory.Create()`, le constructeur réel de `SegaBoard` et sa propriété de composition `_cd`. Il vérifie la révision MCE et le profil CDC du composant effectivement conservé dans `_cdComponent`. Il ne construit plus directement Scd pour cette vérification. Les cartes et les cœurs sont libérés dans leurs blocs `finally`. Aucun BIOS n'est chargé, aucun firmware de remplacement n'est exécuté et aucun démarrage de jeu n'est revendiqué : cette validation contrôle l'assemblage matériel.

Les cas supplémentaires couvrent les révisions invalides 0, 4 et 255 et la désactivation d'une extension après sélection MCE3. Les sources et associations matérielles restent celles de la section précédente ; elles ne font pas l'objet d'une nouvelle vérification indépendante dans ce correctif.

Le document brut `Mce.Organization.Audit.md` est supprimé. Ses informations utiles — corrections effectuées, références et mesures — sont déjà consolidées ci-dessus. Il n'est pas remplacé par une autre copie de conversation. Les résultats des sections précédentes demeurent historiques ; les résultats de ce dernier correctif sont indiqués séparément ci-dessous.
| Validation de ce dernier correctif | Debug | Release |
| --- | --- | --- |
| Compilation Chips et Emulation.Sega | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests MCE | 19/19 | 19/19 |
| Tests Scd / CDC / MCE, assemblage réel inclus | 8/8 | 8/8 |
| Allocation pendant les changements de cartographie | 0 octet | 0 octet |

Les commandes ciblées sont celles consignées précédemment, avec les filtres MCE et ScdCdcBindingTests. Les tests d'interface, le SDK et l'application ne sont pas relancés : leurs fichiers ne changent pas dans ce dernier correctif. Les avertissements préexistants du projet général LocalEmulationTests sont inchangés. Aucun benchmark ni campagne FPS n'est relancé.
## Contrôle après nettoyage des constantes de registres — 15 décembre 2026

Référence source : `bab653fee` ; courant : worktree, remplacement de `Mce.Register.Constants.cs` et `Mce.Control.Registers.cs`. Aucun algorithme supplémentaire modifié. Les valeurs historiques ci-dessous sont celles déjà consignées dans ce document ; aucun ancien module ni nouvelle référence avant modification n’est reconstruit.

### Mesures MCE

Windows x64, .NET 10.0.16, tiering désactivé. Bus `MegaCdChipBus` existant, MCE2, tableaux partagés initialisés avant chronométrage. Sept échantillons de 100 000 appels après 20 000 appels de chauffe ; `InitializeMemory` : 100 appels et 100 appels de chauffe. Délégué créé hors mesure ; durée de boucle et appel inclus, aucun retrait artificiel de leur coût. Lecture Cell/Dot : mot à adresse zéro ; lecture registre : `ReadSubWord(0xff8010)`. DMA : source et destination remises à zéro à chaque transfert complet de 2 048 octets, puis vérification des 2 048 octets inversés par mot hors mesure. Construction et allocations du bus hors mesure.

| Opération | Debug min / moyenne / médiane / max, ns | Release min / moyenne / médiane / max, ns | Allocation/appel |
| --- | ---: | ---: | ---: |
| Initialize | 6.035 / 6.325 / 6.082 / 7.726 | 1.939 / 2.004 / 1.940 / 2.136 | 0 octet |
| Reset | 3.488 / 3.822 / 3.498 / 4.838 | 1.724 / 1.733 / 1.724 / 1.786 | 0 octet |
| ResetPeripheralRegisters | 17.975 / 19.299 / 18.776 / 23.586 | 3.199 / 3.531 / 3.335 / 4.268 | 0 octet |
| ClearHardwareRegisters | 11.217 / 11.291 / 11.283 / 11.340 | 7.658 / 7.904 / 7.925 / 8.113 | 0 octet |
| ResetMemoryControl | 3.180 / 3.369 / 3.183 / 4.309 | 1.935 / 2.399 / 2.258 / 2.955 | 0 octet |
| ResetSubRegisters | 15.111 / 15.441 / 15.485 / 15.549 | 6.465 / 7.073 / 6.532 / 8.077 | 0 octet |
| InitializeMemory | 9605.000 / 9888.429 / 9804.000 / 10251.000 | 9706.000 / 10251.429 / 9847.000 / 11625.000 | 0 octet |
| CellRead | 128.268 / 129.841 / 129.242 / 134.060 | 4.365 / 4.641 / 4.447 / 5.643 | 0 octet |
| DotRead | 66.472 / 66.812 / 66.653 / 67.166 | 3.017 / 3.080 / 3.045 / 3.269 | 0 octet |
| RegisterRead | 13.747 / 13.968 / 13.764 / 15.034 | 5.621 / 5.653 / 5.641 / 5.716 | 0 octet |
| Dma2048 | 152.380 / 153.499 / 152.936 / 157.573 | 70.949 / 72.584 / 71.393 / 75.175 | 0 octet |

Comparaison descriptive aux médianes historiques (écart de durée = `(courant / historique − 1) × 100`) :

| Opération | Debug historique → courant, ns | Écart | Release historique → courant, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| Reset | 7.305 → 3.498 | -52.11 % | 1.509 → 1.724 | +14.25 % |
| CellRead | 103.314 → 129.242 | +25.10 % | 3.233 → 4.447 | +37.55 % |
| DotRead | 68.329 → 66.653 | -2.45 % | 3.564 → 3.045 | -14.56 % |
| RegisterRead | 12.434 → 13.764 | +10.70 % | 3.075 → 5.641 | +83.45 % |
| Dma2048 | 167.563 → 152.936 | -8.73 % | 74.314 → 71.393 | -3.93 % |

Les autres opérations n’ont pas de référence directement comparable. Les noms `Initialize` et `InitializeMemory` désignent deux méthodes distinctes. Les enveloppes sources historiques ont été supprimées : l’adresse exacte, les délégués et la disposition du code de l’ancien microbanc ne sont plus vérifiables. Les écarts Cell et registre (y compris les hausses) ne sont donc pas une mesure isolée du changement des constantes. Aucun gain ni régression intrinsèque attribuable au nettoyage n’est démontré. Les resets des registres, effectivement concernés, mesurent désormais directement leur coût sans allocation.

### Mega-CD II — Final Fight CD PAL

Même sauvegarde permanente `Input.McdII.FinalFight.Reference.state`, SHA-256 `68DA44A386C22AF2EDE7D35B5B3CF2041C9EB32D3A54D985D64E83FD40434826`. Même image CUE originale présente au chemin conservé par la référence. BIOS original lu directement dans `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware\Mega CD - M2 V2.00.bin`, SHA-256 `FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB`, vérifié avant chargement ; aucune copie. Configuration enregistrée réutilisée ; sélection matérielle explicite actuelle `mega-cd-be2200g02a02-mce3` (MCE3/LC89515), la référence ancienne ne conservant pas encore cette sélection.

Assemblage réel `BoardFactory.Create`/`SegaBoard`, même framebuffer 1024 × 626, pitch 4096, audio 44 100 Hz, tiering désactivé. CPU 68000 interprétés ou natifs selon le mode demandé ; aucune compilation dynamique propre au MCE. À chaque passage : restauration de la sauvegarde, entrées neutres, 50 images de chauffe et 200 mesurées. Un passage préalable écarté puis cinq reprises. Chronométrage limité à `RunFrame`, empreintes hors intervalle, aucun build ni autre benchmark simultané. Les deux cœurs et cartes sont libérés dans `finally`.

| Configuration | Historique → courant médian, FPS | Écart | Courant min / moyenne / max | Allocation par image |
| --- | ---: | ---: | ---: | ---: |
| Debug Interpreter | 39.43 → 39.08 | -0.88 % | 37.42 / 38.81 / 39.37 | 12627.88 octets |
| Debug Dynarec | 50.85 → 49.75 | -2.16 % | 48.26 / 49.48 / 50.47 | 73614.24 octets |
| Release Interpreter | 678.11 → 655.68 | -3.31 % | 578.00 / 637.33 / 662.32 | 1669.12 octets |
| Release Dynarec | 515.09 → 496.94 | -3.52 % | 452.89 / 488.72 / 501.40 | 62699.80 octets |

Les vingt reprises retrouvent les 214 092 000 cycles, l’état `F5D045EEA8CD9BF3C5CD4F6CDDFE7B0EE8B400F6F53D265A4B9191D6D565CAC3` et le framebuffer `C70255D0E7C9555D126A26E99627CE14AFAE1741E49A10C5C7F99CE549A6C9EC` historiques. Le PCM du dernier tampon complet de 9 600 échantillons, padding compris, vaut `5A2059194DA0B586B5597D9954FB30B990C60B84C99849C4886FA7D2C56C1716` dans les quatre modes et toutes les reprises ; cette convention ne reconstitue pas la collecte PCM de l’ancien lanceur et ne certifie pas son empreinte historique.

Les médianes FPS sont légèrement inférieures aux anciennes, mais les plages se recouvrent dans les quatre configurations. Les sources du banc historique, sa sélection exacte de carte et son environnement de mesure ne sont plus entièrement reproductibles : cette comparaison ne démontre ni régression ni neutralité stricte du seul nettoyage. Aucun changement de production ni optimisation compensatoire n’est entrepris à partir de ces écarts. Aucun profileur lancé.

Résultats JSON conservés dans `artifacts/Tests_Chips/Controllers/Fujitsu/MCE/Results/Mce.Current.{Debug,Release}.json` et `artifacts/Tests_Machines/Sega/MegaCd/Results/MegaCd.FinalFight.Mce.Current.{Debug,Release}.{Interpreter,Dynarec}.json`. Les sources, projets, binaires et objets temporaires créés pour ces contrôles sont retirés après consolidation ; les références préexistantes, BIOS, jeux et sauvegardes sont conservés.

Compilation des lanceurs Debug/Release réussie. La restauration NuGet a signalé NU1900 (source de données de vulnérabilités inaccessible dans cet environnement) ; aucun diagnostic désactivé. Les DLL Chips utilisées par le lanceur machine et celles de la compilation ciblée courante ont des empreintes identiques. Aucun nouveau test permanent ni campagne d’autres jeux.
