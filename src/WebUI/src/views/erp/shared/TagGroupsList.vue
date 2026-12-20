<script setup lang="ts">
import { computed, ref, onMounted } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { activeFilterOptions, fromUsageFlags, toUsageFlags, usageAreaOptions, usageLabel } from '@/lib/classification';

const toast = useToast();

const tagGroups = ref<any[]>([]);
const loading = ref(true);
const groupDialog = ref(false);
const tagDialog = ref(false);
const saving = ref(false);
const editingGroup = ref<any>(null);
const editingTag = ref<any>(null);
const selectedGroup = ref<any>(null);

const groupForm = ref({ name: '', usage: [] as number[], isActive: true });
const active = ref<string | null>('true');
const shown = computed(() => (active.value === null ? tagGroups.value : tagGroups.value.filter((g) => String(g.isActive) === active.value)));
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
    groupForm.value = { name: '', usage: [], isActive: true };
    groupDialog.value = true;
}

function openEditGroup(item: any) {
    editingGroup.value = item;
    groupForm.value = { name: item.name, usage: fromUsageFlags(item.usageArea), isActive: item.isActive };
    groupDialog.value = true;
}

async function saveGroup() {
    const name = groupForm.value.name.trim();
    if (!name) return;
    saving.value = true;
    try {
        const body = { name, usageArea: toUsageFlags(groupForm.value.usage), isActive: groupForm.value.isActive };
        if (editingGroup.value) {
            await api.put(`/shared/tag-groups/${editingGroup.value.id}`, body);
        } else {
            await api.post('/shared/tag-groups', body);
        }
        groupDialog.value = false;
        await fetch();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Etiket grubu kaydedilemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        saving.value = false;
    }
}

async function removeGroup(id: string) {
    try {
        await api.delete(`/shared/tag-groups/${id}`);
        await fetch();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Etiket grubu silinemedi', detail: apiErrorMessage(e), life: 6000 });
    }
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
    const name = tagForm.value.name.trim();
    if (!name) return;
    saving.value = true;
    try {
        const body = { name, color: tagForm.value.color };
        if (editingTag.value) {
            await api.put(`/shared/tags/${editingTag.value.id}`, body);
        } else {
            await api.post('/shared/tags', { ...body, tagGroupId: selectedGroup.value.id });
        }
        tagDialog.value = false;
        await fetch();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Etiket kaydedilemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        saving.value = false;
    }
}

async function removeTag(id: string) {
    try {
        await api.delete(`/shared/tags/${id}`);
        await fetch();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Etiket silinemedi', detail: apiErrorMessage(e), life: 6000 });
    }
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Etiket Grupları</h2>
            <div class="flex items-center gap-2">
                <SelectButton v-model="active" :options="activeFilterOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" />
                <Button label="Yeni Grup" icon="pi pi-plus" @click="openNewGroup" />
            </div>
        </div>

        <div v-if="loading" class="text-center py-8"><ProgressSpinner /></div>

        <div v-else class="flex flex-col gap-4">
            <div v-if="!shown.length" class="text-center text-muted-color py-6">Etiket grubu yok.</div>
            <div v-for="group in shown" :key="group.id" class="border rounded-lg p-4">
                <div class="flex justify-between items-center mb-3">
                    <div class="flex items-center gap-2">
                        <h3 class="text-lg font-semibold m-0">{{ group.name }}</h3>
                        <span class="text-xs text-muted-color">{{ usageLabel(group.usageArea) }}</span>
                        <Tag v-if="!group.isActive" value="Pasif" severity="secondary" />
                    </div>
                    <div class="flex gap-1">
                        <Button icon="pi pi-plus" label="Etiket" size="small" text @click="openNewTag(group)" />
                        <Button icon="pi pi-pencil" text rounded size="small" @click="openEditGroup(group)" />
                        <Button icon="pi pi-trash" text rounded size="small" severity="danger" @click="removeGroup(group.id)" />
                    </div>
                </div>
                <div class="flex flex-wrap gap-2">
                    <span v-for="tag in group.tags" :key="tag.id"
                        class="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-sm font-medium text-white cursor-pointer"
                        :style="{ backgroundColor: tag.color ?? '#6B7280' }"
                        title="Düzenlemek için tıklayın"
                        @click="openEditTag(group, tag)">
                        {{ tag.name }}
                        <i class="pi pi-pencil text-[10px] opacity-80" aria-hidden="true"></i>
                        <i class="pi pi-times text-xs" title="Sil" @click.stop="removeTag(tag.id)"></i>
                    </span>
                    <span v-if="!group.tags?.length" class="text-sm text-gray-400">Henüz etiket yok</span>
                </div>
            </div>
        </div>
    </div>

    <Dialog v-model:visible="groupDialog" :header="editingGroup ? 'Etiket Grubunu Düzenle' : 'Yeni Etiket Grubu'" modal style="width: 26rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="tag-group-name">Ad *</label>
                <InputText id="tag-group-name" v-model="groupForm.name" maxlength="100" />
            </div>
            <div class="flex flex-col gap-1">
                <span class="font-semibold">Kullanım Yeri</span>
                <div class="flex flex-wrap gap-4">
                    <div v-for="option in usageAreaOptions" :key="option.value" class="flex items-center gap-2">
                        <Checkbox v-model="groupForm.usage" :inputId="`tag-usage-${option.value}`" :value="option.value" />
                        <label :for="`tag-usage-${option.value}`">{{ option.label }}</label>
                    </div>
                </div>
                <small class="text-muted-color">Etiketler yalnızca işaretli yerlerde sunulur; hiçbiri işaretli değilse her yerde.</small>
            </div>
            <div class="flex items-center gap-2">
                <ToggleSwitch v-model="groupForm.isActive" inputId="tag-group-active" />
                <label for="tag-group-active">Aktif</label>
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text @click="groupDialog = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!groupForm.name.trim() || saving" @click="saveGroup" />
        </template>
    </Dialog>

    <Dialog v-model:visible="tagDialog" :header="editingTag ? 'Etiketi Düzenle' : `Etiket Ekle — ${selectedGroup?.name}`" modal style="width: 24rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="tag-name">Ad *</label>
                <InputText id="tag-name" v-model="tagForm.name" maxlength="100" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="tag-color">Renk</label>
                <InputText id="tag-color" v-model="tagForm.color" type="color" class="h-10 w-full" />
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text @click="tagDialog = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!tagForm.name.trim() || saving" @click="saveTag" />
        </template>
    </Dialog>
</template>
