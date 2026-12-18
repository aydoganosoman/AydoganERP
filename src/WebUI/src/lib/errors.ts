/** The server's answer in words a person can act on; some endpoints answer with a plain string. */
export function apiErrorMessage(error: any, fallback = 'İşlem tamamlanamadı.'): string {
    const status = error?.response?.status;
    const body = error?.response?.data;
    if (typeof body === 'string' && body) return body;
    if (body?.errors) {
        const messages = Object.values(body.errors as Record<string, string[]>).flat();
        if (messages.length) return messages.join(' ');
    }
    if (body?.code === 'tenant_suspended') return body.title;
    if (body?.detail) return body.detail;
    if (status === 403) return 'Bu işlem için yetkiniz yok.';
    if (status === 404) return 'Kayıt bulunamadı.';
    if (status === 409) return body?.title ?? 'Kayıt zaten var.';
    return body?.title ?? fallback;
}

export const currencyOptions = [
    { value: 0, label: 'TRY' },
    { value: 1, label: 'USD' },
    { value: 2, label: 'EUR' },
    { value: 3, label: 'GBP' }
];
