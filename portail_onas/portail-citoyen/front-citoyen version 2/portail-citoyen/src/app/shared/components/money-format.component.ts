import { Component, input, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'app-money-format',
  standalone: true,
  imports: [CommonModule, TranslateModule],
  template: `
    <span class="money-value" dir="ltr">
      <span class="money-number">{{ formattedAmount() }}</span>
      <span class="money-currency">{{ currencyLabel() }}</span>
    </span>
  `,
  styles: [`
    .money-value {
      display: inline-flex;
      align-items: baseline;
      gap: 0.35rem;
      direction: ltr !important;
      unicode-bidi: isolate !important;
      white-space: nowrap;
    }
    .money-number,
    .money-currency {
      unicode-bidi: isolate !important;
    }
  `]
})
export class MoneyFormatComponent {
  private translate = inject(TranslateService);

  amount = input<number | undefined | null>(0);
  customCurrency = input<string | null>(null);

  formattedAmount = computed(() => {
    const val = this.amount();
    if (val === undefined || val === null) return '0,000';
    try {
      return new Intl.NumberFormat('fr-TN', {
        minimumFractionDigits: 3,
        maximumFractionDigits: 3
      }).format(val);
    } catch (e) {
      // Fallback manual formatting
      const fixed = val.toFixed(3);
      const parts = fixed.split('.');
      parts[0] = parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
      return parts[0] + ',' + parts[1];
    }
  });

  currencyLabel = computed(() => {
    const custom = this.customCurrency();
    if (custom) return custom;
    return this.translate.instant('paiement.currency') || 'DT';
  });
}
