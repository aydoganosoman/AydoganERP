<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import ListToolbar from '@/components/list/ListToolbar.vue';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';

const submissionColumns: AppTableColumn[] = [
    { key: 'documentNumber', defaultLabel: 'Belge No', locked: true, field: 'documentNumber' },
    { key: 'receiverName', defaultLabel: 'Alıcı', filterValue: (r) => `${r.receiverName ?? ''} ${r.receiverTaxNumber ?? ''}` },
    { key: 'documentKind', defaultLabel: 'Tür', format: (r) => documentKinds[r.documentKind] ?? '-' },
    { key: 'providerKey', defaultLabel: 'Entegratör', field: 'providerKey' },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => statusWord(submissionStatuses, r.status).label },
    { key: 'detail', defaultLabel: 'Açıklama', filterValue: (r) => r.detail || r.providerStatus || '' },
    { key: 'queuedAt', defaultLabel: 'Kuyruk / Gönderim', filterValue: (r) => formatDateTime(r.queuedAt) }
];
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { defaultPeriod, type Period } from '@/lib/period';
import { documentKinds, downloadFile, downloadPost, errorMessage, formatDateTime, statusWord, submissionPath, submissionStatuses, type Submission } from '@/lib/einvoice';

// Every e-document the company sent, newest first, with what went wrong where something did.
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const canSend = computed(() => auth.hasPermission('einvoice.send'));

// One status, or '5,6' for every submission that went wrong (the dashboard's "hataya düşen" counter).
const statusOptions: { label: string; value: number | string }[] = [
    { label: 'Hatalı ya da reddedilen', value: '5,6' },
    ...Object.entries(submissionStatuses).map(([value, word]) => ({ label: word.label, value: Number(value) }))
];

type SubmissionFilters = { period: Period; search: string; status: number | string | null };
const list = useServerList<Submission, SubmissionFilters>({
    url: '/einvoice/submissions',
    filters: () => ({ period: defaultPeriod(), search: '', status: null }),
    onError: (error) => toast.add({ severity: 'error', summary: 'Gönderimler okunamadı', detail: errorMessage(error), life: 5000 })
});
const { rows, total, loading, first, pageSize, filters, selection } = list;
const busy = ref<string | null>(null);
const sentSelected = computed(() => selection.value.filter((s) => s.sentAt));

onMounted(list.load);

async function bulkPdf() {
    const ids = sentSelected.value.map((s) => s.invoiceId);
    if (!ids.length) return;
    busy.value = 'bulk:pdf';
    try {
        await downloadPost('/einvoice/documents/bulk-pdf', { ids }, 'belgeler.zip');
    } catch (error) {
        toast.add({ severity: 'error', summary: 'PDF’ler indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

async function act(row: Submission, action: 'retry' | 'refresh' | 'pdf') {
    busy.value = `${row.id}:${action}`;
    try {
        if (action === 'pdf') {
            await downloadFile(`${submissionPath(row)}/pdf`, `${row.documentNumber}.pdf`);
            return;
        }
        const { data } = await api.post<Submission>(`${submissionPath(row)}/${action}`);
        list.replaceRow({ ...data, receiverName: row.receiverName, receiverTaxNumber: row.receiverTaxNumber });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'İşlem yapılamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">E-Belge Gönderimleri</h2>
            <Button icon="pi pi-refresh" outlined aria-label="Listeyi yenile" v-tooltip.left="'Listeyi yenile'" @click="list.load" />
        </div>

        <ListToolbar :selectedCount="selection.length" :loading="loading" @filter="list.apply" @clear="list.clear" @clear-selection="selection = []">
            <template #quick>
                <PeriodFilter v-model="filters.period" placeholder="Kuyruk tarihi" @change="list.apply" />
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.search" placeholder="Belge no, alıcı, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                </IconField>
                <Select v-model="filters.status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear
                    class="w-56" aria-label="Durum" @change="list.apply" />
            </template>
            <template #bulk>
                <Button label="PDF indir" icon="pi pi-file-pdf" size="small" outlined :disabled="!sentSelected.length" :loading="busy === 'bulk:pdf'" @click="bulkPdf" />
            </template>
        </ListToolbar>

        <AppDataTable
            table-key="einvoice.submissions"
            :columns="submissionColumns"
            v-model:selection="selection"
            :value="rows"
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
            @page="list.onPage"
        >
            <template #empty>
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan gönderim yok.</div>
            </template>
            <template #leading-columns>
                <Column selectionMode="multiple" headerStyle="width: 3rem" :reorderableColumn="false" />
            </template>
            <template #cell-documentNumber="{ data }">
                <a class="text-primary cursor-pointer font-medium" @click="router.push({ name: data.documentKind === 3 ? 'despatch-detail' : 'invoice-detail', params: { id: data.invoiceId } })">{{ data.documentNumber }}</a>
                <div class="text-xs text-muted-color">{{ data.ettn }}</div>
            </template>
            <template #cell-receiverName="{ data }">
                <div>{{ data.receiverName || '-' }}</div>
                <div v-if="data.receiverTaxNumber" class="text-xs text-muted-color">{{ data.receiverTaxNumber }}</div>
            </template>
            <template #cell-status="{ data }">
                <Tag :value="statusWord(submissionStatuses, data.status).label" :severity="statusWord(submissionStatuses, data.status).severity" />
            </template>
            <template #cell-detail="{ data }">
                <span v-if="data.detail" class="text-sm" :class="{ 'text-red-500': data.status === 5 || data.status === 6 }">{{ data.detail }}</span>
                <span v-else-if="data.providerStatus" class="text-sm text-muted-color">{{ data.providerStatus }}</span>
            </template>
            <template #cell-queuedAt="{ data }">
                <div class="text-sm">{{ formatDateTime(data.queuedAt) }}</div>
                <div class="text-xs text-muted-color">{{ data.sentAt ? formatDateTime(data.sentAt) : `${data.sendAttempts} deneme` }}</div>
            </template>
            <template #trailing-columns>
                <Column style="width: 9rem" :reorderableColumn="false">
                    <template #body="{ data }">
                        <div class="flex justify-end">
                            <Button v-if="data.canRetry && canSend" v-tooltip.left="'Yeniden dene'" icon="pi pi-replay" text rounded severity="warn"
                                :loading="busy === `${data.id}:retry`" aria-label="Yeniden dene" @click="act(data, 'retry')" />
                            <Button v-if="data.sentAt" v-tooltip.left="'Durumu yenile'" icon="pi pi-refresh" text rounded
                                :loading="busy === `${data.id}:refresh`" aria-label="Durumu yenile" @click="act(data, 'refresh')" />
                            <Button v-if="data.sentAt" v-tooltip.left="'PDF'" icon="pi pi-file-pdf" text rounded
                                :loading="busy === `${data.id}:pdf`" aria-label="PDF indir" @click="act(data, 'pdf')" />
                        </div>
                    </template>
                </Column>
            </template>
        </AppDataTable>
    </div>
</template>
