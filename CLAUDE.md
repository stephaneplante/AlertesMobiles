# CLAUDE.md

## Description du projet

Voir README.md pour la description du projet.

## Commandes

- `dotnet build` / `dotnet test` (et `dotnet test --filter "FullyQualifiedName~NomDuTest"` pour un test unique) dans `./serveur`
- Depuis la racine : `dotnet build clients\AlertesMobiles.Client.Android\AlertesMobiles.Client.Android.csproj --framework net10.0-android` (ou `dotnet workload install maui` d'abord si nécessaire) et `dotnet test --project clients\AlertesMobiles.Client.Android.Tests\AlertesMobiles.Client.Android.Tests.csproj` (Microsoft Testing Platform)

Les deux parties sont en C#/.NET : le client Android est une application .NET MAUI, pas une application native (pas de Gradle).

## Architecture (exigences non négociables)

- Les projets doivent être en .NET 10 avec le langage de programmation C#.
- Les projets doivent respecter la séparation Domain / Application / Infrastructure / Interface, les dépendances pointant vers le centre (Clean Architecture).
- Respecte toujours les Principes SOLID.
- Le dépôt utilise le Central Package Management (CPM) pour la gestion des dépendances NuGet, deux distinct: un pour le serveur et un pour le client Android.

## Conventions de codage

- Le serveur d'API doit être dans le dossier `./serveur`.
- Le client doit être dans le dossier `./clients/android`.
- Le client Android doit être développé avec .NET MAUI en C#.
- Tout doit être testé unitairement
- Code les tests en premier (développé avec le principe TDD (tests écrits avant l'implémentation).
- Tous les tests doivent être situés dans des projets C# de tests séparés, avec un nom se terminant par `.Tests`.
- Valide toujours que les les projets compilent avec `dotnet build`
- Valide toujours que les tests doivent passent avec `dotnet test`
- Corrige toujours les erreurs avant de considérer une tâche comme terminée.
- Corrige toujours les avertissements du compilateur avant de considérer une tâche comme terminée.

## Notes

- Les échanges et la documentation de ce projet sont en français.
- L'API cible une exécution sur serveur Linux.
