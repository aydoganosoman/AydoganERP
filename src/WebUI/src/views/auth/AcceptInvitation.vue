<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '@/lib/axios';
import { tenantErrorMessage } from '@/lib/tenants';
import { useAuthStore } from '@/stores/auth';

const route = useRoute();
const router = useRouter();
const auth = useAuthStore();

const token = computed(() => (typeof route.query.token === 'string' ? route.query.token : ''));
const password = ref('');
const confirmPassword = ref('');
const saving = ref(false);
const error = ref('');
const accepted = ref(false);

const passwordValid = computed(() => password.value.length >= 8 && password.value.length <= 72);
const canSave = computed(() => !!token.value && passwordValid.value && password.value === confirmPassword.value);

async function accept() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        await api.post('/invitations/accept', { token: token.value, password: password.value });
        accepted.value = true;
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Davet kabul edilemedi.');
    } finally {
        saving.value = false;
    }
}

function goToLogin() {
    // A session of someone else in this browser must not carry over to the new account.
    auth.logout();
    router.push({ name: 'login' });
}
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen">
        <div class="w-full max-w-md p-8 bg-surface-0 dark:bg-surface-900 rounded-2xl shadow-lg">
            <h2 class="text-2xl font-semibold text-center mb-2">Daveti Kabul Et</h2>

            <template v-if="accepted">
                <Message severity="success" class="my-4">Davet kabul edildi. Artık e-posta adresiniz ve belirlediğiniz şifreyle giriş yapabilirsiniz.</Message>
                <Button label="Giriş yap" icon="pi pi-sign-in" class="w-full" @click="goToLogin" />
            </template>

            <Message v-else-if="!token" severity="error" class="mt-4">Davet bağlantısı eksik. Lütfen size gönderilen bağlantının tamamını açın.</Message>

            <form v-else class="flex flex-col gap-4 mt-4" @submit.prevent="accept">
                <p class="text-muted-color text-center m-0">
                    Kiracıya katılmak için bir şifre belirleyin. Bu e-posta ile zaten hesabınız varsa mevcut şifrenizi girin.
                </p>
                <Message v-if="error" severity="error">{{ error }}</Message>
                <div class="flex flex-col gap-2">
                    <label for="invite-password" class="font-medium">Şifre</label>
                    <Password inputId="invite-password" v-model="password" :feedback="false" toggleMask fluid :invalid="password.length > 0 && !passwordValid" />
                    <small class="text-muted-color">8 ile 72 karakter arasında olmalı.</small>
                </div>
                <div class="flex flex-col gap-2">
                    <label for="invite-confirm" class="font-medium">Şifre (tekrar)</label>
                    <Password inputId="invite-confirm" v-model="confirmPassword" :feedback="false" toggleMask fluid
                        :invalid="confirmPassword.length > 0 && confirmPassword !== password" />
                    <small v-if="confirmPassword.length > 0 && confirmPassword !== password" class="text-red-500">Şifreler aynı değil.</small>
                </div>
                <Button label="Kabul et" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </form>
        </div>
    </div>
</template>
