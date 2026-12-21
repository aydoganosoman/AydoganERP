<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from 'vue';
import type { DataTablePageEvent, DataTableRowDoubleClickEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage, currencyOptions } from '@/lib/errors';
import { productToLookup, type Product, type ProductLookup } from '@/lib/products';
import { loadCompanyDefaults, STANDARD_COMPANY_DEFAULTS, type CompanyDefaults } from '@/lib/useCompanyDefaults';
import { DEFAULT_UNIT_CODE, useUnitCodes } from '@/lib/useUnitCodes';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const visible = defineModel<boolean>('visible', { default: false });

const props = withDefaults(
    defineProps<{
        /** When true, highlights purchasePrice; otherwise salesPrice. */
        incoming?: boolean;
        /** When false (e.g. despatch), hides the price column. */
        priced?: boolean;
    }>(),
    { incoming: false, priced: true }
);

const emit = defineEmits<{
    select: [products: ProductLookup[]];
}>();

const toast = useToast();
const auth = useAuthStore();
const { options: unitOptions, loading: unitsLoading, unitName } = useUnitCodes();

const statusOptions: { value: boolean | undefined; label: string }[] = [
    { value: true, label: 'Aktif' },
    { value: undefined, label: 'Tümü' },
    { value: false, label: 'Pasif' }
];

const pickerColumns = computed<AppTableColumn<Product>[]>(() => {
    const cols: AppTableColumn<Product>[] = [
        { key: 'sku', defaultLabel: 'Stok Kodu', width: '9rem', field: 'sku' },
        { key: 'name', defaultLabel: 'Stok Adı', locked: true, field: 'name' },
        { key: 'barcode', defaultLabel: 'Barkod', width: '11rem', filterValue: (p) => allBarcodes(p) },
        { key: 'stockQuantity', defaultLabel: 'Miktar', width: '7rem', align: 'right', field: 'stockQuantity' },
        { key: 'unitCode', defaultLabel: 'Birim', width: '7rem', format: (p) => unitName(p.unitCode) }
    ];
    if (props.priced) {
        cols.push({
            key: 'price',
            defaultLabel: props.incoming ? 'Alış Fiyatı' : 'Satış Fiyatı',
            width: '9rem',
            align: 'right',
            filterValue: (p) => String(props.incoming ? p.purchasePrice : p.salesPrice)
        });
    }
    cols.push({
        key: 'isActive',
        defaultLabel: 'Durum',
        width: '6rem',
        filterValue: (p) => (p.isActive ? 'Aktif' : 'Pasif')
    });
    return cols;
});

const items = ref<Product[]>([]);
const selected = ref<Product[]>([]);
const totalRecords = ref(0);
const page = ref(1);
const pageSize = ref(10);
const search = ref('');
const isActive = ref<boolean | undefined>(true);
const loading = ref(false);

const canCreate = computed(() => auth.hasPermission('product.create'));
const companyDefaults = ref<CompanyDefaults>({ ...STANDARD_COMPANY_DEFAULTS });

// --- Quick Product Create (+) ---
const quickCreateOpen = ref(false);
const quickSaving = ref(false);
const quickError = ref('');
const quickForm = ref({
    sku: '',
    name: '',
    barcode: '',
    unitCode: DEFAULT_UNIT_CODE,
    price: 0 as number | null,
    vatRate: 20 as number | null
});

function resetQuickForm() {
    quickError.value = '';
    quickForm.value = {
        sku: '',
        name: '',
        barcode: '',
        unitCode: companyDefaults.value.defaultUnitCode || DEFAULT_UNIT_CODE,
        price: 0,
        vatRate: companyDefaults.value.defaultVatRate ?? 20
    };
}

function toggleQuickCreate() {
    quickCreateOpen.value = !quickCreateOpen.value;
    if (quickCreateOpen.value) resetQuickForm();
}

const canSaveQuick = computed(() => quickForm.value.sku.trim().length > 0 && quickForm.value.name.trim().length > 0);

async function createQuickProduct() {
    if (!canSaveQuick.value || quickSaving.value) return;
    quickSaving.value = true;
    quickError.value = '';
    try {
        const sku = quickForm.value.sku.trim();
        const name = quickForm.value.name.trim();
        const barcode = quickForm.value.barcode.trim();
        const price = quickForm.value.price ?? 0;
        const vatRate = quickForm.value.vatRate ?? 20;

        const { data } = await api.post<Product>('/products', {
            sku,
            stockQuantity: 0,
            serialNumbers: [],
            name,
            name2: null,
            productType: 0,
            categoryId: null,
            unitCode: quickForm.value.unitCode || DEFAULT_UNIT_CODE,
            brand: null,
            gtip: null,
            description: null,
            isActive: true,
            trackSerial: false,
            trackLot: false,
            purchasePrice: props.incoming ? price : 0,
            salesPrice: props.incoming ? 0 : price,
            currency: companyDefaults.value.defaultCurrency,
            priceIncludesVat: companyDefaults.value.defaultPriceIncludesVat,
            purchaseVatRate: vatRate,
            salesVatRate: vatRate,
            vatExemptionCode: null,
            withholdingCode: null,
            units: [],
            barcodes: barcode ? [{ unitId: null, value: barcode, symbology: 0, isPrimary: true }] : []
        });

        toast.add({ severity: 'success', summary: 'Yeni stok oluşturuldu', detail: `${data.sku} · ${data.name}`, life: 3000 });
        quickCreateOpen.value = false;

        // Ensure the new active product is visible and pre-selected in the list.
        search.value = '';
        isActive.value = true;
        page.value = 1;
        await load();

        const listed = items.value.find((p) => p.id === data.id) ?? data;
        if (!selected.value.some((p) => p.id === listed.id)) {
            selected.value = [...selected.value, listed];
        }
    } catch (error) {
        quickError.value = apiErrorMessage(error, 'Stok oluşturulamadı.');
    } finally {
        quickSaving.value = false;
    }
}

// --- Product list fetching ---
let searchTimer: ReturnType<typeof setTimeout> | undefined;
let loadSeq = 0;

onUnmounted(() => clearTimeout(searchTimer));

watch(visible, async (open) => {
    if (!open) {
        clearTimeout(searchTimer);
        return;
    }
    selected.value = [];
    quickCreateOpen.value = false;
    quickError.value = '';
    page.value = 1;
    void loadCompanyDefaults().then((d) => {
        companyDefaults.value = d;
    });
    await load();
});

async function load() {
    const seq = ++loadSeq;
    loading.value = true;
    try {
        const params: Record<string, unknown> = { page: page.value, pageSize: pageSize.value };
        const q = search.value.trim();
        if (q) params.q = q;
        if (isActive.value !== undefined) params.isActive = isActive.value;

        const { data } = await api.get<{ items: Product[]; totalCount: number }>('/products', { params });
        if (seq !== loadSeq) return;
        items.value = data.items;
        totalRecords.value = data.totalCount;
    } catch (error) {
        if (seq !== loadSeq) return;
        toast.add({ severity: 'error', summary: 'Stok listesi yüklenemedi', detail: apiErrorMessage(error), life: 5000 });
    } finally {
        if (seq === loadSeq) loading.value = false;
    }
}

function reloadFromFirstPage() {
    page.value = 1;
    void load();
}

function onSearch() {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(reloadFromFirstPage, 250);
}

function onPage(event: DataTablePageEvent) {
    page.value = event.page + 1;
    pageSize.value = event.rows;
    void load();
}

// --- Selection & formatting helpers ---
function primaryBarcode(p: Product): string {
    return p.barcode || p.barcodes?.find((b) => b.isPrimary)?.value || p.barcodes?.[0]?.value || '';
}

function allBarcodes(p: Product): string {
    return (p.barcodes ?? []).map((b) => `${p.units?.find((u) => u.id === b.unitId)?.unitCode ?? p.unitCode}: ${b.value}`).join('\n');
}

function formatQuantity(value: number): string {
    return new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 4 }).format(value);
}

function formatMoney(value: number, currency: number): string {
    const code = currencyOptions.find((c) => c.value === currency)?.label ?? 'TRY';
    return new Intl.NumberFormat('tr-TR', { style: 'currency', currency: code }).format(value);
}

function onRowDblClick(event: DataTableRowDoubleClickEvent) {
    emit('select', [productToLookup(event.data as Product)]);
    visible.value = false;
}

function confirmSelection() {
    if (selected.value.length === 0) return;
    emit('select', selected.value.map(productToLookup));
    visible.value = false;
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Stok Listesi" modal style="width: 72rem; max-width: 95vw">
        <div class="flex flex-col gap-3">
            <!-- Top filter & quick-add bar -->
            <div class="flex flex-wrap items-center gap-2">
                <IconField class="flex-1 min-w-60">
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="search" placeholder="Stok kodu, adı veya barkod ara..." fluid aria-label="Stok ara" @input="onSearch" />
                </IconField>
                <SelectButton
                    v-model="isActive"
                    :options="statusOptions"
                    optionLabel="label"
                    optionValue="value"
                    :allowEmpty="false"
                    aria-label="Durum filtresi"
                    @change="reloadFromFirstPage"
                />
                <Button
                    v-if="canCreate"
                    :icon="quickCreateOpen ? 'pi pi-minus' : 'pi pi-plus'"
                    :severity="quickCreateOpen ? 'secondary' : 'primary'"
                    :outlined="quickCreateOpen"
                    v-tooltip.top="'Hızlı Yeni Stok Ekle'"
                    aria-label="Hızlı Yeni Stok Ekle"
                    @click="toggleQuickCreate"
                />
            </div>

            <!-- Compact Quick Product Create mini-form -->
            <form
                v-if="quickCreateOpen"
                class="rounded-border border border-surface bg-surface-50 dark:bg-surface-900 p-3 flex flex-col gap-3"
                @submit.prevent="createQuickProduct"
            >
                <div class="flex items-center justify-between">
                    <span class="font-semibold text-sm">Hızlı Yeni Stok Ekle</span>
                    <Button icon="pi pi-times" text rounded size="small" severity="secondary" aria-label="Kapat" @click="quickCreateOpen = false" />
                </div>

                <Message v-if="quickError" severity="error" size="small">{{ quickError }}</Message>

                <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-6 gap-2 items-end">
                    <div class="flex flex-col gap-1">
                        <label for="qp-sku" class="text-xs font-medium field-required">Stok Kodu</label>
                        <InputText id="qp-sku" v-model="quickForm.sku" maxlength="50" size="small" fluid placeholder="Örn. STK-001" />
                    </div>
                    <div class="flex flex-col gap-1 lg:col-span-2">
                        <label for="qp-name" class="text-xs font-medium field-required">Stok Adı</label>
                        <InputText id="qp-name" v-model="quickForm.name" maxlength="150" size="small" fluid placeholder="Ürün veya hizmet adı" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label for="qp-barcode" class="text-xs font-medium">Barkod</label>
                        <InputText id="qp-barcode" v-model="quickForm.barcode" maxlength="100" size="small" fluid placeholder="Opsiyonel" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label for="qp-unit" class="text-xs font-medium">Birim</label>
                        <Select
                            inputId="qp-unit"
                            v-model="quickForm.unitCode"
                            :options="unitOptions"
                            optionLabel="label"
                            optionValue="value"
                            filter
                            :loading="unitsLoading"
                            size="small"
                            fluid
                        />
                    </div>
                    <div class="grid grid-cols-2 gap-2">
                        <div class="flex flex-col gap-1">
                            <label for="qp-price" class="text-xs font-medium">{{ incoming ? 'Alış Fiyatı' : 'Satış Fiyatı' }}</label>
                            <InputNumber
                                inputId="qp-price"
                                v-model="quickForm.price"
                                :min="0"
                                :minFractionDigits="2"
                                :maxFractionDigits="2"
                                locale="tr-TR"
                                size="small"
                                fluid
                            />
                        </div>
                        <div class="flex flex-col gap-1">
                            <label for="qp-vat" class="text-xs font-medium">KDV %</label>
                            <InputNumber
                                inputId="qp-vat"
                                v-model="quickForm.vatRate"
                                prefix="%"
                                :min="0"
                                :max="100"
                                :maxFractionDigits="2"
                                locale="tr-TR"
                                size="small"
                                fluid
                            />
                        </div>
                    </div>
                </div>

                <div class="flex justify-end gap-2">
                    <Button label="İptal" text size="small" severity="secondary" @click="quickCreateOpen = false" />
                    <Button type="submit" label="Kaydet ve Seç" icon="pi pi-check" size="small" :loading="quickSaving" :disabled="!canSaveQuick" />
                </div>
            </form>

            <!-- Product DataTable -->
            <AppDataTable
                table-key="finance.product-picker"
                :columns="pickerColumns"
                v-model:selection="selected"
                :value="items"
                dataKey="id"
                default-density="small"
                :loading="loading"
                lazy
                paginator
                :rows="pageSize"
                :totalRecords="totalRecords"
                :first="(page - 1) * pageSize"
                :rowsPerPageOptions="[10, 25, 50]"
                rowHover
                class="cursor-pointer"
                currentPageReportTemplate="{totalRecords} kayıttan {first}-{last}"
                paginatorTemplate="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport"
                @page="onPage"
                @row-dblclick="onRowDblClick"
            >
                <template #empty>
                    <div class="text-center text-muted-color py-6">Kriterlere uygun stok bulunamadı.</div>
                </template>
                <template #leading-columns>
                    <Column selectionMode="multiple" headerStyle="width: 3rem" :reorderableColumn="false" />
                </template>
                <template #cell-sku="{ data }">
                    <span class="font-mono text-sm">{{ data.sku }}</span>
                </template>
                <template #cell-name="{ data }">
                    <div class="font-medium">{{ data.name }}</div>
                    <div v-if="data.name2" class="text-xs text-muted-color">{{ data.name2 }}</div>
                </template>
                <template #cell-barcode="{ data }">
                    <span v-if="primaryBarcode(data)" class="font-mono text-xs">{{ primaryBarcode(data) }}</span>
                    <span v-else class="text-muted-color">-</span>
                    <Tag
                        v-if="(data.barcodes?.length ?? 0) > 1"
                        v-tooltip.top="allBarcodes(data)"
                        :value="`+${data.barcodes.length - 1}`"
                        severity="secondary"
                        class="ml-1 text-xs"
                    />
                </template>
                <template #cell-stockQuantity="{ data }">
                    <span v-if="data.productType === 1" class="text-muted-color">—</span>
                    <span v-else :class="{ 'text-red-500 font-medium': data.stockQuantity < 0 }">{{ formatQuantity(data.stockQuantity) }}</span>
                </template>
                <template #cell-price="{ data }">
                    <span class="font-medium">{{ formatMoney(incoming ? data.purchasePrice : data.salesPrice, data.currency) }}</span>
                </template>
                <template #cell-isActive="{ data }">
                    <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
                </template>
            </AppDataTable>
        </div>

        <template #footer>
            <div class="flex items-center justify-between w-full gap-3">
                <span class="text-sm text-muted-color">
                    <template v-if="selected.length > 0">
                        <strong class="text-color">{{ selected.length }}</strong> ürün seçildi
                    </template>
                    <template v-else> Çift tıklayarak tek ürün, işaretleyerek çoklu ürün ekleyebilirsiniz. </template>
                </span>
                <div class="flex gap-2">
                    <Button label="Kapat" severity="secondary" text @click="visible = false" />
                    <Button label="Seçilenleri Ekle" icon="pi pi-check" :disabled="selected.length === 0" @click="confirmSelection" />
                </div>
            </div>
        </template>
    </Dialog>
</template>
