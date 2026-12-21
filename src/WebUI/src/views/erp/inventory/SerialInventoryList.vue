<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const serialColumns: AppTableColumn[] = [
    { key: 'productId', defaultLabel: 'Ürün', locked: true, format: (r) => String(productName(r.productId)) },
    { key: 'serialNumber', defaultLabel: 'Seri No', field: 'serialNumber', sortable: true },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => String(statusLabel(r.status)) },
    { key: 'updatedAt', defaultLabel: 'Güncelleme', format: (r) => new Date(r.updatedAt).toLocaleString('tr-TR') }
];

const toast = useToast();
const auth = useAuthStore();
const serials = ref<any[]>([]);
// Serial-tracked products whose stock and unsold serials differ.
const gaps = ref<{ productId: string; name: string; stockQuantity: number; serialCount: number }[]>([]);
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
    await Promise.all([fetchSerials(), fetchProducts(), fetchGaps()]);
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

async function fetchGaps() {
    const { data } = await api.get('/serial-inventory/stock');
    gaps.value = data.filter((g: any) => g.stockQuantity !== g.serialCount);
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
        form.value.serialNumber = '';
        await Promise.all([fetchSerials(), fetchGaps()]);
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Seri kaydedilemedi', detail: apiErrorMessage(e, 'Seri numarası kaydedilemedi.'), life: 8000 });
    } finally {
        saving.value = false;
    }
}

// Only Sold takes a serial out of the stock count, so changing a status also refreshes the differences.
async function changeStatus(serial: any, status: number) {
    try {
        const { data } = await api.put(`/serial-inventory/${serial.id}/status`, { status });
        Object.assign(serial, data);
        await fetchGaps();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Durum değiştirilemedi', detail: apiErrorMessage(e, 'Seri durumu kaydedilemedi.'), life: 8000 });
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

        <Message v-if="gaps.length" severity="warn" class="mb-4">
            <div class="font-semibold mb-1">Stok ile seri sayısı uyuşmayan ürünler</div>
            <ul class="list-disc ml-5">
                <li v-for="g in gaps" :key="g.productId">
                    {{ g.name }}: stok {{ g.stockQuantity }} · satılmamış seri {{ g.serialCount }} · fark {{ g.stockQuantity - g.serialCount }}
                </li>
            </ul>
        </Message>

        <AppDataTable table-key="inventory.serials" :columns="serialColumns" :value="serials" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 50rem">
            <template #empty><div class="text-center text-muted-color py-6">Henüz seri numarası kaydı yok.</div></template>
            <template #cell-status="{ data }">
                <Select v-if="auth.hasPermission('product.update')" :modelValue="data.status" @update:modelValue="changeStatus(data, $event)"
                    :options="statusOptions" optionLabel="label" optionValue="value" size="small" :aria-label="`${data.serialNumber} durumu`" />
                <Tag v-else :value="statusLabel(data.status)" :severity="statusSeverity(data.status)" />
            </template>
        </AppDataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" header="Seri No Kaydet" modal style="width: 28rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ürün *</label>
                <Select v-model="form.productId" :options="products" optionLabel="name" optionValue="id" placeholder="Ürün seçiniz" filter />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Seri Numarası *</label>
                <InputText v-model="form.serialNumber" />
            </div>
        </div>
        <template #footer>
            <Button label="İptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
