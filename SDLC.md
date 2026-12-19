# Cycle de développement (SDLC) — Fichier de référence

Ce fichier est la référence du cycle de développement suivi pour ce projet.
Il décrit l'enchaînement des étapes, dans l'ordre, sans étape intermédiaire implicite.

## Le cycle

1. **Le propriétaire du produit (product owner) change le fichier `README.md` ou le fait changer.**
   - C'est le point de départ du cycle et la source de vérité du projet.
   - Sans changement du `README.md`, il n'y a pas de nouveau cycle.

2. **Analyse du fichier `README.md` (son changement).**
   - Comprendre ce qui a changé dans le `README.md` et ce qu'il implique pour l'application.
   - Créer une fiche de spec dédiée dans `specs/NNN-<sujet>.md` (ex. `specs/001-quizzstop.md`) et y consigner l'analyse.

3. **Nouvelle conception de l'application.**
   - Concevoir la modification ou l'ajout correspondant au changement analysé dans la même fiche `specs/NNN-<sujet>.md`.
   - Indiquer le statut en tête de fiche (`Conception`, `Implémenté`, `Testé`, `Déployé`).

4. **Implémentation.**
   - Mettre en œuvre la conception dans le code.

5. **Test.**
   - Créer et exécuter les tests automatisés dans le répertoire `tests/` pour vérifier que l'implémentation fonctionne comme conçu.
   - Mettre à jour le statut de la fiche `specs/NNN-<sujet>.md` à `Testé`.

6. **Déploiement.**
   - Mettre la version testée en place (y compris la validation finale dans Streamer.bot).
   - Mettre à jour le statut de la fiche `specs/NNN-<sujet>.md` à `Déployé`.

7. **Maintenance.**
   - L'application déployée est maintenue dans son état actuel.

8. **Fin.**
   - Le cycle se termine ici. La fiche `specs/NNN-<sujet>.md` est conservée comme historique.
   - Un nouveau changement du `README.md` par le propriétaire du produit (product owner) redémarre le cycle à l'étape 1.

## Résumé

```text
Le propriétaire du produit (product owner) change README.md (ou le fait changer)
  -> Analyse du changement de README.md
  -> Nouvelle conception de l'application
  -> Implémentation
  -> Test
  -> Déploiement
  -> Maintenance
  -> Fin
```
