<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { getCities, getDistricts, type Place } from '@/lib/reference';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import {
    billingCycleOptions,
    customerTypeOptions,
    isEmail,
    tenantApi,
    tenantErrorMessage,
    type BillingCycleCode,
    type CustomerTypeCode,
    type TenantDetail
} from '@/lib/tenants';

const props = defineProps<{ tenant: TenantDetail | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ saved: [] }>();

const toast = useToast();
const { options: billingCurrencyOptions } = useCurrencies();
const saving = ref(false);
const error = ref('');
const cities = ref<Place[]>([]);
const districts = ref<Place[]>([]);

const form = ref({
    customerType: 0 as CustomerTypeCode,
    legalTitle: '',
    taxNumber: '',
    taxOffice: '',
    mersisNo: '',
    tradeRegisterNo: '',
    isEInvoiceTaxpayer: false,
    eInvoiceAlias: '',
    country: 'Türkiye',
    cityId: null as string | null,
    districtId: null as string | null,
    postalCode: '',
    addressLine: '',
    contactName: '',
    billingEmail: '',
    phone: '',
    billingCurrency: DEFAULT_CURRENCY,
    billingCycle: 0 as BillingCycleCode,
    contractNo: '',
    adminNotes: ''
});

watch(visible, async (open) => {
    if (!open || !props.tenant) return;
    error.value = '';
    const b = props.tenant.billingProfile;
    form.value = {
        customerType: b?.customerType ?? 0,
        legalTitle: b?.legalTitle ?? props.tenant.name,
        taxNumber: b?.taxNumber ?? '',
        taxOffice: b?.taxOffice ?? '',
        mersisNo: b?.mersisNo ?? '',
        tradeRegisterNo: b?.tradeRegisterNo ?? '',
        isEInvoiceTaxpayer: b?.isEInvoiceTaxpayer ?? false,
        eInvoiceAlias: b?.eInvoiceAlias ?? '',
        country: b?.country ?? 'Türkiye',
        cityId: b?.cityId ?? null,
        districtId: b?.districtId ?? null,
        postalCode: b?.postalCode ?? '',
        addressLine: b?.addressLine ?? '',
        contactName: b?.contactName ?? '',
        billingEmail: b?.billingEmail ?? '',
        phone: b?.phone ?? '',
        billingCurrency: b?.billingCurrency ?? DEFAULT_CURRENCY,
        billingCycle: b?.billingCycle ?? 0,
        contractNo: b?.contractNo ?? '',
        adminNotes: b?.adminNotes ?? ''
    };

    try {
        cities.value = await getCities();
        if (form.value.cityId) {
            districts.value = await getDistricts(form.value.cityId);
        } else {
            districts.value = [];
        }
    } catch {
        cities.value = [];
        districts.value = [];
    }
});

watch(
    () => form.value.cityId,
    async (cityId, prev) => {
        if (!visible.value || cityId === prev) return;
        form.value.districtId = null;
        if (!cityId) {
            districts.value = [];
            return;
        }
        try {
            districts.value = await getDistricts(cityId);
        } catch {
            districts.value = [];
        }
    }
);

const taxNumberValid = computed(() => !form.value.taxNumber.trim() || /^[0-9]{10,11}$/.test(form.value.taxNumber.trim()));
const emailValid = computed(() => !form.value.billingEmail.trim() || isEmail(form.value.billingEmail));
const canSave = computed(() => form.value.legalTitle.trim().length > 0 && taxNumberValid.value && emailValid.value);

async function save() {
    if (!props.tenant || !canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        await tenantApi.upsertBilling(props.tenant.id, {
            customerType: form.value.customerType,
            legalTitle: form.value.legalTitle.trim(),
            taxNumber: form.value.taxNumber.trim() || null,
            taxOffice: form.value.taxOffice.trim() || null,
            mersisNo: form.value.mersisNo.trim() || null,
            tradeRegisterNo: form.value.tradeRegisterNo.trim() || null,
            isEInvoiceTaxpayer: form.value.isEInvoiceTaxpayer,
            eInvoiceAlias: form.value.isEInvoiceTaxpayer ? form.value.eInvoiceAlias.trim() || null : null,
            country: form.value.country.trim() || 'Türkiye',
            cityId: form.value.cityId,
            districtId: form.value.districtId,
            postalCode: form.value.postalCode.trim() || null,
            addressLine: form.value.addressLine.trim() || null,
            contactName: form.value.contactName.trim() || null,
            billingEmail: form.value.billingEmail.trim() || null,
            phone: form.value.phone.trim() || null,
            billingCurrency: form.value.billingCurrency,
            billingCycle: form.value.billingCycle,
            contractNo: form.value.contractNo.trim() || null,
            adminNotes: form.value.adminNotes.trim() || null
        });
        toast.add({ severity: 'success', summary: 'Müşteri fatura bilgileri kaydedildi.', life: 3000 });
        visible.value = false;
        emit('saved');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Fatura bilgileri kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Müşteri & Fatura Bilgileri" modal :style="{ width: '46rem' }" :breakpoints="{ '768px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>

            <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                <div class="flex flex-col gap-2">
                    <label for="bill-type" class="font-medium">Mükellef Tipi</label>
                    <Select id="bill-type" v-model="form.customerType" :options="customerTypeOptions" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-title" class="font-medium">Resmi Fatura Ünvanı / Ad Soyad *</label>
                    <InputText id="bill-title" v-model="form.legalTitle" maxlength="250" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-taxno" class="font-medium">{{ form.customerType === 1 ? 'TCKN (11 Hane)' : 'VKN (10 Hane)' }}</label>
                    <InputText id="bill-taxno" v-model="form.taxNumber" maxlength="11" :invalid="!taxNumberValid" placeholder="1234567890" />
                    <small v-if="!taxNumberValid" class="text-red-500">10 haneli VKN veya 11 haneli TCKN girin.</small>
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-taxoffice" class="font-medium">Vergi Dairesi</label>
                    <InputText id="bill-taxoffice" v-model="form.taxOffice" maxlength="100" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-mersis" class="font-medium">MERSİS No</label>
                    <InputText id="bill-mersis" v-model="form.mersisNo" maxlength="50" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-trade" class="font-medium">Ticaret Sicil No</label>
                    <InputText id="bill-trade" v-model="form.tradeRegisterNo" maxlength="50" />
                </div>
            </div>

            <div class="grid grid-cols-1 md:grid-cols-2 gap-3 items-center border-t border-surface pt-3">
                <div class="flex items-center gap-2">
                    <Checkbox id="bill-einv" v-model="form.isEInvoiceTaxpayer" binary />
                    <label for="bill-einv" class="font-medium cursor-pointer">e-Fatura Mükellefi</label>
                </div>
                <div v-if="form.isEInvoiceTaxpayer" class="flex flex-col gap-2">
                    <label for="bill-alias" class="font-medium">Posta Kutusu (PK) Etiketi</label>
                    <InputText id="bill-alias" v-model="form.eInvoiceAlias" maxlength="200" placeholder="urn:mail:defaultpk@..." />
                </div>
            </div>

            <div class="grid grid-cols-1 md:grid-cols-3 gap-3 border-t border-surface pt-3">
                <div class="flex flex-col gap-2">
                    <label for="bill-country" class="font-medium">Ülke</label>
                    <InputText id="bill-country" v-model="form.country" maxlength="100" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-city" class="font-medium">İl</label>
                    <Select id="bill-city" v-model="form.cityId" :options="cities" optionLabel="name" optionValue="id" filter showClear placeholder="Seçin" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-district" class="font-medium">İlçe</label>
                    <Select id="bill-district" v-model="form.districtId" :options="districts" optionLabel="name" optionValue="id" filter showClear
                        :disabled="!form.cityId" placeholder="Seçin" />
                </div>
                <div class="flex flex-col gap-2 md:col-span-2">
                    <label for="bill-address" class="font-medium">Fatura Adresi</label>
                    <InputText id="bill-address" v-model="form.addressLine" maxlength="500" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-postal" class="font-medium">Posta Kodu</label>
                    <InputText id="bill-postal" v-model="form.postalCode" maxlength="20" />
                </div>
            </div>

            <div class="grid grid-cols-1 md:grid-cols-3 gap-3 border-t border-surface pt-3">
                <div class="flex flex-col gap-2">
                    <label for="bill-contact" class="font-medium">Yetkili Ad Soyad</label>
                    <InputText id="bill-contact" v-model="form.contactName" maxlength="150" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-email" class="font-medium">Fatura E-posta</label>
                    <InputText id="bill-email" v-model="form.billingEmail" type="email" maxlength="150" :invalid="!emailValid" placeholder="muhasebe@firma.com" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-phone" class="font-medium">Telefon</label>
                    <InputText id="bill-phone" v-model="form.phone" maxlength="30" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-currency" class="font-medium">Faturalama Para Birimi</label>
                    <Select id="bill-currency" v-model="form.billingCurrency" :options="billingCurrencyOptions" optionLabel="label" optionValue="value" filter />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-cycle" class="font-medium">Faturalama Dönemi</label>
                    <Select id="bill-cycle" v-model="form.billingCycle" :options="billingCycleOptions" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="bill-contract" class="font-medium">Sözleşme No</label>
                    <InputText id="bill-contract" v-model="form.contractNo" maxlength="100" />
                </div>
            </div>

            <div class="flex flex-col gap-2">
                <label for="bill-notes" class="font-medium">Yönetici İç Notları</label>
                <Textarea id="bill-notes" v-model="form.adminNotes" rows="2" maxlength="1000" autoResize placeholder="Yalnızca sistem yöneticileri görür..." />
            </div>

            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
