<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';

interface ProductImageItem {
    id: string;
    productId: string;
    originalFileName: string;
    contentType: string;
    sizeBytes: number;
    isPrimary: boolean;
    sortOrder: number;
    createdAt: string;
}

const props = defineProps<{
    productId: string;
    canEdit: boolean;
}>();

const toast = useToast();
const confirm = useConfirm();

const loading = ref(false);
const uploading = ref(false);
const busyId = ref<string | null>(null);
const error = ref('');
const images = ref<ProductImageItem[]>([]);
const previewUrls = ref<Record<string, string>>({});
const fileInput = ref<HTMLInputElement | null>(null);

function revokeAllUrls() {
    for (const url of Object.values(previewUrls.value)) {
        URL.revokeObjectURL(url);
    }
    previewUrls.value = {};
}

function formatSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

async function fetchPreview(img: ProductImageItem) {
    if (previewUrls.value[img.id]) return;
    try {
        const { data } = await api.get<Blob>(`/products/${props.productId}/images/${img.id}`, {
            responseType: 'blob'
        });
        previewUrls.value = {
            ...previewUrls.value,
            [img.id]: URL.createObjectURL(data)
        };
    } catch {
        // Preview failed; card remains visible with filename and actions.
    }
}

async function loadImages() {
    if (!props.productId) return;
    loading.value = true;
    error.value = '';
    try {
        const { data } = await api.get<ProductImageItem[]>(`/products/${props.productId}/images`);
        const nextIds = new Set(data.map((i) => i.id));
        const kept: Record<string, string> = {};
        for (const [id, url] of Object.entries(previewUrls.value)) {
            if (nextIds.has(id)) {
                kept[id] = url;
            } else {
                URL.revokeObjectURL(url);
            }
        }
        previewUrls.value = kept;
        images.value = data;
        await Promise.all(data.map(fetchPreview));
    } catch (e) {
        error.value = apiErrorMessage(e, 'Ürün görselleri yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function openFilePicker() {
    fileInput.value?.click();
}

async function onFilesSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const files = input.files ? Array.from(input.files) : [];
    input.value = '';
    if (!files.length) return;

    uploading.value = true;
    error.value = '';
    try {
        for (const file of files) {
            const formData = new FormData();
            formData.append('file', file);
            await api.post(`/products/${props.productId}/images`, formData, {
                headers: { 'Content-Type': 'multipart/form-data' }
            });
        }
        toast.add({
            severity: 'success',
            summary: files.length === 1 ? 'Görsel yüklendi.' : `${files.length} görsel yüklendi.`,
            life: 3000
        });
        await loadImages();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Görsel yüklenemedi.');
    } finally {
        uploading.value = false;
    }
}

async function makePrimary(img: ProductImageItem) {
    if (img.isPrimary) return;
    busyId.value = img.id;
    error.value = '';
    try {
        await api.patch(`/products/${props.productId}/images/${img.id}/primary`);
        toast.add({ severity: 'success', summary: 'Kapak görseli güncellendi.', life: 2500 });
        await loadImages();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Kapak görseli güncellenemedi.');
    } finally {
        busyId.value = null;
    }
}

function confirmDelete(img: ProductImageItem) {
    confirm.require({
        message: `"${img.originalFileName}" görselini silmek istiyor musunuz?`,
        header: 'Görseli sil',
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: 'Sil',
        rejectLabel: 'Vazgeç',
        acceptProps: { severity: 'danger' },
        accept: async () => {
            busyId.value = img.id;
            error.value = '';
            try {
                await api.delete(`/products/${props.productId}/images/${img.id}`);
                toast.add({ severity: 'success', summary: 'Görsel silindi.', life: 2500 });
                await loadImages();
            } catch (e) {
                error.value = apiErrorMessage(e, 'Görsel silinemedi.');
            } finally {
                busyId.value = null;
            }
        }
    });
}

watch(() => props.productId, loadImages, { immediate: true });
onBeforeUnmount(revokeAllUrls);
</script>

<template>
    <div class="flex flex-col gap-4">
        <div class="flex flex-wrap items-center justify-between gap-3">
            <div>
                <h3 class="text-lg font-semibold m-0">Ürün Görselleri</h3>
                <p class="text-sm text-muted-color m-0">
                    JPG, PNG, WebP veya GIF (en fazla 5 MB). İlk yüklenen görsel otomatik olarak kapak görseli olur.
                </p>
            </div>
            <div v-if="canEdit">
                <input
                    ref="fileInput"
                    type="file"
                    accept="image/jpeg,image/png,image/webp,image/gif"
                    multiple
                    class="hidden"
                    @change="onFilesSelected"
                />
                <Button
                    type="button"
                    label="Görsel Yükle"
                    icon="pi pi-upload"
                    :loading="uploading"
                    @click="openFilePicker"
                />
            </div>
        </div>

        <Message v-if="error" severity="error">{{ error }}</Message>

        <div v-if="loading && !images.length" class="flex justify-center py-8">
            <ProgressSpinner style="width: 2.5rem; height: 2.5rem" aria-label="Yükleniyor" />
        </div>

        <div v-else-if="!images.length" class="border border-dashed border-surface-300 dark:border-surface-700 rounded-lg p-8 text-center text-muted-color">
            <i class="pi pi-images text-3xl mb-2 block" />
            <p class="m-0">Bu ürüne henüz görsel eklenmemiş.</p>
        </div>

        <div v-else class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-4">
            <div
                v-for="img in images"
                :key="img.id"
                class="border border-surface-200 dark:border-surface-700 rounded-lg overflow-hidden flex flex-col bg-surface-0 dark:bg-surface-900"
            >
                <div class="relative aspect-square bg-surface-100 dark:bg-surface-800 flex items-center justify-center overflow-hidden">
                    <img
                        v-if="previewUrls[img.id]"
                        :src="previewUrls[img.id]"
                        :alt="img.originalFileName"
                        class="w-full h-full object-cover"
                    />
                    <i v-else class="pi pi-image text-3xl text-muted-color" />
                    <Tag
                        v-if="img.isPrimary"
                        value="Kapak"
                        severity="success"
                        class="absolute top-2 left-2"
                    />
                </div>
                <div class="p-3 flex flex-col gap-2">
                    <div class="text-sm font-medium truncate" :title="img.originalFileName">
                        {{ img.originalFileName }}
                    </div>
                    <div class="text-xs text-muted-color">
                        {{ formatSize(img.sizeBytes) }}
                    </div>
                    <div v-if="canEdit" class="flex items-center justify-between pt-1">
                        <Button
                            type="button"
                            :label="img.isPrimary ? 'Kapak' : 'Kapak yap'"
                            :icon="img.isPrimary ? 'pi pi-star-fill' : 'pi pi-star'"
                            size="small"
                            text
                            :disabled="img.isPrimary || busyId === img.id"
                            @click="makePrimary(img)"
                        />
                        <Button
                            type="button"
                            icon="pi pi-trash"
                            severity="danger"
                            size="small"
                            text
                            rounded
                            aria-label="Görseli sil"
                            :loading="busyId === img.id"
                            @click="confirmDelete(img)"
                        />
                    </div>
                </div>
            </div>
        </div>
    </div>
</template>
