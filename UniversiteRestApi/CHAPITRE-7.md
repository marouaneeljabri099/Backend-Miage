# Chapitre 7 : tester la sécurisation

1. Dans Rider, démarrez le profil **UniversiteRestApi (MySQL + données TD)**. Si l’ancienne API tourne encore, arrêtez-la d’abord.
2. Ouvrez **http://localhost:5000/swagger**. Cherchez **POST /api/account/login**.
3. Pour créer les comptes fictifs, configurez d’abord **Demo:Password** dans les secrets .NET du projet API : au moins 12 caractères avec majuscule, minuscule, chiffre et symbole. Ce réglage n’est ni le mot de passe MySQL ni la clé du jeton. Les comptes existants ne sont pas réinitialisés au redémarrage.
4. Connectez-vous avec **scolarite@example.test**, **responsable@example.test** ou **antoine.dupont@example.test**. Copiez seulement la valeur **token**, puis collez-la dans **Authorize** (sans ajouter « Bearer »).
5. Utilisez **GET /api/etudiant/complet/{id}**. Scolarité et Responsable peuvent consulter les dossiers et créer des étudiants. Étudiant peut consulter uniquement son dossier. Une requête sans jeton reçoit **401** ; un compte connecté mais non autorisé reçoit **403**.

En développement, l’API ajoute les tables Identity aux bases des chapitres précédents sans les réinitialiser. Les mots de passe sont stockés sous forme de hachages. Sans clé de signature configurée, l’API locale génère une clé temporaire et un redémarrage invalide les anciens jetons. Hors développement, configurez **Jwt:SigningKey** hors dépôt (clé aléatoire d’au moins 32 octets), HTTPS et appliquez le schéma par le processus de déploiement.

Pour une vérification automatique, compilez en Release, puis lancez `pwsh -File scripts/Test-Chapitre7.ps1` depuis la racine du dépôt. Le script utilise par défaut une base SQLite isolée et ne touche pas à MySQL.