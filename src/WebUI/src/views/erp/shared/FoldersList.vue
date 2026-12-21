<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';
import { activeFilterOptions } from '@/lib/classification';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const folderColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Ad', locked: true, field: 'name', sortable: true },
    { key: 'parentId', defaultLabel: 'Üst Klasör', format: (r) => parentName(r.parentId) },
    { key: 'isActive', defaultLabel: 'Durum', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

const toast = useToast();
const folders = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);
const active = ref<string | null>('true');

const form = ref({ name: '', parentId: null as string | null, isActive: true });
const shown = computed(() => (active.value === null ? folders.value : folders.value.filter((f) => String(f.isActive) === active.value)));

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/folders');
        folders.value = Array.isArray(data) ? data : [];
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Klasörler okunamadı', detail: errorMessage(error), life: 5000 });
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', parentId: null, isActive: true };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, parentId: item.parentId ?? null, isActive: item.isActive };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        if (editing.value) {
            await api.put(`/shared/folders/${editing.value.id}`, form.value);
        } else {
            await api.post('/shared/folders', form.value);
        }
        dialogVisible.value = false;
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Klasör kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    try {
        await api.delete(`/shared/folders/${id}`);
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Klasör silinemedi', detail: errorMessage(error), life: 6000 });
    }
}

const parentName = (id: string | null) => (id ? (folders.value.find((f) => f.id === id)?.name ?? '-') : '-');
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">Klasörler</h2>
            <div class="flex items-center gap-2">
                <SelectButton v-model="active" :options="activeFilterOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" />
                <Button label="Yeni Klasör" icon="pi pi-plus" @click="openNew" />
            </div>
        </div>

        <AppDataTable table-key="shared.folders" :columns="folderColumns" :value="shown" :loading="loading" paginator :rows="20" dataKey="id">
            <template #empty><div class="text-center text-muted-color py-6">Klasör yok.</div></template>
            <template #cell-isActive="{ data }">
                <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
            </template>
            <template #trailing-columns>
                <Column style="width: 8rem" :reorderableColumn="false">
                    <template #body="{ data }">
                        <Button icon="pi pi-pencil" text rounded aria-label="Düzenle" @click="openEdit(data)" />
                        <Button icon="pi pi-trash" text rounded severity="danger" aria-label="Sil" @click="remove(data.id)" />
                    </template>
                </Column>
            </template>
        </AppDataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Klasörü Düzenle' : 'Yeni Klasör'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="folder-name">Ad *</label>
                <InputText id="folder-name" v-model="form.name" maxlength="200" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="folder-parent">Üst Klasör</label>
                <Select inputId="folder-parent" v-model="form.parentId" :options="folders.filter((f) => !editing || f.id !== editing.id)" optionLabel="name"
                    optionValue="id" placeholder="Yok" showClear filter />
            </div>
            <div class="flex items-center gap-2">
                <ToggleSwitch v-model="form.isActive" inputId="folder-active" />
                <label for="folder-active">Aktif</label>
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!form.name.trim()" @click="save" />
        </template>
    </Dialog>
</template>
