<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const customers = ref([]);
const loading = ref(true);

onMounted(async () => {
    try {
        const { data } = await api.get('/customers');
        customers.value = data.items ?? data;
    } finally {
        loading.value = false;
    }
});
</script>

<template>
    <div class="card">
        <h2 class="text-2xl font-bold mb-4">Musteriler</h2>
        <DataTable :value="customers" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 50rem">
            <Column field="code" header="Kod" sortable />
            <Column field="customerName" header="Ad / Unvan" sortable />
            <Column field="type" header="Tur" />
            <Column field="status" header="Durum" />
        </DataTable>
    </div>
</template>
