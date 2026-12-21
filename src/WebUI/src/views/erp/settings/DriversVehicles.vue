<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { useAuthStore } from '@/stores/auth';
import { isValidTckn, listDrivers, listVehicles, normalizePlate, vehicleKinds, type Driver, type Vehicle, type VehicleKind } from '@/lib/transport';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const driverColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Ad Soyad', locked: true, format: (r) => `${r.firstName} ${r.lastName}` },
    { key: 'idNumber', defaultLabel: 'T.C. Kimlik No', field: 'idNumber' },
    { key: 'phone', defaultLabel: 'Telefon', field: 'phone' },
    { key: 'isActive', defaultLabel: 'Durum', width: '8rem', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

const vehicleColumns: AppTableColumn[] = [
    { key: 'plateNumber', defaultLabel: 'Plaka', locked: true, field: 'plateNumber' },
    { key: 'kind', defaultLabel: 'Tür', format: (r) => String(kindLabel(r.kind)) },
    { key: 'isActive', defaultLabel: 'Durum', width: '8rem', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

// The company's saved drivers and vehicles; a despatch picks from them to fill its transport fields.
const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const canCreate = computed(() => auth.hasPermission('finance.create'));
const canEdit = computed(() => auth.hasPermission('finance.update'));

const tab = ref('drivers');
const drivers = ref<Driver[]>([]);
const vehicles = ref<Vehicle[]>([]);
const loading = ref(true);

onMounted(load);

async function load() {
    loading.value = true;
    try {
        [drivers.value, vehicles.value] = await Promise.all([listDrivers(), listVehicles()]);
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Şoför ve araçlar yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

// --- Driver dialog ---
const driverDialog = ref(false);
const driverId = ref<string | null>(null);
const driverForm = ref({ firstName: '', lastName: '', idNumber: '', phone: '', isActive: true });
const driverError = ref('');
const saving = ref(false);
const tcknInvalid = computed(() => driverForm.value.idNumber.length > 0 && !isValidTckn(driverForm.value.idNumber.trim()));
const canSaveDriver = computed(() => !!driverForm.value.firstName.trim() && !!driverForm.value.lastName.trim() && isValidTckn(driverForm.value.idNumber.trim()));

function openDriver(d?: Driver) {
    driverId.value = d?.id ?? null;
    driverForm.value = d
        ? { firstName: d.firstName, lastName: d.lastName, idNumber: d.idNumber, phone: d.phone ?? '', isActive: d.isActive }
        : { firstName: '', lastName: '', idNumber: '', phone: '', isActive: true };
    driverError.value = '';
    driverDialog.value = true;
}

async function saveDriver() {
    if (!canSaveDriver.value) return;
    saving.value = true;
    driverError.value = '';
    const f = driverForm.value;
    const body = { firstName: f.firstName.trim(), lastName: f.lastName.trim(), idNumber: f.idNumber.trim(), phone: f.phone.trim() || null, isActive: f.isActive };
    try {
        if (driverId.value) await api.put(`/finance/drivers/${driverId.value}`, body);
        else await api.post('/finance/drivers', body);
        toast.add({ severity: 'success', summary: 'Şoför kaydedildi.', life: 3000 });
        driverDialog.value = false;
        await load();
    } catch (e) {
        driverError.value = apiErrorMessage(e, 'Şoför kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

// --- Vehicle dialog ---
const vehicleDialog = ref(false);
const vehicleId = ref<string | null>(null);
const vehicleForm = ref<{ plateNumber: string; kind: VehicleKind; isActive: boolean }>({ plateNumber: '', kind: 1, isActive: true });
const vehicleError = ref('');
const canSaveVehicle = computed(() => normalizePlate(vehicleForm.value.plateNumber).length > 0);

function openVehicle(v?: Vehicle) {
    vehicleId.value = v?.id ?? null;
    vehicleForm.value = v ? { plateNumber: v.plateNumber, kind: v.kind, isActive: v.isActive } : { plateNumber: '', kind: 1, isActive: true };
    vehicleError.value = '';
    vehicleDialog.value = true;
}

async function saveVehicle() {
    if (!canSaveVehicle.value) return;
    saving.value = true;
    vehicleError.value = '';
    const body = { plateNumber: normalizePlate(vehicleForm.value.plateNumber), kind: vehicleForm.value.kind, isActive: vehicleForm.value.isActive };
    try {
        if (vehicleId.value) await api.put(`/finance/vehicles/${vehicleId.value}`, body);
        else await api.post('/finance/vehicles', body);
        toast.add({ severity: 'success', summary: 'Araç kaydedildi.', life: 3000 });
        vehicleDialog.value = false;
        await load();
    } catch (e) {
        vehicleError.value = apiErrorMessage(e, 'Araç kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function remove(kind: 'drivers' | 'vehicles', id: string, label: string) {
    confirm.require({
        header: kind === 'drivers' ? 'Şoförü sil' : 'Aracı sil',
        message: `${label} silinsin mi? Kesilmiş irsaliyeler etkilenmez.`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Sil', severity: 'danger' },
        accept: async () => {
            try {
                await api.delete(`/finance/${kind}/${id}`);
                toast.add({ severity: 'success', summary: 'Silindi.', life: 3000 });
                await load();
            } catch (e) {
                toast.add({ severity: 'error', summary: 'Silinemedi', detail: apiErrorMessage(e), life: 6000 });
            }
        }
    });
}

const kindLabel = (kind: number) => vehicleKinds.find((k) => k.value === kind)?.label ?? kind;
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold m-0">Şoför ve Araçlar</h2>
                <span class="text-sm text-muted-color">İrsaliyede seçildiğinde şoför ve plaka alanlarını doldurur.</span>
            </div>
            <Button v-if="canCreate && tab === 'drivers'" label="Yeni Şoför" icon="pi pi-plus" @click="openDriver()" />
            <Button v-if="canCreate && tab === 'vehicles'" label="Yeni Araç" icon="pi pi-plus" @click="openVehicle()" />
        </div>

        <Tabs v-model:value="tab">
            <TabList>
                <Tab value="drivers">Şoförler ({{ drivers.length }})</Tab>
                <Tab value="vehicles">Araç ve Dorseler ({{ vehicles.length }})</Tab>
            </TabList>
            <TabPanels>
                <TabPanel value="drivers">
                    <AppDataTable table-key="settings.drivers" :columns="driverColumns" :value="drivers" :loading="loading" dataKey="id" default-density="small">
                        <template #empty><div class="text-center text-muted-color py-6">Kayıtlı şoför yok.</div></template>
                        <template #cell-isActive="{ data }"><Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" /></template>
                        <template #trailing-columns>
                            <Column v-if="canEdit" style="width: 7rem" :reorderableColumn="false">
                                <template #body="{ data }">
                                    <Button icon="pi pi-pencil" text rounded aria-label="Düzenle" @click="openDriver(data)" />
                                    <Button icon="pi pi-trash" text rounded severity="danger" aria-label="Sil" @click="remove('drivers', data.id, `${data.firstName} ${data.lastName}`)" />
                                </template>
                            </Column>
                        </template>
                    </AppDataTable>
                </TabPanel>
                <TabPanel value="vehicles">
                    <AppDataTable table-key="settings.vehicles" :columns="vehicleColumns" :value="vehicles" :loading="loading" dataKey="id" default-density="small">
                        <template #empty><div class="text-center text-muted-color py-6">Kayıtlı araç yok.</div></template>
                        <template #cell-isActive="{ data }"><Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" /></template>
                        <template #trailing-columns>
                            <Column v-if="canEdit" style="width: 7rem" :reorderableColumn="false">
                                <template #body="{ data }">
                                    <Button icon="pi pi-pencil" text rounded aria-label="Düzenle" @click="openVehicle(data)" />
                                    <Button icon="pi pi-trash" text rounded severity="danger" aria-label="Sil" @click="remove('vehicles', data.id, data.plateNumber)" />
                                </template>
                            </Column>
                        </template>
                    </AppDataTable>
                </TabPanel>
            </TabPanels>
        </Tabs>

        <Dialog v-model:visible="driverDialog" :header="driverId ? 'Şoförü Düzenle' : 'Yeni Şoför'" modal :style="{ width: '32rem' }">
            <div class="grid grid-cols-2 gap-4">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="d-first">Ad</label>
                    <InputText id="d-first" v-model="driverForm.firstName" maxlength="100" class="field-required" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="d-last">Soyad</label>
                    <InputText id="d-last" v-model="driverForm.lastName" maxlength="100" class="field-required" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="d-id">T.C. Kimlik No</label>
                    <InputText id="d-id" v-model="driverForm.idNumber" maxlength="11" inputmode="numeric" class="field-required" :invalid="tcknInvalid" />
                    <small v-if="tcknInvalid" class="text-red-500">Geçerli bir T.C. kimlik numarası girin.</small>
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="d-phone">Telefon</label>
                    <InputText id="d-phone" v-model="driverForm.phone" maxlength="50" />
                </div>
                <div class="flex items-center gap-2 col-span-2">
                    <ToggleSwitch v-model="driverForm.isActive" inputId="d-active" />
                    <label for="d-active">Aktif (irsaliyede listelenir)</label>
                </div>
            </div>
            <Message v-if="driverError" severity="error" class="mt-4">{{ driverError }}</Message>
            <template #footer>
                <Button label="Vazgeç" text severity="secondary" @click="driverDialog = false" />
                <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!canSaveDriver" @click="saveDriver" />
            </template>
        </Dialog>

        <Dialog v-model:visible="vehicleDialog" :header="vehicleId ? 'Aracı Düzenle' : 'Yeni Araç'" modal :style="{ width: '28rem' }">
            <div class="flex flex-col gap-4">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold" for="v-plate">Plaka</label>
                    <InputText id="v-plate" v-model="vehicleForm.plateNumber" maxlength="24" class="field-required" placeholder="34ABC123"
                        @blur="vehicleForm.plateNumber = normalizePlate(vehicleForm.plateNumber)" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Tür</label>
                    <SelectButton v-model="vehicleForm.kind" :options="vehicleKinds" optionLabel="label" optionValue="value" :allowEmpty="false" />
                </div>
                <div class="flex items-center gap-2">
                    <ToggleSwitch v-model="vehicleForm.isActive" inputId="v-active" />
                    <label for="v-active">Aktif (irsaliyede listelenir)</label>
                </div>
            </div>
            <Message v-if="vehicleError" severity="error" class="mt-4">{{ vehicleError }}</Message>
            <template #footer>
                <Button label="Vazgeç" text severity="secondary" @click="vehicleDialog = false" />
                <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!canSaveVehicle" @click="saveVehicle" />
            </template>
        </Dialog>
    </div>
</template>
