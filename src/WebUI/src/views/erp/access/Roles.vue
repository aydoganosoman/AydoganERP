<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import { accessApi, groupPermissions, permissionLabel, TENANT_ADMIN, type Permission, type Role } from '@/lib/access';
import { apiErrorMessage } from '@/lib/errors';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const roleColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Rol', locked: true, field: 'name' },
    { key: 'permissions', defaultLabel: 'İzinler', filterable: false }
];

const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const canManage = computed(() => auth.hasPermission('role.manage'));

const roles = ref<Role[]>([]);
const permissions = ref<Permission[]>([]);
const loading = ref(true);
const groups = computed(() => groupPermissions(permissions.value));

onMounted(load);

async function load() {
    loading.value = true;
    try {
        [roles.value, permissions.value] = await Promise.all([accessApi.roles(), accessApi.permissions()]);
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Roller yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

const isLocked = (role: Role) => role.name === TENANT_ADMIN;

const visible = ref(false);
const editing = ref<Role | null>(null);
const name = ref('');
const selected = ref<string[]>([]);
const error = ref('');
const saving = ref(false);
const readOnly = computed(() => !canManage.value || (editing.value !== null && isLocked(editing.value)));

function openNew() {
    editing.value = null;
    name.value = '';
    selected.value = [];
    error.value = '';
    visible.value = true;
}

function openEdit(role: Role) {
    editing.value = role;
    name.value = role.name;
    selected.value = [...role.permissions];
    error.value = '';
    visible.value = true;
}

function groupState(codes: string[]) {
    const count = codes.filter((c) => selected.value.includes(c)).length;
    return count === 0 ? false : count === codes.length ? true : null;
}

function toggleGroup(codes: string[]) {
    selected.value = groupState(codes) === true ? selected.value.filter((c) => !codes.includes(c)) : [...new Set([...selected.value, ...codes])];
}

async function save() {
    if (!name.value.trim() || !selected.value.length) return;
    saving.value = true;
    error.value = '';
    try {
        if (editing.value) {
            await accessApi.updateRole(editing.value.id, name.value.trim(), selected.value);
        } else {
            await accessApi.createRole(name.value.trim(), selected.value);
        }
        toast.add({ severity: 'success', summary: `${name.value.trim()} rolü kaydedildi.`, life: 3000 });
        visible.value = false;
        await load();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Rol kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function remove(role: Role) {
    confirm.require({
        header: 'Rolü sil',
        message: `${role.name} rolü silinsin mi?`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Sil', severity: 'danger' },
        accept: async () => {
            try {
                await accessApi.deleteRole(role.id);
                toast.add({ severity: 'success', summary: `${role.name} rolü silindi.`, life: 3000 });
                await load();
            } catch (e) {
                toast.add({ severity: 'error', summary: 'Rol silinemedi', detail: apiErrorMessage(e), life: 6000 });
            }
        }
    });
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold m-0">Roller</h2>
                <p class="text-muted-color m-0 mt-1">Bir rol, kullanıcılara topluca verilen izinlerdir. TenantAdmin rolü tüm izinlere sahiptir ve değiştirilemez.</p>
            </div>
            <Button v-if="canManage" label="Yeni Rol" icon="pi pi-plus" @click="openNew" />
        </div>

        <AppDataTable table-key="access.roles" :columns="roleColumns" :value="roles" :loading="loading" dataKey="id" rowHover class="cursor-pointer" @row-click="(e) => openEdit(e.data)">
            <template #empty><div class="text-center text-muted-color py-6">Rol yok.</div></template>
            <template #cell-name="{ data }">
                <span class="font-medium">{{ data.name }}</span>
                <Tag v-if="isLocked(data)" value="Sistem" severity="secondary" class="ml-2" />
            </template>
            <template #cell-permissions="{ data }">{{ data.permissions.length }} / {{ permissions.length }}</template>
            <template #trailing-columns>
                <Column v-if="canManage" style="width: 7rem" bodyClass="text-right" :reorderableColumn="false">
                    <template #body="{ data }">
                        <Button v-if="!isLocked(data)" icon="pi pi-trash" text rounded severity="danger" aria-label="Sil" @click.stop="remove(data)" />
                    </template>
                </Column>
            </template>
        </AppDataTable>

        <Dialog v-model:visible="visible" :header="editing ? editing.name : 'Yeni Rol'" modal :style="{ width: '48rem' }" :breakpoints="{ '768px': '95vw' }">
            <form class="flex flex-col gap-4" @submit.prevent="save">
                <Message v-if="error" severity="error">{{ error }}</Message>
                <Message v-if="editing && isLocked(editing)" severity="info">TenantAdmin rolü değiştirilemez.</Message>
                <div class="flex flex-col gap-2">
                    <label for="role-name" class="font-medium">Rol adı</label>
                    <InputText id="role-name" v-model="name" maxlength="100" :disabled="readOnly" autofocus />
                </div>
                <div class="flex flex-col gap-4 max-h-[50vh] overflow-auto pr-1">
                    <section v-for="g in groups" :key="g.key">
                        <div class="flex items-center gap-2 mb-2">
                            <Checkbox :modelValue="groupState(g.items.map((p) => p.code)) === true" :indeterminate="groupState(g.items.map((p) => p.code)) === null"
                                binary :inputId="`grp-${g.key}`" :disabled="readOnly" @update:modelValue="toggleGroup(g.items.map((p) => p.code))" />
                            <label :for="`grp-${g.key}`" class="font-semibold">{{ g.label }}</label>
                        </div>
                        <div class="grid grid-cols-1 sm:grid-cols-2 gap-2 pl-6">
                            <div v-for="p in g.items" :key="p.code" class="flex items-center gap-2">
                                <Checkbox v-model="selected" :value="p.code" :inputId="`perm-${p.code}`" :disabled="readOnly" />
                                <label :for="`perm-${p.code}`">{{ permissionLabel(p.code, p.description) }}</label>
                            </div>
                        </div>
                    </section>
                </div>
                <div class="flex justify-between items-center gap-2">
                    <small class="text-muted-color">{{ selected.length }} izin seçili</small>
                    <div class="flex gap-2">
                        <Button :label="readOnly ? 'Kapat' : 'Vazgeç'" severity="secondary" outlined type="button" @click="visible = false" />
                        <Button v-if="!readOnly" label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!name.trim() || !selected.length" />
                    </div>
                </div>
            </form>
        </Dialog>
    </div>
</template>
