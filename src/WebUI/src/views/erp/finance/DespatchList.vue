<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import api from '@/lib/axios';
import type { Paged } from '@/lib/einvoice';

// Despatch advices (sevk irsaliyeleri), newest first; issued ones can go out as e-İrsaliye.
const router = useRouter();
const rows = ref<any[]>([]);
const total = ref(0);
const loading = ref(true);
const pageSize = ref(20);
const first = ref(0);
const search = ref('');
const status = ref<number | null>(null);
const statusOptions = [
    { label: 'Taslak', value: 0 },
    { label: 'Kesildi', value: 1 }
];
let searchTimer: ReturnType<typeof setTimeout> | undefined;

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get<Paged<any>>('/finance/despatches', {
            params: { page: first.value / pageSize.value + 1, pageSize: pageSize.value, status: status.value ?? undefined, search: search.value.trim() || undefined }
        });
        rows.value = data.items;
        total.value = data.totalCount;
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
    clearTimeout(searchTimer);
    searchTimer = setTimeout(load, 300);
}

const formatDate = (d: string | null) => (d ? new Date(d).toLocaleDateString('tr-TR') : '-');
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">İrsaliyeler</h2>
            <div class="flex gap-2">
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="search" placeholder="Belge no veya alıcı" @input="onFilter" />
                </IconField>
                <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear class="w-40" @change="onFilter" />
                <Button label="Yeni İrsaliye" icon="pi pi-plus" @click="router.push({ name: 'despatch-new' })" />
            </div>
        </div>

        <DataTable :value="rows" :loading="loading" lazy paginator :rows="pageSize" :first="first" :totalRecords="total"
            :rowsPerPageOptions="[20, 50, 100]" dataKey="id" rowHover @page="onPage"
            @row-click="(e) => router.push({ name: 'despatch-detail', params: { id: e.data.id } })">
            <template #empty>Henüz irsaliye yok.</template>
            <Column header="Belge No">
                <template #body="{ data }">{{ data.documentNumber ?? 'Taslak' }}</template>
            </Column>
            <Column field="customerName" header="Alıcı" />
            <Column header="İrsaliye Tarihi">
                <template #body="{ data }">{{ formatDate(data.despatchDate) }}</template>
            </Column>
            <Column header="Sevk Tarihi">
                <template #body="{ data }">{{ formatDate(data.shipmentDate) }}</template>
            </Column>
            <Column field="taxNumber" header="VKN / TCKN" />
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="data.status === 1 ? 'Kesildi' : 'Taslak'" :severity="data.status === 1 ? 'success' : 'warn'" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
