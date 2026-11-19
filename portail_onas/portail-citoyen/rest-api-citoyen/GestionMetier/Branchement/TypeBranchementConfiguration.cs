using ObjetMetier.Branchement;
using IGestionMetier.Branchement;
using GMF.GestionMetierGmf.Branchement;
using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Text.Json;
using ObjetMetier;

namespace GestionMetier.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public static class TypeBranchementConfiguration
    {
        private static readonly string SeedJson = @"[
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""PARTICULIER"",
    ""CodeType"": ""INDIVIDUEL_ONAS"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""Copie de la pièce d'identité (CIN)"",
        ""LibelleAr"": ""نسخة من بطاقة التعريف الوطنية"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""PARTICULIER"",
    ""CodeType"": ""INDIVIDUEL_SONEDE"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""Copie de la pièce d'identité (CIN)"",
        ""LibelleAr"": ""نسخة من بطاقة التعريف الوطنية"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""INDUSTRIEL_TOURISTIQUE"",
    ""CodeType"": ""INDUSTRIEL_TOURISTIQUE"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du représentant légal"",
        ""LibelleAr"": ""بطاقة تعريف الممثل القانوني"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges"",
        ""LibelleAr"": ""دفتر الشروط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_RESEAU_INTERNE"",
        ""Libelle"": ""Plan du réseau interne d'assainissement"",
        ""LibelleAr"": ""مثال الشبكة الداخلية للتطهير"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DOSSIER_PLAN_OUVRAGE"",
        ""Libelle"": ""Dossier de plans des ouvrages de prétraitement"",
        ""LibelleAr"": ""ملف أمثلة منشآت المعالجة الأولية"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ACCORD_ANPE"",
        ""Libelle"": ""Approbation de l'Agence Nationale de Protection de l'Environnement (ANPE)"",
        ""LibelleAr"": ""موافقة الوكالة الوطنية لحماية المحيط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""RAPPORT_TECHNIQUE"",
        ""Libelle"": ""Rapport technique sur la nature des rejets"",
        ""LibelleAr"": ""تقرير فني حول نوعية السوائل المنسكبة"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""BON_COMMANDE"",
    ""CodeType"": ""BON_COMMANDE"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du représentant légal"",
        ""LibelleAr"": ""بطاقة تعريف الممثل القانوني"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges"",
        ""LibelleAr"": ""دفتر الشروط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_RESEAU_INTERNE"",
        ""Libelle"": ""Plan du réseau interne d'assainissement"",
        ""LibelleAr"": ""مثال الشبكة الداخلية للتطهير"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DOSSIER_PLAN_OUVRAGE"",
        ""Libelle"": ""Dossier de plans des ouvrages de prétraitement"",
        ""LibelleAr"": ""ملف أمثلة منشآت المعالجة الأولية"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ACCORD_ANPE"",
        ""Libelle"": ""Approbation de l'Agence Nationale de Protection de l'Environnement (ANPE)"",
        ""LibelleAr"": ""موافقة الوكالة الوطنية لحماية المحيط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""RAPPORT_TECHNIQUE"",
        ""Libelle"": ""Rapport technique sur la nature des rejets"",
        ""LibelleAr"": ""تقرير فني حول نوعية السوائل المنسكبة"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      },
      {
        ""Code"": ""BON_COMMANDE"",
        ""Libelle"": ""Bon de commande des travaux"",
        ""LibelleAr"": ""إذن بالتزود بالأشغال"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""LOTISSEMENT"",
    ""Categorie"": ""LOTISSEMENT"",
    ""CodeType"": ""LOTISSEMENT_GEN"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du promoteur ou représentant"",
        ""LibelleAr"": ""بطاقة تعريف الباعث أو الممثل"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges du lotissement signé"",
        ""LibelleAr"": ""دفتر الشروط للتقسيم المصادق عليه"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ATTESTATION_POSSIBILITE_RACCORDEMENT"",
        ""Libelle"": ""Attestation de possibilité d'assainissement / raccordement"",
        ""LibelleAr"": ""شهادة إمكانية التطهير"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_ETUDE"",
        ""Libelle"": ""Plan d'étude d'assainissement approuvé"",
        ""LibelleAr"": ""مثال دراسة التطهير المصادق عليها"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""REGISTRE_COMMERCE"",
        ""Libelle"": ""Extrait de Registre National des Entreprises (RNE)"",
        ""LibelleAr"": ""مستخرج من السجل الوطني للمؤسسات"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PREMIERE_ETUDE_BRANCHEMENT"",
        ""Libelle"": ""Première étude de branchement"",
        ""LibelleAr"": ""دراسة أولية للربط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": true,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""PARTICULIER"",
    ""CodeType"": ""SIMPLE_PART"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""Copie de la pièce d'identité (CIN)"",
        ""LibelleAr"": ""نسخة من بطاقة التعريف الوطنية"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PROPRIETE"",
        ""Libelle"": ""Titre de propriété / Attestation d'appartenance"",
        ""LibelleAr"": ""سند ملكية أو شهادة حوز"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_SITUATION"",
        ""Libelle"": ""Plan de situation de l'immeuble"",
        ""LibelleAr"": ""مثال موقع العقار"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      },
      {
        ""Code"": ""BON_COMMANDE"",
        ""Libelle"": ""Bon de commande des travaux"",
        ""LibelleAr"": ""إذن بالتزود بالأشغال"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""COMMERCIAL"",
    ""CodeType"": ""SIMPLE_PROF"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du représentant légal"",
        ""LibelleAr"": ""بطاقة تعريف الممثل القانوني"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PROPRIETE"",
        ""Libelle"": ""Titre de propriété ou contrat de bail"",
        ""LibelleAr"": ""سند ملكية أو عقد كراء"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_SITUATION"",
        ""Libelle"": ""Plan de situation de l'immeuble"",
        ""LibelleAr"": ""مثال موقع العقار"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""REGISTRE_COMMERCE"",
        ""Libelle"": ""Extrait de Registre National des Entreprises (RNE)"",
        ""LibelleAr"": ""مستخرج من السجل الوطني للمؤسسات"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges"",
        ""LibelleAr"": ""دفتر الشروط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_RESEAU_INTERNE"",
        ""Libelle"": ""Plan du réseau interne d'assainissement"",
        ""LibelleAr"": ""مثال الشبكة الداخلية للتطهير"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DOSSIER_PLAN_OUVRAGE"",
        ""Libelle"": ""Dossier de plans des ouvrages de prétraitement"",
        ""LibelleAr"": ""ملف أمثلة منشآت المعالجة الأولية"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ACCORD_ANPE"",
        ""Libelle"": ""Approbation de l'Agence Nationale de Protection de l'Environnement (ANPE)"",
        ""LibelleAr"": ""موافقة الوكالة الوطنية لحماية المحيط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""RAPPORT_TECHNIQUE"",
        ""Libelle"": ""Rapport technique sur la nature des rejets"",
        ""LibelleAr"": ""تقرير فني حول نوعية السوائل المنسكبة"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      },
      {
        ""Code"": ""BON_COMMANDE"",
        ""Libelle"": ""Bon de commande des travaux"",
        ""LibelleAr"": ""إذن بالتزود بالأشغال"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""INDUSTRIEL"",
    ""CodeType"": ""INDUSTRIEL"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du représentant légal"",
        ""LibelleAr"": ""بطاقة تعريف الممثل القانوني"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PROPRIETE"",
        ""Libelle"": ""Titre de propriété ou contrat de bail"",
        ""LibelleAr"": ""سند ملكية أو عقد كراء"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_SITUATION"",
        ""Libelle"": ""Plan de situation de l'immeuble"",
        ""LibelleAr"": ""مثال موقع العقار"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""REGISTRE_COMMERCE"",
        ""Libelle"": ""Extrait de Registre National des Entreprises (RNE)"",
        ""LibelleAr"": ""مستخرج من السجل الوطني للمؤسسات"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges"",
        ""LibelleAr"": ""دفتر الشروط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_RESEAU_INTERNE"",
        ""Libelle"": ""Plan du réseau interne d'assainissement"",
        ""LibelleAr"": ""مثال الشبكة الداخلية للتطهير"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DOSSIER_PLAN_OUVRAGE"",
        ""Libelle"": ""Dossier de plans des ouvrages de prétraitement"",
        ""LibelleAr"": ""ملف أمثلة منشآت المعالجة الأولية"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ACCORD_ANPE"",
        ""Libelle"": ""Approbation de l'Agence Nationale de Protection de l'Environnement (ANPE)"",
        ""LibelleAr"": ""موافقة الوكالة الوطنية لحماية المحيط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""RAPPORT_TECHNIQUE"",
        ""Libelle"": ""Rapport technique sur la nature des rejets"",
        ""LibelleAr"": ""تقرير فني حول نوعية السوائل المنسكبة"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PREMIERE_ETUDE_BRANCHEMENT"",
        ""Libelle"": ""Première étude de branchement / Demande d'étude préliminaire"",
        ""LibelleAr"": ""دراسة أولية للربط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      },
      {
        ""Code"": ""BON_COMMANDE"",
        ""Libelle"": ""Bon de commande des travaux"",
        ""LibelleAr"": ""إذن بالتزود بالأشغال"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  },
  {
    ""Nature"": ""SIMPLE_BRANCHEMENT"",
    ""Categorie"": ""TOURISTIQUE"",
    ""CodeType"": ""TOURISTIQUE"",
    ""ListDocumentRequis"": [
      {
        ""Code"": ""CIN"",
        ""Libelle"": ""CIN du représentant légal"",
        ""LibelleAr"": ""بطاقة تعريف الممثل القانوني"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PROPRIETE"",
        ""Libelle"": ""Titre de propriété ou contrat de bail"",
        ""LibelleAr"": ""سند ملكية أو عقد كراء"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_SITUATION"",
        ""Libelle"": ""Plan de situation de l'immeuble"",
        ""LibelleAr"": ""مثال موقع العقار"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""REGISTRE_COMMERCE"",
        ""Libelle"": ""Extrait de Registre National des Entreprises (RNE)"",
        ""LibelleAr"": ""مستخرج من السجل الوطني للمؤسسات"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""FAC_SONEDE"",
        ""Libelle"": ""Dernière facture SONEDE"",
        ""LibelleAr"": ""آخر فاتورة صوناد"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""AUTORISATION_BATIR_RACCORDEMENT"",
        ""Libelle"": ""Autorisation de bâtir pour raccordement"",
        ""LibelleAr"": ""رخصة البناء للربط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""CAHIER_CHARGES"",
        ""Libelle"": ""Cahier des charges"",
        ""LibelleAr"": ""دفتر الشروط"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PLAN_RESEAU_INTERNE"",
        ""Libelle"": ""Plan du réseau interne d'assainissement"",
        ""LibelleAr"": ""مثال الشبكة الداخلية للتطهير"",
        ""IsRequired"": true,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DOSSIER_PLAN_OUVRAGE"",
        ""Libelle"": ""Dossier de plans des ouvrages de prétraitement"",
        ""LibelleAr"": ""ملف أمثلة منشآت المعالجة الأولية"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""ACCORD_ANPE"",
        ""Libelle"": ""Approbation de l'Agence Nationale de Protection de l'Environnement (ANPE)"",
        ""LibelleAr"": ""موافقة الوكالة الوطنية لحماية المحيط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""PREMIERE_ETUDE_BRANCHEMENT"",
        ""Libelle"": ""Première étude de branchement / Demande d'étude préliminaire"",
        ""LibelleAr"": ""دراسة أولية للربط"",
        ""IsRequired"": false,
        ""Stage"": ""INITIAL""
      },
      {
        ""Code"": ""DEMANDE_VOIRIE"",
        ""Libelle"": ""Autorisation d'ouverture de la chaussée (voirie)"",
        ""LibelleAr"": ""رخصة فتح الطريق / رخصة حفر"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      },
      {
        ""Code"": ""BON_COMMANDE"",
        ""Libelle"": ""Bon de commande des travaux"",
        ""LibelleAr"": ""إذن بالتزود بالأشغال"",
        ""IsRequired"": false,
        ""Stage"": ""AFTER_SURVEY""
      }
    ]
  }
]
";

        public static List<TypeBranchement> GetTypes()
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                return JsonSerializer.Deserialize<List<TypeBranchement>>(SeedJson, options) ?? new List<TypeBranchement>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deserializing TypeBranchement seed: {ex.Message}");
                return new List<TypeBranchement>();
            }
        }
    }
}
