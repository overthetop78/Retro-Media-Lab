# ATA PIO — décisions définitives du complément

Référence de départ : `4c648685`. Complément utilisateur 757bd0ae-d85a-4904-9aaa-743328c20e54, intégré au déplacement et aux corrections du commit `9745dcc`.

## Comportement matériel conservé

Référence documentaire retenue : **Seagate 36111-001 Rev. C, sections 5.4.9 et 5.4.10**. READ MULTIPLE termine le transfert du bloc contenant un secteur corrompu avant d'arrêter la commande. Les valeurs des registres après ce transfert ne sont pas spécifiées par ce manuel.

Conserver le chargement complet du bloc en erreur et `CompleteSector`. Ne pas introduire d'arrêt au premier secteur corrompu ni d'état `_lastLoadedSectorCorrupted`.

## Corrections fonctionnelles

- Avant de remplacer une image ou ses signaux, arrêter l'activité des anciens signaux. Au reset, arrêter également les nouveaux signaux s'ils sont différents.
- Mutualiser l'arrêt et le remplacement des références entre l'observation publique et l'événement temporisé. Garder les différences existantes : l'observation publique réinitialise les registres et réglages du périphérique ; l'événement interrompt le transfert sans ajouter ce reset.
- Ne pas supprimer les vérifications de changement de disque aux accès publics ni aux frontières des événements temporisés.
- Attendre correctement une lecture sectorielle réellement différée : `IsCompletedSuccessfully` / `Result`, sinon `AsTask().GetAwaiter().GetResult()`.
- Conserver globalement `IDiskSectors.ReadSectorAsync` : les médias peuvent effectuer de vraies lectures asynchrones. Le relais synchrone reste local à ATA.

## Optimisations retenues

- Réutiliser l'image déjà observée dans les accès aux registres et `StartCommand`, sans rappeler inutilement le délégué disque.
- Retirer les vérifications privées redondantes de `ReadData` et `WriteData`, puis leur helper devenu inutilisé.
- Employer les variables locales de périphérique et de buffer ; utiliser le masque de 512 octets dans le compteur de lecture PIO.
- Utiliser un chemin direct quand la taille physique est de 512 octets et `Math.DivRem` pour les autres tailles.
- Pour une écriture physique partielle, préserver les octets voisins dans un tampon `ArrayPool`, restitué dans `finally`. `WriteSector` consomme ou copie les données avant son retour.
- Calculer la capacité une seule fois dans la préparation du bloc de lecture.

Ces opérations ne changent ni la temporisation, ni le format du buffer, ni les modes PIO 8/16 bits.

## Organisation et validation

Le contrôleur appartient à `src/RetroMediaLab.Emulation/Controllers/ATA/PIO/`. Les quatre contrats matériels communs restent dans Chips. Les fixtures disque de test sont génériques et partagées, sans dépendance envers un contrôleur Hitachi.

Les tests ciblés couvrent les signaux remplacés, le reset, la récupération du disque à chaque mot, les lectures différées, le bloc multiple en erreur, les tailles sectorielles et les accès PIO existants. Les mesures CPU et allocations, leurs protocoles et les résultats de validation sont conservés dans [le relevé ATA PIO](ata-pio-relocation.md).
