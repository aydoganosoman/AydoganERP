<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import { documentKinds, downloadFile, errorMessage, formatDateTime, statusWord, submissionPath, submissionStatuses, type Paged, type Submission } from '@/lib/einvoice';

// Every e-document the company sent, newest first, with what went wrong where something did.
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const canSend = computed(() => auth.hasPermission('einvoice.send'));

const rows = ref<Submission[]>([]);
const total = ref(0);
const loading = ref(false);
const first = ref(0);
const pageSize = ref(20);
const status = ref<number | null>(null);
const busy = ref<string | null>(null);

const statusOptions = Object.entries(submissionStatuses).map(([value, word]) => ({ label: word.label, value: Number(value) }));

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get<Paged<Submission>>('/einvoice/submissions', {
            params: { status: status.value ?? undefined, page: first.value / pageSize.value + 1, pageSize: pageSize.value }
        });
        rows.value = data.items;
        total.value = data.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Gönderimler okunamadı', detail: errorMessage(error), life: 5000 });
    } finally {
        loading.value = false;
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

async function act(row: Submission, action: 'retry' | 'refresh' | 'pdf') {
    busy.value = `${row.id}:${action}`;
    try {
        if (action === 'pdf') {
            await downloadFile(`${submissionPath(row)}/pdf`, `${row.documentNumber}.pdf`);
            return;
        }
        const { data } = await api.post<Submission>(`${submissionPath(row)}/${action}`);
        rows.value = rows.value.map((r) => (r.id === data.id ? data : r));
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
            <div class="flex gap-2">
                <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear class="w-48" @change="onFilter" />
                <Button icon="pi pi-refresh" outlined aria-label="Listeyi yenile" @click="load" />
            </div>
        </div>

        <DataTable :value="rows" :loading="loading" lazy paginator :rows="pageSize" :first="first" :totalRecords="total"
            :rowsPerPageOptions="[20, 50, 100]" dataKey="id" rowHover @page="onPage">
            <template #empty>Henüz gönderilmiş e-belge yok.</template>
            <Column header="Belge No">
                <template #body="{ data }">
                    <a class="text-primary cursor-pointer font-medium" @click="router.push({ name: data.documentKind === 3 ? 'despatch-detail' : 'invoice-detail', params: { id: data.invoiceId } })">{{ data.documentNumber }}</a>
                    <div class="text-xs text-muted-color">{{ data.ettn }}</div>
                </template>
            </Column>
            <Column header="Tür">
                <template #body="{ data }">{{ documentKinds[data.documentKind] ?? '-' }}</template>
            </Column>
            <Column field="providerKey" header="Entegratör" />
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusWord(submissionStatuses, data.status).label" :severity="statusWord(submissionStatuses, data.status).severity" />
                </template>
            </Column>
            <Column header="Açıklama" style="max-width: 24rem">
                <template #body="{ data }">
                    <span v-if="data.detail" class="text-sm" :class="{ 'text-red-500': data.status === 5 || data.status === 6 }">{{ data.detail }}</span>
                    <span v-else-if="data.providerStatus" class="text-sm text-muted-color">{{ data.providerStatus }}</span>
                </template>
            </Column>
            <Column header="Kuyruk / Gönderim">
                <template #body="{ data }">
                    <div class="text-sm">{{ formatDateTime(data.queuedAt) }}</div>
                    <div class="text-xs text-muted-color">{{ data.sentAt ? formatDateTime(data.sentAt) : `${data.sendAttempts} deneme` }}</div>
                </template>
            </Column>
            <Column style="width: 9rem">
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
        </DataTable>
    </div>
</template>
