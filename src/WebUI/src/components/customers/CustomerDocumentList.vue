<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { todayInTurkey } from '@/lib/turkeyTime';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const documentColumns: AppTableColumn[] = [
    { key: 'documentType', defaultLabel: 'Tür', width: '10rem', filterValue: (r) => typeMeta(r.documentType).label },
    { key: 'title', defaultLabel: 'Başlık / Dosya', locked: true, filterValue: (r) => `${r.title ?? ''} ${r.originalFileName ?? ''} ${r.description ?? ''}` },
    { key: 'validUntil', defaultLabel: 'Geçerlilik', width: '11rem', field: 'validUntil' },
    { key: 'createdAt', defaultLabel: 'Yüklenme', width: '8rem', format: (r) => formatDate(r.createdAt) }
];

interface CustomerDocumentItem {
    id: string;
    customerId: string;
    documentType: number;
    title: string;
    description: string | null;
    validUntil: string | null;
    originalFileName: string;
    contentType: string;
    sizeBytes: number;
    createdAt: string;
}

const documentTypes: { value: number; label: string; severity: 'info' | 'warn' | 'success' | 'secondary' | 'contrast' }[] = [
    { value: 0, label: 'Fiyat Listesi', severity: 'info' },
    { value: 1, label: 'Teklif', severity: 'warn' },
    { value: 2, label: 'Sözleşme', severity: 'success' },
    { value: 3, label: 'Vergi Levhası', severity: 'secondary' },
    { value: 4, label: 'İmza Sirküleri', severity: 'secondary' },
    { value: 5, label: 'Diğer', severity: 'contrast' }
];

const filterOptions = [
    { value: null as number | null, label: 'Tüm türler' },
    ...documentTypes.map((t) => ({ value: t.value as number | null, label: t.label }))
];

const props = defineProps<{
    customerId: string;
    canEdit: boolean;
}>();

const toast = useToast();
const confirm = useConfirm();

const loading = ref(false);
const error = ref('');
const documents = ref<CustomerDocumentItem[]>([]);
const selectedTypeFilter = ref<number | null>(null);
const busyId = ref<string | null>(null);

const uploadVisible = ref(false);
const uploading = ref(false);
const uploadError = ref('');
const uploadForm = ref({
    documentType: 0,
    title: '',
    description: '',
    validUntil: ''
});
const selectedFile = ref<File | null>(null);
const fileInput = ref<HTMLInputElement | null>(null);

const today = computed(() => todayInTurkey());

function typeMeta(type: number) {
    return documentTypes.find((t) => t.value === type) ?? documentTypes[documentTypes.length - 1];
}

function isExpired(validUntil: string | null): boolean {
    return !!validUntil && validUntil < today.value;
}

function canPreview(contentType: string): boolean {
    return contentType.startsWith('image/') || contentType === 'application/pdf';
}

function formatSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

function formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('tr-TR');
}

async function loadDocuments() {
    if (!props.customerId) return;
    loading.value = true;
    error.value = '';
    try {
        const params = selectedTypeFilter.value !== null ? { documentType: selectedTypeFilter.value } : undefined;
        const { data } = await api.get<CustomerDocumentItem[]>(`/customers/${props.customerId}/documents`, { params });
        documents.value = data;
    } catch (e) {
        error.value = apiErrorMessage(e, 'Cari belgeleri yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function openUploadDialog() {
    uploadForm.value = { documentType: 0, title: '', description: '', validUntil: '' };
    selectedFile.value = null;
    uploadError.value = '';
    uploadVisible.value = true;
}

function onFileChange(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    selectedFile.value = file;
    if (file && !uploadForm.value.title.trim()) {
        uploadForm.value.title = file.name.replace(/\.[^.]+$/, '');
    }
}

async function submitUpload() {
    if (!selectedFile.value) {
        uploadError.value = 'Lütfen bir dosya seçin.';
        return;
    }
    if (!uploadForm.value.title.trim()) {
        uploadError.value = 'Belge başlığı zorunludur.';
        return;
    }

    uploading.value = true;
    uploadError.value = '';
    try {
        const formData = new FormData();
        formData.append('file', selectedFile.value);
        formData.append('documentType', String(uploadForm.value.documentType));
        formData.append('title', uploadForm.value.title.trim());
        if (uploadForm.value.description.trim()) {
            formData.append('description', uploadForm.value.description.trim());
        }
        if (uploadForm.value.validUntil) {
            formData.append('validUntil', uploadForm.value.validUntil);
        }

        await api.post(`/customers/${props.customerId}/documents`, formData, {
            headers: { 'Content-Type': 'multipart/form-data' }
        });

        uploadVisible.value = false;
        toast.add({ severity: 'success', summary: 'Belge yüklendi.', life: 3000 });
        await loadDocuments();
    } catch (e) {
        uploadError.value = apiErrorMessage(e, 'Belge yüklenemedi.');
    } finally {
        uploading.value = false;
    }
}

async function openOrDownload(doc: CustomerDocumentItem, forceDownload: boolean) {
    busyId.value = doc.id;
    try {
        const { data } = await api.get<Blob>(`/customers/${props.customerId}/documents/${doc.id}`, {
            responseType: 'blob',
            params: forceDownload ? { download: true } : undefined
        });
        const url = URL.createObjectURL(data);
        if (forceDownload) {
            const a = document.createElement('a');
            a.href = url;
            a.download = doc.originalFileName;
            document.body.appendChild(a);
            a.click();
            a.remove();
            setTimeout(() => URL.revokeObjectURL(url), 5000);
        } else {
            window.open(url, '_blank', 'noopener,noreferrer');
            setTimeout(() => URL.revokeObjectURL(url), 60000);
        }
    } catch (e) {
        toast.add({ severity: 'error', summary: apiErrorMessage(e, 'Belge indirilemedi.'), life: 4000 });
    } finally {
        busyId.value = null;
    }
}

function confirmDelete(doc: CustomerDocumentItem) {
    confirm.require({
        message: `"${doc.title}" belgesini silmek istiyor musunuz?`,
        header: 'Belgeyi sil',
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: 'Sil',
        rejectLabel: 'Vazgeç',
        acceptProps: { severity: 'danger' },
        accept: async () => {
            busyId.value = doc.id;
            try {
                await api.delete(`/customers/${props.customerId}/documents/${doc.id}`);
                toast.add({ severity: 'success', summary: 'Belge silindi.', life: 2500 });
                await loadDocuments();
            } catch (e) {
                toast.add({ severity: 'error', summary: apiErrorMessage(e, 'Belge silinemedi.'), life: 4000 });
            } finally {
                busyId.value = null;
            }
        }
    });
}

watch([() => props.customerId, selectedTypeFilter], loadDocuments, { immediate: true });
</script>

<template>
    <div class="flex flex-col gap-3">
        <div class="flex flex-wrap items-center justify-between gap-3">
            <div class="flex items-center gap-2">
                <Select
                    v-model="selectedTypeFilter"
                    :options="filterOptions"
                    optionLabel="label"
                    optionValue="value"
                    placeholder="Tür filtrele"
                    class="w-48"
                />
            </div>
            <Button
                v-if="canEdit"
                type="button"
                label="Belge Yükle"
                icon="pi pi-upload"
                size="small"
                @click="openUploadDialog"
            />
        </div>

        <Message v-if="error" severity="error">{{ error }}</Message>

        <div v-if="loading && !documents.length" class="flex justify-center py-6">
            <ProgressSpinner style="width: 2.5rem; height: 2.5rem" aria-label="Yükleniyor" />
        </div>

        <p v-else-if="!documents.length" class="text-muted-color m-0 py-4">
            Bu cariye ait belge bulunmuyor. Fiyat listesi, teklif, sözleşme veya resmi evrak yükleyebilirsiniz.
        </p>

        <AppDataTable v-else table-key="customers.documents" :columns="documentColumns" :value="documents" default-density="small" stripedRows>
            <template #cell-documentType="{ data }">
                <Tag :value="typeMeta(data.documentType).label" :severity="typeMeta(data.documentType).severity" />
            </template>
            <template #cell-title="{ data }">
                <div class="font-medium">{{ data.title }}</div>
                <div class="text-xs text-muted-color">{{ data.originalFileName }} · {{ formatSize(data.sizeBytes) }}</div>
                <div v-if="data.description" class="text-xs text-muted-color mt-1">{{ data.description }}</div>
            </template>
            <template #cell-validUntil="{ data }">
                <template v-if="data.validUntil">
                    <div class="flex items-center gap-2">
                        <span>{{ data.validUntil }}</span>
                        <Tag v-if="isExpired(data.validUntil)" value="Süresi doldu" severity="danger" />
                    </div>
                </template>
                <span v-else class="text-muted-color">—</span>
            </template>
            <template #cell-createdAt="{ data }">
                <span class="text-sm text-muted-color">{{ formatDate(data.createdAt) }}</span>
            </template>
            <template #trailing-columns>
            <Column style="width: 9rem" :reorderableColumn="false">
                <template #body="{ data }">
                    <div class="flex items-center justify-end gap-1">
                        <Button
                            v-if="canPreview(data.contentType)"
                            type="button"
                            icon="pi pi-eye"
                            text
                            rounded
                            size="small"
                            v-tooltip.top="'Önizle'"
                            aria-label="Önizle"
                            :loading="busyId === data.id"
                            @click="openOrDownload(data, false)"
                        />
                        <Button
                            type="button"
                            icon="pi pi-download"
                            text
                            rounded
                            size="small"
                            v-tooltip.top="'İndir'"
                            aria-label="İndir"
                            :loading="busyId === data.id"
                            @click="openOrDownload(data, true)"
                        />
                        <Button
                            v-if="canEdit"
                            type="button"
                            icon="pi pi-trash"
                            severity="danger"
                            text
                            rounded
                            size="small"
                            v-tooltip.top="'Sil'"
                            aria-label="Belgeyi sil"
                            :loading="busyId === data.id"
                            @click="confirmDelete(data)"
                        />
                    </div>
                </template>
            </Column>
            </template>
        </AppDataTable>

        <Dialog v-model:visible="uploadVisible" modal header="Cari Belgesi Yükle" :style="{ width: '32rem' }">
            <div class="flex flex-col gap-3">
                <Message v-if="uploadError" severity="error">{{ uploadError }}</Message>

                <div class="flex flex-col gap-1">
                    <label for="cd-type" class="font-medium">Belge türü</label>
                    <Select
                        inputId="cd-type"
                        v-model="uploadForm.documentType"
                        :options="documentTypes"
                        optionLabel="label"
                        optionValue="value"
                        fluid
                    />
                </div>

                <div class="flex flex-col gap-1">
                    <label for="cd-file" class="font-medium">Dosya (PDF, Excel, Word, CSV, Görsel · maks. 20 MB)</label>
                    <input
                        id="cd-file"
                        ref="fileInput"
                        type="file"
                        accept=".pdf,.xlsx,.xls,.docx,.csv,.jpg,.jpeg,.png,.webp"
                        class="block w-full text-sm file:mr-3 file:py-2 file:px-3 file:rounded file:border-0 file:bg-primary file:text-primary-contrast"
                        @change="onFileChange"
                    />
                </div>

                <div class="flex flex-col gap-1">
                    <label for="cd-title" class="font-medium">Başlık</label>
                    <InputText id="cd-title" v-model="uploadForm.title" maxlength="200" placeholder="Örn: 2026 Toptan Fiyat Listesi" fluid />
                </div>

                <div class="flex flex-col gap-1">
                    <label for="cd-valid" class="font-medium">Geçerlilik tarihi (isteğe bağlı)</label>
                    <InputText id="cd-valid" v-model="uploadForm.validUntil" type="date" fluid />
                </div>

                <div class="flex flex-col gap-1">
                    <label for="cd-desc" class="font-medium">Açıklama (isteğe bağlı)</label>
                    <Textarea id="cd-desc" v-model="uploadForm.description" rows="2" maxlength="500" autoResize fluid />
                </div>
            </div>

            <template #footer>
                <Button type="button" label="Vazgeç" severity="secondary" text @click="uploadVisible = false" />
                <Button type="button" label="Yükle" icon="pi pi-upload" :loading="uploading" @click="submitUpload" />
            </template>
        </Dialog>
    </div>
</template>
