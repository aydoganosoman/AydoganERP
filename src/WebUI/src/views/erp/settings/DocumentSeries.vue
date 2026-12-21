<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const seriesColumns: AppTableColumn[] = [
    { key: 'prefix', defaultLabel: 'Önek', locked: true, field: 'prefix' },
    { key: 'next', defaultLabel: `Sıradaki numara (${new Date().getFullYear()})` },
    { key: 'isActive', defaultLabel: 'Durum' },
    { key: 'isUsed', defaultLabel: 'Kullanım', format: (r) => (r.isUsed ? 'Numara verdi' : 'Henüz kullanılmadı') }
];

interface Series {
    id: string;
    documentType: number;
    prefix: string;
    isDefault: boolean;
    isActive: boolean;
    isUsed: boolean;
    years: { year: number; nextNumber: number }[];
}

const documentTypes = [
    { value: 0, label: 'E-Fatura' },
    { value: 1, label: 'E-Arşiv' },
    { value: 2, label: 'E-İrsaliye' },
    { value: 3, label: 'E-Müstahsil' },
    { value: 4, label: 'E-Serbest Meslek' }
];

const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const canEdit = computed(() => auth.hasPermission('company.update'));

const series = ref<Series[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const error = ref('');
const editing = ref<Series | null>(null);
const form = ref({ documentType: 0, prefix: '', isDefault: false, isActive: true });

// One table per document type reads better than a flat list.
const groups = computed(() =>
    documentTypes.map((t) => ({ ...t, items: series.value.filter((s) => s.documentType === t.value).sort((a, b) => a.prefix.localeCompare(b.prefix)) }))
);

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get<Series[]>('/company-settings/document-series');
        series.value = data;
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Belge serileri yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

function openNew(documentType = 0) {
    editing.value = null;
    form.value = { documentType, prefix: '', isDefault: !series.value.some((s) => s.documentType === documentType && s.isDefault), isActive: true };
    error.value = '';
    dialogVisible.value = true;
}

// The type can be changed while the dialog is open; the first series of a type is its default.
watch(
    () => form.value.documentType,
    (type) => {
        if (editing.value) return;
        form.value.isDefault = !series.value.some((s) => s.documentType === type && s.isDefault);
    }
);

function openEdit(s: Series) {
    editing.value = s;
    form.value = { documentType: s.documentType, prefix: s.prefix, isDefault: s.isDefault, isActive: s.isActive };
    error.value = '';
    dialogVisible.value = true;
}

const thisYear = new Date().getFullYear();
const numberOf = (prefix: string, year: number, next: number) => `${prefix}${year}${String(next).padStart(9, '0')}`;
const nextOf = (s: Series, year: number) => s.years.find((y) => y.year === year)?.nextNumber ?? 1;

const numbering = ref<Series | null>(null);
const numberForm = ref<{ year: number | null; next: number | null }>({ year: thisYear, next: 1 });
const numberError = ref('');
const savingNumber = ref(false);
const numberValid = computed(() => (numberForm.value.year ?? 0) >= 2000 && (numberForm.value.next ?? 0) >= 1);

function openNumber(s: Series) {
    numbering.value = s;
    numberForm.value = { year: thisYear, next: nextOf(s, thisYear) };
    numberError.value = '';
}

function onYearChanged() {
    if (numbering.value && numberForm.value.year) numberForm.value.next = nextOf(numbering.value, numberForm.value.year);
}

async function saveNumber() {
    const s = numbering.value;
    const { year, next } = numberForm.value;
    if (!s || !numberValid.value) return;
    savingNumber.value = true;
    numberError.value = '';
    try {
        await api.put(`/company-settings/document-series/${s.id}/next-number`, { year, nextNumber: next });
        toast.add({ severity: 'success', summary: `Sıradaki numara: ${numberOf(s.prefix, year!, next!)}`, life: 4000 });
        numbering.value = null;
        await load();
    } catch (e) {
        numberError.value = apiErrorMessage(e, 'Numara kaydedilemedi.');
    } finally {
        savingNumber.value = false;
    }
}

const prefixValid = computed(() => /^[A-Za-z0-9]{3}$/.test(form.value.prefix));

async function save() {
    if (!prefixValid.value) return;
    saving.value = true;
    error.value = '';
    const prefix = form.value.prefix.toUpperCase();
    try {
        if (editing.value) {
            await api.put(`/company-settings/document-series/${editing.value.id}`, {
                prefix,
                isDefault: form.value.isActive && form.value.isDefault,
                isActive: form.value.isActive
            });
        } else {
            await api.post('/company-settings/document-series', { documentType: form.value.documentType, prefix, isDefault: form.value.isDefault });
        }
        toast.add({ severity: 'success', summary: `${prefix} serisi kaydedildi.`, life: 3000 });
        dialogVisible.value = false;
        await load();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Seri kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function remove(s: Series) {
    confirm.require({
        header: 'Seriyi sil',
        message: `${s.prefix} serisi silinsin mi?`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Sil', severity: 'danger' },
        accept: async () => {
            try {
                await api.delete(`/company-settings/document-series/${s.id}`);
                toast.add({ severity: 'success', summary: `${s.prefix} serisi silindi.`, life: 3000 });
                await load();
            } catch (e) {
                toast.add({ severity: 'error', summary: 'Silinemedi', detail: apiErrorMessage(e), life: 6000 });
            }
        }
    });
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold m-0">Belge Serileri</h2>
                <p class="text-muted-color m-0 mt-1">E-belge numaraları seri önekiyle başlar: örneğin ABC2026000000001. Her belge türünün bir varsayılan serisi olur.</p>
            </div>
            <Button v-if="canEdit" label="Yeni Seri" icon="pi pi-plus" @click="openNew()" />
        </div>

        <div v-if="loading" class="flex justify-center py-8"><ProgressSpinner style="width: 2.5rem; height: 2.5rem" aria-label="Yükleniyor" /></div>

        <div v-else class="flex flex-col gap-6">
            <section v-for="group in groups" :key="group.value">
                <div class="flex justify-between items-center mb-2">
                    <h3 class="text-lg font-semibold m-0">{{ group.label }}</h3>
                    <Button v-if="canEdit" label="Seri ekle" icon="pi pi-plus" text size="small" @click="openNew(group.value)" />
                </div>
                <AppDataTable table-key="settings.document-series" :columns="seriesColumns" :value="group.items" dataKey="id" default-density="small" :enable-quick-filter="false">
                    <template #empty><div class="text-muted-color py-2">Bu tür için seri yok.</div></template>
                    <template #cell-prefix="{ data }">
                        <span class="font-mono font-medium">{{ data.prefix }}</span>
                        <Tag v-if="data.isDefault" value="Varsayılan" severity="info" class="ml-2" />
                    </template>
                    <template #cell-next="{ data }">
                        <span class="font-mono">{{ numberOf(data.prefix, thisYear, nextOf(data, thisYear)) }}</span>
                    </template>
                    <template #cell-isActive="{ data }">
                        <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
                    </template>
                    <template #trailing-columns>
                        <Column v-if="canEdit" style="width: 10rem" bodyClass="text-right" :reorderableColumn="false">
                            <template #body="{ data }">
                                <Button v-tooltip.left="'Sıradaki numarayı ayarla'" icon="pi pi-hashtag" text rounded aria-label="Sıradaki numarayı ayarla"
                                    @click="openNumber(data)" />
                                <Button icon="pi pi-pencil" text rounded aria-label="Düzenle" @click="openEdit(data)" />
                                <Button v-tooltip.left="data.isUsed ? 'Numara vermiş seri silinemez; pasif yapabilirsiniz.' : undefined" icon="pi pi-trash" text rounded
                                    severity="danger" aria-label="Sil" :disabled="data.isUsed" @click="remove(data)" />
                            </template>
                        </Column>
                    </template>
                </AppDataTable>
            </section>
        </div>

        <Dialog v-model:visible="dialogVisible" :header="editing ? 'Seriyi Düzenle' : 'Yeni Seri'" modal :style="{ width: '28rem' }" :breakpoints="{ '640px': '95vw' }">
            <form class="flex flex-col gap-4" @submit.prevent="save">
                <Message v-if="error" severity="error">{{ error }}</Message>
                <div class="flex flex-col gap-2">
                    <label for="ds-type" class="font-medium">Belge türü</label>
                    <Select inputId="ds-type" v-model="form.documentType" :options="documentTypes" optionLabel="label" optionValue="value" :disabled="!!editing" fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="ds-prefix" class="font-medium">Önek</label>
                    <InputText id="ds-prefix" v-model="form.prefix" maxlength="3" class="font-mono uppercase" :disabled="editing?.isUsed"
                        :invalid="form.prefix.length > 0 && !prefixValid" autofocus />
                    <small class="text-muted-color">{{ editing?.isUsed ? 'Numara vermiş serinin öneki değiştirilemez.' : 'Tam üç harf ya da rakam.' }}</small>
                </div>
                <div v-if="editing" class="flex items-center gap-2">
                    <ToggleSwitch inputId="ds-active" v-model="form.isActive" />
                    <label for="ds-active">Aktif</label>
                </div>
                <div class="flex items-center gap-2">
                    <ToggleSwitch inputId="ds-default" v-model="form.isDefault" :disabled="!form.isActive" />
                    <label for="ds-default">Bu tür için varsayılan seri</label>
                </div>
                <div class="flex justify-end gap-2">
                    <Button label="Vazgeç" severity="secondary" outlined type="button" @click="dialogVisible = false" />
                    <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!prefixValid" />
                </div>
            </form>
        </Dialog>

        <Dialog :visible="!!numbering" :header="`${numbering?.prefix} serisinde sıradaki numara`" modal :style="{ width: '28rem' }"
            :breakpoints="{ '640px': '95vw' }" @update:visible="numbering = null">
            <form class="flex flex-col gap-4" @submit.prevent="saveNumber">
                <Message v-if="numberError" severity="error">{{ numberError }}</Message>
                <div class="flex flex-col gap-2">
                    <label for="ds-year" class="font-medium">Yıl</label>
                    <InputNumber inputId="ds-year" v-model="numberForm.year" :useGrouping="false" :min="2000" :max="9999" @blur="onYearChanged" fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="ds-next" class="font-medium">Sıradaki numara</label>
                    <InputNumber inputId="ds-next" :modelValue="numberForm.next" :useGrouping="false" :min="1" :max="999999999" fluid
                        @input="numberForm.next = $event.value as number | null" />
                    <small v-if="numberValid" class="text-muted-color">
                        Bu yılın sıradaki belgesi <span class="font-mono">{{ numberOf(numbering!.prefix, numberForm.year!, numberForm.next!) }}</span> olur.
                    </small>
                </div>
                <Message severity="info" :closable="false">
                    Başka bir programdan devam ediyorsanız son kestiğiniz numaranın bir fazlasını girin. Bu seride o yıl belge kestikten sonra numara
                    yalnızca ileri alınabilir; atlanan numaralar kullanılmaz.
                </Message>
                <div class="flex justify-end gap-2">
                    <Button label="Vazgeç" severity="secondary" outlined type="button" @click="numbering = null" />
                    <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="savingNumber" :disabled="!numberValid" />
                </div>
            </form>
        </Dialog>
    </div>
</template>
