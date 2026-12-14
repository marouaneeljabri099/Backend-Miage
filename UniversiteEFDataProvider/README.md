# Chapitre 4 — Data Providers

Le projet dépend de `UniversiteDomain`, pas l’inverse. Le contexte reçoit des
`DbContextOptions<UniversiteDbContext>`. Aucun serveur ni mot de passe n’est
configuré dans ce chapitre. Le choix de MySQL et le démarrage de l’application
restent dans la couche d’entrée du chapitre 5.

- `Data/UniversiteDbContext.cs` : tables, clés, relations et contraintes.
- `Repositories/` : implémentation du CRUD et des opérations spécifiques au parcours.
- `RepositoryFactories/RepositoryFactory.cs` : repositories partageant un contexte.

Depuis le dossier de la solution : `dotnet test UniversiteBackEnd.sln`.
Les tests d’intégration ouvrent une base SQLite en mémoire, isolée pour chaque
test. Pour voir le SQL sans afficher les valeurs sensibles, définir
`UNIVERSITE_EF_LOG_SQL=1` avant l’exécution.
