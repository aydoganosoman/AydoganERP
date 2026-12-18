<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import api from '@/lib/axios';
import { errorMessage, formatDateTime, statusWord, submissionStatuses, type DespatchAnswers } from '@/lib/einvoice';

// The receiver's answer (irsaliye yanıtı) to an outgoing e-despatch: what it received, rejected, missed or got too
// much of, line by line. What is kept is shown first; the integrator is asked when nothing is kept yet or on request.
const visible = defineModel<boolean>('visible', { required: true });
const props = defineProps<{ despatchId: string; documentNumber?: string | null }>();

const data = ref<DespatchAnswers | null>(null);
const loading = ref(false);
const refreshing = ref(false);
const error = ref('');

watch(
    visible,
    (open) => {
        if (open) load();
    },
    { immediate: true }
);

async function load() {
    loading.value = true;
    error.value = '';
    try {
        data.value = (await api.get<DespatchAnswers>(`/einvoice/despatches/${props.despatchId}/answers`)).data;
        if (data.value.sent && data.value.canRead && data.value.answers.length === 0) {
            await refresh();
        }
    } catch (e) {
        error.value = errorMessage(e, 'Yanıt okunamadı.');
    } finally {
        loading.value = false;
    }
}

async function refresh() {
    refreshing.value = true;
    error.value = '';
    try {
        data.value = (await api.post<DespatchAnswers>(`/einvoice/despatches/${props.despatchId}/answers/refresh`)).data;
    } catch (e) {
        error.value = errorMessage(e, 'Entegratörden yanıt alınamadı.');
    } finally {
        refreshing.value = false;
    }
}

const status = computed(() => (data.value?.status ? statusWord(submissionStatuses, data.value.status) : null));
const qty = (v: number) => (v ? v.toLocaleString('tr-TR', { maximumFractionDigits: 4 }) : '–');
</script>

<template>
    <Dialog v-model:visible="visible" modal :header="`Alıcı Yanıtı${documentNumber ? ` · ${documentNumber}` : ''}`" :style="{ width: '60rem' }"
        :breakpoints="{ '960px': '95vw' }">
        <div v-if="loading && !data" class="flex justify-center py-6"><ProgressSpinner style="width: 2.5rem; height: 2.5rem" /></div>
        <div v-else class="flex flex-col gap-4">
            <div v-if="data" class="flex flex-wrap items-center gap-3 text-sm">
                <span class="text-muted-color">e-İrsaliye durumu:</span>
                <Tag v-if="status" :value="status.label" :severity="status.severity" />
                <span v-else>Gönderilmedi</span>
                <span v-if="data.providerStatus" class="text-muted-color">({{ data.providerStatus }})</span>
            </div>
            <Message v-if="error" severity="error">{{ error }}</Message>
            <Message v-if="data?.message" :severity="data.canRead || !data.sent ? 'info' : 'warn'">{{ data.message }}</Message>

            <div v-for="answer in data?.answers ?? []" :key="answer.id" class="flex flex-col gap-2">
                <div class="flex flex-wrap gap-x-6 gap-y-1 text-sm">
                    <span><span class="text-muted-color">Yanıt No:</span> {{ answer.number ?? '–' }}</span>
                    <span><span class="text-muted-color">Yanıt Tarihi:</span> {{ formatDateTime(answer.issuedAt) }}</span>
                    <span><span class="text-muted-color">Teslim Alma:</span> {{ formatDateTime(answer.deliveredAt) }}</span>
                </div>
                <div v-if="answer.note" class="text-sm"><span class="text-muted-color">Not:</span> {{ answer.note }}</div>
                <DataTable :value="answer.lines" size="small">
                    <Column field="lineId" header="Sıra" style="width: 4rem" />
                    <Column field="itemName" header="Mal / Hizmet" />
                    <Column field="unitCode" header="Birim" style="width: 5rem" />
                    <Column header="Kabul" bodyClass="text-right" style="width: 6rem">
                        <template #body="{ data: line }"><span class="text-green-600 dark:text-green-400">{{ qty(line.receivedQuantity) }}</span></template>
                    </Column>
                    <Column header="Red" bodyClass="text-right" style="width: 6rem">
                        <template #body="{ data: line }"><span :class="line.rejectedQuantity ? 'text-red-600 dark:text-red-400 font-semibold' : ''">{{ qty(line.rejectedQuantity) }}</span></template>
                    </Column>
                    <Column header="Eksik" bodyClass="text-right" style="width: 6rem">
                        <template #body="{ data: line }"><span :class="line.shortQuantity ? 'text-orange-600 dark:text-orange-400 font-semibold' : ''">{{ qty(line.shortQuantity) }}</span></template>
                    </Column>
                    <Column header="Fazla" bodyClass="text-right" style="width: 6rem">
                        <template #body="{ data: line }"><span :class="line.oversupplyQuantity ? 'text-sky-600 dark:text-sky-400 font-semibold' : ''">{{ qty(line.oversupplyQuantity) }}</span></template>
                    </Column>
                    <Column field="rejectReason" header="Red Nedeni" />
                </DataTable>
                <small class="text-muted-color">Entegratörden alındı: {{ formatDateTime(answer.fetchedAt) }}</small>
            </div>
        </div>
        <template #footer>
            <Button v-if="data?.sent && data?.canRead" label="Entegratörden yenile" icon="pi pi-refresh" text :loading="refreshing" @click="refresh" />
            <Button label="Kapat" @click="visible = false" />
        </template>
    </Dialog>
</template>
