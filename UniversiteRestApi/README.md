# Chapitre 5 : couche Entry Points

`UniversiteRestApi` expose les cas d’utilisation étudiants. Le contrôleur ne parle pas directement à Entity Framework : il reçoit la factory sous forme d’interface et délègue au Domain. Le DTO d’entrée ne contient ni identifiant, ni parcours, ni notes. L’API renvoie uniquement l’identifiant, le numéro étudiant, le nom, le prénom et l’e-mail.

| Route | Résultat |
| --- | --- |
| `POST /api/etudiant` | `201 Created` avec l’en-tête `Location`; `400` si la validation échoue (y compris les doublons détectés par le métier). |
| `GET /api/etudiant/{id}` | `200 OK` avec le DTO ou `404 Not Found`. |

## MySQL, comme dans le TD

Dans l’outil Database de Rider, ajoutez une source MySQL sur `localhost:3306`, renseignez vos propres identifiants, testez la connexion puis créez le schéma `universitedb` s’il n’existe pas. Exécutez les commandes suivantes depuis le dossier de la solution avec votre connexion locale. Ne mettez jamais votre mot de passe dans le dépôt.

```powershell
dotnet user-secrets set "ConnectionStrings:MySqlConnection" "Server=localhost;Port=3306;Database=universitedb;User ID=VOTRE_UTILISATEUR;Password=VOTRE_MOT_DE_PASSE;" --project UniversiteRestApi
dotnet run --project UniversiteRestApi --launch-profile "UniversiteRestApi (MySQL)" -- --Database:Initialize=true
```

Le paramètre `Database:Initialize=true` sert au premier lancement sur une base neuve. Il crée le schéma EF, sans effacer de données. `EnsureCreated` ne met pas à jour un schéma existant. Ensuite, lancez le profil MySQL depuis Rider sans ce paramètre.

## Démo sans identifiants MySQL

Dans Rider, lancez le profil **UniversiteRestApi (démo SQLite)**. Le fichier local `universite-demo.db` est indépendant de MySQL et ignoré par Git. Les deux profils utilisent le port 5000 : ne lancez pas les deux en même temps.

Swagger est disponible en développement à <http://localhost:5000/swagger>. Pour faire la démo, créez un étudiant avec ce JSON, puis ouvrez le lien `Location` indiqué par la réponse :

```json
{
  "numEtud": "Etud1",
  "nom": "Durand",
  "prenom": "Jean",
  "email": "jean.durand@example.test"
}
```

Répétez le POST pour obtenir une réponse de validation. Testez un identifiant inconnu avec GET pour voir le 404.

## Chapitre 6 : générer les données de démonstration

En développement, dans Rider, choisis le profil **UniversiteRestApi (MySQL + données TD)**. Depuis PowerShell, lance plutôt :

```powershell
dotnet run --project UniversiteRestApi --launch-profile "UniversiteRestApi (MySQL + données TD)"
```

Le Builder crée les éléments manquants dans cet ordre : 4 parcours, 6 étudiants fictifs, 4 UE, 6 associations parcours–UE, 6 inscriptions et 9 notes. Il utilise les identifiants générés par la base, et non des identifiants fixés dans le code. Une deuxième exécution n'ajoute pas de doublons et ne supprime ni n'écrase les enregistrements existants. Un conflit d'identité annule les insertions du jeu de données. Le profil MySQL ordinaire ne lance pas ce jeu.

La création de comptes et de rôles est laissée au chapitre 7. Aucun mot de passe n'est livré avec les données fictives.
