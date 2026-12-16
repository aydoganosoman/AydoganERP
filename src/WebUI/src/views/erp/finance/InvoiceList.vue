<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import api from '@/lib/axios';

const router = useRouter();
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

async function onTabChange(index: number) {
    activeTab.value = index;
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
                <template #body="{ data }">{{ data.totalAmount?.toFixed(2) }} ₺</template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusLabel(data.status)" :severity="statusSeverity(data.status)" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
