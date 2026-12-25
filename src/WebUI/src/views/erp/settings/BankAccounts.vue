<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { currencyLabel, DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const accountColumns: AppTableColumn[] = [
    { key: 'bankName', defaultLabel: 'Banka', locked: true, filterValue: (r) => `${r.bankName ?? ''} ${r.branchName ?? ''}` },
    { key: 'iban', defaultLabel: 'IBAN', field: 'iban' },
    { key: 'currency', defaultLabel: 'Döviz', format: (r) => String(currencyLabel(r.currency)) },
    { key: 'isActive', defaultLabel: 'Durum', filterValue: (r) => (r.isActive ? 'Aktif' : 'Pasif') }
];

interface BankAccount {
    id: string;
    bankName: string;
    branchName: string | null;
    accountNo: string | null;
    accountName: string | null;
    iban: string;
    swiftCode: string | null;
    currency: string;
    isActive: boolean;
}

const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const { options: currencyOptions, loading: currenciesLoading } = useCurrencies();
const canEdit = computed(() => auth.hasPermission('company.update'));

const accounts = ref<BankAccount[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const error = ref('');
const editingId = ref<string | null>(null);

const emptyForm = () => ({ bankName: '', branchName: '', accountNo: '', accountName: '', iban: '', swiftCode: '', currency: DEFAULT_CURRENCY, isActive: true });
const form = ref(emptyForm());

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get<BankAccount[]>('/company-settings/bank-accounts');
        accounts.value = data;
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Banka hesapları yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editingId.value = null;
    form.value = emptyForm();
    error.value = '';
    dialogVisible.value = true;
}

function openEdit(a: BankAccount) {
    editingId.value = a.id;
    form.value = {
        bankName: a.bankName,
        branchName: a.branchName ?? '',
        accountNo: a.accountNo ?? '',
        accountName: a.accountName ?? '',
        iban: a.iban,
        swiftCode: a.swiftCode ?? '',
        currency: a.currency,
        isActive: a.isActive
    };
    error.value = '';
    dialogVisible.value = true;
}

const blank = (v: string) => (v.trim() ? v.trim() : null);
const canSave = computed(() => form.value.bankName.trim().length > 0 && form.value.iban.trim().length > 0);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    const body = {
        bankName: form.value.bankName.trim(),
        iban: form.value.iban.replace(/\s+/g, '').toUpperCase(),
        currency: form.value.currency,
        branchName: blank(form.value.branchName),
        accountNo: blank(form.value.accountNo),
        accountName: blank(form.value.accountName),
        swiftCode: blank(form.value.swiftCode),
        isActive: form.value.isActive
    };
    try {
        if (editingId.value) {
            await api.put(`/company-settings/bank-accounts/${editingId.value}`, body);
        } else {
            await api.post('/company-settings/bank-accounts', body);
        }
        toast.add({ severity: 'success', summary: 'Banka hesabı kaydedildi.', life: 3000 });
        dialogVisible.value = false;
        await load();
    } catch (e) {
        error.value = apiErrorMessage(e, 'Banka hesabı kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function remove(a: BankAccount) {
    confirm.require({
        header: 'Banka hesabını sil',
        message: `${a.bankName} (${formatIban(a.iban)}) silinsin mi?`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Sil', severity: 'danger' },
        accept: async () => {
            try {
                await api.delete(`/company-settings/bank-accounts/${a.id}`);
                toast.add({ severity: 'success', summary: 'Banka hesabı silindi.', life: 3000 });
                await load();
            } catch (e) {
                toast.add({ severity: 'error', summary: 'Silinemedi', detail: apiErrorMessage(e), life: 6000 });
            }
        }
    });
}

function formatIban(iban: string) {
    return iban.replace(/(.{4})/g, '$1 ').trim();
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold m-0">Banka Hesapları</h2>
                <p class="text-muted-color m-0 mt-1">Firmanın kendi banka hesapları; faturalarda ödeme bilgisi olarak kullanılır.</p>
            </div>
            <Button v-if="canEdit" label="Yeni Hesap" icon="pi pi-plus" @click="openNew" />
        </div>

        <AppDataTable table-key="settings.bank-accounts" :columns="accountColumns" :value="accounts" :loading="loading" dataKey="id" rowHover>
            <template #empty><div class="text-center text-muted-color py-6">Henüz banka hesabı yok.</div></template>
            <template #cell-bankName="{ data }">
                <div class="font-medium">{{ data.bankName }}</div>
                <div v-if="data.branchName" class="text-sm text-muted-color">{{ data.branchName }}</div>
            </template>
            <template #cell-iban="{ data }"><span class="font-mono text-sm">{{ formatIban(data.iban) }}</span></template>
            <template #cell-isActive="{ data }">
                <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
            </template>
            <template #trailing-columns>
                <Column v-if="canEdit" style="width: 7rem" bodyClass="text-right" :reorderableColumn="false">
                    <template #body="{ data }">
                        <Button icon="pi pi-pencil" text rounded aria-label="Düzenle" @click="openEdit(data)" />
                        <Button icon="pi pi-trash" text rounded severity="danger" aria-label="Sil" @click="remove(data)" />
                    </template>
                </Column>
            </template>
        </AppDataTable>

        <Dialog v-model:visible="dialogVisible" :header="editingId ? 'Banka Hesabını Düzenle' : 'Yeni Banka Hesabı'" modal :style="{ width: '36rem' }"
            :breakpoints="{ '640px': '95vw' }">
            <form class="flex flex-col gap-4" @submit.prevent="save">
                <Message v-if="error" severity="error">{{ error }}</Message>
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <div class="flex flex-col gap-2">
                        <label for="ba-bank" class="font-medium">Banka</label>
                        <InputText id="ba-bank" v-model="form.bankName" maxlength="150" autofocus />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="ba-branch" class="font-medium">Şube</label>
                        <InputText id="ba-branch" v-model="form.branchName" maxlength="150" />
                    </div>
                    <div class="flex flex-col gap-2 sm:col-span-2">
                        <label for="ba-iban" class="font-medium">IBAN</label>
                        <InputText id="ba-iban" v-model="form.iban" class="font-mono" placeholder="TR00 0000 0000 0000 0000 0000 00" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="ba-accno" class="font-medium">Hesap no</label>
                        <InputText id="ba-accno" v-model="form.accountNo" maxlength="50" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="ba-accname" class="font-medium">Hesap adı</label>
                        <InputText id="ba-accname" v-model="form.accountName" maxlength="150" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="ba-swift" class="font-medium">SWIFT</label>
                        <InputText id="ba-swift" v-model="form.swiftCode" maxlength="11" class="font-mono" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="ba-cur" class="font-medium">Döviz</label>
                        <Select inputId="ba-cur" v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" filter :loading="currenciesLoading" fluid />
                    </div>
                </div>
                <div class="flex items-center gap-2">
                    <ToggleSwitch inputId="ba-active" v-model="form.isActive" />
                    <label for="ba-active">Aktif</label>
                </div>
                <div class="flex justify-end gap-2">
                    <Button label="Vazgeç" severity="secondary" outlined type="button" @click="dialogVisible = false" />
                    <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
                </div>
            </form>
        </Dialog>
    </div>
</template>
