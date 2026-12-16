<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const tagGroups = ref<any[]>([]);
const loading = ref(true);
const groupDialog = ref(false);
const tagDialog = ref(false);
const saving = ref(false);
const editingGroup = ref<any>(null);
const editingTag = ref<any>(null);
const selectedGroup = ref<any>(null);

const groupForm = ref({ name: '' });
const tagForm = ref({ name: '', color: '#3B82F6' });

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/tag-groups');
        tagGroups.value = Array.isArray(data) ? data : [];
    } finally {
        loading.value = false;
    }
}

function openNewGroup() {
    editingGroup.value = null;
    groupForm.value = { name: '' };
    groupDialog.value = true;
}

function openEditGroup(item: any) {
    editingGroup.value = item;
    groupForm.value = { name: item.name };
    groupDialog.value = true;
}

async function saveGroup() {
    saving.value = true;
    try {
        if (editingGroup.value) {
            await api.put(`/shared/tag-groups/${editingGroup.value.id}`, groupForm.value);
        } else {
            await api.post('/shared/tag-groups', groupForm.value);
        }
        groupDialog.value = false;
        await fetch();
    } finally {
        saving.value = false;
    }
}

async function removeGroup(id: string) {
    await api.delete(`/shared/tag-groups/${id}`);
    await fetch();
}

function openNewTag(group: any) {
    editingTag.value = null;
    selectedGroup.value = group;
    tagForm.value = { name: '', color: '#3B82F6' };
    tagDialog.value = true;
}

function openEditTag(group: any, tag: any) {
    editingTag.value = tag;
    selectedGroup.value = group;
    tagForm.value = { name: tag.name, color: tag.color ?? '#3B82F6' };
    tagDialog.value = true;
}

async function saveTag() {
    saving.value = true;
    try {
        if (editingTag.value) {
            await api.put(`/shared/tags/${editingTag.value.id}`, tagForm.value);
        } else {
            await api.post('/shared/tags', { ...tagForm.value, tagGroupId: selectedGroup.value.id });
        }
        tagDialog.value = false;
        await fetch();
    } finally {
        saving.value = false;
    }
}

async function removeTag(id: string) {
    await api.delete(`/shared/tags/${id}`);
    await fetch();
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Etiket Gruplari</h2>
            <Button label="Yeni Grup" icon="pi pi-plus" @click="openNewGroup" />
        </div>

        <div v-if="loading" class="text-center py-8"><ProgressSpinner /></div>

        <div v-else class="flex flex-col gap-4">
            <div v-for="group in tagGroups" :key="group.id" class="border rounded-lg p-4">
                <div class="flex justify-between items-center mb-3">
                    <h3 class="text-lg font-semibold">{{ group.name }}</h3>
                    <div class="flex gap-1">
                        <Button icon="pi pi-plus" label="Etiket" size="small" text @click="openNewTag(group)" />
                        <Button icon="pi pi-pencil" text rounded size="small" @click="openEditGroup(group)" />
                        <Button icon="pi pi-trash" text rounded size="small" severity="danger" @click="removeGroup(group.id)" />
                    </div>
                </div>
                <div class="flex flex-wrap gap-2">
                    <span v-for="tag in group.tags" :key="tag.id"
                        class="inline-flex items-center gap-1 px-3 py-1 rounded-full text-sm font-medium text-white cursor-pointer"
                        :style="{ backgroundColor: tag.color ?? '#6B7280' }"
                        @click="openEditTag(group, tag)">
                        {{ tag.name }}
                        <i class="pi pi-times text-xs" @click.stop="removeTag(tag.id)"></i>
                    </span>
                    <span v-if="!group.tags?.length" class="text-sm text-gray-400">Henuz etiket yok</span>
                </div>
            </div>
        </div>
    </div>

    <Dialog v-model:visible="groupDialog" :header="editingGroup ? 'Grup Duzenle' : 'Yeni Etiket Grubu'" modal style="width: 24rem">
        <div class="flex flex-col gap-1">
            <label class="font-semibold">Ad *</label>
            <InputText v-model="groupForm.name" />
        </div>
        <template #footer>
            <Button label="Iptal" text @click="groupDialog = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="saveGroup" />
        </template>
    </Dialog>

    <Dialog v-model:visible="tagDialog" :header="editingTag ? 'Etiket Duzenle' : `Etiket Ekle — ${selectedGroup?.name}`" modal style="width: 24rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ad *</label>
                <InputText v-model="tagForm.name" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Renk</label>
                <InputText v-model="tagForm.color" type="color" class="h-10 w-full" />
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="tagDialog = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="saveTag" />
        </template>
    </Dialog>
</template>
