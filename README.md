# Lecto

Petite appli Windows qui lit à voix haute le texte sélectionné, dans n'importe quelle application.

## Utilisation

1. Sélectionne du texte.
2. Appuie sur **Win+Alt+Espace** : la lecture démarre.
3. Appuie à nouveau sur **Win+Alt+Espace** pour arrêter.

L'appli vit dans la zone de notification, près de l'horloge. Clic dessus pour les réglages, clic droit pour arrêter la lecture ou quitter.

L'icône Lecto du bureau (ou du menu Démarrer) lance l'appli, ou ouvre ses réglages si elle tourne déjà.

## Réglages

Vitesse (x 0,8 à x 2,4), volume et voix. La vitesse et le volume changent tout de suite, même pendant une lecture. Ils sont gardés dans `%LOCALAPPDATA%\Lecto\reglages.json`.

## Fonctionnement

- Copie la sélection avec un Ctrl+C simulé, puis remet le presse-papiers tel qu'il était.
- Retire les liens et les symboles de mise en forme (titres, puces, gras, tableaux) avant la lecture.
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


## Licence

[MIT](LICENSE)
