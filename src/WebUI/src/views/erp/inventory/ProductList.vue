<script setup lang="ts">
import { ref, onMounted } from 'vue';
import api from '@/lib/axios';

const products = ref<any[]>([]);
const loading = ref(true);
const dialogVisible = ref(false);
const saving = ref(false);
const editingProduct = ref<any>(null);

const productTypeOptions = [
    { label: 'Fiziksel Urun', value: 0 },
    { label: 'Hizmet', value: 1 }
];

const form = ref({
    name: '',
    sku: '',
    description: '',
    barcode: '',
    unit: '',
    productType: 0,
    price: 0,
    stockQuantity: 0,
    isActive: true
});

onMounted(fetchProducts);

async function fetchProducts() {
    loading.value = true;
    try {
        const { data } = await api.get('/products');
        products.value = Array.isArray(data) ? data : (data.items ?? []);
    } finally {
        loading.value = false;
    }
}

function openNew() {
    editingProduct.value = null;
    form.value = { name: '', sku: '', description: '', barcode: '', unit: '', productType: 0, price: 0, stockQuantity: 0, isActive: true };
    dialogVisible.value = true;
}

function openEdit(product: any) {
    editingProduct.value = product;
    form.value = {
        name: product.name,
        sku: product.sku,
        description: product.description ?? '',
        barcode: product.barcode ?? '',
        unit: product.unit ?? '',
        productType: product.productType,
        price: product.price,
        stockQuantity: product.stockQuantity,
        isActive: product.isActive
    };
    dialogVisible.value = true;
}

async function save() {
    saving.value = true;
    try {
        if (editingProduct.value) {
            await api.put(`/products/${editingProduct.value.id}`, form.value);
        } else {
            await api.post('/products', form.value);
        }
        dialogVisible.value = false;
        await fetchProducts();
    } finally {
        saving.value = false;
    }
}

function productTypeLabel(type: number) {
    return type === 1 ? 'Hizmet' : 'Fiziksel Urun';
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold">Urunler</h2>
            <Button label="Yeni Urun" icon="pi pi-plus" @click="openNew" />
        </div>

        <DataTable :value="products" :loading="loading" paginator :rows="20" dataKey="id" tableStyle="min-width: 60rem">
            <Column field="name" header="Urun Adi" sortable />
            <Column field="sku" header="SKU" sortable />
            <Column field="barcode" header="Barkod" />
            <Column field="unit" header="Birim" />
            <Column header="Tur">
                <template #body="{ data }">{{ productTypeLabel(data.productType) }}</template>
            </Column>
            <Column field="price" header="Fiyat" sortable>
                <template #body="{ data }">{{ data.price.toFixed(2) }} ₺</template>
            </Column>
            <Column field="stockQuantity" header="Stok" sortable />
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="data.isActive ? 'Aktif' : 'Pasif'" :severity="data.isActive ? 'success' : 'secondary'" />
                </template>
            </Column>
            <Column header="Islemler" style="width: 8rem">
                <template #body="{ data }">
                    <Button icon="pi pi-pencil" text rounded @click="openEdit(data)" />
                </template>
            </Column>
        </DataTable>
    </div>

    <Dialog v-model:visible="dialogVisible" :header="editingProduct ? 'Urun Duzenle' : 'Yeni Urun'" modal style="width: 36rem">
        <div class="flex flex-col gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Urun Adi *</label>
                <InputText v-model="form.name" />
            </div>
            <div class="flex gap-3">
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">SKU *</label>
                    <InputText v-model="form.sku" :disabled="!!editingProduct" />
                </div>
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">Barkod</label>
                    <InputText v-model="form.barcode" />
                </div>
            </div>
            <div class="flex gap-3">
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">Birim</label>
                    <InputText v-model="form.unit" placeholder="adet, kg, lt..." />
                </div>
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">Tur</label>
                    <Select v-model="form.productType" :options="productTypeOptions" optionLabel="label" optionValue="value" />
                </div>
            </div>
            <div class="flex gap-3">
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">Fiyat (₺) *</label>
                    <InputNumber v-model="form.price" :minFractionDigits="2" :maxFractionDigits="2" />
                </div>
                <div class="flex flex-col gap-1 flex-1">
                    <label class="font-semibold">Baslangic Stok</label>
                    <InputNumber v-model="form.stockQuantity" :disabled="!!editingProduct" />
                </div>
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Aciklama</label>
                <Textarea v-model="form.description" rows="2" />
            </div>
            <div class="flex items-center gap-2" v-if="editingProduct">
                <Checkbox v-model="form.isActive" :binary="true" inputId="isActive" />
                <label for="isActive">Aktif</label>
            </div>
        </div>
        <template #footer>
            <Button label="Iptal" text @click="dialogVisible = false" />
            <Button label="Kaydet" icon="pi pi-check" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
