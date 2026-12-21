<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';
import { activeFilterOptions, usageLabel } from '@/lib/classification';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const categoryColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Ad', locked: true, field: 'name', sortable: true },
    { key: 'description', defaultLabel: 'Açıklama', field: 'description' },
    { key: 'parentId', defaultLabel: 'Üst Kategori', format: (r) => parentName(r.parentId) },
    { key: 'groupId', defaultLabel: 'Grup / Kullanım Yeri', filterValue: (r) => groupOf(r.groupId)?.name ?? 'Her yerde' },
    { key: 'isActive', defaultLabel: 'Durum', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

// Categories form a tree; a category's group decides where it is offered (cari, stok, belge).
const toast = useToast();
const categories = ref<any[]>([]);
const groups = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);
const active = ref<string | null>('true');

const form = ref({ name: '', description: '', parentId: null as string | null, groupId: null as string | null, isActive: true });
const shown = computed(() => (active.value === null ? categories.value : categories.value.filter((c) => String(c.isActive) === active.value)));
const groupOptions = computed(() => groups.value.map((g) => ({ label: `${g.name} (${usageLabel(g.usageArea)})`, value: g.id })));

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const [c, g] = await Promise.all([api.get('/shared/categories'), api.get('/shared/groups').catch(() => ({ data: [] }))]);
        categories.value = Array.isArray(c.data) ? c.data : [];
        groups.value = Array.isArray(g.data) ? g.data : [];
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kategoriler okunamadı', detail: errorMessage(error), life: 5000 });
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', description: '', parentId: null, groupId: null, isActive: true };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, description: item.description ?? '', parentId: item.parentId ?? null, groupId: item.groupId ?? null, isActive: item.isActive };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        if (editing.value) {
            await api.put(`/shared/categories/${editing.value.id}`, form.value);
        } else {
            await api.post('/shared/categories', form.value);
        }
        dialogVisible.value = false;
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kategori kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    try {
        await api.delete(`/shared/categories/${id}`);
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kategori silinemedi', detail: errorMessage(error), life: 6000 });
    }
}

const parentName = (id: string | null) => (id ? (categories.value.find((c) => c.id === id)?.name ?? '-') : '-');
const groupOf = (id: string | null) => (id ? groups.value.find((g) => g.id === id) : null);
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">Kategoriler</h2>
            <div class="flex items-center gap-2">
                <SelectButton v-model="active" :options="activeFilterOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" />
                <Button label="Yeni Kategori" icon="pi pi-plus" @click="openNew" />
            </div>
        </div>

        <AppDataTable table-key="shared.categories" :columns="categoryColumns" :value="shown" :loading="loading" paginator :rows="20" dataKey="id">
            <template #empty><div class="text-center text-muted-color py-6">Kategori yok.</div></template>
            <template #cell-groupId="{ data }">
                <template v-if="groupOf(data.groupId)">
                    <div>{{ groupOf(data.groupId).name }}</div>
                    <div class="text-xs text-muted-color">{{ usageLabel(groupOf(data.groupId).usageArea) }}</div>
                </template>
                <span v-else class="text-muted-color">Her yerde</span>
            </template>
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

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Kategoriyi Düzenle' : 'Yeni Kategori'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="category-name">Ad *</label>
                <InputText id="category-name" v-model="form.name" maxlength="150" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="category-description">Açıklama</label>
                <InputText id="category-description" v-model="form.description" maxlength="500" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="category-parent">Üst Kategori</label>
                <Select inputId="category-parent" v-model="form.parentId" :options="categories.filter((c) => !editing || c.id !== editing.id)"
                    optionLabel="name" optionValue="id" placeholder="Yok" showClear filter />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="category-group">Grup</label>
                <Select inputId="category-group" v-model="form.groupId" :options="groupOptions" optionLabel="label" optionValue="value"
                    placeholder="Grupsuz (her yerde)" showClear filter />
                <small class="text-muted-color">Kategori, grubunun kullanım yerlerinde sunulur.</small>
            </div>
            <div class="flex items-center gap-2">
                <ToggleSwitch v-model="form.isActive" inputId="category-active" />
                <label for="category-active">Aktif</label>
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!form.name.trim()" @click="save" />
        </template>
    </Dialog>
</template>
