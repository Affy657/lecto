# Lecto

Petite appli Windows qui lit à voix haute le texte sélectionné, dans n'importe quelle application.

## Utilisation

1. Sélectionne du texte.
2. Appuie sur **Win+Alt+Espace** : la lecture démarre.
3. Appuie à nouveau sur **Win+Alt+Espace** pour mettre en pause, puis pour reprendre. Si un autre texte est sélectionné, c'est lui qui est lu.
4. **Win+Alt+Retour arrière** relit la phrase en cours, ou celle d'avant si elle vient de commencer.

L'appli vit dans la zone de notification, près de l'horloge. Clic dessus pour les réglages, clic droit pour mettre en pause, arrêter la lecture ou quitter.

L'icône Lecto du bureau (ou du menu Démarrer) lance l'appli, ou ouvre ses réglages si elle tourne déjà.

## Réglages

Vitesse (x 0,8 à x 2,4), volume, voix et raccourcis. La vitesse et le volume changent tout de suite, même pendant une lecture. Les réglages sont gardés dans `%LOCALAPPDATA%\Lecto\reglages.json`.

## Fonctionnement

- Copie la sélection avec un Ctrl+C simulé (Ctrl+Inser dans un terminal, où Ctrl+C arrêterait la commande en cours), puis remet le presse-papiers tel qu'il était.
- Retire les liens et les symboles de mise en forme (titres, puces, gras, tableaux) avant la lecture.
- Annonce « Bloc de code » au lieu de lire le code, et ne garde que le nom du fichier dans un chemin. Si seul du code est sélectionné, il est lu.
- Remplace les mots que la voix dit mal, d'après la liste ouverte par « Modifier la liste » dans les réglages.
- Lit par morceaux : le premier part tout de suite, les suivants sont préparés pendant la lecture.
- Voix : une voix naturelle française locale (Denise en priorité) si elle est accessible aux applis, sinon Julie. Le changement se fait tout seul à la lecture suivante, et si la voix naturelle tombe en panne, l'appli revient à Julie.

## Voix naturelle (Denise)

1. Paramètres > Accessibilité > Narrateur > Ajouter des voix : installer « Microsoft Denise (Natural) ».
2. Installer [NaturalVoiceSAPIAdapter](https://github.com/gexgd0419/NaturalVoiceSAPIAdapter), qui rend ces voix utilisables par les applis (outil tiers, non officiel).

Pour tester une voix précise : `Lecto.exe --voix "Hortense"`.
- Journal : `%LOCALAPPDATA%\Lecto\lecto.log` (longueurs et durées seulement, jamais le texte lu).

## Installer ou mettre à jour

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

Le script publie l'appli dans `%LOCALAPPDATA%\Programs\Lecto`, ajoute une icône sur le bureau et dans le menu Démarrer, puis la relance.

Au démarrage de Windows, l'appli est lancée par la tâche planifiée « Lecto », dès l'ouverture de session. Le dossier Démarrage passait après toutes les autres applis, soit plus de 3 minutes d'attente. Pour ne plus la lancer au démarrage : `Unregister-ScheduledTask Lecto`.

Les icônes sont dessinées par `scripts\icone.ps1`.

Prérequis : SDK .NET 10, Windows 10 2004 ou plus récent.

## Tests

```powershell
dotnet test tests\Lecto.Tests
```

Ils couvrent le nettoyage du texte, son découpage, la relecture d'une phrase, les prononciations et les raccourcis. GitHub les lance à chaque push.

## Licence

[MIT](LICENSE)
