<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import PurchaseImportDialog from '@/components/einvoice/PurchaseImportDialog.vue';
import ListToolbar from '@/components/list/ListToolbar.vue';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';

const incomingInvoiceColumns: AppTableColumn[] = [
    { key: 'documentNumber', defaultLabel: 'Belge No', locked: true, field: 'documentNumber' },
    { key: 'senderName', defaultLabel: 'Satıcı', filterValue: (r) => `${r.senderName ?? ''} ${r.senderTaxNumber ?? ''}` },
    { key: 'issueDate', defaultLabel: 'Fatura / Geliş', filterValue: (r) => `${formatDate(r.issueDate)} ${formatDateTime(r.receivedAt)}` },
    { key: 'payableAmount', defaultLabel: 'Tutar', align: 'right', filterValue: (r) => String(r.payableAmount ?? '') },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => statusWord(incomingStatuses, r.status).label }
];
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { defaultPeriod, type Period } from '@/lib/period';
import {
    downloadFile,
    errorMessage,
    formatDate,
    formatDateTime,
    formatMoney,
    incomingStatuses,
    profileLabels,
    statusWord,
    type InboxSync,
    type IncomingInvoice,
    type PurchaseRecordResult
} from '@/lib/einvoice';

// The e-invoices other companies sent this one. The server reads them from the integrator every few minutes;
// "Şimdi eşitle" reads them at once.
const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const canAnswer = computed(() => auth.hasPermission('einvoice.answer'));
const canRecordPurchase = computed(() => auth.hasPermission('finance.create'));
const router = useRouter();

type InboxFilters = { period: Period; search: string; status: number | null };
// The period is the day of arrival (geliş tarihi).
const list = useServerList<IncomingInvoice, InboxFilters>({
    url: '/einvoice/inbox',
    filters: () => ({ period: defaultPeriod(), search: '', status: null }),
    onError: (error) => toast.add({ severity: 'error', summary: 'Gelen faturalar okunamadı', detail: errorMessage(error), life: 5000 })
});
const { rows, total, loading, first, pageSize, filters, selection } = list;
const load = list.load;
const sync = ref<InboxSync | null>(null);
const syncing = ref(false);
const busy = ref<string | null>(null);

const rejecting = ref<IncomingInvoice | null>(null);
const rejectReason = ref('');

const statusOptions = Object.entries(incomingStatuses).map(([value, word]) => ({ label: word.label, value: Number(value) }));
const answerableSelected = computed(() => selection.value.filter((r) => r.canAnswer));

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
        const { data } = await api.post<{ added: number; updated: number }>('/einvoice/inbox/sync');
        toast.add({
            severity: 'success',
            summary: 'Gelen kutusu eşitlendi',
            detail: data.added ? `${data.added} yeni fatura geldi.` : 'Yeni fatura yok.',
            life: 4000
        });
        await load();
    } catch (error: any) {
        const busyElsewhere = error?.response?.status === 409;
        toast.add({
            severity: busyElsewhere ? 'info' : 'error',
            summary: busyElsewhere ? 'Eşitleme zaten sürüyor' : 'Eşitlenemedi',
            detail: busyElsewhere ? 'Birkaç saniye sonra listeyi yenileyin.' : errorMessage(error),
            life: 5000
        });
    } finally {
        syncing.value = false;
        await loadSync();
    }
}

function replace(updated: IncomingInvoice) {
    list.replaceRow(updated);
}

async function act(row: IncomingInvoice, action: 'pdf' | 'xml' | 'refresh' | 'accept', failure: string) {
    busy.value = `${row.id}:${action}`;
    try {
        if (action === 'pdf' || action === 'xml') {
            await downloadFile(`/einvoice/inbox/${row.id}/${action}`, `${row.documentNumber}.${action}`);
        } else {
            replace((await api.post<IncomingInvoice>(`/einvoice/inbox/${row.id}/${action}`)).data);
            if (action === 'accept') {
                toast.add({ severity: 'success', summary: `${row.documentNumber} kabul edildi`, life: 4000 });
            }
        }
    } catch (error) {
        toast.add({ severity: 'error', summary: failure, detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

// Opens the recorded purchase invoice, or the dialog that records it.
const importing = ref<IncomingInvoice | null>(null);

function recordPurchase(row: IncomingInvoice) {
    if (row.purchaseInvoiceId) {
        router.push(`/finance/invoices/${row.purchaseInvoiceId}`);
        return;
    }
    importing.value = row;
}

function recorded(data: PurchaseRecordResult) {
    importing.value = null;
    replace(data.invoice);
    if (data.issued) {
        toast.add({ severity: 'success', summary: `${data.invoice.documentNumber} alış faturası olarak kaydedildi`, life: 4000 });
    } else {
        toast.add({ severity: 'warn', summary: 'Alış faturası taslak olarak kaydedildi', detail: data.problems.join(' '), life: 10000 });
    }
}

function accept(row: IncomingInvoice) {
    confirm.require({
        header: 'Faturayı kabul et',
        message: `${row.senderName} firmasının ${row.documentNumber} numaralı faturası (${formatMoney(row.payableAmount, row.currency)}) kabul edilecek. Bu yanıt geri alınamaz.`,
        icon: 'pi pi-check-circle',
        acceptLabel: 'Kabul et',
        rejectLabel: 'Vazgeç',
        rejectProps: { severity: 'secondary', outlined: true },
        accept: () => act(row, 'accept', 'Fatura kabul edilemedi')
    });
}

function openReject(row: IncomingInvoice) {
    rejecting.value = row;
    rejectReason.value = '';
}

async function reject() {
    const row = rejecting.value;
    if (!row || !rejectReason.value.trim()) return;

    busy.value = `${row.id}:reject`;
    try {
        replace((await api.post<IncomingInvoice>(`/einvoice/inbox/${row.id}/reject`, { reason: rejectReason.value.trim() })).data);
        toast.add({ severity: 'success', summary: `${row.documentNumber} reddedildi`, life: 4000 });
        rejecting.value = null;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Fatura reddedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}

function daysLeft(row: IncomingInvoice): string | null {
    if (!row.canAnswer || !row.answerDeadline) return null;
    const hours = (new Date(row.answerDeadline).getTime() - Date.now()) / 3_600_000;
    return hours < 24 ? `${Math.max(0, Math.floor(hours))} saat kaldı` : `${Math.floor(hours / 24)} gün kaldı`;
}

// Accepts each selected invoice that still awaits an answer, one by one; one failing does not stop the others.
function bulkAccept() {
    const chosen = answerableSelected.value;
    if (!chosen.length) return;
    const skipped = selection.value.length - chosen.length;
    confirm.require({
        header: 'Seçili faturaları kabul et',
        message: `${chosen.length} fatura kabul edilecek${skipped ? ` (${skipped} fatura yanıtlanamaz durumda olduğu için atlanacak)` : ''}. Bu yanıt geri alınamaz.`,
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: 'Kabul et',
        rejectLabel: 'Vazgeç',
        rejectProps: { severity: 'secondary', outlined: true },
        accept: async () => {
            busy.value = 'bulk:accept';
            const failures: string[] = [];
            let accepted = 0;
            for (const row of chosen) {
                try {
                    replace((await api.post<IncomingInvoice>(`/einvoice/inbox/${row.id}/accept`)).data);
                    accepted++;
                } catch (error) {
                    failures.push(`${row.documentNumber}: ${errorMessage(error)}`);
                }
            }
            busy.value = null;
            selection.value = [];
            toast.add({
                severity: failures.length ? 'warn' : 'success',
                summary: `${accepted} fatura kabul edildi${failures.length ? `, ${failures.length} kabul edilemedi` : ''}`,
                detail: failures.slice(0, 5).join('\n') || undefined,
                life: failures.length ? 10000 : 4000
            });
        }
    });
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-start gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold">Gelen Faturalar</h2>
                <div class="text-sm text-muted-color mt-1">
                    <template v-if="sync?.lastSyncedAt">Son eşitleme {{ formatDateTime(sync.lastSyncedAt) }}</template>
                    <template v-else>Henüz eşitlenmedi</template>
                    <template v-if="sync?.nextSyncAt"> · Sonraki {{ formatDateTime(sync.nextSyncAt) }}</template>
                </div>
            </div>
            <Button label="Şimdi eşitle" icon="pi pi-sync" :loading="syncing" @click="syncNow" />
        </div>

        <Message v-if="sync?.lastError" severity="warn" class="mb-4">
            Son eşitleme başarısız ({{ sync.failures }}. kez): {{ sync.lastError }}
        </Message>

        <ListToolbar :selectedCount="selection.length" :loading="loading" @filter="list.apply" @clear="list.clear" @clear-selection="selection = []">
            <template #quick>
                <PeriodFilter v-model="filters.period" placeholder="Geliş tarihi" @change="list.apply" />
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.search" placeholder="Belge no, satıcı, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                </IconField>
                <Select v-model="filters.status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear
                    class="w-48" aria-label="Durum" @change="list.apply" />
            </template>
            <template #bulk>
                <Button v-if="canAnswer" label="Toplu kabul et" icon="pi pi-check" size="small" severity="success" :disabled="!answerableSelected.length"
                    :loading="busy === 'bulk:accept'" v-tooltip.bottom="`${answerableSelected.length} fatura yanıtlanabilir`" @click="bulkAccept" />
            </template>
        </ListToolbar>

        <AppDataTable
            table-key="einvoice.incoming-invoices"
            :columns="incomingInvoiceColumns"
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
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan gelen fatura yok.</div>
            </template>
            <template #leading-columns>
                <Column selectionMode="multiple" headerStyle="width: 3rem" :reorderableColumn="false" />
            </template>
            <template #cell-documentNumber="{ data }">
                <div class="font-medium">{{ data.documentNumber }}</div>
                <div class="text-xs text-muted-color">{{ profileLabels[data.profile] ?? data.profile }}<template v-if="data.invoiceTypeCode"> · {{ data.invoiceTypeCode }}</template></div>
            </template>
            <template #cell-senderName="{ data }">
                <div>{{ data.senderName }}</div>
                <div class="text-xs text-muted-color">{{ data.senderTaxNumber }}</div>
            </template>
            <template #cell-issueDate="{ data }">
                <div>{{ formatDate(data.issueDate) }}</div>
                <div class="text-xs text-muted-color">{{ formatDateTime(data.receivedAt) }}</div>
            </template>
            <template #cell-payableAmount="{ data }">
                <div class="font-medium">{{ formatMoney(data.payableAmount, data.currency) }}</div>
                <div class="text-xs text-muted-color">KDV {{ formatMoney(data.taxTotal, data.currency) }}</div>
            </template>
            <template #cell-status="{ data }">
                <Tag :value="statusWord(incomingStatuses, data.status).label" :severity="statusWord(incomingStatuses, data.status).severity" />
                <div v-if="daysLeft(data)" class="text-xs text-orange-500 mt-1">{{ daysLeft(data) }}</div>
                <div v-if="data.answerReason" class="text-xs text-muted-color mt-1">{{ data.answerReason }}</div>
                <div v-else-if="data.detail" class="text-xs text-muted-color mt-1">{{ data.detail }}</div>
            </template>
            <template #trailing-columns>
                <Column style="width: 16rem" :reorderableColumn="false">
                    <template #body="{ data }">
                        <div class="flex justify-end">
                            <template v-if="data.canAnswer && canAnswer">
                                <Button v-tooltip.left="'Kabul et'" icon="pi pi-check" text rounded severity="success"
                                    :loading="busy === `${data.id}:accept`" aria-label="Kabul et" @click="accept(data)" />
                                <Button v-tooltip.left="'Reddet'" icon="pi pi-times" text rounded severity="danger"
                                    :loading="busy === `${data.id}:reject`" aria-label="Reddet" @click="openReject(data)" />
                            </template>
                            <Button v-tooltip.left="'Durumu yenile'" icon="pi pi-refresh" text rounded
                                :loading="busy === `${data.id}:refresh`" aria-label="Durumu yenile" @click="act(data, 'refresh', 'Durum yenilenemedi')" />
                            <Button v-tooltip.left="'PDF'" icon="pi pi-file-pdf" text rounded
                                :loading="busy === `${data.id}:pdf`" aria-label="PDF indir" @click="act(data, 'pdf', 'PDF indirilemedi')" />
                            <Button v-tooltip.left="'XML'" icon="pi pi-code" text rounded
                                :loading="busy === `${data.id}:xml`" aria-label="XML indir" @click="act(data, 'xml', 'XML indirilemedi')" />
                            <Button v-if="data.purchaseInvoiceId" v-tooltip.left="'Alış faturasını aç'" icon="pi pi-external-link" text rounded
                                severity="success" aria-label="Alış faturasını aç" @click="recordPurchase(data)" />
                            <Button v-else-if="canRecordPurchase && data.status !== 4 && data.status !== 5" v-tooltip.left="'Alış faturası olarak kaydet'"
                                icon="pi pi-file-import" text rounded
                                aria-label="Alış faturası olarak kaydet" @click="recordPurchase(data)" />
                        </div>
                    </template>
                </Column>
            </template>
        </AppDataTable>

        <PurchaseImportDialog :invoice="importing" @close="importing = null" @recorded="recorded" />

        <Dialog :visible="!!rejecting" modal header="Faturayı reddet" :style="{ width: '32rem' }" @update:visible="(v: boolean) => !v && (rejecting = null)">
            <p class="mb-3">
                {{ rejecting?.senderName }} firmasının <b>{{ rejecting?.documentNumber }}</b> numaralı faturası reddedilecek. Bu yanıt geri alınamaz.
            </p>
            <label for="reject-reason" class="font-semibold block mb-1">Red gerekçesi *</label>
            <Textarea id="reject-reason" v-model="rejectReason" rows="3" maxlength="500" class="w-full" autofocus />
            <template #footer>
                <Button label="Vazgeç" text @click="rejecting = null" />
                <Button label="Reddet" icon="pi pi-times" severity="danger" :disabled="!rejectReason.trim()"
                    :loading="busy === `${rejecting?.id}:reject`" @click="reject" />
            </template>
        </Dialog>
    </div>
</template>
