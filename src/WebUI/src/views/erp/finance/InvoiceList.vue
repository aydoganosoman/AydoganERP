<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import { errorMessage, statusWord, submissionStatuses, type Submission } from '@/lib/einvoice';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const sending = ref<string | null>(null);
const invoices = ref<any[]>([]);
const loading = ref(true);
const activeTab = ref(0);

onMounted(fetchInvoices);

async function fetchInvoices() {
    loading.value = true;
    try {
        const type = activeTab.value; // 0=Outgoing, 1=Incoming
        const { data } = await api.get('/finance/invoices', { params: { type, pageSize: 50 } });
        invoices.value = data.items ?? data ?? [];
    } finally {
        loading.value = false;
    }
}

async function onTabChange(index: string | number) {
    activeTab.value = Number(index);
    await fetchInvoices();
}

function statusLabel(s: number) {
    const labels: Record<number, string> = { 0: 'Taslak', 1: 'Kesildi', 2: 'Iptal' };
    return labels[s] ?? s;
}

function statusSeverity(s: number) {
    const map: Record<number, string> = { 0: 'warn', 1: 'success', 2: 'danger' };
    return map[s] ?? 'info';
}

function formatDate(d: string) {
    return d ? new Date(d).toLocaleDateString('tr-TR') : '-';
}

/** Issued outgoing e-invoices and e-archive invoices can go to the integrator. */
function canSendEDocument(row: any) {
    return row.status === 1 && row.invoiceType === 0 && (row.documentType === 1 || row.documentType === 2) && auth.hasPermission('einvoice.send');
}

// Asking twice returns the same submission, so the button is safe on an invoice already sent.
async function sendEDocument(row: any) {
    sending.value = row.id;
    try {
        const { data } = await api.post<Submission>(`/einvoice/invoices/${row.id}/send`);
        toast.add({
            severity: data.status === 6 ? 'warn' : 'success',
            summary: `${row.documentNumber}: ${statusWord(submissionStatuses, data.status).label}`,
            detail: data.detail ?? (data.status === 1 ? 'Arka planda entegratöre gönderilecek.' : undefined),
            life: 4000
        });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'E-belge gönderilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        sending.value = null;
    }
}

function goToNew() {
    router.push({ name: 'invoice-new' });
}

function goToDetail(id: string) {
    router.push({ name: 'invoice-detail', params: { id } });
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Faturalar</h2>
            <Button label="Yeni Fatura" icon="pi pi-plus" @click="goToNew" />
        </div>

        <Tabs :value="activeTab" @update:value="onTabChange">
            <TabList>
                <Tab :value="0">Satis Faturalari</Tab>
                <Tab :value="1">Alis Faturalari</Tab>
            </TabList>
        </Tabs>

        <DataTable :value="invoices" :loading="loading" paginator :rows="20" dataKey="id" class="mt-3"
            @row-click="(e) => goToDetail(e.data.id)" rowHover>
            <Column field="documentNumber" header="Belge No" sortable />
            <Column field="customerName" header="Musteri / Tedarikci" />
            <Column header="Fatura Tarihi">
                <template #body="{ data }">{{ formatDate(data.invoiceDate) }}</template>
            </Column>
            <Column header="Vade">
                <template #body="{ data }">{{ formatDate(data.dueDate) }}</template>
            </Column>
            <Column header="Toplam" class="text-right">
                <template #body="{ data }">{{ data.total?.toFixed(2) }} ₺</template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusLabel(data.status)" :severity="statusSeverity(data.status)" />
                </template>
            </Column>
            <Column v-if="activeTab === 0" style="width: 4rem">
                <template #body="{ data }">
                    <Button v-if="canSendEDocument(data)" v-tooltip.left="'E-belge gönder'" icon="pi pi-send" text rounded
                        :loading="sending === data.id" aria-label="E-belge gönder" @click.stop="sendEDocument(data)" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
