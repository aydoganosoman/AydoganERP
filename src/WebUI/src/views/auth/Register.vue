<script setup lang="ts">
import { ref } from 'vue';
import { useRouter } from 'vue-router';

const router = useRouter();

const email = ref('');
const password = ref('');
const confirmPassword = ref('');
const loading = ref(false);
const errorMessage = ref('');

async function handleRegister() {
    // Placeholder - will be implemented
    router.push({ name: 'login' });
}
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-[100vw] overflow-hidden">
        <div class="flex flex-col items-center justify-center">
            <div style="border-radius: 56px; padding: 0.3rem; background: linear-gradient(180deg, var(--primary-color) 10%, rgba(33, 150, 243, 0) 30%)">
                <div class="w-full bg-surface-0 dark:bg-surface-900 py-20 px-8 sm:px-20" style="border-radius: 53px">
                    <div class="text-center mb-8">
                        <div class="text-surface-900 dark:text-surface-0 text-3xl font-medium mb-4">AydoganERP</div>
                        <span class="text-muted-color font-medium">Hesap olusturun</span>
                    </div>

                    <Message v-if="errorMessage" severity="error" class="mb-4">{{ errorMessage }}</Message>

                    <form @submit.prevent="handleRegister">
                        <div class="flex flex-col gap-4">
                            <div>
                                <label for="email" class="block text-surface-900 dark:text-surface-0 text-xl font-medium mb-2">E-posta</label>
                                <InputText id="email" v-model="email" type="email" placeholder="E-posta adresiniz" class="w-full md:w-30rem" size="large" />
                            </div>
                            <div>
                                <label for="password" class="block text-surface-900 dark:text-surface-0 font-medium text-xl mb-2">Sifre</label>
                                <Password id="password" v-model="password" placeholder="Sifreniz" class="w-full" inputClass="w-full" size="large" toggleMask />
                            </div>
                            <div>
                                <label for="confirmPassword" class="block text-surface-900 dark:text-surface-0 font-medium text-xl mb-2">Sifre Tekrar</label>
                                <Password id="confirmPassword" v-model="confirmPassword" placeholder="Sifrenizi tekrar girin" :feedback="false" class="w-full" inputClass="w-full" size="large" toggleMask />
                            </div>
                            <Button type="submit" label="Kayit Ol" class="w-full" size="large" :loading="loading" />
                            <div class="text-center">
                                <router-link to="/auth/login" class="text-primary font-medium">Zaten hesabiniz var mi? Giris yapin</router-link>
                            </div>
                        </div>
                    </form>
                </div>
            </div>
        </div>
    </div>
</template>
