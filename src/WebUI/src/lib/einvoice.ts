import api from '@/lib/axios';

// Shapes and words of the e-document API (/api/einvoice). Enum values match the server's.

export type Severity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

export interface Submission {
    id: string;
    invoiceId: string;
    documentNumber: string;
    ettn: string;
    providerKey: string;
    status: number;
    providerStatus: string | null;
    detail: string | null;
    sendAttempts: number;
    queuedAt: string;
    sentAt: string | null;
    lastCheckedAt: string | null;
    nextAttemptAt: string | null;
    canRetry: boolean;
    canCancel: boolean;
    /** 1 e-invoice, 2 e-archive, 3 e-despatch; for a despatch invoiceId is the despatch's id. */
    documentKind: number;
    /** Filled in by the submissions list. */
    receiverName?: string | null;
    receiverTaxNumber?: string | null;
}

export const documentKinds: Record<number, string> = { 1: 'E-Fatura', 2: 'E-Arşiv', 3: 'E-İrsaliye' };

/** Where a submission's own endpoints live, by its kind. */
export function submissionPath(submission: Pick<Submission, 'invoiceId' | 'documentKind'>) {
    return `${submission.documentKind === 3 ? '/einvoice/despatches' : '/einvoice/invoices'}/${submission.invoiceId}`;
}

export interface IncomingInvoice {
    id: string;
    ettn: string;
    documentNumber: string;
    profile: string;
    invoiceTypeCode: string | null;
    issueDate: string;
    receivedAt: string;
    senderTaxNumber: string;
    senderName: string;
    currency: string;
    exchangeRate: number | null;
    taxExclusiveAmount: number;
    taxTotal: number;
    payableAmount: number;
    status: number;
    providerStatus: string | null;
    detail: string | null;
    providerKey: string;
    answerDeadline: string | null;
    answeredAt: string | null;
    answerReason: string | null;
    canAnswer: boolean;
    lastSyncedAt: string;
    purchaseInvoiceId: string | null;
}

export interface PurchaseRecordResult {
    purchaseInvoiceId: string;
    issued: boolean;
    problems: string[];
    invoice: IncomingInvoice;
}

export interface InboxSync {
    lastSyncedAt: string | null;
    nextSyncAt: string | null;
    syncedUntil: string | null;
    failures: number;
    lastError: string | null;
    /** Why the despatch inbox could not be read last time; invoices are read regardless. */
    despatchError: string | null;
}

export interface IncomingDespatch {
    id: string;
    providerKey: string;
    ettn: string;
    documentNumber: string;
    issueDate: string;
    receivedAt: string;
    senderTaxNumber: string;
    senderName: string;
    /** 1 awaiting receipt, 2 answered, 3 cancelled */
    status: number;
    providerStatus: string | null;
    answeredAt: string | null;
    deliveredAt: string | null;
    receiptNote: string | null;
    canAnswer: boolean;
}

export interface ReceivedDespatchLine {
    lineId: string;
    itemName: string;
    itemCode: string | null;
    quantity: number;
    unitCode: string;
}

export const incomingDespatchStatuses: Record<number, StatusWord> = {
    1: { label: 'Yanıt bekliyor', severity: 'warn' },
    2: { label: 'Yanıtlandı', severity: 'success' },
    3: { label: 'İptal', severity: 'danger' }
};

export interface Taxpayer {
    taxNumber: string;
    name: string;
    aliases: string[];
    despatchAliases?: string[] | null;
}

export interface Paged<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

interface StatusWord {
    label: string;
    severity: Severity;
}

/** EInvoice.Domain.SubmissionStatus */
export const submissionStatuses: Record<number, StatusWord> = {
    1: { label: 'Kuyrukta', severity: 'secondary' },
    2: { label: 'İşleniyor', severity: 'info' },
    3: { label: 'İletildi', severity: 'success' },
    4: { label: 'Kabul Edildi', severity: 'success' },
    5: { label: 'Reddedildi', severity: 'danger' },
    6: { label: 'Hatalı', severity: 'danger' },
    7: { label: 'İptal', severity: 'warn' }
};

/** EInvoice.Domain.IncomingInvoiceStatus */
export const incomingStatuses: Record<number, StatusWord> = {
    1: { label: 'Alındı', severity: 'info' },
    2: { label: 'Yanıt Bekliyor', severity: 'warn' },
    3: { label: 'Kabul Edildi', severity: 'success' },
    4: { label: 'Reddedildi', severity: 'danger' },
    5: { label: 'İptal', severity: 'secondary' }
};

export const profileLabels: Record<string, string> = {
    TEMELFATURA: 'Temel',
    TICARIFATURA: 'Ticari',
    EARSIVFATURA: 'e-Arşiv',
    IHRACAT: 'İhracat',
    KAMU: 'Kamu',
    YOLCUBERABERFATURA: 'Yolcu Beraber',
    HKS: 'HKS'
};

export const providerOptions = [
    { label: 'MySoft', value: 1 },
    { label: 'Bien Teknoloji', value: 2 }
];

export function statusWord(table: Record<number, StatusWord>, status: number): StatusWord {
    return table[status] ?? { label: String(status), severity: 'secondary' };
}

/** A submission still moving without anyone acting: worth looking at again soon. */
export function isMoving(submission: Submission | null): boolean {
    return !!submission && (submission.status === 1 || submission.status === 2);
}

export function formatDate(value: string | null | undefined): string {
    return value ? new Date(value).toLocaleDateString('tr-TR') : '-';
}

export function formatDateTime(value: string | null | undefined): string {
    return value ? new Date(value).toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' }) : '-';
}

export function formatMoney(amount: number, currency = 'TRY'): string {
    try {
        return new Intl.NumberFormat('tr-TR', { style: 'currency', currency }).format(amount);
    } catch {
        return `${amount.toFixed(2)} ${currency}`;
    }
}

/** The server's ProblemDetails, in words a person can act on. */
export function errorMessage(error: any, fallback = 'İşlem tamamlanamadı.'): string {
    const status = error?.response?.status;
    const problem = error?.response?.data;
    if (problem?.errors) {
        const messages = Object.values(problem.errors as Record<string, string[]>).flat();
        if (messages.length) return messages.join(' ');
    }
    if (problem?.detail) return problem.detail;
    if (status === 403) return 'Bu işlem için yetkiniz yok.';
    if (status === 404) return 'Kayıt bulunamadı.';
    if (status === 502) return 'Entegratöre şu an ulaşılamıyor. Biraz sonra tekrar deneyin.';
    return problem?.title ?? fallback;
}

/** Downloads a file the API serves, under the name it gives. */
export async function downloadFile(path: string, fallbackName: string, params?: Record<string, unknown>) {
    try {
        saveBlob(await api.get(path, { responseType: 'blob', params }), fallbackName);
    } catch (error) {
        throw await readBlobError(error);
    }
}

/** Posts a request whose answer is a file (e.g. a zip of PDFs) and saves it. */
export async function downloadPost(path: string, body: unknown, fallbackName: string) {
    try {
        saveBlob(await api.post(path, body, { responseType: 'blob' }), fallbackName);
    } catch (error) {
        throw await readBlobError(error);
    }
}

function saveBlob(response: { data: Blob; headers: Record<string, any> }, fallbackName: string) {
    const disposition: string = response.headers['content-disposition'] ?? '';
    const match = /filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i.exec(disposition);
    const name = match ? decodeURIComponent(match[1] ?? match[2]) : fallbackName;

    const url = URL.createObjectURL(response.data);
    const link = document.createElement('a');
    link.href = url;
    link.download = name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** A failed blob request carries its ProblemDetails as a Blob; reads it so errorMessage can show it. */
async function readBlobError(error: any) {
    const data = error?.response?.data;
    if (data instanceof Blob) {
        try {
            error.response.data = JSON.parse(await data.text());
        } catch {
            // Not JSON; errorMessage falls back to the status.
        }
    }
    return error;
}

/** One line of a receiver's answer to an outgoing despatch (GET /einvoice/despatches/{id}/answers). */
export interface DespatchAnswerLine {
    lineId: string;
    itemName: string;
    unitCode: string;
    receivedQuantity: number;
    rejectedQuantity: number;
    shortQuantity: number;
    oversupplyQuantity: number;
    rejectReason: string | null;
}

export interface DespatchAnswer {
    id: string;
    number: string | null;
    ettn: string | null;
    issuedAt: string;
    deliveredAt: string | null;
    note: string | null;
    fetchedAt: string;
    lines: DespatchAnswerLine[];
}

/** canRead: whether the despatch's integrator gives the answer line by line; when not, only the status is known. */
export interface DespatchAnswers {
    despatchId: string;
    sent: boolean;
    providerKey: string | null;
    canRead: boolean;
    status: number | null;
    providerStatus: string | null;
    message: string | null;
    answers: DespatchAnswer[];
}

/**
 * The registered taxpayer behind a number. The API answers 204 for a number that is not on GİB's list; that is thrown as
 * the "not found" the callers handle, without the browser logging a failed request.
 */
export async function findTaxpayer(taxNumber: string): Promise<Taxpayer> {
    const { data, status } = await api.get<Taxpayer>(`/einvoice/taxpayers/${taxNumber}`);
    if (status === 204) throw Object.assign(new Error('not a taxpayer'), { response: { status: 404 } });
    return data;
}

/** What recording a received invoice as a purchase would take; productId/noProduct are what was remembered. */
export interface PurchasePreview {
    supplier: {
        taxNumber: string | null;
        name: string | null;
        taxOffice: string | null;
        city: string | null;
        district: string | null;
        addressLine: string | null;
        email: string | null;
        phone: string | null;
    };
    lines: {
        lineNumber: number;
        productCode: string | null;
        description: string;
        unitCode: string;
        quantity: number;
        unitPrice: number;
        productId: string | null;
        noProduct: boolean;
    }[];
}
