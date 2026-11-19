import { inject, Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { ApiBusinessError } from '../models/api-infra.model';

@Injectable({
  providedIn: 'root'
})
export class ApiMessageService {
  private translate = inject(TranslateService);

  resolveApiMessage(payload: ApiBusinessError | any): string {
    if (!payload) {
      return this.translate.instant('common.unexpected_error');
    }
    if (typeof payload === 'string') {
      return payload;
    }
    const currentLang = this.translate.currentLang || 'fr';

    if (currentLang === 'ar') {
      return payload.messageAr
        || payload.messageFr
        || payload.message
        || this.translate.instant('common.unexpected_error');
    }

    return payload.messageFr
      || payload.message
      || payload.messageAr
      || this.translate.instant('common.unexpected_error');
  }
}
