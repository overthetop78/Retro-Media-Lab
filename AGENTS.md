# Validation ciblée des modifications

## 1. Respect du périmètre

- Respecter strictement la demande de l'utilisateur, sans extrapolation ni initiative hors périmètre.
- Respecter l'ordre des travaux demandé.
- Ne pas modifier d'autres composants pour compenser les défauts potentiels du composant étudié.
- Signaler et documenter les problèmes hors périmètre, sans les corriger sans autorisation.
- Ne pas transformer une demande d'analyse, de vérification ou de mesure en un chantier de développement.
- Ne pas introduire de fonctionnalité, d'abstraction ou de mécanisme non demandé.
- Ne pas utiliser d'agent IA secondaire ou local sans autorisation explicite.

## 2. Analyse préalable

- Avant chaque modification, identifier précisément le problème, sa cause et les éléments concernés.
- Déterminer les validations réellement nécessaires avant de modifier le code.
- Examiner l'implémentation existante avant de proposer une nouvelle solution.
- Privilégier la correction de la cause réelle plutôt que les contournements et les correctifs superficiels.
- Ne pas introduire d'hypothèse non vérifiée comme un fait établi.
- Ne pas refaire une analyse déjà effectuée si aucun changement ne la remet en cause.

## 3. Fidélité matérielle et fonctionnelle

- Privilégier les documentations officielles, les spécifications techniques, les analyses électroniques et les mesures réalisées sur le matériel réel.
- Ne pas considérer le comportement d'un autre émulateur comme une preuve absolue de fidélité matérielle.
- Respecter les particularités de chaque composant et de chaque variante matérielle.
- Préserver les registres, les compteurs, les phases, les horloges, les interruptions, les signaux, les échanges de données et leur synchronisation.
- Ne pas simplifier un comportement matériel dans le seul but d'améliorer les performances.
- Ne pas inventer de comportement lorsque les références disponibles sont insuffisantes.
- Distinguer une correction matérielle, qui peut légitimement modifier les résultats, d'une optimisation pure, qui doit préserver le comportement.

## 4. Sélection et pertinence des tests

- Identifier précisément ce que chaque test doit vérifier et pourquoi il est pertinent.
- Réutiliser prioritairement les tests existants.
- Exécuter uniquement les tests concernés par les modifications.
- Ajouter de nouveaux tests uniquement lorsqu'un comportement important n'est pas déjà couvert.
- Ne pas multiplier les tests redondants ou sans rapport direct avec la modification.
- Ne pas relancer des validations déjà réussies si aucune modification ne les remet en cause.
- Lorsqu'un test échoue, rechercher sa cause réelle avant de modifier le code.
- Ne jamais modifier les résultats attendus d'un test uniquement pour le faire réussir.
- Signaler séparément les échecs préexistants ou hors périmètre.
- Présenter les comportements effectivement vérifiés, et non uniquement le nombre de tests réussis.

## 5. Validation des performances

- Toute modification d'un chemin d'exécution critique doit faire l'objet d'une mesure avant et après.
- Établir une référence avant toute modification susceptible d'affecter les performances.
- Comparer les versions dans des conditions strictement identiques : configuration, charge de travail, paramètres, données et durée de mesure.
- Utiliser des mesures suffisamment représentatives pour distinguer un gain réel de la dispersion naturelle.
- Employer, lorsque nécessaire, un protocole alterné A/B/B/A pour limiter l'influence des variations de charge.
- Mesurer chaque optimisation indépendamment avant de la combiner avec d'autres.
- Comparer les performances en Debug et en Release lorsque la modification peut affecter différemment ces configurations.
- Vérifier les effets de l'inlining, des appels de méthodes et du code généré par le JIT lorsqu'un chemin critique est modifié.
- Ne pas considérer un renommage, un déplacement de code ou une extraction de méthodes comme automatiquement neutre en performances.
- Ne pas confondre le temps d'exécution d'une suite de tests avec les performances du composant testé.
- Ne pas annoncer de gain ou de régression sans résultats chiffrés suffisamment fiables.

## 6. Performances intrinsèques et intégration

- Lors de l'audit d'un composant, mesurer prioritairement ses performances intrinsèques.
- Distinguer le coût du composant de celui de son intégration dans une machine ou dans l'application.
- Ne pas utiliser systématiquement les FPS de la machine complète comme unique indicateur de performance.
- Une optimisation locale démontrée peut être conservée même si elle n'améliore pas significativement les FPS globaux, à condition de préserver la fidélité et de ne pas introduire de régression significative.
- Ne pas modifier un composant correct et performant pour compenser les défauts éventuels d'un scheduler, d'un CPU, d'un bus ou d'un autre composant.
- Reporter les problèmes d'intégration à l'audit du composant ou de la machine responsable.
- Si l'utilisateur demande uniquement une mesure locale, ne pas lancer de benchmark de la machine complète.

## 7. Conservation des optimisations

- Conserver uniquement les optimisations dont le bénéfice est démontré et reproductible sur des scénarios pertinents.
- Retirer les optimisations sans bénéfice mesurable ou introduisant une régression significative.
- Ne pas conserver une optimisation uniquement parce qu'elle paraît théoriquement plus rapide.
- Ne pas dégrader les performances pour améliorer uniquement l'organisation ou l'esthétique du code.
- Si une réorganisation introduit une régression, identifier et corriger sa cause sans abandonner inutilement l'objectif architectural.
- Préserver les corrections matérielles validées lors du retrait d'une optimisation.
- Ne pas complexifier inutilement le code pour obtenir un gain négligeable.
- Ne pas poursuivre les optimisations lorsque les objectifs demandés sont atteints.

## 8. Compilations ciblées

- Limiter les compilations aux projets nécessaires à la validation.
- Réutiliser les assemblies et les dépendances déjà compilées lorsqu'elles sont toujours valides.
- Ne pas lancer de compilation globale pour une modification locale sans nécessité identifiée.
- Ne pas recompiler systématiquement tous les modules après chaque modification.
- Ne pas recompiler plusieurs fois un projet inchangé sans justification.
- Distinguer une compilation de validation d'une campagne de tests.
- Ne pas transformer des avertissements de compilation hors périmètre en nouveaux travaux de correction.
- Réserver les compilations globales aux modifications transversales, aux validations qui les nécessitent réellement ou aux demandes explicites de l'utilisateur.

## 9. Présentation des résultats

- Présenter immédiatement les résultats chiffrés obtenus, sans attendre la fin de l'ensemble des travaux.
- Indiquer les valeurs avant et après, les unités, les configurations et les écarts en pourcentage.
- Fournir les valeurs minimales, moyennes et maximales lorsqu'elles sont pertinentes.
- Distinguer les résultats mesurés, les estimations, les hypothèses et les conclusions démontrées.
- Ne pas masquer une régression derrière une réussite fonctionnelle.
- Ne pas présenter une optimisation comme efficace sans fournir les mesures correspondantes.
- Préciser les limites des mesures, les validations manquantes et les éventuelles différences de protocole.
- Les tests fonctionnels contrôlent le comportement et la fidélité, mais ne prouvent pas l'absence de régression de performances.
- Un gain de performances ne prouve pas la fidélité matérielle.

## 10. Documentation et traçabilité

- Documenter les corrections réellement effectuées, leurs raisons et leurs résultats.
- Conserver les références techniques utilisées.
- Conserver les protocoles, les journaux de mesures et les résultats utiles aux comparaisons futures.
- Documenter les optimisations essayées, conservées ou retirées, ainsi que les raisons de ces décisions.
- Ne pas supprimer les références de performances historiques utiles.
- Ne pas modifier inutilement la documentation après chaque opération intermédiaire.
- Maintenir une documentation concise, exploitable et conforme au code réellement livré.

## 11. Clôture des travaux

- Considérer le travail comme terminé lorsque les objectifs demandés sont atteints et les validations pertinentes réussies.
- Ne pas rechercher de nouvelles optimisations ou corrections après avoir atteint ces objectifs.
- Nettoyer uniquement les fichiers temporaires devenus inutiles, sans supprimer les preuves de validation et les références de mesure.
- Ne pas relancer une campagne complète de tests ou une compilation globale pour un simple nettoyage de fichiers temporaires.
- Présenter un bilan final des modifications, des performances, des validations et des éventuelles réserves.
- Ne pas commencer un autre chantier sans demande explicite de l'utilisateur.

## 12. Principe fondamental

Analyser → Corriger → Mesurer → Valider → Documenter → Terminer.

Chaque action doit répondre à un besoin réel de la demande.

Ne pas multiplier les opérations inutiles, les tests redondants, les compilations répétitives ou les recherches hors périmètre.

La fidélité matérielle, la qualité architecturale, les performances et l'efficacité du travail sont des objectifs complémentaires. Aucun ne doit être sacrifié sans justification et sans autorisation de l'utilisateur.

## 13. Diagnostics, constantes et localisation

- Appliquer cette séparation à tous les prochains audits et aux projets concernés par leurs modifications.
- Placer signatures matérielles, identifiants, protocoles, noms officiels de composants et diagnostics techniques dans les constantes appropriées ; aucun texte littéral dans les méthodes.
- Nommer également les valeurs numériques fixes identifiables (capacités, dimensions, adresses, masques, bits de registre, offsets et signatures) dans les fichiers de constantes appropriés, sans modifier leurs valeurs ni les algorithmes.
- Mutualiser les identifiants d'erreurs génériques, par exemple CRC ou contexte invalide : ne pas les dupliquer pour chaque puce. Le composant et les valeurs associées sont des paramètres séparés.
- Réserver les erreurs propres à une puce aux situations matériellement spécifiques.
- Chips expose des identifiants et paramètres, jamais des textes destinés à l'affichage ni des appels à un service de traduction. Ne pas ajouter de dépendance vers un projet supérieur.
- Traduire les textes destinés à l'utilisateur dans la couche supérieure avec la localisation existante, sans second système ni coût de traduction dans les chemins d'exécution des puces.
- Réutiliser les traductions communes dans toutes les langues ; conserver les valeurs invariantes dans la base commune.
