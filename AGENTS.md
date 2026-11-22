# Boutique Manager — règles communes Codex et Antigravity

> Conception métier V1 validée par Ahmed le 19/11/2026.  
> Ce fichier doit être placé à la racine du dossier `Boutique_manager/`.  
> Tous les agents doivent le lire avant d'analyser ou modifier le projet.

## 1. Objectif du produit

Boutique Manager est une application SaaS simple destinée aux commerçants pour suivre :

- les fournisseurs ;
- plusieurs factures par fournisseur ;
- plusieurs photos ou PDF par facture ;
- la lecture OCR des factures avec correction et validation humaines ;
- les versements **en espèces uniquement** ;
- le total facturé, le total payé et le reste à payer par facture et fournisseur.

Cette V1 n'est ni un ERP généraliste, ni une application de stocks ou de ventes.

## 2. Architecture validée — ne pas la modifier

- **Deux applications Angular distinctes** : `super-admin` et `admin-boutique`.
- **Un seul backend** Java / Spring Boot, API REST, Spring Security et JWT.
- **Une seule base PostgreSQL** partagée.
- Backend en **monolithe modulaire simple**, packages métier sous `com.boutiquemanager`.
- **Aucune table `boutiques`** et aucun CRUD de boutiques en V1.
- Une boutique commerciale est représentée dans la V1 par **son compte `ADMIN_BOUTIQUE`**, propriétaire de ses données.
- Chaque donnée métier est liée à ce propriétaire par `owner_user_id`.
- Pas de microservices, S3, Kubernetes, Docker obligatoire ou architecture d'infrastructure complexe.
- L'utilisateur crée lui-même le projet initial Spring Boot et ses dépendances : conserver les versions et le build existants ; demander avant tout remplacement.
- Les deux Angular partagent une orientation visuelle commune ; réutiliser un template Sakai/PrimeNG déjà fourni ou installé sans recopier l'application ONAS.

Structure indicative, à adapter au projet réellement présent :

```text
Boutique_manager/
  AGENTS.md
  backend/                 # projet Spring Boot créé par Ahmed
  super-admin/             # application Angular du Super Admin
  admin-boutique/          # application Angular du commerçant
  uploads/                 # fichiers privés à la racine
  portail_onas/            # référence de structure/UI en lecture seule
```

Ne pas créer des répertoires vides ou des couches techniques inutiles simplement pour reproduire ce schéma.

## 3. Rôles, comptes et authentification

Les deux seuls rôles V1 sont `SUPER_ADMIN` et `ADMIN_BOUTIQUE`.

- Un seul compte `SUPER_ADMIN` global, initialisé une fois de façon sécurisée.
- **Seul le Super Admin crée les comptes `ADMIN_BOUTIQUE`**, modifie leur état et gère leurs abonnements.
- L'Admin Boutique **ne crée aucun utilisateur système** ; aucune inscription publique.
- Chaque Angular possède son écran de connexion et ses routes propres.
- Les deux Angular peuvent utiliser le même endpoint backend d'authentification, avec contrôle du rôle côté API.
- Mot de passe stocké uniquement sous forme de hash fort ; jamais en clair.
- Identifiants initiaux, JWT secret et autres secrets issus de variables d'environnement, **jamais écrits en dur ni commités dans Git**.
- Un `SUPER_ADMIN` ne reçoit pas automatiquement accès aux fournisseurs, factures et photos privées d'un Admin Boutique.
- Toute API valide les rôles côté Spring Security ; un guard Angular ne constitue pas une barrière de sécurité.

## 4. Isolation impérative des données

- Les tables métier utilisent `owner_user_id` (`UUID`, référence à `users.id`).
- Le backend déduit `owner_user_id` de l'utilisateur authentifié ; ne jamais accepter un propriétaire arbitraire venant du navigateur.
- Chaque consultation, détail, recherche, téléchargement, création, modification et suppression logique vérifie le propriétaire.
- Un ID de fournisseur, facture ou fichier appartenant à un autre compte ne donne **aucun accès**.
- Une facture, son fournisseur, ses photos, son OCR, son versement et ses affectations doivent appartenir au **même owner**.
- Ajouter contraintes PostgreSQL appropriées, index et tests de séparation entre deux comptes.
- Ne jamais utiliser un `findById(id)` non filtré pour exposer ou modifier une entité privée.

## 5. Abonnements : contrôle obligatoire

- **Une seule formule commerciale**, pas de niveaux Pro / Business.
- Création, activation, renouvellement et suspension **manuels par le Super Admin** ; aucun module de paiement en ligne.
- Conserver l'historique de toutes les périodes d'abonnement.
- Une période est valide lorsque `dateDebut <= dateCourante < dateFinExclusive` et n'est pas révoquée.
- Le compte doit aussi être `ACTIVE` pour accéder aux API métier.
- Le contrôle est fait côté backend à **chaque accès métier**, pas seulement lors du login et pas seulement dans Angular.
- Compte suspendu ou période absente/expirée : refus de toutes les opérations sur fournisseurs, factures, photos, OCR et versements.
- Permettre d'afficher une page « abonnement expiré / accès suspendu » et les informations minimales du propre compte.
- **Ne jamais supprimer les données en cas d'expiration**. Le renouvellement rétablit l'accès aux mêmes données.
- La date d'expiration doit être évaluée depuis les dates effectives et non uniquement depuis un statut enregistré potentiellement obsolète.
- Les durées commerciales exactes restent configurables/à valider ; ne pas imposer un catalogue non approuvé.

## 6. Règles financières — à préserver absolument

1. Devise initiale : **TND** avec **3 décimales**.
2. Java : `BigDecimal` ; PostgreSQL : `NUMERIC(18,3)` ; ne jamais utiliser `float` ou `double` pour un montant.
3. Seules les factures **VALIDEE** et non annulées comptent dans les dettes.
4. **Une facture n'est pas un versement**. La facture augmente la dette ; un versement règle une partie de cette dette.
5. Versements fournisseurs V1 **CASH exclusivement**, saisis manuellement ; aucun chèque, virement, PSP ou API bancaire.
6. Un fournisseur possède plusieurs factures et plusieurs versements.
7. Une facture peut recevoir plusieurs versements partiels ; un versement peut être affecté à plusieurs factures du même fournisseur.
8. `payment_allocations` contient le montant précis affecté à chaque facture.
9. En V1, un versement confirmé doit être **entièrement affecté** à des factures validées (pas d'avance non affectée tant qu'Ahmed ne l'a pas décidée).
10. Somme des affectations d'un versement = montant confirmé du versement.
11. Somme des affectations actives d'une facture <= montant TTC de cette facture ; aucun surpaiement.
12. Tous les éléments d'une affectation doivent avoir le même `owner_user_id` et le même fournisseur.
13. `facture.payé = somme(allocations actives)` ; `facture.reste = TTC - payé` ; `fournisseur.reste = somme(restes des factures validées)`.
14. Le **reste n'est pas un champ modifiable** et n'est pas persisté comme source primaire.
15. Écritures de versement et affectations atomiques dans un service transactionnel, avec prévention des doubles soumissions/conflits.
16. Pas de suppression physique silencieuse ou de réécriture d'un montant validé ; corrections et annulations traçables dans l'audit.

## 7. Photos de facture et OCR

- Une facture peut posséder **plusieurs images ou PDF** ; ne jamais limiter à une seule photo.
- Stocker physiquement les fichiers dans `uploads/{ownerUserId}/invoices/{invoiceId}/` sous la racine du projet, pas dans PostgreSQL.
- En base : métadonnées, nom original, type MIME, taille, chemin relatif, propriétaire, facture.
- Fichiers privés : ne pas exposer `uploads/` comme dossier public statique.
- Téléchargement et prévisualisation via API authentifiée contrôlant le propriétaire et l'abonnement.
- Valider taille, extension, contenu/type MIME, nom de fichier et chemins ; utiliser des noms internes non prédictibles.
- L'OCR **propose** fournisseur, numéro, date et montant ; l'Admin Boutique corrige et valide avant enregistrement comptable.
- Une erreur OCR ne doit pas empêcher la saisie manuelle ; ne jamais inventer une valeur manquante.
- N'envoyer aucune photo à un service OCR externe sans validation préalable du prestataire et des conditions de traitement.

## 8. Modèle de tables V1

Les tables de référence sont :

1. `users`
2. `subscriptions`
3. `suppliers`
4. `invoices`
5. `invoice_photos`
6. `ocr_extractions`
7. `payments`
8. `payment_allocations`
9. `audit_logs`

Respecter les noms, relations et champs de la **conception complète V1 validée** (document PDF V3 de conception). Une modification structurelle ou financière doit être proposée et validée avant implémentation.

## 9. Conventions de développement

- **Architecture standard obligatoire : Package by Feature + Layered Architecture**
  Pour chaque module métier sous `com.boutiquemanager` (`auth`, `user`, `subscription`, `supplier`, `invoice`, `ocr`, `payment`, `dashboard`), organiser le code selon les sous-packages dédiés suivants :
  - `entity` : entités JPA et énumérations de persistance associées (ex: `User`, `Role`, etc.)
  - `repository` : interfaces Spring Data JPA
  - `service` : logique métier, règles financières et transactions `@Transactional`
  - `controller` : contrôleurs REST légers
  - `dto` : objets de transfert de données (requêtes d'entrée et réponses d'API)
  - `mapper` : mappeurs / convertisseurs DTO <-> Entités
  *Règle : Créer uniquement les sous-packages contenant des classes effectives ; ne jamais générer de classes ou sous-packages placeholder vides.*
- Packages transversaux réservés :
  - `security` : configuration Spring Security, filtres d'authentification et JWT
  - `config` : configurations globales Spring Boot (CORS, Web MVC, etc.)
  - `common` : utilitaires partagés, stockage local (`storage`), entités et services d'audit (`audit.entity`)
- Les contrôleurs doivent rester légers ; règles métier dans les services ; DTO d'entrée/sortie, validation côté backend.
- API REST cohérente, réponses d'erreur contrôlées, pagination et recherche serveur dès que pertinent.
- Les transactions métier sont dans les services ; les dates d'événement en UTC, les dates de facture/abonnement en `LocalDate`.
- Les scripts SQL et migrations sont vérifiés avant exécution sur une base contenant des données.
- Ne pas modifier les dépendances ou la structure créée par Ahmed sans raison vérifiée.
- Ne pas introduire de dépendance majeure juste pour réaliser un écran ou une petite fonction.

## 10. Angular, mobile et internationalisation

- Les deux frontends sont **mobile-first** : utilisables sur smartphone, particulièrement les factures et la prise de photo.
- Prévoir prise photo, import, aperçu, correction OCR et validation avec une UX tactile simple.
- i18n **FR + AR** dès le début, gestion LTR/RTL ; toute clé UI métier doit exister dans les deux langues.
- Ne pas mettre de textes affichés en dur dans les composants si une traduction est nécessaire.
- Afficher les montants en DT avec trois décimales, sans jamais calculer les soldes financiers uniquement dans Angular.
- Utiliser le template/les composants UI déjà retenus si présents, conserver des styles cohérents entre les deux Angular.

## 11. Référence ONAS

- `portail_onas/` peut être **analysé en lecture seule** comme référence de structure, de composants et de style.
- Ne jamais modifier ce dossier, ni copier secrets, endpoints privés, ressources de marque ou logique métier ONAS.
- Le nouveau produit est développé **from scratch** ; aucune intégration ONAS n'est requise.

## 12. Workflow des agents

- **Antigravity** peut analyser et construire la structure/les fonctionnalités complètes (Spring Boot + Angular) dans une même étape limitée et validée.
- **Codex** peut être utilisé pour les audits ciblés, les corrections critiques, la sécurité, la finance et les tests.
- Ne pas imposer une séparation artificielle entre analyse et construction lorsque la tâche demande les deux.
- Avant toute tâche : inspecter les fichiers existants, lire ce document, expliquer brièvement le périmètre, respecter les changements de l'utilisateur.
- Après chaque tâche : résumer les fichiers modifiés, les tests réellement exécutés, les limites et la prochaine étape.
- Ne jamais affirmer qu'un test, une compilation ou un audit a réussi sans l'avoir exécuté.
- Aucun déploiement, push Git, migration destructive, suppression de données ou changement de secrets sans autorisation explicite d'Ahmed.
- Toute étape majeure se termine avant d'enchaîner la suivante : Ahmed décide quand continuer.

## 13. Interdits et limites V1

- Pas de table `boutiques`, pas de comptes collaborateurs créés par Admin Boutique.
- Pas de stocks, ventes, comptabilité générale, caisse magasin ou facture fiscale de vente.
- Pas de paiement SaaS en ligne, pas de formule Pro/Business.
- Pas de microservices, infrastructure cloud ou stockage S3 imposé.
- Pas d'accès inter-comptes, même en modifiant un identifiant dans l'URL.
- Pas de soldes sauvegardés manuellement, pas de `float` pour l'argent.
- Pas de données de production, tokens ou mots de passe dans les logs, tests, captures, Git ou prompts.

## 14. Critères de validation avant livraison V1

- Connexion et rôles testés sur les deux applications.
- Création d'un Admin Boutique exclusivement par Super Admin.
- Abonnement expiré/suspendu bloque effectivement chaque API métier ; renouvellement restaure l'accès sans perte.
- Deux admins distincts ne peuvent jamais lire/modifier les fournisseurs, factures, photos ou versements de l'autre.
- Plusieurs factures par fournisseur et plusieurs fichiers par facture.
- OCR corrigible, validation humaine obligatoire.
- Versement partiel, multi-factures, dépassement, double soumission et annulation testés.
- Affichage correct du reste en TND (3 décimales).
- Parcours smartphone et traductions FR/AR/RTL vérifiés.
- Builds et tests du backend et des deux Angular rapportés honnêtement.
