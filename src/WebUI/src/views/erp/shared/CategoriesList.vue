<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const categories = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);

const form = ref({ name: '', description: '', parentId: null as string | null });

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/categories');
        categories.value = Array.isArray(data) ? data : [];
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', description: '', parentId: null };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, description: item.description ?? '', parentId: item.parentId ?? null };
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
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    await api.delete(`/shared/categories/${id}`);
    await fetch();
}

function parentName(id: string | null) {
    if (!id) return '-';
    return categories.value.find(c => c.id === id)?.name ?? '-';
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Kategoriler</h2>
            <Button label="Yeni Kategori" icon="pi pi-plus" @click="openNew" />
        </div>

        <DataTable :value="categories" :loading="loading" paginator :rows="20" dataKey="id">
            <Column field="name" header="Ad" sortable />
            <Column field="description" header="Aciklama" />
            <Column header="Ust Kategori">
                <template #body="{ data }">{{ parentName(data.parentId) }}</template>
            </Column>
            <Column style="width: 8rem">
                <template #body="{ data }">
                    <Button icon="pi pi-pencil" text rounded @click="openEdit(data)" />
                    <Button icon="pi pi-trash" text rounded severity="danger" @click="remove(data.id)" />
                </template>
            </Column>
        </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Kategori Duzenle' : 'Yeni Kategori'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ad *</label>
                <InputText v-model="form.name" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Aciklama</label>
                <InputText v-model="form.description" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ust Kategori</label>
                <Select v-model="form.parentId" :options="categories.filter(c => !editing || c.id !== editing.id)"
                    optionLabel="name" optionValue="id" placeholder="Yok" showClear />
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
