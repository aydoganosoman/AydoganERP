<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import CityDistrictSelect from '@/components/common/CityDistrictSelect.vue';
import CompanyLogoCard from '@/components/settings/CompanyLogoCard.vue';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { defaultScenarioOptions, rememberCompanyDefaults, STANDARD_COMPANY_DEFAULTS, type CompanyDefaults } from '@/lib/useCompanyDefaults';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import { useUnitCodes } from '@/lib/useUnitCodes';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const companyColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Firma', locked: true, field: 'name' },
    { key: 'taxNumber', defaultLabel: 'Vergi No', format: (r) => r.taxNumber || '-' },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => (r.status === 0 ? 'Aktif' : 'Askıda') }
];

interface Company {
    id: string;
    name: string;
    isDefault: boolean;
    status: number;
    companyType: number;
    shortName: string | null;
    tradeRegisterNo: string | null;
    tradeRegisterTitle: string | null;
    mersisNo: string | null;
    tapdkNo: string | null;
    headquartersAddress: string | null;
    currency: string;
    capital: number;
    establishmentDate: string | null;
    taxNumber: string | null;
    taxOffice: string | null;
    email: string | null;
    phone: string | null;
    fax: string | null;
    website: string | null;
    cityId: string | null;
    districtId: string | null;
    addressLine: string | null;
}

const companyTypes = [
    { value: 0, label: 'Kurumsal (tüzel kişi)' },
    { value: 1, label: 'Şahıs (gerçek kişi)' }
];

const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const { options: currencyOptions, loading: currenciesLoading } = useCurrencies();

const companies = ref<Company[]>([]);
const loading = ref(true);
const saving = ref(false);
const error = ref('');
const selectedId = ref<string | null>(null);
const isNew = ref(false);

const selected = computed(() => companies.value.find((c) => c.id === selectedId.value) ?? null);
const canEdit = computed(() => auth.hasPermission(isNew.value ? 'company.create' : 'company.update'));
const canCreate = computed(() => auth.hasPermission('company.create'));

type Form = Omit<Company, 'id' | 'isDefault' | 'status'>;

function emptyForm(): Form {
    return {
        name: '',
        companyType: 0,
        shortName: '',
        tradeRegisterNo: '',
        tradeRegisterTitle: '',
        mersisNo: '',
        tapdkNo: '',
        headquartersAddress: '',
        currency: DEFAULT_CURRENCY,
        capital: 0,
        establishmentDate: null,
        taxNumber: '',
        taxOffice: '',
        email: '',
        phone: '',
        fax: '',
        website: '',
        cityId: null,
        districtId: null,
        addressLine: ''
    };
}

const form = ref<Form>(emptyForm());

onMounted(() => load(auth.currentCompanyId));

async function load(selectId?: string | null) {
    loading.value = true;
    try {
        const { data } = await api.get<Company[]>('/companies');
        companies.value = data;
        select(data.find((c) => c.id === selectId) ?? data[0] ?? null);
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Firmalar yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

function select(company: Company | null) {
    isNew.value = false;
    error.value = '';
    selectedId.value = company?.id ?? null;
    if (company) {
        const { id, isDefault, status, ...rest } = company;
        form.value = { ...rest, establishmentDate: rest.establishmentDate?.slice(0, 10) ?? null };
    }
}

function startNew() {
    isNew.value = true;
    selectedId.value = null;
    error.value = '';
    form.value = emptyForm();
}

const blank = (v: string | null) => (v && v.trim() ? v.trim() : null);

async function save() {
    if (!form.value.name.trim()) return;
    saving.value = true;
    error.value = '';
    const f = form.value;
    const body = {
        name: f.name.trim(),
        companyType: f.companyType,
        shortName: blank(f.shortName),
        tradeRegisterNo: blank(f.tradeRegisterNo),
        tradeRegisterTitle: blank(f.tradeRegisterTitle),
        mersisNo: blank(f.mersisNo),
        tapdkNo: blank(f.tapdkNo),
        headquartersAddress: blank(f.headquartersAddress),
        currency: f.currency,
        capital: f.capital ?? 0,
        establishmentDate: f.establishmentDate || null,
        taxNumber: blank(f.taxNumber),
        taxOffice: blank(f.taxOffice),
        email: blank(f.email),
        phone: blank(f.phone),
        fax: blank(f.fax),
        website: blank(f.website),
        cityId: f.cityId,
        districtId: f.districtId,
        addressLine: blank(f.addressLine)
    };
    try {
        const { data } = isNew.value
            ? await api.post<Company>('/companies', body)
            : await api.put<Company>(`/companies/${selectedId.value}`, { id: selectedId.value, ...body });
        toast.add({ severity: 'success', summary: `${data.name} kaydedildi.`, life: 3000 });
        await load(data.id);
    } catch (e) {
        error.value = apiErrorMessage(e, 'Firma kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function toggleStatus(company: Company) {
    const suspend = company.status === 0;
    const run = async () => {
        try {
            await api.patch(`/companies/${company.id}/status`, { status: suspend ? 1 : 0 });
            toast.add({ severity: 'success', summary: `${company.name} ${suspend ? 'askıya alındı' : 'yeniden etkinleştirildi'}.`, life: 3000 });
            await load(company.id);
        } catch (e) {
            toast.add({ severity: 'error', summary: 'Durum değiştirilemedi', detail: apiErrorMessage(e), life: 6000 });
        }
    };
    if (!suspend) return run();
    confirm.require({
        header: 'Firmayı askıya al',
        message: `${company.name} askıya alınsın mı? Askıdaki firmaya giriş yapılamaz.`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Askıya al', severity: 'danger' },
        accept: run
    });
}

// --- Defaults: what new invoices, despatches and product cards open with -----------------------------------
// They belong to the company in the session's token, so only the company the user works in can be edited here.
const { options: unitOptions, loading: unitsLoading } = useUnitCodes();
const isCurrentCompany = computed(() => !isNew.value && !!selectedId.value && selectedId.value === auth.currentCompanyId);
const canEditDefaults = computed(() => auth.hasPermission('company.update'));
const defaultsForm = ref<CompanyDefaults>({ ...STANDARD_COMPANY_DEFAULTS });
const defaultsLoading = ref(false);
const defaultsSaving = ref(false);
const defaultsError = ref('');

watch(
    isCurrentCompany,
    async (current) => {
        if (!current) return;
        defaultsLoading.value = true;
        defaultsError.value = '';
        try {
            const { data } = await api.get<CompanyDefaults>('/company-settings/defaults');
            defaultsForm.value = { ...STANDARD_COMPANY_DEFAULTS, ...data };
        } catch (e) {
            defaultsError.value = apiErrorMessage(e, 'Varsayılanlar yüklenemedi.');
        } finally {
            defaultsLoading.value = false;
        }
    },
    { immediate: true }
);

async function saveDefaults() {
    defaultsSaving.value = true;
    defaultsError.value = '';
    try {
        const d = defaultsForm.value;
        const { data } = await api.put<CompanyDefaults>('/company-settings/defaults', {
            ...d,
            defaultVatRate: d.defaultVatRate ?? 0,
            defaultSalesDueDays: d.defaultSalesDueDays ?? null
        });
        defaultsForm.value = data;
        rememberCompanyDefaults(data);
        toast.add({ severity: 'success', summary: 'Varsayılanlar kaydedildi.', life: 3000 });
    } catch (e) {
        defaultsError.value = apiErrorMessage(e, 'Varsayılanlar kaydedilemedi.');
    } finally {
        defaultsSaving.value = false;
    }
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div class="card">
            <div class="flex justify-between items-center mb-4">
                <div>
                    <h2 class="text-2xl font-bold m-0">Firma Ayarları</h2>
                    <p class="text-muted-color m-0 mt-1">Firmaların resmi bilgileri; belgelerde ve e-belgelerde bu bilgiler kullanılır.</p>
                </div>
                <Button v-if="canCreate" label="Yeni Firma" icon="pi pi-plus" @click="startNew" />
            </div>
            <AppDataTable table-key="settings.companies" :columns="companyColumns" :value="companies" :loading="loading" dataKey="id" default-density="small" rowHover class="cursor-pointer"
                :rowClass="(row: Company) => (row.id === selectedId ? 'bg-emphasis' : '')" @row-click="(e) => select(e.data)">
                <template #empty><div class="text-center text-muted-color py-6">Henüz firma yok.</div></template>
                <template #cell-name="{ data }">
                    <span class="font-medium">{{ data.name }}</span>
                    <Tag v-if="data.isDefault" value="Varsayılan" severity="info" class="ml-2" />
                    <Tag v-if="data.id === auth.currentCompanyId" value="Çalıştığınız firma" severity="secondary" class="ml-2" />
                </template>
                <template #cell-status="{ data }">
                    <Tag :value="data.status === 0 ? 'Aktif' : 'Askıda'" :severity="data.status === 0 ? 'success' : 'danger'" />
                </template>
                <template #trailing-columns>
                    <Column v-if="auth.hasPermission('company.update')" style="width: 11rem" bodyClass="text-right" :reorderableColumn="false">
                        <template #body="{ data }">
                            <Button v-if="!data.isDefault" :label="data.status === 0 ? 'Askıya al' : 'Etkinleştir'" size="small" text
                                :severity="data.status === 0 ? 'danger' : 'success'" @click.stop="toggleStatus(data)" />
                        </template>
                    </Column>
                </template>
            </AppDataTable>
        </div>

        <form v-if="isNew || selected" class="card" @submit.prevent="save">
            <div class="flex justify-between items-center mb-4">
                <h3 class="text-xl font-semibold m-0">{{ isNew ? 'Yeni firma' : selected?.name }}</h3>
                <div class="flex gap-2">
                    <Button v-if="isNew" label="Vazgeç" severity="secondary" outlined type="button" @click="select(companies[0] ?? null)" />
                    <Button v-if="canEdit" label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!form.name.trim()" />
                </div>
            </div>
            <Message v-if="error" severity="error" class="mb-4">{{ error }}</Message>

            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-6">
                <section class="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <div class="flex flex-col gap-2">
                        <label for="co-name" class="font-medium">Firma adı</label>
                        <InputText id="co-name" v-model="form.name" maxlength="250" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="co-short" class="font-medium">Kısa ad</label>
                        <InputText id="co-short" v-model="form.shortName" maxlength="100" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="co-type" class="font-medium">Firma türü</label>
                        <Select inputId="co-type" v-model="form.companyType" :options="companyTypes" optionLabel="label" optionValue="value" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="co-cur" class="font-medium">Para birimi</label>
                        <Select inputId="co-cur" v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" filter :loading="currenciesLoading" fluid />
                    </div>
                </section>

                <section>
                    <h4 class="font-semibold mt-0 mb-3">Vergi ve sicil</h4>
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                        <div class="flex flex-col gap-2">
                            <label for="co-taxno" class="font-medium">{{ form.companyType === 1 ? 'TCKN / Vergi no' : 'Vergi no' }}</label>
                            <InputText id="co-taxno" v-model="form.taxNumber" maxlength="20" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-taxoffice" class="font-medium">Vergi dairesi</label>
                            <InputText id="co-taxoffice" v-model="form.taxOffice" maxlength="100" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-mersis" class="font-medium">MERSİS no</label>
                            <InputText id="co-mersis" v-model="form.mersisNo" maxlength="50" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-tapdk" class="font-medium">TAPDK no</label>
                            <InputText id="co-tapdk" v-model="form.tapdkNo" maxlength="50" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-trn" class="font-medium">Ticaret sicil no</label>
                            <InputText id="co-trn" v-model="form.tradeRegisterNo" maxlength="50" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-trt" class="font-medium">Ticaret unvanı</label>
                            <InputText id="co-trt" v-model="form.tradeRegisterTitle" maxlength="250" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-capital" class="font-medium">Sermaye</label>
                            <InputNumber inputId="co-capital" v-model="form.capital" :min="0" :maxFractionDigits="2" locale="tr-TR" fluid />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-est" class="font-medium">Kuruluş tarihi</label>
                            <InputText id="co-est" v-model="form.establishmentDate" type="date" />
                        </div>
                    </div>
                </section>

                <section>
                    <h4 class="font-semibold mt-0 mb-3">İletişim ve adres</h4>
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                        <div class="flex flex-col gap-2">
                            <label for="co-email" class="font-medium">E-posta</label>
                            <InputText id="co-email" v-model="form.email" type="email" maxlength="150" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-phone" class="font-medium">Telefon</label>
                            <InputText id="co-phone" v-model="form.phone" maxlength="30" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-fax" class="font-medium">Faks</label>
                            <InputText id="co-fax" v-model="form.fax" maxlength="30" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="co-web" class="font-medium">Web sitesi</label>
                            <InputText id="co-web" v-model="form.website" maxlength="250" />
                        </div>
                        <div class="md:col-span-2">
                            <CityDistrictSelect v-model:cityId="form.cityId" v-model:districtId="form.districtId" idPrefix="co" :disabled="!canEdit" />
                        </div>
                        <div class="flex flex-col gap-2 md:col-span-2">
                            <label for="co-address" class="font-medium">Adres</label>
                            <Textarea id="co-address" v-model="form.addressLine" rows="2" maxlength="500" autoResize />
                        </div>
                        <div class="flex flex-col gap-2 md:col-span-2">
                            <label for="co-hq" class="font-medium">Merkez adresi</label>
                            <Textarea id="co-hq" v-model="form.headquartersAddress" rows="2" maxlength="500" autoResize />
                        </div>
                    </div>
                </section>
            </fieldset>
        </form>

        <form v-if="!isNew && selected" class="card" @submit.prevent="saveDefaults">
            <div class="flex justify-between items-center mb-4">
                <div>
                    <h3 class="text-xl font-semibold m-0">Varsayılanlar</h3>
                    <p class="text-muted-color m-0 mt-1">Yeni faturalar, irsaliyeler ve ürün kartları bu değerlerle açılır; kayıtlı belgeler değişmez.</p>
                </div>
                <Button v-if="isCurrentCompany && canEditDefaults" label="Kaydet" icon="pi pi-check" type="submit" :loading="defaultsSaving" :disabled="defaultsLoading" />
            </div>

            <Message v-if="!isCurrentCompany" severity="info">
                Varsayılanlar çalıştığınız firma için düzenlenir. {{ selected.name }} firmasının varsayılanlarını değiştirmek için üst çubuktan bu firmaya geçin.
            </Message>
            <template v-else>
                <Message v-if="defaultsError" severity="error" class="mb-4">{{ defaultsError }}</Message>
                <fieldset :disabled="!canEditDefaults || defaultsLoading" class="border-0 p-0 m-0 grid grid-cols-1 md:grid-cols-3 gap-4">
                    <div class="flex flex-col gap-2">
                        <label for="df-vat" class="font-medium">KDV oranı (%)</label>
                        <InputNumber inputId="df-vat" v-model="defaultsForm.defaultVatRate" :min="0" :max="100" :maxFractionDigits="2" locale="tr-TR" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-incl" class="font-medium">Fiyatlar KDV dahil</label>
                        <div class="flex items-center gap-2 h-full">
                            <ToggleSwitch inputId="df-incl" v-model="defaultsForm.defaultPriceIncludesVat" :disabled="!canEditDefaults" />
                            <span class="text-muted-color">{{ defaultsForm.defaultPriceIncludesVat ? 'KDV dahil' : 'KDV hariç' }}</span>
                        </div>
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-unit" class="font-medium">Birim</label>
                        <Select inputId="df-unit" v-model="defaultsForm.defaultUnitCode" :options="unitOptions" optionLabel="label" optionValue="value" filter :loading="unitsLoading" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-cur" class="font-medium">Para birimi</label>
                        <Select inputId="df-cur" v-model="defaultsForm.defaultCurrency" :options="currencyOptions" optionLabel="label" optionValue="value" filter :loading="currenciesLoading" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-scenario" class="font-medium">E-fatura senaryosu</label>
                        <Select inputId="df-scenario" v-model="defaultsForm.defaultInvoiceScenario" :options="defaultScenarioOptions" optionLabel="label" optionValue="value" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-due" class="font-medium">Satış vadesi (gün)</label>
                        <InputNumber inputId="df-due" v-model="defaultsForm.defaultSalesDueDays" :min="0" :max="365" :useGrouping="false" placeholder="Vade yok" fluid />
                        <small class="text-muted-color">Carinin kendi vade günü yoksa kullanılır.</small>
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="df-ean" class="font-medium">EAN-13 öneki (GS1)</label>
                        <InputText id="df-ean" v-model="defaultsForm.ean13Prefix" maxlength="10" inputmode="numeric" placeholder="Yok (20)" :disabled="!canEditDefaults" />
                        <small class="text-muted-color">İsteğe bağlı. Üretilen EAN-13 ve koli barkodları bununla başlar; boşsa dahili kullanım aralığı 20.</small>
                    </div>
                    <div class="flex flex-col gap-2 md:col-span-3">
                        <label for="df-stock" class="font-medium">Belgeler stoğu etkilesin</label>
                        <div class="flex items-center gap-2">
                            <ToggleSwitch inputId="df-stock" v-model="defaultsForm.stockFollowsDocuments" :disabled="!canEditDefaults" />
                            <span class="text-muted-color">{{ defaultsForm.stockFollowsDocuments ? 'Açık' : 'Kapalı' }}</span>
                        </div>
                        <small class="text-muted-color">Açıkken kesilen fatura ve irsaliyeler stok hareketi oluşturur, iptal edilen fatura hareketini geri alır. Kapalıyken stok yalnızca elle girilen hareketlerle değişir. Ayarı değiştirmek önceden kesilmiş belgeleri etkilemez.</small>
                    </div>
                </fieldset>
            </template>
        </form>

        <CompanyLogoCard
            v-if="!isNew && selected"
            :company-name="selected.name"
            :is-current-company="isCurrentCompany"
            :can-edit="canEditDefaults"
        />
    </div>
</template>
