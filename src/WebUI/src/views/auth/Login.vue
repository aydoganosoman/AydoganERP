<script setup lang="ts">
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore, type TenantMembership } from '@/stores/auth';

const router = useRouter();
const auth = useAuthStore();

const email = ref('');
const password = ref('');
const loading = ref(false);
const errorMessage = ref('');

// Shown under each empty field once signing in has been tried.
const attempted = ref(false);

async function handleLogin() {
    attempted.value = true;
    if (!email.value || !password.value) return;
    loading.value = true;
    errorMessage.value = '';
    try {
        const data = await auth.login(email.value, password.value);
        const memberships: TenantMembership[] = data.tenantMemberships;
        if (memberships.length === 1 && memberships[0].isActive) {
            await auth.exchangeToken(memberships[0].tenantId);
            router.push({ name: 'dashboard' });
        } else if (memberships.length === 0 && data.isGlobalSuperAdmin) {
            router.push({ name: 'admin-tenants' });
        } else {
            router.push({ name: 'select-tenant' });
        }
    } catch (e: any) {
        errorMessage.value = e.response?.data || 'Giris basarisiz. Lutfen bilgilerinizi kontrol edin.';
    } finally {
        loading.value = false;
    }
}
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-[100vw] overflow-hidden">
        <div class="flex flex-col items-center justify-center">
            <div style="border-radius: 56px; padding: 0.3rem; background: linear-gradient(180deg, var(--primary-color) 10%, rgba(33, 150, 243, 0) 30%)">
                <div class="w-full bg-surface-0 dark:bg-surface-900 py-20 px-8 sm:px-20" style="border-radius: 53px">
                    <div class="text-center mb-8">
                        <div class="text-surface-900 dark:text-surface-0 text-3xl font-medium mb-4">AydoganERP</div>
                        <span class="text-muted-color font-medium">Devam etmek icin giris yapin</span>
                    </div>

                    <Message v-if="errorMessage" severity="error" class="mb-4">{{ errorMessage }}</Message>

                    <form novalidate @submit.prevent="handleLogin">
                        <div class="flex flex-col gap-4">
                            <div>
                                <label for="email" class="block text-surface-900 dark:text-surface-0 text-xl font-medium mb-2">E-posta</label>
                                <InputText id="email" v-model="email" type="email" placeholder="E-posta adresiniz" class="w-full md:w-30rem" size="large" autocomplete="username" :invalid="attempted && !email" />
                                <small v-if="attempted && !email" class="block mt-1 text-red-500">E-posta gerekli.</small>
                            </div>
                            <div>
                                <label for="password" class="block text-surface-900 dark:text-surface-0 font-medium text-xl mb-2">Sifre</label>
                                <Password id="password" v-model="password" placeholder="Sifreniz" :feedback="false" class="w-full" inputClass="w-full" size="large" toggleMask autocomplete="current-password" :invalid="attempted && !password" />
                                <small v-if="attempted && !password" class="block mt-1 text-red-500">Şifre gerekli.</small>
                            </div>
                            <Button type="submit" label="Giris Yap" class="w-full" size="large" :loading="loading" />
                        </div>
                    </form>
                </div>
            </div>
        </div>
    </div>
</template>
