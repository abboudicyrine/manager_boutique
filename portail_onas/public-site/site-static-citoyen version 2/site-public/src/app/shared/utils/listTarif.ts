import { TarifUsage } from '../../core/models/landing.models';

export const listTarif: TarifUsage[] = [
    {
        lib_usage_fr: 'Usage domestique',
        desc_usage_fr: 'Tout usage d’eau potable pour satisfaire exclusivement les besoins d’habitation de l’usager',
        lib_usage_ar: 'الاستعمال المنزلي',
        desc_usage_ar: 'كل استعمال للماء الصالح للشراب لسد حاجيات المستعمل السكنية دون سواها',
        fichier_fr: '1_usage_domestique_fr.png',
        fichier_ar: '1_usage_domestique_ar.png'
    },
    {
        lib_usage_fr: 'Usage touristique',
        desc_usage_fr: 'Tout usage de l’eau à des fins touristiques',
        lib_usage_ar: 'الاستعمال السياحي',
        desc_usage_ar: 'كل إستعمال للماء الصالح للشراب لأغراض سياحية',
        fichier_fr: '2_usage_touristique_fr.png',
        fichier_ar: '2_usage_touristique_ar.png'
    },
    {
        lib_usage_fr: 'Usage industriel ou autres activités polluantes',
        desc_usage_fr: 'tout usage de l’eau à des fins non domestiques et non touristiques',
        lib_usage_ar: 'استعمال صناعي أو أنشطة أخرى ملوثة',
        desc_usage_ar: 'كل استعمال للماء الصالح للشراب لأغراض غير سكنية و سياحية',
        fichier_fr: '3_usage_industriel_polluant_fr.png',
        fichier_ar: '3_usage_industriel_polluant_ar.png'
    },
    {
        lib_usage_fr: 'Usage commercial, professionnel ou autres',
        desc_usage_fr: 'tout usage de l’eau à des fins non domestiques et non touristiques',
        lib_usage_ar: ' استعمال تجاري أو مهني أو لأغراض أخرى',
        desc_usage_ar: 'كل استعمال للماء الصالح للشراب لأغراض غير سكنية و سياحية',
        fichier_fr: '4_usage_commercial_pro_fr.png',
        fichier_ar: '4_usage_commercial_pro_ar.png'
    },
    {
        lib_usage_fr: 'Usage administratif',
        desc_usage_fr: 'tout usage de l’eau à des fins non domestiques et non touristiques',
        lib_usage_ar: 'الاستعمال الإداري',
        desc_usage_ar: 'كل استعمال للماء الصالح للشراب لأغراض غير سكنية و سياحية',
        fichier_fr: '5_usage_administratif_fr.png',
        fichier_ar: '5_usage_administratif_ar.png'
    },
    {
        lib_usage_fr: 'Cas particuliers pour l’usage commercial, professionnel, administratif ou autres',
        desc_usage_fr: '',
        lib_usage_ar: 'الحالات التي تتمتع بامتيازات خاصة',
        desc_usage_ar: '',
        fichier_fr: '6_usage_partic_commerc_adm_fr.png',
        fichier_ar: '6_usage_partic_commerc_adm_ar.png'
    }
];
