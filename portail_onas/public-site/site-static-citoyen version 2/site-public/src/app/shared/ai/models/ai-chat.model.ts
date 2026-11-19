export interface AiChatMessage {
    id: string;
    role: 'user' | 'assistant' | 'system';
    content: string;
    timestamp: Date;
}

export interface AiChatRequest {
    message: string;
    language: 'fr' | 'ar';
}

export interface AiChatResponse {
    answer: string;
}

export interface AiChatState {
    messages: AiChatMessage[];
    loading: boolean;
    isOpen: boolean;
}
