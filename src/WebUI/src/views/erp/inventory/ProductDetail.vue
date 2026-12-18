<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage, currencyOptions } from '@/lib/errors';
import { productTypes, type Product } from '@/lib/products';
import { DEFAULT_UNIT_CODE, useUnitCodes } from '@/lib/useUnitCodes';
import { useVatExemptionCodes, useWithholdingCodes } from '@/lib/useTaxCodes';
import { loadCompanyDefaults } from '@/lib/useCompanyDefaults';
import { useAuthStore } from '@/stores/auth';

const route = useRoute();
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const { options: unitOptions, loading: unitsLoading } = useUnitCodes();
const { optionsFor: exemptionOptionsFor } = useVatExemptionCodes();
const { optionsFor: withholdingOptionsFor } = useWithholdingCodes();

const isNew = computed(() => route.name === 'product-new');
const canEdit = computed(() => auth.hasPermission(isNew.value ? 'product.create' : 'product.update'));

const loading = ref(true);
const saving = ref(false);
const error = ref('');
const activeTab = ref('general');

function emptyForm() {
    return {
        sku: '',
        name: '',
        name2: '' as string | null,
        productType: 0,
        unitCode: DEFAULT_UNIT_CODE,
        barcode: '' as string | null,
        brand: '' as string | null,
        gtip: '' as string | null,
        description: '' as string | null,
        isActive: true,
        trackSerial: false,
        trackLot: false,
        stockQuantity: 0,
        purchasePrice: 0,
        salesPrice: 0,
        currency: 0,
        priceIncludesVat: false,
        purchaseVatRate: 20,
        salesVatRate: 20,
        vatExemptionCode: '' as string | null,
        withholdingCode: '' as string | null
    };
}

const form = ref(emptyForm());
const title = ref('');

onMounted(load);
watch(() => route.params.id, () => route.name?.toString().startsWith('product-') && load());

// An exemption code only means something on a 0% sale, and a service has no serials or lots.
watch(() => form.value.salesVatRate, (rate) => rate !== 0 && (form.value.vatExemptionCode = ''));
watch(
    () => form.value.productType,
    (type) => {
        if (type === 1) {
            form.value.trackSerial = false;
            form.value.trackLot = false;
        }
    }
);

async function load() {
    loading.value = true;
    error.value = '';
    try {
        if (isNew.value) {
            // A new card opens with the company's VAT rate, price basis, unit and currency.
            const d = await loadCompanyDefaults();
            form.value = {
                ...emptyForm(),
                unitCode: d.defaultUnitCode,
                currency: d.defaultCurrency,
                priceIncludesVat: d.defaultPriceIncludesVat,
                purchaseVatRate: d.defaultVatRate,
                salesVatRate: d.defaultVatRate
            };
            title.value = '';
        } else {
            const { data } = await api.get<Product>(`/products/${route.params.id}`);
            fill(data);
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Ürün yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function fill(p: Product) {
    title.value = p.name;
    form.value = {
        sku: p.sku,
        name: p.name,
        name2: p.name2,
        productType: p.productType,
        unitCode: p.unitCode,
        barcode: p.barcode,
        brand: p.brand,
        gtip: p.gtip,
        description: p.description,
        isActive: p.isActive,
        trackSerial: p.trackSerial,
        trackLot: p.trackLot,
        stockQuantity: p.stockQuantity,
        purchasePrice: p.purchasePrice,
        salesPrice: p.salesPrice,
        currency: p.currency,
        priceIncludesVat: p.priceIncludesVat,
        purchaseVatRate: p.purchaseVatRate,
        salesVatRate: p.salesVatRate,
        vatExemptionCode: p.vatExemptionCode,
        withholdingCode: p.withholdingCode
    };
}

const blank = (v: string | null | undefined) => (v && v.trim() ? v.trim() : null);

function payload() {
    const f = form.value;
    return {
        name: f.name.trim(),
        name2: blank(f.name2),
        productType: f.productType,
        unitCode: f.unitCode,
        barcode: blank(f.barcode),
        brand: blank(f.brand),
        gtip: blank(f.gtip),
        description: blank(f.description),
        isActive: f.isActive,
        trackSerial: f.trackSerial,
        trackLot: f.trackLot,
        purchasePrice: f.purchasePrice ?? 0,
        salesPrice: f.salesPrice ?? 0,
        currency: f.currency,
        priceIncludesVat: f.priceIncludesVat,
        purchaseVatRate: f.purchaseVatRate ?? 0,
        salesVatRate: f.salesVatRate ?? 0,
        vatExemptionCode: f.salesVatRate === 0 ? blank(f.vatExemptionCode) : null,
        withholdingCode: blank(f.withholdingCode)
    };
}

const canSave = computed(() => form.value.name.trim().length > 0 && form.value.sku.trim().length > 0);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        if (isNew.value) {
            const { data } = await api.post<Product>('/products', { sku: form.value.sku.trim(), stockQuantity: form.value.stockQuantity ?? 0, ...payload() });
            toast.add({ severity: 'success', summary: `${data.name} kaydedildi.`, life: 3000 });
            router.replace({ name: 'product-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put<Product>(`/products/${route.params.id}`, payload());
            fill(data);
            toast.add({ severity: 'success', summary: 'Değişiklikler kaydedildi.', life: 3000 });
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Ürün kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div>
            <Button label="Ürünler" icon="pi pi-arrow-left" text size="small" class="-ml-2" @click="router.push({ name: 'products' })" />
        </div>

        <div v-if="loading" class="card flex justify-center py-12">
            <ProgressSpinner style="width: 3rem; height: 3rem" aria-label="Yükleniyor" />
        </div>

        <form v-else class="card" @submit.prevent="save">
            <div class="flex flex-wrap justify-between items-start gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-bold m-0">{{ isNew ? 'Yeni Ürün' : title }}</h2>
                    <p v-if="!isNew" class="text-muted-color m-0 mt-1">{{ form.sku }}</p>
                </div>
                <div class="flex items-center gap-2">
                    <Tag v-if="!isNew" :value="form.isActive ? 'Aktif' : 'Pasif'" :severity="form.isActive ? 'success' : 'secondary'" />
                    <Button v-if="canEdit" type="submit" label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!canSave" />
                </div>
            </div>

            <Message v-if="error" severity="error" class="mb-4">{{ error }}</Message>

            <Tabs v-model:value="activeTab">
                <TabList>
                    <Tab value="general">Genel</Tab>
                    <Tab value="pricing">Fiyat ve Vergi</Tab>
                </TabList>
                <TabPanels>
                    <TabPanel value="general">
                        <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 grid grid-cols-1 md:grid-cols-2 gap-4">
                            <div class="flex flex-col gap-2">
                                <label for="p-sku" class="font-medium">Stok kodu</label>
                                <InputText id="p-sku" v-model="form.sku" maxlength="50" :disabled="!isNew" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-type" class="font-medium">Tür</label>
                                <Select inputId="p-type" v-model="form.productType" :options="productTypes" optionLabel="label" optionValue="value" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-name" class="font-medium">Stok adı</label>
                                <InputText id="p-name" v-model="form.name" maxlength="150" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-name2" class="font-medium">Stok adı 2</label>
                                <InputText id="p-name2" v-model="form.name2" maxlength="150" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-unit" class="font-medium">Birim</label>
                                <Select inputId="p-unit" v-model="form.unitCode" :options="unitOptions" optionLabel="label" optionValue="value" filter :loading="unitsLoading" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-barcode" class="font-medium">Barkod</label>
                                <InputText id="p-barcode" v-model="form.barcode" maxlength="100" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-brand" class="font-medium">Marka</label>
                                <InputText id="p-brand" v-model="form.brand" maxlength="100" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-gtip" class="font-medium">GTİP</label>
                                <InputText id="p-gtip" v-model="form.gtip" maxlength="20" placeholder="0000.00.00.00.00" />
                            </div>
                            <div v-if="isNew" class="flex flex-col gap-2">
                                <label for="p-stock" class="font-medium">Başlangıç stoğu</label>
                                <InputNumber inputId="p-stock" v-model="form.stockQuantity" :min="0" fluid />
                            </div>
                            <div class="flex flex-col gap-2 md:col-span-2">
                                <label for="p-desc" class="font-medium">Açıklama</label>
                                <Textarea id="p-desc" v-model="form.description" rows="2" maxlength="1000" autoResize />
                            </div>
                            <div class="flex flex-wrap gap-6 md:col-span-2">
                                <div class="flex items-center gap-2">
                                    <ToggleSwitch inputId="p-active" v-model="form.isActive" :disabled="!canEdit || isNew" />
                                    <label for="p-active">Aktif</label>
                                </div>
                                <div class="flex items-center gap-2">
                                    <Checkbox inputId="p-serial" v-model="form.trackSerial" binary :disabled="!canEdit || form.productType === 1" />
                                    <label for="p-serial">Seri takibi</label>
                                </div>
                                <div class="flex items-center gap-2">
                                    <Checkbox inputId="p-lot" v-model="form.trackLot" binary :disabled="!canEdit || form.productType === 1" />
                                    <label for="p-lot">Lot takibi</label>
                                </div>
                            </div>
                        </fieldset>
                    </TabPanel>
                    <TabPanel value="pricing">
                        <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 grid grid-cols-1 md:grid-cols-2 gap-4">
                            <div class="flex flex-col gap-2">
                                <label for="p-purchase" class="font-medium">Alış fiyatı</label>
                                <InputNumber inputId="p-purchase" v-model="form.purchasePrice" :min="0" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-sales" class="font-medium">Satış fiyatı</label>
                                <InputNumber inputId="p-sales" v-model="form.salesPrice" :min="0" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-currency" class="font-medium">Para birimi</label>
                                <Select inputId="p-currency" v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" fluid />
                            </div>
                            <div class="flex items-center gap-2 md:pt-7">
                                <Checkbox inputId="p-incl" v-model="form.priceIncludesVat" binary :disabled="!canEdit" />
                                <label for="p-incl">Fiyatlara KDV dahil</label>
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-pvat" class="font-medium">Alış KDV oranı</label>
                                <InputNumber inputId="p-pvat" v-model="form.purchaseVatRate" prefix="%" :min="0" :max="100" :maxFractionDigits="2" locale="tr-TR" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-svat" class="font-medium">Satış KDV oranı</label>
                                <InputNumber inputId="p-svat" v-model="form.salesVatRate" prefix="%" :min="0" :max="100" :maxFractionDigits="2" locale="tr-TR" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-exempt" class="font-medium">KDV istisna kodu</label>
                                <Select inputId="p-exempt" v-model="form.vatExemptionCode" :options="exemptionOptionsFor(form.vatExemptionCode)" optionLabel="label" optionValue="value" filter showClear placeholder="Seçin (ör. 301)" :disabled="form.salesVatRate !== 0" fluid />
                                <small class="text-muted-color">Yalnızca satış KDV oranı %0 iken girilir.</small>
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-withholding" class="font-medium">Tevkifat kodu</label>
                                <Select inputId="p-withholding" v-model="form.withholdingCode" :options="withholdingOptionsFor(form.withholdingCode)" optionLabel="label" optionValue="value" filter showClear placeholder="Seçin (ör. 601)" fluid />
                            </div>
                        </fieldset>
                    </TabPanel>
                </TabPanels>
            </Tabs>
        </form>
    </div>
</template>
