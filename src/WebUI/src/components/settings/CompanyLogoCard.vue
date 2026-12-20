<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';

interface CompanyLogoMeta {
    hasLogo: boolean;
    fileName: string | null;
    contentType: string | null;
}

const props = defineProps<{
    companyName: string;
    isCurrentCompany: boolean;
    canEdit: boolean;
}>();

const toast = useToast();
const confirm = useConfirm();

const loading = ref(false);
const uploading = ref(false);
const deleting = ref(false);
const error = ref('');
const meta = ref<CompanyLogoMeta>({ hasLogo: false, fileName: null, contentType: null });
const previewUrl = ref<string | null>(null);
const fileInput = ref<HTMLInputElement | null>(null);

function clearPreview() {
    if (previewUrl.value) {
        URL.revokeObjectURL(previewUrl.value);
        previewUrl.value = null;
    }
}

async function loadLogo() {
    if (!props.isCurrentCompany) {
        clearPreview();
        meta.value = { hasLogo: false, fileName: null, contentType: null };
        return;
    }

    loading.value = true;
    error.value = '';
    try {
        const { data } = await api.get<CompanyLogoMeta>('/company-settings/logo/meta');
        meta.value = data;
        clearPreview();
        if (data.hasLogo) {
            const { data: blob } = await api.get<Blob>('/company-settings/logo', {
                responseType: 'blob',
                params: { t: Date.now() }
            });
            previewUrl.value = URL.createObjectURL(blob);
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Firma logosu yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function openPicker() {
    fileInput.value?.click();
}

async function onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    uploading.value = true;
    error.value = '';
    try {
        const formData = new FormData();
        formData.append('file', file);
        await api.post('/company-settings/logo', formData, {
            headers: { 'Content-Type': 'multipart/form-data' }
        });
        toast.add({ severity: 'success', summary: 'Firma logosu güncellendi.', life: 3000 });
        await loadLogo();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Firma logosu yüklenemedi.');
    } finally {
        uploading.value = false;
    }
}

function confirmDelete() {
    confirm.require({
        message: 'Firma logosunu kaldırmak istiyor musunuz?',
        header: 'Logoyu kaldır',
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: 'Kaldır',
        rejectLabel: 'Vazgeç',
        acceptProps: { severity: 'danger' },
        accept: async () => {
            deleting.value = true;
            error.value = '';
            try {
                await api.delete('/company-settings/logo');
                toast.add({ severity: 'success', summary: 'Firma logosu kaldırıldı.', life: 2500 });
                await loadLogo();
            } catch (e) {
                error.value = apiErrorMessage(e, 'Firma logosu kaldırılamadı.');
            } finally {
                deleting.value = false;
            }
        }
    });
}

watch(() => props.isCurrentCompany, loadLogo, { immediate: true });
onBeforeUnmount(clearPreview);
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h3 class="text-xl font-semibold m-0">Firma Logosu</h3>
                <p class="text-muted-color m-0 mt-1">JPG, PNG, WebP veya GIF (en fazla 5 MB). Belgeler ve şirket profili için kullanılır.</p>
            </div>
            <div v-if="isCurrentCompany && canEdit" class="flex items-center gap-2">
                <input
                    ref="fileInput"
                    type="file"
                    accept="image/jpeg,image/png,image/webp,image/gif"
                    class="hidden"
                    @change="onFileSelected"
                />
                <Button
                    type="button"
                    :label="meta.hasLogo ? 'Logoyu Değiştir' : 'Logo Yükle'"
                    icon="pi pi-upload"
                    :loading="uploading"
                    @click="openPicker"
                />
                <Button
                    v-if="meta.hasLogo"
                    type="button"
                    label="Kaldır"
                    icon="pi pi-trash"
                    severity="danger"
                    outlined
                    :loading="deleting"
                    @click="confirmDelete"
                />
            </div>
        </div>

        <Message v-if="!isCurrentCompany" severity="info">
            Firma logosu çalıştığınız firma için düzenlenir. {{ companyName }} firmasının logosunu değiştirmek için üst çubuktan bu firmaya geçin.
        </Message>
        <template v-else>
            <Message v-if="error" severity="error" class="mb-4">{{ error }}</Message>
            <div v-if="loading" class="flex justify-center py-6">
                <ProgressSpinner style="width: 2.5rem; height: 2.5rem" aria-label="Yükleniyor" />
            </div>
            <div v-else-if="meta.hasLogo && previewUrl" class="flex items-center gap-4">
                <div class="w-28 h-28 rounded-lg border border-surface-200 dark:border-surface-700 bg-surface-50 dark:bg-surface-800 flex items-center justify-center overflow-hidden p-2">
                    <img :src="previewUrl" :alt="meta.fileName ?? 'Firma logosu'" class="max-w-full max-h-full object-contain" />
                </div>
                <div class="text-sm">
                    <div class="font-medium">{{ meta.fileName }}</div>
                    <div class="text-muted-color">{{ meta.contentType }}</div>
                </div>
            </div>
            <div v-else class="border border-dashed border-surface-300 dark:border-surface-700 rounded-lg p-6 text-center text-muted-color">
                <i class="pi pi-image text-2xl mb-2 block" />
                <p class="m-0">Bu firma için henüz logo yüklenmemiş.</p>
            </div>
        </template>
    </div>
</template>
