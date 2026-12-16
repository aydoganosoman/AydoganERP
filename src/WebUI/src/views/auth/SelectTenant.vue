<script setup lang="ts">
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const auth = useAuthStore();
const loading = ref(false);
const selectedTenantId = ref<string | null>(null);

async function selectTenant(tenantId: string) {
    loading.value = true;
    try {
        await auth.exchangeToken(tenantId);
        router.push({ name: 'dashboard' });
    } finally {
        loading.value = false;
    }
}
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen">
        <div class="w-full max-w-md p-8 bg-surface-0 dark:bg-surface-900 rounded-2xl shadow-lg">
            <h2 class="text-2xl font-semibold text-center mb-2">Firma Secin</h2>
            <p class="text-muted-color text-center mb-6">Erismek istediginiz firmayi secin</p>

            <div class="flex flex-col gap-3">
                <Button
                    v-for="tenant in auth.tenantMemberships"
                    :key="tenant.tenantId"
                    :label="tenant.tenantName"
                    variant="outlined"
                    class="w-full justify-start"
                    size="large"
                    :loading="loading && selectedTenantId === tenant.tenantId"
                    @click="selectedTenantId = tenant.tenantId; selectTenant(tenant.tenantId)"
                />
            </div>

            <div class="text-center mt-6">
                <Button label="Cikis" variant="text" @click="auth.logout(); router.push({ name: 'login' })" />
            </div>
        </div>
    </div>
</template>
