import api from '@/lib/axios';

export interface OutboxSourceSummary {
    source: string;
    pendingCount: number;
    failedCount: number;
}

export interface OutboxSummaryResponse {
    totalPending: number;
    totalFailed: number;
    sources: OutboxSourceSummary[];
}

export interface DeadLetterOutboxItem {
    source: string;
    id: string;
    eventType: string;
    payload: string;
    occurredOn: string;
    failedOn: string;
    retryCount: number;
    error: string | null;
}

export const outboxAdminApi = {
    async summary(): Promise<OutboxSummaryResponse> {
        const { data } = await api.get<OutboxSummaryResponse>('/admin/outbox/summary');
        return data;
    },

    async deadLetters(source?: string, limit = 100): Promise<DeadLetterOutboxItem[]> {
        const params: Record<string, string | number> = { limit };
        if (source) {
            params.source = source;
        }
        const { data } = await api.get<DeadLetterOutboxItem[]>('/admin/outbox/dead-letters', { params });
        return data;
    },

    async requeue(source: string, id: string): Promise<void> {
        await api.post(`/admin/outbox/dead-letters/${encodeURIComponent(source)}/${encodeURIComponent(id)}/requeue`);
    }
};

export function shortEventName(eventType: string): string {
    const typePart = eventType.split(',')[0]?.trim() ?? eventType;
    const dot = typePart.lastIndexOf('.');
    return dot >= 0 ? typePart.slice(dot + 1) : typePart;
}

export function formatDateTime(value: string): string {
    return new Date(value).toLocaleString('tr-TR', {
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit'
    });
}

export function formatJsonPayload(payload: string): string {
    try {
        return JSON.stringify(JSON.parse(payload), null, 2);
    } catch {
        return payload;
    }
}
