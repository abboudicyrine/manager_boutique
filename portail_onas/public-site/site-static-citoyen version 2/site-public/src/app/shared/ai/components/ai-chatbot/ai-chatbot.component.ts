import { Component, inject, OnInit, OnDestroy, ViewChild, effect, untracked } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AiChatStore } from '../../store/ai-chat.store';
import { AiChatService } from '../../services/ai-chat.service';
import { LayoutService } from '../../../../core/services/layout.service';
import { LanguageService } from '../../../../core/services/language.service';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { ScrollPanelModule } from 'primeng/scrollpanel';
import { TooltipModule } from 'primeng/tooltip';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { PLATFORM_ID } from '@angular/core';

import { ScrollPanel } from 'primeng/scrollpanel';

interface QuickAction {
    label: string;
    queryFr: string;
    queryAr: string;
}

@Component({
    selector: 'app-ai-chatbot',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, ScrollPanelModule, TooltipModule, TranslateModule],
    templateUrl: './ai-chatbot.component.html',
    styleUrl: './ai-chatbot.component.scss'
})
export class AiChatbotComponent implements OnInit, OnDestroy {
    private store = inject(AiChatStore);
    private aiService = inject(AiChatService);
    private translate = inject(TranslateService);
    public layoutService = inject(LayoutService);
    private languageService = inject(LanguageService);
    private platformId = inject(PLATFORM_ID);

    @ViewChild('scrollPanel') scrollPanel!: ScrollPanel;

    readonly isOpen = this.store.isOpen;
    readonly messages = this.store.messages;
    readonly loading = this.store.loading;
    readonly isRTL = this.languageService.isRTL;

    userInput = '';

    readonly quickActions: QuickAction[] = [
        { label: 'ai.actions.facture', queryFr: 'facture', queryAr: 'فاتورتي' },
        { label: 'ai.actions.paiement', queryFr: 'paiement', queryAr: 'الخلاص' },
        { label: 'ai.actions.reclamation', queryFr: 'réclamation', queryAr: 'شكوى' },
        { label: 'ai.actions.tarification', queryFr: 'tarification', queryAr: 'التعريفات' },
        { label: 'ai.actions.numero_vert', queryFr: '1820', queryAr: 'رقم 1820' }
    ];

    constructor() {
        // Auto-scroll effect - tracks messages and scrolls to bottom on new ones
        effect(() => {
            if (this.messages().length > 0) {
                this.scrollToBottom();
            }
        });

        // Detect language change - re-translates welcome message if it's the only one
        effect(() => {
            // Track language changes
            const lang = this.languageService.currentLang();
            
            // Execute logic untracked to prevent infinite loops if store updates
            untracked(() => {
                this.handleLanguageChange();
            });
        });
    }

    ngOnInit() {
        if (this.messages().length === 0) {
            this.sendWelcomeMessage();
        }
    }

    ngOnDestroy() {}

    private handleLanguageChange() {
        const currentMessages = this.messages();
        // If only the welcome message exists (length 1), replace it to match current language
        if (currentMessages.length === 1 && currentMessages[0].role === 'assistant') {
            this.store.clear();
            this.sendWelcomeMessage();
        }
        // If conversation already started, we keep history but ensure new interactions follow the new language
    }

    private sendWelcomeMessage() {
        this.translate.get('ai.welcome').subscribe((welcomeMsg) => {
            this.store.addAssistantMessage(welcomeMsg);
        });
    }

    toggleChat() {
        this.store.toggle();
        if (this.isOpen()) {
            this.scrollToBottom();
        }
    }

    sendMessage() {
        const text = this.userInput.trim();
        if (!text || this.loading()) return;

        this.userInput = '';
        this.store.addUserMessage(text);
        this.store.setLoading(true);

        const language = this.languageService.currentLang();

        this.aiService.sendMessage({ message: text, language }).subscribe({
            next: (response) => {
                this.store.addAssistantMessage(response.answer);
                this.store.setLoading(false);
            },
            error: () => {
                this.translate.get('ai.error').subscribe((errorMsg) => {
                    this.store.addAssistantMessage(errorMsg);
                    this.store.setLoading(false);
                });
            }
        });
    }

    clearChat() {
        this.store.clear();
        this.sendWelcomeMessage();
    }

    useAction(action: QuickAction) {
        if (this.loading()) return;
        const isAr = this.languageService.currentLang() === 'ar';
        this.userInput = isAr ? action.queryAr : action.queryFr;
        this.sendMessage();
    }

    private scrollToBottom() {
        if (isPlatformBrowser(this.platformId)) {
            setTimeout(() => {
                if (this.scrollPanel && this.scrollPanel.contentViewChild) {
                    const el = this.scrollPanel.contentViewChild.nativeElement;
                    el.scrollTo({
                        top: el.scrollHeight,
                        behavior: 'smooth'
                    });
                }
            }, 100);
        }
    }
}
