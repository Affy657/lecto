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
- Lit avec la voix française de Windows (Julie par défaut, une voix « Natural » si elle est installée).
- Journal : `%LOCALAPPDATA%\LisMoi\lis-moi.log` (longueurs et durées seulement, jamais le texte lu).

## Compiler

```powershell
dotnet build -c Release
```

Prérequis : SDK .NET 10, Windows 10 2004 ou plus récent.
