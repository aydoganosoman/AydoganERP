<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useAuthStore } from '@/stores/auth';
import ListToolbar from '@/components/list/ListToolbar.vue';
import ColumnSettingsButton from '@/components/list/ColumnSettingsButton.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { useTableColumns, type TableColumnDef } from '@/composables/useTableColumns';
import { defaultPeriod, type Period } from '@/lib/period';
import { downloadPost, errorMessage, formatDate } from '@/lib/einvoice';
import { eDocumentWords } from '@/lib/invoices';
import api from '@/lib/axios';
import DespatchAnswersDialog from '@/components/einvoice/DespatchAnswersDialog.vue';
import { useClassificationOptions } from '@/lib/classification';
import ClassificationFilters from '@/components/classification/ClassificationFilters.vue';
import ClassifyDialog from '@/components/classification/ClassifyDialog.vue';
import TagChips from '@/components/classification/TagChips.vue';

// Despatch advices (sevk irsaliyeleri), newest first; issued ones can go out as e-İrsaliye.
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const canReadEDocuments = computed(() => auth.hasPermission('einvoice.read'));
const canInvoice = computed(() => auth.hasPermission('finance.create'));

const statusOptions = [
    { label: 'Taslak', value: 0 },
    { label: 'Kesildi', value: 1 }
];

const invoicedOptions = [
    { label: 'Faturalandırılmamış', value: 'false' },
    { label: 'Faturalandırılmış', value: 'true' }
];

type DespatchFilters = {
    period: Period;
    search: string;
    status: number | null;
    invoiced: string | null;
    categoryId: string | null;
    folderId: string | null;
    /** Comma-joined tag ids; a despatch with any of them matches. */
    tagIds: string | null;
};
const list = useServerList<any, DespatchFilters>({
    url: '/finance/despatches',
    filters: () => ({ period: defaultPeriod(), search: '', status: null, invoiced: null, categoryId: null, folderId: null, tagIds: null }),
    onError: (error) => toast.add({ severity: 'error', summary: 'İrsaliyeler okunamadı', detail: errorMessage(error), life: 5000 })
});
const { rows, total, loading, first, pageSize, filters, selection } = list;
const busy = ref<string | null>(null);
const detailCount = computed(() => list.countChanged(['categoryId', 'folderId', 'tagIds']));
const canClassify = computed(() => auth.hasPermission('finance.update'));
const { options: classificationOptions } = useClassificationOptions();
const classifyVisible = ref(false);

const defaultColumns: TableColumnDef[] = [
    { key: 'documentNumber', defaultLabel: 'Belge No', locked: true },
    { key: 'customerName', defaultLabel: 'Alıcı' },
    { key: 'despatchDate', defaultLabel: 'İrsaliye Tarihi' },
    { key: 'shipmentDate', defaultLabel: 'Sevk Tarihi' },
    { key: 'taxNumber', defaultLabel: 'VKN / TCKN' },
    { key: 'status', defaultLabel: 'Durum' },
    { key: 'invoiced', defaultLabel: 'Faturalandırıldı' }
];
const { columns, visibleColumns, saving: savingColumns, hasCustomizations, saveColumns, resetColumns } = useTableColumns('finance.despatches', defaultColumns);

onMounted(list.load);

function goToDetail(event: { data: any; originalEvent: Event }) {
    if ((event.originalEvent.target as HTMLElement | null)?.closest('button, a, .p-checkbox, [data-pc-section="rowcheckbox"]')) return;
    router.push({ name: 'despatch-detail', params: { id: event.data.id } });
}

// Only despatches sent as e-İrsaliye have a PDF; the zip lists the others in a text file.
async function bulkPdf() {
    const ids = selection.value.filter((r) => r.status === 1).map((r) => r.id);
    if (!ids.length) {
        toast.add({ severity: 'warn', summary: 'PDF yok', detail: 'Yalnızca kesilip gönderilmiş irsaliyelerin PDF’i indirilebilir.', life: 5000 });
        return;
    }
    busy.value = 'bulk:pdf';
    try {
        await downloadPost('/einvoice/documents/bulk-pdf', { ids }, 'irsaliyeler.zip');
    } catch (error) {
        toast.add({ severity: 'error', summary: 'PDF’ler indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

// Bills the selected despatches on one sales invoice draft; all must be issued, unbilled and for one receiver.
async function invoiceSelected() {
    const rows = selection.value;
    const problem = !rows.length
        ? 'İrsaliye seçin.'
        : rows.some((r) => r.status !== 1)
          ? 'Yalnızca kesilmiş irsaliyeler faturalandırılabilir.'
          : rows.some((r) => r.invoiceId)
            ? 'Seçimde faturalandırılmış irsaliye var.'
            : new Set(rows.map((r) => r.taxNumber)).size > 1
              ? 'Seçili irsaliyeler aynı alıcıya (VKN/TCKN) ait olmalı.'
              : null;
    if (problem) {
        toast.add({ severity: 'warn', summary: 'Faturalandırılamaz', detail: problem, life: 5000 });
        return;
    }
    busy.value = 'bulk:invoice';
    try {
        const { data } = await api.post<{ invoiceId: string; warnings: string[] }>('/finance/despatches/invoice', { ids: rows.map((r) => r.id) });
        for (const warning of data.warnings ?? []) {
            toast.add({ severity: 'warn', summary: 'Fatura taslağını kontrol edin', detail: warning, life: 10000 });
        }
        toast.add({ severity: 'success', summary: 'Fatura taslağı oluşturuldu', life: 3000 });
        router.push({ name: 'invoice-detail', params: { id: data.invoiceId } });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Faturalandırılamadı', detail: errorMessage(error), life: 8000 });
    } finally {
        busy.value = null;
    }
}

const answersFor = ref<any | null>(null);
const answersVisible = ref(false);
function showAnswers(row: any) {
    answersFor.value = row;
    answersVisible.value = true;
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">İrsaliyeler</h2>
            <Button label="Yeni İrsaliye" icon="pi pi-plus" @click="router.push({ name: 'despatch-new' })" />
        </div>

        <ListToolbar :selectedCount="selection.length" :detailCount="detailCount" :loading="loading" @filter="list.apply" @clear="list.clear" @clear-selection="selection = []">
            <template #quick>
                <PeriodFilter v-model="filters.period" @change="list.apply" />
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.search" placeholder="Belge no, alıcı, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                </IconField>
                <Select v-model="filters.status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear
                    class="w-40" aria-label="Durum" @change="list.apply" />
                <Select v-model="filters.invoiced" :options="invoicedOptions" optionLabel="label" optionValue="value" placeholder="Fatura: tümü" showClear
                    class="w-52" aria-label="Faturalandırma" @change="list.apply" />
            </template>
            <template #actions>
                <ColumnSettingsButton :columns="columns" :saving="savingColumns" :hasCustomizations="hasCustomizations" @save="saveColumns" @reset="resetColumns" />
            </template>
            <template #detail>
                <ClassificationFilters v-model:categoryId="filters.categoryId" v-model:folderId="filters.folderId" v-model:tagIds="filters.tagIds"
                    :options="classificationOptions" />
            </template>
            <template #bulk>
                <Button v-if="canClassify" label="Sınıflandır" icon="pi pi-tags" size="small" outlined @click="classifyVisible = true" />
                <Button v-if="canInvoice" label="Faturalandır" icon="pi pi-file-edit" size="small" :loading="busy === 'bulk:invoice'" @click="invoiceSelected" />
                <Button v-if="canReadEDocuments" label="PDF indir" icon="pi pi-file-pdf" size="small" outlined :loading="busy === 'bulk:pdf'" @click="bulkPdf" />
            </template>
        </ListToolbar>

        <DataTable v-model:selection="selection" :value="rows" :loading="loading" lazy paginator :rows="pageSize" :first="first" :totalRecords="total"
            :rowsPerPageOptions="rowsPerPageOptions" :paginatorTemplate="paginatorTemplate" :currentPageReportTemplate="currentPageReportTemplate"
            dataKey="id" rowHover class="cursor-pointer" @page="list.onPage" @row-click="goToDetail">
            <template #empty>
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan irsaliye yok.</div>
            </template>
            <Column selectionMode="multiple" headerStyle="width: 3rem" />
            <Column v-for="col in visibleColumns" :key="col.key" :header="col.label">
                <template #body="{ data }">
                    <template v-if="col.key === 'documentNumber'">
                        <span :class="data.documentNumber ? 'font-medium' : 'text-muted-color'">{{ data.documentNumber ?? 'Taslak' }}</span>
                        <div v-if="data.classification" class="mt-1 flex flex-col gap-1">
                            <span v-if="data.classification.category || data.classification.folder" class="text-xs text-muted-color">
                                {{ [data.classification.category, data.classification.folder].filter(Boolean).join(' · ') }}
                            </span>
                            <TagChips :tags="data.classification.tags" />
                        </div>
                    </template>
                    <template v-else-if="col.key === 'customerName'">{{ data.customerName }}</template>
                    <template v-else-if="col.key === 'despatchDate'">{{ formatDate(data.despatchDate) }}</template>
                    <template v-else-if="col.key === 'shipmentDate'">{{ formatDate(data.shipmentDate) }}</template>
                    <template v-else-if="col.key === 'taxNumber'">{{ data.taxNumber }}</template>
                    <template v-else-if="col.key === 'status'">
                        <Tag :value="data.status === 1 ? 'Kesildi' : 'Taslak'" :severity="data.status === 1 ? 'success' : 'warn'" />
                        <div v-if="data.eDocument" class="text-xs mt-1" :class="eDocumentWords[data.eDocument.status]?.color"
                            v-tooltip.bottom="data.eDocument.detail || data.eDocument.providerStatus || undefined">
                            {{ eDocumentWords[data.eDocument.status]?.label ?? data.eDocument.status }}
                        </div>
                        <div v-else-if="data.status === 1" class="text-xs mt-1 text-muted-color">Gönderilmedi</div>
                    </template>
                    <template v-else-if="col.key === 'invoiced'">
                        <router-link v-if="data.invoiceId" :to="{ name: 'invoice-detail', params: { id: data.invoiceId } }" class="text-primary font-semibold">
                            {{ data.invoiceNumber ?? 'Taslak fatura' }}
                        </router-link>
                        <span v-else class="text-muted-color">–</span>
                    </template>
                </template>
            </Column>
            <Column v-if="canReadEDocuments" style="width: 4rem">
                <template #body="{ data }">
                    <Button v-if="data.eDocument?.sentAt" v-tooltip.left="'Yanıtı görüntüle'" icon="pi pi-inbox" text rounded aria-label="Yanıtı görüntüle"
                        @click.stop="showAnswers(data)" />
                </template>
            </Column>
        </DataTable>

        <ClassifyDialog v-model:visible="classifyVisible" :ids="selection.map((r) => r.id)" :options="classificationOptions"
            url="/finance/despatches/classify" noun="irsaliye" @done="list.load" />
        <DespatchAnswersDialog v-if="answersFor" v-model:visible="answersVisible" :despatchId="answersFor.id" :documentNumber="answersFor.documentNumber" />
    </div>
</template>
