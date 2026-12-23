# Conservation des installations pendant les builds et mises à jour

## Demande

Un build, une mise à jour ou une réinstallation doit conserver les modules et cœurs déjà installés qui ne sont pas remplacés. Étudier également comment éviter de reconstruire les composants inchangés. Cette note prépare une étude ultérieure ; elle ne modifie aucun script.

## Fonctionnement constaté

`scripts/local-building/build.ps1`, dans `New-RetroMediaLabBuild`, supprime récursivement le dossier de sortie de l’application et son staging avant publication. Le dossier `Modules` est ensuite reconstruit avec les modules sélectionnés. Un module installé dans cette sortie mais absent de la sélection n’est donc pas conservé.

Le script appelle `dotnet publish` pour l’application, chaque module sélectionné, le lanceur et l’updater. Un appel de publication n’implique pas que MSBuild recompile effectivement chaque fichier : distinguer compilation incrémentale, publication et copie des sorties.

Les cœurs externes installés dans `Emulation/Machines/<marque>/Core` sont distincts des modules de l’application livrés dans `Modules/<module>`.

## Questions à étudier

- Comment inventorier les fichiers possédés par chaque composant pour ne remplacer ou retirer que les siens ?
- Comment préserver les modules non sélectionnés sans conserver les anciens fichiers d’un module effectivement remplacé ?
- Comment reprendre une mise à jour interrompue sans mélanger deux versions ?
- Quelles dépendances partagées imposent réellement de republier ou reconstruire un module ?
- Quelles sorties incrémentales restent valides selon la configuration, le SDK et les sources ?
- Les parcours de l’updater, de l’installation et de la réinstallation préservent-ils les modules indépendants et les données utilisateur ?
- Comment traiter un fichier ou un composant devenu obsolète, avec un périmètre de suppression explicite ?

## Vérifications attendues lors de l’étude

Comparer un build inchangé, un changement limité à l’application, un changement limité à un module, une évolution du SDK, une mise à jour interrompue et une réinstallation. Vérifier la conservation des modules non remplacés, des cœurs téléchargés et des données utilisateur. Ne pas modifier le fonctionnement de publication avant d’avoir établi ces responsabilités.
