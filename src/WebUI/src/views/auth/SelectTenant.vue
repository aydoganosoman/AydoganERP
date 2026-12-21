<script setup lang="ts">
import { ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useAuthStore } from '@/stores/auth';
import { tenantErrorMessage } from '@/lib/tenants';

const router = useRouter();
const route = useRoute();
const auth = useAuthStore();
const loading = ref(false);
const selectedTenantId = ref<string | null>(null);
const error = ref(
    route.query.expired
        ? 'Çalıştığınız kiracının lisans süresi doldu. Lütfen sistem yöneticisiyle iletişime geçin.'
        : route.query.suspended
          ? 'Çalıştığınız kiracı askıya alındı. Lütfen sistem yöneticisiyle iletişime geçin.'
          : ''
);

async function selectTenant(tenantId: string) {
    selectedTenantId.value = tenantId;
    loading.value = true;
    error.value = '';
    try {
        await auth.exchangeToken(tenantId);
        router.push({ name: 'dashboard' });
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Firmaya girilemedi.');
    } finally {
        loading.value = false;
    }
}
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen">
        <div class="w-full max-w-md p-8 bg-surface-0 dark:bg-surface-900 rounded-2xl shadow-lg">
            <h2 class="text-2xl font-semibold text-center mb-2">Firma Seçin</h2>
            <p class="text-muted-color text-center mb-6">Erişmek istediğiniz firmayı seçin</p>

            <Message v-if="error" severity="warn" class="mb-4">{{ error }}</Message>

            <div class="flex flex-col gap-3">
                <div v-for="tenant in auth.tenantMemberships" :key="tenant.tenantId" class="flex flex-col gap-1">
                    <Button
                        :label="tenant.tenantName"
                        variant="outlined"
                        class="w-full justify-start"
                        size="large"
                        :disabled="tenant.isActive === false && !auth.isGlobalSuperAdmin"
                        :loading="loading && selectedTenantId === tenant.tenantId"
                        @click="selectTenant(tenant.tenantId)"
                    />
                    <small v-if="tenant.isActive === false" class="text-muted-color"><i class="pi pi-ban text-xs mr-1"></i>Bu kiracı askıya alınmış.</small>
                </div>
                <p v-if="auth.tenantMemberships.length === 0" class="text-muted-color text-center">Üyesi olduğunuz bir firma yok.</p>
            </div>

            <div v-if="auth.isGlobalSuperAdmin" class="mt-6">
                <Button label="Kiracı Yönetimi" icon="pi pi-globe" severity="secondary" class="w-full" @click="router.push({ name: 'admin-tenants' })" />
            </div>

            <div class="text-center mt-6">
                <Button label="Çıkış" variant="text" @click="auth.logout(); router.push({ name: 'login' })" />
            </div>
        </div>
    </div>
</template>
