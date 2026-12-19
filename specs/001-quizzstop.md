# Conception — `QuizzStop` (`!quizzstop`)

> **Statut :** `Testé`
> Étapes 4 (implémentation) et 5 (tests automatisés dans `tests/`) terminées. Reste l'étape 6 (déploiement et validation finale dans Streamer.bot).
> Source de vérité : le changement de `README.md` (ajout de
> l'action `QuizzStop` et de la commande `!quizzstop`,
> modérateurs / broadcaster).

## 1. Contexte et contrainte clé

`QuizzStart.cs` exécute une boucle **bloquante** : pour chaque
question, il attend jusqu'à 60 s en sondant toutes les 500 ms la
variable `Quizz_QuestionAnswered`, puis pose la question suivante.

Conséquence : `QuizzStop` ne peut pas se contenter de mettre
`Quizz_IsActive = false` et d'appeler `QuizzTop`. La boucle de
`QuizzStart` continuerait jusqu'à la fin du délai, annoncerait
la réponse, puis poserait la question suivante. L'arrêt serait
inefficace et le classement affiché deux fois.

## 2. Décision principale

Introduire un flag dédié, distinct de `Quizz_IsActive` :

```text
Quizz_StopRequested (bool, défaut false)
```

- `QuizzStop` ne fait que **demander** l'arrêt : il positionne
  le flag et retourne. Il ne touche ni à `Quizz_IsActive`, ni
  aux variables de la question en cours, ni à `QuizzTop`.
- `QuizzStart` reste le seul propriétaire du cycle de vie de la
  session : il surveille le flag et effectue la clôture unique
  (fin de session + affichage du classement via `QuizzTop`).

Avantage : pas de course entre deux actions écrivant les mêmes
variables globales ni d'affichage du classement en double.

## 3. Variables globales

| Variable | Type | Producteur | Consommateur | Rôle |
|---|---|---|---|---|
| `Quizz_IsActive` | bool | `QuizzStart` | `QuizzAnswer`, `QuizzStop` | Session en cours |
| `Quizz_StopRequested` | bool | `QuizzStop` | `QuizzStart` | Arrêt demandé (**nouveau**) |
| `Quizz_CurrentAnswer` | string | `QuizzStart` | `QuizzAnswer` | Réponse attendue, normalisée |
| `Quizz_QuestionAnswered` | bool | `QuizzAnswer` | `QuizzStart` | Question résolue |
| `Quizz_Winner` | string | `QuizzAnswer` | `QuizzStart` | Gagnant de la question |
| `Quizz_Scores` | Dictionary<string,int> | `QuizzStart`, `QuizzAnswer` | `QuizzTop` | Scores des joueurs |

## 4. Comportement de `QuizzStop` (nouveau fichier `QuizzStop.cs`)

```text
Execute()
1. Si Quizz_IsActive est faux :
     -> "Aucun quizz en cours." ; retour (aucune modification).
2. Si Quizz_StopRequested est déjà vrai :
     -> retour sans message (idempotent, pas de double accusé).
3. Sinon : Quizz_StopRequested = true ;
     -> "Arrêt du quizz demandé." ; retour.
```

- Déclencheur : commande `!quizzstop` uniquement
  (pas de déclencheur *Chat Message*, contrairement à
  `QuizzAnswer`).
- Aucun argument, aucune vérification d'utilisateur dans le C# :
  l'accès modérateurs / broadcaster est assuré par la
  configuration de la commande dans Streamer.bot, comme pour
  les autres actions.
- L'arrêt effectif a lieu au plus tard 500 ms après (intervalle
  de sondage de `QuizzStart`) pendant une question en cours, ou
  à la fin de la pause de 3 s en cours (initiale ou entre deux
  questions), où le contrôle en tête de boucle prend le relais.

## 5. Modifications de `QuizzStart.cs`

1. **Initialisation** : réinitialiser `Quizz_StopRequested`
   à `false` au démarrage, avec `Quizz_Scores` et
   `Quizz_IsActive`.
2. **Après la pause initiale de 3 s** : si le flag est vrai,
   sauter la boucle des questions et aller directement à la
   clôture (aucune question posée).
3. **En tête de chaque itération** : si le flag est vrai,
   sortir de la boucle sans poser la question suivante.
4. **Dans la boucle d'attente de 60 s** : sortir aussi quand
   le flag devient vrai, pas seulement sur
   `Quizz_QuestionAnswered`.
5. **Clôture de la question interrompue** : si l'arrêt a été
   demandé et que la question n'a pas été résolue, ne pas
   annoncer "Temps écoulé !" ni la bonne réponse ; passer
   directement à la clôture de session. Si la question avait
   déjà été résolue (`Quizz_QuestionAnswered` vrai), le
   message habituel "Bravo @..." est conservé et la pause de
   3 s avant la question suivante est sautée pour passer
   directement à la clôture.
6. **Clôture unique** (inchangée dans son principe, issue du
   comportement existant de `QuizzStart.cs`) : remettre
   `Quizz_IsActive = false`, `Quizz_StopRequested = false`,
   nettoyer les variables de la question en cours, annoncer la
   fin, attendre 1 s, puis `CPH.RunAction("QuizzTop", true)`.
   C'est le seul endroit qui appelle `QuizzTop`.

## 6. Ce qui ne change pas

- `QuizzAnswer.cs` : inchangé. Il est déjà protégé par
  `Quizz_IsActive`, `Quizz_QuestionAnswered` et
  `Quizz_CurrentAnswer`, nettoyés par la clôture.
- `QuizzTop.cs` : inchangé, réutilisé tel quel. S'il n'y a
  aucun score, son message "Aucun score enregistré pour le
  moment." s'applique aussi après un arrêt précoce.
- Format du fichier de questions et normalisation des réponses.

## 7. Cas limites décidés

| Cas | Comportement conçu |
|---|---|
| Arrêt pendant une question | Interruption ≤ 500 ms, sans révélation de la réponse |
| Arrêt pendant la pause de 3 s entre questions | Aucune question suivante posée (attente max : fin de la pause en cours) |
| Arrêt avant la première question | Aucune question posée, classement affiché (attente max : fin de la pause initiale de 3 s) |
| `!quizzstop` répété | Second appel sans effet (idempotent) |
| `!quizzstop` sans session | Message "Aucun quizz en cours.", aucun état modifié |
| Réponse et arrêt simultanés | Priorité à la réponse déjà enregistrée ("Bravo @..."), puis clôture immédiate sans pause de 3 s |
| Réponse envoyée pendant les ≤ 500 ms après `!quizzstop` | Acceptée tant que `Quizz_IsActive` est encore `true` (compromis assumé pour ne pas modifier `QuizzAnswer.cs`) |
| Redémarrage après arrêt | Scores réinitialisés, flag remis à `false` |

## 8. Fichiers impactés (étape 4 — implémentation)

- Nouveau : `QuizzStop.cs`
- Modifié : `QuizzStart.cs` (points de contrôle ci-dessus)
- Inchangés : `QuizzAnswer.cs`, `QuizzTop.cs`, `README.md`

## 9. Critères d'acceptation (à vérifier à l'étape 5)

1. Arrêt pendant une question : plus de question suivante,
   classement affiché exactement une fois, `Quizz_IsActive`
   repasse à `false`.
2. Arrêt pendant la pause entre questions : idem.
3. Arrêt avant la première question : aucune question posée.
4. Double `!quizzstop` : un seul accusé de réception.
5. `!quizzstop` sans session : message d'erreur, aucun effet.
6. Fin naturelle sans arrêt : comportement actuel inchangé
   (régression).
7. Redémarrage après arrêt : nouvelle session propre.
