# Lis-moi

Petite appli Windows qui lit à voix haute le texte sélectionné, dans n'importe quelle application.

## Utilisation

1. Sélectionne du texte.
2. Appuie sur **Win+Alt+Espace** : la lecture démarre.
3. Appuie à nouveau sur **Win+Alt+Espace** pour arrêter.

L'appli vit dans la zone de notification (icône de haut-parleur près de l'horloge). Clic droit dessus pour arrêter la lecture ou quitter.

## Fonctionnement

- Copie la sélection avec un Ctrl+C simulé, puis remet le presse-papiers tel qu'il était.
- Retire les liens et les symboles de mise en forme (titres, puces, gras, tableaux) avant la lecture.
- Lit un peu plus vite que la normale, par morceaux : le premier part tout de suite, les suivants sont préparés pendant la lecture.
- Voix : une voix naturelle française locale (Denise en priorité) si elle est accessible aux applis, sinon Julie. Le changement se fait tout seul à la lecture suivante, et si la voix naturelle tombe en panne, l'appli revient à Julie.

## Voix naturelle (Denise)

1. Paramètres > Accessibilité > Narrateur > Ajouter des voix : installer « Microsoft Denise (Natural) ».
2. Installer [NaturalVoiceSAPIAdapter](https://github.com/gexgd0419/NaturalVoiceSAPIAdapter), qui rend ces voix utilisables par les applis (outil tiers, non officiel).

Pour tester une voix précise : `LisMoi.exe --voix "Hortense"`.
- Journal : `%LOCALAPPDATA%\LisMoi\lis-moi.log` (longueurs et durées seulement, jamais le texte lu).

## Installer ou mettre à jour

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

Le script publie l'appli dans `%LOCALAPPDATA%\Programs\LisMoi`, ajoute un raccourci dans le dossier Démarrage de Windows et la relance. Pour ne plus la lancer au démarrage, supprime `Lis-moi.lnk` dans `shell:startup`.

Prérequis : SDK .NET 10, Windows 10 2004 ou plus récent.
