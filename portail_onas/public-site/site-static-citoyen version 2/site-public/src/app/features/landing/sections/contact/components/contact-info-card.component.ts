import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';

export interface ContactDetails {
    address: string;
    phone: string;
    fax?: string;
    email?: string;
}

@Component({
    selector: 'app-contact-info-card',
    standalone: true,
    imports: [CommonModule, TranslateModule],
    template: `
        <div class="glass-card p-8 lg:p-10 h-full border-none ring-1 ring-onas-border-card/30 hover:ring-onas-primary/30 transition-all duration-500 relative overflow-hidden group">
            <!-- Decorative Accent -->
            <div class="absolute top-0 start-0 w-2 h-full bg-onas-primary/20 group-hover:bg-onas-primary transition-colors duration-500"></div>

            <h3 class="text-2xl font-black text-onas-text-title mb-10 flex items-center gap-4">
                <div class="w-12 h-12 rounded-xl bg-onas-primary/10 text-onas-primary flex items-center justify-center shrink-0">
                    <i class="pi pi-map-marker text-xl"></i>
                </div>
                {{ title() }}
            </h3>

            <div class="space-y-8">
                <!-- Address -->
                <div class="flex gap-6">
                    <div class="w-12 h-12 rounded-full bg-onas-bg-soft dark:bg-white/5 flex items-center justify-center shrink-0 border border-onas-border-card/50 dark:border-white/5">
                        <i class="pi pi-map text-onas-primary"></i>
                    </div>
                    <div>
                        <p class="text-[10px] text-onas-text-muted font-black uppercase tracking-[0.2em] mb-2">
                            {{ 'contact.info.address' | translate }}
                        </p>
                        <p class="text-onas-text-body font-bold leading-relaxed">{{ details().address }}</p>
                    </div>
                </div>

                <div class="grid grid-cols-1 sm:grid-cols-2 gap-8">
                    <!-- Phone -->
                    <div class="flex gap-6">
                        <div class="w-12 h-12 rounded-full bg-onas-bg-soft dark:bg-white/5 flex items-center justify-center shrink-0 border border-onas-border-card/50 dark:border-white/5">
                            <i class="pi pi-phone text-onas-primary"></i>
                        </div>
                        <div>
                            <p class="text-[10px] text-onas-text-muted font-black uppercase tracking-[0.2em] mb-2">
                                {{ 'contact.info.phone' | translate }}
                            </p>
                            <p class="text-onas-text-title font-black text-lg" dir="ltr">{{ details().phone }}</p>
                        </div>
                    </div>

                    <!-- Fax -->
                    @if (details().fax && details().fax !== '.') {
                        <div class="flex gap-6">
                            <div class="w-12 h-12 rounded-full bg-onas-bg-soft dark:bg-white/5 flex items-center justify-center shrink-0 border border-onas-border-card/50 dark:border-white/5">
                                <i class="pi pi-print text-onas-text-muted"></i>
                            </div>
                            <div>
                                <p class="text-[10px] text-onas-text-muted font-black uppercase tracking-[0.2em] mb-2">
                                    {{ 'contact.info.fax' | translate }}
                                </p>
                                <p class="text-onas-text-body font-bold" dir="ltr">{{ details().fax }}</p>
                            </div>
                        </div>
                    }
                </div>

                <!-- Email -->
                @if (details().email) {
                    <div class="flex gap-6">
                        <div class="w-12 h-12 rounded-full bg-onas-bg-soft dark:bg-white/5 flex items-center justify-center shrink-0 border border-onas-border-card/50 dark:border-white/5">
                            <i class="pi pi-envelope text-onas-primary"></i>
                        </div>
                        <div class="min-w-0">
                            <p class="text-[10px] text-onas-text-muted font-black uppercase tracking-[0.2em] mb-2">
                                {{ 'contact.info.email' | translate }}
                            </p>
                            <a [href]="'mailto:' + details().email" class="text-onas-primary font-black hover:text-onas-primary-dark transition-colors break-all lg:text-lg">
                                {{ details().email }}
                            </a>
                        </div>
                    </div>
                }
            </div>
        </div>
    `
})
export class ContactInfoCardComponent {
    title = input.required<string>();
    details = input.required<ContactDetails>();
}
