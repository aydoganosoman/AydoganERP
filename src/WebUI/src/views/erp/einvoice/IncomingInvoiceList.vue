<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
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
    type Paged,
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

const rows = ref<IncomingInvoice[]>([]);
const total = ref(0);
const loading = ref(false);
const first = ref(0);
const pageSize = ref(20);
const status = ref<number | null>(null);
const search = ref('');
const period = ref<Date[] | null>(null);
const sync = ref<InboxSync | null>(null);
const syncing = ref(false);
const busy = ref<string | null>(null);

const rejecting = ref<IncomingInvoice | null>(null);
const rejectReason = ref('');

const statusOptions = Object.entries(incomingStatuses).map(([value, word]) => ({ label: word.label, value: Number(value) }));

onMounted(() => Promise.all([load(), loadSync()]));

async function load() {
    loading.value = true;
    try {
        const [from, to] = period.value ?? [];
        const { data } = await api.get<Paged<IncomingInvoice>>('/einvoice/inbox', {
            params: {
                status: status.value ?? undefined,
                search: search.value.trim() || undefined,
                receivedFrom: from ? startOfDay(from).toISOString() : undefined,
                receivedTo: to ? startOfDay(addDays(to, 1)).toISOString() : from ? startOfDay(addDays(from, 1)).toISOString() : undefined,
                page: first.value / pageSize.value + 1,
                pageSize: pageSize.value
            }
        });
        rows.value = data.items;
        total.value = data.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Gelen faturalar okunamadı', detail: errorMessage(error), life: 5000 });
    } finally {
        loading.value = false;
    }
}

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

function onPage(event: { first: number; rows: number }) {
    first.value = event.first;
    pageSize.value = event.rows;
    load();
}

function onFilter() {
    first.value = 0;
    load();
}

function replace(updated: IncomingInvoice) {
    rows.value = rows.value.map((r) => (r.id === updated.id ? updated : r));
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

// Reads the invoice's UBL and records it in Finance. It is issued when its lines come to the seller's totals,
// otherwise kept as a draft with the reasons, to be checked on the invoice screen.
async function recordPurchase(row: IncomingInvoice) {
    if (row.purchaseInvoiceId) {
        router.push(`/finance/invoices/${row.purchaseInvoiceId}`);
        return;
    }

    busy.value = `${row.id}:purchase`;
    try {
        const { data } = await api.post<PurchaseRecordResult>(`/einvoice/inbox/${row.id}/purchase`);
        replace(data.invoice);
        if (data.issued) {
            toast.add({ severity: 'success', summary: `${row.documentNumber} alış faturası olarak kaydedildi`, life: 4000 });
        } else {
            toast.add({
                severity: 'warn',
                summary: 'Alış faturası taslak olarak kaydedildi',
                detail: data.problems.join(' '),
                life: 10000
            });
        }
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Alış faturası kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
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

function startOfDay(date: Date) {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function addDays(date: Date, days: number) {
    const copy = new Date(date);
    copy.setDate(copy.getDate() + days);
    return copy;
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

        <div class="flex flex-wrap gap-2 mb-3">
            <IconField class="grow md:grow-0">
                <InputIcon class="pi pi-search" />
                <InputText v-model="search" placeholder="Belge no, satıcı, VKN" class="w-full md:w-72" @keydown.enter="onFilter" />
            </IconField>
            <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear class="w-48" @change="onFilter" />
            <DatePicker v-model="period" selectionMode="range" dateFormat="dd.mm.yy" placeholder="Geliş tarihi" showButtonBar showIcon class="w-64"
                @update:modelValue="onFilter" />
            <Button icon="pi pi-filter" label="Filtrele" outlined @click="onFilter" />
        </div>

        <DataTable :value="rows" :loading="loading" lazy paginator :rows="pageSize" :first="first" :totalRecords="total"
            :rowsPerPageOptions="[20, 50, 100]" dataKey="id" rowHover @page="onPage">
            <template #empty>Gelen fatura yok.</template>
            <Column header="Belge No">
                <template #body="{ data }">
                    <div class="font-medium">{{ data.documentNumber }}</div>
                    <div class="text-xs text-muted-color">{{ profileLabels[data.profile] ?? data.profile }}<template v-if="data.invoiceTypeCode"> · {{ data.invoiceTypeCode }}</template></div>
                </template>
            </Column>
            <Column header="Satıcı">
                <template #body="{ data }">
                    <div>{{ data.senderName }}</div>
                    <div class="text-xs text-muted-color">{{ data.senderTaxNumber }}</div>
                </template>
            </Column>
            <Column header="Fatura / Geliş">
                <template #body="{ data }">
                    <div>{{ formatDate(data.issueDate) }}</div>
                    <div class="text-xs text-muted-color">{{ formatDateTime(data.receivedAt) }}</div>
                </template>
            </Column>
            <Column header="Tutar" class="text-right">
                <template #body="{ data }">
                    <div class="font-medium">{{ formatMoney(data.payableAmount, data.currency) }}</div>
                    <div class="text-xs text-muted-color">KDV {{ formatMoney(data.taxTotal, data.currency) }}</div>
                </template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusWord(incomingStatuses, data.status).label" :severity="statusWord(incomingStatuses, data.status).severity" />
                    <div v-if="daysLeft(data)" class="text-xs text-orange-500 mt-1">{{ daysLeft(data) }}</div>
                    <div v-if="data.answerReason" class="text-xs text-muted-color mt-1">{{ data.answerReason }}</div>
                    <div v-else-if="data.detail" class="text-xs text-muted-color mt-1">{{ data.detail }}</div>
                </template>
            </Column>
            <Column style="width: 16rem">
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
                            icon="pi pi-file-import" text rounded :loading="busy === `${data.id}:purchase`"
                            aria-label="Alış faturası olarak kaydet" @click="recordPurchase(data)" />
                    </div>
                </template>
            </Column>
        </DataTable>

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
