<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const folders = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);

const form = ref({ name: '', parentId: null as string | null });

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/folders');
        folders.value = Array.isArray(data) ? data : [];
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', parentId: null };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, parentId: item.parentId ?? null };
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
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    await api.delete(`/shared/folders/${id}`);
    await fetch();
}

function parentName(id: string | null) {
    if (!id) return '-';
    return folders.value.find(f => f.id === id)?.name ?? '-';
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Klasorler</h2>
            <Button label="Yeni Klasor" icon="pi pi-plus" @click="openNew" />
        </div>

        <DataTable :value="folders" :loading="loading" paginator :rows="20" dataKey="id">
            <Column field="name" header="Ad" sortable />
            <Column header="Ust Klasor">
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

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Klasor Duzenle' : 'Yeni Klasor'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ad *</label>
                <InputText v-model="form.name" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ust Klasor</label>
                <Select v-model="form.parentId" :options="folders.filter(f => !editing || f.id !== editing.id)"
                    optionLabel="name" optionValue="id" placeholder="Yok" showClear />
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
