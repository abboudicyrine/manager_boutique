export interface Arrondissement {
    Direction: string;
    Arrondissement: string;
    Adresse: string;
    telephone: string;
    fax?: string;
    mail?: string;
    DirectionAr: string;
    ArrondissementAr: string;
    AdresseAr: string;
}

export interface TarifUsage {
    lib_usage_fr: string;
    desc_usage_fr: string;
    lib_usage_ar: string;
    desc_usage_ar: string;
    fichier_fr: string;
    fichier_ar: string;
}

export interface PrestationItem {
    num: string;
    val_fr: string;
    val_ar: string;
    document?: string;
}

export interface Prestation {
    lib_fr: string;
    lib_ar: string;
    pieces_fournir: PrestationItem[];
    conditions_obt: PrestationItem[];
}
