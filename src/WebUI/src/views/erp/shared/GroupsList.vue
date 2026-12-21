<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';
import { activeFilterOptions, fromUsageFlags, toUsageFlags, usageAreaOptions, usageLabel } from '@/lib/classification';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const groupColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Ad', locked: true, field: 'name', sortable: true },
    { key: 'description', defaultLabel: 'Açıklama', field: 'description' },
    { key: 'usageArea', defaultLabel: 'Kullanım Yeri', filterValue: (r) => usageLabel(r.usageArea) },
    { key: 'isActive', defaultLabel: 'Durum', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

// Groups decide where their categories are offered (kullanım yeri); an unmarked group is offered everywhere.
const toast = useToast();
const groups = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editing = ref<any>(null);
const active = ref<string | null>('true');

const form = ref({ name: '', description: '', usage: [] as number[], isActive: true });
const shown = computed(() => (active.value === null ? groups.value : groups.value.filter((g) => String(g.isActive) === active.value)));

onMounted(fetch);

async function fetch() {
    loading.value = true;
    try {
        const { data } = await api.get('/shared/groups');
        groups.value = Array.isArray(data) ? data : [];
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Gruplar okunamadı', detail: errorMessage(error), life: 5000 });
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editing.value = null;
    form.value = { name: '', description: '', usage: [], isActive: true };
    dialogVisible.value = true;
}

function openEdit(item: any) {
    editing.value = item;
    form.value = { name: item.name, description: item.description ?? '', usage: fromUsageFlags(item.usageArea), isActive: item.isActive };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    const body = { name: form.value.name, description: form.value.description, usageArea: toUsageFlags(form.value.usage), isActive: form.value.isActive };
    try {
        if (editing.value) {
            await api.put(`/shared/groups/${editing.value.id}`, body);
        } else {
            await api.post('/shared/groups', body);
        }
        dialogVisible.value = false;
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Grup kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}

async function remove(id: string) {
    try {
        await api.delete(`/shared/groups/${id}`);
        await fetch();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Grup silinemedi', detail: errorMessage(error), life: 6000 });
    }
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">Gruplar</h2>
            <div class="flex items-center gap-2">
                <SelectButton v-model="active" :options="activeFilterOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" />
                <Button label="Yeni Grup" icon="pi pi-plus" @click="openNew" />
            </div>
        </div>

        <AppDataTable table-key="shared.groups" :columns="groupColumns" :value="shown" :loading="loading" paginator :rows="20" dataKey="id">
            <template #empty><div class="text-center text-muted-color py-6">Grup yok.</div></template>
            <template #cell-usageArea="{ data }">
                <span :class="{ 'text-muted-color': !data.usageArea }">{{ usageLabel(data.usageArea) }}</span>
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

    <Dialog v-model:visible="dialogVisible" :header="editing ? 'Grubu Düzenle' : 'Yeni Grup'" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="group-name">Ad *</label>
                <InputText id="group-name" v-model="form.name" maxlength="150" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="group-description">Açıklama</label>
                <InputText id="group-description" v-model="form.description" maxlength="500" />
            </div>
            <div class="flex flex-col gap-1">
                <span class="font-semibold">Kullanım Yeri</span>
                <div class="flex flex-wrap gap-4">
                    <div v-for="option in usageAreaOptions" :key="option.value" class="flex items-center gap-2">
                        <Checkbox v-model="form.usage" :inputId="`usage-${option.value}`" :value="option.value" />
                        <label :for="`usage-${option.value}`">{{ option.label }}</label>
                    </div>
                </div>
                <small class="text-muted-color">Grubun kategorileri yalnızca işaretli yerlerde sunulur; hiçbiri işaretli değilse her yerde.</small>
            </div>
            <div class="flex items-center gap-2">
                <ToggleSwitch v-model="form.isActive" inputId="group-active" />
                <label for="group-active">Aktif</label>
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!form.name.trim()" @click="save" />
        </template>
    </Dialog>
</template>
