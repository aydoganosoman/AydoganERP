<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const movements = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);

const movementTypeOptions = [
    { label: 'Satin Alma', value: 0 },
    { label: 'Satis', value: 1 },
    { label: 'Musteriden Iade', value: 2 },
    { label: 'Tedarikçiye Iade', value: 3 },
    { label: 'Duzeltme', value: 4 },
    { label: 'Transfer', value: 5 }
];

const form = ref({
    productId: '',
    quantity: 0,
    movementType: 0,
    referenceDocument: '',
    notes: ''
});

const products = ref<any[]>([]);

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
    const { data } = await api.get('/products');
    products.value = Array.isArray(data) ? data : (data.items ?? []);
}

function openNew() {
    form.value = { productId: '', quantity: 0, movementType: 0, referenceDocument: '', notes: '' };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        await api.post('/stock-movements', form.value);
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

        <DataTable :value="movements" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 60rem">
            <Column header="Urun">
                <template #body="{ data }">{{ productName(data.productId) }}</template>
            </Column>
            <Column header="Hareket Turu">
                <template #body="{ data }">{{ movementTypeLabel(data.movementType) }}</template>
            </Column>
            <Column field="quantity" header="Miktar" sortable>
                <template #body="{ data }">
                    <span :class="data.quantity > 0 ? 'text-green-600 font-bold' : 'text-red-600 font-bold'">
                        {{ data.quantity > 0 ? '+' : '' }}{{ data.quantity }}
                    </span>
                </template>
            </Column>
            <Column field="referenceDocument" header="Referans Belge" />
            <Column header="Tarih">
                <template #body="{ data }">{{ formatDate(data.movedAt) }}</template>
            </Column>
        </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" header="Yeni Stok Hareketi" modal style="width: 32rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Urun *</label>
                <Select v-model="form.productId" :options="products" optionLabel="name" optionValue="id" placeholder="Urun seciniz" filter />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Hareket Turu *</label>
                <Select v-model="form.movementType" :options="movementTypeOptions" optionLabel="label" optionValue="value" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Miktar * (cikis icin negatif)</label>
                <InputNumber v-model="form.quantity" showButtons />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Referans Belge</label>
                <InputText v-model="form.referenceDocument" placeholder="Fatura no, siparis no..." />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Not</label>
                <Textarea v-model="form.notes" rows="2" />
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
