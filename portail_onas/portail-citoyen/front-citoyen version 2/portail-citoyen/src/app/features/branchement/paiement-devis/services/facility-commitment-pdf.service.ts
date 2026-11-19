import { Injectable } from '@angular/core';
import { jsPDF } from 'jspdf';
import { FacilitySimulationResult } from '../models/paiement-devis.model';

export interface FacilityCommitmentPdfData {
  numeroDemande: string;
  quoteId?: string;
  quoteReference?: string;
  ownerName?: string;
  ownerCin?: string;
  ownerAddress?: string;
  propertyAddress?: string;
  sonedeReference?: string;
  directionRegionale?: string;
  district?: string;
  dateDemande?: string;
  simulation: FacilitySimulationResult;
  // Deprecated backward-compatible aliases
  citizenName?: string;
  citizenCin?: string;
  citizenAddress?: string;
  citizenPhone?: string;
}

@Injectable({
  providedIn: 'root'
})
export class FacilityCommitmentPdfService {
  private cachedFontNormalBase64: string | null = null;
  private cachedFontBoldBase64: string | null = null;
  private cachedLogoBase64: string | null = null;

  /**
   * Generates the official ONAS payment commitment letter in Arabic (A4 Portrait).
   * Faithful replica of the official ONAS template "Engagement de paiement" (JasperReports).
   * Financial values are strictly sourced from data.simulation (persisted snapshot / SIC).
   * NO local financial calculation is performed.
   */
  public async generateCommitmentPdf(data: FacilityCommitmentPdfData): Promise<Blob> {
    const doc = new jsPDF({
      orientation: 'portrait',
      unit: 'mm',
      format: 'a4'
    });

    // 1. Font Registration (Normal & Bold Arial for native Arabic Unicode support)
    await this.registerFonts(doc);

    // 2. Outer Border Frame (Identical to official ONAS template)
    doc.setLineWidth(0.4);
    doc.setDrawColor(20, 30, 45);
    doc.rect(10, 10, 190, 277);

    // 3. Header Section
    // Central ONAS Logo (un-distorted 667:374 ratio = 1.78342, sharp high resolution)
    const logoBase64 = await this.loadLogoBase64();
    if (logoBase64) {
      try {
        doc.addImage(logoBase64, 'PNG', 88, 12, 34, 19.06);
      } catch (err) {
        console.warn('Logo insertion fallback:', err);
      }
    }

    // Top Right: Ministry & National Identity
    doc.setTextColor(15, 23, 42);
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(10);
    doc.text(this.shapeArabic(doc, 'وزارة الشؤون المحلية والبيئة'), 194, 16.5, { align: 'right' });
    doc.setFontSize(9.5);
    doc.text(this.shapeArabic(doc, 'الديوان الوطني للتطهير'), 194, 21, { align: 'right' });
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8);
    doc.setTextColor(51, 65, 85);
    doc.text(this.shapeArabic(doc, '1001 ء32  نهج نويرة الهادي  تونس'), 194, 25.5, { align: 'right' });
    doc.text(this.shapeArabic(doc, 'الهاتف : 71343200'), 194, 29.5, { align: 'right' });
    doc.text(this.shapeArabic(doc, 'الفاكس : 71350411'), 194, 33.5, { align: 'right' });
    doc.text(this.shapeArabic(doc, 'رقم النداء : 1820'), 194, 37.5, { align: 'right' });

    // Top Left: Direction Régionale & Arrondissement
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(10);
    doc.setTextColor(15, 23, 42);



    // Subtle header separator line
    doc.setDrawColor(210, 218, 226);
    doc.setLineWidth(0.3);
    doc.line(14, 40.5, 196, 40.5);

    // 4. Document Title & Commitment Reference
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(16);
    doc.setTextColor(15, 23, 42);
    doc.text(this.shapeArabic(doc, 'التزام بالدفع'), 105, 48, { align: 'center' });

    doc.setFontSize(11);
    doc.setTextColor(30, 41, 59);
    const refDemande = (data.numeroDemande || '....................').trim();
    //doc.text(this.shapeArabic(doc, `${refDemande} :رقم الالتزام `), 105, 54.5, { align: 'center' });

    // 5. Owner & Property Identification Section (Official ONAS JasperReports Structure)
    // Sourced strictly from Branchement (never user profile!)
    const ownerName = (data.ownerName || data.citizenName || '').trim() || '................................................';
    const propertyAddress = (data.propertyAddress || '').trim() || '................................................';
    const ownerAddress = (data.ownerAddress || data.citizenAddress || propertyAddress || '').trim() || '................................................';
    const sonedeRef = (data.sonedeReference || '').trim() || '................................................';
    const dateDemande = this.formatDateAr(data.dateDemande || new Date());

    let curY = 63;
    doc.setFontSize(9);
    doc.setTextColor(20, 30, 45);

    // Line 1: اني الممضي (ة) أسفله : [Nom complet propriétaire]
    doc.text(this.shapeArabic(doc, `اني الممضي (ة) أسفله : ${ownerName}`), 194, curY, { align: 'right' });

    // Line 2: القاطن (ة) بـ: [Adresse propriétaire]
    curY += 5.2;
    doc.text(this.shapeArabic(doc, `القاطن (ة) بـ: ${ownerAddress}`), 194, curY, { align: 'right' });

    // Line 3: المالك (ة) للعقار الكائن بــ: [Adresse du bien]
    curY += 5.2;
    doc.text(this.shapeArabic(doc, `المالك (ة) للعقار الكائن بــ: ${propertyAddress}`), 194, curY, { align: 'right' });

    // Line 4: مرجع الاشتراك بالشركة الوطنية للاستغلال و توزيع المياه [Référence SONEDE]
    curY += 5.2;
    doc.text(this.shapeArabic(doc, `مرجع الاشتراك بالشركة الوطنية للاستغلال و توزيع المياه ${sonedeRef}`), 194, curY, { align: 'right' });

    // 6. Regulatory Decrees & Intentions
    curY += 6.5;
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8.5);
    doc.setTextColor(30, 41, 59);

    // 2 Lines for demand reference matching official ONAS template
    doc.text(this.shapeArabic(doc, 'أعتزم ربـط عقــاري المشـار إليه أعلاه بالشبكة العمومية للتطهير بناء على مطلب تقدمت به إلى الديوان الوطني للتطهير'), 194, curY, { align: 'right' });
    curY += 4.3;
    doc.text(this.shapeArabic(doc, `. بتاريخ ${dateDemande}`), 194, curY, { align: 'right' });

    curY += 5.5;
    const p2 = 'وبعد إطلاعي على الأمر عدد 2050 لسنة 1994 المؤرخ في 3 أكتوبر 1994 والمتعلق بضبط شروط الربط بالشبكة العمومية للتطهير في مناطق تدخل الديوان الوطني للتطهير كما نقح بالأمر عدد 1534 لسنة 2001 المؤرخ 25 جوان ء.2001';
    curY = this.renderRtlParagraph(doc, p2, 194, curY, 180, 4.3);

    curY += 1.5;
    const p3 = 'وعلى قرار السيد وزير البيئة والتهيئة الترابية المؤرخ في 12 نوفمبر 1996 المتعلق بضبط طرق خلاص مصاريف الربط بالشبكة العمومية للتطهير في مناطق تدخل الديوان الوطني للتطهير .كما نقح بالقرار المؤرخ في 27 جوان 2001 من الأمر المذكور أعلاه.';
    curY = this.renderRtlParagraph(doc, p3, 194, curY, 180, 4.3);

    // 7. Article 1 (الفصل الأول) & Financial Section
    curY += 3;
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9.5);
    doc.setTextColor(15, 23, 42);
    const art1Text = 'الفصل الأول : ألتزم بدفع المبلغ الآتي بيانه إلى الديوان الوطني للتطهير في مقابل إنجاز الأشغال المشار إليها و ذلك على أساس ما يلي';
    curY = this.renderRtlParagraph(doc, art1Text, 194, curY, 180, 4.3);

    // Indented financial lines
    curY += 2;
    const sim = data.simulation;
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(8.5);
    doc.setTextColor(30, 41, 59);
    doc.text(this.shapeArabic(doc, `المبلغ الجملي : ${this.formatTnd(sim.totalAmount)}`), 188, curY, { align: 'right' });
    curY += 5;
    doc.text(this.shapeArabic(doc, `الدفعة الأولى : ${this.formatTnd(sim.firstPaymentAmount)}`), 188, curY, { align: 'right' });
    curY += 5;
    doc.text(this.shapeArabic(doc, `المبلغ المتبقي : ${this.formatTnd(sim.creditAmount)}`), 188, curY, { align: 'right' });

    curY += 6;
    doc.setFont('ArialUnicode', 'normal');
    const installmentCount = sim.installmentCount || 0;
    const scheduleText = `.يدفع الباقي كل ثلاثة أشهر لمدة ${installmentCount} ثلاثيات (المدة القصوى للتسهيلات: 8 سنوات) بزيادة نسبة فائض طبقا لما يجري به العمل في المعاملات المصرفية`;
    curY = this.renderRtlParagraph(doc, scheduleText, 194, curY, 180, 4.3);

    curY += 2;
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(15, 23, 42);
    doc.text(this.shapeArabic(doc, `. فيكون مقدار القسط الواحد: ${this.formatTnd(sim.installmentAmount)}`), 194, curY, { align: 'right' });

    curY += 5;
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8.5);
    doc.setTextColor(51, 65, 85);
    doc.text(this.shapeArabic(doc, ' ............................................................................................................................ ' + ': بلسان القلم'), 194, curY, { align: 'right' });

    curY += 4.5;
    doc.text(this.shapeArabic(doc, ': وذلك حسب البيان التالي'), 194, curY, { align: 'right' });

    // Centered Financial Table (الأصل | الفائدة | الجملة)
    curY += 3;
    const tblX = 35;
    const tblW = 140;
    const colW = tblW / 3;
    const rowH = 6.5;

    doc.setFillColor(241, 245, 249);
    doc.setDrawColor(203, 213, 225);
    doc.setLineWidth(0.3);
    doc.rect(tblX, curY, tblW, rowH, 'FD');
    doc.rect(tblX, curY + rowH, tblW, rowH, 'D');

    doc.line(tblX + colW, curY, tblX + colW, curY + rowH * 2);
    doc.line(tblX + colW * 2, curY, tblX + colW * 2, curY + rowH * 2);

    const cRight = tblX + colW * 2 + colW / 2;
    const cMid = tblX + colW + colW / 2;
    const cLeft = tblX + colW / 2;

    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(15, 23, 42);
    doc.text(this.shapeArabic(doc, 'الأصل'), cRight, curY + 4.5, { align: 'center' });
    doc.text(this.shapeArabic(doc, 'الفائدة'), cMid, curY + 4.5, { align: 'center' });
    doc.text(this.shapeArabic(doc, 'الجملة'), cLeft, curY + 4.5, { align: 'center' });

    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(30, 41, 59);
    doc.text(this.shapeArabic(doc, this.formatTnd(sim.capitalAmount)), cRight, curY + rowH + 4.5, { align: 'center' });
    doc.text(this.shapeArabic(doc, this.formatTnd(sim.interestAmount)), cMid, curY + rowH + 4.5, { align: 'center' });
    doc.setTextColor(30, 41, 59);
    doc.text(this.shapeArabic(doc, this.formatTnd(sim.installmentAmount)), cLeft, curY + rowH + 4.5, { align: 'center' });

    curY += rowH * 2 + 5;

    // 8. Subsequent Articles (Articles 2, 3, 4)
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(15, 23, 42);
    const art2Title = this.shapeArabic(doc, 'الفصل الثاني');
    doc.text(art2Title, 194, curY, { align: 'right' });
    const wArt2 = doc.getTextWidth(art2Title);
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8.5);
    doc.setTextColor(30, 41, 59);
    const art2Text = 'ألتزم بدفع الأقساط التي تحرر الشركة الوطنية لإستغلال وتوزيع المياه قائمة فيها وتتولى قبضها بالحساب الديوان الوطني للتطهير عند حلول أجلها ، وفي صورة إخلالي بهذا الإلتزام أدفع كل الدين التي حل أجلها والتي لم يحل أجلها والمتبقي بذمتي .';
    curY = this.renderRtlParagraph(doc, art2Text, 194 - wArt2 - 2, curY, 180 - wArt2 - 2, 4.3);

    curY += 2.5;
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(15, 23, 42);
    const art3Title = this.shapeArabic(doc, 'الفصل الثالث');
    doc.text(art3Title, 194, curY, { align: 'right' });
    const wArt3 = doc.getTextWidth(art3Title);
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8.5);
    doc.setTextColor(30, 41, 59);
    const art3Text = 'في صورة قيامي ببيع العقار أتعهد بإعلام المالك الجديد لمتابعة تسديد الباقي من الدين.';
    curY = this.renderRtlParagraph(doc, art3Text, 194 - wArt3 - 2, curY, 180 - wArt3 - 2, 4.3);

    curY += 2.5;
    doc.setFont('ArialUnicode', 'bold');
    doc.setFontSize(9);
    doc.setTextColor(15, 23, 42);
    const art4Title = this.shapeArabic(doc, 'الفصل الرابع');
    doc.text(art4Title, 194, curY, { align: 'right' });
    const wArt4 = doc.getTextWidth(art4Title);
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(8.5);
    doc.setTextColor(30, 41, 59);
    const art4Text = 'التزم بدفع كل المصاريف المنجزة عن الإعلامات الإضافية والتتبعات العدلية بسبب إخلالي بما التزمت به.';
    curY = this.renderRtlParagraph(doc, art4Text, 194 - wArt4 - 2, curY, 180 - wArt4 - 2, 4.3);

    // 9. Location, Date & Signature
    curY += 7;
    doc.setFont('ArialUnicode', 'normal');
    doc.setFontSize(9);
    doc.setTextColor(30, 41, 59);
    doc.text(this.shapeArabic(doc, `حرر بـــــــــ`), 190, curY, { align: 'right' });

    doc.setFontSize(10.5);
    doc.text(this.shapeArabic(doc, 'الإمضاء'), 60, curY + 2.5, { align: 'center' });

    // Rendre invisibles uniquement les 2 caractères de positionnement 'ء' (ou 'ن') dans le flux PDF
    // sans altérer la disposition, le calcul de largeur, ni les mots arabes légitimes (النداء، بناء، الإمضاء)
    for (let p = 1; p < doc.internal.pages.length; p++) {
      const pageOps = doc.internal.pages[p];
      if (Array.isArray(pageOps)) {
        for (let i = 0; i < pageOps.length; i++) {
          if (typeof pageOps[i] === 'string') {
            // Occurrence n°1 (Ligne 75) : '32ء' (001600150380) ou '32ن' (0016001503e5) -> '32'
            // Occurrence n°2 (Ligne 142) : 'ء.2001' (00110380) ou 'ن.2001' (001103e5) -> '.2001'
            pageOps[i] = pageOps[i]
              .replace('001600150380', '00160015')
              .replace('0016001503e5', '00160015')
              .replace('00110380', '0011')
              .replace('001103e5', '0011');
          }
        }
      }
    }

    // Output PDF as Blob
    return doc.output('blob');
  }

  /**
   * Generates a sanitized standard file name for the downloaded PDF.
   * e.g. Engagement_Paiement_BR-202608-0001.pdf
   */
  public getCommitmentFileName(numeroDemande?: string): string {
    const cleanRef = (numeroDemande || 'Demande').replace(/[/\\?%*:|"<>]/g, '_');
    return `Engagement_Paiement_${cleanRef}.pdf`;
  }

  /**
   * Presentation helper to format Tunisian Dinar amounts with 3 decimal places and Arabic currency unit 'د'.
   * Performs NO financial calculation. Standard Tunisian official format without internal space.
   */
  public formatTnd(amount: number | null | undefined): string {
    if (amount === null || amount === undefined || isNaN(amount)) {
      return '0,000 د';
    }
    return Number(amount).toFixed(3).replace('.', ',') + ' د';
  }

  /**
   * Presentation helper to display duration in years in Arabic (1..8) grammatically.
   * Performs NO calculation.
   */
  public getDurationYearsAr(years: number | null | undefined): string {
    const y = Number(years);
    switch (y) {
      case 1:
        return 'سنة واحدة';
      case 2:
        return 'سنتان';
      case 3:
        return '3 سنوات';
      case 4:
        return '4 سنوات';
      case 5:
        return '5 سنوات';
      case 6:
        return '6 سنوات';
      case 7:
        return '7 سنوات';
      case 8:
        return '8 سنوات';
      default:
        return y > 0 ? `${y} سنة` : '....................';
    }
  }

  /**
   * Shapes Arabic characters into Unicode presentation glyphs and mirrors brackets.
   */
  public shapeArabic(doc: jsPDF, text: string): string {
    if (!text) return '';
    const mirrored = text
      .replace(/\(/g, '\x01')
      .replace(/\)/g, '(')
      .replace(/\x01/g, ')')
      .replace(/\[/g, '\x02')
      .replace(/\]/g, '[')
      .replace(/\x02/g, ']');
    return doc.processArabic(mirrored);
  }

  /**
   * Shapes label with colon terminator positioned at the logical start in LTR drawing
   * so it appears on the left (end of label) in RTL reading.
   */
  public shapeLabel(doc: jsPDF, label: string): string {
    const clean = label.trim();
    if (clean.endsWith(':')) {
      return this.shapeArabic(doc, ': ' + clean.substring(0, clean.length - 1).trim());
    }
    return this.shapeArabic(doc, label);
  }

  /**
   * Splits and renders a paragraph across multiple lines in RTL right-alignment.
   */
  public renderRtlParagraph(
    doc: jsPDF,
    text: string,
    rightX: number,
    startY: number,
    maxWidth: number,
    lineHeight: number = 4.2
  ): number {
    const processed = this.shapeArabic(doc, text);
    const lines: string[] = typeof doc.splitTextToSize(processed, maxWidth) === 'string'
      ? [doc.splitTextToSize(processed, maxWidth) as string]
      : (doc.splitTextToSize(processed, maxWidth) as string[]);
    let curY = startY;
    lines.forEach((l: string) => {
      doc.text(l, rightX, curY, { align: 'right' });
      curY += lineHeight;
    });
    return curY;
  }

  /**
   * Formats a date into YYYY/MM/DD as used in the official ONAS document.
   */
  private formatDateAr(date: Date | string | null | undefined): string {
    if (!date) return '....................';

    if (typeof date === 'string') {
      const match = date.match(/(\d{2}\/\d{2}\/\d{4})/);
      if (match) {
        return match[1];
      }
    }

    const d = typeof date === 'string' ? new Date(date) : date;

    if (isNaN(d.getTime())) {
      return String(date);
    }

    const day = String(d.getDate()).padStart(2, '0');
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const year = d.getFullYear();

    return `${day}/${month}/${year}`;
  }

  /**
   * Registers both Normal and Bold Arial fonts in jsPDF for Unicode Arabic typography.
   */
  private async registerFonts(doc: jsPDF): Promise<void> {
    const fontNormal = await this.loadFontBase64('arial.ttf');
    if (fontNormal) {
      try {
        doc.addFileToVFS('arial.ttf', fontNormal);
        doc.addFont('arial.ttf', 'ArialUnicode', 'normal');
      } catch (err) {
        console.warn('Normal font registration fallback:', err);
      }
    }

    const fontBold = await this.loadFontBase64('arialbd.ttf');
    if (fontBold) {
      try {
        doc.addFileToVFS('arialbd.ttf', fontBold);
        doc.addFont('arialbd.ttf', 'ArialUnicode', 'bold');
      } catch (err) {
        console.warn('Bold font registration fallback:', err);
      }
    }

    try {
      doc.setFont('ArialUnicode', 'normal');
    } catch {
      // fallback
    }
  }

  /**
   * Loads a TrueType font as Base64 for jsPDF embedding.
   */
  private async loadFontBase64(fontFileName: string): Promise<string | null> {
    if (fontFileName === 'arial.ttf' && this.cachedFontNormalBase64) return this.cachedFontNormalBase64;
    if (fontFileName === 'arialbd.ttf' && this.cachedFontBoldBase64) return this.cachedFontBoldBase64;

    const candidateUrls = [
      `assets/fonts/${fontFileName}`,
      `/assets/fonts/${fontFileName}`
    ];
    for (const url of candidateUrls) {
      try {
        const response = await fetch(url);
        if (response.ok) {
          const blob = await response.blob();
          const dataUrl = await new Promise<string>((resolve, reject) => {
            const reader = new FileReader();
            reader.onloadend = () => resolve(reader.result as string);
            reader.onerror = reject;
            reader.readAsDataURL(blob);
          });
          const commaIndex = dataUrl.indexOf(',');
          const base64 = commaIndex >= 0 ? dataUrl.substring(commaIndex + 1) : dataUrl;
          if (fontFileName === 'arial.ttf') this.cachedFontNormalBase64 = base64;
          if (fontFileName === 'arialbd.ttf') this.cachedFontBoldBase64 = base64;
          return base64;
        }
      } catch {
        // try next candidate
      }
    }
    return null;
  }

  /**
   * Loads the official ONAS logo asset as Base64 for PDF embedding.
   */
  private async loadLogoBase64(): Promise<string | null> {
    if (this.cachedLogoBase64) return this.cachedLogoBase64;
    const candidateUrls = [
      'assets/images/onas-logo.png',
      '/assets/images/onas-logo.png'
    ];
    for (const url of candidateUrls) {
      try {
        const response = await fetch(url);
        if (response.ok) {
          const blob = await response.blob();
          const dataUrl = await new Promise<string>((resolve, reject) => {
            const reader = new FileReader();
            reader.onloadend = () => resolve(reader.result as string);
            reader.onerror = reject;
            reader.readAsDataURL(blob);
          });
          this.cachedLogoBase64 = dataUrl;
          return this.cachedLogoBase64;
        }
      } catch {
        // try next candidate
      }
    }
    return null;
  }
}
