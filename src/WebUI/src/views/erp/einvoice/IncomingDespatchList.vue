<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import ListToolbar from '@/components/list/ListToolbar.vue';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';

const incomingDespatchColumns: AppTableColumn[] = [
    { key: 'documentNumber', defaultLabel: 'Belge No', locked: true, field: 'documentNumber' },
    { key: 'senderName', defaultLabel: 'Gönderen', filterValue: (r) => `${r.senderName ?? ''} ${r.senderTaxNumber ?? ''}` },
    { key: 'issueDate', defaultLabel: 'İrsaliye Tarihi', format: (r) => formatDate(r.issueDate) },
    { key: 'receivedAt', defaultLabel: 'Alındı', format: (r) => formatDateTime(r.receivedAt) },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => statusWord(incomingDespatchStatuses, r.status).label }
];

const answerLineColumns: AppTableColumn[] = [
    { key: 'lineId', defaultLabel: '#', width: '3rem', field: 'lineId' },
    { key: 'itemName', defaultLabel: 'Kalem', locked: true, field: 'itemName' },
    { key: 'receivedQuantity', defaultLabel: 'Teslim alınan', width: '8rem' },
    { key: 'rejectedQuantity', defaultLabel: 'Reddedilen', width: '8rem' },
    { key: 'shortQuantity', defaultLabel: 'Eksik', width: '8rem' },
    { key: 'oversupplyQuantity', defaultLabel: 'Fazla', width: '8rem' },
    { key: 'rejectReason', defaultLabel: 'Red gerekçesi', width: '12rem' }
];
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { defaultPeriod, type Period } from '@/lib/period';
import {
    downloadFile,
    errorMessage,
    formatDate,
    formatDateTime,
    incomingDespatchStatuses,
    statusWord,
    type InboxSync,
    type IncomingDespatch,
    type ReceivedDespatchLine
} from '@/lib/einvoice';

// The e-despatches other companies sent this one, read with the incoming invoices. Each is answered once with a
// receipt advice (irsaliye yanıtı) that says, line by line, what arrived.
const toast = useToast();
const auth = useAuthStore();
const canAnswer = computed(() => auth.hasPermission('einvoice.answer'));

type DespatchInboxFilters = { period: Period; search: string; status: number | null };
// The period is the day of arrival.
const list = useServerList<IncomingDespatch, DespatchInboxFilters>({
    url: '/einvoice/despatch-inbox',
    filters: () => ({ period: defaultPeriod(), search: '', status: null }),
    onError: (error) => toast.add({ severity: 'error', summary: 'Gelen irsaliyeler okunamadı', detail: errorMessage(error), life: 5000 })
});
const { rows, total, loading, first, pageSize, filters, selection } = list;
const load = list.load;
const sync = ref<InboxSync | null>(null);
const syncing = ref(false);
const busy = ref<string | null>(null);
const statusOptions = Object.entries(incomingDespatchStatuses).map(([value, word]) => ({ label: word.label, value: Number(value) }));

onMounted(() => Promise.all([load(), loadSync()]));

async function loadSync() {
    try {
        sync.value = (await api.get<InboxSync>('/einvoice/inbox/sync')).data;
    } catch {
        sync.value = null;
    }
}

async function syncNow() {
    syncing.value = true;
    try {
        const { data } = await api.post<{ despatchesAdded: number }>('/einvoice/inbox/sync');
        toast.add({ severity: 'success', summary: 'Gelen kutusu okundu', detail: `${data.despatchesAdded} yeni irsaliye.`, life: 3000 });
    } catch (error: any) {
        toast.add(error?.response?.status === 409
            ? { severity: 'info', summary: 'Okuma sürüyor', detail: 'Gelen kutusu şu anda okunuyor; birazdan yenileyin.', life: 4000 }
            : { severity: 'error', summary: 'Gelen kutusu okunamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        syncing.value = false;
        await Promise.all([load(), loadSync()]);
    }
}

async function download(row: IncomingDespatch, kind: 'pdf' | 'xml') {
    busy.value = `${row.id}:${kind}`;
    try {
        await downloadFile(`/einvoice/despatch-inbox/${row.id}/${kind}`, `${row.documentNumber}.${kind}`);
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Belge indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

// The receipt advice: every line starts as received in full; the person changes what did not arrive as sent.
interface AnswerLine extends ReceivedDespatchLine {
    receivedQuantity: number;
    rejectedQuantity: number;
    shortQuantity: number;
    oversupplyQuantity: number;
    rejectReason: string;
}
const answering = ref<IncomingDespatch | null>(null);
const answerLines = ref<AnswerLine[]>([]);
const deliveredAt = ref('');
const note = ref('');
const sending = ref(false);

function localNow() {
    const d = new Date();
    return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

async function openAnswer(row: IncomingDespatch) {
    busy.value = `${row.id}:answer`;
    try {
        const { data } = await api.get<ReceivedDespatchLine[]>(`/einvoice/despatch-inbox/${row.id}/lines`);
        answerLines.value = data.map((l) => ({ ...l, receivedQuantity: l.quantity, rejectedQuantity: 0, shortQuantity: 0, oversupplyQuantity: 0, rejectReason: '' }));
        deliveredAt.value = localNow();
        note.value = '';
        answering.value = row;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'İrsaliye kalemleri okunamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

const missingReason = computed(() => answerLines.value.some((l) => l.rejectedQuantity > 0 && !l.rejectReason.trim()));

async function sendAnswer() {
    if (!answering.value) return;
    sending.value = true;
    try {
        const { data } = await api.post<IncomingDespatch>(`/einvoice/despatch-inbox/${answering.value.id}/receipt`, {
            deliveredAt: new Date(deliveredAt.value).toISOString(),
            note: note.value.trim() || null,
            lines: answerLines.value.map((l) => ({
                lineId: l.lineId,
                receivedQuantity: l.receivedQuantity ?? 0,
                rejectedQuantity: l.rejectedQuantity ?? 0,
                shortQuantity: l.shortQuantity ?? 0,
                oversupplyQuantity: l.oversupplyQuantity ?? 0,
                rejectReason: l.rejectReason.trim() || null
            }))
        });
        list.replaceRow(data);
        toast.add({ severity: 'success', summary: `${data.documentNumber} yanıtlandı`, life: 3000 });
        answering.value = null;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'İrsaliye yanıtı gönderilemedi', detail: errorMessage(error), life: 8000 });
    } finally {
        sending.value = false;
    }
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold">Gelen İrsaliyeler</h2>
                <div v-if="sync?.lastSyncedAt" class="text-sm text-muted-color">Son okuma {{ formatDateTime(sync.lastSyncedAt) }}</div>
            </div>
            <Button label="Şimdi eşitle" icon="pi pi-sync" outlined :loading="syncing" @click="syncNow" />
        </div>

        <Message v-if="sync?.despatchError" severity="warn" class="mb-3">İrsaliye gelen kutusu okunamadı: {{ sync.despatchError }}</Message>

        <ListToolbar :selectedCount="selection.length" :loading="loading" @filter="list.apply" @clear="list.clear" @clear-selection="selection = []">
            <template #quick>
                <PeriodFilter v-model="filters.period" placeholder="Geliş tarihi" @change="list.apply" />
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.search" placeholder="Belge no, gönderen, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                </IconField>
                <Select v-model="filters.status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear
                    class="w-44" aria-label="Durum" @change="list.apply" />
            </template>
        </ListToolbar>

        <AppDataTable
            table-key="einvoice.incoming-despatches"
            :columns="incomingDespatchColumns"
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
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan gelen irsaliye yok.</div>
            </template>
            <template #leading-columns>
                <Column selectionMode="multiple" headerStyle="width: 3rem" :reorderableColumn="false" />
            </template>
            <template #cell-documentNumber="{ data }">
                <div class="font-medium">{{ data.documentNumber }}</div>
                <div class="text-xs text-muted-color">{{ data.ettn }}</div>
            </template>
            <template #cell-senderName="{ data }">
                <div>{{ data.senderName }}</div>
                <div class="text-xs text-muted-color">{{ data.senderTaxNumber }}</div>
            </template>
            <template #cell-status="{ data }">
                <Tag :value="statusWord(incomingDespatchStatuses, data.status).label" :severity="statusWord(incomingDespatchStatuses, data.status).severity" />
                <div v-if="data.answeredAt" class="text-xs text-muted-color mt-1">{{ formatDateTime(data.answeredAt) }}</div>
            </template>
            <template #trailing-columns>
                <Column style="width: 13rem" :reorderableColumn="false">
                    <template #body="{ data }">
                        <div class="flex gap-1 justify-end">
                            <Button v-tooltip.left="'PDF'" icon="pi pi-file-pdf" text rounded aria-label="PDF indir" :loading="busy === `${data.id}:pdf`" @click="download(data, 'pdf')" />
                            <Button v-tooltip.left="'XML'" icon="pi pi-code" text rounded aria-label="XML indir" :loading="busy === `${data.id}:xml`" @click="download(data, 'xml')" />
                            <Button v-if="data.canAnswer && canAnswer" label="Yanıtla" icon="pi pi-reply" size="small" :loading="busy === `${data.id}:answer`" @click="openAnswer(data)" />
                        </div>
                    </template>
                </Column>
            </template>
        </AppDataTable>

        <Dialog :visible="!!answering" modal :header="`İrsaliye yanıtı: ${answering?.documentNumber ?? ''}`" :style="{ width: '64rem' }" @update:visible="(v: boolean) => { if (!v) answering = null; }">
            <p class="mb-3 text-sm">
                Kalemler tamamı teslim alınmış olarak başlar. Eksik, reddedilen ya da fazla gelen miktarları düzeltin. Yanıt bir kez gönderilir ve geri alınamaz.
            </p>
            <div class="grid grid-cols-2 gap-4 mb-4">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="delivered-at">Teslim alma zamanı</label>
                    <InputText id="delivered-at" v-model="deliveredAt" type="datetime-local" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="receipt-note">Not</label>
                    <InputText id="receipt-note" v-model="note" maxlength="500" />
                </div>
            </div>
            <AppDataTable table-key="einvoice.despatch-answer-lines" :columns="answerLineColumns" :value="answerLines" dataKey="lineId" default-density="small" :enable-quick-filter="false">
                <template #cell-itemName="{ data }">
                    {{ data.itemName }}
                    <div class="text-xs text-muted-color">{{ data.quantity }} {{ data.unitCode }} gönderildi</div>
                </template>
                <template #cell-receivedQuantity="{ data }"><InputNumber v-model="data.receivedQuantity" :min="0" :maxFractionDigits="4" inputClass="w-full" /></template>
                <template #cell-rejectedQuantity="{ data }"><InputNumber v-model="data.rejectedQuantity" :min="0" :maxFractionDigits="4" inputClass="w-full" /></template>
                <template #cell-shortQuantity="{ data }"><InputNumber v-model="data.shortQuantity" :min="0" :maxFractionDigits="4" inputClass="w-full" /></template>
                <template #cell-oversupplyQuantity="{ data }"><InputNumber v-model="data.oversupplyQuantity" :min="0" :maxFractionDigits="4" inputClass="w-full" /></template>
                <template #cell-rejectReason="{ data }">
                    <InputText v-model="data.rejectReason" :disabled="!data.rejectedQuantity" :invalid="data.rejectedQuantity > 0 && !data.rejectReason.trim()" class="w-full" />
                </template>
            </AppDataTable>
            <template #footer>
                <Button label="Vazgeç" severity="secondary" outlined @click="answering = null" />
                <Button label="Yanıtı gönder" icon="pi pi-send" :loading="sending" :disabled="missingReason || !deliveredAt" @click="sendAnswer" />
            </template>
        </Dialog>
    </div>
</template>
