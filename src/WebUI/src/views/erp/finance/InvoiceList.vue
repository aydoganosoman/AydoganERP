<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';
import ListToolbar from '@/components/list/ListToolbar.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { defaultPeriod, type Period } from '@/lib/period';
import { useClassificationOptions } from '@/lib/classification';
import ClassificationFilters from '@/components/classification/ClassificationFilters.vue';
import ClassifyDialog from '@/components/classification/ClassifyDialog.vue';
import TagChips from '@/components/classification/TagChips.vue';
import { downloadFile, downloadPost, errorMessage, formatDate, formatMoney, statusWord, submissionStatuses, type Submission } from '@/lib/einvoice';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import {
    documentTypeOptions,
    eDocumentFilterOptions,
    eDocumentWords,
    invoiceStatusOptions,
    invoiceStatuses,
    isSendable,
    kindOptions,
    labelOf,
    scenarioOptions,
    type InvoiceSummary
} from '@/lib/invoices';

// Sales and purchase invoices, newest first, with where each e-document stands at GİB. Filters start from the
// URL, so other screens can link here filtered (e.g. ?status=1&eDocumentStatus=5).
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const { shortOptions: currencyOptions } = useCurrencies();
const canSend = computed(() => auth.hasPermission('einvoice.send'));
const canReadEDocuments = computed(() => auth.hasPermission('einvoice.read'));

const list = useServerList<InvoiceSummary, InvoiceFilters>({
    url: '/finance/invoices',
    filters: () => ({
        invoiceType: 0,
        isReturn: false,
        period: defaultPeriod(),
        q: '',
        status: null,
        eDocumentStatus: null,
        documentType: null,
        scenario: null,
        kind: null,
        currency: null,
        minTotal: null,
        maxTotal: null,
        categoryId: null,
        folderId: null,
        tagIds: null
    }),
    onError: (error) => toast.add({ severity: 'error', summary: 'Faturalar okunamadı', detail: errorMessage(error), life: 5000 })
});
type InvoiceFilters = {
    invoiceType: number;
    isReturn: boolean;
    period: Period;
    q: string;
    status: number | null;
    eDocumentStatus: number | null;
    documentType: number | null;
    scenario: number | null;
    kind: number | null;
    currency: string | null;
    minTotal: number | null;
    maxTotal: number | null;
    categoryId: string | null;
    folderId: string | null;
    /** Comma-joined tag ids; an invoice with any of them matches. */
    tagIds: string | null;
};
const { rows, total, loading, first, pageSize, filters, selection } = list;
const detailCount = computed(() => list.countChanged(['eDocumentStatus', 'documentType', 'scenario', 'kind', 'currency', 'minTotal', 'maxTotal', 'categoryId', 'folderId', 'tagIds']));
const isOutgoing = computed(() => filters.invoiceType === 0);

type InvoiceTabKey = 'sales' | 'purchase' | 'sales-return' | 'purchase-return';
const activeTab = computed<InvoiceTabKey>(() => {
    if (filters.isReturn) return filters.invoiceType === 0 ? 'purchase-return' : 'sales-return';
    return filters.invoiceType === 0 ? 'sales' : 'purchase';
});

const newInvoiceLabel = computed(() => {
    switch (activeTab.value) {
        case 'purchase-return':
            return 'Yeni Alıştan İade';
        case 'sales-return':
            return 'Yeni Satıştan İade';
        default:
            return 'Yeni Fatura';
    }
});

function openNewInvoice() {
    router.push({
        name: 'invoice-new',
        query: {
            invoiceType: String(filters.invoiceType),
            ...(filters.isReturn ? { kind: '2' } : {})
        }
    });
}

const busy = ref<string | null>(null);
const canClassify = computed(() => auth.hasPermission('finance.update'));
const { options: classificationOptions } = useClassificationOptions();
const classifyVisible = ref(false);

const columns: AppTableColumn<InvoiceSummary>[] = [
    { key: 'documentType', defaultLabel: 'Belge Tipi', format: (row) => labelOf(documentTypeOptions, row.documentType) },
    {
        key: 'documentNumber',
        defaultLabel: 'Belge No',
        locked: true,
        field: 'documentNumber',
        filterValue: (row) =>
            [
                row.documentNumber || 'Taslak',
                row.classification?.category,
                row.classification?.folder,
                ...(row.classification?.tags?.map((t) => t.name) ?? [])
            ]
                .filter(Boolean)
                .join(' ')
    },
    { key: 'invoiceDate', defaultLabel: 'Tarih', format: (row) => formatDate(row.invoiceDate) },
    { key: 'kind', defaultLabel: 'Fatura Tipi', format: (row) => labelOf(kindOptions, row.kind) },
    { key: 'scenario', defaultLabel: 'Senaryo', format: (row) => (row.scenario ? labelOf(scenarioOptions, row.scenario) : '-') },
    { key: 'customerName', defaultLabel: 'Unvan', minWidth: '14rem', field: 'customerName', format: (row) => row.customerName || '-' },
    { key: 'taxNumber', defaultLabel: 'VKN/TCKN', field: 'taxNumber', format: (row) => row.taxNumber || '-' },
    {
        key: 'payableTotal',
        defaultLabel: 'Tutar',
        align: 'right',
        format: (row) => formatMoney(row.payableTotal, row.currency || DEFAULT_CURRENCY)
    },
    { key: 'currency', defaultLabel: 'Para Birimi', format: (row) => row.currency || '-' },
    {
        key: 'status',
        defaultLabel: 'Durum',
        filterValue: (row) =>
            [
                statusWord(invoiceStatuses, row.status).label,
                row.eDocument ? (eDocumentWords[row.eDocument.status]?.label ?? String(row.eDocument.status)) : isSendable(row) ? 'Gönderilmedi' : ''
            ]
                .filter(Boolean)
                .join(' ')
    },
    { key: 'ettn', defaultLabel: 'ETTN', field: 'ettn', format: (row) => row.ettn || '-' }
];

onMounted(list.load);

function onTab(value: string | number) {
    const tab = String(value) as InvoiceTabKey;
    filters.invoiceType = tab === 'sales' || tab === 'purchase-return' ? 0 : 1;
    filters.isReturn = tab === 'sales-return' || tab === 'purchase-return';
    filters.kind = null;
    list.apply();
}

function goToDetail(event: { data: InvoiceSummary; originalEvent: Event }) {
    // Ticking a row or pressing one of its buttons is not opening it.
    if ((event.originalEvent.target as HTMLElement | null)?.closest('button, a, .p-checkbox, [data-pc-section="rowcheckbox"]')) return;
    router.push({ name: 'invoice-detail', params: { id: event.data.id } });
}

const canSendRow = (row: InvoiceSummary) => canSend.value && isSendable(row) && !row.eDocument;
const hasPdf = (row: InvoiceSummary) => !!row.eDocument?.sentAt;

// Asking twice returns the same submission, so the button is safe on an invoice already sent.
async function sendEDocument(row: InvoiceSummary) {
    busy.value = `${row.id}:send`;
    try {
        const { data } = await api.post<Submission>(`/einvoice/invoices/${row.id}/send`);
        toast.add({
            severity: data.status === 6 ? 'warn' : 'success',
            summary: `${row.documentNumber}: ${statusWord(submissionStatuses, data.status).label}`,
            detail: data.detail ?? (data.status === 1 ? 'Arka planda entegratöre gönderilecek.' : undefined),
            life: 4000
        });
        list.replaceRow({ ...row, eDocument: { status: data.status, providerStatus: data.providerStatus, detail: data.detail, queuedAt: data.queuedAt, sentAt: data.sentAt } });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'E-belge gönderilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

async function downloadPdf(row: InvoiceSummary) {
    busy.value = `${row.id}:pdf`;
    try {
        await downloadFile(`/einvoice/invoices/${row.id}/pdf`, `${row.documentNumber}.pdf`);
    } catch (error) {
        toast.add({ severity: 'error', summary: 'PDF indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

async function copyEttn(ettn: string) {
    try {
        await navigator.clipboard.writeText(ettn);
        toast.add({ severity: 'info', summary: 'ETTN kopyalandı', detail: ettn, life: 2500 });
    } catch {
        toast.add({ severity: 'warn', summary: 'Kopyalanamadı', detail: ettn, life: 5000 });
    }
}

// Bulk actions on the selected rows.
const sendableSelected = computed(() => selection.value.filter((r) => canSendRow(r)));
const pdfSelected = computed(() => selection.value.filter(hasPdf));

interface BulkSendResult {
    queued: number;
    skipped: number;
    items: { invoiceId: string; queued: boolean; status: number | null; reason: string | null }[];
}

async function bulkSend() {
    const chosen = selection.value;
    const notEligible = chosen.filter((r) => !canSendRow(r));
    const ids = chosen.filter((r) => canSendRow(r)).map((r) => r.id);
    if (!ids.length) {
        toast.add({ severity: 'warn', summary: 'Gönderilecek fatura yok', detail: 'Seçili faturaların hiçbiri gönderilebilir durumda değil (kesilmiş, gönderilmemiş e-fatura/e-arşiv olmalı).', life: 6000 });
        return;
    }

    busy.value = 'bulk:send';
    try {
        const { data } = await api.post<BulkSendResult>('/einvoice/invoices/bulk-send', { ids });
        const numberOf = (id: string) => chosen.find((r) => r.id === id)?.documentNumber ?? 'Fatura';
        const reasons = data.items.filter((i) => !i.queued).map((i) => `${numberOf(i.invoiceId)}: ${i.reason}`);
        const skipped = data.skipped + notEligible.length;
        if (notEligible.length) reasons.unshift(`${notEligible.length} fatura uygun olmadığı için seçimden çıkarıldı.`);
        toast.add({
            severity: skipped ? 'warn' : 'success',
            summary: `${data.queued} fatura gönderime alındı${skipped ? `, ${skipped} atlandı` : ''}`,
            detail: reasons.slice(0, 5).join('\n') + (reasons.length > 5 ? `\n… ve ${reasons.length - 5} daha` : ''),
            life: skipped ? 10000 : 4000
        });
        await list.load();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Toplu gönderim yapılamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

async function bulkPdf() {
    const ids = pdfSelected.value.map((r) => r.id);
    if (!ids.length) {
        toast.add({ severity: 'warn', summary: 'PDF yok', detail: 'Yalnızca entegratöre gönderilmiş faturaların PDF’i indirilebilir.', life: 5000 });
        return;
    }

    busy.value = 'bulk:pdf';
    try {
        await downloadPost('/einvoice/documents/bulk-pdf', { ids }, 'faturalar.zip');
        if (ids.length < selection.value.length) {
            toast.add({ severity: 'info', summary: `${ids.length} faturanın PDF’i indirildi`, detail: `${selection.value.length - ids.length} fatura henüz gönderilmediği için atlandı.`, life: 5000 });
        }
    } catch (error) {
        toast.add({ severity: 'error', summary: 'PDF’ler indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

async function exportCsv() {
    busy.value = 'export';
    try {
        await downloadFile('/finance/invoices/export', 'faturalar.csv', list.params());
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Excel’e aktarılamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

const shortEttn = (ettn: string) => `${ettn.slice(0, 8)}…`;
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Faturalar</h2>
            <Button :label="newInvoiceLabel" icon="pi pi-plus" @click="openNewInvoice" />
        </div>

        <Tabs :value="activeTab" @update:value="onTab">
            <TabList>
                <Tab value="sales">Satış Faturaları</Tab>
                <Tab value="purchase">Alış Faturaları</Tab>
                <Tab value="sales-return">Satıştan İade</Tab>
                <Tab value="purchase-return">Alıştan İade</Tab>
            </TabList>
        </Tabs>

        <div class="mt-3">
            <ListToolbar :selectedCount="selection.length" :detailCount="detailCount" :loading="loading" @filter="list.apply" @clear="list.clear"
                @clear-selection="selection = []">
                <template #quick>
                    <PeriodFilter v-model="filters.period" placeholder="Dönem" @change="list.apply" />
                    <IconField>
                        <InputIcon class="pi pi-search" />
                        <InputText v-model="filters.q" placeholder="Belge no, unvan, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                    </IconField>
                    <Select v-model="filters.status" :options="invoiceStatusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar"
                        showClear class="w-40" aria-label="Durum" @change="list.apply" />
                </template>
                <template #actions>
                    <Button label="Excel’e aktar" icon="pi pi-file-excel" outlined severity="secondary" :loading="busy === 'export'" @click="exportCsv" />
                </template>
                <template #detail>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold" for="f-doc-type">Belge türü</label>
                        <Select id="f-doc-type" v-model="filters.documentType" :options="documentTypeOptions" optionLabel="label" optionValue="value" placeholder="Tümü" showClear />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold" for="f-scenario">Senaryo</label>
                        <Select id="f-scenario" v-model="filters.scenario" :options="scenarioOptions" optionLabel="label" optionValue="value" placeholder="Tümü" showClear />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold" for="f-kind">Fatura tipi</label>
                        <Select id="f-kind" v-model="filters.kind" :options="kindOptions" optionLabel="label" optionValue="value" placeholder="Tümü" showClear />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold" for="f-currency">Para birimi</label>
                        <Select id="f-currency" v-model="filters.currency" :options="currencyOptions" optionLabel="label" optionValue="value" filter placeholder="Tümü" showClear />
                    </div>
                    <div class="flex flex-col gap-1">
                        <span class="font-semibold">Tutar aralığı (ödenecek)</span>
                        <div class="flex gap-2">
                            <InputNumber v-model="filters.minTotal" placeholder="En az" :min="0" :maxFractionDigits="2" locale="tr-TR" inputClass="w-full" aria-label="En az tutar" />
                            <InputNumber v-model="filters.maxTotal" placeholder="En çok" :min="0" :maxFractionDigits="2" locale="tr-TR" inputClass="w-full" aria-label="En çok tutar" />
                        </div>
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold" for="f-edoc">E-belge durumu</label>
                        <Select id="f-edoc" v-model="filters.eDocumentStatus" :options="eDocumentFilterOptions" optionLabel="label" optionValue="value" placeholder="Tümü" showClear />
                    </div>
                    <ClassificationFilters v-model:categoryId="filters.categoryId" v-model:folderId="filters.folderId" v-model:tagIds="filters.tagIds"
                        :options="classificationOptions" />
                </template>
                <template #bulk>
                    <Button v-if="canClassify" label="Sınıflandır" icon="pi pi-tags" size="small" outlined @click="classifyVisible = true" />
                    <Button v-if="isOutgoing && canSend" label="E-belge gönder" icon="pi pi-send" size="small" :disabled="!sendableSelected.length"
                        :loading="busy === 'bulk:send'" v-tooltip.bottom="`${sendableSelected.length} fatura gönderilebilir`" @click="bulkSend" />
                    <Button v-if="isOutgoing && canReadEDocuments" label="PDF indir" icon="pi pi-file-pdf" size="small" outlined :disabled="!pdfSelected.length"
                        :loading="busy === 'bulk:pdf'" v-tooltip.bottom="`${pdfSelected.length} faturanın PDF’i var`" @click="bulkPdf" />
                </template>
            </ListToolbar>
        </div>

        <AppDataTable
            v-model:selection="selection"
            table-key="finance.invoices"
            :columns="columns"
            :value="rows"
            default-density="small"
            :loading="loading"
            lazy
            paginator
            :rows="pageSize"
            :first="first"
            :totalRecords="total"
            :rowsPerPageOptions="rowsPerPageOptions"
            :paginatorTemplate="paginatorTemplate"
            :currentPageReportTemplate="currentPageReportTemplate"
            dataKey="id"
            rowHover
            class="cursor-pointer"
            scrollable
            @page="list.onPage"
            @row-click="goToDetail"
        >
            <template #empty>
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan fatura yok.</div>
            </template>
            <template #leading-columns>
                <Column selectionMode="multiple" headerStyle="width: 3rem" :reorderableColumn="false" />
            </template>
            <template #cell-documentNumber="{ data }">
                <span v-if="data.documentNumber" class="font-medium">{{ data.documentNumber }}</span>
                <span v-else class="text-muted-color">Taslak</span>
                <div v-if="data.classification" class="mt-1 flex flex-col gap-1">
                    <span v-if="data.classification.category || data.classification.folder" class="text-xs text-muted-color">
                        {{ [data.classification.category, data.classification.folder].filter(Boolean).join(' · ') }}
                    </span>
                    <TagChips :tags="data.classification.tags" />
                </div>
            </template>
            <template #cell-payableTotal="{ data }">
                <span class="font-medium whitespace-nowrap">{{ formatMoney(data.payableTotal, data.currency || DEFAULT_CURRENCY) }}</span>
            </template>
            <template #cell-status="{ data }">
                <Tag :value="statusWord(invoiceStatuses, data.status).label" :severity="statusWord(invoiceStatuses, data.status).severity" />
                <div v-if="data.eDocument" class="text-xs mt-1" :class="eDocumentWords[data.eDocument.status]?.color"
                    v-tooltip.bottom="data.eDocument.detail || data.eDocument.providerStatus || undefined">
                    {{ eDocumentWords[data.eDocument.status]?.label ?? data.eDocument.status }}
                </div>
                <div v-else-if="isSendable(data)" class="text-xs mt-1 text-muted-color">Gönderilmedi</div>
            </template>
            <template #cell-ettn="{ data }">
                <a v-if="data.ettn" class="font-mono text-xs cursor-copy text-primary" v-tooltip.left="`${data.ettn} — kopyalamak için tıklayın`"
                    @click.stop="copyEttn(data.ettn)">{{ shortEttn(data.ettn) }}</a>
                <span v-else class="text-muted-color">-</span>
            </template>
            <template #trailing-columns>
                <Column v-if="isOutgoing" style="width: 6rem" :reorderableColumn="false">
                    <template #body="{ data }">
                        <div class="flex justify-end">
                            <Button v-if="hasPdf(data) && canReadEDocuments" v-tooltip.left="'PDF'" icon="pi pi-file-pdf" text rounded aria-label="PDF indir"
                                :loading="busy === `${data.id}:pdf`" @click.stop="downloadPdf(data)" />
                            <Button v-if="canSendRow(data)" v-tooltip.left="'E-belge gönder'" icon="pi pi-send" text rounded aria-label="E-belge gönder"
                                :loading="busy === `${data.id}:send`" @click.stop="sendEDocument(data)" />
                        </div>
                    </template>
                </Column>
            </template>
        </AppDataTable>

        <ClassifyDialog v-model:visible="classifyVisible" :ids="selection.map((r) => r.id)" :options="classificationOptions" url="/finance/invoices/classify"
            noun="fatura" @done="list.load" />
    </div>
</template>
