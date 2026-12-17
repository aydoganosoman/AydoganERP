<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const serials = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const products = ref<any[]>([]);

const statusOptions = [
    { label: 'Mevcut', value: 0 },
    { label: 'Rezerve', value: 1 },
    { label: 'Satıldı', value: 2 },
    { label: 'İade', value: 3 },
    { label: 'Hasarlı', value: 4 }
];

const form = ref({ productId: '', serialNumber: '' });

onMounted(async () => {
    await Promise.all([fetchSerials(), fetchProducts()]);
});

async function fetchSerials() {
    loading.value = true;
    try {
        const { data } = await api.get('/serial-inventory');
        serials.value = Array.isArray(data) ? data : (data.items ?? []);
    } finally {
        loading.value = false;
    }
}

async function fetchProducts() {
    // Only products whose card tracks serial numbers can have serials registered.
    const { data } = await api.get('/products', { params: { trackSerial: true, pageSize: 100 } });
    products.value = data.items;
}

async function save() {
    saving.value = true;
    try {
        await api.post('/serial-inventory', form.value);
        dialogVisible.value = false;
        await fetchSerials();
    } finally {
        saving.value = false;
    }
}

function statusLabel(s: number) {
    return statusOptions.find(o => o.value === s)?.label ?? s;
}

function statusSeverity(s: number) {
    const map: Record<number, string> = { 0: 'success', 1: 'warn', 2: 'info', 3: 'secondary', 4: 'danger' };
    return map[s] ?? 'info';
}

function productName(id: string) {
    return products.value.find(p => p.id === id)?.name ?? id;
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Seri No Takip</h2>
            <Button label="Seri No Ekle" icon="pi pi-plus" @click="dialogVisible = true" />
        </div>

        <DataTable :value="serials" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 50rem">
            <Column header="Ürün">
                <template #body="{ data }">{{ productName(data.productId) }}</template>
            </Column>
            <Column field="serialNumber" header="Seri No" sortable />
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusLabel(data.status)" :severity="statusSeverity(data.status)" />
                </template>
            </Column>
            <Column header="Guncelleme">
                <template #body="{ data }">{{ new Date(data.updatedAt).toLocaleString('tr-TR') }}</template>
            </Column>
        </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" header="Seri No Kaydet" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ürün *</label>
                <Select v-model="form.productId" :options="products" optionLabel="name" optionValue="id" placeholder="Ürün seçiniz" filter />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Seri Numarasi *</label>
                <InputText v-model="form.serialNumber" />
            </div>
        </div>
        <template #footer>
            <Button label="İptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
