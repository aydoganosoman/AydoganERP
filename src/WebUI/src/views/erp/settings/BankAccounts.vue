<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const accounts = ref([]);
const loading = ref(true);

onMounted(async () => {
    try {
        const { data } = await api.get('/company-settings/bank-accounts');
        accounts.value = data;
    } finally {
        loading.value = false;
    }
});
</script>

<template>
    <div class="card">
        <h2 class="text-2xl font-bold mb-4">Banka Hesaplari</h2>
        <DataTable :value="accounts" :loading="loading" dataKey="id">
            <Column field="bankName" header="Banka" sortable />
            <Column field="iban" header="IBAN" />
            <Column field="currency" header="Para Birimi" />
            <Column field="isActive" header="Aktif" />
        </DataTable>
    </div>
</template>
