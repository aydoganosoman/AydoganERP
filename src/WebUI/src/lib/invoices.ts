import type { ClassificationLabels } from '@/lib/classification';
import type { Severity } from '@/lib/einvoice';

// Words of the invoice list. Values match Finance.Domain's enums and Finance.Application's EDocumentFilter.

export interface InvoiceEDocument {
    /** EInvoice.Domain.SubmissionStatus */
    status: number;
    providerStatus: string | null;
    detail: string | null;
    queuedAt: string;
    sentAt: string | null;
}

export interface InvoiceSummary {
    id: string;
    documentNumber: string | null;
    /** 0 outgoing (satış), 1 incoming (alış) */
    invoiceType: number;
    /** 0 draft, 1 issued, 2 cancelled */
    status: number;
    /** 0 paper, 1 e-invoice, 2 e-archive */
    documentType: number;
    scenario: number | null;
    kind: number;
    ettn: string | null;
    customerId: string | null;
    customerName: string | null;
    taxNumber: string | null;
    invoiceDate: string;
    dueDate: string | null;
    /** 0 TRY, 1 USD, 2 EUR, 3 GBP */
    currency: number;
    total: number;
    payableTotal: number;
    eDocument: InvoiceEDocument | null;
    categoryId: string | null;
    folderId: string | null;
    tagIds: string[];
    /** Names of the category, folder and tags; null when the invoice is not classified. */
    classification: ClassificationLabels | null;
}

interface Word {
    label: string;
    severity: Severity;
}

export const invoiceStatuses: Record<number, Word> = {
    0: { label: 'Taslak', severity: 'warn' },
    1: { label: 'Kesildi', severity: 'success' },
    2: { label: 'İptal', severity: 'danger' }
};

export const documentTypeOptions = [
    { value: 0, label: 'Kağıt' },
    { value: 1, label: 'e-Fatura' },
    { value: 2, label: 'e-Arşiv' }
];

export const scenarioOptions = [
    { value: 1, label: 'Temel' },
    { value: 2, label: 'Ticari' },
    { value: 3, label: 'Yolcu Beraber' },
    { value: 4, label: 'İhracat' },
    { value: 6, label: 'Kamu' },
    { value: 7, label: 'e-Arşiv' }
];

export const kindOptions = [
    { value: 1, label: 'Satış' },
    { value: 2, label: 'İade' },
    { value: 3, label: 'Tevkifat' },
    { value: 4, label: 'İstisna' },
    { value: 5, label: 'Özel Matrah' },
    { value: 6, label: 'İhraç Kayıtlı' }
];

export const currencyCodes = ['TRY', 'USD', 'EUR', 'GBP'];
export const currencyOptions = currencyCodes.map((label, value) => ({ value, label }));

export const invoiceStatusOptions = Object.entries(invoiceStatuses).map(([value, word]) => ({ value: Number(value), label: word.label }));

/** Finance.Application.Invoices.EDocumentFilter */
export const eDocumentFilterOptions = [
    { value: 0, label: 'Gönderilmedi' },
    { value: 1, label: 'Kuyrukta' },
    { value: 2, label: "GİB'e gönderildi" },
    { value: 3, label: 'Kabul edildi' },
    { value: 4, label: 'Reddedildi' },
    { value: 5, label: 'Hatalı' },
    { value: 6, label: 'İptal edildi' }
];

/** How an invoice's e-document journey reads under its status; by EInvoice.Domain.SubmissionStatus. */
export const eDocumentWords: Record<number, { label: string; color: string }> = {
    1: { label: 'Kuyrukta', color: 'text-muted-color' },
    2: { label: "GİB'e gönderildi", color: 'text-sky-600 dark:text-sky-400' },
    3: { label: 'İletildi', color: 'text-green-600 dark:text-green-400' },
    4: { label: 'Kabul edildi', color: 'text-green-600 dark:text-green-400' },
    5: { label: 'Reddedildi', color: 'text-red-600 dark:text-red-400' },
    6: { label: 'Hatalı', color: 'text-red-600 dark:text-red-400' },
    7: { label: 'İptal edildi', color: 'text-orange-600 dark:text-orange-400' }
};

export const labelOf = (options: { value: number; label: string }[], value: number | null | undefined) =>
    options.find((o) => o.value === value)?.label ?? '-';

/** Issued outgoing e-invoices and e-archive invoices can go to the integrator. */
export const isSendable = (invoice: InvoiceSummary) =>
    invoice.status === 1 && invoice.invoiceType === 0 && (invoice.documentType === 1 || invoice.documentType === 2);
