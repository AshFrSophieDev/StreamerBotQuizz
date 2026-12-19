# Cycle de développement (SDLC) — Fichier de référence

Ce fichier est la référence du cycle de développement suivi pour ce projet.
Il décrit l'enchaînement des étapes, dans l'ordre, sans étape intermédiaire implicite.

## Le cycle

1. **Le propriétaire du produit (product owner) change le fichier `README.md` ou le fait changer.**
   - C'est le point de départ du cycle et la source de vérité du projet.
   - Sans changement du `README.md`, il n'y a pas de nouveau cycle.

2. **Analyse du fichier `README.md` (son changement).**
   - Comprendre ce qui a changé dans le `README.md` et ce qu'il implique pour l'application.

3. **Nouvelle conception de l'application.**
   - Concevoir la modification ou l'ajout correspondant au changement analysé.

4. **Implémentation.**
   - Mettre en œuvre la conception dans le code.

5. **Test.**
   - Vérifier que l'implémentation fonctionne comme conçu.

6. **Déploiement.**
   - Mettre la version testée en place.

7. **Maintenance.**
   - L'application déployée est maintenue dans son état actuel.

8. **Fin.**
   - Le cycle se termine ici.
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
