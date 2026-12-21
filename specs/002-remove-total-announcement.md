# Conception — `QuizzStart` (Suppression annonce total)

> **Statut :** `Déployé`
> Étapes 4 (implémentation) et 5 (tests automatisés dans `tests/`) terminées. Reste l'étape 6 (déploiement et validation finale dans Streamer.bot).

## 1. Contexte et contrainte clé

Le `README.md` a été mis à jour pour indiquer que le bot pose la première question sans annoncer le nombre total de questions au préalable. Actuellement, `QuizzStart.cs` envoie un message indiquant : "Début du quizz de {totalQuestions} questions !...".

## 2. Décision principale

Modifier `QuizzStart.cs` pour supprimer l'affichage de `totalQuestions` dans le message d'introduction.

- Le message de début doit uniquement indiquer la durée par question.
- La variable `totalQuestions` sera toujours calculée pour la boucle, mais ne sera plus affichée dans le message initial.

## 3. Variables globales

Aucune nouvelle variable n'est requise.

## 4. Comportement de `QuizzStart`

```text
Execute()
1. Vérification de sécurité (Quizz_IsActive)
2. Vérification de l'existence du fichier
3. Lecture des questions
4. Calcul du total (interne uniquement)
5. Initialisation des scores et flags
6. Message de début (sans le total) : "Vous avez 60 secondes pour répondre à chaque question."
7. Boucle des questions (inchangée)
8. Clôture (inchangée)
```

## 5. Fichiers impactés

- Modifié : `QuizzStart.cs`
- Inchangés : `QuizzAnswer.cs`, `QuizzTop.cs`, `README.md`
