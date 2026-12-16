<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { useRoute } from 'vue-router';
import api from '@/lib/axios';

const route = useRoute();
const customer = ref<any>(null);
const loading = ref(true);

onMounted(async () => {
    try {
        const { data } = await api.get(`/customers/${route.params.id}`);
        customer.value = data;
    } finally {
        loading.value = false;
    }
});
</script>

<template>
    <div class="card">
        <div v-if="loading">
            <ProgressSpinner />
        </div>
        <div v-else-if="customer">
            <h2 class="text-2xl font-bold mb-4">{{ customer.customerName }}</h2>
            <p class="text-muted-color">{{ customer.code }}</p>
        </div>
    </div>
</template>
