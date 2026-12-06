# Revue f5f573a : cablage WRITE/FORMAT et nettoyage

Perimetre : unifier uniquement le raccordement physique AIC010/AIC250 de WRITE/FORMAT ; conserver les decisions de commandes et les sequences INDEX/portes/donnees. Ne pas modifier les ASIC, les codecs ou le firmware. Pas de nouveau chantier TTL ou 8085.

- [x] 1. Reference avant changement du chemin execute.
  - [x] Creer tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/ACB4000/Adaptec.WriteWiring.Performance.Temporary.Tests.cs : mesurer les canaux materiels WRITE et FORMAT, meme sequence et signatures Debug/Release, sept passages apres chauffe ; conserver artifacts/adaptec-write-wiring-f5f573a/reference-{debug,release}.csv.
- [x] 2. Cablage commun.
  - [x] Creer ACB4000/Services/Acb4000.Wiring.Write.cs avec une instance de carte possedant paire MFM, demi-cellule, porte et demarrage ; y deplacer exactement les appels sequencer.ClockBit/encoder.ClockBit et la publication de la porte.
  - [x] Modifier Acb4000.cs/Wiring.Buffer.cs et les constructeurs Write.Channel/Format.Channel.Sequencer pour emprunter cette instance ; conserver dans les canaux uniquement l’arret WRITE et les decisions INDEX/ID/DATA/fin FORMAT. Ne pas ajouter de callback par cellule.
  - [x] Modifier le test existant Scsi.HostAdapter.Acb4000Wiring.Tests.cs pour verifier le meme cablage et encodeur empruntes par les deux canaux.
- [x] 3. Nettoyage cite par la revue.
  - [x] Modifier Read.Channel.cs pour supprimer seenCells et initialiser physicalSynchronization lors de son affectation ; retirer le parametre sequential de Format.Channel.cs et l’argument correspondant de Format.cs.
  - [x] Retirer le commentaire orphelin et les imports inutiles de Write.Channel.cs et Aic010.Sequencer.*.cs, sans autre reformatage ni changement de logique.
- [x] 4. Validation ciblee et cloture.
  - [x] Compiler Acorn et les tests necessaires Debug/Release ; executer les commandes physiques WRITE, FORMAT, attentes INDEX, portes et reset ainsi que le test de partage, en reutilisant les controles existants.
  - [x] Mesurer les deux memes parcours materiels apres mutualisation, comparer signatures et dispersion aux references, corriger une eventuelle regression due aux appels extraits ; consigner tous les resultats ici.
  - [x] Supprimer le seul banc temporaire ; conserver les CSV, verifier diff et duplication supprimee. Aucun commit automatique ni campagne generale.

Reference : le banc configure un microprogramme de sortie stable identique dans les deux adaptateurs pour mesurer le cablage physique, pas un formatage complet de piste. Le premier essai FORMAT ne mettait pas WG en activite ; le fixture est corrige avant tout changement de production. Les sequences completes restent couvertes par les tests de commandes existants.

| Build | Parcours | Mediane ns/cellule | Min/max |
| --- | --- | ---: | ---: |
| debug | WRITE | 127.105 | 121.760/145.274 |
| debug | FORMAT | 183.332 | 173.594/221.073 |
| release | WRITE | 16.782 | 16.059/17.826 |
| release | FORMAT | 19.361 | 18.178/20.574 |

Premier candidat commun : signatures identiques, WRITE Debug 127.105 -> 142.781 ns (+12.33%), FORMAT 183.332 -> 173.386 ns ; Release WRITE 16.782 -> 17.844, FORMAT 19.361 -> 18.721. Le chemin ajoute des appels aux accesseurs auto et au setter de porte meme quand elle ne change pas.
- [x] Modifier seulement Wiring.Write.cs pour lire ses champs prives dans le chemin chaud et appeler la notification de porte uniquement sur changement ; supprimer le relais ClockCell/ClockNativeCell devenu inutile dans les deux adaptateurs. Refaire les deux memes mesures, sans changer l’algorithme.

Apres retrait des accesseurs internes et relais : WRITE Debug 137.446 ns (encore +8.14%), Release 16.767 ns (equivalent). Dernier cout visible ajoute : deux lectures de proprietes du cablage apres chaque bit WRITE, et Started deux fois pour FORMAT.
- [x] Renvoyer ces deux niveaux observes en parametres out de Wiring.Write.ClockBit plutot que rappeler leurs accesseurs dans les canaux ; memes instants de lecture et memes decisions. Mesurer les deux parcours et valider les commandes concernees.

Consigne utilisateur confirmee : compenser uniquement le surcout de mutualisation ACB4000, puis cloturer ; aucune optimisation supplementaire de carte ou des ASIC.
- [x] Dans Wiring.Write.cs, conserver la reference immuable du sequencage au constructeur au lieu de rappeler aic.Sequencer par bit ; supprimer le getter Started devenu inutilise. Dans les deux canaux, tester directement les deux valeurs de phase plutot que leur getter Complete ; dans WRITE, demander le sequencage au seul arret effectif. Ce sont uniquement des appels redondants apparus lors de l’extraction.

Arret des essais demande par l’utilisateur : conserver la mutualisation, ne pas poursuivre l’optimisation de l’ACB4000 si l’ecart est dans la dispersion. Le dernier essai (reference du sequencage cachee et tests de phase directs) a donne WRITE Debug 146.182 ns, FORMAT 157.572 ns, Release 17.699/19.267 ns. Faute de benefice reproductible pour WRITE, cet essai seul est retire. Version finale retenue : final-out-{debug,release}.csv, WRITE Debug +5.91%, Release equivalent. Aucune nouvelle mesure historique ni campagne d’optimisation.

## Resultats finaux retenus

Le dernier essai est annule, seule la version mutualisee final-out est conservee. Chaque ligne : sept passages apres trois chauffes, 1 000 000 cellules par passage, meme sequence et memes etats observes. Les 27 methodes de tests existants selectionnees sont enumerees dans artifacts/adaptec-write-wiring-f5f573a/functional-filter.txt ; leurs theories produisent 44 cas.

| Build | Chemin | Avant ns/cellule (min/max) | Apres ns/cellule (min/max) | Ecart temps | Signature avant/apres |
| --- | --- | ---: | ---: | ---: | ---: |
| debug | WRITE | 127.105 (121.760/145.274) | 134.615 (131.600/144.709) | +5.91% | 281513631728820 |
| debug | FORMAT | 183.332 (173.594/221.073) | 170.586 (162.550/174.713) | -6.95% | 281543696499892 |
| release | WRITE | 16.782 (16.059/17.826) | 16.747 (15.985/17.783) | -0.21% | 281513631728820 |
| release | FORMAT | 19.361 (18.178/20.574) | 19.875 (18.794/27.797) | +2.65% | 281543696499892 |

WRITE Debug : +5.91% entre medianes, avec plages 121.761–145.274 et 131.600–144.709 ns qui se recouvrent. Release WRITE equivalent (-0.21%). FORMAT Debug -6.95%, Release +2.65% avec dispersion. Ce relevé ne prouve ni gain general de carte ni regression reproductible ; aucun objectif FPS n’en est deduit. Arret des essais conformement a la demande utilisateur.

Conservation du comportement : la reference RD/REF precede toujours INDEX ; FORMAT peut fermer WG entre CLOCK et DATA ; la fin WRITE et les continuations ID/DATA/INDEX FORMAT restent dans leurs canaux. Une seule paire MFM, un seul etat de demi-cellule, une seule porte physique et un seul indicateur de demarrage dans Wiring.Write. Les notifications propres aux vues de commandes sont conservees pour ne pas modifier leur interface. Aucun reset de l’encodeur, aucune nouvelle horloge ni copie de tampon.

Nettoyage demande : seenCells retire ; affectation directe de physicalSynchronization ; sequential retire du seul canal materiel FORMAT et de son appel ; commentaire orphelin et imports herites supprimes. Les references logicielles de tests, leurs parametres et les ASIC ne sont pas modifies algorithmiquement.

Validation finale sur la version conservee : 44/44 cas cibles Debug et 44/44 Release, sans echec ni ignore. Ils couvrent les ecritures physiques, FORMAT, attentes INDEX, portes, defauts/reset, deux controles de lecture materielle et l’identite du cablage partage. Compilations ciblees reussies dans les deux builds. Aucun test ASIC, aucune campagne generale ni benchmark machine ajoute.

Cloture : source du banc temporaire supprimee ; CSV et filtre de validation conserves. Aucune copie binaire temporaire propre a ce banc n’a ete creee. Diff verifie, les appels sequencage/encodeur n’existent plus que dans le raccordement commun. Aucun commit effectue.
