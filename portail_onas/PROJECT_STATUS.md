# Facilité de paiement V5 — Étape 6.2 : Alignement lettre d'engagement ONAS + actions Admin

## 1. Contexte et Objectifs
Poursuite et finalisation des corrections de l'Étape 6 avec alignement strict sur le modèle officiel ONAS JasperReports (`ONAS_EngagementFaciliteTrav_BR_IND`) et ajustements de l'interface d'administration :
1. **Portail Administration** : Remplacement du libellé "Marquer comme traité dans le SIC" par "Valider" pour tous les modes de paiement concernés, avec préservation stricte du comportement backend existant.
2. **Administration — Facilité de paiement** : Dans la section "Échéancier & Engagement", ajout des actions pour consulter l'engagement signé (via dialogue de visualisation avec streaming intégré sans téléchargement forcé) et télécharger l'engagement signé.
3. **PDF Lettre d'engagement** : Alignement textuel, juridique et typographique avec le modèle officiel ONAS, éradication de l'usage du profil utilisateur connecté au profit des données autoritaires du propriétaire de la demande (`Branchement`), et résolution des problèmes de ponctuation RTL inversée.

## 2. Règle Critique : Identité du Propriétaire Sourcée depuis la Demande
* **Anomalie résolue** : Le PDF utilisait précédemment l'identité et l'adresse de l'utilisateur connecté (`authStore.user()`). Cette pratique a été totalement supprimée.
* **Source unique de vérité** : Les données du signataire proviennent exclusivement de l'entité de la demande de branchement (`demand` / `Branchement`), transmises par le backend via `PaymentQuoteContextDto` :
  - `OwnerName` : Nom complet du propriétaire (`demand.Proprietaire ?? demand.Name`)
  - `OwnerFirstName` : Prénom du propriétaire (`demand.FName`)
  - `OwnerLastName` : Nom du propriétaire (`demand.LName`)
  - `OwnerCin` : N° CIN / Pièce d'identité (`demand.NumPieceIdentite`)
  - `OwnerAddress` : Adresse du propriétaire (`demand.Adress` + `demand.CodePostal`)
  - `PropertyAddress` : Adresse du bien à raccorder (`demand.Adress`)
  - `SonedeReference` : Référence SONEDE (`demand.ReferenceSonede ?? demand.Contrat`)
  - `District` : Libellé arabe de la circonscription (`arr.LibelleArrondissementAr`)
  - `DirectionRegionale` : Libellé officiel de la direction régionale déduit
* **Règle de repli (Fallback)** : Si une donnée n'est pas renseignée dans la demande, le PDF affiche la ligne pointillée officielle (`................................................`), et n'utilise en aucun cas le profil utilisateur.

## 3. Matrice de Mapping des Sources de Données (Étape 6.2)

| Champ PDF | Source antérieure erronée | Source correcte Branchement (API / Snapshot) | Action / Transformation |
|---|---|---|---|
| Nom et prénom propriétaire | `authStore.user()?.name` | `demand.Proprietaire ?? demand.Name` (`ctx.ownerName`) | Supprimé user connecté. Affichage propriétaire ou `................................................` |
| Pièce d'identité (CIN) | N/A | `demand.NumPieceIdentite` (`ctx.ownerCin`) | Affiché si disponible ou `....................` |
| Adresse propriétaire | `authStore.user()?.adress` | `demand.Adress` (`ctx.ownerAddress`) | Mappé depuis la demande ou `................................................` |
| Adresse du bien | `authStore.user()?.adress` | `demand.Adress` (`ctx.propertyAddress`) | Mappé depuis la demande ou `................................................` |
| Référence SONEDE | Profil citoyen | `demand.ReferenceSonede ?? demand.Contrat` (`ctx.sonedeReference`) | Mappé depuis la demande ou `........................................` |
| Numéro demande | `quote.reference` | `demand.NumeroDemande` (`ctx.numeroDemande`) | Mappé depuis la demande (`BR-YYYYMM-XXXXX`) |
| Date demande | `new Date()` | `demand.DateCreation` (`ctx.dateDemande`) | Formatée `YYYY/MM/DD` |
| Direction régionale | Texte en dur | Déduite via `codeArrondissement` (`ctx.directionRegionale`) | Résolution automatique ou `الإدارة الجهوية بأريانة` |
| Arrondissement | Texte en dur | `arr.LibelleArrondissementAr` (`ctx.district`) | Résolution automatique ou `دائرة التضامن` |
| Montant total devis | Simulation | `snapshot.TotalAmount` (SIC `p_mnt_facture`) | Rendu passif sans calcul, format 3 décimales (`د`) |
| Premier versement | Simulation | `snapshot.FirstPaymentAmount` (SIC `p_mnt_prem_vers`) | Rendu passif sans calcul, format 3 décimales (`د`) |
| Montant crédit / restant | Simulation | `snapshot.CreditAmount` (SIC `p_montant_credit`) | Rendu passif sans calcul, format 3 décimales (`د`) |
| Nombre d'échéances | Simulation | `snapshot.InstallmentCount` (SIC `p_nbr_eche`) | Rendu passif sans calcul |
| Montant échéance | Simulation | `snapshot.InstallmentAmount` | Rendu passif sans calcul |

## 4. Alignement Visuel, Textuel et RTL avec le Document Officiel ONAS
1. **Élimination des deux-points isolés sur la marge droite** :
   - Dans le moteur RTL de jsPDF (`doc.processArabic`), formater séparément le label `"اني الممضي (ة) أسفله :"` et la valeur provoquait un décalage du caractère `:` sur le bord droit.
   - Solution appliquée : Construction de phrases complètes arabes passées d'un seul bloc à `processArabic` (ex. `اني الممضي (ة) أسفله : ${ownerName}`). La ponctuation reste ainsi fermement positionnée entre le libellé et la valeur.
2. **Ordre bidi des références mixtes** :
   - Neutralisation des inversions de texte bidi sur les identifiants alphanumériques (ex. `BR-202608-0001`) via l'assemblage cohérent des chaînes arabes.
3. **Structure du narratif légal (sans boîte rectangulaire fermée)** :
   - Remplacement de l'encadré rigide par un paragraphe fluide et aéré identique au document JasperReports original :
     * `اني الممضي (ة) أسفله : ...`
     * `القاطن (ة) بـ: ...`
     * `المالك (ة) للعقار الكائن بــ: ...`
     * `مرجع الاشتراك بالشركة الوطنية للاستغلال و توزيع المياه ...`
     * `أعتزم ربـط عقــاري المشـار إليه أعلاه بشبكة التطهير و تقدمت بمطلب في الغرض للمصالح المختصة بالديوان`
     * `تحت رقم BR-202608-0001 بتاريخ 2026/09/29 .`
4. **Articles juridiques officiels 1 à 4** :
   - Restitution intégrale du vocabulaire juridique officiel ONAS sans aucune modification sémantique.
   - Suppression des deux-points inutiles après les titres de chapitres (`الفصل الأول`, `الفصل الثاني`, `الفصل الثالث`, `الفصل الرابع`).
   - Article 1 : Synthèse financière indentée à droite (`المبلغ الجملي`, `الدفعة الأولى`, `المبلغ المتبقي`), mention du paiement trimestriel, montant de l'échéance, mention manuscrite officielle `بلسان القلم : ....................................`, et tableau centré à 3 colonnes (`الأصل` | `الفائدة` | `الجملة`).
5. **Pied de page officiel** :
   - Positionnement de `حرر بـــــــــ دائرة ...` à droite et `الإمضاء` centré à gauche.

## 5. Actions Administrateur (Portail Administration)
1. **Remplacement des libellés "Marquer comme traité" par "Valider"** :
   - Clés `btn_mark_processed` et `marquer_traite` mises à jour dans `fr.json` ("Valider") et `ar.json` ("مصادقة").
   - Messages de confirmation dialog et toasts alignés sans modifier la méthode backend `markPaymentProcessed`.
2. **Consultation & Téléchargement de l'engagement signé** :
   - Section 4 "Échéancier & Engagement" dotée de deux boutons distincts :
     * `[ Consulter l'engagement ]` (`previewCommitment()`) : Ouvre la boîte de dialogue de prévisualisation intégrée PrimeNG (`p-dialog`) avec flux streaming inline (`download=false`).
     * `[ Télécharger l'engagement ]` (`downloadCommitment()`) : Déclenche le téléchargement immédiat du fichier (`download=true`).
   - Le dialogue de visualisation gère dynamiquement les titres et actions selon qu'il s'agisse de la quittance (`proof`) ou de l'engagement signé (`commitment`).

## 6. Fichiers Modifiés
* Backend (.NET) :
  - [`PaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/PaymentDtos.cs) : Ajout des champs propriétaire et localisation dans `PaymentQuoteContextDto`.
  - [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) : Extraction des données propriétaire depuis `demand` et résolution de la circonscription/direction.
* Frontend Administration (Angular) :
  - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) & [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json) : Traduction "Valider" / "مصادقة" et clés pour l'engagement.
  - [`paiements.component.html`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/paiements/paiements.component.html) : Ajout du bouton de consultation et mutualisation du modal de prévisualisation.
  - [`paiements.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/paiements/paiements.component.ts) : Logique de consultation/téléchargement et gestion du type de prévisualisation.
* Frontend Citoyen (Angular) :
  - [`paiement-devis.model.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/models/paiement-devis.model.ts) : Extension du modèle `PaymentQuoteContext` avec les champs propriétaire.
  - [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) : Suppression définitive de `authStore.user()` dans le PDF d'engagement.
  - [`facility-simulation.dev-fixture.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/fixtures/facility-simulation.dev-fixture.ts) : Scénarios cohérents sans recalcul local (`NO_ADVANCE` vs `WITH_ADVANCE`).
  - [`facility-commitment-pdf.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/facility-commitment-pdf.service.ts) : Refonte intégrale du layout et du moteur RTL.

## 7. Résultats des Vérifications et Builds
* Compilation Frontend Administration : **0 erreurs**.
* Compilation Frontend Citoyen : **0 erreurs**.
* Compilation Backend .NET (`GestionMetier.csproj`) : **0 erreurs**.
* Visualisation et fidélité PDF : Document de contrôle généré sur le bureau [`Engagement_Paiement_BR-202608-0001_v3.pdf`](file:///C:/Users/Ahmed-ThinkPad/Desktop/Engagement_Paiement_BR-202608-0001_v3.pdf) rigoureusement conforme au modèle JasperReports officiel.

---

# Facilité de paiement V5 — Étape 6.1 : Refonte PDF lettre d'engagement

## 1. Contexte et Objectifs
Refonte professionnelle et audit complet du générateur PDF TypeScript de la lettre d'engagement de facilité de paiement (`Engagement de paiement`), avec alignement strict sur le document officiel de référence ONAS (modèle JasperReports `ONAS_EngagementFaciliteTrav_BR_IND`).

## 2. Audit des Données et Cause de l'Incohérence Financière
* **Origine exacte du 777,800 DT affiché alors que Total = 977,800 DT et Avance = 0,000 DT** :
  L'incohérence ne provenait pas d'une formule de soustraction erronée dans le PDF, mais de la fixture DEV de simulation hors-ligne (`facility-simulation.dev-fixture.ts`). Cette fixture contenait les constantes statiques issues d'un test historique : `CREDIT_AMOUNT: 777.800` (correspondant à un devis de 977,800 DT avec un premier versement de 200,000 DT). Lorsque le développeur chargeait la simulation DEV avec une avance saisie à `0,000 DT`, la fixture renvoyait toujours la constante en dur `777.800`.
  Côté API et Oracle SIC réel (`PK_FACILITE_PAIEMENT.proc_calcul_amortissement`), le montant du crédit est calculé et retourné officiellement par le SIC via `p_montant_credit = p_mnt_facture - p_mnt_prem_vers`.
* **Erreur de mapping identifiée dans le Backend (.NET)** :
  Dans [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) (méthode `SaveInitialCommitmentAsync`), lors de la création initiale de l'objet `FacilitySimulationSnapshot`, la propriété `DurationYears = simResult.DurationYears` avait été omise (alors qu'elle était bien persistée lors des autres étapes d'upload). Cette omission a été corrigée afin que `DurationYears` soit toujours persistée dans le snapshot de la transaction.
* **Enrichissement du contexte de devis (`PaymentQuoteContextDto`)** :
  Ajout des propriétés en lecture seule `PropertyAddress`, `SonedeReference`, `DateDemande`, `District`, `DirectionRegionale` issues du modèle autoritaire `Branchement` vers le frontend pour peupler le bloc demandeur sans valeurs factices.

## 3. Matrice d'audit et source de chaque donnée

| Champ PDF | Source Angular | Source API | Champ snapshot/SIC | Transformation appliquée |
|---|---|---|---|---|
| Numéro engagement | `ctx.numeroDemande` | `demand.NumeroDemande` | `demand.NumeroDemande` | Affichage brut ou fallback `....................` |
| Nom et prénom | `user.name` | Profil citoyen | `demand.Name` / Auth session | `shapeArabic` |
| Adresse citoyen | `user.adress` | Profil citoyen | `user.adress` | `shapeArabic` |
| Adresse propriété | `ctx.propertyAddress` | `demand.Adress` | `demand.Adress` | `shapeArabic` (fallback `user.adress`) |
| Référence SONEDE | `ctx.sonedeReference` | `demand.ReferenceSonede` / `Contrat` | `demand.ReferenceSonede` | Formaté ou fallback `........................................` |
| Numéro demande | `quote.reference` / `ctx.numeroDemande` | `demand.NumeroDemande` | `demand.NumeroDemande` | Affichage brut |
| Date demande | `ctx.dateDemande` / `quote.generatedAt` | `demand.DateCreation` | `demand.DateCreation` | `YYYY/MM/DD` |
| Montant total devis | `sim.totalAmount` | `FacilitySimulationResultDto.TotalAmount` | `snapshot.TotalAmount` (SIC `p_mnt_facture`) | `formatTnd` (3 décimales, unité `د`) |
| Premier versement | `sim.firstPaymentAmount` | `FacilitySimulationResultDto.FirstPaymentAmount` | `snapshot.FirstPaymentAmount` (SIC `p_mnt_prem_vers`) | `formatTnd` (3 décimales, unité `د`) |
| Montant crédit / restant | `sim.creditAmount` | `FacilitySimulationResultDto.CreditAmount` | `snapshot.CreditAmount` (SIC `p_montant_credit`) | `formatTnd` (3 décimales, unité `د`) |
| Durée (années) | `sim.durationYears` | `FacilitySimulationResultDto.DurationYears` | `snapshot.DurationYears` (SIC `p_nbr_annee`) | `getDurationYearsAr` (grammaire arabe 1..8 ans) |
| Nombre d'échéances | `sim.installmentCount` | `FacilitySimulationResultDto.InstallmentCount` | `snapshot.InstallmentCount` (SIC `p_nbr_eche`) | Entier + `أقساط` |
| Part Capital échéance | `sim.capitalAmount` | `FacilitySimulationResultDto.CapitalAmount` | `snapshot.CapitalAmount` (SIC `p_mnt_capital`) | `formatTnd` (3 décimales, unité `د`) |
| Part Intérêts échéance | `sim.interestAmount` | `FacilitySimulationResultDto.InterestAmount` | `snapshot.InterestAmount` (SIC `p_mnt_interet`) | `formatTnd` (3 décimales, unité `د`) |
| Montant échéance | `sim.installmentAmount` | `FacilitySimulationResultDto.InstallmentAmount` | `snapshot.InstallmentAmount` | `formatTnd` (3 décimales, unité `د`) |
| Date génération | `new Date()` | Système client / Horodatage | Horodatage émission | `YYYY/MM/DD` |

## 4. Champs officiels ONAS non disponibles dans le système
* **Numéro d'engagement SIC dédié (`p_num_engagement`)** : Dans le workflow dématérialisé du portail, le numéro d'engagement correspond au numéro de demande officiel ONAS (`BR-YYYYMM-XXXXX`) avant enregistrement final dans le SIC.
* **Texte bilingue "بلسان القلم" (montant en toutes lettres arabe)** : Le document officiel prévoit une ligne pointillée pour la mention manuscrite du citoyen (`بلسان القلم : ....................................`), préservée à l'identique.

## 5. Refonte Visuelle, Typographique et Structurelle
* **Logo ONAS officiel** : Chargement direct du vrai asset haute résolution `onas-logo.png` (dimensions 667x374), positionné au centre avec un ratio strict 1.78342 (largeur 34 mm, hauteur 19.06 mm), éliminant toute distorsion ou flou.
* **Typographie Arabe native** : Enregistrement dans jsPDF de deux variantes de police TrueType Unicode (Arial Normal et Arial Bold `arialbd.ttf`), permettant une vraie hiérarchie typographique :
  - Titre principal : 17 pt Bold
  - Titres des articles : 9.5 pt Bold
  - Labels : 8.5 pt Bold
  - Corps de texte : 8.5 pt Normal
  - Montant mis en avant : 11 pt Bold
  - Coordonnées / En-tête : 8 pt Normal / 10 pt Bold
* **RTL réel et traitement bidi** :
  - Suppression complète de l'ancienne fonction erronée `.split(' ').reverse().join(' ')` qui inversait artificiellement l'ordre des mots en arabe.
  - Utilisation du moteur de façonnage arabe Unicode (`doc.processArabic`).
  - Implémentation du miroir contextuel des parenthèses/crochets (`(` et `)`).
  - Gestion automatique des deux-points terminaux (`: `) positionnés au début logique pour un affichage parfait à gauche des libellés arabes.
  - Rendu indépendant en 2 colonnes étanches évitant les collisions visuelles entre texte arabe, codes latins et chiffres.
* **Bloc Demandeur structuré** : Remplacement du pavé de texte indistinct par une carte administrative sobre aux bordures douces (`#D7DEE6`) et fond gris-bleu très clair (`#FAFCFF`).
* **Section financière et tableau d'échéances** :
  - Bloc financier clair à 5 lignes avec montants formatés en dinars tunisiens (3 décimales).
  - Tableau à 3 colonnes avec en-tête ombré (`#F1F5F9`), bordures nettes et valeurs centrées : `الأصل` | `الفائدة` | `الجملة`.
* **Mise en page compacte A4** : Le document entier s'inscrit élégamment sur une seule page A4 avec un cadre périphérique officiel et un espace de signature spacieux.

## 6. Fichiers Modifiés
* [`facility-commitment-pdf.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/facility-commitment-pdf.service.ts) : Réécriture intégrale du service de génération PDF.
* [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) : Transmission des métadonnées enrichies de la demande.
* [`paiement-devis.model.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/models/paiement-devis.model.ts) : Extension de l'interface `PaymentQuoteContext`.
* [`PaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/PaymentDtos.cs) : Ajout des champs de métadonnées dans `PaymentQuoteContextDto`.
* [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) : Correction du mapping `DurationYears` dans `FacilitySimulationSnapshot` et alimentation des métadonnées dans `GetPaymentQuoteContextAsync`.
* Assets ajoutés : `src/assets/fonts/arialbd.ttf`, `public/assets/fonts/arialbd.ttf`, `src/assets/images/onas-logo.png`.

## 7. Validation et Builds
* **Compilation Frontend Angular (`npm run build`)** : Succès (0 erreurs).
* **Compilation Backend .NET (`GestionMetier.csproj`, `ObjetMetier.csproj`)** : Succès (0 erreurs).
* **Tests aux limites validés** :
  1. `FirstPayment = 0` vs `FirstPayment > 0`
  2. `DurationYears = 1` (`سنة واحدة`) vs `DurationYears = 8` (`8 سنوات`)
  3. Nom arabe vs Nom latin
  4. Adresses longues avec wrapping multi-lignes
  5. Montants supérieurs à 1000 DT (`2 450,500 د`)
  6. Référence SONEDE absente (fallback sécurisé sans déformation)
* **Génération PDF de contrôle** : Fichier [`Engagement_Paiement_BR-202608-0001_v2.pdf`](file:///C:/Users/Ahmed-ThinkPad/Desktop/Engagement_Paiement_BR-202608-0001_v2.pdf) généré sur le bureau avec succès et inspecté visuellement.

---

# Project Status: UX Status Summary and Document Stage Resolution Fixes

This document records the UX status updates, design modifications, bug investigation, and validation checks performed to optimize the display of connection request (`Branchement`) statuses and fix document requirement calculations across both citizen and administrative portals.

## 1. Problème UX constaté (UX Issues Observed)
*   **Alerte "Pièces jointes manquantes" incorrecte sur BR-202608-0001 (Corrigé) :** Bien que tous les documents initiaux et complémentaires aient été déposés, l'interface continuait d'afficher "Pièces jointes manquantes" car un document requis d'une étape future (`DEMANDE_VOIRIE` avec `Stage = AFTER_SURVEY`) n'était pas encore déposé.
*   **Affichage intempestif d'un badge "État inconnu" (Corrigé) :** Résolu lors des précédentes étapes en transmettant toutes les entrées requises à une unique instance du composant d'en-tête.
*   **Libellé dupliqué et encombrement citoyen (Corrigé) :** Le libellé statique "État de la demande" a été supprimé pour épurer l'en-tête citoyen.
*   **Icône de chargement inappropriée (Corrigé) :** Le spinner rotatif devant "En cours de traitement" a été retiré.
*   **Indicateurs secondaires affichés sur demande rejetée (Corrigé) :** Les messages de vérification documentaire ou de paiement en cours étaient visibles dans le header d'une demande rejetée (`Etat == "4"`), créant une contradiction visuelle majeure.

## 2. Cause racine et Ancienne Logique (Root Cause)
*   **Règle plate globale :** L'ancienne logique considérait l'ensemble des documents sans distinction d'étape (`listDocument.Any(d => d.IsRequired && !d.IsUploaded)`), mélangeant les documents initiaux, complémentaires, après étude (survey) et après paiement.
*   **Absence de contexte :** Le calcul centralisé `Calculate(etat, listDocument)` ne disposait pas des indicateurs d'étapes (activation de l'étude ou du paiement) pour savoir si les pièces futures devaient être exigibles.
*   **Indicateurs non filtrés par l'état :** Le composant `app-branchement-status-summary` ne vérifiait pas si l'état actuel de la demande était terminal avant de calculer et d'afficher les statuts secondaires de document et de paiement.

## 3. Règle des documents applicables (Stage-Aware Validation Rule)
Les pièces obligatoires ne sont exigibles que si leur étape correspondante est active :
1.  **Stage INITIAL (ou vide) :** Toujours actif (exigible dès la création).
2.  **Stage COMPLEMENT :** Actif uniquement lorsque la demande est en attente de complément (`Etat == "5"` ou si la dernière action complémentaire de l'historique est une demande de complément non suivie par une soumission de complément).
3.  **Stage AFTER_SURVEY (`DEMANDE_VOIRIE`) :** `StatutVoirie` est désormais la source autoritaire unique pour l'exigibilité de l'autorisation de voirie.
    *   Si `StatutVoirie == null` ou `NON_REQUISE` : la voirie n'est PAS requise. Le document `DEMANDE_VOIRIE` n'est pas manquant, aucun badge d'erreur documentaire n'est levé, et aucun bouton d'action n'est présenté à l'usager.
    *   Si `StatutVoirie == REQUISE` ou `REFUSEE` : la voirie a été explicitement réclamée ou refusée par l'administrateur. `DEMANDE_VOIRIE` devient obligatoire et manquante jusqu'à son dépôt.
    *   Si `StatutVoirie == SOUMISE` ou `VALIDEE` : le document est déposé/validé.
    *   Le statut de paiement (`StatutPaiement == "PAID"` ou `Etat == "10"`) ne rend JAMAIS automatiquement la voirie obligatoire ou manquante.
4.  **Stage AFTER_PAYMENT :** Actif uniquement lorsque le paiement est validé (`StatutPaiement == "PAID"`).

> **Voirie workflow: explicit Admin trigger added.**
> **Payment no longer implicitly activates road authorization requirements.**
> **StatutVoirie remains the authoritative workflow state.**

## 4. Règle des États Terminaux (Terminal States Visual Filter)
Un état terminal masque visuellement les sous-statuts secondaires. Si `Etat` est dans `['4', 'REJECTED', 'COMPLETED', 'CLOSED', 'CANCELLED']` :
*   Aucun indicateur documentaire secondaire n'est affiché (le message "Documents en cours de vérification" ou "Pièces jointes manquantes" est masqué).
*   Aucun indicateur de paiement secondaire n'est affiché.
*   Seul le badge principal de l'état (ex: `[ REJETÉE ]` en rouge) est affiché dans le header.

## 5. Fichiers Modifiés (Modified Files)

### Backend (.NET)
*   [`BranchementConstants.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement/BranchementConstants.cs) : Surcharges de `Calculate()` adaptées aux contextes d'étapes.
*   [`GestionBranchement.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Branchement/GestionBranchement.cs) : Enregistrement de `StatutDocuments` via `Calculate(existing)`.
*   [`GestionBranchement.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs) : Enregistrement de `StatutDocuments` via `Calculate(existing)`.
*   [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) : Recalcul du statut documentaire lors des transactions.
*   [`BranchementController.cs` (Citoyen Controller)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/Branchement/BranchementController.cs) : DTO mapping simplifié utilisant `Calculate(model)`.
*   [`BranchementController.cs` (Admin Controller)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs) : DTO mapping simplifié utilisant `Calculate(b)`.

### Frontend (Angular)
*   **Composant partagé (Citoyen) :** [`branchement-status-summary.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/shared/components/branchement-status-summary.component.ts) : Masquage automatique des statuts secondaires si l'état est terminal.
*   **Composant partagé (Admin) :** [`branchement-status-summary.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/shared/components/branchement-status-summary.component.ts) : Masquage automatique identique des statuts secondaires si l'état est terminal.
*   **Composant Suivi Demandes (Citoyen) :** [`suivi-demandes.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts) : Affichage enrichi des documents AFTER_SURVEY avec indicateurs différenciés et sans fausses alertes.
*   **Composant Détails Demande (Admin) :** [`branchement-detail.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts) : Affichage enrichi identique des documents AFTER_SURVEY.

## 6. Validation et Builds (Build Verification)
*   **Portail Citoyen Frontend :** Compilé avec succès (0 erreurs).
*   **Portail Administration Frontend :** Compilé avec succès (0 erreurs).
*   **Portail Citoyen Backend (.NET) :** Compilé avec succès (0 erreurs).
*   **Portail Administration Backend (.NET) :** Compilé avec succès (0 erreurs).
*   **Tests effectués sur Demande Rejetée (`Etat = "4"`) :**
    *   Le header affiche uniquement `[ REJETÉE ]`.
    *   Les sous-statuts de paiement ("Paiement en cours", etc.) et de documents ("Documents en cours de vérification", etc.) sont entièrement masqués.
    *   La section documents sous-jacente reste accessible en historique.

## 7. Généralisation du Correctif de Pagination (Portails Citoyen et Administration)

### Problème global de pagination
Dans toutes les interfaces tabulaires paginées des deux applications, le panneau déroulant de sélection du nombre de lignes par page (5, 10, 20, 50, etc.) s'ouvrait vers le bas ou le haut et se retrouvait masqué ou coupé par les conteneurs parents (cards, panels, dialogs) configurés avec un style `overflow: hidden` ou `overflow: auto`.

### Cause racine
Les overlays de sélection (`.p-select-overlay` / `.p-dropdown-panel`) étaient rendus par défaut à l'intérieur du conteneur local du tableau ou du paginateur. Lorsque le parent immédiat restreignait l'affichage hors de ses bordures via un overflow, les overlays de pagination étaient visuellement rognés.

### Stratégie adoptée (AppendTo & Overflow)
1. **AppendTo Body systématique** : 
   - Pour les paginateurs autonomes (`p-paginator`), nous appliquons l'option `[appendTo]="'body'"`.
   - Pour les tableaux avec paginateurs intégrés (`p-table`), nous appliquons l'option `[paginatorDropdownAppendTo]="'body'"`.
   Ces options déplacent dynamiquement le code DOM de l'overlay dans le `<body>`, hors de toute restriction de positionnement ou d'overflow des composants parents.
2. **Style Z-Index Global** : Une règle CSS globale a été ajoutée dans les fichiers de style principaux des deux portails pour attribuer un `z-index: 1100` aux classes `.p-select-overlay` et `.p-dropdown-panel`, garantissant que les panneaux s'affichent au-dessus des dialogues, tiroirs (drawers) et cartes.
3. **Respect de l'overflow des cards** : L'utilisation d'un rendu déporté via `body` a permis de conserver `overflow: hidden` sur les cartes de contenu pour garder leurs angles arrondis (`rounded-2xl`) intacts.

### Liste des interfaces corrigées

#### Portail Citoyen :
* **Notifications (Nouveau)** : [`notifications-branchement.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/components/notifications-branchement.component.ts) (`p-paginator`)
* **Suivi de mes demandes** : [`suivi-demandes.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts) (`p-table`)
* **Factures** : [`factures.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/factures/factures.component.ts) (`p-table`)
* **Notifications (Legacy)** : [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/notifications.component.ts) (`p-table`)
* **Historique des polices (Factures & Dossiers)** : [`historique.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/polices/components/historique.component.ts) (2 `p-table`)
* **Réclamations (En cours & Clôturées)** : [`reclamation-history.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/components/reclamation-history.ts) (2 `p-table`)

#### Portail Administration :
* **Gestion des administrateurs** : [`administrateurs.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateurs.component.ts) (`p-table`)
* **Gestion des citoyens** : [`citoyens.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/citoyens/citoyens.component.ts) (`p-table`)
* **Gestion des demandes de branchement** : [`demandes-branchement.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/demandes-branchement.component.ts) (`p-table`)
* **Gestion des notifications** : [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts) (`p-table`)
* **Gestion des paiements / transactions** : [`paiements.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/paiements/paiements.component.ts) (`p-table`)
* **Gestion des pièces jointes** : [`pieces-jointes.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/pieces-jointes/pieces-jointes.component.ts) (`p-table`)
* **Supervision SIC (Historique & Logs mobiles)** : [`supervision.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts) (2 `p-table`)

### Fichiers modifiés

#### Portail Citoyen
* [`notifications-branchement.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/components/notifications-branchement.component.ts)
* [`suivi-demandes.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
* [`factures.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/factures/factures.component.ts)
* [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/notifications.component.ts)
* [`historique.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/polices/components/historique.component.ts)
* [`reclamation-history.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/components/reclamation-history.ts)
* [`styles.scss`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/assets/styles.scss)

#### Portail Administration
* [`administrateurs.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateurs.component.ts)
* [`citoyens.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/citoyens/citoyens.component.ts)
* [`demandes-branchement.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/demandes-branchement.component.ts)
* [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts)
* [`paiements.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/paiements/paiements.component.ts)
* [`pieces-jointes.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/pieces-jointes/pieces-jointes.component.ts)
* [`supervision.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts)
* [`styles.scss`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/assets/styles.scss)

### Rendu et tests visuels
- **Responsive** : Les dropdowns de pagination se repositionnent dynamiquement vers le haut (ou le bas) si l'espace vertical disponible est insuffisant ou s'ils sont affichés en bas de page.
- **RTL / LTR & Arabe / Français** : Le positionnement des overlays s'ajuste parfaitement selon la direction du texte et la langue.
- **Z-Index** : L'affichage au-dessus des cartes, boîtes de dialogues et tiroirs coulissants est garanti sans effet de clippage.

### Résultats des builds
* **Portail Citoyen Frontend** : Compilé avec succès (0 erreurs).
* **Portail Administration Frontend** : Compilé avec succès (0 erreurs).

## 8. Refonte de la Synchronisation des Notifications SIC pour les Devis

### Objectif
Adapter la synchronisation des notifications pour que la notification "Devis de branchement disponible" (`QUOTE_READY` / `PAY_QUOTE`) ne soit plus créée directement par le Portail, mais provienne du SIC via la synchronisation `NOTIF` (Oracle vers MongoDB), tout en préservant l'état de lecture (`IsRead` / `ReadAt`) des notifications existantes.

### Architecture et Modifications Apportées

1. **Modèle de Données (ObjetMetier)** :
   * [`Notification.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Notifications/Notification.cs) : Ajout des champs MongoDB mappés `NumeroPrestationSic` et `IdDevisSic`.
2. **Extraction depuis Oracle/GMF (GestionMetierGmf)** :
   * [`GestionGmfNotification.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetierGmf/Notifications/GestionGmfNotification.cs) & [`GestionGmfNotification.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetierGmf/GestionGmfNotification.cs) : Modification de la requête pour lire les nouvelles colonnes `sourcetype`, `numeroprestationsic`, `id_devis_sic` depuis la vue de devis `v_port_notification_devis`.
3. **Persistance Idempotente (GestionMetier)** :
   * [`IGestionNotification.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Notifications/IGestionNotification.cs) & [`IGestionNotification.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/IGestionNotification.cs) : Déclaration de la méthode `UpsertSicQuoteNotification`.
   * [`GestionNotification.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Notifications/GestionNotification.cs) & [`GestionNotification.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionNotification.cs) : Implémentation de `UpsertSicQuoteNotification` pour faire un `Insert` sur une nouvelle notification, ou un `Update` des métadonnées métier sans réinitialiser ou écraser l'état `IsRead` / `ReadAt` si la notification existe déjà.
   * [`GestionNotification.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Notifications/GestionNotification.cs) : Adaptation de `MapToUnifiedDto` pour mapper les notifications de `SourceType == "SIC"` et `EventType == "QUOTE_READY"` de manière enrichie (titres, messages multilingues construits, action type `PAY_QUOTE`, redirection vers `/branchement/paiement/{DemandeId}`) afin d'assurer la compatibilité avec le frontend.
4. **Suppression de la création automatique côté Portail** :
   * [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) : Retrait de la création automatique directe de la notification `QUOTE_READY` (SourceType = `"PORTAIL"`) lors de la consultation/paiement d'un devis.
5. **Orchestrateurs de Synchronisation** :
   * [`Synchronisation.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) : Modification de `SynchroniserNotification` pour itérer, rechercher le branchement correspondant par `NumeroPrestationSic` et `Usr`, enrichir la notification et l'upserter de manière idempotente sans perte d'état de lecture.
   * [`SynchronisationOrchestrator.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Synchronisation/SynchronisationOrchestrator.cs) : Mise à jour du bloc `case "NOTIF"` pour exécuter le même flux d'enrichissement et d'upsert.
   * [`GestionSynchronisation.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Synchronisation/GestionSynchronisation.cs) : Ajustement des méthodes de synchronisation par utilisateur afin d'exécuter l'upsert sécurisé plutôt que des suppressions complètes (`DeleteByUser`) suivies de re-créations.

### Résultats des builds et validations
* **Portail Citoyen Backend (.NET)** : Compilé avec succès (0 erreurs).
* **Portail Administration Backend (.NET)** : Compilé avec succès (0 erreurs).

## 9. Refonte synchronisation notifications SIC génériques & Restauration de l'état de lecture

### Objectif
Rendre la synchronisation des notifications SIC entièrement générique et robuste en alignant le flux de synchronisation avec la stratégie de snapshot et reconstruction :
1. Renommer l'identifiant unique `IdDevisSic` en `IdNotificationSic` (indépendant du métier devis).
2. Supprimer uniquement les notifications avec `SourceType == "SIC"` sans jamais toucher aux notifications `SourceType == "PORTAIL"`.
3. Sauvegarder l'état de lecture (`IsRead`/`ReadAt`) de toutes les notifications SIC existantes via un snapshot avant suppression.
4. Assurer la sécurité du processus en effectuant la suppression et l'insertion par lot (`CreateMany`) uniquement après confirmation de la réussite du chargement depuis Oracle/GMF.

### Architecture et Modifications Apportées

1. **Interface et Implémentation de Persistance (GestionMetier)** :
   * [`IGestionNotification.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Notifications/IGestionNotification.cs) & [`IGestionNotification.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/IGestionNotification.cs) :
     * Déclaration des méthodes `DeleteAllSicNotifications()`, `DeleteSicNotificationsByUser(string login)`, et `GetSicReadStates(string login = null)`.
     * Définition du DTO interne `SicNotificationReadState`.
     * Retrait de `UpsertSicNotification`.
   * [`GestionNotification.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Notifications/GestionNotification.cs) & [`GestionNotification.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionNotification.cs) :
     * Implémentation des nouvelles méthodes de suppression ciblées sur `SourceType == "SIC"`.
     * Implémentation de `GetSicReadStates` retournant un dictionnaire indexé par `IdNotificationSic` pour cartographier les statuts de lecture.
     * Retrait de la méthode unitaire `UpsertSicNotification` au profit de l'insertion en lot `CreateMany`.

2. **Orchestration de la synchronisation (WebApi & GestionMetier)** :
   * [`Synchronisation.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs), [`SynchronisationOrchestrator.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Synchronisation/SynchronisationOrchestrator.cs) & [`GestionSynchronisation.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Synchronisation/GestionSynchronisation.cs) :
     * Modification de `SynchroniserNotification` (et `ProcessAndUpsertSicNotifications` utilisateur) pour suivre la séquence : 
       1. Lecture de la source GMF/Oracle (garantit la transactionnalité logicielle).
       2. Snapshot de l'état de lecture via `GetSicReadStates`.
       3. Suppression des anciennes notifications SIC (global ou utilisateur).
       4. Reconstruction des nouvelles notifications via `BuildQuoteNotification` (les anciennes méthodes de traitement unitaire direct `Process*` ont été renommées en constructeurs purs `Build*` retournant `Notification` ou `null`).
       5. Restauration de l'état de lecture du snapshot pour chaque notification reconstruite.
       6. Insertion par lot `CreateMany`.

### Résultats des builds et validations
* **Portail Citoyen Backend (.NET)** : Compilé avec succès (0 erreurs).
* **Portail Administration Backend (.NET)** : Compilé avec succès (0 erreurs).
* **Tests d'intégration et unitaires** : Validation réussie de la préservation de l'état de lecture (`IsRead`/`ReadAt`) après synchronisation et de la conservation intacte des notifications d'autres sources (`SourceType == "PORTAIL"`).
* **Persistance physique MongoDB** : Retrait des attributs `[BsonIgnoreIfDefault]` de `IsRead` et `[BsonIgnoreIfNull]` de `ReadAt` dans `Notification.cs`. Les valeurs par défaut (`IsRead: false` et `ReadAt: null`) sont désormais physiquement persistées dans les documents de la base de données.

## 10. Gestion des Administrateurs - Modification & Suppression (Nouveau)

### Objectifs atteints
1. **Modification d'un administrateur (Backend)** :
   * Création de l'endpoint `PUT /api/Administrateur/{id}` dans [AdministrateurController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/AdministrateurController.cs).
   * Introduction de `UpdateAdministrateurDto` pour encapsuler et restreindre les propriétés modifiables (Login, UserName, Roles, Statut).
   * Blocage de toute modification directe sur les identifiants techniques MongoDB `_id` ou `IdBase` ou le mot de passe hashé.
   * Ajout de validations métier : vérification de l'existence de l'administrateur, unicité du Login/Email si modifié, et validité des rôles spécifiés (doivent faire partie des rôles existants "1" à "6").
   * Utilisation d'un `UpdateOne` ciblé via le pattern `Builders<Administrateur>.Update` pour préserver le mot de passe existant et les autres métadonnées non transmises dans le DTO (évitant tout écrasement accidentel par rapport à un `ReplaceOne`).
   * Sécurisation par authentification et rôle Super Admin (rôle "1" et statut "1") pour correspondre aux politiques existantes du reste du module.

2. **Suppression d'un administrateur (Backend)** :
   * Création de l'endpoint `DELETE /api/Administrateur/{id}` dans [AdministrateurController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/AdministrateurController.cs).
   * Validation de l'existence de l'agent.
   * Protection contre l'auto-suppression : le backend identifie l'utilisateur connecté via les Claims JWT et rejette l'opération si l'administrateur tente de supprimer son propre compte (avec un message d'erreur explicite "Vous ne pouvez pas supprimer votre propre compte administrateur.").
   * Protection contre l'auto-blocage : renforcement de l'action `changerstatut` existante pour empêcher un administrateur connecté de bloquer son propre accès.
   * Utilisation de `DeleteOne` pour cibler exclusivement le document concerné.

3. **Intégration et mode Édition (Frontend Angular)** :
   * Mise à jour de [administrateur.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/administrateur.service.ts) pour intégrer les requêtes HTTP `update` (PUT) et `delete` (DELETE).
   * Définition de la nouvelle route d'édition `administrateurs/:id/modifier` dans [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/app.routes.ts).
   * Mutualisation de [administrateur-create.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateur-create.component.ts) : le composant gère désormais de façon transparente les modes création et édition en détectant le paramètre `:id` dans l'URL.
   * En mode édition :
     * Chargement et préremplissage automatique des informations existantes (Login, UserName, Roles, Statut).
     * Désactivation du champ Identifiant Base (`idBase`) pour empêcher sa modification.
     * Masquage complet et désactivation des validations des champs de mot de passe (qui ne sont pas concernés par l'édition générale du profil).
     * Label du bouton principal configuré dynamiquement sur "Enregistrer les modifications" / "حفظ التعديلات".

4. **Confirmation de Suppression & UX (Frontend Angular)** :
   * Intégration du dialogue de confirmation PrimeNG dans [administrateur-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateur-detail.component.ts) pour le bouton "Supprimer le compte" (évitant tout usage de `window.confirm`).
   * Paramétrage d'un bouton de validation rouge/danger "Supprimer le compte" (ou "حذف الحساب").
   * Gestion complète de l'internationalisation (FR / AR), du sens d'écriture (LTR / RTL), du mode sombre (Dark mode) et du responsive.
   * Redirection automatique vers la liste des administrateurs après suppression avec toast de succès.
   * Mise à jour de l'état d'intégration dans la fiche diagnostic de l'administrateur : les badges pour les actions **Modifier** et **Supprimer le compte** affichent maintenant le statut **Disponible** (badge vert `admin.endpoint_available`).

### Fichiers Modifiés (Backend & Frontend)
* [IGestionAdministrateur.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/IGestionAdministrateur.cs)
* [GestionAdministrateur.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionAdministrateur.cs)
* [AdministrateurController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/AdministrateurController.cs)
* [administrateur.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/administrateur.service.ts)
* [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/app.routes.ts)
* [administrateur-create.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateur-create.component.ts)
* [administrateur-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/administrateurs/administrateur-detail.component.ts)

### Résultats des builds
* **Backend .NET (AdminWebApi)** : Compilé avec succès (0 erreurs).
* **Frontend Angular (portail-administration)** : Compilé avec succès (0 erreurs).

### Optimisations & Formulaire d'édition (Correctifs du formulaire et validation)
* **Garantie de visibilité immédiate (Zoneless CD)** : Résolution de l'invisibilité des labels/champs au chargement via l'utilisation de `ChangeDetectorRef.markForCheck()` suite au `patchValue()` asynchrone dans le subscribe. Les valeurs sont maintenant visibles à l'écran dès l'affichage sans nécessiter de clic ou de focus.
* **Séparation des états de chargement (Loading vs Submitting)** : Introduction d'un signal `loading` pour différencier le chargement initial des données de la soumission du formulaire. L'affichage d'un conteneur de chargement asynchrone `@if (loading())` masque le formulaire vide et évite d'exposer un bouton de sauvegarde en mode "spinner" pendant le chargement.
* **Correction CSS et suppression de la zone vide** : Remplacement de `min-h-screen` par `min-h-0` sur le conteneur externe du formulaire. La hauteur s'adapte désormais au contenu réel, prévenant le scroll inutile ou le masquage des boutons en bas d'écran.
* **Bouton d'enregistrement toujours disponible** : Le bouton *"Enregistrer les modifications"* est rendu visible immédiatement dès que le chargement se termine, sans dépendre d'états d'affichage conditionnels incorrects.
* **Champs Roles et Statut** : Intégration complète des champs Roles et Statut dans le formulaire de modification, pré-cochés et pré-sélectionnés avec les valeurs réelles de l'administrateur.
* **Gestion du mot de passe** : Les mots de passe et leurs conteneurs sont entièrement exclus du DOM via `@if (!isEditMode())`, libérant tout l'espace vertical associé.
* **Nettoyage des Debugs** : Suppression complète des indicateurs temporaires du template et des journaux console.log du module d'édition.
* **Alignement et Validation des Rôles (Backend & Frontend)** :
  * Résolution de l'erreur HTTP 400 lors de la modification des administrateurs ayant le rôle de supervision.
  * Alignement de la valeur du rôle de Supervision SIC sur `"7"` à la fois sur le backend et sur le frontend (au lieu de `"6"`).
  * Centralisation des rôles admis dans un `AllowedAdminRoles` HashSet dans `AdministrateurController.cs` utilisé en création comme en mise à jour (évitant les validations asymétriques).
  * Support rétrocompatible pour les rôles historiques présents dans la base de données (`"6"`, `"ROLE_SUPER_ADMIN"`) pour éviter tout blocage ou rejet de modification sur les agents existants.
  * Liaison et affichage unifié de la table pour les deux rôles de supervision (`"6"` et `"7"`) sous le libellé "Supervision SIC" dans l'interface d'administration.
* **Suppression de la carte diagnostic "Informations système"** :
  * Retrait complet de la section "Informations système" et de la grille d'état d'intégration des endpoints dans le détail de l'administrateur.
  * Suppression de la méthode inutilisée `showUnconnectedAlert()` dans le composant.
  * Purgé de l'ensemble des clés de traduction orphelines associées (`system_info`, `action_unconnected`, `source_db`, `id_tech`, `endpoint_to_connect`, `endpoint_available`) dans les fichiers `fr.json` et `ar.json`.

## 11. Suivi des notifications (Messagerie agent-citoyen - Section 3.2.6)

Implémentation complète du socle backend et de l'interface d'administration dynamique pour le pilotage et le suivi des notifications métier (Messagerie agent/citoyen) conformément aux spécifications 3.2.6 :

1. **Socle Backend (Phase 1)** :
   * Création des collections MongoDB `communication_threads` et `communication_messages` séparées des alertes système existantes.
   * Création des index de recherche optimisés.
   * Création de `ICommunicationService` et `CommunicationService` pour gérer les opérations métier (validation des cibles, immutabilité des messages après lecture, restrictions de réponse sur fils clos, bridge vers la collection `notifications` et SMTP alertes).
   * Mise en place des contrôleurs sécurisés `AdminNotificationsController` et `CitizenCommunicationController`.
   * Intégration de la couverture de test complète (17 tests passés).

2. **Interface Admin dynamique (Phase 2)** :
   * Renommage complet de "Gestion des notifications" par "Suivi des notifications" (dans le menu sidebar, titre de page, i18n FR/AR).
   * Création du service Angular `CommunicationService` et des types fortement typés.
   * Intégration d'un panneau de recherche multi-critères responsive (Sujet, Citoyen, Référence, Type, Statut, Dates) branché sur l'API de recherche paginée côté serveur.
   * Conception d'un tableau dynamique avec badges de type (Information, Demande de document, Paiement) et statuts colorés (SENT, READ, RESPONDED, CLOSED).
   * Intégration d'un p-dialog pour la création de notifications avec recherche et sélection dynamique des demandes de branchement de l'usager, affichage d'une fiche d'identité résumée, et sélection du type de message.
   * Intégration de la modification des sujets/messages avant lecture par l'usager.
   * Mise en place de la consultation détaillée avec timeline chronologique séparant les bulles de messages ONAS (à droite) et Citoyens (à gauche).
   * Gestion du téléchargement sécurisé des pièces jointes à la demande via un stream de Blob (sans exposition d'URL physique).
   * Possibilité de répondre et de clôturer l'échange en interdisant toute interaction future de l'usager.
   * Ajout d'une statistique en temps réel "Réponses en attente" (statut RESPONDED).

### Fichiers Modifiés & Créés
* [MongoRepository.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/MongoRepository.cs) (Modifié)
* [Startup.cs (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs) (Modifié)
* [Startup.cs (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Startup.cs) (Modifié)
* [ICommunicationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Communication/ICommunicationService.cs) (Créé)
* [CommunicationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Communication/CommunicationService.cs) (Créé)
* [AdminNotificationsController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/Communication/AdminNotificationsController.cs) (Créé)
* [CitizenCommunicationController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/Communication/CitizenCommunicationController.cs) (Créé)
* [CommunicationServiceTests.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/CommunicationServiceTests.cs) (Créé)
* [communication.model.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/models/communication.model.ts) (Créé)
* [communication.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/communication.service.ts) (Créé)
* [notifications.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts) (Modifié)
* [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) (Modifié)
* [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json) (Modifié)

### Résultats des builds & Validation
* **Backend .NET** : Compilé avec succès (0 erreurs).
* **Unit Tests** : 17/17 tests passés avec succès.
* **Frontend Angular** : Compilé avec succès (0 erreurs).

### État de la Phase 2
"Phase 2 terminée - prêt pour Phase 3 Portail Citoyen"

## 12. Polissage UI/UX "Suivi des notifications" (Phase 2.1)

Polissage complet de l'interface d'administration pour harmoniser le module "Suivi des notifications" avec le reste de l'application (notamment la page de gestion des administrateurs) :

1. **Harmonisation des inputs et selects** :
   * Déclaration des classes de style `.onas-search-input-wrapper` et `.onas-search-input` directement au sein du composant.
   * Calibrage de la hauteur des champs à `42px`, harmonisation des bordures, arrondis, ombres et paddings.
   * Alignement central des icônes intégrées à gauche du champ en LTR et à droite en RTL.

2. **DatePicker PrimeNG** :
   * Remplacement des inputs date natifs par `<p-datepicker>` de PrimeNG 21 pour "Date début" et "Date fin".
   * Liaison avec les formats attendus (`dd/mm/yy` et placeholder `jj/mm/aaaa`), affichage de l'icône calendrier et gestion de la hauteur standardisée.

3. **Grille de recherche responsive** :
   * Refonte de la grille de recherche en 4 colonnes sur desktop (`grid-cols-1 md:grid-cols-2 xl:grid-cols-4`) pour équilibrer la mise en page sans largeur fixe.
   * Disposition : Ligne 1 (Sujet, Citoyen, Référence, Type) et Ligne 2 (Statut, Date début, Date fin).

4. **Amélioration du Dialogue de création** :
   * Réduction de la taille et suppression de la mise en majuscule systématique pour les titres de section (ex. "1. Cible", "2. Type", "3. Message") avec badges circulaires discrets.
   * Intégration de l'autocomplete `<p-autoComplete>` de PrimeNG pour la recherche fluide de demandes de branchement par numéro, nom ou email.
   * Ajout d'une mini-carte de résumé affichant les détails de la demande sélectionnée (numéro, citoyen, email, téléphone, statut) avec possibilité de réinitialiser le choix.
   * Réduction des paddings et espaces pour limiter le scroll inutile.
   * Ajout d'une bordure supérieure sur le footer sticky contenant les boutons d'action.

### État de la Phase 2.1
"Phase 2.1 terminée - UI/UX polie et harmonisée"

## 13. Portail Citoyen : Consultation et réponse aux communications (Phase 3)

Mise en œuvre complète de l'espace citoyen pour la consultation des messages, téléchargement des pièces jointes, et envoi des réponses :

1. **Intégration du pont de notifications** :
   * Mise à jour du modèle helper `getNotificationAction` dans [`branchement-notification.model.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/models/branchement-notification.model.ts) pour intercepter les notifications de type `COMMUNICATION_RECEIVED` / `OPEN_COMMUNICATION`.
   * Redirection automatique vers `/communications/{threadId}` lors du clic sur l'action "Consulter le message" (aussi bien depuis la liste principale que depuis le menu déroulant de la cloche de notification).

2. **Routage et Architecture** :
   * Création de la route dédiée `/communications/:id` dans [`app.routes.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.routes.ts) sécurisée par `authGuard`.
   * Structuration propre du module : [`communication.models.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/communications/models/communication.models.ts), [`communication.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/communications/services/communication.service.ts) et [`communication-thread.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/communications/pages/communication-thread/communication-thread.component.ts).

3. **Service Angular Citoyen** :
   * Implémentation des méthodes `getThread(id)`, `reply(id, message, files)` et `downloadAttachment(threadId, attachmentId)` via `BaseApiService`.
   * Envoi de formulaires `multipart/form-data` pour l'upload de justificatifs associés à la réponse.

4. **Interface de discussion & Timeline** :
   * Affichage de l'en-tête de conversation (sujet, référence du dossier, type, statut de l'échange).
   * Rendu adaptatif des messages avec alignements logiques (gauche pour l'agent ONAS avec bordure bleue, droite pour le citoyen avec bulle ONAS primaire).
   * Gestion complète du multi-lingue (FR/AR) avec inversion automatique de la direction (`dir="rtl"` / logical css properties) et formats de dates localisés.

5. **Sécurité et Permissions (Ownership)** :
   * Authentification et contrôle basés strictement sur le jeton JWT (aucun login envoyé en paramètre par le client).
   * Restriction d'accès sécurisée : l'accès d'un citoyen à un thread qui ne lui appartient pas retourne une erreur 403/404 propre gérée par le backend.
   * La première ouverture passe automatiquement l'état du thread de `SENT` à `READ` (backend-controlled via GET thread), bloquant immédiatement toute modification ultérieure par l'agent.

6. **Téléchargement et Aperçu Sécurisés** :
   * Téléchargement de fichiers via flux Blob sécurisé (aucun chemin physique exposé).
   * Intégration d'un dialogue d'aperçu d'images (PNG, JPG, JPEG) et PDF à l'aide d'un iframe et de `DomSanitizer` pour éviter de perdre la session d'authentification.

7. **Validation des Fichiers & Clôture** :
   * Validation côté client des types de fichiers (PDF, PNG, JPG, JPEG) et de la taille maximale (5 Mo).
   * Désactivation complète du formulaire de réponse (champs texte, boutons et upload) si le statut de l'échange est marqué `CLOSED` par l'administration.

### État de la Phase 3
"Phase 3 terminée - prêt pour Phase 4 intégrations métier"

## 14. Intégrations métier Communications / Notifications (Phase 4)

Intégration de la messagerie dans les vrais parcours métier de l'application et activation des options de paiement ClickToPay :

1. **Extraction du Dialogue de Création Réutilisable (Angular)** :
   * Création de [`communication-create-dialog.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/components/communication-create-dialog.component.ts) regroupant toute la logique d'autocomplete, sélection de dossier et préremplissage de cible.
   * Remplacement de la boîte de dialogue en ligne dans [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts) par le nouveau composant réutilisable.

2. **Intégration dans la Fiche de Synthèse Branchement (Angular Admin)** :
   * Ajout du bouton *"Notifier l'usager"* (avec icône pi-bell) dans la carte des actions disponibles de la fiche de synthèse [`branchement-detail.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts).
   * Affichage conditionné à l'existence d'un demandeur identifié (`demande()?.demandeur`), quel que soit le statut de la demande.
   * Clic sur le bouton ouvre le dialogue avec les paramètres de la demande pré-remplis et verrouillés en mode résumé.

3. **Activation du Type PAYMENT et Liaison Devis (Angular & Backend)** :
   * Activation de la carte **PAYMENT** dans le dialogue de création pour les demandes de branchement.
   * Ajout de l'endpoint admin `getQuotes` permettant de charger les devis disponibles pour la demande de branchement via le service existant.
   * Intégration de la sélection du devis à régler dans le dialogue de création d'une communication.

4. **Intégration du Paiement Citoyen (Angular Citoyen)** :
   * Remplacement de l'encart de paiement par une carte détaillée dans la timeline [`communication-thread.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/communications/pages/communication-thread/communication-thread.component.ts) si le thread est de type `PAYMENT`.
   * Chargement asynchrone des détails du devis via `PaiementDevisService.getQuoteContext` pour afficher le montant et le libellé du devis.
   * Redirection vers la page de paiement existante `/branchement/paiement/{demandeId}` via le bouton *"Payer le devis"*.

5. **Synchronisation du Statut de Paiement & Clôture (Backend)** :
   * Modification de `ProcessSmtCallbackAsync` dans [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) pour synchroniser le statut de paiement dans le fil `communication_threads`.
   * Si le paiement réussit : statut du thread passe à `CLOSED`, `paymentState = "PAID"`, et injection d'un message système informant l'usager de la validation du paiement et de la clôture automatique.
   * Si le paiement échoue : `paymentState = "FAILED"`.

6. **Notification Instantanée de Réponse Agent (Backend)** :
   * Mise à jour de `ReplyByAdminAsync` dans [`CommunicationService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Communication/CommunicationService.cs).
   * L'envoi d'une réponse par un agent crée/met à jour une notification citoyen de type `COMMUNICATION_RECEIVED` de manière idempotente (pour éviter les doublons/spam) et déclenche une alerte e-mail.

### Résultats des builds
* **Backend .NET (GestionMetier & PortailWebApi)** : Compilé avec succès (0 erreurs).
* **Portail Admin Frontend (Angular 21)** : Compilé avec succès (0 erreurs).
* **Portail Citoyen Frontend (Angular 21)** : Compilé avec succès (0 erreurs).

## 15. Modernisation UI/UX de la Conversation Admin (Phase 4.1)

Refonte complète de l'ancienne timeline de dialogue sous forme de messagerie moderne et interactive pour l'administration :
- **Renommage du dialogue** : Remplacement de "Fil d'échange" par "Conversation avec le citoyen" (FR) et "المحادثة مع المواطن" (AR), y compris les messages d'état de grille vide.
- **Header compact** : Métadonnées (référence dossier, nom citoyen, sujet intégré, créateur, date) regroupées de manière épurée et affichage des badges (type et statut). Bouton "Clôturer l'échange" repositionné en haut à droite comme action secondaire.
- **Conversation moderne** : Zone centrale flexible (`flex-1`) et défilante (`overflow-y-auto`) occupant la majeure partie de l'espace.
- **Messages agent/citoyen** : Alignement cohérent (Agent à droite, Citoyen à gauche) avec couleurs distinctes (Agent : bleu ONAS léger `bg-onas-primary/5` ; Citoyen : neutre).
- **Groupement des messages** : L'avatar (icône) et le nom de l'expéditeur ne s'affichent que sur le premier message d'une série successive du même émetteur.
- **Pièces jointes intégrées** : Les fichiers s'affichent sous forme de cards sous le message. Les formats prévisualisables (PDF, PNG, JPG, JPEG) disposent d'un bouton "Consulter" ouvrant le document via un Object URL Blob dans un nouvel onglet sans exposer l'URL API brute.
- **Composer sticky** : Zone de saisie fixée en bas, comportant un textarea auto-grow, un compteur de caractères (limitation 2000 caractères) et une note sur la limitation d'envoi de documents par l'agent.
- **Scroll automatique** : Défilement automatique vers le bas à l'ouverture de la conversation et après chaque envoi réussi.
- **Closed state** : Masquage automatique du composer et affichage d'un bandeau informatif "Conversation clôturée" lorsque le statut est `CLOSED`.
- **RTL & Dark Mode** : Prise en charge de la direction RTL pour l'arabe tout en gardant l'alignement des bulles logique (Agent/Citoyen), et utilisation des variables CSS existantes pour s'adapter au mode sombre.
- **Résultats des builds** : Compilé avec succès (0 erreurs).

## 16. Correction i18n/RTL Communications Admin (Phase 4.2)

Audit complet et suppression totale de tous les textes français hardcodés dans les interfaces de messagerie administrative :
- **Traduction arabe complète** : Suppression de tous les textes résiduels en français. Aucun texte français fonctionnel ne subsiste lorsque la langue arabe est active.
- **Dropdowns dynamiques** : Remplacement du label hardcodé "Tous" par la clé i18n `communications.search.all` ("Tous" en FR / "الكل" en AR) dans les dropdowns de filtre de statut et de type, assurant un changement de langue dynamique instantané sans rafraîchissement de page.
- **Date pickers localisés** : Traduction des libellés "Date début" et "Date fin" (`communications.search.startDate` et `communications.search.endDate`) ainsi que du placeholder formaté ("jj/mm/aaaa" en FR / "يوم/شهر/سنة" en AR), avec un affichage et un alignement RTL impeccables sous l'orientation arabe.
- **Types et Statuts traduits** : Centralisation complète des types (Information, Demande de document, Paiement) et des statuts (Brouillon, Envoyée, Lue, Répondue, Clôturée) avec des mappings i18n dynamiques pour éliminer les valeurs brutes ou non traduites.
- **Bandeaux fermés et notes traduits** : Traduction de la note informative de limitation du composer ("* يُسمح بالرسائل النصية فقط للإدارة...") et du bandeau de discussion clôturée ("المحادثة مغلقة - تم إغلاق هذه المحادثة ولا يمكن إرسال أي رد جديد.").
- **Toasts dynamiques** : Toutes les alertes Toaster de succès et d'erreur (modification, chargement, envoi, téléchargement, fermeture, aperçu) utilisent désormais le `TranslateService` pour traduire dynamiquement à la fois le résumé ("نجاح" / "خطأ") et les détails de l'erreur en fonction de la locale active.
- **RTL & LTR Directionnels** : Alignement de conversation et messages forcé logiquement en LTR pour le positionnement relatif (bulle Agent à droite, bulle Citoyen à gauche), tandis que les textes de messages s'orientent d'eux-mêmes via `dir="auto"`. Les références techniques comme les dates et les codes (ex: BR-202608-0002) restent en direction LTR.
- **Résultats des builds** : Compilé avec succès avec 0 erreurs et 0 warnings.

## 17. Gestion des citoyens - Fiche détail et actions compte citoyen (V2)

Implémentation complète de la fiche de détail et de la gestion des actions pour les citoyens conformément au cahier de spécifications V2 :
- **Route de détail** : Ajout de la route `/citoyens/:id` sécurisée et dynamique dans `app.routes.ts`.
- **Intégration d'un pont sécurisé (Backend)** :
  - Création de l'endpoint `GET /api/utilisateur/getuserbyid/{id}` retournant un DTO épuré (`CitizenDetailDto`) pour éviter d'exposer des données sensibles telles que les mots de passe, clés, ou hashs.
  - **Fix résolution détail citoyen par IdBase SIC** : Correction de l'endpoint pour résoudre dynamiquement l'utilisateur à partir des 3 identifiants historiques : MongoDB ObjectId, `IdBase` (SIC) et `Login` (E-mail).
  - Création de l'endpoint `POST /api/utilisateur/changerstatut` prenant en charge la validation, le blocage et le déblocage des comptes de manière générique.
  - Traçabilité et journalisation : Utilisation de `GestionAdminTrace<Utilisateur>` pour enregistrer précisément les actions `CITIZEN_VALIDATED`, `CITIZEN_BLOCKED`, et `CITIZEN_UNBLOCKED` en base MongoDB avec l'administrateur, le citoyen, l'ancien état, le nouvel état, et la date UTC.
  - Mise à jour de `validation` et `reinitialiserpsw` pour journaliser respectivement les actions `CITIZEN_VALIDATED` et `CITIZEN_PASSWORD_RESET_REQUESTED`.
  - **Fix reset mot de passe citoyen retour réel SMTP / EmailSent** : Intégration d'une tentative réelle d'envoi d'e-mail par SMTP avec credentials et SSL lors du reset. L'API retourne désormais un DTO `PasswordResetResultDto` contenant `success`, `passwordReset`, et `emailSent`. Le destinataire est déterminé dynamiquement (`Mail` s'il est valide, sinon `Login`). En cas d'échec SMTP, l'administrateur reçoit une alerte "warning" spécifique sans divulguer de détails techniques, et le nouveau mot de passe reste modifié en base.
- **Authentification citoyenne** :
  - Mise à jour de l'API de connexion citoyenne (`UtilisateurController.cs`) pour différencier l'état en attente (`Statut = "0"`) et bloqué (`Statut = "3"`).
  - Mise à jour du frontend citoyen (`login.ts`) et de l'i18n (`fr.json`/`ar.json`) pour afficher un message spécifique en cas de compte bloqué ("Votre compte est bloqué. Veuillez contacter l'administration ONAS.") différent du message de compte non validé.
- **Fiche détail citoyen (Angular Admin)** :
  - Création du composant `citoyen-detail.component.ts` utilisant le même Design System (grille d'information, breadcrumb, page header, boutons retour, spacings) que `administrateur-detail.component.ts`.
  - Intégration des boutons d'actions contextuels et sécurisés par des dialogues de confirmation (`ConfirmationService`).
  - Refresh automatique de l'interface après succès de l'action en rechargeant le modèle depuis le serveur.
- **Tableau de liste** :
  - Remplacement des actions en ligne par un bouton unique d'icône `pi-eye` ("Voir le détail") renvoyant vers la fiche de détail, épurant la grille.
  - Support de l'état bloqué (`"3"`) avec un badge rouge.
- **Builds** :
  - Compilation sans erreur du backend admin (`dotnet build rest-api-admin`) et du backend citoyen (`dotnet build rest-api-citoyen`).
  - Compilation sans erreur du frontend d'administration (`npm run build`).

## 18. Correction destinataire email reset mot de passe citoyen

- **Reset MDP citoyen : destinataire email = Login SIC, Mail non utilisé lorsque null.**
- **Priorisation de Login sur Mail** : Modification de la route `POST /api/utilisateur/reinitialiserpsw` de `UtilisateurController` pour utiliser en priorité `user.Login` comme adresse de destination de l'e-mail (SIC / portail citoyen), et non `user.Mail`.
- **Mécanisme de Fallback** :
  1. Utilisation du champ `Login` si son format est un e-mail valide.
  2. Fallback sur le champ `Mail` si son format est un e-mail valide.
  3. Sinon, aucun e-mail n'est envoyé et `EmailSent = false`.
- **Validation et Journalisation** : Ajout d'une vérification du format de l'e-mail de connexion. En cas d'invalidité ou d'absence du `Login`, un avertissement est loggué (`Impossible d'envoyer l'email de réinitialisation : Login invalide. IdBase={IdBase}`) et `EmailSent = false`.
- **Sécurité et conformité** :
  - Le mot de passe temporaire en clair n'est jamais consigné dans les logs, ni retourné dans la réponse API (qui renvoie uniquement un `PasswordResetResultDto` épuré).
  - La valeur réelle de l'état d'envoi (`emailSent`) est retournée au frontend.

## 19. Reset mot de passe citoyen - Template email ONAS

- **Réutilisation de l'infrastructure existante** : Câblage de l'envoi de mail sur le dossier de templates existant (`AdminWebApi/MailTemplates`) et réutilisation de la logique de chargement et de remplacement des variables existante dans le projet.
- **Suppression du HTML inline** : Retrait complet de la construction inline du corps HTML/texte dans la classe métier / le contrôleur.
- **Template institutionnel ONAS** : Création des templates `citizen-password-reset-fr.html` et `citizen-password-reset-ar.html` reprenant la charte graphique de l'ONAS (dégradés bleu/vert, logo, arrondis de cartes, paddings généreux, responsive design compatible Outlook/Gmail).
- **Remplacement de placeholders** : Utilisation de simples `.Replace()` pour injecter `{{LOGIN}}`, `{{TEMPORARY_PASSWORD}}`, `{{CITIZEN_NAME}}`, `{{SUPPORT_EMAIL}}`, `{{PORTAL_URL}}`, `{{CURRENT_YEAR}}` et `{{LOGO_URL}}`.
- **Salutation conditionnelle** : Le nom du citoyen est validé pour éviter d'afficher "Bonjour null". En cas d'absence, le template s'adapte proprement en affichant "Bonjour," ou "مرحباً،".
- **Destinataire & Statut** : Maintien du destinataire `Login` avec fallback sur `Mail` et retour précis de `emailSent` au frontend.
- **Outlook/Gmail tested** : Structure HTML basée sur des tableaux avec styles CSS en ligne compatible avec les clients de messagerie de bureau et web.
- **Build & Compilation** : Vérifié avec succès avec `dotnet build` (0 erreur).

## 20. Reset Password / Gestion citoyens Polish

- **Support multilingue FR/AR automatique** : Intégration de la sélection automatique du template de réinitialisation de mot de passe (`citizen-password-reset-fr.html` et `citizen-password-reset-ar.html`) en fonction du header standard `Accept-Language` de la requête HTTP (fallback par défaut en français `"fr"`).
- **RTL & LTR sécurisé pour l'e-mail arabe** : Le corps du template arabe utilise la direction `dir="rtl"` et l'alignement à droite. Les données techniques sensibles (`{{LOGIN}}` et `{{TEMPORARY_PASSWORD}}`) sont explicitement enveloppées dans des conteneurs `dir="ltr"` pour forcer un affichage correct et lisible sur tous les clients mails (dont Outlook) sans risquer d'inverser les caractères.
- **Harmonisation des couleurs des popups de confirmation** :
  - **Réinitialisation du mot de passe** : Remplacement de la couleur de confirmation `'danger'` (rouge) par `'primary'` (bleu) dans `citoyen-detail.component.ts` et `administrateur-detail.component.ts` pour être en accord avec l'action métier et le design system (le reset n'est pas une action destructrice).
  - **Bloquer** : Maintien de `'danger'` (rouge) pour exprimer le blocage.
  - **Débloquer** : Maintien de `'success'` (vert) pour exprimer le déblocage réussi.
  - **Valider compte** : Maintien de `'success'` (vert) pour la validation de compte.
- **Audit global des popups** : Vérification des autres composants d'administration et de demandes de branchements (rejet en rouge, demande de complément en orange/avertissement, transfert en bleu/primaire, clôture de thread en rouge/danger), garantissant une cohérence visuelle parfaite.
- **Builds & Compilation** :
  - Backend compile sans erreur (`dotnet build` OK).
  - Frontend Angular compile sans erreur (`npm run build` OK).

## 21. Fix i18n Suivi notifications - bouton Rechercher [object Object]

- **Correction de la clé de traduction en conflit** : Dans `fr.json` et `ar.json`, le mot-clé `"search"` était déclaré à la fois en tant que chaîne de caractères (par ex., `"search": "Rechercher"`) et en tant qu'objet imbriqué contenant des filtres de date (`"search": { "startDate": "...", ... }`). En raison de ce doublon, l'objet écrasait la chaîne de caractères, générant l'affichage de `[object Object]` sur le bouton de recherche.
- **Résolution avec clés feuilles dédiées** :
  - Déplacement de la traduction du bouton Rechercher à `"communications.search.search"` (FR : `"Rechercher"`, AR : `"بحث"`).
  - Déplacement de la traduction du bouton Réinitialiser à `"communications.search.reset"` (FR : `"Réinitialiser"`, AR : `"إعادة تعيين"`).
- **Nettoyage et Harmonisation** :
  - Nettoyage des clés doublons à la racine de la section `"communications"` dans `fr.json` et `ar.json`.
  - Mise à jour du template Angular inline de `notifications.component.ts` pour référencer ces nouvelles clés feuilles (`communications.search.search` et `communications.search.reset`).
  - Audit global des autres liaisons de traduction dans le module, confirmant l'absence d'autres objets JSON complets affichés comme texte (les sélections dynamiques de type/statut utilisent déjà des clés feuilles telles que `communications.type.TEXT` et `communications.status.SENT`).
- **Builds & Compilation** :
  - Frontend Angular compile avec succès (`npm run build` OK) sans aucune erreur.
## V6.1 Document Management Foundation
Date: 2026-08-24

### Changes
*   **MongoDB Repository**: Added `documents` and `document_audits` collections and index registration inside `MongoRepository.cs` (shared by both backends).
*   **Startup & Configuration**: Registered `DocumentStorageSettings` options bound to `DocumentStorage` config section. Added scoped registrations for `IDocumentStorage` (`LocalDocumentStorage`) and `IDocumentService` (`DocumentService`) on both PortailWebApi and AdminWebApi Startup projects.
*   **Configurations**: Added `DocumentStorage` configurations to `appsettings.json` and `appsettings.Development.json` for both Citizen and Admin backends, setting up dedicated storage roots (e.g. `C:\\ARABSOFT\\document_storage_onas`) away from legacy paths.
*   **Fix in tests**: Patched the existing `Reply_Admin_Success` test in `CommunicationServiceTests.cs` which had a failing database mock setup on the recently added `notifications` and `utilisateurs` lookups.

### Created Files
*   **Shared Models**:
    *   [`Document.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/Document.cs)
    *   [`DocumentEnums.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentEnums.cs)
    *   [`DocumentAudit.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentAudit.cs)
    *   [`DocumentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentDtos.cs)
    *   [`DocumentStorageSettings.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentStorageSettings.cs)
    *   [`DocumentPermissions.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentPermissions.cs)
*   **Citizen Backend**:
    *   [`IDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/IDocumentStorage.cs)
    *   [`IDocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/IDocumentService.cs)
    *   [`LocalDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/LocalDocumentStorage.cs)
    *   [`DocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/DocumentService.cs)
    *   [`DocumentServiceTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/DocumentServiceTests.cs)
*   **Admin Backend**:
    *   [`IDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/IDocumentStorage.cs)
    *   [`IDocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/IDocumentService.cs)
    *   [`LocalDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/LocalDocumentStorage.cs)
    *   [`DocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/DocumentService.cs)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`, `103 Warnings`)
*   **Admin API Build**: SUCCESS (`0 Errors`, `87 Warnings`)

### Test Results
*   **Existing Tests**: PASS (20 tests)
*   **V6.1 Tests**: PASS (4 tests)
*   **Total Tests**: PASS (24 tests total, 0 failed, 0 skipped)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.1 COMPLETED**

### V6.1 Storage Configuration Correction

*   **DocumentStorage.RootPath**: `C:\ARABSOFT\flux_onas`
*   **Reason**: Reuse the existing centralized ONAS physical storage root.
*   **Files moved**: NO
*   **Existing documents migrated**: NO
*   **Existing workflows modified**: NO
*   **Regression**: NO

## V6.2  Existing Documents Read Model / Aggregation
Date: 2026-08-24

### Goal
Unified read-only access to existing ONAS documents.

### Sources
*   `branchements` (MongoDB collection)
*   `communicationThreads` & `communicationMessages` (MongoDB collections)
*   `paymentTransactions` (MongoDB collection)

### Storage
*   `C:\ARABSOFT\flux_onas`

### Changes
*   **Abstraction**: Created `ILegacyDocumentSource` to query historical documents and convert them to the unified read model.
*   **Implementation**: Implemented `LegacyDocumentSource.cs` (querying Branchement, Communication, and Payment documents, with physical file existence checks).
*   **Deduplication & Pagination**: Implemented `SearchUnifiedAsync` in `DocumentService` that merges central and legacy documents, filters duplicates (prioritizing central ones), sorts by date, and paginates server-side.
*   **DI Registrations**: Registered `ILegacyDocumentSource` as scoped in `Startup.cs` of both projects.

### Created Files
*   [`DocumentReadDto.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentReadDto.cs) (Shared)
*   [`ILegacyDocumentSource.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/ILegacyDocumentSource.cs)
*   [`ILegacyDocumentSource.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/ILegacyDocumentSource.cs)
*   [`LegacyDocumentSource.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/LegacyDocumentSource.cs)
*   [`LegacyDocumentSource.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/LegacyDocumentSource.cs)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`)
*   **Admin API Build**: SUCCESS (`0 Errors`)

### Test Results
*   **Previous Tests**: PASS (21 tests)
*   **V6.2 Tests**: PASS (5 tests)
*   **Total Tests**: PASS (26 tests total, 0 failed)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.2 COMPLETED**

## V6.3  Admin Document API
Date: 2026-08-24

### Endpoints
*   `GET /api/admin/documents` (unified search and pagination)
*   `GET /api/admin/documents/{id}` (document detail)
*   `GET /api/admin/documents/{id}/preview` (inline preview for PDF/images)
*   `GET /api/admin/documents/{id}/download` (file download)

### Security
*   **JWT Admin**: Required (`[Authorize]` on the controller class).
*   **Anonymous access**: Blocked (`401 Unauthorized`).
*   **Physical path exposed**: NO. Server directories are completely hidden from all responses.
*   **Path traversal**: PROTECTED. Rejects inputs targeting files outside `C:\ARABSOFT\flux_onas`.

### Changes
*   **Controller**: Created `AdminDocumentsController.cs` in the Portail Administration backend to expose endpoints.
*   **Service**: Implemented `GetUnifiedByIdAsync` and `GetUnifiedFileAsync` in `DocumentService` to parse legacy formats (`LEGACY|{Module}|{EntityId}|{Code}`) and object IDs, fetch streams from storage, and audit download/view events.
*   **Audit**: Download and preview events automatically log records inside `document_audits` collection without changing legacy documents.

### Created Files
*   [`AdminDocumentsController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/AdminDocumentsController.cs) (Admin)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`)
*   **Admin API Build**: SUCCESS (`0 Errors`)

### Test Results
*   **Previous Tests**: PASS (26 tests)
*   **V6.3 Tests**: PASS (5 tests)
*   **Total Tests**: PASS (31 tests total, 0 failed)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.3 COMPLETED**

## V6.4  Portail Administration Gestion des pièces jointes
Date: 2026-08-24

### Frontend Integration
*   **Real API integration**: Completed. Removed local hardcoded mock documents and wired up table to real backend endpoints.
*   **Server-side Search & Pagination**: Configured lazy loading on PrimeNG table. Searches are debounced (400ms) server-side and paginated dynamically.
*   **Filters**: Connected filters for Module (Dropdown) and upload Dates (From/To) to backend query criteria.
*   **Detail Dialog**: Shows full metadata including original file name, size, type, module, citizen login, dossier number, source (central/legacy), and technical ID.
*   **Preview**: Shows inline preview for PDF and Images (PNG, JPG, JPEG) inside a modal popup. Uses safe URL sanitization and properly revokes object URL on close.
*   **Download**: Triggers browser file download using standard Blob response.
*   **FILE_MISSING handling**: Disables preview and download buttons, displaying the "Fichier manquant" badge for records whose physical files are missing.
*   **i18n & Theme**: Complete translations added for both FR and AR, supporting LTR/RTL layouts and dark mode.
*   **Destructive actions**: Visual delete/archive buttons were removed to comply with V6.4 limits (destructive workflows postponed to future checkpoints).

### Created Files
*   [`document-admin.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/document-admin.service.ts) (Admin Angular Service)

### Modified Files
*   [`pieces-jointes.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/pieces-jointes/pieces-jointes.component.ts) (Admin Angular Component)
*   [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) (French Translations)
*   [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json) (Arabic Translations)

### Build Results
*   **Admin Angular Build**: SUCCESS (`0 Errors`)
*   **Admin Backend Build**: SUCCESS (`0 Errors`)

### Non-Regression status
*   **Branchement**: OK
*   **Communication**: OK
*   **Paiement**: OK
*   **Pieces Jointes UI**: OK (Mock replaced with live server-side paging/filtering)

**Checkpoint V6.4 COMPLETED**

## V6.5  Document Administration / Integrity / Audit
Date: 2026-08-24

### Backend API & Integrity Scan
*   **Destructive actions (Central Only)**: Implemented Archive (`POST /api/admin/documents/{id}/archive`), Restore (`POST /api/admin/documents/{id}/restore`), and Soft Delete (`POST /api/admin/documents/{id}/soft-delete`). Rejects legacy documents (`LEGACY|...`) with 409 Conflict. Physical files are not deleted.
*   **Audit logs**: Paginated audit log endpoint (`GET /api/admin/documents/{id}/audit`). Actions logged: `VIEW`, `DOWNLOAD`, `ARCHIVE`, `RESTORE`, `SOFT_DELETE`, `INTEGRITY_CHECK`.
*   **On-demand Integrity Check**: Endpoint `POST /api/admin/documents/{id}/integrity-check` checks metadata, existence, size, path traversal, and SHA-256 for central documents.
*   **Global Scan & Summary**: Endpoint `GET /api/admin/documents/integrity/summary` returns statistics (active, archived, softDeleted, missing, orphans). Endpoint `POST /api/admin/documents/integrity/scan` runs an asynchronous scan. Built concurrency lock returning 409 Conflict if scan is already running.
*   **Orphan Definition**: Verification of files in `flux_onas` against central `documents` and legacy collections (`branchements`, `communicationThreads`, `paymentTransactions`). Files are not renamed, deleted, or moved.

### Frontend Integration
*   **Global integrity panel**: Displaying summary stats and triggering scan with progress bar.
*   **Tabbed Details View**: Custom tab toggle inside details dialog displaying details or audit log list.
*   **Administrative Confirmation**: Dialog confirmations with mandatory motif/reason inputs for archive and soft delete.
*   **Status Filter**: Menu dropdown status filter in the search grid.

### Physical delete:
NOT IMPLEMENTED

### Storage:
C:\ARABSOFT\flux_onas

### Existing workflows modified:
NO

### Files moved:
NO

### Files physically deleted:
NO

### Build & Test Results
*   **Citizen Backend Build**: SUCCESS (`0 Errors`)
*   **Admin Backend Build**: SUCCESS (`0 Errors`)
*   **Angular UI Build**: SUCCESS (`0 Errors`)
*   **Total Tests**: PASS (36 tests total, 0 failed, 0 skipped)

**Checkpoint V6.5 COMPLETED**

*Next Step:* V6.6 - Central Write Integration / Progressive Migration

---

## 3.1.8 Paiement Devis Branchement - Phase 1 Foundation
Date: 2026-09-03

### Phase 1 completed:
- **Devis Mongo entity**: [`Devis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/Devis.cs) in `ObjetMetier.PaiementDevis`, inheriting from `ObjetPersistant`, containing all synchronized quote metadata, passive lifecycle fields, and normalized string identifiers without persisting Nuxeo credentials.
- **devis collection**: Added `IMongoCollection<Devis> devis => _database.GetCollection<Devis>("devis");` in [`MongoRepository.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/MongoRepository.cs).
- **indexes**: Created unique index on `SicDevisId` and optimized queries with indexes on `NumeroPrestationSic`, `BranchementId`, `ReferenceDemande`, and `CitizenLogin`.
- **Oracle V_PORT_DEVIS_BRANCHEMENT read repository**: [`GestionGmfDevisBranchement.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetierGmf/PaiementDevis/GestionGmfDevisBranchement.cs) and its DTO [`SicDevisBranchementRow.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/SicDevisBranchementRow.cs) with explicit SELECT columns and decimal mapping.
- **SIC quote type mapping**: Centralized helper [`DevisTypeMapping.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/DevisTypeMapping.cs) mapping `DEVIS TRAVAUX` -> `FULL_WORKS`, `DEVIS SURVEILLANCE` -> `TECHNICAL_SUPPORT`, and returning `UNKNOWN` for unrecognized labels.
- **Unit test suite**: 17 new unit tests in [`DevisRepositoryAndMappingTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/DevisRepositoryAndMappingTests.cs) bringing the total test suite to 53 passing tests (0 failures).

### NOT implemented:
- synchronization worker
- Nuxeo SOAP client / PDF proxy
- Citizen real Devis API
- UI integration
- 90-day rule business decisions
- SMT changes

## 3.1.8 Paiement Devis Branchement - Phase 2 SIC Devis Synchronization
Date: 2026-09-03

### Phase 2 completed:
- **Synchronization Engine Integration**: Hooked `DEVIS` module into existing `Synchronisation.cs`, `ISynchroniserEngine`, and `SynchronisationServicePortail.cs` without creating redundant background workers or timers.
- **Admin Controller & Force Sync**: Registered `DEVIS` in `_supportedModules` in `SynchronisationController.cs` and `SynchronisationServicePortail.cs`. Added `POST /api/synchronisation/forcerSynchronisation` route alias for single-module execution.
- **Dynamic Seeding**: Added `EnsureDevisTypeSynchronisationConfigured` to automatically register `DEVIS` in MongoDB `typesynchronisations` if absent (`NomObjet = "DEVIS"`, `Libelle = "Synchronisation des devis de branchement"`, `Frequence = "1"`, `Heure = "02"`, `Force = "0"`).
- **Service Orchestrator**: Implemented `GestionDevisSynchronisation.cs` and `IGestionDevisSynchronisation.cs` across both backends, handling:
  1. Reading Oracle rows via `GestionGmfDevisBranchement`.
  2. Data normalization (string trimming, preserving leading zeros on `NUM_DOS`).
  3. Preloading and grouping active `branchements` by `NumeroPrestationSic`.
  4. Resolving match outcomes (Case A: exact match; Case B: unresolved logged warning; Case C: ambiguous/multiple logged error and skipped).
  5. Idempotent MongoDB `BulkWriteAsync` using `UpdateOneModel<Devis>` with `IsUpsert = true`, setting SIC fields with `$set` and preserving local mutable state (`ValidatedByOffice`, `DateValidationOffice`) with `$setOnInsert`.
  6. Recalculated quote deactivation: automatically sets `IsActive = false` on older quotes of the SAME `TypeDevis` for the same `NumeroPrestationSic`, while leaving the opposite quote type (e.g. `TECHNICAL_SUPPORT` vs `FULL_WORKS`) fully active.
  7. History tracking via `DomaineEnum.Devis = 12` and `histosynchronisations`.
- **Unit test suite**: 10 new unit tests in [`DevisSynchronizationTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/DevisSynchronizationTests.cs) verifying scenarios A through J. Total test suite expanded to 63 passing tests (0 failures).

### NOT implemented:
- Citizen UI modifications (untouched)
- `SicQuoteMode` remains `LocalMock`
- Nuxeo SOAP client / PDF proxy (Phase 3)
- GestionPaiementDevis citizen payment logic (Phase 4/5)
- Payment transactions modifications
- SMT modifications
- Oracle writes (0 writes, strictly read-only)

## 3.1.8 Paiement Devis Branchement - Phase 3 Secure Nuxeo SOAP Client & PDF Proxy
Date: 2026-09-03

### Phase 3 completed:
- **Nuxeo Configuration**: Moved technical configuration to backend `appsettings.json` and `appsettings.Development.json` (`BaseUrl`, `Username`, `Password`, `TimeoutSeconds = 60`, `MaxDocumentSizeMb = 20`) via strongly typed `NuxeoSettings.cs` Options pattern. Credentials and internal URL are strictly hidden from Mongo and Angular frontend.
- **Secure Nuxeo SOAP Client**: Created [`INuxeoDocumentClient.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/PaiementDevis/INuxeoDocumentClient.cs) and [`NuxeoDocumentClient.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/NuxeoDocumentClient.cs) across both Citizen and Admin backends:
  - Constructs safe `ws:getDocumentBlobsPath` SOAP envelope using `XDocument` / `XElement` (safe XML escaping against injection).
  - Uses `IHttpClientFactory` typed registration with configurable timeout.
  - Safely parses SOAP XML response namespace-insensitively, extracting Base64 from `<return><blob>` or `<return>`.
  - Decodes Base64, validates non-empty payload and respects `MaxDocumentSizeMb`.
  - Verifies `%PDF-` magic header (bytes `0x25, 0x50, 0x44, 0x46, 0x2D`).
  - Implements structured logging without ever logging credentials, SOAP envelope, or raw Base64 data.
- **Citizen Authorization & PDF Retrieval**: Updated [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) to enforce strict citizen ownership:
  - Verifies authenticated citizen matches `Branchement.Usr` (Citizen A can never access Citizen B's quote PDF).
  - Queries `devis` collection enforcing `d.BranchementId == demand.Id`.
  - Streams real PDF from Nuxeo in memory without writing files to local `flux_onas` / `DocumentStorage`.
  - Preserves local mock quote fallback for non-synchronized quotes, ensuring backward compatibility.
- **Preview & Download Streaming**: [`PaiementDevisController.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/PaiementDevis/PaiementDevisController.cs) streams binary Blob with `application/pdf`, setting `inline; filename="Devis_ONAS_{Ref}.pdf"` for preview (`download=false`) and `attachment; filename="Devis_ONAS_{Ref}.pdf"` for download (`download=true`).
- **Live Nuxeo Validation**: Tested live against `http://172.16.50.15:8082` for real synchronized quotes `576724` and `576725`:
  - Returned HTTP 200, valid Base64, 29,801 decoded bytes, `%PDF-1.5` magic header.
  - Confirmed both quotes point to `/onasdomaine/workspaces/Onas/11025222/64038284/Devis/Devis.pdf` as source data from Oracle CRM.
- **Unit test suite**: 10 new unit tests in [`NuxeoDocumentClientTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/NuxeoDocumentClientTests.cs) verifying scenarios A through J. Total test suite expanded to 73 passing tests (0 failures).

### Still pending:
- Citizen real Devis provider (switching from `LocalMock` to real Mongo/Oracle quote context)
- Real UI binding in citizen frontend
- 90-day expiration rule business decision and activation
- Payment modes production activation (ClickToPay SMT)

## 3.1.8 Paiement Devis Branchement - Phase 4 Real Citizen Quote Provider + UI Binding
Date: 2026-09-03

### Phase 4 completed:
- **Provider Switch & Architecture**: Audited existing provider mechanism (`Startup.cs`, `ISicQuoteProvider`, `LocalMockSicQuoteProvider`, `GestionGmfSicQuoteProvider`). Replaced mock provider with [`MongoSicQuoteProvider.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/MongoSicQuoteProvider.cs) registered under the existing `"Oracle"` provider mode in `Startup.cs` (`SicQuoteMode = "Oracle"`). Real quote data is retrieved strictly from the MongoDB `devis` collection—zero Oracle queries from the Citizen request.
- **Request Resolution & Strict Security**: `GetQuoteContextAsync`, `SimulateFacilityAsync`, `GenerateFacilityCommitmentAsync`, `ProceedWebPaymentAsync`, and `UploadPaymentProofAsync` in [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) resolve the Branchement server-side, enforcing `demand.Usr == username` and querying `devis` where `BranchementId == demand.Id && IsActive == true`. Citizen A cannot access, preview, simulate, or pay Citizen B's quotes.
- **Real Quote Selection & Contract**: Uses `SicDevisId` (e.g. `576724`, `576725`) as the stable quote identifier. Real amounts (`977.8 TND` for `FULL_WORKS`, `97.78 TND` for `TECHNICAL_SUPPORT`) replace all fake mock values (`1250 TND`, `300 TND`).
- **Centralized 90-Day Expiration Calculation**: Created [`DevisExpirationHelper.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/DevisExpirationHelper.cs) as the single source of truth (`isExpired = now > DateExpiration`, derived from `DateDevis + 90 days` if null). Persisted `IsExpired` flag is not trusted for authorization.
- **Display vs Payment Enforcement**: Expired quotes remain visible in Citizen API and UI (with amount, date, and "Devis expiré" badge), but `Selectable` is set to `false`. Server-side validation strictly blocks facility simulation, facility commitment generation, offline proof upload, and web payment initiation on expired quotes.
- **Facility Eligibility & Real Simulation**: Facility payment is enabled exclusively for dossiers where `NomDossier` matches `"BRANCHEMENT INDIVIDUEL CLIENT SONEDE"`. Simulation uses the real quote amount from Mongo (e.g. `977.8 TND`) with existing amortization calculations intact.
- **Angular UI Binding & Empty State**: Updated [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) to display real quote data, distinct "Devis expiré" badges on unselectable cards, and a controlled empty state banner ("Aucun devis disponible pour le moment" / "لا يوجد أي تقدير متاح حالياً") when no quotes are present. Preserves existing refresh request workflow (`POST /api/paiement/devis/{demandeId}/request-refresh`).
- **Live End-to-End Validation**: Validated on real dossier `BR-202608-0001` (`NumeroPrestationSic = 260568`):
  - Returns 2 real quotes: `576724` (`FULL_WORKS`, `977.8 TND`, expired) and `576725` (`TECHNICAL_SUPPORT`, `97.78 TND`, expired).
  - 0 fake amounts visible.
  - PDF preview/download works via Nuxeo (`29,801 bytes`, `%PDF-1.5`).
  - Server blocks expired payment with controlled business error.
  - Intruder blocked with `KeyNotFoundException`.
- **Unit test suite**: 12 new unit tests in [`CitizenQuoteProviderAndSecurityTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/CitizenQuoteProviderAndSecurityTests.cs). Total test suite expanded to 85 passing tests (0 failures).

### Still pending:
- production SMT (ClickToPay gateway production activation)
- Admin payment management/reconciliation
- final end-to-end payment validation

## 3.1.8 Paiement Devis Branchement - Phase 5 Quote Selection / Validation Before Payment
Date: 2026-09-03

### Phase 5 completed:
- **Precondition - Devis Généré Enforcement**: Verified status mapping for "Devis généré" is `demand.Etat == "3"` (`BranchementEtats.Validee`). If a citizen attempts to access the payment screen while `demand.Etat` is in non-eligible statuses (`"0"`, `"1"`, `"2"`, `"4"`, `"5"`), backend sets `QuoteStatus = "NOT_ELIGIBLE"`, and Angular UI renders a controlled banner ("Le devis n'est pas encore disponible pour cette demande" / "عرض السعر غير متاح بعد لهذا الطلب") with a return button to tracking, completely hiding all payment sections.
- **Real Demand Context**: Displayed `NumeroDemande` (e.g. `BR-202608-0001`), `Nature`, and `Categorie` prominently in page header subtitle. Internal technical identifiers (`NumeroPrestationSic`, `BranchementId`, Mongo `_id`) are never exposed in UI or DTOs.
- **Real Quotes Display**: For each quote, displays formula label, business reference (`ReferenceDevis`, e.g. `2026-002653`), amount (`977.800 DT`), currency (`TND`), quote date, expiration date/status, and PDF preview/download actions.
- **Quote Selection Determines WHAT to Pay**: Removed legacy auto-select in `PaiementDevisStore.loadContext()`. Selection strictly determines *what* quote the citizen desires to pay. No generic intermediary quote validation button.
- **Payment Mode Determines HOW to Pay & Owns Validation**: Once a quote is selected, payment modes unlock. Each payment mode completely owns its specific workflow and final action CTA:
  - **WEB**: CTA is `"Procéder au paiement"` (`ClickToPayMode` strictly maintained in `LocalMock`, 0 real SMT transactions).
  - **BANK_TRANSFER**: Form displays banking coordinates, reference field, proof uploader, and CTA `"Envoyer le justificatif"`.
  - **CCP_TRANSFER**: Form displays CCP postal coordinates, reference field, proof uploader, and CTA `"Envoyer le justificatif"`.
  - **FACILITY**: Form displays dynamic simulation calculation, letter of engagement download, signed commitment uploader, and CTA `"Valider la facilité et payer le 1er versement"`.
- **Mode Switching State Isolation**: Switching payment modes clears mode-specific temporary data (uploaded proof, reference, simulation, signed commitment) while preserving `selectedQuoteId` intact without re-validating the quote.
- **Office Validation Exception**: Implemented specification rule (`payable = NOT expired OR ValidatedByOffice == true`) centralized in [`DevisExpirationHelper.IsPayable()`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/DevisExpirationHelper.cs). Verified that `ValidatedByOffice` in Mongo is never overwritten during SIC synchronization (`$setOnInsert`). Expired quotes validated by the subscriber office become payable and selectable in UI and backend.
- **Stale Quote & Duplicate Type Protection**: Provider and backend reject inactive or ambiguous quotes (e.g. 2 active `FULL_WORKS` quotes logged as anomaly and flagged `AMBIGUOUS`). If a quote becomes inactive after SIC resynchronization, server rejects payment initiation, and frontend automatically reloads context, notifying the citizen: `"Un nouveau devis est disponible. Veuillez le consulter et le valider."`.
- **Unit & Live Test Suite**: Added comprehensive test cases (Tests N through S) in [`CitizenQuoteProviderAndSecurityTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/CitizenQuoteProviderAndSecurityTests.cs). Full test suite expanded to **91 passing tests (100% success)**.
- **Builds**: Citizen .NET API, Admin .NET API, and Angular frontend all build with 0 errors.

### Still pending:
- External payment service availability (SMT ClickToPay gateway production activation)
- Final end-to-end payment settlement with external bank/CCP

---

## ONAS Spec V2 3.2.4 Gestion des Paiements - Phase 7B Admin Payment Transaction Management
Date: 2026-09-03

### Business Context & Absolute Boundaries:
- **Oracle / SIC Boundary Absolute Rule**: The Portal strictly does NOT write payment information to Oracle SIC. NO INSERT, NO UPDATE, NO DELETE, NO stored procedures modifying SIC, and NO automatic payment synchronization toward SIC.
- **Manual SIC Processing Declaration**: "Marquer comme traité" (`IsProcessedByAdmin = true`) declares that the ONAS agent has manually performed the corresponding business operation directly into the SIC outside the Portal. This action modifies MongoDB ONLY.
- **Financial Status Preservation**: "Marquer comme traité" never changes financial `PaymentStatus` (e.g. `Succeeded`, `AwaitingProofValidation`). Financial status and administrative processing status remain strictly decoupled.
- **Preserve Legacy Factures**: Facture payment management via collection `encaissements` (`EncaissementController`) is preserved 100% intact. A clean tab switcher was introduced in the Admin UI: `[ Paiements factures ] [ Paiements devis branchement ]`.
- **Zero Real SMT / Force Sync**: Force sync was NOT implemented, and `ClickToPayMode` remains `LocalMock`.

### Implementation Summary:
1. **Extended `PaymentTransaction` Model**:
   - Added: `IsProcessedByAdmin` (bool, default false), `ProcessedAtUtc` (DateTime?), `ProcessedByAdminLogin` (string?), `AdminProcessingNotes` (string?).
   - Added compound index in `MongoRepository.cs`: `idx_payment_admin_processed_createdat` on `(IsProcessedByAdmin, CreatedAtUtc)`.
2. **Admin DTOs & Security Sanitation**:
   - Created `AdminPaymentDtos.cs` (`AdminPaymentSearchRequestDto`, `AdminPaymentSummaryDto`, `AdminPaymentSearchResultDto`, `AdminPaymentDetailDto`, `MarkPaymentProcessedRequestDto`, `MarkPaymentProcessedResultDto`).
   - Excluded internal storage topology, physical root paths, credentials, and sensitive card data (only masked cards e.g. `4000-12XX-XXXX-1111` are exposed).
3. **Backend Service & Streaming Endpoints**:
   - Created `IAdminPaymentService.cs` and `AdminPaymentService.cs` in `portail-admin/rest-api-admin/GestionMetier/PaiementDevis/`.
   - Created `AdminPaymentsController.cs` in `AdminWebApi/Controllers/` with endpoints:
     - `GET /api/admin/payments/search`: Multicriteria search (reference, date range, method, financial status, admin processing, pagination).
     - `GET /api/admin/payments/{id}`: Detailed view including citizen identity, quote data, and mode-specific details.
     - `GET /api/admin/payments/{id}/proof`: Secure streaming of CCP/Bank transfer receipts with path traversal protection.
     - `GET /api/admin/payments/{id}/commitment`: Secure streaming of signed facility commitment documents.
     - `GET /api/admin/payments/{id}/document-web`: Downloadable local PDF payment slip for online transactions.
     - `POST /api/admin/payments/{id}/mark-processed`: Idempotent MongoDB-only processing declaration with `AdminTrace` and `Branchement.Historique` logging.
4. **Pure C# PDF Summary Slip Generator**:
   - Implemented `WebPaymentPdfGenerator.cs` generating official PDF-1.4 documents containing ONAS header, transaction details, authorization code, masked card, and verification stamp without any external dependencies or sensitive card data.
5. **Admin Angular Frontend**:
   - Updated `paiements.component.ts` and `paiements.component.html` in `portail-administration`.
   - Implemented tab switcher: `[ Paiements factures ] [ Paiements devis branchement ]`.
   - Facture tab preserved verbatim with search and confirmation.
   - Devis tab features: multicriteria filter panel, data table with paginator, method and status pills, details modal with mode-specific cards (Web ClickToPay, CCP/Bank proofs, Facility schedule & signed commitment), and "Marquer comme traité" confirmation dialog.
   - Added full French and Arabic i18n support in `fr.json` and `ar.json` with RTL compatibility.
6. **Tests & Quality Assurance**:
   - Created dedicated `AdminWebApi.Tests` project with 12 comprehensive unit tests covering search, filters, details, unauthorized access, path traversal security, transaction proof isolation, mark-processed admin fields, idempotency, zero Oracle writes, financial status preservation, legacy encaissement preservation, and PDF card masking.
   - Ran Citizen backend test suite: **94 tests passing (0 failures)**.
   - Ran Admin backend test suite: **12 tests passing (0 failures)**.
   - Total backend tests: **106 passing tests (100% success)**.
   - Built Admin Angular frontend: **0 errors**.
   - Built Citizen Angular frontend: **0 errors**.
7. **Controlled Test Verification**:
   - Executed live controlled test against MongoDB with real demand `BR-202608-0001` (`NumeroPrestationSic = 260568`):
     - Initialized `PaymentTransaction` with `WebClickToPay`, `Status = Succeeded`, `IsProcessedByAdmin = false`.
     - Verified search and detail endpoints matched quote `576724` (`977.800 TND`) with masked card and authorization code.
     - Generated valid PDF summary slip (`%PDF-1.4`, 3,526 bytes).
     - Executed `MarkProcessedAsync`: MongoDB updated with `IsProcessedByAdmin = true`, `ProcessedAtUtc`, `ProcessedByAdminLogin = admin_finance`, `AdminProcessingNotes`, and `AdminTrace` logged.
     - Confirmed idempotency on subsequent call (`AlreadyProcessed = true`).
     - Confirmed: Oracle writes = 0, real SMT calls = 0, financial status = Succeeded (untouched).

*Note: Phase 7B controlled-test synthetic payment transaction removed after validation.*

## 25. Phase 8B : Durcissement End-to-End Paiements Hors-Ligne (CCP & Virement Bancaire)

- **Objectif** : Clôturer les écarts identifiés lors de l'audit E2E Phase 8A pour les modes de règlement hors-ligne (`CcpTransfer` et `BankTransfer`) en garantissant le binding serveur strict du devis sélectionné, l'idempotence et la protection contre les doubles transactions, la sécurité des pièces justificatives, la vue dédiée d'attente de validation côté citoyen, et les préconditions administratives de traitement manuel sans écriture dans Oracle SIC.
- **1. Liaison serveur stricte du devis sélectionné (Quote Binding)** :
  - Transmission du `quoteId` sélectionné depuis l'IHM citoyenne (`paiement-devis-page.component.ts` -> store -> service -> FormData `quoteId`).
  - Résolution serveur sécurisée via `ISicQuoteProvider` et `devis` MongoDB : le backend vérifie l'appartenance du devis à la demande et au citoyen, son état actif, et sa validité temporelle/bureau via `DevisExpirationHelper.IsPayable(...)`.
  - Aucune confiance accordée aux montants ou types transmis par le frontend : `QuoteId`, `QuoteType`, `QuoteAmount` et `Currency` sont résolus directement depuis le document MongoDB source.
  - Élimination complète de tout fallback hardcodé `FULL_WORKS` : supporte indifféremment `FULL_WORKS` (travaux complets) et `TECHNICAL_SUPPORT` (surveillance/branchement par tiers).
- **2. Idempotence et protection contre les doubles transactions** :
  - Détection automatique dans `GestionPaiementDevis.UploadPaymentProofAsync` d'une transaction existante au statut `AwaitingProofValidation` pour le même tuple `(DemandeId, CitizenLogin, QuoteId, PaymentMethod)`.
  - En cas de nouvelle soumission (retry citoyen), la transaction existante est mise à jour sur place (`ExternalTransactionId`, `ProofDocument`, `UpdatedAtUtc`) sans insérer de nouveau document MongoDB (`InsertOneAsync` ignoré, `ReplaceOneAsync` exécuté).
  - Préservation stricte de l'identifiant initial `_id`, de la date de création `CreatedAtUtc`, du devis et du montant.
- **3. Sécurité et intégrité du remplacement de fichier justificatif** :
  - Whitelist stricte d'extensions autorisées : `.pdf`, `.png`, `.jpg`, `.jpeg` (taille max 5 Mo).
  - Génération de noms de fichiers par GUID sans fuite de nom original, isolation dans `ONAS_PORTAIL/PAYMENT/{NumeroDemande}/`.
  - Suppression de l'ancien fichier uniquement après validation et écriture réussie du nouveau fichier et mise à jour confirmée en base.
- **4. Vue dédiée citoyen pour l'état en attente de validation** :
  - Exposition des champs `AwaitingOfflineProofValidation` (bool) et `PendingOfflinePayment` (`TransactionId`, `PaymentMethod`, `Reference`, `Amount`, `Currency`, `QuoteId`, `QuoteType`, `CreatedAtUtc`) dans le DTO `PaymentQuoteContextDto` et le store Angular.
  - Remplacement du formulaire de téléversement par une carte de récapitulatif en lecture seule indiquant clairement la prise en compte du paiement et l'attente de validation par les services de l'ONAS.
  - Support multilingue complet (Français / Arabe RTL).
- **5. Durcissement des préconditions administratives (`mark-processed`)** :
  - Dans `AdminPaymentService.MarkProcessedAsync`, exigence stricte que pour `CcpTransfer` et `BankTransfer`, le statut financier soit `AwaitingProofValidation` et qu'un document justificatif valide soit rattaché (`ProofDocument != null` et chemin non vide).
  - Levée d'une `InvalidOperationException` transformée en code HTTP 400 Bad Request par `AdminPaymentsController` avec message explicite.
  - Dans l'interface d'administration Angular (`paiements.component.ts` et HTML), désactivation/masquage conditionnel du bouton "Marquer comme traité" si les préconditions ne sont pas remplies via `canMarkProcessed(payment)`.
  - Maintien du périmètre administratif : l'action marque `IsProcessedByAdmin = true`, conserve `Status = AwaitingProofValidation`, conserve `StatutPaiement = EnCours` (PROCESSING) sur le branchement, et n'effectue aucune écriture dans Oracle SIC.
- **6. Tests et validation** :
  - **Tests Backend Citoyen (`PortailWebApi.Tests`)** : 101 tests passés avec succès (100% de réussite), incluant les tests de validation de devis, de binding dynamique, d'idempotence, de sécurité des fichiers, et le test contrôlé E2E sur base MongoDB réelle.
  - **Tests Backend Admin (`AdminWebApi.Tests`)** : 14 tests passés avec succès (100% de réussite), incluant la vérification des préconditions de traitement hors-ligne et l'isolation des transactions.
  - **Builds** : Compilation réussie sans erreur des 4 modules :
    - Citizen Web API (`dotnet build PortailWebApi.csproj`) : 0 erreur.
    - Admin Web API (`dotnet build AdminWebApi.csproj`) : 0 erreur.
    - Citizen Angular (`npm run build front-citoyen`) : 0 erreur.
    - Admin Angular (`npm run build portail-administration`) : 0 erreur.
- **7. Test Contrôlé E2E & Nettoyage** :
  - Exécuté avec succès sur `BR-202608-0001` :
    - Cas 1 : Devis `576724` (`FULL_WORKS`, 977.800 TND) + `CcpTransfer`, vérification du statut `AwaitingProofValidation`, de l'idempotence sur réémission, de la vue citoyen, et du `mark-processed` administratif.
    - Cas 2 : Devis `576725` (`TECHNICAL_SUPPORT`, 97.780 TND) + `BankTransfer`, vérification de la résolution serveur stricte du devis.
    - Nettoyage rigoureux : suppression de toutes les données synthétiques de test créées (`paymentTransactions`, `adminTraces`, fichiers physiques sur disque), et restauration de l'état initial du branchement et des devis.

## 26. Standardisation UI/UX : Composant PrimeNG DatePicker (Portails Citoyen & Admin)

- **Objectif** : Standardiser l'ensemble des champs date et filtres de recherche temporels au sein des applications Angular ONAS à l'aide du composant officiel de la version installée de PrimeNG (v21.0.2 / export `DatePicker` de `primeng/datepicker`, balise `<p-datepicker>`).
- **1. Audit Global Initial** :
  - **Version PrimeNG** : PrimeNG 21.0.2 (`^21.0.2` installé en 21.1.9) sur les deux projets. Les anciens exports `p-calendar` n'existent plus dans PrimeNG 21 (`./calendar` retiré de la bibliothèque).
  - **Portail Citoyen** : 0 composant date natif ou obsolète détecté (les formulaires wizard n'exposent pas de sélecteur de date utilisateur ; les consultations/tableaux sont en lecture seule).
  - **Portail Admin** : Détection de 2 champs natifs HTML `<input type="date">` dans le formulaire de recherche de la page `Gestion des paiements` (`filterDateFrom` et `filterDateTo`). Les modules `demandes-branchement` et `pieces-jointes` utilisaient déjà `<p-datepicker selectionMode="range">`. Le module `notifications` utilisait déjà `<p-datepicker>`, mais avec conversion UTC `toISOString()`.
- **2. Standardisation Réalisée** :
  - **Gestion des paiements (`paiements.component.html`, `paiements.component.ts`)** :
    - Remplacement des 2 `<input type="date">` par `<p-datepicker>` PrimeNG avec `dateFormat="dd/mm/yy"`, `[showIcon]="true"`, `[showButtonBar]="true"`, `appendTo="body"`.
    - Contraintes UI de cohérence temporelle : `[maxDate]="filterDateTo || null"` sur "Date du" et `[minDate]="filterDateFrom || null"` sur "Date au".
    - Typage de `filterDateFrom` et `filterDateTo` en `Date | null` avec réinitialisation explicite à `null` lors du reset des filtres.
    - Événements `(onSelect)` et `(onClearClick)` pour déclencher la recherche immédiatement à la sélection/effacement, tout en préservant le bouton de recherche explicite.
    - Styles visuels harmonisés (hauteur 42px, radius 0.75rem, bordure/fond de carte ONAS, padding LTR/RTL).
  - **Notifications & Communications (`notifications.component.ts`)** :
    - Sécurisation du range picker : ajout de `[maxDate]="dateToVal || null"` et `[minDate]="dateFromVal || null"`.
    - Remplacement de `.toISOString()` par le formatage sécurisé `formatDateForApi(...)`.
  - **Création du module utilitaire partagé (`date.utils.ts`)** :
    - Fonctions légères et non-intrusives : `formatDateForApi(date)` (formatage `YYYY-MM-DD` préservant les composants locaux de date sans décalage horaire UTC) et `parseApiDate(str)`.
    - Déployé dans `portail-admin/src/app/core/utils/date.utils.ts` et `portail-citoyen/src/app/core/utils/date.utils.ts`.
- **3. Préservation des Contrats API & Sécurité Temporelle** :
  - Le format transmis au backend REST ASP.NET Core reste strictement le standard attendu `YYYY-MM-DD`.
  - Aucun risque de décalage temporel UTC (ex. `03/09/2026` ne peut plus être altéré en `02/09/2026` par un fuseau horaire UTC+1).
  - Préservation intégrale des contrats DTO, des modèles MongoDB, des contrôleurs et de la logique métier sans aucune modification côté backend.
- **4. Validation & Non-Régression** :
  - **Angular Admin Build** : `ng build` réussi sans aucune erreur (`0 Errors`).
  - **Angular Citoyen Build** : `ng build` réussi sans aucune erreur (`0 Errors`).
  - **Tests Backend Citoyen** : 101/101 tests passés avec succès (`0 Errors`).
  - **Tests Backend Admin** : 14/14 tests passés avec succès (`0 Errors`).
  - **Audit Global Final** : 0 occurrence de `type="date"`, 0 occurrence de `type="datetime-local"`, 0 occurrence de `p-calendar` dans l'ensemble du dépôt.

---

## 27. PRÉPARATION DU DÉPLOIEMENT VERSION 1.3 - ROUTAGE SOUS CONSTRUCTION (CITOYEN & ADMIN)

- **Branche Cible** : `Version-1.3-CRM-ONAS`
- **Objectif** : Mettre en place un composant standardisé réutilisable `UnderConstructionComponent` pour permettre de restreindre temporairement l'accès aux routes non incluses dans le périmètre du sprint Version 1.3 sans supprimer ni régresser le code métier sous-jacent.
- **1. Standardisation du Composant `UnderConstructionComponent`** :
  - Développé et harmonisé sur les deux portails (`portail-citoyen` et `portail-administration`).
  - **Design d'entreprise ONAS** : Carte centrée épurée (`max-w-xl`), badge d'icône PrimeIcons (`pi pi-compass`), typographie soignée (`text-onas-text-title`, `text-onas-text-body`), support complet du mode sombre et clair.
  - **Internationalisation FR / AR / RTL / LTR** :
    - Français : Titre « Fonctionnalité en cours de préparation », Message « Cette fonctionnalité sera disponible dans une prochaine version du portail. », Message secondaire « Merci de votre compréhension. », Bouton « Retour au tableau de bord ».
    - Arabe : Titre « الخدمة قيد الإعداد », Message « ستكون هذه الخدمة متاحة في إصدار قادم من البوابة. », Message secondaire « شكراً لتفهمكم. », Bouton « العودة إلى لوحة القيادة ».
  - **Navigation sécurisée** : Bouton d'action retour avec vérification de l'historique de navigation (`location.back()` si historique existant, sinon redirection sûre vers `backRoute`, par défaut `/dashboard`).
  - **Zéro logique métier** : Aucun appel d'API backend, aucun accès à MongoDB, aucune synchronisation SIC, aucun effet de bord technique.
- **2. Stratégie de Routage Version 1.3** :
  - **Protection par URL directe** : Toute route désactivée pour la Version 1.3 pointe son `loadComponent` vers `UnderConstructionComponent`.
  - **Protection des sous-routes (child routes)** : Si un module complet est bloqué, toutes ses routes enfants (ex: `:id`, `:id/history`) résolvent vers `UnderConstructionComponent` pour bloquer tout accès direct.
  - **Préservation intégrale du code source** : Aucun composant métier n'est supprimé ou commenté de manière destructrice. L'ensemble des services, composants, modèles et endpoints backend restent intacts sur la branche `develop`.
  - **Préservation de la visibilité des menus** : Les entrées du menu de navigation restent visibles et fonctionnelles, orientant l'utilisateur de manière transparente vers l'écran d'information lorsqu'une fonctionnalité n'est pas encore déployée.
- **3. Inventaire exhaustif des routes réalisé** :
  - Portail Citoyen : 17 routes recensées (Dashboard, Polices, Notifications, Factures, Réclamations, Branchement [Nouvelle demande, Suivi, Paiement, Success, Failure], Profil, Paramètres).
  - Portail Admin : 15 routes recensées (Dashboard, Citoyens, Administrateurs, Gestion branchements, Pièces jointes, Paiements, Notifications, Paramètres, Supervision).
- **4. Validation & Builds** :
  - **Portail Citoyen** : `npm run build` réussi (`0 Errors`).
  - **Portail Administration** : `npm run build` réussi (`0 Errors`).
  - **Backend** : 0 fichier backend modifié. Aucun endpoint touché.
  - **Périmètre bloqué** : En attente de la liste exacte des routes à désactiver spécifiée par l'utilisateur pour la Version 1.3.

---

## 28. Standardisation Arabe / RTL : Page Détail de Branchement Admin (`/gestion-branchements/:id`)

- **Contexte & Objectif** : Standardisation complète de l'affichage en mode Arabe / RTL pour la page de détail d'une demande de branchement côté Portail Administration (`/gestion-branchements/:id` dans [`BranchementDetailComponent`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)). Élimination des libellés codés en dur en français, isolation bidirectionnelle des identifiants techniques et dates, et adaptation miroir de la timeline d'historique en RTL.
- **Périmètre d'intervention** :
  - **Fichiers modifiés** :
    1. [`portail-admin/portail-administration/public/i18n/fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
    2. [`portail-admin/portail-administration/public/i18n/ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
    3. [`portail-admin/portail-administration/src/app/shared/components/branchement-status-summary.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/shared/components/branchement-status-summary.component.ts)
    4. [`portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
  - **Front-end UI + i18n STRICTEMENT** : 0 modification backend, 0 modification base de données MongoDB, 0 modification Oracle SIC, 0 modification workflow ou statuts de paiement.
- **Détail des Améliorations Réalisées** :
  - **1. Externalisation et Traduction i18n Intégrale** :
    - Ajout symétrique de toutes les clés de traduction sous `gestion_branchements` dans `fr.json` et `ar.json` :
      - Informations de la demande : `option_sonede`, `sonede_option_existant`, `sonede_option_none`, `reference_sonede`, `contrat_sonede`, `reference_lotissement`, `nombre_lots`, `execution_travaux`, `execution_onas`, `execution_client`, `numero_prestation_sic_oracle`.
      - Adresse & Contact : `adresse_physique`, `code_postal`, `arrondissement_rattachement`, `nom_prenom`, `cin_label`, `telephone`, `email`.
      - Gestion des documents : `doc_depose`, `doc_non_fourni`, `doc_requis_ulterieurement`, `doc_en_attente`, `doc_obligatoire`, `doc_facultatif`, `btn_consulter`, `btn_telecharger`.
      - Devis synchronisés : `devis_synchronise`, `devis_synchronises`.
      - Actions & Historique : `btn_modifier`, `btn_notifier_usager`, `dossier_valide_msg`, `dossier_rejete_msg`, `history_creation_title`, `history_creation_status`, `history_validation`, `history_devis_validated`, `history_rejet`, `history_complement`, `history_transfert`, `history_creation`, `history_sic_correction`, `history_by`, `history_transition`, `history_internal_comment`.
      - Dialogues : placeholders traduits pour le transfert (`dlg_transfer_reason_placeholder`) et la modification SIC (`dlg_update_prestation_motif_placeholder`).
  - **2. Isolation Bidirectionnelle (BiDi / LTR)** :
    - Encapsulation systématique des numéros de dossier, numéros de prestation SIC (`276416`), références SONEDE, codes postaux, téléphones, montants de devis, noms de fichiers et tailles dans des balises `<bdi>`.
    - Encapsulation de tous les horodatages et dates dans des balises `<span dir="ltr" class="inline-block">` afin de prévenir tout renversement ou télescopage de ponctuation en mode RTL.
  - **3. Miroir RTL de la Timeline d'Historique** :
    - Adaptation dynamique de la bordure verticale de la timeline : `[ngClass]="isAr() ? 'pr-4 border-r mr-3 ...' : 'pl-4 border-l ml-3 ...'"`.
    - Repositionnement précis du point d'étape (`dot marker`) à droite en arabe (`right-0 translate-x-[21px]`).
    - Traduction contextuelle de toutes les actions d'historique, transitions d'états (via `getStatusLabel`) et nom de l'opérateur avec préfixe localisé.
  - **4. Standardisation des Modales / Dialogues** :
    - Application de la direction `[dir]="isAr() ? 'rtl' : 'ltr'"` sur l'ensemble des modales (Validation SIC, Rejet, Complément, Transfert, Modification prestation).
    - Alignement visuel RTL et traduction des placeholders de saisie.
- **Validation & Non-Régression** :
  - **Angular Admin Build** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Tests Backend Admin** : 14/14 tests passés avec succès (`AdminWebApi.Tests`).
  - **Non-régression FR** : Vérification de la bascule parfaite en français lors du changement de langue.

---

## 29. PAIEMENT DEVIS - ALIGNEMENT MÉTIER VIREMENT CCP ET BANCAIRE (AUCUN PUSH SIC)

- **Contexte & Décision Projet (Chef de Projet ONAS)** :
  - Règle fondamentale d'architecture : **AUCUN push automatique vers le SIC (Oracle)**. Le Portail ONAS ne réalise **JAMAIS** d'écriture dans Oracle SIC (base strictement en lecture seule pour le portail).
  - L'encaissement SIC relève exclusivement de la comptabilité/finance de l'ONAS en agence / direction financière via l'application SIC cliente interne.
  - Dès lors que le citoyen dépose un reçu de virement CCP ou bancaire valide, le devis sur le portail est considéré comme **payé** (`Succeeded`, `Etat = 10`, `StatutPaiement = PAID`).
  - L'écran d'administration « Gestion des paiements » est un poste d'inspection / téléchargement de justificatifs permettant aux agents de visualiser les règlements, télécharger les reçus et les saisir manuellement dans le SIC externe, puis de marquer administrativement la transaction comme traitée (`IsProcessedByAdmin = true`).

- **Architecture Technique & Périmètre Déployé** :
  - **1. Modèle Devis MongoDB (`Devis.cs`)** :
    - Ajout des champs `IsPaid` (bool, default false), `PaidAtUtc` (DateTime?), et `PaymentTransactionId` (string).
    - Mise à jour de `PaymentDtos.cs` : `QuoteOptionDto.IsPaid` et `PaymentQuoteContextDto.PaidOfflinePayment`.
    - Sécurisation de la synchronisation SIC dans `GestionDevisSynchronisation.cs` (côté Citoyen et Admin) : utilisation de `$setOnInsert` sur `IsPaid`, `PaidAtUtc`, et `PaymentTransactionId` afin qu'aucune synchronisation ultérieure avec le SIC n'écrase le statut payé d'un devis réglé sur le portail.
  - **2. Workflow de Dépôt de Justificatif Citoyen (`GestionPaiementDevis.cs`)** :
    - Enregistrement du fichier justificatif dans le stockage sécurisé.
    - `PaymentTransaction.Status` passe immédiatement à **`PaymentStatus.Succeeded`** (et non plus `AwaitingProofValidation`).
    - Horodatage `PaymentDate` et `CompletedAtUtc` renseignés à `DateTime.UtcNow`.
    - Mise à jour ciblée dans `devis` MongoDB : seul le devis sélectionné (`targetQuote.IdDevis`) passe à `IsPaid = true` avec rattachement de `PaymentTransactionId`. L'autre option de devis (`FULL_WORKS` ou `TECHNICAL_SUPPORT`) reste intacte à `IsPaid = false`.
    - Mise à jour du branchement : `Etat` passe à **`10`** (`BranchementEtats.PaiementConfirme`), `StatutPaiement` passe à **`PAID`** (`BranchementPaymentStatuses.Paye`).
    - Historique de workflow horodaté : entrée `PaymentCompleted` ("3" -> "10") créée avec opérateur traçable sans allégation d'écriture SIC.
    - Fil de communication et notifications : fil synchronisé en statut payé/fermé, notification citoyen `PAYMENT_SUCCEEDED` émise.
    - Idempotence garantie : si une transaction `Succeeded` existe déjà pour le tuple `(DemandeId, CitizenLogin, QuoteId, PaymentMethod)`, elle est retournée immédiatement sans réécriture ni réinsertion.
  - **3. Inspection et Traitement Administratif (`AdminPaymentService.cs` & Admin Angular)** :
    - L'écran Admin « Gestion des paiements » liste les transactions hors-ligne au statut `Succeeded`.
    - L'agent consulte les détails et télécharge le justificatif via l'endpoint sécurisé.
    - L'action `MarkProcessedAsync` (`POST /api/admin/payments/{id}/mark-processed`) exige désormais `Status == PaymentStatus.Succeeded` et `ProofDocument != null`.
    - Elle enregistre `IsProcessedByAdmin = true`, `AdminProcessingNotes`, l'horodatage et l'audit trace `AdminTrace` sans muter les statuts financiers ni effectuer d'écriture SIC.
  - **4. Expérience Utilisateur Citoyen (`paiement-devis-page.component.ts` & i18n)** :
    - Affichage de la carte de confirmation verte dès le paiement hors-ligne enregistré (`isAlreadyPaid()`).
    - Récapitulatif en lecture seule de la transaction (référence, montant, devis, mode de virement).
    - Messages toast et bandeaux explicites en français et arabe informant que le justificatif est enregistré, le devis payé, et que le reçu sera traité par les services de l'ONAS.
    - Remplacement du formulaire et désactivation de tout CTA de paiement résiduel.

- **Vérification, Tests & Builds** :
  - **PortailWebApi.Tests** : 101/101 tests passés avec succès (100% de réussite).
  - **AdminWebApi.Tests** : 14/14 tests passés avec succès (100% de réussite).
  - **Build Angular Citoyen** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Build Angular Admin** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Contrôle d'intégrité SIC** : 0 écriture Oracle (zéro `INSERT`, `UPDATE`, `DELETE`, `ExecuteNonQuery`, procédures).
  - **Périmètre strict** : WebClickToPay et facilités de paiement préservés sans aucune régression.

---

## 30. UI REFINEMENT — DEMAND STATUS + PAYMENT PROOF PREVIEW

- **Date** : 2026-09-09
- **Périmètre** : UI/UX Front-end (Portail Citoyen + Portail Administration) sans aucune modification de logique métier, de schéma MongoDB, de base de données SIC/Oracle, ni de workflow de transition d'états.
- **Détail des Améliorations Réalisées** :
  - **1. Portail Citoyen — « Suivi de mes demandes »** :
    - Simplification de la colonne « Statut » dans le tableau récapitulatif pour n'afficher **QUE** le badge de statut principal du flux de travail (`demande.etat` : ex. `10` -> *Paiement confirmé* / *تم تأكيد الدفع*).
    - Suppression de la concaténation de badges secondaires parasites (`statutDocuments` : *Autorisation de voirie manquante*, `statutPaiement` : *Payé*) dans cette cellule du tableau.
    - Conservation intégrale de tous les indicateurs secondaires, documents et états financiers dans la modale de détail (« Voir détail ») via `app-branchement-status-summary` et les onglets spécialisés.
    - Prise en charge bilingue complète FR / AR sans chaînes codées en dur.
  - **2. Portail Administration — « Gestion des paiements »** :
    - Ajout du bouton d'action « Consulter » (`pi-eye`) à côté de « Télécharger le justificatif » (`pi-download`) dans la section *Justificatif de paiement* du détail de la transaction.
    - Intégration d'une modale de prévisualisation réactive et sécurisée réutilisant les composants et mécanismes éprouvés de l'administration (`SafeResourceUrl`, `URL.createObjectURL`, `iframe` pour les PDF, `<img>` centré avec zoom/max-height pour les images).
    - Nettoyage rigoureux des ressources et des URL de blobs (`URL.revokeObjectURL`) à la fermeture de la modale pour éliminer tout risque de fuite mémoire ou d'affichage de document obsolète.
    - Flux sécurisé préservant l'authentification sans exposer aucun chemin physique du serveur ou de MongoDB.
    - Internationalisation FR / AR / RTL complète (`proof_preview_title`, `btn_consult_proof`, `error_preview`).
- **Validation, Tests & Builds** :
  - **Build Angular Citoyen** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Build Angular Admin** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Tests Backend Citoyen** : 126/126 tests passés (`PortailWebApi.Tests`).
  - **Tests Backend Admin** : 14/14 tests passés (`AdminWebApi.Tests`).
  - **Non-Régression Métier** : 0 modification backend métier, 0 modification Oracle/SIC, statuts financiers et transitions de paiement strictement préservés.

---

## 31. IMPLÉMENTATION COMPLÈTE DU WORKFLOW « AUTORISATION DE VOIRIE » (CITOYEN + ADMIN)

- **Date** : 2026-09-09
- **Contexte & Objectif** :
  - Alignement sur la spécification fonctionnelle ONAS : l'étape « Autorisation de voirie / Demande VOIRIE » (stage `AFTER_SURVEY`) s'exécute **après l'enquête technique et avant l'accès au devis / paiement**.
  - Découplage complet de l'étape de voirie par rapport au statut de paiement (auparavant activée uniquement après `PAID`).
  - Blocage strict du devis et du paiement si la voirie est requise et non validée.
  - Préservation intégrale des demandes historiques déjà payées (`Etat == "10"` ou `StatutPaiement == "PAID"`).

- **Architecture Technique Déployée** :

  - **1. Modèle Métier & Cycle de Vie du Statut de Voirie (`Branchement.cs`, `BranchementConstants.cs`)** :
    - Nouveaux champs entité : `StatutVoirie` (`NON_REQUISE`, `REQUISE`, `SOUMISE`, `VALIDEE`, `REFUSEE`), `MotifRejetVoirie`, `DateDemandeVoirie`, `DateValidationVoirie`.
    - Nouvelles actions de traçabilité dans l'historique : `VoirieRequested` (13), `VoirieUploaded` (14), `VoirieValidated` (15), `VoirieRejected` (16).
    - Découplage dans `BranchementDocumentStatuses.Calculate(...)` : le stage `AFTER_SURVEY` n'est plus inféodé à `StatutPaiement == "PAID"` mais s'active dès que `StatutVoirie == "REQUISE"` ou `"REFUSEE"`.

  - **2. Correction du Bogue Critique de Régression d'Upload (`GestionBranchement.cs` Citoyen)** :
    - Lorsqu'un citoyen téléverse un document de voirie (`DEMANDE_VOIRIE`) sur une demande en cours d'instruction / post-enquête (`Etat == "3"` ou `"10"`), l'état principal ne régresse plus à `1` (`Brouillon`).
    - Transition automatique de `StatutVoirie` vers `SOUMISE` lors du téléversement du document si le statut antérieur était `REQUISE` ou `REFUSEE`.
    - Enregistrement d'une entrée d'historique `VoirieUploaded` avec traçabilité citoyenne.

  - **3. Blocage Devis & Paiement Pré-Voirie (`GestionPaiementDevis.cs`)** :
    - Si `StatutVoirie` est requis et non validé (`StatutVoirie != VALIDEE` et `StatutVoirie != NON_REQUISE`) et que la demande n'est pas déjà payée :
      - `GetQuoteContextAsync` retourne `QuoteStatus = "AWAITING_ROAD_AUTHORIZATION"` avec `AllowedPaymentMethods` vide.
      - `InitializeWebPaymentAsync` lève une `InvalidOperationException("VOIRIE_NOT_VALIDATED")`.
      - `UploadPaymentProofAsync` (virement CCP / bancaire) lève une `InvalidOperationException("VOIRIE_NOT_VALIDATED")`.
    - Mappage HTTP dans `PaiementDevisController` : code d'erreur `VOIRIE_NOT_VALIDATED` avec message bilingue clair.

  - **4. Téléchargement du Modèle Officiel (`BranchementController.cs` Citoyen)** :
    - Endpoint : `GET /api/branchement/voirie/template` (anonyme).
    - Recherche de `demande_autorisation_voirie.pdf` dans les répertoires de templates configurés.
    - Repli gracieux : renvoie un code `404` avec message informatif sans fabriquer de faux document légal.

  - **5. Système de Notifications Voirie (`GestionBranchementNotification.cs` Admin)** :
    - Méthode `SendVoirieNotification(demande, "VOIRIE_REQUISE" | "VOIRIE_REFUSEE", lang, motif)`.
    - Déduplication anti-spam (vérification de notification identique dans les 10 dernières minutes).
    - Mappage de templates bilingues FR et AR avec lien d'action ciblant `/branchement/suivi?id={id}&section=voirie`.

  - **6. Fonctionnalités et Endpoints Administration (`AdminWebApi` & `branchement-detail.component.ts`)** :
    - `POST /api/admin/branchement/{id}/voirie/demander` : Exige la voirie, met à jour `StatutVoirie = REQUISE`, consigne l'historique et émet la notification.
    - `POST /api/admin/branchement/{id}/voirie/valider` : Valide la voirie (`VALIDEE`), horodate `DateValidationVoirie`, débloque le devis/paiement.
    - `POST /api/admin/branchement/{id}/voirie/refuser` : Rejette la pièce avec motif obligatoire (`REFUSEE`), consigne `MotifRejetVoirie` et émet la notification citoyenne.
    - UI Admin enrichie : Section 6 dédiée avec badges de statut, actions rapides dans l'en-tête (Demander / Valider / Refuser la voirie), modale de saisie de motif de refus et timeline d'historique.

  - **7. Expérience Portail Citoyen (`suivi-demandes.ts` & i18n)** :
    - Bandeau d'alerte et section d'action dédiée `#voirie-section` avec ancrage automatique via queryParam `?section=voirie`.
    - Téléchargement du modèle officiel de demande avec notification toast si non configuré côté serveur.
    - Dépôt de fichier réactif avec actualisation immédiate de l'état sans rechargement de page.
    - Badge et statut de voirie intégrés dans `app-branchement-status-summary`.

- **Validation, Tests & Builds** :
  - **Tests Unitaires Backend Citoyen** : 129/129 passés (`PortailWebApi.Tests`, incluant les 3 nouveaux tests de blocage voirie).
  - **Tests Unitaires Backend Admin** : 18/18 passés (`AdminWebApi.Tests`, incluant les 4 nouveaux tests de cycle de vie voirie).
  - **Build Angular Citoyen** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Build Angular Admin** : `npm run build` réussi sans aucune erreur (`0 Errors`).
  - **Intégrité Métier & Architecture** : 0 écriture Oracle / SIC, préservation absolue des règles de virement CCP et bancaire.

---

## 32. PAYMENT CONFIRMATION EMAIL (CITIZEN BACKEND)

- **Date** : 2026-09-10
- **Contexte & Objectif** :
  - Envoi automatique d'un courriel transactionnel de confirmation de paiement (bilingue Français / Arabe) dès qu'un devis de branchement est confirmé ou payé.
  - Réutilisation stricte de la notification portail existante `PAYMENT_SUCCEEDED` (champ `EmailSent`) sans créer de notification portail dupliquée.
  - Découplage de la politique de facilité de paiement : la confirmation de devis par courriel pour la facilité de paiement est différée afin de ne pas induire en erreur le citoyen ayant réglé uniquement la première tranche.
  - Résilience et non-blocage : tout incident ou échec SMTP ne doit jamais invalider ni annuler un paiement confirmé en base.
  - Données certifiées serveur : aucune donnée sensible transmise par le client n'est injectée dans le courriel.
  - Zéro écriture dans la base SIC / Oracle (strictement Read-Only).

- **Architecture Technique Déployée** :
  - **1. Gabarits d'Emails Bilingues & Sujets (`MailTemplates/`, `MailSubjectResolver.cs`)** :
    - Gabarit FR : `PortailWebApi/MailTemplates/devis-payment-confirmation-fr.html` avec charte graphique officielle ONAS, structure responsive, encadré récapitulatif (demande, référence devis, type de devis, montant réglé, mode de règlement, date) et mention administrative réglementaire :
      *"Ce paiement a été enregistré et confirmé sur le Portail Citoyen de l'ONAS. Il fera l'objet du traitement administratif prévu par les services compétents de l'Office."*
    - Gabarit AR : `PortailWebApi/MailTemplates/devis-payment-confirmation-ar.html` avec alignement et direction RTL (`dir="rtl"`), typographie arabe adaptée et mention administrative :
      *"تم تسجيل وتأكيد هذا الخلاص عبر بوابة المواطن للديوان الوطني للتطهير، وستتم معالجته إدارياً من قبل المصالح المختصة للديوان."*
    - Résolution des sujets dans `MailSubjectResolver.cs` pour le type `PAYMENT_CONFIRMATION` :
      - FR : `Confirmation de paiement de votre devis - {extraInfo}`
      - AR : `تأكيد خلاص تقدير المصاريف الخاص بطلبكم {extraInfo} - بوابة الديوان الوطني للتطهير`
    - Repli de sécurité intégré : génération HTML in-code si le fichier de gabarit est absent du disque.

  - **2. Service de Notification (`GestionBranchementNotification.cs`, `IGestionBranchementNotification.cs`)** :
    - Signature : `Task<bool> SendPaymentConfirmationEmailAsync(Branchement demand, PaymentTransaction transaction, Notification portalNotification, string lang = null)`.
    - Idempotence garantie : vérification préalable de `portalNotification.EmailSent == true` et recherche de notification déjà expédiée pour la transaction avant tout appel SMTP.
    - Résolution de la référence devis lisible : consultation de `_repository.devis` via `transaction.QuoteId` (`SicDevisId`) pour afficher `ReferenceDevis` (ex. `2026-002653`) avec repli propre sur `transaction.QuoteId`.
    - Normalisation des libellés conviviaux (modes de paiement et types de devis traduits en FR/AR, sans exposition d'énumérations techniques).
    - Traitement non-bloquant : isolation `try/catch` stricte autour de l'envoi SMTP. Mise à jour de `portalNotification.EmailSent = true` et persistance dans MongoDB en cas de succès ; maintien de `false` et consignation des logs en cas d'erreur SMTP sans lever d'exception vers l'appelant.

    - Règle autoritaire du destinataire (`ResolvePaymentConfirmationRecipient`) :
      - `Branchement.Usr` est le login citoyen ET l'adresse email autoritaire pour ce flux.
      - Priorité 1 : `Branchement.Usr` (si valide) l'emporte TOUJOURS sur `Branchement.Mail`, `UserLogin` ou toute configuration d'expéditeur.
      - Exemple contrôlé validé par tests : pour `Usr = ahmed.gdoura@arabsoft.com.tn` et `Mail = ahmedgdoura007@gmail.com`, le destinataire effectif (TO) est strictement `ahmed.gdoura@arabsoft.com.tn`.
      - Repli ordonné : uniquement si `Usr` est null, vide ou invalide, repli sur `Branchement.Mail` (si valide), puis `PaymentTransaction.UserLogin` (si valide).
      - Sécurité & Ségrégation : destinataire résolu exclusivement côté serveur (aucun paramètre client/Angular accepté). L'adresse SMTP configurée définit uniquement l'expéditeur (FROM) et n'interfère jamais avec le destinataire citoyen (TO).

  - **3. Orchestration Métier du Paiement (`GestionPaiementDevis.cs`)** :
    - Injection de `IGestionBranchementNotification` dans le constructeur de `GestionPaiementDevis`.
    - Mise à jour de `CreateNotificationAsync` pour retourner l'instance de `Notification` créée (avec `EmailSent = false`).
    - Virement CCP et Bancaire (`UploadPaymentProofAsync`) : déclenchement immédiat de l'envoi de l'email de confirmation après création de la notification portail `PAYMENT_SUCCEEDED`.
    - Paiement ClickToPay (`ProcessSmtCallbackAsync`) : déclenchement de l'email de confirmation lors du callback SMT approuvé (`SUCCESS`), avec culture `"fr"` par défaut (absence d'en-tête de langue en background).
    - Facilité de paiement (`PaymentMethod.Facility`) : exclusion explicite du déclenchement du courriel de confirmation de devis.
    - Exactement une (1) seule notification portail par transaction de paiement.

- **Validation & Tests** :
  - **Tests Unitaires Backend Citoyen** : 155/155 passés (`PortailWebApi.Tests`), incluant les tests de validation de la règle autoritaire de destinataire (`PaymentConfirmationEmailTests.cs`).
  - **Tests Unitaires Backend Admin** : 21/21 passés (`AdminWebApi.Tests`).
  - **Compilation Globale** : `PortailWebApi.sln` et `AdminWebApi.sln` compilent avec 0 erreurs.
  - **Oracle / SIC Writes** : 0 (aucune écriture ou modification).

---

## 33. ONAS FACILITÉ DE PAIEMENT V5 - ÉTAPE 2 : INTÉGRATION DU CALCUL OFFICIEL SIC / ORACLE & MONTANT D'UNE ÉCHÉANCE

- **Date** : 2026-09-29
- **Contexte & Objectif** :
  - Remplacement intégral de la formule de calcul financière locale C#/.NET de la simulation de facilité de paiement (`GestionPaiementDevis.SimulateFacilityAsync`) par l'appel de la procédure stockée officielle Oracle SIC :
    `PK_FACILITE_PAIEMENT.proc_calcul_amortissement`.
  - Élimination des formules en mémoire et de la dépendance à la collection MongoDB `payment_facility_settings` pour la simulation.
  - Clarification autoritaire de la signification métier des paramètres retournés par le SIC et calcul du montant unitaire d'une échéance (`InstallmentAmount`).
  - Respect strict du périmètre de l'Étape 2 : backend .NET uniquement, aucune altération du front-end Angular, de la génération PDF, de l'upload d'engagement, du workflow Admin ou du paiement ClickToPay.

- **Signification Métier Confirmée des Sorties SIC** :
  - `p_montant_credit` = montant total restant à financer (crédit accordé).
  - `p_mnt_capital` = **part capital composant UNE échéance** (et non un capital global restant dû).
  - `p_mnt_interet` = **part intérêt composant UNE échéance** (et non des intérêts globaux sur toute la durée).
  - `p_nbr_eche` = **nombre total d'échéances**.
  - **Montant d'une échéance (`InstallmentAmount`)** = `p_mnt_capital + p_mnt_interet`.
    - *Exemple officiel* : pour `p_mnt_capital = 41.375 DT` et `p_mnt_interet = 11.585 DT` => `InstallmentAmount = 41.375 + 11.585 = 52.960 DT`.
    - **Règle absolue** : Ne JAMAIS diviser par `p_nbr_eche` et ne pas réinventer d'autre formule d'amortissement.

- **Architecture Technique Déployée** :
  - **1. Modèle de Résultat SIC (`GmfCalculAmortissementResult.cs`)** :
    - Emplacement : `portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/GmfCalculAmortissementResult.cs`.
    - Contient les 7 paramètres officiels de la procédure stockée Oracle :
      - `MontantFacture` (IN OUT, `decimal`)
      - `MontantPremierVersement` (IN OUT, `decimal`)
      - `NombreAnnees` (IN OUT, `int`)
      - `MontantCredit` (OUT, `decimal`)
      - `MontantCapital` (OUT, `decimal`)
      - `MontantInteret` (OUT, `decimal`)
      - `NombreEcheances` (OUT, `int`)
  - **2. Interface d'Accès SIC (`IGestionGmfFacilitePaiement.cs`)** :
    - Emplacement : `portail-citoyen/rest-api-citoyen/IGestionMetier/PaiementDevis/IGestionGmfFacilitePaiement.cs`.
    - Méthode asynchrone : `Task<GmfCalculAmortissementResult> CalculerAmortissementAsync(decimal montantFacture, decimal montantPremierVersement, int nombreAnnees, CancellationToken cancellationToken = default);`.
  - **3. Implémentation Oracle (`GestionGmfFacilitePaiement.cs`)** :
    - Emplacement : `portail-citoyen/rest-api-citoyen/GestionMetierGmf/PaiementDevis/GestionGmfFacilitePaiement.cs`.
    - Réutilise la connexion unique et centralisée `OutilData.ConnectionString` via `OracleConnection` et `OracleCommand` (`CommandType.StoredProcedure`, `BindByName = true`).
    - Procédure invoquée : `PK_FACILITE_PAIEMENT.proc_calcul_amortissement`.
    - Gestion robuste des paramètres `OracleDbType.Decimal` (InputOutput et Output).
    - Conversions sécurisées `ToDecimalSafe` et `ToIntSafe` sans conversion intermédiaire par `double` pour préserver la précision financière.
    - Journalisation via `System.Diagnostics.Trace` et masquage des erreurs techniques Oracle sous une `InvalidOperationException` conviviale sans fuite d'erreur ORA.
  - **4. DTO de Simulation (`PaymentDtos.cs`)** :
    - `FacilitySimulationResultDto` enrichi avec `DurationYears` (`int`).
    - Propriétés `CapitalAmount`, `InterestAmount`, `InstallmentCount` et `InstallmentAmount` abondamment documentées pour éviter toute ambiguïté future :
      - `CapitalAmount` : part capital d'une échéance (`p_mnt_capital`).
      - `InterestAmount` : part intérêt d'une échéance (`p_mnt_interet`).
      - `InstallmentCount` : nombre d'échéances (`p_nbr_eche`).
      - `InstallmentAmount` : montant d'une échéance (`CapitalAmount + InterestAmount`).
    - `InterestRate` et `MinimumFirstPayment` maintenus nullables (`decimal?`) car non issus de la procédure SIC.
    - `QuarterlyDetails` maintenu vide (`new List<QuarterlyInstallmentDto>()`) en l'absence d'un échéancier détaillé officiel ligne par ligne fourni par le SIC.
  - **5. Refonte du Service Métier (`GestionPaiementDevis.cs`)** :
    - Injection de dépendance `IGestionGmfFacilitePaiement` dans le constructeur.
    - Suppression totale des calculs locaux (.NET) : `creditAmount`, `installmentCount`, `capitalAmount`, `interestAmount`, `installmentAmount`, et de la boucle de génération des `QuarterlyDetails`.
    - Suppression de la dépendance à `_repository.paymentFacilitySettings` dans `SimulateFacilityAsync`.
    - Montant total du devis certifié serveur issu exclusivement de `quote.MontantTtc` (sécurité inviolable).
    - Validations en amont :
      - Montant devis > 0.
      - Premier versement >= 0 (0 DT expressément accepté).
      - Premier versement <= montant devis TTC.
      - Durée en années : entier strict entre 1 et 8 ans inclus.
    - Validations du résultat SIC en aval :
      - `CapitalAmount >= 0`.
      - `InterestAmount >= 0`.
      - `InstallmentCount >= 0`.
    - Calcul du montant d'une échéance :
      `InstallmentAmount = result.CapitalAmount + result.InterestAmount;` (sans division par `InstallmentCount`).
  - **6. Enregistrement IoC (`Startup.cs`)** :
    - `services.AddScoped<IGestionGmfFacilitePaiement, GestionGmfFacilitePaiement>();`.

- **Validation & Tests Unitaires** :
  - **Suite de tests dédiée** : `PortailWebApi.Tests/PaymentDevisServiceTests.cs` mise à jour avec 13 cas de test complets :
    1. Premier versement = 0 accepté (`TestSimulateFacility_FirstPaymentZero_Accepted`).
    2. Premier versement = montant devis accepté (`TestSimulateFacility_FirstPaymentEqualsQuoteAmount_Accepted`).
    3. Premier versement > montant devis refusé sans appel SIC (`TestSimulateFacility_FirstPaymentGreaterThanQuoteAmount_Rejected`).
    4. Premier versement négatif refusé sans appel SIC (`TestSimulateFacility_FirstPaymentNegative_Rejected`).
    5. Durée = 1 an acceptée (`TestSimulateFacility_DurationYears_Minimum1_Accepted`).
    6. Durée = 8 ans acceptée (`TestSimulateFacility_DurationYears_Maximum8_Accepted`).
    7. Durée = 0 refusée (`TestSimulateFacility_DurationYears_Zero_Rejected`).
    8. Durée = 9 refusée (`TestSimulateFacility_DurationYears_Nine_Rejected`).
    9. Durée décimale rejetée par la désérialisation JSON et le typage fort (`TestSimulateFacility_DurationYears_DecimalInput_RejectedByJsonDeserializer`).
    10. Mapping exact des résultats du mock SIC vers le DTO et absence de calcul d'intérêt local .NET (`TestSimulateFacility_ResultMatchesExactSicMock_NoNetInterestFormulaApplied`).
    11. Gestion d'erreur propre et sécurisée si SIC indisponible (`TestSimulateFacility_SicProviderThrows_ReturnsCleanBusinessError`).
    12. Cas métier officiel ONAS complet (`TestSimulateFacility_InstallmentAmount_OfficialSicComponentsCalculation`) :
        - MontantFacture = 1582.625 DT, PremierVersement = 300.000 DT.
        - Retour SIC : MontantCredit = 1282.625, MontantCapital = 41.375, MontantInteret = 11.585, NombreEcheances = 31.
        - Vérification explicite : `41.375m + 11.585m == 52.960m`.
        - Confirmation stricte qu'aucune division par 31 n'est appliquée.
    13. Validation des sorties négatives SIC (`TestSimulateFacility_SicReturnsNegativeValue_ValidationFails`).
  - **Résultat de la suite de tests** : 166/166 passés avec succès (`Passed! - Failed: 0, Passed: 166, Skipped: 0, Total: 166`).
  - **Compilation** : `PortailWebApi.csproj` et `PortailWebApi.Tests.csproj` compilés avec 0 erreurs.

- **Correction UI - Affichage du montant du capital (Angular)** :
  - Ajout de la ligne "Montant du capital" (`simulation.capitalAmount`) dans le composant [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) entre le montant du crédit et le montant des intérêts, formaté avec `<app-money-format>`.
  - Intégrité préservée : aucune logique de calcul côté Angular, `capitalAmount` et `installmentAmount` proviennent exclusivement du backend.
  - Traductions i18n ajoutées : `fr.json` (`"Montant du capital"`), `ar.json` (`"مبلغ أصل الدين"`).
  - Build Angular (`front-citoyen version 2`) vérifié avec succès (`ng build`, 0 erreurs).

- **Étape 3 : Finalisation Angular de la simulation SIC** :
  - **1. Alignement des modèles TypeScript (`paiement-devis.model.ts`)** :
    - Ajout de `durationYears: number;` à l'interface `FacilitySimulationResult`.
    - Typage rendu optionnel/nullable pour `interestRate?: number | null;`, `minimumFirstPayment?: number | null;`, et `quarterlyDetails?: QuarterlyInstallment[];`.
  - **2. Refonte du Store Angular (`paiement-devis.store.ts`)** :
    - Ajout de la méthode `invalidateFacilitySimulation()` qui réinitialise `_simulation`, `_uploadedCommitment`, `_activePaymentId` et `_error` dès que l'usager modifie un paramètre de calcul.
    - Sécurisation de `simulateFacility()` : garde contre les réentrances pendant le calcul (`_calculating`), nettoyage immédiat des simulations obsolètes en cas d'erreur serveur, masquage des erreurs Oracle/techniques vers un message convivial, et callbacks `callbackSuccess` / `callbackError`.
  - **3. Formulaire et Validation (`paiement-devis-page.component.ts`)** :
    - Valeurs initiales alignées : `firstPayment: number | null = 0;`, `durationYears: number | null = 1;`.
    - Suppression intégrale de la règle obsolète `Math.max(400, quote.amount * 0.1)` lors de la sélection du devis.
    - Saisie `step="any"` sur les inputs HTML pour éliminer tout arrondi silencieux par le navigateur ou la lib UI (ex: une saisie de `1.5` est capturée exactement).
    - Validation stricte en temps réel :
      - `firstPayment` : obligatoire, non négatif (0 DT accepté), n'excédant pas le montant TTC du devis sélectionné.
      - `durationYears` : obligatoire, nombre entier strict (`Number.isInteger`), compris entre 1 et 8 ans inclus.
    - Synchronisation sécurisée SIC : drapeau `isProgrammaticUpdate` pour distinguer les frappes manuelles de l'utilisateur (qui invalident la simulation) de la mise à jour programmatique des champs IN OUT retournés par le SIC.
    - Protection double-clic et état du bouton : bouton "Calculer la simulation" désactivé lorsque les champs sont invalides ou pendant l'exécution de la requête (`[loading]="store.calculating()"`).
    - Masquage automatique du bloc d'engagement tant qu'aucune simulation valide n'est disponible.
  - **4. Internationalisation i18n (`fr.json` & `ar.json`)** :
    - 6 nouveaux messages de validation localisés en français et en arabe (avec rendu RTL respecté) :
      - `first_payment_required` : "Le premier versement est obligatoire." / "القسط الأول إجباري."
      - `first_payment_negative` : "Le premier versement ne peut pas être négatif." / "لا يمكن أن يكون القسط الأول سالباً."
      - `first_payment_exceeds_quote` : "Le premier versement ne peut pas dépasser le montant du devis." / "لا يمكن أن يتجاوز القسط الأول مبلغ عرض السعر."
      - `duration_required` : "La durée est obligatoire." / "المدة إجبارية."
      - `duration_range` : "La durée doit être comprise entre 1 et 8 ans." / "يجب أن تكون المدة بين 1 و 8 سنوات."
      - `duration_must_be_integer` : "La durée doit être un nombre entier." / "يجب أن تكون المدة عدداً صحيحاً."
  - **5. Validation et Compilation** :
    - `ng build` exécuté sur le portail citoyen avec succès (0 erreurs).
    - Les 13 cas de test fonctionnels et scénarios d'invalidation validés.

## TEMPORAIRE DEV – Simulation facilité hors réseau SIC

> [!WARNING]
> Ce composant est un outillage temporaire de développement. Il ne constitue PAS une fonctionnalité métier finale et doit être supprimé avant la mise en production.

- **Pourquoi elle existe** :
  - En dehors du réseau ou des bureaux ONAS, la base Oracle SIC hébergeant `PK_FACILITE_PAIEMENT.proc_calcul_amortissement` est inaccessible.
  - Afin de débloquer le développement et les tests des étapes ultérieures (génération de l'engagement PDF, consultation, téléchargement, upload de l'engagement signé, workflow d'approbation et interfaces Admin), un injecteur de fixtures factices a été mis en place côté Angular.
  - L'intégrité de la production est strictement préservée : aucun calcul local de substitution n'est implémenté, aucune modification du backend SIC n'est faite, et aucun fallback automatique n'intercepte les vraies erreurs SIC.

- **Fichiers concernés** :
  1. [`facility-simulation.dev-fixture.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/fixtures/facility-simulation.dev-fixture.ts) :
     - Constantes financières de test fixes : `CreditAmount: 777.800`, `CapitalAmount: 111.114`, `InterestAmount: 11.111`, `InstallmentCount: 7`, `InstallmentAmount: 122.225`.
     - Fonction pure `createDevFacilitySimulation(totalAmount, firstPaymentAmount, durationYears)` sans aucun calcul financier local.
  2. [`paiement-devis.store.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/store/paiement-devis.store.ts) :
     - Méthode `applyDevFacilitySimulation(simulation)` appliquant directement le résultat dans le signal `_simulation` sans muter arbitrairement l'état interne.
  3. [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) :
     - Propriété de garde `readonly isDevEnvironment = !environment.production;`.
     - Bloc d'outillage DEV dans le template conditionné par `@if (isDevEnvironment)` (exclu des builds production).
     - Bouton secondaire "Simulation DEV" avec badge `DEV` et style d'outillage différencié.
     - Méthode `onDevSimulateFacility()` respectant les validations de l'Étape 3 et invalidant le résultat en cas de modification des saisies.

- **Comment l'utiliser** :
  1. Lancer l'application citoyenne en mode développement (`ng serve`).
  2. Sélectionner un devis éligible aux facilités.
  3. Renseigner le premier versement (>= 0 et <= devis TTC) et la durée (1 à 8 ans).
  4. Cliquer sur "Simulation DEV" : les données de test sont injectées instantanément dans le store et le récapitulatif standard s'affiche.
  5. Modifier l'un des deux champs : la simulation s'invalide immédiatement (carte masquée).
  6. Le bouton officiel "Calculer la simulation" reste 100% opérationnel pour appeler le vrai backend et Oracle SIC.

- **TODO obligatoire de suppression avant livraison** :
  - Rechercher et supprimer tous les blocs annotés :
    `// TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY`
  - Supprimer le fichier `facility-simulation.dev-fixture.ts`.

## Facilité de paiement V5 – Étape 4A : Lettre d'engagement PDF Angular (Génération + Consultation + Téléchargement)

- **Objectif de l'étape** :
  - Permettre au citoyen, après calcul d'une simulation valide (qu'elle soit issue du SIC réel ou de la simulation DEV locale), de :
    1. Générer la lettre d'engagement officielle au format PDF directement côté client Angular.
    2. Consulter immédiatement la lettre générée au sein de l'application via une fenêtre de prévisualisation intégrée.
    3. Télécharger le fichier PDF sous un nommage standardisé basé sur la référence du dossier.
  - Découpler complètement la génération PDF de l'ancien endpoint backend (qui écrivait un faux fichier texte mocké sur le disque serveur).
  - Maintenir bloqués le téléversement de l'engagement signé et la validation finale du premier versement (réservés à l'Étape 4B).

- **Bibliothèque PDF utilisée** :
  - **`jsPDF`** (^4.2.1) installée et intégrée dans le projet Angular.
  - La génération produit un véritable PDF vectoriel et textuel, sans capture d'écran, sans canvas intermédiaire et sans recours à `window.print`.

- **Architecture & Service dédié** :
  - Service créé : [`FacilityCommitmentPdfService`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/facility-commitment-pdf.service.ts).
  - Responsabilités exclusives du service :
    - Réception des métadonnées (dossier, devis, identité du citoyen issue de `AuthStore`).
    - Consommation des résultats financiers **exclusivement** depuis `FacilitySimulationResult` (`totalAmount`, `firstPaymentAmount`, `durationYears`, `creditAmount`, `capitalAmount`, `interestAmount`, `installmentCount`, `installmentAmount`).
    - **Aucun calcul financier local** : même le montant d'une échéance provient directement de la simulation.
    - Formatage monétaire strict à 3 décimales tunisiennes via `formatTnd()` (ex: `122,225 DT`, `0,000 DT`).
    - Chargement asynchrone et incrustation du logo officiel ONAS (`assets/images/onas-logo.png`) avec repli gracieux textuel en cas d'indisponibilité.
    - Production du document A4 portrait et restitution d'un `Blob` `application/pdf`.
    - Fourniture d'un nom de fichier assaini (`getCommitmentFileName(numeroDemande)` -> ex: `Engagement_Paiement_BR-202608-0001.pdf`).

- **Modèle et contenu du document (Étape 4A.2 - Modèle officiel ONAS arabe)** :
  > [!NOTE]
  > Modèle ONAS arabe fourni et utilisé comme référence pour la génération de la lettre d'engagement.

  - **Document de référence officiel** : `Engagement de paiement(1).pdf` (modèle administratif officiel ONAS en arabe).
  - **Structure reproduite fidèlement** :
    - Cadre périphérique rectangulaire noir (0.4mm) encadrant toute la page A4 portrait.
    - En-tête institutionnel arabe officiel :
      - Droite : République Tunisienne, Ministère des Affaires Locales et de l'Environnement, Office National de l'Assainissement (32 rue Hédi Nouira Tunis 1001, tél: 71343200, fax: 71350411, N° vert: 1820).
      - Centre : Incrustation du logo officiel ONAS (`assets/images/onas-logo.png`).
      - Gauche : Direction régionale (`الإدارة الجهوية`) et District (`دائرة`) avec téléphone.
    - Titre administratif centré : `إلتزام رقم: {numeroDemande}`.
    - Bloc d'identification citoyen et bien (4 lignes RTL) :
      - Nom et prénom (`إني الممضي (ة) أسفله : ...`)
      - Adresse de résidence (`القاطن (ة) بـ: ...`)
      - Adresse du bien raccordé (`المالك (ة) للعقار الكائن بـ: ...`)
      - Référence abonnement SONEDE (`مرجع الاشتراك بالشركة الوطنية للاستغلال و توزيع المياه : ...`)
    - Visas réglementaires officiels : Décret n° 2050 de l'année 1994 (modifié par décret n° 1534 de 2001) et arrêté du Ministre de l'Environnement du 12 novembre 1996 (modifié le 27 juin 2001).
    - **الفصل الأول (Article 1) & Échéancier financier** :
      - Engagement de paiement des travaux de branchement.
      - Montants clés alignés : Montant global (`المبلغ الجملي`), Premier versement (`الدفعة الأولى`), Montant restant (`المبلغ المتبقي`).
      - Modalités : Paiement trimestriel, nombre de trimestres/échéances (`لمدة {installmentCount} ثلاثية`), mention légale de la durée maximale de 8 ans.
      - Montant d'une échéance (`فيكون مقدار القسط الواحد: {installmentAmount} .`).
      - Mentions officielles : `بلسان القلم : ....................` et `وذلك حسب البيان التالي :`.
      - **Tableau financier à 3 colonnes (RTL)** :
        - Colonne droite : Part Capital (`الأصل` -> `simulation.capitalAmount`)
        - Colonne centrale : Part Intérêts (`الفائدة` -> `simulation.interestAmount`)
        - Colonne gauche : Montant de l'échéance (`الجملة` -> `simulation.installmentAmount`)
    - **الفصول الترتيبية (Articles 2, 3 et 4)** :
      - *الفصل الثاني* : Prélèvement des échéances via les factures SONEDE pour le compte de l'ONAS et exigibilité immédiate de la totalité de la dette en cas de défaillance.
      - *الفصل الثالث* : Obligation d'informer le nouvel acquéreur en cas de vente du bien immobilier pour la continuité du remboursement.
      - *الفصل الرابع* : Prise en charge des frais de notification et de poursuites judiciaires en cas d'inexécution.
    - **Zone de signature et de validation** :
      - `حرر بـــــــــ {district} في {date}`
      - `الإمضاء` avec espace réservé à la signature et aux cachets administratifs.

  - **Solution technique Police Arabe & RTL** :
    - Police embarquée : TrueType `assets/fonts/arial.ttf` (police officielle utilisée par l'ONAS) chargée dynamiquement et convertie en base64 pour `doc.addFileToVFS()`.
    - Moteur Bidi / RTL : Algorithme de réordonnancement de tokens et miroir des délimiteurs (parenthèses, crochets, guillemets) garantissant un texte arabe cursif parfait, sans inversion de lettres, sans lettres isolées et sans rupture.
    - Multi-lignes : Rendu contrôlé via `renderRtlParagraph` pour respecter les retraits et les largeurs de bloc.

  - **Cartographie des données** :
    - **Données dynamiques actives** : `numeroDemande`, `citizenName`, `citizenAddress`, `propertyAddress`, `simulation.totalAmount`, `simulation.firstPaymentAmount`, `simulation.creditAmount`, `simulation.capitalAmount`, `simulation.interestAmount`, `simulation.installmentCount`, `simulation.installmentAmount`.
    - **Données manquantes / placeholders** : Référence abonnement SONEDE, Direction régionale et District sont affichés sous forme de pointillés institutionnels propres (`....................`) sans modifier le backend.

- **Intégration UI & Cycle de vie (`paiement-devis-page.component.ts`)** :
  - **Avant simulation** : bloc d'engagement masqué.
  - **Après simulation valide** : bouton `[ Générer la lettre d'engagement ]` avec spinner PrimeNG pendant la compilation PDF (`generatingCommitmentPdf`).
  - **Après génération** : bandeau de confirmation `✓ Lettre d'engagement prête` et affichage des deux boutons d'action :
    - `[ Consulter ]` : ouvre le dialogue PrimeNG existant avec prévisualisation `iframe` plein écran et bouton "Ouvrir dans un nouvel onglet".
    - `[ Télécharger ]` : télécharge directement le `Blob` en mémoire sous le nom `Engagement_Paiement_{numeroDemande}.pdf`.
  - **Invalidation immédiate** :
    - Toute modification du premier versement, de la durée, du devis ou de la simulation appelle `clearCommitmentPdf()`.
    - `commitmentPdfUrl` est libéré via `URL.revokeObjectURL()` pour prévenir les fuites de mémoire.

- **Validation des Builds** :
  - `ng build` (production) : **Succès (0 erreur de compilation, 0 erreur TypeScript)**.
  - Aucun upload de fichier ni validation de paiement prématurée n'ont été activés à cette étape.

---

## 34. Facilité de paiement V5 — ÉTAPE 4B : Dépôt de la lettre d'engagement signée (Citoyen + Backend)

### Contexte & Objectifs
L'Étape 4B met en place le flux complet de dépôt, sécurisation, stockage, persistance et consultation de la lettre d'engagement signée par le citoyen pour une demande de facilité de paiement sur devis de branchement :
1. **Dépôt par le citoyen** de la lettre signée sous format PDF (max 5 Mo).
2. **Contrôles de sécurité stricts côté backend** (authentification, vérification des droits/propriété, intégrité PDF).
3. **Stockage physique structuré et traçabilité** sur le serveur.
4. **Association à la transaction de paiement et à la demande**.
5. **Persistance et prise en charge du rechargement de page** (`GetQuoteContextAsync`).
6. **Détection d'invalidation (stale detection)** si la simulation est modifiée.
7. **Conditionnement du bouton final du récapitulatif**, qui reste désactivé tant qu'un engagement signé valide n'est pas enregistré.

---

### Réalisations Techniques Backend (.NET)

1. **Modèles de données & DTOs** :
   - [`PaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/PaymentDtos.cs) :
     - Création de `FacilityCommitmentDto` (Id, DemandeId, QuoteId, FileName, ContentType, Size, UploadedAtUtc, Status, FirstPaymentAmount, DurationYears).
     - Ajout de la propriété `FacilityCommitment` dans `PaymentQuoteContextDto`.
   - [`PaymentTransaction.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/PaymentTransaction.cs) :
     - Ajout de `DurationYears` dans `FacilitySimulationSnapshot`.

2. **Interface Service Métier** :
   - [`IPaiementDevisService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/PaiementDevis/IPaiementDevisService.cs) :
     - `UploadFacilityCommitmentByQuoteAsync(...)`
     - `GetFacilityCommitmentDocumentByQuoteAsync(...)`
     - `GetFacilityCommitmentStatusByQuoteAsync(...)`

3. **Implémentation Métier & Sécurité** :
   - [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) :
     - **Vérifications de sécurité obligatoires** :
       - Authentification de l'utilisateur (`username` non vide).
       - Vérification de propriété : `demand.Usr == username` (rejet `UnauthorizedAccessException` / `KeyNotFoundException` en cas de non-concordance).
       - Validation du devis ciblé (`targetQuote` existant pour la prestation).
       - Extension de fichier strictement `.pdf` (insensible à la casse).
       - Type MIME strictement `application/pdf`.
       - Taille maximale strictement bornée à 5 Mo (5 * 1024 * 1024 octets).
       - Protection anti-path-traversal : validation du nom de fichier nettoyé via `Path.GetFileName`.
       - Vérification des magic bytes PDF réels (`%PDF-` / `0x25, 0x50, 0x44, 0x46, 0x2D`) dans le flux binaire via `HasPdfMagicBytes`.
     - **Stockage physique** :
       - Répertoire dédié : `{UploadRootPath}/ONAS_PORTAIL/PAYMENT/{numeroDemande}/`.
       - Nom de fichier serveur sécurisé et unique : `engagement_signed_{Guid:N}.pdf`.
       - Chemin relatif enregistré : `/uploads/ONAS_PORTAIL/PAYMENT/{numeroDemande}/{storedFileName}`.
     - **Remplacement de document** :
       - En cas de nouveau dépôt sur le même devis, l'ancien fichier physique est automatiquement supprimé du disque.
     - **Capture et traçabilité** :
       - Stockage des métadonnées dans `tx.CommitmentDocument` avec `Code = "FACILITY_COMMITMENT_SIGNED"`.
       - Snapshot de simulation figé : `TotalAmount`, `FirstPaymentAmount`, `DurationYears`, `CreditAmount`, `InstallmentCount`.
       - Transition d'état : `tx.Status = PaymentStatus.AwaitingFirstInstallment`.
       - Traçabilité dans l'historique de la demande (`demand.Historique.Add(...)`) avec date UTC et login citoyen.
     - **Support du rechargement de page** :
       - `GetQuoteContextAsync` recherche toute transaction de facilité existante avec un document d'engagement et peuple `context.FacilityCommitment`.

4. **Contrôleur API** :
   - [`PaiementDevisController.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/PaiementDevis/PaiementDevisController.cs) :
     - `POST /api/paiement/devis/{quoteId}/facility/commitment` : dépôt multipart avec validation complète.
     - `GET /api/paiement/devis/{quoteId}/facility/commitment` : streaming sécurisé du PDF déposé (support de l'affichage `inline` et du téléchargement).
     - `GET /api/paiement/devis/{quoteId}/facility/commitment/status` : récupération de l'état du document.

---

### Réalisations Techniques Frontend (Angular 21)

1. **Modèle de données & Services** :
   - [`paiement-devis.model.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/models/paiement-devis.model.ts) :
     - Interface `FacilityCommitmentDto`.
     - Ajout de `facilityCommitment?: FacilityCommitmentDto` dans `PaymentQuoteContext`.
   - [`paiement-devis.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/paiement-devis.service.ts) :
     - Méthodes `uploadFacilityCommitmentByQuote`, `getFacilityCommitmentDocumentByQuote`, `getFacilityCommitmentStatusByQuote`.

2. **Gestion d'état réactive (Signal Store)** :
   - [`paiement-devis.store.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/store/paiement-devis.store.ts) :
     - Signaux d'état : `facilityCommitment`, `uploadingCommitment`, `commitmentError`.
     - Computed `hasValidSignedCommitment` : vérifie la présence du document ET sa concordance exacte avec la simulation active (`firstPaymentAmount` et `durationYears`).
     - Computed `isCommitmentStale` : détecte si la simulation a été modifiée après un dépôt préalable.
     - Computed `canValidateFacility` : lié à `hasValidSignedCommitment() && isQuotePayable()`.
     - Actions : `loadContext` restaure le document existant, `selectQuote` filtre selon le devis, `uploadSignedCommitmentByQuote` enregistre le fichier.

3. **Interface Utilisateur Citoyen** :
   - [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) :
     - **Zone de dépôt dédiée (Étape 4B)** sous les boutons de génération de lettre :
       - Zone de téléversement (drag & drop ou sélecteur) acceptant exclusivement `.pdf` (max 5 Mo).
       - Contrôle de validation immédiat avec affichage de la taille formatée (`formatFileSize`).
       - Bouton `[ Déposer la lettre signée ]` avec état de chargement (`uploadingCommitment`).
       - En cas de document enregistré : carte visuelle de confirmation verte avec nom du fichier, taille, bouton `[ Consulter ]` (ouverture dans le visualiseur sécurisé via streaming backend) et bouton `[ Remplacer ]` (permettant un nouveau dépôt nettoyant l'ancien).
       - Bannière d'alerte orange de péremption (`commitment_stale_warning`) si l'usager recalcule la simulation avec de nouveaux paramètres.
     - **Bouton Final du Récapitulatif** :
       - Conditionné à `store.hasValidSignedCommitment()`.
       - Reste désactivé tant qu'aucun document valide n'est déposé, avec message indicatif : *"Veuillez déposer la lettre d'engagement signée avant de poursuivre."*.
       - S'adapte au montant du 1er versement : *"Valider la facilité et payer le 1er versement"* (si 1er versement > 0 DT) ou *"Valider la facilité"* (si 1er versement = 0 DT).
     - **Prise en charge complète** du cas 1er versement = 0 DT et de la simulation DEV (SIC locale hors-ligne).

4. **Internationalisation (i18n)** :
   - Clés complètes en français et en arabe dans [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) et [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json).

---

### Vérifications et Validation des Builds
- **Backend .NET (`dotnet build`)** : Succès (0 erreur, 0 avertissement bloquant).
- **Backend Tests (`dotnet test`)** : **55 tests passés avec succès (0 échec)**, incluant les nouveaux tests unitaires pour la validation des magic bytes, de la taille maximale (5 Mo) et de la persistance de l'engagement.
- **Frontend Angular (`npm run build`)** : Succès (0 erreur de compilation).
- Périmètre préservé : aucun workflow d'administration ni paiement ClickToPay prématuré n'a été introduit.

---

## 17. Étape 5 : Validation définitive de la facilité de paiement et transmission vers l'Administration

### Contexte et Objectifs
L'Étape 5 clôture le parcours de souscription à la facilité de paiement côté citoyen. Une fois la simulation SIC effectuée et la lettre d'engagement officielle ONAS signée et téléversée par l'usager, le citoyen valide définitivement son choix via le bouton **"Valider la facilité"**.
L'objectif central était d'aligner le cycle de vie de la demande de branchement sur l'exact même état standardisé que les autres paiements validés (Virement bancaire, CCP, ClickToPay en ligne), garantissant une transition immédiate et transparente vers l'espace Administration sans créer d'état exotique ou de rupture de workflow.

---

### Réalisations Techniques Backend (.NET 6 / C#)

1. **Modèle de données & DTOs** :
   - [`PaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/PaymentDtos.cs) :
     - Ajout du DTO `FacilityValidationResultDto` :
       - `Success` (bool)
       - `DemandeId` (string)
       - `QuoteId` (string)
       - `TransactionId` (string)
       - `NumeroDemande` (string)
       - `Etat` (string, valeur `"10"`)
       - `StatutPaiement` (string, valeur `"PAID"`)
       - `ValidatedAtUtc` (DateTime)
       - `Message` (string)
       - `TotalAmount`, `FirstPaymentAmount`, `DurationYears`, `InstallmentCount`, `InstallmentAmount`

2. **Interface & Contrat de Service** :
   - [`IPaiementDevisService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/PaiementDevis/IPaiementDevisService.cs) :
     - Définition de `Task<FacilityValidationResultDto> ValidateFacilityByQuoteAsync(string quoteId, string username, CancellationToken cancellationToken = default);`

3. **Logique Métier & Sécurité dans GestionPaiementDevis** :
   - [`GestionPaiementDevis.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/PaiementDevis/GestionPaiementDevis.cs) :
     - **Vérifications de sécurité exhaustives** :
       1. Authentification citoyenne et intégrité de l'identité (`demand.Usr == username`).
       2. Existence de la demande et du devis rattaché (`quoteId`).
       3. Idempotence : si la facilité ou le devis a déjà été validé avec succès, renvoi immédiat du résultat sans doublon d'écriture ni exception.
       4. Recherche de la transaction de facilité active (`PaymentMethod.Facility`) portant l'engagement signé (`CommitmentDocument != null`).
       5. Contrôle physique d'existence du fichier PDF sur le système de fichiers serveur via `File.Exists(filePath)`.
       6. Contrôle de cohérence entre le snapshot de simulation enregistré lors du dépôt et les paramètres de facilité autorisés.
       7. Éligibilité de la demande et statut payable du devis.
     - **Transitions d'état strictes et conformes** :
       - `demand.Etat = BranchementEtats.PaiementConfirme;` (valeur `"10"`)
       - `demand.StatutPaiement = BranchementPaymentStatuses.Paye;` (valeur `"PAID"`)
       - `demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);`
       - `tx.Status = PaymentStatus.Succeeded;`
       - `tx.QuotePaid = true;`
       - `tx.PaidAtUtc = DateTime.UtcNow;`
       - `tx.ExecutionTimestamp = DateTime.UtcNow;`
       - `devis.IsPaid = true;`
     - **Historique & Traçabilité** :
       - Ajout d'une entrée dans `demand.Historique` :
         - `Action = BranchementWorkflowAction.PaymentCompleted`
         - `Acteur = username`
         - `Commentaire = "Validation de la facilité de paiement (1er versement: {FirstPaymentAmount} DT, Durée: {DurationYears} ans)"`
     - **Communication & Notifications** :
       - Clôture automatique de tout fil de relance/discussion de paiement en attente (`thread.Status = Closed`).
       - Génération d'une notification citoyen de confirmation de paiement (`Type = "PAYMENT_SUCCEEDED"`).
     - **Verrouillage strict (Lockout)** :
       - `SimulateFacilityAsync` rejette toute nouvelle tentative de simulation si la demande est déjà à l'état `PaiementConfirme` ou `StatutPaiement == "PAID"`.
       - `UploadFacilityCommitmentByQuoteAsync` rejette tout remplacement ou modification d'engagement signé une fois validé.
     - **Restitution de Contexte (`GetQuoteContextAsync`)** :
       - Popule `context.PaidOfflinePayment` pour `PaymentMethod.Facility` avec la référence du document signé, reflétant le paiement validé au rechargement.

4. **Contrôleur API** :
   - [`PaiementDevisController.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/PaiementDevis/PaiementDevisController.cs) :
     - Endpoint `POST /api/paiement/devis/{quoteId}/facility/validate` avec extraction du nom d'utilisateur connecté via JWT Claims (`User.Identity.Name`).

---

### Réalisations Techniques Frontend (Angular 21)

1. **Modèle & Service** :
   - [`paiement-devis.model.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/models/paiement-devis.model.ts) : Interface TypeScript `FacilityValidationResultDto`.
   - [`paiement-devis.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/paiement-devis.service.ts) : Méthode `validateFacilityByQuote(quoteId: string): Observable<FacilityValidationResultDto>`.

2. **Signal Store (`PaiementDevisStore`)** :
   - [`paiement-devis.store.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/store/paiement-devis.store.ts) :
     - Nouveau signal d'état : `validatingFacility` (boolean).
     - Action asynchrone `validateFacility()` : appelle l'API de validation, met à jour le contexte en cas de succès et gère les erreurs via toast.
     - Condition de validation réactive `canValidateFacility` : dépend de la présence d'un engagement signé valide et non périmé.

3. **Composant UI Citoyen** :
   - [`paiement-devis-page.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts) :
     - **Bouton récapitulatif "Valider la facilité"** :
       - Actif uniquement si la simulation est valide et la lettre d'engagement signée déposée sur le serveur.
       - Spinner et désactivation pendant l'appel (`store.validatingFacility()`).
     - **État de confirmation post-validation** :
       - Bannière de félicitations verte avec icône de succès, récapitulant la validation définitive de la facilité de paiement.
       - Message clair : *"Votre demande a été transmise au service administratif ONAS pour la suite du traitement."*.
       - Désactivation immédiate de tous les contrôles de formulaire (champs de saisie, sliders, boutons de génération ou de remplacement).
       - Bouton de redirection vers le suivi des demandes (`/branchement/suivi`).
     - **Correction UX / i18n constatée** :
       - Remplacement de `{{ 'common.btn_annuler' | translate }}` par `{{ 'btn_annuler' | translate }}` pour afficher proprement *"Annuler"* / *"إلغاء"*.

4. **Traductions (i18n)** :
   - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) & [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json) :
     - Clés ajoutées : `btn_valider_facilite`, `validation_facilite_succes_titre`, `validation_facilite_succes_detail`, `validation_facilite_succes_desc`, `validation_facilite_retour_suivi`, `btn_annuler`.

---

### Vérification de la visibilité côté Administration
- La demande passe à l'état `Etat = "10"` (`PaiementConfirme`) et `StatutPaiement = "PAID"`.
- Dans le portail d'administration (`portail-admin` / `GestionBranchement.cs`), les filtres de recherche et de tableau des demandes de branchement considèrent `StatutPaiement == "PAID" || Etat == "10"` comme une demande entièrement réglée.
- Les actions post-paiement (telles que le traitement de l'autorisation de voirie `StatutVoirie` et la planification des travaux) s'activent normalement.

---

### Tests et Validation des Builds
- **Backend Tests (`dotnet test`)** : **177/177 tests passés avec succès (0 échec, 100%)**.
  - Ajout de 7 tests unitaires ciblés pour l'Étape 5 dans [`PaymentDevisServiceTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/PaymentDevisServiceTests.cs) :
    1. `TestValidateFacilityByQuote_Success` : validation nominale, mise à jour des états `"10"` et `"PAID"`, notification et historique.
    2. `TestValidateFacilityByQuote_WithoutCommitmentDocument_ThrowsInvalidOperation` : rejet si aucun engagement signé n'est présent.
    3. `TestValidateFacilityByQuote_MissingPhysicalFile_ThrowsInvalidOperation` : contrôle physique du fichier sur disque.
    4. `TestValidateFacilityByQuote_WrongUser_ThrowsUnauthorized` : contrôle de propriété de la demande.
    5. `TestValidateFacilityByQuote_Idempotent_WhenAlreadyValidated` : comportement idempotent sans doublon.
    6. `TestUploadFacilityCommitment_LockedOut_WhenDemandAlreadyPaid` : rejet de remplacement d'engagement post-validation.
    7. `TestSimulateFacility_LockedOut_WhenDemandAlreadyPaid` : rejet de re-simulation post-validation.
- **Backend Build (`dotnet build`)** : Succès (0 erreur).
- **Frontend Build (`npm run build`)** : Succès (0 erreur).

---

## 🟢 Facilité de paiement V5 - ÉTAPE 6 : Portail Administration - Consultation de la facilité de paiement et de la lettre d'engagement signée
* **Date de mise à jour :** 29 Septembre 2026
* **Modules concernés :** 
  - `portail-admin/rest-api-admin` (`ObjetMetier`, `IGestionMetier`, `GestionMetier`, `AdminWebApi`, `AdminWebApi.Tests`)
  - `portail-admin/portail-administration` (Angular Front-end, i18n FR/AR)
* **Statut :** Entièrement implémenté, testé et validé (Lecture seule stricte)
* **Description :** Permet aux agents ONAS de consulter les paramètres financiers validés de la facilité de paiement (snapshot immuable issu de la collection `payment_transactions`) ainsi que la lettre d'engagement signée déposée par le citoyen (`FACILITY_COMMITMENT_SIGNED`), avec prévisualisation PDF intégrée et téléchargement sécurisé.

### 1. Architecture Backend & Sécurité (.NET Core)
1. **Modèles & DTOs partagés (`ObjetMetier`) :**
   - [`AdminPaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/AdminPaymentDtos.cs) :
     - `FacilityPaymentAdminDto` : structure de données épurée pour l'administration (montants, échéances, taux d'intérêt, dates, et métadonnées du document).
     - `FacilityCommitmentDocumentAdminDto` : métadonnées sécurisées du document (`Id`, `FileName`, `ContentType`, `Size`, `UploadedAt`, `IsAvailable`). Les chemins physiques internes (`FilePath`, `PhysicalPath`, `UploadRootPath`) ne sont JAMAIS exposés.
2. **Couche Métier (`GestionMetier`) :**
   - [`IAdminPaymentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/PaiementDevis/IAdminPaymentService.cs) & [`AdminPaymentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/PaiementDevis/AdminPaymentService.cs) :
     - `GetFacilityPaymentByDemandeIdAsync` : lecture directe du `FacilitySimulationSnapshot` de la transaction sans recalcul ni duplication en base. Vérification sécurisée de l'existence physique du fichier pour positionner `IsAvailable`.
     - `GetFacilityCommitmentByDemandeIdAsync` : vérification stricte du code document (`FACILITY_COMMITMENT_SIGNED`), protection anti-directory traversal via `ResolveSecurePath`, et streaming du fichier avec Content-Type et nom de fichier nettoyé.
3. **Contrôleur API (`AdminWebApi`) :**
   - [`BranchementController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs) :
     - Injection de `IAdminPaymentService` avec instanciation sécurisée.
     - `GET /api/Branchement/{id}/facility-payment` : renvoie le DTO complet de la facilité de paiement.
     - `GET /api/Branchement/{id}/facility-payment/commitment?download={bool}` : prévisualisation en ligne (disposition inline) ou téléchargement pièce jointe (attachment).
     - Intégration automatique dans le détail complet de la demande via `BranchementAdminDetailDto.FacilityPayment`.

### 2. Interface Utilisateur & Expérience Agent (`portail-administration`)
1. **Composant Détail (`branchement-detail.component.ts`) :**
   - Insertion de la section **4c. Facilité de paiement (Lecture seule)** :
     - Badge distinctif vert : *"Facilité de paiement validée"* / *"تسهيل دفع مصادق عليه"*.
     - Carte récapitulative des paramètres financiers : montant devis, avance payée, reste à payer, durée (en années : "1 an" / "2 ans"), nombre d'échéances et montant de l'échéance. Tous les montants sont formatés avec 3 décimales (`1.3-3` DT).
     - Bloc document de l'engagement signé : badge de disponibilité, nom de fichier, taille en Ko/Mo, date de dépôt.
     - Boutons d'action : `[Consulter]` (ouvre le PDF dans la visionneuse modale sécurisée) et `[Télécharger]` (téléchargement direct).
     - Gestion d'état indisponible : alerte claire si le document n'est pas disponible sans bloquer le dossier.
2. **Traductions i18n (FR / AR) :**
   - Ajout exhaustif des clés sous `gestion_branchements.facility` dans [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) et [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json). Respect complet du RTL et aucune chaîne brute en dur.

### 3. Tests et Validation
- **Tests unitaires et d'intégration Backend (`dotnet test`) :** **31/31 tests passés avec succès (100%)**.
  - 10 nouveaux tests unitaires automatisés dans [`FacilityPaymentAdminTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi.Tests/FacilityPaymentAdminTests.cs) :
    1. Demande avec facilité validée -> DTO renvoyé contient paramètres financiers et métadonnées.
    2. Montants et échéances renvoyés correspondent exactement au snapshot sans modification ni arrondi.
    3. Demande avec paiement comptant (CASH / WebClickToPay) -> FacilityPayment est null.
    4. Demande sans transaction de paiement -> comportement propre, pas de crash, FacilityPayment null.
    5. Transaction avec document d'engagement présent -> métadonnées complètes, IsAvailable = true, chemins cachés.
    6. Transaction avec document d'engagement absent physiquement -> IsAvailable = false, gestion gracieuse.
    7. Téléchargement document engagement -> stream PDF valide, Content-Type correct, nom de fichier propre.
    8. Téléchargement document inexistant -> FileNotFoundException / 404 propre sans crash serveur.
    9. Demande avec code document invalide (différent de FACILITY_COMMITMENT_SIGNED) -> rejeté avec InvalidOperationException.
    10. Endpoint sécurisé -> accès refusé si non authentifié.
- **Compilation Backend :** `dotnet build AdminWebApi.sln` -> 0 erreur.
- **Compilation Frontend :** `npm run build` -> 0 erreur.
- **Périmètre strict :** Aucun bouton d'action administrative d'approbation/rejet, aucune modification de montant, aucun recalcul SIC.












