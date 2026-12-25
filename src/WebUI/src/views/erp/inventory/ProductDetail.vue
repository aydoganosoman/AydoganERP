<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import LabelDialog from '@/components/inventory/LabelDialog.vue';
import ProductImageGallery from '@/components/inventory/ProductImageGallery.vue';
import { priceWithVat, type LabelItem } from '@/lib/labels';
import { apiErrorMessage } from '@/lib/errors';
import { barcodeSymbologies, gs1Hint, productTypes, type Product } from '@/lib/products';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import { DEFAULT_UNIT_CODE, useUnitCodes } from '@/lib/useUnitCodes';
import { useVatExemptionCodes, useWithholdingCodes } from '@/lib/useTaxCodes';
import { loadCompanyDefaults } from '@/lib/useCompanyDefaults';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const unitColumns: AppTableColumn[] = [
    { key: 'unitCode', defaultLabel: 'Birim', locked: true, minWidth: '14rem' },
    { key: 'multiplier', defaultLabel: 'Çarpan', minWidth: '9rem' },
    { key: 'salesPrice', defaultLabel: 'Satış fiyatı', minWidth: '10rem' },
    { key: 'purchasePrice', defaultLabel: 'Alış fiyatı', minWidth: '10rem' }
];

const barcodeColumns: AppTableColumn[] = [
    { key: 'unitId', defaultLabel: 'Birim', minWidth: '12rem' },
    { key: 'value', defaultLabel: 'Barkod', locked: true, minWidth: '14rem' },
    { key: 'symbology', defaultLabel: 'Tür', minWidth: '11rem' },
    { key: 'isPrimary', defaultLabel: 'Asıl', width: '5rem' }
];

const route = useRoute();
const router = useRouter();
const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const { options: unitOptions, loading: unitsLoading } = useUnitCodes();
const { options: currencyOptions, loading: currenciesLoading } = useCurrencies();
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
        categoryId: null as string | null,
        unitCode: DEFAULT_UNIT_CODE,
        brand: '' as string | null,
        gtip: '' as string | null,
        description: '' as string | null,
        isActive: true,
        trackSerial: false,
        trackLot: false,
        stockQuantity: 0,
        purchasePrice: 0,
        salesPrice: 0,
        currency: DEFAULT_CURRENCY,
        priceIncludesVat: false,
        purchaseVatRate: 20,
        salesVatRate: 20,
        vatExemptionCode: '' as string | null,
        withholdingCode: '' as string | null
    };
}

const form = ref(emptyForm());

// A new serial-tracked card opens with one serial per unit, so the serials typed are its opening stock.
const serialText = ref('');
const openingSerials = computed(() => serialText.value.split('\n').map((s) => s.trim()).filter(Boolean));
const bySerials = computed(() => isNew.value && form.value.trackSerial);
// An existing serial-tracked card whose stock and unsold serials differ.
const serialGap = ref<{ stockQuantity: number; serialCount: number } | null>(null);

async function loadSerialGap(p: Product) {
    serialGap.value = null;
    if (!p.trackSerial) return;
    try {
        const { data } = await api.get<{ stockQuantity: number; serialCount: number }[]>('/serial-inventory/stock', { params: { productId: p.id } });
        if (data[0] && data[0].stockQuantity !== data[0].serialCount) serialGap.value = data[0];
    } catch {
        // The warning is extra information; the card still opens without it.
    }
}
const title = ref('');

// Further units of the product and every barcode (unitId null = the base unit); both are saved as whole lists.
interface UnitRow { id: string; unitCode: string | null; multiplier: number | null; salesPrice: number | null; purchasePrice: number | null }
interface BarcodeRow { unitId: string | null; value: string; symbology: number; isPrimary: boolean }
const unitRows = ref<UnitRow[]>([]);
const barcodeRows = ref<BarcodeRow[]>([]);

/** The picker's stand-in for the base unit, whose barcodes carry no unit id (a null option would read as nothing chosen). */
const BASE_UNIT = 'base';

/** The base unit and the further units, for the barcode rows' unit picker. */
const barcodeUnitOptions = computed(() => [
    { id: BASE_UNIT, label: `${form.value.unitCode} (temel birim)` },
    ...unitRows.value.filter((u) => u.unitCode).map((u) => ({ id: u.id, label: `${u.unitCode} (×${u.multiplier ?? '?'})` }))
]);

// Units added on this screen; only their prices are filled in from the multiplier. Saved units keep what they have.
const newUnitIds = new Set<string>();

function addUnit() {
    const id = crypto.randomUUID();
    newUnitIds.add(id);
    unitRows.value.push({ id, unitCode: null, multiplier: null, salesPrice: null, purchasePrice: null });
}

// A new unit's price is the base price times the multiplier for as long as it has not been typed over.
function setMultiplier(row: UnitRow, multiplier: number | null) {
    const priceFor = (base: number | null, times: number | null) => (base && times ? Math.round(base * times * 100) / 100 : null);
    if (newUnitIds.has(row.id)) {
        for (const field of ['salesPrice', 'purchasePrice'] as const) {
            if (row[field] === null || row[field] === priceFor(form.value[field], row.multiplier)) {
                row[field] = priceFor(form.value[field], multiplier);
            }
        }
    }
    row.multiplier = multiplier;
}

function removeUnit(row: UnitRow) {
    const remove = () => {
        unitRows.value = unitRows.value.filter((u) => u.id !== row.id);
        barcodeRows.value = barcodeRows.value.filter((b) => b.unitId !== row.id);
    };
    const barcodes = barcodeRows.value.filter((b) => b.unitId === row.id && b.value.trim()).length;
    if (!barcodes) return remove();

    confirm.require({
        header: 'Birimi sil',
        message: `${row.unitCode ?? 'Bu'} birimine bağlı ${barcodes} barkod da silinecek.`,
        icon: 'pi pi-trash',
        acceptProps: { label: 'Sil', severity: 'danger' },
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        accept: remove
    });
}

function addBarcode() {
    barcodeRows.value.push({ unitId: null, value: '', symbology: 0, isPrimary: false });
}

function removeBarcode(row: BarcodeRow) {
    barcodeRows.value = barcodeRows.value.filter((b) => b !== row);
}

/** Marking one barcode primary unmarks the others of the same unit. */
function makePrimary(row: BarcodeRow) {
    barcodeRows.value.filter((b) => b.unitId === row.unitId).forEach((b) => (b.isPrimary = b === row));
}

/** Fills the row with the next free barcode of its kind; an ITF-14 on a further unit is derived from the base unit's EAN-13 when there is one. */
const generating = ref<BarcodeRow | null>(null);
async function generateBarcode(row: BarcodeRow) {
    const kind = barcodeSymbologies.find((s) => s.value === row.symbology)?.api;
    if (!kind) {
        error.value = 'Barkod üretmek için önce bir tür seçin.';
        return;
    }
    error.value = '';
    generating.value = row;
    try {
        const baseEan = barcodeRows.value.find((b) => b.unitId === null && b.symbology === 1 && b.value.trim().length === 13)?.value.trim();
        const { data } = await api.post<{ value: string }>('/barcodes/next', null, {
            params: { type: kind, ...(kind === 'Itf14' && baseEan ? { fromEan13: baseEan } : {}) }
        });
        row.value = data.value;
    } catch (e) {
        error.value = apiErrorMessage(e, 'Barkod üretilemedi.');
    } finally {
        generating.value = null;
    }
}

// The label of one barcode, with the price of the unit it belongs to.
const labelsVisible = ref(false);
const labelItems = ref<LabelItem[]>([]);
function showLabel(row: BarcodeRow) {
    const f = form.value;
    const unit = unitRows.value.find((u) => u.id === row.unitId);
    labelItems.value = [
        {
            key: row.value,
            name: unit ? `${f.name} (${unit.unitCode})` : f.name,
            sku: f.sku,
            barcode: { value: row.value.trim(), symbology: row.symbology },
            price: priceWithVat((unit ? unit.salesPrice : f.salesPrice) ?? 0, f.salesVatRate ?? 0, f.priceIncludesVat),
            currency: f.currency || DEFAULT_CURRENCY
        }
    ];
    labelsVisible.value = true;
}

const unitRowsValid = computed(
    () =>
        unitRows.value.every((u) => u.unitCode && (u.multiplier ?? 0) > 0) &&
        new Set([form.value.unitCode, ...unitRows.value.map((u) => u.unitCode)]).size === unitRows.value.length + 1
);

// Stock categories from Shared (groups unmarked or marked "Stok"), shown with parent paths.
const categories = ref<{ value: string; label: string }[]>([]);
async function loadCategories() {
    if (!auth.hasPermission('shared.categories.read')) return;
    try {
        const { data } = await api.get<{ id: string; name: string; parentId: string | null }[]>('/shared/categories', {
            params: { usage: 'Stock' }
        });
        const byId = new Map(data.map((c) => [c.id, c]));
        const path = (id: string, seen = new Set<string>()): string => {
            const c = byId.get(id);
            if (!c) return '';
            if (!c.parentId || seen.has(c.parentId)) return c.name;
            seen.add(id);
            const parent = path(c.parentId, seen);
            return parent ? `${parent} / ${c.name}` : c.name;
        };
        categories.value = data.map((c) => ({ value: c.id, label: path(c.id) })).sort((a, b) => a.label.localeCompare(b.label, 'tr'));
    } catch {
        categories.value = [];
    }
}

onMounted(() => {
    loadCategories();
    load();
});
watch(() => route.params.id, () => route.name?.toString().startsWith('product-') && load());

// An exemption code only means something on a 0% sale, and a service has no stock, tariff code, serials or lots.
watch(() => form.value.salesVatRate, (rate) => rate !== 0 && (form.value.vatExemptionCode = ''));
watch(
    () => form.value.productType,
    (type) => {
        if (type === 1) {
            form.value.stockQuantity = isNew.value ? 0 : form.value.stockQuantity;
            form.value.gtip = '';
            form.value.trackSerial = false;
            form.value.trackLot = false;
        }
    }
);

async function load() {
    loading.value = true;
    error.value = '';
    serialText.value = '';
    serialGap.value = null;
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
            await loadSerialGap(data);
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Ürün yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function fill(p: Product) {
    title.value = p.name;
    unitRows.value = (p.units ?? []).map((u) => ({ ...u }));
    barcodeRows.value = (p.barcodes ?? []).map((b) => ({ unitId: b.unitId, value: b.value, symbology: b.symbology, isPrimary: b.isPrimary }));
    form.value = {
        sku: p.sku,
        name: p.name,
        name2: p.name2,
        productType: p.productType,
        categoryId: p.categoryId ?? null,
        unitCode: p.unitCode,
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
        categoryId: f.categoryId || null,
        unitCode: f.unitCode,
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
        withholdingCode: blank(f.withholdingCode),
        units: unitRows.value.map((u) => ({ id: u.id, unitCode: u.unitCode, multiplier: u.multiplier, salesPrice: u.salesPrice ?? 0, purchasePrice: u.purchasePrice ?? 0 })),
        barcodes: barcodeRows.value.filter((b) => b.value.trim()).map((b) => ({ unitId: b.unitId, value: b.value.trim(), symbology: b.symbology, isPrimary: b.isPrimary }))
    };
}

const canSave = computed(() => form.value.name.trim().length > 0 && form.value.sku.trim().length > 0 && unitRowsValid.value);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        if (isNew.value) {
            const { data } = await api.post<Product>('/products', {
                sku: form.value.sku.trim(),
                stockQuantity: bySerials.value ? openingSerials.value.length : (form.value.stockQuantity ?? 0),
                serialNumbers: bySerials.value ? openingSerials.value : [],
                ...payload()
            });
            toast.add({ severity: 'success', summary: `${data.name} kaydedildi.`, life: 3000 });
            router.replace({ name: 'product-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put<Product>(`/products/${route.params.id}`, payload());
            fill(data);
            await loadSerialGap(data);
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
            <Message v-if="serialGap" severity="warn" class="mb-4">
                Stok {{ serialGap.stockQuantity }} · satılmamış seri {{ serialGap.serialCount }} · fark
                {{ serialGap.stockQuantity - serialGap.serialCount }}. Stok hareketleri serileri kendiliğinden güncellemez; seri durumunu Seri No Takip ekranından değiştirin.
            </Message>

            <Tabs v-model:value="activeTab">
                <TabList>
                    <Tab value="general">Genel</Tab>
                    <Tab value="pricing">Fiyat ve Vergi</Tab>
                    <Tab value="units">Birimler ve Barkodlar</Tab>
                    <Tab v-if="!isNew" value="images">Görseller</Tab>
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
                            <div v-if="auth.hasPermission('shared.categories.read')" class="flex flex-col gap-2">
                                <label for="p-category" class="font-medium">Kategori</label>
                                <Select inputId="p-category" v-model="form.categoryId" :options="categories" optionLabel="label" optionValue="value" filter showClear placeholder="Kategori seçin" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-brand" class="font-medium">Marka</label>
                                <InputText id="p-brand" v-model="form.brand" maxlength="100" />
                            </div>
                            <div v-if="form.productType !== 1" class="flex flex-col gap-2">
                                <label for="p-gtip" class="font-medium">GTİP</label>
                                <InputText id="p-gtip" v-model="form.gtip" maxlength="20" placeholder="0000.00.00.00.00" />
                            </div>
                            <div v-if="isNew && !bySerials && form.productType !== 1" class="flex flex-col gap-2">
                                <label for="p-stock" class="font-medium">Başlangıç stoğu</label>
                                <InputNumber inputId="p-stock" v-model="form.stockQuantity" :min="0" fluid />
                            </div>
                            <div v-if="bySerials" class="flex flex-col gap-2 md:col-span-2">
                                <label for="p-serials" class="font-medium">Başlangıç seri numaraları</label>
                                <Textarea id="p-serials" v-model="serialText" rows="4" autoResize placeholder="Her satıra bir seri numarası" />
                                <small class="text-muted-color">Başlangıç stoğu: {{ openingSerials.length }}</small>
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
                                <Select inputId="p-currency" v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" filter :loading="currenciesLoading" fluid />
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
                                <Select inputId="p-exempt" v-model="form.vatExemptionCode" :options="exemptionOptionsFor(form.vatExemptionCode)" overlayClass="wrap-options" optionLabel="label" optionValue="value" filter showClear placeholder="Seçin (ör. 301)" :disabled="form.salesVatRate !== 0" fluid />
                                <small class="text-muted-color">Yalnızca satış KDV oranı %0 iken girilir.</small>
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="p-withholding" class="font-medium">Tevkifat kodu</label>
                                <Select inputId="p-withholding" v-model="form.withholdingCode" :options="withholdingOptionsFor(form.withholdingCode)" overlayClass="wrap-options" optionLabel="label" optionValue="value" filter showClear placeholder="Seçin (ör. 601)" fluid />
                            </div>
                        </fieldset>
                    </TabPanel>
                    <TabPanel value="units">
                        <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-6">
                            <section class="flex flex-col gap-3">
                                <div>
                                    <h3 class="text-lg font-semibold m-0">Birimler</h3>
                                    <p class="text-sm text-muted-color m-0">
                                        Temel birim <b>{{ form.unitCode }}</b> (Genel sekmesi). Koli gibi ek birimlerde çarpan, bir birimin kaç temel birim içerdiğidir; stok temel birimde tutulur.
                                    </p>
                                </div>
                                <AppDataTable v-if="unitRows.length" table-key="inventory.product-units" :columns="unitColumns" :value="unitRows" dataKey="id" default-density="small" :enable-quick-filter="false">
                                    <template #cell-unitCode="{ data }">
                                        <Select v-model="data.unitCode" :options="unitOptions" optionLabel="label" optionValue="value" filter :loading="unitsLoading" placeholder="Birim seçin" fluid />
                                    </template>
                                    <template #cell-multiplier="{ data }">
                                        <InputNumber :modelValue="data.multiplier" @update:modelValue="(v: number | null) => setMultiplier(data, v)" :min="0" :minFractionDigits="0" :maxFractionDigits="6" locale="tr-TR" fluid />
                                    </template>
                                    <template #cell-salesPrice="{ data }">
                                        <InputNumber v-model="data.salesPrice" :min="0" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR" fluid />
                                    </template>
                                    <template #cell-purchasePrice="{ data }">
                                        <InputNumber v-model="data.purchasePrice" :min="0" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR" fluid />
                                    </template>
                                    <template #trailing-columns>
                                        <Column style="width: 4rem" :reorderableColumn="false">
                                            <template #body="{ data }">
                                                <Button icon="pi pi-trash" severity="danger" text rounded aria-label="Birimi sil" @click="removeUnit(data)" />
                                            </template>
                                        </Column>
                                    </template>
                                </AppDataTable>
                                <small v-if="!unitRowsValid" class="text-red-500">Her birimin kodu ve sıfırdan büyük çarpanı olmalı; aynı birim iki kez (temel birim dahil) kullanılamaz.</small>
                                <div><Button label="Birim ekle" icon="pi pi-plus" size="small" severity="secondary" @click="addUnit" /></div>
                            </section>

                            <section class="flex flex-col gap-3">
                                <div>
                                    <h3 class="text-lg font-semibold m-0">Barkodlar</h3>
                                    <p class="text-sm text-muted-color m-0">Her birimin bir veya daha fazla barkodu olabilir; barkod şirket içinde tek ürüne ait olmalı. Her birimde bir barkod asıldır.</p>
                                </div>
                                <AppDataTable v-if="barcodeRows.length" table-key="inventory.product-barcodes" :columns="barcodeColumns" :value="barcodeRows" default-density="small" :enable-quick-filter="false">
                                    <template #cell-unitId="{ data }">
                                        <Select :modelValue="data.unitId ?? BASE_UNIT" :options="barcodeUnitOptions" optionLabel="label" optionValue="id" fluid @update:modelValue="(v: string) => (data.unitId = v === BASE_UNIT ? null : v)" />
                                    </template>
                                    <template #cell-value="{ data }">
                                        <InputText v-model="data.value" maxlength="100" fluid />
                                        <template v-if="data.symbology === 0 && gs1Hint(data.value)">
                                            <div v-if="gs1Hint(data.value)!.valid" class="mt-1">
                                                <Button :label="`Geçerli ${gs1Hint(data.value)!.label}: türü ayarla`" link size="small" class="p-0" @click="data.symbology = gs1Hint(data.value)!.symbology" />
                                            </div>
                                            <small v-else class="block mt-1 text-orange-500">{{ gs1Hint(data.value)!.label }} ise kontrol hanesi tutmuyor.</small>
                                        </template>
                                    </template>
                                    <template #cell-symbology="{ data }">
                                        <Select v-model="data.symbology" :options="barcodeSymbologies" optionLabel="label" optionValue="value" fluid />
                                    </template>
                                    <template #cell-isPrimary="{ data }">
                                        <Checkbox :modelValue="data.isPrimary" binary @update:modelValue="data.isPrimary ? (data.isPrimary = false) : makePrimary(data)" />
                                    </template>
                                    <template #trailing-columns>
                                        <Column style="width: 9rem" :reorderableColumn="false">
                                            <template #body="{ data }">
                                                <Button icon="pi pi-bolt" text rounded v-tooltip.top="'Türe göre barkod üret'" aria-label="Barkod üret" :loading="generating === data" @click="generateBarcode(data)" />
                                                <Button icon="pi pi-eye" text rounded v-tooltip.top="'Önizle / etiket'" aria-label="Önizle" :disabled="!data.value.trim()" @click="showLabel(data)" />
                                                <Button icon="pi pi-trash" severity="danger" text rounded aria-label="Barkodu sil" @click="removeBarcode(data)" />
                                            </template>
                                        </Column>
                                    </template>
                                </AppDataTable>
                                <div><Button label="Barkod ekle" icon="pi pi-plus" size="small" severity="secondary" @click="addBarcode" /></div>
                            </section>
                        </fieldset>
                    </TabPanel>
                    <TabPanel v-if="!isNew" value="images">
                        <ProductImageGallery :product-id="String(route.params.id)" :can-edit="canEdit" />
                    </TabPanel>
                </TabPanels>
            </Tabs>
        </form>
        <LabelDialog v-model:visible="labelsVisible" :items="labelItems" />
    </div>
</template>
