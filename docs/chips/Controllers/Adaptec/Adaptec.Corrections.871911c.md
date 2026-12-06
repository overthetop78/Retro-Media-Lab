# Corrections des revues 871911c

Sources : Adaptec.Revue.871911c.md et demande complementaire de supprimer les chemins materiels paralleles. Priorite explicite : AIC250 unique, puis nettoyage des autres ASIC. Aucun portage 8085. Conserver les codecs requis par les images ; les references logicielles de test quittent la production. Ne pas modifier le sequencement bit par bit de l’ECC.

- [x] 1. References ciblees.
  - [x] Creer tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/ACB4000/Adaptec.Revue.Performance.Temporary.Tests.cs : ECC octet/bit, codec ECC et synchroniseur attente/acquisition/marque ; mesures Debug/Release, sept passages, sommes verifiees ; ecrire artifacts/adaptec-review-871911c/reference-{debug,release}.csv.
- [x] 2. Un seul AIC250 et un seul chemin materiel en production.
  - [x] Creer AIC250/Interfaces/IAic250.cs et Services/Aic250.cs possedant les trois fonctions existantes ; ajouter l’instance unique dans Acb4000.Wiring.Buffer.cs et la transmettre dans Acb4000.cs aux quatre canaux.
  - [x] Modifier Acb4000.{Read.Channel,Write.Channel,Format.Channel,Format.Channel.Sequencer,Parameters.Channel}.cs pour emprunter cette puce ; relier les resets aux portes lecture/ecriture et conserver les delais physiques existants.
  - [x] Deplacer les moteurs logiciels autonomes dans les tests de reference, adapter les tests qui les utilisent ; supprimer leurs constructeurs/branches de production. Conserver les codecs d’images encore appeles hors tests et les separer des canaux materiels, sans modifier leurs algorithmes.
- [x] 3. Nettoyage demande des ASIC et du calcul partage.
  - [x] Creer Common/Checksums/Crc32.Msb.cs avec le noyau mathematique deja existant ; raccorder Aic010.Ecc.Byte.cs et le codec Acb4000.ErrorCheck.cs sans melanger leurs etats/registres et sans ajouter d’appel dans le chemin chaud.
  - [x] Rattacher les commentaires de Aic300.cs aux methodes concernees ; supprimer size dans Aic300.cs/Buffer.cs ; retirer les alias MFM de carte et utiliser Aic250MfmConstants dans les appelants.
  - [x] Scinder Aic010.Clocks.cs/Clocks.Generator.cs et Aic010.Sequencer.{Program,Registers,Buffer,Clock,Branch,Stack,State,Synchronization}.cs selon la table ; aucun changement algorithmique.
  - [x] Dedupliquer les adresses de polynome Aic010.{Registers,Ecc}.Constants.cs et CellsPerBit de Aic250.Write.Encoder.Constants.cs ; utiliser les constantes ECC existantes dans le fichier octet.
- [x] 4. Contrats et finitions.
  - [x] Completer les interfaces publiques Adaptec et leurs implementations avec les seuls signaux utilises par la carte ; remplacer ses acces internes ; verifier les autres usages d’InternalsVisibleTo Acorn avant suppression, documenter ceux qui empechent sa suppression sans sortir de ce lot.
  - [x] Modifier IAic010.Sequencer.Bus.cs avec les huit signatures obligatoires ; adapter les trois buffers de tests avec des contrats explicites, sans repli immediat lorsque le mode horloge est demande.
  - [x] Renommer Acb4000.Command.Command.Options.cs en Acb4000.Command.Options.Tests.cs ; supprimer les imports inutiles de Aic010.Ecc.Tests.cs et Acb4000.Wiring.Clocks.cs ; retirer les tests null inutiles de Wiring.Buffer.cs.
- [x] 5. Validation et resultats.
  - [x] Completer uniquement les tests existants AIC250 et raccordement pour verifier la puce empruntee et ses portes ; executer les tests Adaptec Debug/Release, notamment les 718 controles Debug dans une campagne complete apres correction.
  - [x] Reprendre le meme banc temporaire avant/apres, comparer les signatures, timings et dispersion ; verifier que la mesure AIC250 succes detecte effectivement une marque, distincte du chemin d’attente.
  - [x] Ajouter les resultats et reserves au present fichier ; supprimer le banc temporaire et ses artefacts binaires propres, conserver les CSV ; verifier le diff et l’absence de chemins logiciels materiels en production. Aucun commit automatique.

## References de cette revue

| Build | Chemin | Mediane ns/op | Min/max | Signature |
| --- | --- | ---: | ---: | ---: |
| debug | ECC-firmware-byte | 12.859 | 11.939/14.195 | 970662610688 |
| debug | ECC-programmable-byte | 14.417 | 11.998/25.870 | 755914298624 |
| debug | ECC-firmware-bit | 18.620 | 16.555/19.578 | 687194773248 |
| debug | Codec-firmware | 7.789 | 6.323/8.738 | 8428257718272 |
| debug | Codec-programmable | 53.033 | 46.889/54.514 | 8130004996096 |
| debug | AIC250-wait | 14.723 | 11.711/17.097 | 0 |
| debug | AIC250-mark | 13.378 | 11.209/15.139 | 4096 |
| release | ECC-firmware-byte | 3.620 | 3.461/6.109 | 970662610688 |
| release | ECC-programmable-byte | 3.507 | 3.474/5.406 | 755914298624 |
| release | ECC-firmware-bit | 7.424 | 5.666/9.120 | 687194773248 |
| release | Codec-firmware | 2.024 | 1.971/2.739 | 8428257718272 |
| release | Codec-programmable | 9.017 | 8.561/10.165 | 8130004996096 |
| release | AIC250-wait | 2.659 | 2.460/4.398 | 0 |
| release | AIC250-mark | 2.493 | 2.467/5.114 | 4096 |

Le nouveau scenario AIC250 reussit exactement 4096 detections AMD pour 4096 acquisitions par passage (851968 cellules) ; le scenario sans marque retourne zero explicitement. Les deux sont distingues. Le timing ECC bit est separe du timing octet, sans regroupement des horloges. La fiche AIC250 pages 2/3 confirme RG/WG et indique WG comme porte de sortie, pas comme reset global : aucun reset global arbitraire ajoute au changement de commande.

Details point 2 : les quatre references autonomes sont conservees dans tests/.../ACB4000/References/Acb4000.{Read,Write,Format,Parameter}.Channel.Reference.cs, avec leurs algorithmes et assertions existants. Les codecs Acb4000.{ErrorCheck,ErrorCorrection,Field.Codec,Field.Id,Mfm.Encoding}.cs sont separes sous ACB4000/Codecs ; le decodeur de mots y sert a l’assemblage/annotation des champs, et la correction de rafale reste necessaire au firmware apres ses reprises. Ils ne remplacent pas le sequencement materiel AIC010/AIC250.

Acces ami Acorn : usage hors Adaptec effectivement identifie, Sn74S163.CaptureRisingClock/ResolveClock et son reseau d’horloges partage dans SystemClock.Generator. Ne pas modifier le TTL durant ce lot Adaptec. InternalsVisibleTo Acorn est donc conserve avec cette reserve ; les raccordements Adaptec utilisent desormais uniquement leurs membres publics. InternalsVisibleTo LocalEmulationTests reste pour les diagnostics des tests. Aucune affirmation de suppression totale de ces deux declarations.

Validation en cours : le premier passage carte a revele que remplacer le rearmement de recherche existant par le seul niveau RG empeche une nouvelle acquisition apres une marque invalide lorsque RG reste actif. Correction a effectuer dans Aic250.cs/IAic250.cs et Acb4000.Read.Channel.cs : exposer le rearmement de la seule synchronisation existante, sans reset de la voie ecriture ni du pipeline. La fiche decrit l’entree 1’s RESET (page 2) ; son raccordement electrique exact reste non reconstitue ici. Conserver l’action de rearmement deja presente dans le modele de firmware, ne pas inventer une nouvelle sequence 8085/ports.
- [x] Raccorder le rearmement existant des BeginIdRead/BeginDataRead a Aic250.ResetReadSynchronization ; ajuster le controle existant de voies independantes et relancer la campagne Debug complete.

Validation : 156/156 controles ASIC Debug et Release ; 719/719 carte/raccordement Debug dans une campagne complete apres correction, puis 719/719 Release. Les 718 cas precedents sont tous presents ; seul le controle d’identite des trois voies de l’AIC250 partage a ete ajoute a la campagne carte. Les corps de methodes du sequencage sont conserves par comparaison au commit parent.

Derniere verification de contrat : completer IAic300.cs avec HostArbitrationPending, HostInputEnabled, SetHostBusInputs et AdvanceHostInterfaceNanoseconds, deja publics et appeles par la carte. Signatures seulement, aucune modification du chemin execute ; compilation des implementations suffisante, pas de repetition des 719 controles.

## Resultats avant/apres

Sept passages par chemin apres trois chauffes, tiering desactive. ns/octet pour ECC et codecs ; ns/bit pour ECC serie ; ns/cellule pour AIC250. Les parcours source sont identiques avant/apres ; aucune mesure FPS ni regroupement des horloges bit. Les sommes correspondent exactement dans les deux versions et dans les sept passages de chaque chemin.

| Build | Chemin | Avant ns/op (min/max) | Apres ns/op (min/max) | Ecart temps | Signature |
| --- | --- | ---: | ---: | ---: | ---: |
| debug | ECC-firmware-byte | 12.859 (11.939/14.195) | 11.727 (11.450/12.544) | -8.80% | 970662610688 |
| debug | ECC-programmable-byte | 14.417 (11.998/25.870) | 11.414 (10.610/13.145) | -20.83% | 755914298624 |
| debug | ECC-firmware-bit | 18.620 (16.555/19.578) | 15.724 (15.273/16.928) | -15.55% | 687194773248 |
| debug | Codec-firmware | 7.789 (6.323/8.738) | 5.834 (5.230/9.181) | -25.10% | 8428257718272 |
| debug | Codec-programmable | 53.033 (46.889/54.514) | 43.036 (40.978/46.029) | -18.85% | 8130004996096 |
| debug | AIC250-wait | 14.723 (11.711/17.097) | 11.835 (10.865/17.876) | -19.62% | 0 |
| debug | AIC250-mark | 13.378 (11.209/15.139) | 15.919 (11.689/17.154) | +18.99% | 4096 |
| release | ECC-firmware-byte | 3.620 (3.461/6.109) | 3.889 (3.065/4.698) | +7.41% | 970662610688 |
| release | ECC-programmable-byte | 3.507 (3.474/5.406) | 3.166 (2.670/7.723) | -9.73% | 755914298624 |
| release | ECC-firmware-bit | 7.424 (5.666/9.120) | 5.810 (5.383/6.492) | -21.73% | 687194773248 |
| release | Codec-firmware | 2.024 (1.971/2.739) | 1.921 (1.919/1.951) | -5.07% | 8428257718272 |
| release | Codec-programmable | 9.017 (8.561/10.165) | 7.344 (6.658/8.106) | -18.55% | 8130004996096 |
| release | AIC250-wait | 2.659 (2.460/4.398) | 2.699 (2.538/3.484) | +1.53% | 0 |
| release | AIC250-mark | 2.493 (2.467/5.114) | 2.467 (2.458/3.745) | -1.07% | 4096 |

Lecture des mesures : les controles non modifies varient eux aussi fortement (ECC bit, synchroniseur AIC250). Ne pas attribuer leurs baisses a la mutualisation, ni leur hausse a une regression de leur code source inchange. Le scenario AMD Debug varie de 13.378 a 15.919 ns, avec plages 11.209–15.139 et 11.689–17.154 ns qui se recouvrent. ECC firmware Release varie de 3.620 a 3.889 ns, plages 3.460–6.109 et 3.065–4.698 ns. Aucune regression reproductible n’est etablie sur ces deux cas ; aucun gain machine n’est revendique. Toutes les valeurs, positives comme negatives, sont conservees. Les codecs et le chemin ECC octet beneficient du noyau partage sans ajouter de callback par bit ; le sequencage materiel reste strictement serie.

La premiere campagne carte de cette revue comptait 715 reussites/4 echecs : perte du rearmement de synchronisation quand RG restait actif. La correction conserve le rearmement existant dans les BeginIdRead/BeginDataRead et le centralise dans Aic250.ResetReadSynchronization ; elle ne remet a zero ni l’encodeur, ni le pipeline, ni les autres ASIC. Deux campagnes completes apres correction : Debug 719/719, Release 719/719. Les assertions ne sont pas affaiblies.

Nettoyage : seules les sources du banc temporaire sont retirees ; les quatre references autonomes font partie des controles existants et restent sous tests/.../ACB4000/References. CSV et vues de la documentation constructeur conserves sous artifacts/adaptec-review-871911c. Aucun artefact binaire propre au banc n’a ete cree (il utilisait le projet de tests existant). Aucune recompilation globale pour ce nettoyage.

Reserve restante d’encapsulation : InternalsVisibleTo Acorn n’est pas retire, car le reseau SystemClock utilise encore les captures/resolutions de fronts et plages representees internes du SN74S163. Le supprimer sans modifier ce contrat TTL casserait AcornSystem. Ce lot ne change pas les algorithmes ni les interfaces de cette autre puce. Les ASIC Adaptec n’ont plus besoin de cet acces privilegie. InternalsVisibleTo LocalEmulationTests est un acces de tests, non un raccordement de machine.

Limite materielle : la fiche AIC250 decrit RG/WG et 1’s RESET ; le modele conserve son rearmement firmware existant sans pretendre avoir reconstitue le cablage electrique exact de cette derniere entree. Aucune simulation analogique ou temporisation nouvelle. Le portage du firmware sur 8085 n’est pas entrepris.
