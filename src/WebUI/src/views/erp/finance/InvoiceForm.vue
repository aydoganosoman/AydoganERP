<script setup lang="ts">
import { ref, onMounted, computed, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '@/lib/axios';
import { STOCK_PENDING_MESSAGE, useDocumentStock } from '@/composables/useDocumentStock';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import { useAuthStore } from '@/stores/auth';
import EDocumentPanel from '@/components/einvoice/EDocumentPanel.vue';
import { findTaxpayer, errorMessage, type Taxpayer } from '@/lib/einvoice';
import type { CustomerLookup } from '@/lib/customers';
import { emptyParty, type DocumentParty } from '@/lib/documentParty';
import { computeInvoiceTotals, paymentMeansOptions, totalsFromServer, type EditableLine } from '@/lib/invoiceTotals';
import { useCompanyDefaults } from '@/lib/useCompanyDefaults';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import { useVatExemptionCodes } from '@/lib/useTaxCodes';
import PartyPicker from './invoice/PartyPicker.vue';
import DocumentLinesGrid from './invoice/DocumentLinesGrid.vue';
import InvoiceTotalsPanel from './invoice/InvoiceTotalsPanel.vue';
import ClassificationFields from '@/components/classification/ClassificationFields.vue';
import { useClassificationOptions } from '@/lib/classification';
import { timeInTurkey, todayInTurkey } from '@/lib/turkeyTime';

const route = useRoute();
const auth = useAuthStore();
const toast = useToast();
const router = useRouter();
const isNew = computed(() => !route.params.id);
const saving = ref(false);
const issuing = ref(false);
const supplierDocumentNumber = ref('');
const activeTab = ref('info');

type InvoiceMode = 'sale' | 'purchase' | 'purchase-return' | 'sales-return';
const invoiceModeOptions: { label: string; value: InvoiceMode }[] = [
    { label: 'Satış Faturası', value: 'sale' },
    { label: 'Alış Faturası', value: 'purchase' },
    { label: 'Alıştan İade Faturası (Giden İade)', value: 'purchase-return' },
    { label: 'Satıştan İade Faturası (Gelen İade)', value: 'sales-return' }
];
const documentTypeOptions = [
    { label: 'Kağıt / Elektronik Değil', value: 0 },
    { label: 'E-Fatura', value: 1 },
    { label: 'E-Arşiv', value: 2 }
];
const scenarioOptions = [
    { label: 'Temel Fatura', value: 1 },
    { label: 'Ticari Fatura', value: 2 },
    { label: 'Yolcu Beraber', value: 3 },
    { label: 'İhracat', value: 4 },
    { label: 'Kamu', value: 6 }
];
const kindOptions = [
    { label: 'Satış', value: 1 },
    { label: 'İade', value: 2 },
    { label: 'Tevkifat', value: 3 },
    { label: 'İstisna', value: 4 },
    { label: 'Özel Matrah', value: 5 },
    { label: 'İhraç Kayıtlı', value: 6 }
];
const incotermsOptions = ['CFR', 'CIF', 'CIP', 'CPT', 'DAP', 'DAT', 'DDP', 'DPU', 'EXW', 'FAS', 'FCA', 'FOB'];
const transportModeOptions = [
    { label: 'Denizyolu', value: '1' },
    { label: 'Demiryolu', value: '2' },
    { label: 'Karayolu', value: '3' },
    { label: 'Havayolu', value: '4' },
    { label: 'Posta', value: '5' },
    { label: 'Çok araçlı taşıma', value: '6' },
    { label: 'Sabit taşıma tesisleri', value: '7' },
    { label: 'İç su yolu', value: '8' }
];
/** VAT exemption 301: goods exported (KDV Kanunu 11/1-a). */
const EXPORT_EXEMPTION_CODE = '301';
const { options: currencyOptions } = useCurrencies();

interface DespatchReference {
    number: string;
    date: string;
}

const today = () => todayInTurkey();
const nowTime = () => timeInTurkey();

function emptyForm() {
    const initialType = Number(route.query.invoiceType) === 1 ? 1 : 0;
    const initialKind = Number(route.query.kind) === 2 ? 2 : 1;
    return {
        // Opened from the Purchase or Return tabs of the list, a new invoice starts in that mode.
        invoiceType: initialType,
        invoiceDate: today(),
        issueTime: nowTime(),
        dueDate: '',
        documentType: 1,
        scenario: 1 as number | null,
        kind: initialKind,
        currency: DEFAULT_CURRENCY,
        exchangeRate: 1,
        returnInvoiceNumber: '',
        returnInvoiceDate: '',
        customerId: null as string | null,
        party: emptyParty() as DocumentParty,
        notes: '',
        replacesDespatch: false,
        documentSeriesId: null as string | null,
        invoiceDiscountRate: null as number | null,
        invoiceDiscountAmount: 0 as number | null,
        roundingAmount: 0 as number | null,
        paymentMeansCode: null as string | null,
        paymentDueDate: '',
        paymentIban: '',
        paymentNote: '',
        despatchReferences: [] as DespatchReference[],
        orderNumber: '',
        orderDate: '',
        incotermsCode: null as string | null,
        transportModeCode: null as string | null,
        categoryId: null as string | null,
        folderId: null as string | null,
        tagIds: [] as string[],
        lines: [] as EditableLine[]
    };
}

const form = ref(emptyForm());
const invoice = ref<any>(null);

// A new invoice opens with the company's currency and scenario; its lines with the company's VAT rate and unit.
const { defaults: companyDefaults, ready: companyDefaultsReady } = useCompanyDefaults();
const { nameOf: exemptionName } = useVatExemptionCodes();
const lineDefaults = computed<Partial<EditableLine>>(() => ({
    vatRate: isExport.value ? 0 : companyDefaults.value.defaultVatRate,
    unitCode: companyDefaults.value.defaultUnitCode,
    ...(isExport.value
        ? { vatExemptionCode: EXPORT_EXEMPTION_CODE, vatExemptionReason: exemptionName(EXPORT_EXEMPTION_CODE) }
        : {})
}));

async function initForm() {
    if (!isNew.value) {
        await load();
        return;
    }
    invoice.value = null;
    supplierDocumentNumber.value = '';
    const d = await companyDefaultsReady;
    if (!isNew.value) return;

    const returnOf = typeof route.query.returnOf === 'string' ? route.query.returnOf : null;
    if (returnOf) {
        await prefillReturnOf(returnOf);
        return;
    }

    form.value = emptyForm();
    form.value.currency = d.defaultCurrency;
    // GİB requires Temel Fatura (Basic = 1) for outgoing return e-invoices.
    form.value.scenario = form.value.invoiceType === 0 && form.value.kind === 2 ? 1 : d.defaultInvoiceScenario;
    for (const line of form.value.lines) {
        if (!line.description && !line.productId) Object.assign(line, lineDefaults.value);
    }
}

onMounted(initForm);
watch(
    () => [route.params.id, route.query.returnOf] as const,
    () => {
        void initForm();
    }
);

async function prefillReturnOf(sourceId: string) {
    try {
        const { data } = await api.get(`/finance/invoices/${sourceId}`);
        // Returning a sale (Outgoing -> 0) creates a Sales Return (Incoming -> 1, Return -> 2);
        // returning a purchase (Incoming -> 1) creates a Purchase Return (Outgoing -> 0, Return -> 2).
        const targetType = data.invoiceType === 0 ? 1 : 0;
        form.value = {
            ...emptyForm(),
            invoiceType: targetType,
            documentType: data.documentType,
            scenario: targetType === 0 && data.documentType === 1 ? 1 : data.scenario,
            kind: 2,
            currency: data.currency,
            exchangeRate: data.exchangeRate,
            returnInvoiceNumber: data.documentNumber ?? '',
            returnInvoiceDate: dateOf(data.invoiceDate),
            customerId: data.customerId ?? null,
            party: { ...emptyParty(), ...Object.fromEntries(Object.entries(data.party ?? {}).map(([k, v]) => [k, v ?? ''])) } as DocumentParty,
            notes: data.documentNumber ? `${data.documentNumber} numaralı faturanın iadesi` : '',
            lines: (data.lines ?? []).map((l: any) => ({
                productId: l.productId ?? null,
                productCode: l.productCode ?? '',
                barcode: l.barcode ?? '',
                description: l.description,
                unitCode: l.unitCode,
                quantity: l.quantity,
                unitPrice: l.unitPrice,
                discountRate: l.discountRate ?? 0,
                discounts:
                    Array.isArray(l.discounts) && l.discounts.length > 0
                        ? l.discounts.map((d: any) => ({ type: d.type, value: d.value }))
                        : l.discountRate > 0
                          ? [{ type: 0 as const, value: l.discountRate }]
                          : [],
                vatRate: l.vatRate,
                vatExemptionCode: l.vatExemptionCode ?? '',
                vatExemptionReason: l.vatExemptionReason ?? '',
                withholdingCode: l.withholdingCode ?? '',
                withholdingRate: l.withholdingRate ?? null,
                note: l.note ?? '',
                customsCode: l.customsCode ?? ''
            }))
        };
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kaynak fatura okunamadı', detail: errorMessage(error), life: 5000 });
    }
}

const dateOf = (value: string | null | undefined) => value?.split('T')[0] ?? '';

async function load() {
    const { data } = await api.get(`/finance/invoices/${route.params.id}`);
    invoice.value = data;
    // A received e-invoice kept as a draft is issued under its seller's number, which its notes open with.
    if (data.status === 0 && data.invoiceType === 1 && data.ettn) {
        supplierDocumentNumber.value = /^Gelen e-belge (\S+), ETTN/.exec(data.notes ?? '')?.[1] ?? '';
    }
    if (data.status === 1 && data.lines.some((l: { productId?: string | null }) => l.productId)) void checkStock(data.id);
    form.value = {
        invoiceType: data.invoiceType,
        invoiceDate: dateOf(data.invoiceDate),
        issueTime: data.issueTime?.slice(0, 5) ?? '',
        dueDate: dateOf(data.dueDate),
        documentType: data.documentType,
        scenario: data.scenario,
        kind: data.kind,
        currency: data.currency,
        exchangeRate: data.exchangeRate,
        returnInvoiceNumber: data.returnInvoiceNumber ?? '',
        returnInvoiceDate: dateOf(data.returnInvoiceDate),
        customerId: data.customerId ?? null,
        party: { ...emptyParty(), ...Object.fromEntries(Object.entries(data.party ?? {}).map(([k, v]) => [k, v ?? ''])) } as DocumentParty,
        notes: data.notes ?? '',
        replacesDespatch: data.replacesDespatch ?? false,
        documentSeriesId: data.documentSeriesId ?? null,
        invoiceDiscountRate: data.invoiceDiscountRate ?? null,
        invoiceDiscountAmount: data.invoiceDiscountRate == null ? (data.invoiceDiscountAmount ?? 0) : null,
        roundingAmount: data.roundingAmount ?? 0,
        paymentMeansCode: data.paymentMeansCode ?? null,
        paymentDueDate: dateOf(data.paymentDueDate),
        paymentIban: data.paymentIban ?? '',
        paymentNote: data.paymentNote ?? '',
        despatchReferences: (data.despatchReferences ?? []).map((r: any) => ({ number: r.number, date: dateOf(r.date) })),
        orderNumber: data.orderNumber ?? '',
        orderDate: dateOf(data.orderDate),
        incotermsCode: data.incotermsCode ?? null,
        transportModeCode: data.transportModeCode ?? null,
        categoryId: data.categoryId ?? null,
        folderId: data.folderId ?? null,
        tagIds: [...(data.tagIds ?? [])],
        lines: (data.lines ?? []).map((l: any) => ({
            productId: l.productId ?? null,
            productCode: l.productCode ?? '',
            barcode: l.barcode ?? '',
            description: l.description,
            unitCode: l.unitCode,
            quantity: l.quantity,
            unitPrice: l.unitPrice,
            discountRate: l.discountRate ?? 0,
            discounts:
                Array.isArray(l.discounts) && l.discounts.length > 0
                    ? l.discounts.map((d: any) => ({ type: d.type, value: d.value }))
                    : l.discountRate > 0
                      ? [{ type: 0 as const, value: l.discountRate }]
                      : [],
            vatRate: l.vatRate,
            vatExemptionCode: l.vatExemptionCode ?? '',
            vatExemptionReason: l.vatExemptionReason ?? '',
            withholdingCode: l.withholdingCode ?? '',
            withholdingRate: l.withholdingRate ?? null,
            note: l.note ?? '',
            customsCode: l.customsCode ?? ''
        }))
    };
}

const isDraft = computed(() => !invoice.value || invoice.value.status === 0);
const isOutgoing = computed(() => form.value.invoiceType === 0);
const isEInvoice = computed(() => form.value.documentType === 1);
const isReturn = computed(() => form.value.kind === 2);
const isWithholding = computed(() => form.value.kind === 3);

// Counterparty and pricing direction:
// - Sale (Outgoing) & Sales Return (Incoming + Return) deal with Customers at sales price.
// - Purchase (Incoming) & Purchase Return (Outgoing + Return) deal with Suppliers at purchase price.
const isPurchaseSide = computed(() => (form.value.invoiceType === 1 && !isReturn.value) || (form.value.invoiceType === 0 && isReturn.value));

const invoiceMode = computed<InvoiceMode>({
    get() {
        if (isReturn.value) return isOutgoing.value ? 'purchase-return' : 'sales-return';
        return isOutgoing.value ? 'sale' : 'purchase';
    },
    set(mode) {
        if (mode === 'sale') {
            form.value.invoiceType = 0;
            if (form.value.kind === 2) form.value.kind = 1;
        } else if (mode === 'purchase') {
            form.value.invoiceType = 1;
            if (form.value.kind === 2) form.value.kind = 1;
        } else if (mode === 'purchase-return') {
            form.value.invoiceType = 0;
            form.value.kind = 2;
            if (form.value.documentType === 1) form.value.scenario = 1;
        } else {
            form.value.invoiceType = 1;
            form.value.kind = 2;
        }
    }
});

const invoiceCategoryLabel = computed(() => {
    switch (invoiceMode.value) {
        case 'purchase-return':
            return 'Alıştan İade Faturası';
        case 'sales-return':
            return 'Satıştan İade Faturası';
        case 'purchase':
            return 'Alış Faturası';
        default:
            return 'Satış Faturası';
    }
});

const canCreateReturn = computed(
    () => !isNew.value && invoice.value?.status === 1 && !isReturn.value && auth.hasPermission('finance.create')
);

function createReturnInvoice() {
    if (!invoice.value?.id) return;
    router.push({ name: 'invoice-new', query: { returnOf: invoice.value.id } });
}

// Lines already picked from product cards keep the prices of the direction they were picked in.
const directionWarning = ref(false);
watch(isPurchaseSide, () => {
    directionWarning.value = isNew.value && form.value.lines.some((l) => l.productId);
});
watch(
    () => [form.value.invoiceType, form.value.documentType, form.value.kind] as const,
    ([type, docType, kind]) => {
        if (isDraft.value && type === 0 && docType === 1 && kind === 2) {
            form.value.scenario = 1;
        }
    }
);
// An export: the customer abroad is the buyer here; the e-document itself goes to the customs administration.
const isExport = computed(() => isOutgoing.value && isEInvoice.value && form.value.scenario === 4);
// Choosing the export scenario turns the draft into what GİB accepts for one: an exemption invoice without VAT.
function onScenarioChange() {
    if (!isExport.value) return;
    form.value.kind = 4;
    taxpayer.value = null;
    taxpayerNote.value = null;
    for (const line of form.value.lines) {
        Object.assign(line, {
            vatRate: 0,
            vatExemptionCode: lineDefaults.value.vatExemptionCode,
            vatExemptionReason: lineDefaults.value.vatExemptionReason,
            withholdingCode: '',
            withholdingRate: null
        });
    }
}
const currencyCode = computed(() => form.value.currency || DEFAULT_CURRENCY);

// A draft is computed here as the server will; a saved invoice shows what the server stored.
const totals = computed(() =>
    isDraft.value
        ? computeInvoiceTotals(form.value.lines, {
              rate: form.value.invoiceDiscountRate,
              amount: form.value.invoiceDiscountAmount,
              rounding: form.value.roundingAmount
          })
        : totalsFromServer(invoice.value)
);

// Empty strings would fail server-side formats, so they are sent as null.
const blankToNull = (o: any) => Object.fromEntries(Object.entries(o).map(([k, v]) => [k, v === '' ? null : v]));

function payload() {
    const f = form.value;
    return {
        ...blankToNull(f),
        scenario: f.documentType === 1 ? f.scenario : null,
        incotermsCode: isExport.value ? f.incotermsCode : null,
        transportModeCode: isExport.value ? f.transportModeCode : null,
        issueTime: f.issueTime ? `${f.issueTime.slice(0, 5)}:00` : null,
        paymentIban: f.paymentIban.replace(/\s/g, '') || null,
        invoiceDiscountRate: f.invoiceDiscountRate ?? null,
        invoiceDiscountAmount: f.invoiceDiscountRate == null ? (f.invoiceDiscountAmount ?? 0) : null,
        roundingAmount: f.roundingAmount ?? 0,
        documentSeriesId: isOutgoing.value && f.documentType !== 0 ? f.documentSeriesId : null,
        despatchReferences: f.despatchReferences.filter((r) => r.number || r.date).map((r) => ({ number: r.number, date: r.date || null })),
        party: blankToNull(f.party),
        lines: f.lines.map((l) => {
            const discounts = l.discounts?.length
                ? l.discounts.filter((d) => d.value > 0).map((d) => ({ type: d.type, value: d.value }))
                : l.discountRate > 0
                  ? [{ type: 0, value: l.discountRate }]
                  : [];
            return blankToNull({
                ...l,
                barcode: l.barcode || null,
                discounts,
                discountRate: l.discountRate,
                withholdingRate: l.withholdingCode ? l.withholdingRate : null
            });
        })
    };
}

async function save() {
    saving.value = true;
    try {
        if (isNew.value) {
            const { data } = await api.post('/finance/invoices', payload());
            router.replace({ name: 'invoice-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put(`/finance/invoices/${route.params.id}`, payload());
            invoice.value = data;
        }
    } finally {
        saving.value = false;
    }
}

// --- Classification: internal, so it is saved on its own once the invoice is issued -------------------------
const { options: classificationOptions } = useClassificationOptions();
const canClassify = computed(() => auth.hasPermission('finance.update'));
const savingClassification = ref(false);
const classificationChanged = computed(
    () =>
        !!invoice.value &&
        ((invoice.value.categoryId ?? null) !== form.value.categoryId ||
            (invoice.value.folderId ?? null) !== form.value.folderId ||
            JSON.stringify(invoice.value.tagIds ?? []) !== JSON.stringify(form.value.tagIds))
);

async function saveClassification() {
    savingClassification.value = true;
    try {
        const { data } = await api.put(`/finance/invoices/${route.params.id}/classification`, {
            categoryId: form.value.categoryId,
            folderId: form.value.folderId,
            tagIds: form.value.tagIds
        });
        invoice.value = { ...invoice.value, categoryId: data.categoryId, folderId: data.folderId, tagIds: data.tagIds };
        form.value.tagIds = [...data.tagIds];
        toast.add({ severity: 'success', summary: 'Sınıflandırma kaydedildi', life: 2500 });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Sınıflandırma kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        savingClassification.value = false;
    }
}

const { completingStock, stockPendingFor, stockIncomplete, checkStock, completeStock, followStock } = useDocumentStock('Invoice');

const canCompleteStock = computed(
    () => invoice.value?.status === 1 && stockIncomplete.value && form.value.lines.some((l) => l.productId) && auth.hasPermission('finance.update')
);

async function issueInvoice() {
    issuing.value = true;
    try {
        const body = form.value.invoiceType === 1 ? { documentNumber: supplierDocumentNumber.value || null } : {};
        const { data } = await api.post(`/finance/invoices/${route.params.id}/issue`, body);
        invoice.value = data;
        if (form.value.lines.some((l) => l.productId)) void followStock(data.id);
    } catch (error) {
        toast.add({ severity: 'error', summary: form.value.invoiceType === 1 ? 'Fatura işlenemedi' : 'Fatura kesilemedi', detail: errorMessage(error), life: 8000 });
    } finally {
        issuing.value = false;
    }
}

// --- Document series and the number the draft would take ---------------------------------------------------
interface Series {
    id: string;
    documentType: number;
    prefix: string;
    isDefault: boolean;
    isActive: boolean;
}

const allSeries = ref<Series[]>([]);
onMounted(async () => {
    try {
        const { data } = await api.get<Series[]>('/company-settings/document-series');
        allSeries.value = data;
        pickDefaultSeries();
    } catch {
        allSeries.value = [];
    }
});

// Invoice document types 1 e-Fatura / 2 e-Arşiv are series types 0 / 1.
const seriesOptions = computed(() =>
    allSeries.value
        .filter((s) => s.isActive && s.documentType === form.value.documentType - 1)
        .map((s) => ({ label: s.isDefault ? `${s.prefix} (varsayılan)` : s.prefix, value: s.id, isDefault: s.isDefault }))
);
const showSeries = computed(() => isOutgoing.value && form.value.documentType !== 0);

function pickDefaultSeries() {
    if (!isDraft.value || !showSeries.value) return;
    if (seriesOptions.value.some((s) => s.value === form.value.documentSeriesId)) return;
    form.value.documentSeriesId = seriesOptions.value.find((s) => s.isDefault)?.value ?? null;
}
watch(() => form.value.documentType, pickDefaultSeries);

const nextNumber = ref<string | null>(null);
watch(
    () => [isDraft.value, form.value.invoiceType, form.value.documentType, form.value.documentSeriesId, form.value.invoiceDate] as const,
    async ([draft, type, documentType, seriesId, date]) => {
        nextNumber.value = null;
        if (!draft || type !== 0 || documentType === 0) return;
        try {
            const { data } = await api.get<{ documentNumber: string | null }>('/finance/invoices/next-number', {
                params: { invoiceType: type, documentType, seriesId: seriesId || undefined, invoiceDate: date || undefined }
            });
            nextNumber.value = data.documentNumber;
        } catch {
            nextNumber.value = null;
        }
    },
    { immediate: true }
);

// --- Customer: picking a card fills the party and the due date ---------------------------------------------
let dueDays: number | null = null;

function addDays(date: string, days: number) {
    const d = new Date(`${date}T00:00:00Z`);
    d.setUTCDate(d.getUTCDate() + days);
    return d.toISOString().split('T')[0];
}

function onCustomerSelected(customer: CustomerLookup) {
    // A sale to a card without its own due days falls back on the company's.
    dueDays = isOutgoing.value ? (customer.salesDueDays ?? companyDefaults.value.defaultSalesDueDays) : customer.purchaseDueDays;
    if (dueDays != null && form.value.invoiceDate) {
        form.value.dueDate = addDays(form.value.invoiceDate, dueDays);
    }
    // A buyer abroad is not in GİB's registry; asking would turn the export into an e-archive invoice.
    if (!isOutgoing.value || form.value.documentType === 0 || isExport.value) return;
    // A card with e-Fatura mailboxes is an e-invoice to its default one; otherwise GİB's registry decides.
    if (customer.aliases.some((a) => a.documentKind === 1)) {
        form.value.documentType = 1;
        taxpayerNote.value = null;
    } else if (customer.taxNumber) {
        lookUpTaxpayer(customer.taxNumber);
    }
}

watch(
    () => form.value.invoiceDate,
    (date) => {
        if (isDraft.value && dueDays != null && date) form.value.dueDate = addDays(date, dueDays);
    }
);

// --- GİB taxpayer lookup for a buyer typed by hand -----------------------------------------------------------
// GİB's registry says whether the buyer receives e-invoices: then it is an e-invoice to one of its inboxes,
// otherwise an e-archive invoice. Paper invoices are left as they are.
const taxpayer = ref<Taxpayer | null>(null);
const taxpayerNote = ref<{ severity: string; text: string } | null>(null);
const lookingUp = ref(false);
let lastLookup = '';

async function lookUpTaxpayer(taxNumber: string) {
    if (!isDraft.value || !isOutgoing.value || isExport.value || taxNumber === lastLookup || !auth.hasPermission('einvoice.read')) {
        return;
    }

    lastLookup = taxNumber;
    lookingUp.value = true;
    taxpayer.value = null;
    taxpayerNote.value = null;
    try {
        const data = await findTaxpayer(taxNumber);
        taxpayer.value = data;
        if (form.value.documentType !== 0) {
            form.value.documentType = 1;
        }
        if (!data.aliases.includes(form.value.party.pkAlias)) {
            form.value.party.pkAlias = data.aliases[0] ?? '';
        }
        if (!form.value.party.name) {
            form.value.party.name = data.name;
        }
        taxpayerNote.value = { severity: 'success', text: `${data.name} e-fatura mükellefi; e-fatura olarak kesilecek.` };
    } catch (error: any) {
        if (error?.response?.status === 404) {
            if (form.value.documentType === 1) {
                form.value.documentType = 2;
            }
            form.value.party.pkAlias = '';
            taxpayerNote.value = { severity: 'info', text: 'Alıcı e-fatura mükellefi değil; e-arşiv olarak kesilecek.' };
        } else {
            lastLookup = '';
            taxpayerNote.value = { severity: 'warn', text: `Mükellef sorgulanamadı: ${errorMessage(error)}` };
        }
    } finally {
        lookingUp.value = false;
    }
}

// --- Payment ------------------------------------------------------------------------------------------------
// A public-sector (KAMU) e-invoice names the account the institution pays into; the company's accounts are offered.
const isPublic = computed(() => isOutgoing.value && form.value.documentType === 1 && form.value.scenario === 6);
const bankAccounts = ref<{ label: string; value: string }[] | null>(null);
watch(
    () => isPublic.value || activeTab.value === 'payment',
    async (needed) => {
        if (!needed || bankAccounts.value) return;
        try {
            const { data } = await api.get<any[]>('/company-settings/bank-accounts/');
            bankAccounts.value = data.filter((a) => a.isActive).map((a) => ({ label: `${a.bankName} — ${a.iban}`, value: a.iban }));
        } catch {
            bankAccounts.value = [];
        }
    },
    { immediate: true }
);

// --- References ---------------------------------------------------------------------------------------------
function addDespatchReference() {
    form.value.despatchReferences.push({ number: '', date: '' });
}

// --- Header -------------------------------------------------------------------------------------------------
// An issued outgoing e-invoice or e-archive invoice goes to the integrator from here.
const showEDocument = computed(
    () => !isNew.value && [1, 2].includes(invoice.value?.status) && invoice.value?.invoiceType === 0 && [1, 2].includes(invoice.value?.documentType) && auth.hasPermission('einvoice.read')
);
const statusLabel = computed(() => ['Taslak', 'Kesildi', 'İptal'][invoice.value?.status ?? 0]);

// A draft, or an issued invoice that is not an outgoing e-document, is cancelled here; an issued
// outgoing e-document is cancelled at GİB through the e-document panel instead.
const confirm = useConfirm();
const cancelling = ref(false);
const canCancel = computed(
    () =>
        !isNew.value &&
        !!invoice.value &&
        invoice.value.status !== 2 &&
        auth.hasPermission('finance.update') &&
        (invoice.value.status === 0 || invoice.value.invoiceType !== 0 || invoice.value.documentType === 0)
);

function cancelInvoice() {
    const draft = invoice.value?.status === 0;
    confirm.require({
        header: draft ? 'Taslağı iptal et' : 'Faturayı iptal et',
        message: draft
            ? 'Taslak fatura iptal edilecek ve bir daha düzenlenemeyecek. Devam edilsin mi?'
            : 'Kesilmiş fatura iptal edilecek. Bu işlem geri alınamaz. Devam edilsin mi?',
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'İptal et', severity: 'danger' },
        accept: async () => {
            cancelling.value = true;
            try {
                await api.delete(`/finance/invoices/${route.params.id}`);
                toast.add({ severity: 'success', summary: 'Fatura iptal edildi.', life: 3000 });
                await load();
            } catch (error) {
                toast.add({ severity: 'error', summary: 'Fatura iptal edilemedi', detail: errorMessage(error), life: 8000 });
            } finally {
                cancelling.value = false;
            }
        }
    });
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold">
                    {{ isNew ? `Yeni ${invoiceCategoryLabel}` : `${invoiceCategoryLabel}: ${invoice?.documentNumber ?? 'Taslak'}` }}
                </h2>
                <span v-if="invoice" class="text-sm text-gray-500">
                    {{ statusLabel }}<template v-if="invoice.ettn"> · ETTN: {{ invoice.ettn }}</template>
                </span>
                <div v-if="isDraft && showSeries" class="text-sm text-muted-color">
                    Kesilince alacağı numara: <span class="font-semibold">{{ nextNumber ?? '—' }}</span>
                </div>
            </div>
            <div class="flex gap-2 items-center">
                <Button label="Geri" icon="pi pi-arrow-left" text @click="router.push({ name: 'invoices' })" />
                <Button v-if="canCreateReturn" label="İade Faturası Oluştur" icon="pi pi-replay" outlined @click="createReturnInvoice" />
                <Button v-if="canCompleteStock" label="Stok hareketini tamamla" icon="pi pi-box" outlined :loading="completingStock" @click="completeStock(String(route.params.id))" />
                <Button v-if="canCancel" label="İptal Et" icon="pi pi-ban" severity="danger" outlined :loading="cancelling" @click="cancelInvoice" />
                <Button v-if="isDraft" label="Kaydet" icon="pi pi-save" :loading="saving" @click="save" />
                <InputText v-if="!isNew && isDraft && form.invoiceType === 1" v-model="supplierDocumentNumber" :placeholder="isReturn ? 'Müşteri iade belge no' : 'Tedarikçi belge no'" />
                <Button v-if="!isNew && isDraft" :label="form.invoiceType === 1 ? 'Faturayı İşle' : 'Fatura Kes'" icon="pi pi-send" severity="success" :loading="issuing" :disabled="invoice?.issueProblems?.length > 0" @click="issueInvoice" />
            </div>
        </div>

        <Message v-if="invoice?.status === 1 && stockPendingFor === invoice.id" severity="warn" class="mb-4">{{ STOCK_PENDING_MESSAGE }}</Message>
        <Message v-if="isDraft && invoice?.issueProblems?.length" severity="warn" class="mb-4">
            <div class="font-semibold mb-1">Faturayı kesmeden önce tamamlanması gerekenler:</div>
            <ul class="list-disc ml-5">
                <li v-for="problem in invoice.issueProblems" :key="problem">{{ problem }}</li>
            </ul>
        </Message>

        <EDocumentPanel v-if="showEDocument" :invoiceId="String(route.params.id)" :documentNumber="invoice?.documentNumber"
            :cancelled="invoice?.status === 2" @cancelled="load" />

        <Tabs v-model:value="activeTab">
            <TabList>
                <Tab value="info">Fatura Bilgileri</Tab>
                <Tab value="payment">Ödeme Bilgileri</Tab>
                <Tab value="references">Referanslar</Tab>
            </TabList>
            <TabPanels>
                <TabPanel value="info">
                    <div class="grid grid-cols-1 xl:grid-cols-3 gap-6 mb-6">
                        <!-- Buyer (seller on a purchase) -->
                        <div>
                            <Message v-if="taxpayerNote && isDraft" :severity="taxpayerNote.severity" class="mb-3">{{ taxpayerNote.text }}</Message>
                            <PartyPicker v-model:party="form.party" v-model:customerId="form.customerId" :customerType="isPurchaseSide ? 1 : 0"
                                :title="isPurchaseSide ? 'Tedarikçi' : 'Müşteri'" :showAlias="isEInvoice && isOutgoing && !isExport" :foreign="isExport" :aliasKind="1"
                                :extraAliases="taxpayer?.aliases ?? []" :lookingUp="lookingUp" :disabled="!isDraft" :required="isOutgoing"
                                @selected="onCustomerSelected" @taxNumberEntered="lookUpTaxpayer" />
                        </div>

                        <!-- Date, time, scenario and type -->
                        <div class="grid grid-cols-2 gap-3 content-start">
                            <div v-if="isNew" class="flex flex-col gap-1 col-span-2">
                                <label class="font-semibold text-sm">Fatura Türü</label>
                                <Select v-model="invoiceMode" :options="invoiceModeOptions" optionLabel="label" optionValue="value" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Fatura Tarihi</label>
                                <InputText v-model="form.invoiceDate" type="date" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Fatura Saati</label>
                                <InputText v-model="form.issueTime" type="time" :disabled="!isDraft" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Belge Türü</label>
                                <Select v-model="form.documentType" :options="documentTypeOptions" optionLabel="label" optionValue="value" :disabled="!isDraft"
                                    class="field-required" />
                            </div>
                            <div v-if="isEInvoice" class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Senaryo</label>
                                <Select v-model="form.scenario" :options="scenarioOptions" optionLabel="label" optionValue="value" :disabled="!isDraft"
                                    class="field-required" @change="onScenarioChange" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Fatura Tipi</label>
                                <Select v-model="form.kind" :options="kindOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Vade Tarihi</label>
                                <InputText v-model="form.dueDate" type="date" :disabled="!isDraft" />
                            </div>
                            <template v-if="isExport">
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Teslim Şartı (Incoterms)</label>
                                    <Select v-model="form.incotermsCode" :options="incotermsOptions" placeholder="Seçin" :disabled="!isDraft"
                                        class="field-required" />
                                </div>
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Taşıma Şekli</label>
                                    <Select v-model="form.transportModeCode" :options="transportModeOptions" optionLabel="label" optionValue="value"
                                        placeholder="Seçin" :disabled="!isDraft" class="field-required" />
                                </div>
                                <small class="col-span-2 text-muted-color">
                                    Alıcıya yurt dışındaki müşteriyi yazın; fatura GİB'e Gümrük Bakanlığı adına gönderilir. Teslim adresi alıcının adresidir.
                                </small>
                            </template>
                            <template v-if="isReturn">
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">İade Edilen Fatura No</label>
                                    <InputText v-model="form.returnInvoiceNumber" :disabled="!isDraft" class="field-required" />
                                </div>
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">İade Edilen Fatura Tarihi</label>
                                    <InputText v-model="form.returnInvoiceDate" type="date" :disabled="!isDraft" class="field-required" />
                                </div>
                            </template>
                        </div>

                        <!-- Currency, rate and series -->
                        <div class="grid grid-cols-2 gap-3 content-start">
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Para Birimi</label>
                                <Select v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" filter :disabled="!isDraft"
                                    class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Kur</label>
                                <InputNumber v-model="form.exchangeRate" :minFractionDigits="4" :disabled="!isDraft || form.currency === DEFAULT_CURRENCY" locale="tr-TR" fluid
                                    :class="form.currency !== DEFAULT_CURRENCY ? 'field-required' : ''" />
                            </div>
                            <div v-if="showSeries" class="flex flex-col gap-1 col-span-2">
                                <label class="font-semibold text-sm">Seri</label>
                                <Select v-model="form.documentSeriesId" :options="seriesOptions" optionLabel="label" optionValue="value" :disabled="!isDraft"
                                    placeholder="Varsayılan seri" showClear fluid />
                                <small v-if="isDraft && !seriesOptions.length" class="text-red-500">Bu belge türü için tanımlı seri yok; kesmeden önce Ayarlar &gt; Belge Serileri'nden bir seri ekleyin.</small>
                                <small v-else-if="isDraft && !seriesOptions.some((s) => s.isDefault) && !form.documentSeriesId" class="text-red-500">Bu belge türünün varsayılan serisi yok; bir seri seçin ya da Belge Serileri'nden varsayılan yapın.</small>
                            </div>
                            <ClassificationFields v-model:categoryId="form.categoryId" v-model:folderId="form.folderId" v-model:tagIds="form.tagIds"
                                :options="classificationOptions" :disabled="!isDraft && !canClassify" />
                            <div v-if="!isDraft && canClassify" class="col-span-2 flex items-center justify-end gap-2">
                                <small class="text-muted-color">Sınıflandırma iç bilgidir; kesilmiş faturada da değiştirilebilir.</small>
                                <Button label="Sınıflandırmayı kaydet" icon="pi pi-tags" size="small" outlined :disabled="!classificationChanged"
                                    :loading="savingClassification" @click="saveClassification" />
                            </div>
                        </div>
                    </div>

                    <h3 class="text-lg font-semibold mb-2">Kalemler</h3>
                    <Message v-if="directionWarning && isDraft" severity="warn" closable class="mb-3" @close="directionWarning = false">
                        Fatura yönü değişti, mevcut satırların fiyat ve KDV'si önceki yöne göre dolduruldu ve değişmedi. Satırları kontrol edip gerekirse düzeltin.
                    </Message>
                    <DocumentLinesGrid v-model="form.lines" :disabled="!isDraft" :amounts="totals.lines" :incoming="isPurchaseSide" :linkOnly="!isOutgoing && !!invoice?.ettn" :withholding="isWithholding" :exported="isExport" :lineDefaults="lineDefaults" />

                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 mt-6">
                        <div class="flex flex-col gap-3">
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Not</label>
                                <Textarea v-model="form.notes" rows="4" :disabled="!isDraft" maxlength="2000" />
                            </div>
                            <div class="flex items-center gap-2">
                                <ToggleSwitch v-model="form.replacesDespatch" inputId="replaces-despatch" :disabled="!isDraft" />
                                <label for="replaces-despatch">İrsaliye yerine geçer</label>
                            </div>
                        </div>
                        <div class="flex justify-end items-start">
                            <InvoiceTotalsPanel v-model:discountRate="form.invoiceDiscountRate" v-model:discountAmount="form.invoiceDiscountAmount"
                                v-model:rounding="form.roundingAmount" :totals="totals" :currency="currencyCode" :disabled="!isDraft" />
                        </div>
                    </div>
                </TabPanel>

                <TabPanel value="payment">
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4 max-w-4xl">
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Ödeme Şekli</label>
                            <Select v-model="form.paymentMeansCode" :options="paymentMeansOptions" optionLabel="label" optionValue="value" showClear
                                placeholder="Seçilmedi" :disabled="!isDraft" fluid />
                        </div>
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Son Ödeme Tarihi</label>
                            <InputText v-model="form.paymentDueDate" type="date" :disabled="!isDraft" />
                        </div>
                        <div class="flex flex-col gap-1 md:col-span-2">
                            <label class="font-semibold text-sm">Ödeme IBAN'ı</label>
                            <Select v-model="form.paymentIban" :options="bankAccounts ?? []" optionLabel="label" optionValue="value" editable
                                placeholder="Banka hesabı seçin veya IBAN yazın" :disabled="!isDraft" fluid :class="isPublic ? 'field-required' : ''" />
                            <small class="text-muted-color">
                                <template v-if="isPublic">Kamu faturasında kurumun ödeme yapacağı IBAN zorunludur.</template>
                                <template v-else>IBAN, e-belgeye bir ödeme şekli, son ödeme tarihi ya da açıklama ile birlikte yazılır.</template>
                            </small>
                        </div>
                        <div class="flex flex-col gap-1 md:col-span-2">
                            <label class="font-semibold text-sm">Açıklama</label>
                            <Textarea v-model="form.paymentNote" rows="2" maxlength="500" :disabled="!isDraft" />
                        </div>
                    </div>
                </TabPanel>

                <TabPanel value="references">
                    <div class="flex flex-col gap-6 max-w-3xl">
                        <div class="flex flex-col gap-2">
                            <h3 class="text-lg font-semibold m-0">İrsaliyeler</h3>
                            <div v-for="(reference, index) in form.despatchReferences" :key="index" class="flex gap-2 items-center">
                                <InputText v-model="reference.number" placeholder="İrsaliye no" maxlength="50" :disabled="!isDraft" class="field-required flex-1" />
                                <InputText v-model="reference.date" type="date" :disabled="!isDraft" class="field-required" />
                                <Button v-if="isDraft" icon="pi pi-trash" text rounded severity="danger" @click="form.despatchReferences.splice(index, 1)" />
                            </div>
                            <span v-if="!form.despatchReferences.length" class="text-muted-color text-sm">İrsaliye referansı yok.</span>
                            <div v-if="isDraft">
                                <Button label="İrsaliye Ekle" icon="pi pi-plus" size="small" outlined @click="addDespatchReference" />
                            </div>
                        </div>
                        <div class="flex flex-col gap-2">
                            <h3 class="text-lg font-semibold m-0">Sipariş</h3>
                            <div class="grid grid-cols-2 gap-3">
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Sipariş No</label>
                                    <InputText v-model="form.orderNumber" maxlength="50" :disabled="!isDraft" :class="form.orderDate ? 'field-required' : ''" />
                                </div>
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Sipariş Tarihi</label>
                                    <InputText v-model="form.orderDate" type="date" :disabled="!isDraft" :class="form.orderNumber ? 'field-required' : ''" />
                                </div>
                            </div>
                        </div>
                    </div>
                </TabPanel>
            </TabPanels>
        </Tabs>
    </div>
</template>
