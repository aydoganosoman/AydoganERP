<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import api from '@/lib/axios';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const movementColumns: AppTableColumn[] = [
    { key: 'productId', defaultLabel: 'Ürün', locked: true, format: (r) => String(productName(r.productId)) },
    { key: 'movementType', defaultLabel: 'Hareket Türü', format: (r) => String(movementTypeLabel(r.movementType)) },
    { key: 'quantity', defaultLabel: 'Miktar', field: 'quantity', sortable: true },
    { key: 'referenceDocument', defaultLabel: 'Referans Belge', field: 'referenceDocument' },
    { key: 'movedAt', defaultLabel: 'Tarih', format: (r) => formatDate(r.movedAt) }
];

const movements = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);

const movementTypeOptions = [
    { label: 'Satın Alma', value: 0 },
    { label: 'Satış', value: 1 },
    { label: 'Müşteriden İade', value: 2 },
    { label: 'Tedarikçiye İade', value: 3 },
    { label: 'Düzeltme', value: 4 },
    { label: 'Transfer', value: 5 },
    { label: 'Açılış', value: 6 }
];
// The open stock is written by the system; a manual movement cannot be one.
const manualTypeOptions = movementTypeOptions.filter((o) => o.value !== 6);

// datetime-local works in local time; the API takes and gives UTC.
function toLocalInput(value: Date) {
    return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

const form = ref({
    productId: '',
    quantity: 0,
    unitCode: null as string | null,
    movementType: 0,
    referenceDocument: '',
    notes: '',
    movedAt: toLocalInput(new Date())
});

const products = ref<any[]>([]);

// Adjustments and transfers go either way, so their sign is typed; every other type has one direction.
const signedType = computed(() => form.value.movementType === 4 || form.value.movementType === 5);
const directionHint = computed(() =>
    form.value.movementType === 1 || form.value.movementType === 3 ? 'Miktarı pozitif girin, stoktan düşer.' : 'Miktarı pozitif girin, stoğa eklenir.'
);

/** The base unit first, then the product's further units, for the unit picker. */
const unitOptions = computed(() => {
    const product = products.value.find((p) => p.id === form.value.productId);
    if (!product) return [];
    return [
        { code: null as string | null, label: `${product.unitCode} (temel birim)` },
        ...(product.units ?? []).map((u: any) => ({ code: u.unitCode as string | null, label: `${u.unitCode} (1 = ${u.multiplier} ${product.unitCode})` }))
    ];
});

onMounted(async () => {
    await Promise.all([fetchMovements(), fetchProducts()]);
});

async function fetchMovements() {
    loading.value = true;
    try {
        const { data } = await api.get('/stock-movements');
        movements.value = Array.isArray(data) ? data : (data.items ?? []);
    } finally {
        loading.value = false;
    }
}

async function fetchProducts() {
    const { data } = await api.get('/products', { params: { pageSize: 100 } });
    // A service has no stock to move.
    products.value = data.items.filter((p: any) => p.productType === 0);
}

function openNew() {
    form.value = { productId: '', quantity: 0, unitCode: null, movementType: 0, referenceDocument: '', notes: '', movedAt: toLocalInput(new Date()) };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        await api.post('/stock-movements', { ...form.value, movedAt: form.value.movedAt ? new Date(form.value.movedAt).toISOString() : null });
        dialogVisible.value = false;
        await fetchMovements();
    } finally {
        saving.value = false;
    }
}

function movementTypeLabel(type: number) {
    return movementTypeOptions.find(o => o.value === type)?.label ?? type;
}

function formatDate(d: string) {
    return new Date(d).toLocaleString('tr-TR');
}

function productName(id: string) {
    return products.value.find(p => p.id === id)?.name ?? id;
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Stok Hareketleri</h2>
            <Button label="Yeni Hareket" icon="pi pi-plus" @click="openNew" />
        </div>

        <AppDataTable table-key="inventory.stock-movements" :columns="movementColumns" :value="movements" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 60rem">
            <template #empty><div class="text-center text-muted-color py-6">Henüz stok hareketi yok.</div></template>
            <template #cell-quantity="{ data }">
                <span :class="data.quantity > 0 ? 'text-green-600 font-bold' : 'text-red-600 font-bold'">
                    {{ data.quantity > 0 ? '+' : '' }}{{ data.quantity }}<span v-if="data.unitCode" class="font-normal text-muted-color"> ({{ data.unitQuantity }} {{ data.unitCode }})</span>
                </span>
            </template>
        </AppDataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" header="Yeni Stok Hareketi" modal style="width: 32rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ürün *</label>
                <Select v-model="form.productId" :options="products" optionLabel="name" optionValue="id" placeholder="Ürün seçiniz" filter @change="form.unitCode = null" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Hareket Türü *</label>
                <Select v-model="form.movementType" :options="manualTypeOptions" optionLabel="label" optionValue="value" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Miktar *{{ signedType ? ' (çıkış için negatif)' : '' }}</label>
                <InputNumber v-model="form.quantity" :minFractionDigits="0" :maxFractionDigits="4" showButtons />
                <small class="text-muted-color">{{ signedType ? 'Düzeltme ve transferde yönü işaret belirler.' : directionHint }}</small>
            </div>
            <div v-if="unitOptions.length > 1" class="flex flex-col gap-1">
                <label class="font-semibold">Birim</label>
                <Select v-model="form.unitCode" :options="unitOptions" optionLabel="label" optionValue="code" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Hareket Tarihi</label>
                <InputText v-model="form.movedAt" type="datetime-local" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Referans Belge</label>
                <InputText v-model="form.referenceDocument" placeholder="Fatura no, sipariş no..." />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Not</label>
                <Textarea v-model="form.notes" rows="2" />
            </div>
        </div>
        <template #footer>
            <Button label="İptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
