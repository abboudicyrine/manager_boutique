# BOUTIQUE MANAGER V1 — RAPPORT DE DURCISSEMENT SÉCURITÉ & ISOLATION BASE DE TEST (STEP 03.3D)

**Document :** `STEP_03_3D_SECURITY_HARDENING_REPORT.md`  
**Date :** 22 Novembre 2026  
**Projet :** `C:\Cyrine_Project\manager_boutique`  
**Auteur :** Antigravity  
**Destinataire :** Ahmed & Équipe d'Ingénierie  
**Statut :** TERMINE AVEC SUCCES — VALIDATION REGRESSION COMPLETE

---

## EXECUTIVE SUMMARY

L'étape **STEP 03.3D** a corrigé avec succès les 4 anomalies identifiées lors de l'audit STEP 03.3C :
1. **ISSUE-05 (Isolement strict de la base de test) :** Mise en place d'une base de données PostgreSQL dédiée `boutique_manager_test_db`, d'un profil Spring `test` actif par défaut sous `mvn test`, et d'un garde-fou fail-fast (`TestDatabaseSafetyGuard`) bloquant immédiatement toute exécution ciblant la base de développement `boutique_manager_db`.
2. **ISSUE-02 (Contrôle du statut ACTIVE du Tenant) :** Vérification stricte du statut du tenant (`TenantStatus.ACTIVE`) lors de l'authentification (`AuthService.login`) et à chaque requête protégée par JWT (`JwtAuthenticationFilter`), invalidant sur-le-champ l'accès des boutiques suspendues ou archivées avec purge systématique du `TenantContext`.
3. **ISSUE-04 (Autorisation déclarative explicite Boutique Admin) :** Configuration des restrictions d'accès explicites par rôle dans `SecurityConfig` (`/api/super-admin/**` réservé à `SUPER_ADMIN`, `/api/boutique/**` et routes métier réservées à `ADMIN_BOUTIQUE`) et création du contrôleur de vérification `BoutiquePingController`.
4. **ISSUE-06 (Mapping Hibernate JSONB robuste) :** Configuration de `@JdbcTypeCode(SqlTypes.JSON)` sur `AuditLog.beforeJson` et `afterJson`, validée par des tests d'insertion et de relecture JSON sous PostgreSQL 18.

La suite de tests backend compte désormais **49 tests (100% passants)**. Les données de la base de développement `boutique_manager_db` et le checksum Flyway V1 sont demeurés 100% intacts.

---

## A. FILES MODIFIED & CREATED

### 1. Fichiers Créés

| Chemin du Fichier | Rôle / Description |
| :--- | :--- |
| `back-end/src/test/resources/application-test.properties` | Configuration du profil Spring `test` pointant vers `boutique_manager_test_db`, sans credentials en dur, avec validation Hibernate (`ddl-auto=validate`) et Flyway activé. |
| `back-end/src/test/resources/application.properties` | Active automatiquement le profil `test` pour toute exécution de tests sans argument manuel. |
| `back-end/src/test/resources/META-INF/spring.factories` | Enregistrement de `TestDatabaseSafetyGuard` comme `ApplicationContextInitializer` pour intercepter tout démarrage de contexte Spring de test. |
| `back-end/src/test/java/com/boutiquemanager/test/TestDatabaseSafetyGuard.java` | Garde-fou fail-fast implémentant `ApplicationContextInitializer` et `BeanPostProcessor` sur `DataSource` : lève une `IllegalStateException` immédiate si l'URL pointe vers `boutique_manager_db`. |
| `back-end/src/test/java/com/boutiquemanager/test/TestDatabaseSafetyGuardTest.java` | Tests unitaires validant que le garde-fou rejette la base de dev et autorise la base de test. |
| `back-end/src/main/java/com/boutiquemanager/tenant/controller/BoutiquePingController.java` | Contrôleur technique sous `/api/boutique/ping` sécurisé par `@PreAuthorize("hasRole('ADMIN_BOUTIQUE')")` validant l'accès commerçant et le `TenantContext`. |
| `back-end/src/test/java/com/boutiquemanager/common/audit/AuditLogPersistenceTest.java` | Tests de persistance JPA pour les colonnes PostgreSQL `JSONB` de `audit_logs` (insertion, relecture, valeurs nulles, validation de schéma). |

### 2. Fichiers Modifiés

| Chemin du Fichier | Nature des Modifications |
| :--- | :--- |
| `back-end/pom.xml` | Ajout du plugin `maven-surefire-plugin` avec variable système `spring.profiles.active=test` pour exécution automatique de `mvn test` en profil isolé. |
| `back-end/src/main/java/com/boutiquemanager/security/UserPrincipal.java` | Ajout du champ `TenantStatus tenantStatus` et constructeur étendu pour propager le statut du tenant authentifié. |
| `back-end/src/main/java/com/boutiquemanager/auth/service/AuthService.java` | Contrôle d'éligibilité du tenant à la connexion (`login`) et sur `/api/auth/me` : rejet 403 (`AccountSuspendedException`) si le tenant est suspendu, archivé ou manquant. Validation que `SUPER_ADMIN` n'a aucun tenantId. |
| `back-end/src/main/java/com/boutiquemanager/security/JwtAuthenticationFilter.java` | Résolution dynamique en base de données du statut du `Tenant` pour chaque token commerçant. Refus d'authentification et purge du `TenantContext` si le tenant est suspendu/archivé/absent. |
| `back-end/src/main/java/com/boutiquemanager/security/SecurityConfig.java` | Ajout de règles explicites : `/api/boutique/**` et routes métier réservées à `ADMIN_BOUTIQUE`, `/api/super-admin/**` réservé à `SUPER_ADMIN`. |
| `back-end/src/main/java/com/boutiquemanager/common/audit/entity/AuditLog.java` | Ajout de l'annotation `@JdbcTypeCode(SqlTypes.JSON)` sur `beforeJson` et `afterJson`. |
| `back-end/src/test/java/com/boutiquemanager/FlywayMigrationTest.java` | Migration migrée pour cibler la base de test `boutique_manager_test_db` via Spring Boot test. |
| `back-end/src/test/java/com/boutiquemanager/BoutiqueManagerApplicationTests.java` | Ajout de `@ActiveProfiles("test")`. |
| `back-end/src/test/java/com/boutiquemanager/user/SuperAdminBootstrapTest.java` | Ajout de `@ActiveProfiles("test")`. |
| `back-end/src/test/java/com/boutiquemanager/multitenancy/MultiTenantIntegrationTest.java` | Ajout de `@ActiveProfiles("test")`. |
| `back-end/src/test/java/com/boutiquemanager/auth/AuthIntegrationTest.java` | Ajout de `@ActiveProfiles("test")` et de 7 scénarios de test (rejet tenant suspendu, tenant archivé, rejet JWT révoqué par suspension, purge TenantContext). |
| `back-end/src/test/java/com/boutiquemanager/security/RoleSecurityIntegrationTest.java` | Ajout de `@ActiveProfiles("test")` et de tests d'autorisation croisée (interdiction Super Admin sur API Boutique, autorisation Commerçant sur API Boutique, rejet non-authentifié, etc.). |

---

## B. TEST DATABASE ISOLATION (TASK 1)

### 1. Base Dédiée
- **Nom :** `boutique_manager_test_db`
- **Instance :** PostgreSQL 18 locale sur port 5432.
- **Initialisation :** Migrations Flyway V1 exécutées automatiquement au démarrage des tests grâce à `spring.flyway.enabled=true`.
- **Validation Hibernate :** `spring.jpa.hibernate.ddl-auto=validate` garantit la stricte concordance entre le modèle JPA et le schéma SQL réel.

### 2. Configuration du Profil de Test
- Déclaré dans `back-end/src/test/resources/application-test.properties`.
- Les mots de passe et secrets ne sont **jamais écrits en dur** :
  ```properties
  spring.datasource.url=${TEST_DB_URL:jdbc:postgresql://localhost:5432/boutique_manager_test_db}
  spring.datasource.username=${TEST_DB_USERNAME:${DB_USERNAME:postgres}}
  spring.datasource.password=${TEST_DB_PASSWORD:${DB_PASSWORD:}}
  spring.config.import=optional:file:./application-test-local.properties,optional:file:./back-end/application-test-local.properties,optional:file:./application-local.properties,optional:file:./back-end/application-local.properties
  ```
  Les identifiants locaux sont hérités de manière transparente depuis `application-local.properties` (déjà ignoré par Git).

### 3. Protection Fail-Fast (`TestDatabaseSafetyGuard`)
- Un composant double-couche (`ApplicationContextInitializer` + `BeanPostProcessor`) a été intégré :
  1. Au moment de l'initialisation du contexte (avant la création des beans), il inspecte `spring.datasource.url`.
  2. À la création du bean `DataSource` (`HikariDataSource`), il inspecte le JDBC URL effectif.
  3. Si l'URL contient `/boutique_manager_db` et ne contient pas `test`, une `IllegalStateException` est levée immédiatement, avortant le test avant la moindre requête SQL ou DDL.
- Validé par les tests unitaires dans `TestDatabaseSafetyGuardTest`.

### 4. Sélection Automatique par `mvn test`
- `pom.xml` configure `maven-surefire-plugin` avec `<spring.profiles.active>test</spring.profiles.active>`.
- `src/test/resources/application.properties` définit également `spring.profiles.active=test`.
- L'exécution de `mvn test` active le profil `test` sans nécessiter d'argument en ligne de commande.

### 5. Préservation Intégrale de la Base Dev
- Vérification avant et après exécution de la suite de tests :
  - `boutique_manager_db.users` : **1 seule ligne** (Super Admin `cyrineaboudi6@gmail.com`, `ACTIVE`).
  - Toutes les autres tables de `boutique_manager_db` : **0 ligne**.
  - `flyway_schema_history` : Version 1, checksum `-1795876792`, état succès.
  - **Aucune altération** des données de développement.

---

## C. SECURITY HARDENING (TASKS 2 & 3)

### 1. Contrôle du Statut Tenant à la Connexion (`AuthService`)
- Pour `ADMIN_BOUTIQUE` :
  - Vérification de l'existence d'une association boutique (`user.getTenantId() != null`).
  - Résolution du `Tenant` en base de données.
  - Si `tenant.statut == TenantStatus.SUSPENDED` : levée de `AccountSuspendedException` (HTTP 403 Forbidden).
  - Si `tenant.statut == TenantStatus.ARCHIVED` : levée de `AccountSuspendedException` (HTTP 403 Forbidden).
  - Si `tenant.statut != TenantStatus.ACTIVE` : levée de `AccountSuspendedException` (HTTP 403 Forbidden).
- Pour `SUPER_ADMIN` :
  - Vérification que `user.getTenantId() == null` (indépendance absolue vis-à-vis des tenants).

### 2. Validation Dynamique des Requêtes JWT (`JwtAuthenticationFilter`)
- À chaque requête entrante munie d'un JWT valide pour un utilisateur `ADMIN_BOUTIQUE` :
  - Le filtre interroge directement `TenantRepository` pour charger l'état en direct du `Tenant`.
  - Si le tenant a été suspendu ou archivé après l'émission du token, ou si le tenant est introuvable :
    - L'authentification est **rejetée**.
    - Le contexte de sécurité est nettoyé (`SecurityContextHolder.clearContext()`).
    - Le contexte multi-tenant est nettoyé (`TenantContext.clear()`).
    - L'accès aux endpoints protégés renvoie un statut **HTTP 401 Unauthorized**.
  - Un token précédemment émis **ne permet plus aucun accès** dès que la boutique est suspendue.

### 3. Autorisation Déclarative des Endpoints (`SecurityConfig`)
- Configuration déclarative dans la chaîne de sécurité :
  ```java
  .authorizeHttpRequests(auth -> auth
      .requestMatchers("/api/auth/login", "/api/public/**", "/error").permitAll()
      .requestMatchers("/api/auth/me").authenticated()
      .requestMatchers("/api/super-admin/**").hasRole("SUPER_ADMIN")
      .requestMatchers("/api/boutique/**").hasRole("ADMIN_BOUTIQUE")
      .requestMatchers("/api/suppliers/**", "/api/invoices/**", "/api/payments/**", "/api/ocr/**", "/api/dashboard/**").hasRole("ADMIN_BOUTIQUE")
      .anyRequest().authenticated()
  )
  ```
- Les administrateurs de boutique ne peuvent pas appeler les API Super Admin (HTTP 403).
- Le Super Admin **ne peut pas appeler les API privées de boutique** (HTTP 403).
- Aucune route privée n'est accessible sans authentification (HTTP 401).

### 4. Nettoyage du `TenantContext`
- Dans `JwtAuthenticationFilter`, le bloc `finally` exécute inconditionnellement `TenantContext.clear()`, même en cas d'exception, d'authentification invalide ou de requête rejetée.
- Validé par les tests `testExistingJwtRejected_AfterTenantSuspended` et `testTenantContextCleared_AfterRejectedRequest`.

---

## D. JSONB MAPPING CORRECTION (TASK 4)

### 1. Configuration JPA / Hibernate
Dans `AuditLog.java` :
```java
@JdbcTypeCode(SqlTypes.JSON)
@Column(name = "before_json", columnDefinition = "jsonb")
private String beforeJson;

@JdbcTypeCode(SqlTypes.JSON)
@Column(name = "after_json", columnDefinition = "jsonb")
private String afterJson;
```
- Utilisation de `@JdbcTypeCode(SqlTypes.JSON)` (standard Hibernate 6 / Spring Boot 4).
- Conservation du type Java `String`, garantissant la simplicité de manipulation.
- Aucun changement dans le script Flyway V1 ni dans la structure de base PostgreSQL.

### 2. Validation par Tests de Persistance (`AuditLogPersistenceTest`)
- **Insertion et relecture de JSON valide :** Succès, décomposition et stockage PostgreSQL vérifiés.
- **Support des valeurs nulles :** Succès, insertion et lecture de colonnes nulles sans erreur.
- **Événements plateforme sans tenant (`tenantId = null`) :** Succès.
- **Validation Hibernate (`ddl-auto=validate`) :** Aucune exception de discordance de schéma au démarrage.

---

## E. TEST RESULTS (TASK 5)

### 1. Résumé Global de la Suite de Tests

```text
-------------------------------------------------------
 T E S T S
-------------------------------------------------------
Running com.boutiquemanager.auth.AuthIntegrationTest
Tests run: 14, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.BoutiqueManagerApplicationTests
Tests run: 1, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.common.audit.AuditLogPersistenceTest
Tests run: 3, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.FlywayMigrationTest
Tests run: 1, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.multitenancy.MultiTenantIntegrationTest
Tests run: 5, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.security.JwtTokenProviderTest
Tests run: 5, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.security.RoleSecurityIntegrationTest
Tests run: 7, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.security.TenantContextTest
Tests run: 3, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.test.TestDatabaseSafetyGuardTest
Tests run: 4, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.user.SuperAdminBootstrapTest
Tests run: 1, Failures: 0, Errors: 0, Skipped: 0
Running com.boutiquemanager.user.SuperAdminCredentialUpdateServiceTest
Tests run: 5, Failures: 0, Errors: 0, Skipped: 0

Results:
Tests run: 49, Failures: 0, Errors: 0, Skipped: 0
BUILD SUCCESS
```

- **Total des tests exécutés :** 49
- **Succès :** 49 (100%)
- **Échecs :** 0
- **Erreurs :** 0
- **Ignorés (Skipped) :** 0
- **Compilation Backend :** Succès
- **Validation Flyway sur TEST DB :** Succès (Migration V1 appliquée, validation sans dérive)

---

## F. REMAINING RISKS & ROADMAP

1. **Frontend `boutique-admin` dépourvu d'authentification (ISSUE-01) :**
   L'application commerçant Angular n'a pas encore de composants de login, de garde de route ni d'intercepteur JWT. Ceci est précisément l'objet de la prochaine étape **STEP 03.3E**.
2. **Contrôle d'expiration temporelle de l'abonnement (ISSUE-03) :**
   Le contrôle du statut `TenantStatus.ACTIVE` est maintenant en place. La vérification fine de la validité de la date d'abonnement (`subscriptions.date_fin_exclusive > CURRENT_DATE`) sera intégrée lors de l'implémentation de la gestion des abonnements.
3. **Limitation de débit (Rate Limiting) :**
   Protection anti brute-force sur `/api/auth/login` à prévoir avant la mise en production.

---

## G. NEXT STEP RECOMMENDATION

### **RECOMMANDATION : EXPLICIT GO FOR STEP 03.3E**

**Périmètre de STEP 03.3E :**
- Implémentation du module d'authentification sur le frontend `boutique-admin` (Angular 21) :
  - `AuthService` avec Signals en mémoire (aucun token dans `localStorage`).
  - `LoginComponent` tactile, ergonomique, mobile-first, bilingue FR/AR avec support RTL.
  - `authGuard` protégeant les routes privées commerçant.
  - `authInterceptor` injectant le Bearer token et gérant les retours 401/403.
- Tests d'intégration de bout en bout de la connexion Boutique Admin.

*STEP 03.3D est formellement achevé. En attente de l'approbation d'Ahmed pour engager STEP 03.3E.*
