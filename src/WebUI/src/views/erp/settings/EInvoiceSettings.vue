<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { errorMessage, formatDateTime, providerOptions } from '@/lib/einvoice';

// The company's account at its private integrator (özel entegratör). The password is stored encrypted and never
// shown again; leaving it empty on an update keeps the stored one.
interface Settings {
    provider: number;
    username: string;
    hasPassword: boolean;
    connectorGuid: string | null;
    isTestMode: boolean;
    isActive: boolean;
    updatedAt: string;
}

const toast = useToast();
const confirm = useConfirm();

const loading = ref(true);
const saving = ref(false);
const saved = ref<Settings | null>(null);
const form = ref({ provider: 1, username: '', password: '', connectorGuid: '', isTestMode: true, isActive: true });

const isMySoft = computed(() => form.value.provider === 1);
const needsPassword = computed(() => !saved.value?.hasPassword);
const canSave = computed(() => !!form.value.username.trim() && (!needsPassword.value || !!form.value.password));

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get<Settings>('/company-settings/einvoice/');
        if (data) apply(data);
        else saved.value = null; // No account set up yet.
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Ayarlar okunamadı', detail: errorMessage(error), life: 5000 });
        saved.value = null;
    } finally {
        loading.value = false;
    }
}

function apply(data: Settings) {
    saved.value = data;
    form.value = {
        provider: data.provider,
        username: data.username,
        password: '',
        connectorGuid: data.connectorGuid ?? '',
        isTestMode: data.isTestMode,
        isActive: data.isActive
    };
}

async function save() {
    saving.value = true;
    try {
        const { data } = await api.put<Settings>('/company-settings/einvoice/', {
            provider: form.value.provider,
            username: form.value.username.trim(),
            password: form.value.password || null,
            connectorGuid: isMySoft.value ? form.value.connectorGuid.trim() || null : null,
            isTestMode: form.value.isTestMode,
            isActive: form.value.isActive
        });
        apply(data);
        toast.add({ severity: 'success', summary: 'E-fatura hesabı kaydedildi', life: 3000 });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}

function remove() {
    confirm.require({
        header: 'Hesabı sil',
        message: 'E-fatura hesabı silinecek. Bu firma e-belge gönderemez ve gelen faturaları alamaz hale gelir.',
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: 'Sil',
        rejectLabel: 'Vazgeç',
        rejectProps: { severity: 'secondary', outlined: true },
        acceptProps: { severity: 'danger' },
        accept: async () => {
            try {
                await api.delete('/company-settings/einvoice/');
                saved.value = null;
                form.value = { provider: 1, username: '', password: '', connectorGuid: '', isTestMode: true, isActive: true };
                toast.add({ severity: 'success', summary: 'E-fatura hesabı silindi', life: 3000 });
            } catch (error) {
                toast.add({ severity: 'error', summary: 'Silinemedi', detail: errorMessage(error), life: 6000 });
            }
        }
    });
}
</script>

<template>
    <div class="card max-w-3xl">
        <div class="flex justify-between items-start mb-2">
            <div>
                <h2 class="text-2xl font-bold">E-Fatura Hesabı</h2>
                <p class="text-muted-color mt-1">E-fatura, e-arşiv ve gelen faturalar bu firmanın özel entegratör hesabı üzerinden gider ve gelir.</p>
            </div>
            <Tag v-if="saved" :value="saved.isActive ? 'Etkin' : 'Kapalı'" :severity="saved.isActive ? 'success' : 'secondary'" />
        </div>

        <div v-if="loading" class="py-8 text-center"><ProgressSpinner style="width: 2rem; height: 2rem" /></div>

        <form v-else class="grid grid-cols-1 md:grid-cols-2 gap-4 mt-4" @submit.prevent="save">
            <div class="flex flex-col gap-1">
                <label for="provider" class="font-semibold">Entegratör</label>
                <Select id="provider" v-model="form.provider" :options="providerOptions" optionLabel="label" optionValue="value" />
            </div>
            <div class="flex flex-col gap-1">
                <label for="username" class="font-semibold">{{ isMySoft ? 'client_id' : 'Kullanıcı adı' }} *</label>
                <InputText id="username" v-model="form.username" autocomplete="off" />
            </div>
            <div class="flex flex-col gap-1">
                <label for="password" class="font-semibold">{{ isMySoft ? 'client_secret' : 'Parola' }} {{ needsPassword ? '*' : '' }}</label>
                <Password id="password" v-model="form.password" :feedback="false" toggleMask fluid autocomplete="new-password"
                    :placeholder="needsPassword ? '' : 'Kayıtlı — değiştirmek için yazın'" />
            </div>
            <div v-if="isMySoft" class="flex flex-col gap-1">
                <label for="connector" class="font-semibold">Connector GUID</label>
                <InputText id="connector" v-model="form.connectorGuid" autocomplete="off" />
            </div>
            <div class="flex items-center gap-2 md:col-span-2">
                <ToggleSwitch v-model="form.isTestMode" inputId="test-mode" />
                <label for="test-mode">Test ortamı</label>
                <span class="text-sm text-muted-color">— Açıkken belgeler entegratörün test sunucusuna gider; GİB'e ulaşmaz.</span>
            </div>
            <div class="flex items-center gap-2 md:col-span-2">
                <ToggleSwitch v-model="form.isActive" inputId="active" />
                <label for="active">Etkin</label>
                <span class="text-sm text-muted-color">— Kapalıyken gönderim ve gelen kutusu eşitlemesi durur.</span>
            </div>

            <Message v-if="saved && !saved.isTestMode" severity="warn" class="md:col-span-2">
                Canlı ortam: gönderilen belgeler GİB'e iletilir ve geri alınamaz.
            </Message>

            <div class="flex justify-between items-center md:col-span-2 mt-2">
                <span v-if="saved" class="text-sm text-muted-color">Son güncelleme {{ formatDateTime(saved.updatedAt) }}</span>
                <span v-else />
                <div class="flex gap-2">
                    <Button v-if="saved" label="Sil" icon="pi pi-trash" severity="danger" text type="button" @click="remove" />
                    <Button label="Kaydet" icon="pi pi-save" type="submit" :loading="saving" :disabled="!canSave" />
                </div>
            </div>
        </form>
    </div>
</template>
