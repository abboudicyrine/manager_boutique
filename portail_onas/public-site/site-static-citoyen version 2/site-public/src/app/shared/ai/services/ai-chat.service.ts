import { Injectable } from '@angular/core';
import { Observable, of, delay } from 'rxjs';
import { AiChatRequest, AiChatResponse } from '../models/ai-chat.model';
import { listArrondissement } from '../../utils/listArrondissements';
import { listPrestation } from '../../utils/listPrestations';
import { listTarif } from '../../utils/listTarif';

interface AiChatKnowledgeBase {
    facture: string;
    paiement: string;
    reclamation: string;
    branchement: string;
    contrat: string;
    numero_vert: string;
    directions: string;
    horaires: string;
    services: string;
    tarification: string;
    urgence: string;
    portail: string;
    default: string;
}

@Injectable({
    providedIn: 'root'
})
export class AiChatService {
    private readonly responsesFr: AiChatKnowledgeBase = {
        facture: "Vous pouvez consulter et télécharger vos factures ONAS depuis votre espace client. Munissez-vous de votre numéro de police. Les tarifs dépendent de votre consommation et de l'usage (domestique, administratif, etc.).",
        paiement: "Le paiement peut s'effectuer en ligne via notre portail sécurisé, par virement bancaire ou dans l'un de nos centres d'arrondissement (comme Ariana, Tunis Ville, Bardo, etc.).",
        reclamation: 'Pour toute réclamation technique (débouchage externe) ou commerciale, vous pouvez remplir le formulaire en ligne ou appeler le numéro vert 1820.',
        branchement:
            "La demande de branchement au réseau d'assainissement nécessite : un imprimé ONAS, une autorisation de bâtir et une copie de la dernière facture d'eau. Les conditions incluent la possibilité technique de branchement et le paiement des frais.",
        contrat: 'Pour toute modification de contrat, veuillez vous adresser à votre bureau ONAS local muni de vos justificatifs.',
        numero_vert: "Le numéro vert de la relation client de l'ONAS est le 1820. Il est disponible 24h/24 et 7j/7 pour toute assistance ou réclamation.",
        directions: "L'ONAS dispose de nombreuses directions régionales. Par exemple : Ariana (Av. Hédi Khfacha), Tunis (Rue Mustapha Kamel Ataturk), Sousse (Rue de Constantine), Sfax (Rue Ahmed Aloulou).",
        horaires: "Nos bureaux sont ouverts du lundi au vendredi de 08h00 à 14h30. Le centre d'appel 1820 reste disponible 24h/24.",
        services: "Nous proposons divers services : branchement au réseau, débouchage externe, attestation d'inexistence de réseaux, et convention pour le déversement des eaux usées industrielles.",
        tarification: 'Les tarifs sont structurés par usage : Domestique (habitation), Touristique, Industriel, Commercial/Professionnel et Administratif. Chaque usage a son propre barème de redevances fixes et variables.',
        urgence: "En cas d'urgence comme un débouchage externe nécessaire sur le réseau public, contactez immédiatement le 1820.",
        portail: "Le portail ONAS vous permet d'accéder à votre espace client, de suivre vos demandes de prestations et de payer vos factures en ligne.",
        default: "Je suis l'assistant virtuel ONAS. Je peux vous renseigner précisément sur nos prestations (branchement, débouchage), nos tarifs (domestique, pro), nos adresses (directions régionales) ou le numéro vert 1820."
    };

    private readonly responsesAr: AiChatKnowledgeBase = {
        facture: 'يمكنكم الاطلاع على فواتيركم وتنزيلها من خلال فضاء الحريف الخاص بكم. يرجى الاستظهار برقم الاشتراك. المعاليم تعتمد على كمية الاستهلاك ونوع الاستعمال.',
        paiement: 'يمكنكم الدفع عبر الإنترنت من خلال بوابتنا المؤمنة، أو عبر تحويل بنكي، أو في أحد مكاتبنا المحلية (مثل أريانة، تونس المدينة، باردو، إلخ).',
        reclamation: 'لأي شكوى فنية (إزالة سدادة خارجية) أو تجارية، يمكنكم تعمير الاستمارة عبر الإنترنت أو الاتصال بالرقم الأخضر 1820.',
        branchement: 'يتطلب مطلب الربط بشبكة التطهير: مطبوعة الديوان، رخصة بناء، ونسخة من آخر فاتورة ماء. الشروط تشمل توفر إمكانية الربط ودفع المصاريف.',
        contrat: 'لأي تعديل في العقد، يرجى التوجه إلى مكتب التطهير المحلي الخاص بكم مع الوثائق اللازمة.',
        numero_vert: 'الرقم الأخضر لعلاقات حريف الديوان الوطني للتطهير هو 1820، متوفر 24 ساعة/24 و 7 أيام/7.',
        directions: 'يوفر الديوان إدارات جهوية عديدة. مثال: أريانة (شارع الهادي خفشة)، تونس (نهج مصطفى كمال أتاتورك)، سوسة (نهج قسنطينة)، صفاقس (نهج أحمد علولو).',
        horaires: 'تفتح مكاتبنا من الاثنين إلى الجمعة من الساعة 08:00 صباحاً إلى الساعة 14:30 بعد الزوال. مركز النداء 1820 يبقى متاحاً 24/24.',
        services: 'تشمل خدماتنا: الربط بالشبكة، إزالة سدادة خارجية، شهادة في عدم وجود تجهيزات تطهير، واتفاقيات سكب المياه الصناعية.',
        tarification: 'تتوزع التعريفات حسب الاستعمال: منزلي، سياحي، صناعي، تجاري/مهني، وإداري. لكل نوع استعمال معلوم قار ومتغير خاص به.',
        urgence: 'في حالة الطوارئ مثل الحاجة لإزالة سدادة خارجية بالشبكة العمومية، اتصل فوراً بالرقم 1820.',
        portail: 'تسمح لكم بوابة الديوان بالوصول إلى فضاء الحريف، متابعة مطالب الخدمات وخلاص فواتيركم عبر الإنترنت.',
        default: 'أنا مساعدك الافتراضي. يمكنني إرشادك بدقة بخصوص خدماتنا (الربط، إزالة السدادات)، التعريفات (منزلي، مهني)، عناويننا (الإدارات الجهوية) أو الرقم الأخضر 1820.'
    };

    sendMessage(request: AiChatRequest): Observable<AiChatResponse> {
        const message = request.message.toLowerCase();
        const lang = request.language;
        let answer = '';

        if (lang === 'ar') {
            answer = this.getAnswer(message, this.responsesAr);
        } else {
            answer = this.getAnswer(message, this.responsesFr);
        }

        return of({ answer }).pipe(delay(800));
    }

    private getAnswer(message: string, responses: AiChatKnowledgeBase): string {
        const msg = message.toLowerCase();

        if (msg.includes('facture') || msg.includes('فاتورتي') || msg.includes('الفاتورة') || msg.includes('فاتورة')) return responses.facture;
        if (msg.includes('paiement') || msg.includes('دفع') || msg.includes('خلاص') || msg.includes('الخلاص')) return responses.paiement;
        if (msg.includes('reclamation') || msg.includes('réclamation') || msg.includes('شكوى') || msg.includes('سدادة') || msg.includes('bouchon')) return responses.reclamation;
        if (msg.includes('branchement') || msg.includes('ربط')) return responses.branchement;
        if (msg.includes('contrat') || msg.includes('عقد')) return responses.contrat;
        if (msg.includes('numero vert') || msg.includes('numéro vert') || msg.includes('1820') || msg.includes('الرقم الأخضر') || msg.includes('رقم 1820')) return responses.numero_vert;
        if (msg.includes('direction') || msg.includes('إدارة') || msg.includes('ادارة') || msg.includes('adresse') || msg.includes('عنوان')) return responses.directions;
        if (msg.includes('horaire') || msg.includes('وقت') || msg.includes('توقيت') || msg.includes('فتح')) return responses.horaires;
        if (msg.includes('service') || msg.includes('خدمة') || msg.includes('خدمات') || msg.includes('prestation')) return responses.services;
        if (msg.includes('tarif') || msg.includes('معاليم') || msg.includes('تعريفة') || msg.includes('التعريفات')) return responses.tarification;
        if (msg.includes('urgence') || msg.includes('طوارئ') || msg.includes('مشكل') || msg.includes('فيضان')) return responses.urgence;
        if (msg.includes('portail') || msg.includes('espace') || msg.includes('بوابة') || msg.includes('فضاء')) return responses.portail;

        return responses.default;
    }
}
