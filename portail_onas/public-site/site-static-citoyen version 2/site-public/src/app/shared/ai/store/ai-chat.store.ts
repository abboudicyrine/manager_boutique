import { Injectable, signal, computed, effect, inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AiChatMessage, AiChatState } from '../models/ai-chat.model';

@Injectable({
    providedIn: 'root'
})
export class AiChatStore {
    private readonly SESSION_KEY = 'onas_chat_messages';
    private platformId = inject(PLATFORM_ID);
    private isBrowser = isPlatformBrowser(this.platformId);

    private state = signal<AiChatState>({
        messages: this.loadMessages(),
        loading: false,
        isOpen: false
    });

    // Readonly selectors exposed
    readonly messages = computed(() => this.state().messages);
    readonly loading = computed(() => this.state().loading);
    readonly isOpen = computed(() => this.state().isOpen);

    constructor() {
        // Persistence effect
        effect(() => {
            if (this.isBrowser) {
                sessionStorage.setItem(this.SESSION_KEY, JSON.stringify(this.state().messages));
            }
        });
    }

    private loadMessages(): AiChatMessage[] {
        if (!this.isBrowser) return [];

        const saved = sessionStorage.getItem(this.SESSION_KEY);
        if (saved) {
            try {
                const parsed = JSON.parse(saved) as AiChatMessage[];
                return parsed.map((m) => ({ ...m, timestamp: new Date(m.timestamp) }));
            } catch {
                return [];
            }
        }
        return [];
    }

    // Actions
    addUserMessage(content: string) {
        this.addMessage('user', content);
    }

    addAssistantMessage(content: string) {
        this.addMessage('assistant', content);
    }

    private addMessage(role: 'user' | 'assistant' | 'system', content: string) {
        const newMessage: AiChatMessage = {
            id: this.isBrowser ? crypto.randomUUID() : Math.random().toString(36).substring(2, 9),
            role,
            content,
            timestamp: new Date()
        };
        this.state.update((s) => ({
            ...s,
            messages: [...s.messages, newMessage]
        }));
    }

    setLoading(loading: boolean) {
        this.state.update((s) => ({ ...s, loading }));
    }

    toggle() {
        this.state.update((s) => ({ ...s, isOpen: !s.isOpen }));
    }

    open() {
        this.state.update((s) => ({ ...s, isOpen: true }));
    }

    close() {
        this.state.update((s) => ({ ...s, isOpen: false }));
    }

    clear() {
        this.state.update((s) => ({ ...s, messages: [] }));
        if (this.isBrowser) {
            sessionStorage.removeItem(this.SESSION_KEY);
        }
    }
}
