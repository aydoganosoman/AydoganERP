<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const groups = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);

const form = ref({ name: '', description: '' });

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/groups');
        groups.value = Array.isArray(data) ? data : [];
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', description: '' };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, description: item.description ?? '' };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        if (editing.value) {
            await api.put(`/shared/groups/${editing.value.id}`, form.value);
        } else {
            await api.post('/shared/groups', form.value);
        }
        dialogVisible.value = false;
        await fetch();
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    await api.delete(`/shared/groups/${id}`);
    await fetch();
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Gruplar</h2>
            <Button label="Yeni Grup" icon="pi pi-plus" @click="openNew" />
        </div>

        <DataTable :value="groups" :loading="loading" paginator :rows="20" dataKey="id">
            <Column field="name" header="Ad" sortable />
            <Column field="description" header="Aciklama" />
            <Column style="width: 8rem">
                <template #body="{ data }">
                    <Button icon="pi pi-pencil" text rounded @click="openEdit(data)" />
                    <Button icon="pi pi-trash" text rounded severity="danger" @click="remove(data.id)" />
                </template>
            </Column>
        </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Grup Duzenle' : 'Yeni Grup'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ad *</label>
                <InputText v-model="form.name" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Aciklama</label>
                <InputText v-model="form.description" />
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
