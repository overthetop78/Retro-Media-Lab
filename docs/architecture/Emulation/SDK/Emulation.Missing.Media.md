# Médias introuvables dans les configurations

## Comportement

Lors du chargement d'une configuration enregistrée, les références aux médias qui n'existent plus sont retirées après résolution des chemins relatifs. Le lecteur devient vide ; sa définition, ses réglages et les autres éléments de configuration sont conservés. Les fichiers médias ne sont ni déplacés ni supprimés. Le détachement est réenregistré sur disque lors de la sauvegarde normale suivante ; les chargements suivants appliquent également le filtrage.

Le contrôle commun `EmulationSdk.ConfigurationFiles.MediaExists()` admet un fichier ou un dossier existant. Il s'applique aux médias montés de toutes les catégories, indépendamment de la marque ou du format : cartouches, disquettes, cassettes, disques optiques, disques durs et autres supports déclarés. Il ne valide pas le contenu d'une image ni la présence de ses éventuels fichiers annexes.

Les 24 modules utilisent le contrôle avant que la configuration restaurée soit présentée aux options. Les anciens champs `InitialDiskPath` et `Floppies` de Commodore, ainsi que `InitialContent` de Sinclair et SNK, sont également nettoyés. Les chemins de firmware et les répertoires de réglages ne sont pas filtrés comme des médias montés.

Les fichiers C# modifiés suivent la nomenclature à points. Aucun message utilisateur ni traduction supplémentaire n'est ajouté. Le contrôle intervient au chargement des configurations, pas pendant l'exécution des images émulées.

## Validation du 14 décembre 2026

Référence avant modification : `ee316d207`.

- SDK et 24 modules compilés en Debug et Release, zéro erreur et zéro avertissement.
- 71 contrôles existants passent dans chaque configuration : résolution des chemins et contrat de sérialisation des documents.
- 24 contrôles temporaires supplémentaires passent dans chaque configuration, un par module. Ils construisent un document enregistré contenant des références absentes dans les catégories déclarées et un fichier ensuite déplacé, puis utilisent le véritable magasin de configuration. Le chargement conserve la machine, retire les références absentes et permet la description des options et du stockage sans média monté. La configuration nettoyée est réenregistrée et rechargée. Le contrôle SDK admet aussi les fichiers et dossiers présents.
- Les premières données de test tentaient de sauvegarder des montages incompatibles avec le modèle choisi ; les validations existantes les rejetaient. Le test a été corrigé pour préparer directement le document périmé à charger, sans affaiblir les validations de sauvegarde en production.
- Les tests temporaires et leurs fichiers ont été retirés après validation. Les tests préexistants sont conservés. Les avertissements préexistants du projet LocalEmulationTests ne sont pas modifiés.

Aucune automatisation de l'interface ni campagne de jeux n'est exécutée pour cette correction. Les cas portent sur les magasins et descriptions réellement utilisés par les modules ; ils ne constituent pas une vérification visuelle de tous les modèles de machines.
