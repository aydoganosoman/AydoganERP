<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTablePageEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';
import LabelDialog from '@/components/inventory/LabelDialog.vue';
import { priceWithVat, type LabelItem } from '@/lib/labels';
import { apiErrorMessage, currencyOptions } from '@/lib/errors';
import type { Product } from '@/lib/products';
import { useUnitCodes } from '@/lib/useUnitCodes';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const { unitName } = useUnitCodes();

const statusOptions = [
    { value: true, label: 'Aktif' },
    { value: false, label: 'Pasif' },
    { value: null, label: 'Tümü' }
];

const products = ref<Product[]>([]);
const total = ref(0);
const page = ref(1);
const pageSize = ref(20);
const search = ref('');
const categoryId = ref<string | null>(null);
const isActive = ref<boolean | null>(true);
const categories = ref<{ value: string; label: string }[]>([]);
const categoryNameMap = ref(new Map<string, string>());
const loading = ref(true);
// Kept across pages, so products can be picked from more than one.
const selected = ref<Product[]>([]);
const labelsVisible = ref(false);
const labelItems = ref<LabelItem[]>([]);

/** Every barcode of a product with the unit it belongs to, one per line. */
function allBarcodes(p: Product) {
    return p.barcodes.map((b) => `${p.units.find((u) => u.id === b.unitId)?.unitCode ?? p.unitCode}: ${b.value}`).join('\n');
}

function quantity(value: number) {
    return new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 4 }).format(value);
}

function money(value: number, currency: number) {
    const code = currencyOptions.find((c) => c.value === currency)?.label ?? 'TRY';
    return new Intl.NumberFormat('tr-TR', { style: 'currency', currency: code }).format(value);
}

const columns = computed<AppTableColumn<Product>[]>(() => [
    { key: 'sku', defaultLabel: 'Stok Kodu', width: '10rem', field: 'sku' },
    {
        key: 'name',
        defaultLabel: 'Stok Adı',
        locked: true,
        minWidth: '14rem',
        field: 'name',
        filterValue: (row) => `${row.name} ${row.name2 ?? ''}`
    },
    ...(auth.hasPermission('shared.categories.read')
        ? [{ key: 'category', defaultLabel: 'Kategori', format: (row: Product) => (row.categoryId && categoryNameMap.value.get(row.categoryId)) || '-' }]
        : []),
    { key: 'unit', defaultLabel: 'Birim', format: (row) => unitName(row.unitCode) },
    {
        key: 'stockQuantity',
        defaultLabel: 'Mevcut Stok',
        align: 'right',
        format: (row) => (row.productType === 1 ? '—' : quantity(row.stockQuantity))
    },
    { key: 'purchasePrice', defaultLabel: 'Alış Fiyatı', align: 'right', format: (row) => money(row.purchasePrice, row.currency) },
    { key: 'salesPrice', defaultLabel: 'Satış Fiyatı', align: 'right', format: (row) => money(row.salesPrice, row.currency) },
    { key: 'salesVatRate', defaultLabel: 'Satış KDV %', align: 'right', format: (row) => `%${row.salesVatRate}` },
    {
        key: 'barcode',
        defaultLabel: 'Barkod',
        field: 'barcode',
        filterValue: (row) => `${row.barcode ?? ''} ${allBarcodes(row)}`
    },
    { key: 'isActive', defaultLabel: 'Durum', format: (row) => (row.isActive ? 'Aktif' : 'Pasif') }
]);

function openLabels() {
    labelItems.value = selected.value.map((p) => {
        // The base unit's primary barcode, which the API lists first.
        const barcode = p.barcodes.find((b) => b.unitId === null) ?? null;
        return {
            key: p.id,
            name: p.name,
            sku: p.sku,
            barcode,
            price: priceWithVat(p.salesPrice, p.salesVatRate, p.priceIncludesVat),
            currency: currencyOptions.find((c) => c.value === p.currency)?.label ?? 'TRY'
        };
    });
    labelsVisible.value = true;
}
let searchTimer: ReturnType<typeof setTimeout> | undefined;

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
        const items = data.map((c) => ({ value: c.id, label: path(c.id) })).sort((a, b) => a.label.localeCompare(b.label, 'tr'));
        categories.value = items;
        categoryNameMap.value = new Map(items.map((c) => [c.value, c.label]));
    } catch {
        categories.value = [];
        categoryNameMap.value = new Map();
    }
}

onMounted(() => {
    loadCategories();
    load();
});

async function load() {
    loading.value = true;
    try {
        const params: Record<string, unknown> = { page: page.value, pageSize: pageSize.value };
        if (search.value.trim()) params.q = search.value.trim();
        if (categoryId.value) params.categoryId = categoryId.value;
        if (isActive.value !== null) params.isActive = isActive.value;
        const { data } = await api.get('/products', { params });
        products.value = data.items;
        total.value = data.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Ürünler yüklenemedi', detail: apiErrorMessage(error), life: 6000 });
    } finally {
        loading.value = false;
    }
}

function reloadFromFirstPage() {
    page.value = 1;
    load();
}

function onSearch() {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(reloadFromFirstPage, 300);
}

function onPage(event: DataTablePageEvent) {
    page.value = event.page + 1;
    pageSize.value = event.rows;
    load();
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold m-0">Ürünler</h2>
            <div class="flex gap-2">
                <Button v-if="selected.length" :label="`Etiket yazdır (${selected.length})`" icon="pi pi-print" severity="secondary" @click="openLabels" />
                <Button v-if="auth.hasPermission('product.create')" label="Yeni Ürün" icon="pi pi-plus" @click="router.push({ name: 'product-new' })" />
            </div>
        </div>

        <div class="flex flex-wrap items-center gap-3 mb-4">
            <IconField class="flex-1 min-w-64">
                <InputIcon class="pi pi-search" />
                <InputText v-model="search" placeholder="Stok kodu, ad veya barkod ara" fluid aria-label="Ürün ara" @input="onSearch" />
            </IconField>
            <Select
                v-if="auth.hasPermission('shared.categories.read') && categories.length"
                v-model="categoryId"
                :options="categories"
                optionLabel="label"
                optionValue="value"
                filter
                showClear
                placeholder="Tüm kategoriler"
                aria-label="Kategori filtresi"
                class="min-w-52"
                @change="reloadFromFirstPage"
            />
            <SelectButton v-model="isActive" :options="statusOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" @change="reloadFromFirstPage" />
        </div>

        <AppDataTable
            v-model:selection="selected"
            table-key="inventory.products"
            :columns="columns"
            :value="products"
            :loading="loading"
            lazy
            paginator
            :rows="pageSize"
            :rowsPerPageOptions="[10, 20, 50, 100]"
            :totalRecords="total"
            :first="(page - 1) * pageSize"
            dataKey="id"
            rowHover
            class="cursor-pointer"
            tableStyle="min-width: 60rem"
            currentPageReportTemplate="{totalRecords} kayıttan {first}-{last}"
            paginatorTemplate="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport"
            @page="onPage"
            @row-click="(e) => router.push({ name: 'product-detail', params: { id: e.data.id } })"
        >
            <template #empty><div class="text-center text-muted-color py-6">Ürün bulunamadı.</div></template>
            <template #leading-columns>
                <Column selectionMode="multiple" style="width: 3rem" :reorderableColumn="false" />
            </template>
            <template #cell-name="{ data }">
                <div class="font-medium">{{ data.name }}</div>
                <div v-if="data.name2" class="text-sm text-muted-color">{{ data.name2 }}</div>
            </template>
            <template #cell-stockQuantity="{ data }">
                <span v-if="data.productType === 1" class="text-muted-color">—</span>
                <span v-else :class="{ 'text-red-500 font-medium': data.stockQuantity < 0 }">{{ quantity(data.stockQuantity) }}</span>
            </template>
            <template #cell-barcode="{ data }">
                {{ data.barcode || '-' }}
                <Tag v-if="data.barcodes.length > 1" v-tooltip.left="allBarcodes(data)" :value="`+${data.barcodes.length - 1}`" severity="secondary" class="ml-1" tabindex="0" :aria-label="allBarcodes(data)" />
            </template>
            <template #cell-isActive="{ data }">
                <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
            </template>
        </AppDataTable>

        <LabelDialog v-model:visible="labelsVisible" :items="labelItems" />
    </div>
</template>
