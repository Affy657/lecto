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
- Lit avec la voix française de Windows (Julie par défaut, une voix « Natural » si elle est installée), un peu plus vite que la normale (x1,2).
- Journal : `%LOCALAPPDATA%\LisMoi\lis-moi.log` (longueurs et durées seulement, jamais le texte lu).

## Installer ou mettre à jour

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

Le script publie l'appli dans `%LOCALAPPDATA%\Programs\LisMoi`, ajoute un raccourci dans le dossier Démarrage de Windows et la relance. Pour ne plus la lancer au démarrage, supprime `Lis-moi.lnk` dans `shell:startup`.

Prérequis : SDK .NET 10, Windows 10 2004 ou plus récent.
