<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import { downloadFile, errorMessage, formatDateTime, isMoving, statusWord, submissionStatuses, type Submission } from '@/lib/einvoice';

// The e-document journey of one issued invoice: send it, follow its status, fetch its PDF.
// invoiceId is the document's id: an invoice's, or with basePath '/einvoice/despatches' a despatch's.
const props = defineProps<{ invoiceId: string; documentNumber?: string | null; cancelled?: boolean; basePath?: string }>();
const basePath = computed(() => props.basePath ?? '/einvoice/invoices');
const emit = defineEmits<{ cancelled: [] }>();

const toast = useToast();
const auth = useAuthStore();
const canSend = computed(() => auth.hasPermission('einvoice.send'));

const submission = ref<Submission | null>(null);
const loaded = ref(false);
const busy = ref<'' | 'send' | 'retry' | 'refresh' | 'pdf' | 'cancel'>('');
const cancelling = ref(false);
const cancelReason = ref('');
let timer: ReturnType<typeof setTimeout> | undefined;

const status = computed(() => (submission.value ? statusWord(submissionStatuses, submission.value.status) : null));
const isSent = computed(() => !!submission.value?.sentAt);

onMounted(load);
onBeforeUnmount(() => clearTimeout(timer));
watch(() => props.invoiceId, load);

async function load() {
    clearTimeout(timer);
    try {
        const { data } = await api.get<Submission>(`${basePath.value}/${props.invoiceId}`);
        submission.value = data;
    } catch (error: any) {
        if (error?.response?.status !== 404) {
            toast.add({ severity: 'error', summary: 'E-belge durumu okunamadı', detail: errorMessage(error), life: 5000 });
        }
        submission.value = null;
    } finally {
        loaded.value = true;
    }

    // Sending happens in the background; follow it while it moves.
    if (isMoving(submission.value)) {
        timer = setTimeout(load, submission.value!.status === 1 ? 3000 : 15000);
    }
}

async function run(kind: typeof busy.value, action: () => Promise<void>, failure: string) {
    busy.value = kind;
    try {
        await action();
    } catch (error) {
        toast.add({ severity: 'error', summary: failure, detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = '';
    }
}

const send = () =>
    run('send', async () => {
        const { data } = await api.post<Submission>(`${basePath.value}/${props.invoiceId}/send`);
        submission.value = data;
        toast.add({ severity: 'success', summary: 'E-belge kuyruğa alındı', detail: 'Arka planda entegratöre gönderilecek.', life: 4000 });
        await load();
    }, 'E-belge gönderilemedi');

const retry = () =>
    run('retry', async () => {
        const { data } = await api.post<Submission>(`${basePath.value}/${props.invoiceId}/retry`);
        submission.value = data;
        await load();
    }, 'Yeniden denenemedi');

const refresh = () =>
    run('refresh', async () => {
        const { data } = await api.post<Submission>(`${basePath.value}/${props.invoiceId}/refresh`);
        submission.value = data;
    }, 'Durum yenilenemedi');

// GİB cancels the e-archive invoice first; the invoice is then marked cancelled here too.
const cancel = () =>
    run('cancel', async () => {
        const { data } = await api.post<Submission>(`${basePath.value}/${props.invoiceId}/cancel`, { reason: cancelReason.value.trim() || null });
        submission.value = data;
        cancelling.value = false;
        toast.add({ severity: 'success', summary: 'E-arşiv fatura iptal edildi', life: 4000 });
        emit('cancelled');
    }, 'İptal edilemedi');

const pdf = () =>
    run('pdf', () => downloadFile(`${basePath.value}/${props.invoiceId}/pdf`, `${props.documentNumber ?? props.invoiceId}.pdf`),
        'PDF indirilemedi');
</script>

<template>
    <div v-if="loaded" class="border border-surface-200 dark:border-surface-700 rounded-lg p-4 mb-4">
        <div class="flex flex-wrap justify-between items-center gap-3">
            <div class="flex items-center gap-3">
                <i class="pi pi-send text-xl text-primary" />
                <div>
                    <div class="font-semibold">E-Belge</div>
                    <div v-if="!submission" class="text-sm text-muted-color">Henüz entegratöre gönderilmedi.</div>
                    <div v-else class="text-sm text-muted-color">
                        {{ submission.providerKey }} · Kuyruğa alındı {{ formatDateTime(submission.queuedAt) }}
                        <template v-if="submission.sentAt"> · Gönderildi {{ formatDateTime(submission.sentAt) }}</template>
                        <template v-if="submission.lastCheckedAt"> · Son kontrol {{ formatDateTime(submission.lastCheckedAt) }}</template>
                    </div>
                </div>
                <Tag v-if="status" :value="status.label" :severity="status.severity" />
            </div>

            <div class="flex gap-2">
                <Button v-if="!submission && canSend && !cancelled" label="E-belge gönder" icon="pi pi-send" :loading="busy === 'send'" @click="send" />
                <Button v-if="submission?.canRetry && canSend" label="Yeniden dene" icon="pi pi-replay" severity="warn" :loading="busy === 'retry'" @click="retry" />
                <Button v-if="isSent" label="Durumu yenile" icon="pi pi-refresh" outlined :loading="busy === 'refresh'" @click="refresh" />
                <Button v-if="isSent" label="PDF" icon="pi pi-file-pdf" outlined :loading="busy === 'pdf'" @click="pdf" />
                <Button v-if="submission?.canCancel && canSend" label="İptal et" icon="pi pi-ban" severity="danger" outlined
                    @click="(cancelReason = '', (cancelling = true))" />
            </div>
        </div>

        <Message v-if="submission?.detail" :severity="submission.status === 6 || submission.status === 5 ? 'error' : 'info'" class="mt-3">
            {{ submission.detail }}
            <div v-if="submission.status === 1 && submission.sendAttempts > 0" class="text-sm mt-1">
                {{ submission.sendAttempts }}. deneme başarısız; sonraki deneme {{ formatDateTime(submission.nextAttemptAt) }}.
            </div>
        </Message>
        <div v-if="submission?.providerStatus" class="text-xs text-muted-color mt-2">Entegratör durumu: {{ submission.providerStatus }}</div>

        <Dialog v-model:visible="cancelling" modal header="E-arşiv faturayı iptal et" :style="{ width: '32rem' }">
            <p class="mb-3">
                <b>{{ documentNumber }}</b> GİB'de iptal edilecek ve fatura iptal durumuna geçecek. Bu işlem geri alınamaz.
            </p>
            <label for="cancel-reason" class="font-semibold block mb-1">Gerekçe</label>
            <Textarea id="cancel-reason" v-model="cancelReason" rows="2" maxlength="500" class="w-full" />
            <template #footer>
                <Button label="Vazgeç" severity="secondary" outlined @click="cancelling = false" />
                <Button label="İptal et" icon="pi pi-ban" severity="danger" :loading="busy === 'cancel'" @click="cancel" />
            </template>
        </Dialog>
    </div>
</template>
