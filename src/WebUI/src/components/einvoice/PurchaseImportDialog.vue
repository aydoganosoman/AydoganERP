<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import type { AutoCompleteCompleteEvent } from 'primevue/autocomplete';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import { lookupCustomers, type CustomerLookup } from '@/lib/customers';
import { lookupProduct, type ProductLookup } from '@/lib/products';
import { errorMessage, formatMoney, type IncomingInvoice, type PurchasePreview, type PurchaseRecordResult } from '@/lib/einvoice';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const purchaseImportColumns: AppTableColumn[] = [
    { key: 'description', defaultLabel: 'Faturadaki kalem', locked: true, field: 'description' },
    { key: 'product', defaultLabel: 'Bizdeki ürün', width: '22rem' },
    { key: 'noProduct', defaultLabel: 'Ürünsüz (hizmet/gider)', width: '9rem' }
];

// Records a received invoice as a purchase invoice: the supplier's card and each line's product are settled here
// first. A line left unmatched keeps the purchase invoice a draft.
const props = defineProps<{ invoice: IncomingInvoice | null }>();
const emit = defineEmits<{ close: []; recorded: [result: PurchaseRecordResult] }>();

const toast = useToast();
const auth = useAuthStore();

type Line = PurchasePreview['lines'][number] & { product: ProductLookup | string | null };

const preview = ref<PurchasePreview | null>(null);
const lines = ref<Line[]>([]);
const supplier = ref<CustomerLookup | null>(null);
const supplierChecked = ref(false);
const loading = ref(false);
const saving = ref(false);
const creating = ref(false);
const suggestions = ref<ProductLookup[]>([]);

const unmatched = computed(() => lines.value.filter((l) => !l.noProduct && !l.productId).length);
const canCreateSupplier = computed(() => auth.hasPermission('customer.create') && !!preview.value?.supplier.taxNumber);

watch(() => props.invoice?.id, load);

async function load() {
    preview.value = null;
    lines.value = [];
    supplier.value = null;
    supplierChecked.value = false;
    const id = props.invoice?.id;
    if (!id) return;

    loading.value = true;
    try {
        const { data } = await api.get<PurchasePreview>(`/einvoice/inbox/${id}/purchase`);
        if (props.invoice?.id !== id) return;
        preview.value = data;
        const products = await knownProducts(data);
        lines.value = data.lines.map((l) => ({ ...l, product: (l.productId && products.get(l.productId)) || null }));
        await findSupplier();
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Fatura okunamadı', detail: errorMessage(error), life: 6000 });
        emit('close');
    } finally {
        loading.value = false;
    }
}

// The remembered products by id, so their names show. One that cannot be read stays linked: only the user takes a
// match back, since saving a line without one makes the server forget it.
async function knownProducts(data: PurchasePreview) {
    const found = new Map<string, ProductLookup>();
    for (const id of new Set(data.lines.map((l) => l.productId))) {
        if (!id) continue;
        found.set(id, (await lookupProduct(id)) ?? ({ id, name: 'Hatırlanan ürün (adı okunamadı)', sku: '', unitCode: '', units: [] } as unknown as ProductLookup));
    }
    return found;
}

// Stock moves only in a unit the product card has.
function unitMissing(line: Line) {
    const product = line.product;
    return !!product && typeof product === 'object' && !!product.unitCode && !!line.unitCode && line.unitCode !== product.unitCode && !product.units.some((u) => u.unitCode === line.unitCode);
}

async function findSupplier() {
    const taxNumber = preview.value?.supplier.taxNumber;
    if (!taxNumber || !auth.hasPermission('customer.read')) return;
    try {
        const matches = await lookupCustomers({ q: taxNumber });
        supplier.value = matches.find((c) => c.taxNumber === taxNumber) ?? null;
        supplierChecked.value = true;
    } catch {
        supplierChecked.value = false;
    }
}

async function createSupplier() {
    const seller = preview.value!.supplier;
    creating.value = true;
    try {
        const { data: next } = await api.get<{ code: string }>('/customers/next-code');
        const person = seller.taxNumber!.length === 11;
        const name = seller.name ?? seller.taxNumber!;
        const words = name.trim().split(/\s+/);
        await api.post('/customers', {
            code: next.code,
            customerName: name,
            name: person ? words.slice(0, -1).join(' ') || name : null,
            surName: person && words.length > 1 ? words.at(-1) : null,
            type: 1,
            partyType: person ? 1 : 2,
            taxNumber: seller.taxNumber,
            taxOffice: seller.taxOffice,
            email: seller.email,
            phone: seller.phone,
            addressLine: [seller.addressLine, seller.district, seller.city].filter(Boolean).join(' ').slice(0, 500) || null
        });
        await findSupplier();
        toast.add({ severity: 'success', summary: 'Tedarikçi cari kartı açıldı', detail: `${next.code} · ${name}`, life: 4000 });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Cari açılamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        creating.value = false;
    }
}

async function searchProducts(event: AutoCompleteCompleteEvent) {
    try {
        suggestions.value = (await api.get<ProductLookup[]>('/products/lookup', { params: { q: event.query.trim() || undefined } })).data;
    } catch {
        suggestions.value = [];
    }
}

function setProduct(line: Line, value: ProductLookup | string | null) {
    line.product = value;
    line.productId = value && typeof value === 'object' ? value.id : null;
}

function setNoProduct(line: Line, value: boolean) {
    line.noProduct = value;
    if (value) setProduct(line, null);
}

async function save() {
    const id = props.invoice!.id;
    saving.value = true;
    try {
        const { data } = await api.post<PurchaseRecordResult>(`/einvoice/inbox/${id}/purchase`, {
            customerId: supplier.value?.id ?? null,
            lines: lines.value.map((l) => ({ lineNumber: l.lineNumber, productId: l.productId, noProduct: l.noProduct }))
        });
        emit('recorded', data);
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Alış faturası kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog :visible="!!invoice" modal header="Alış faturası olarak kaydet" :style="{ width: '60rem' }" :breakpoints="{ '1100px': '95vw' }"
        @update:visible="(v: boolean) => !v && emit('close')">
        <div v-if="loading" class="text-center text-muted-color py-6"><i class="pi pi-spin pi-spinner mr-2" />Fatura okunuyor…</div>
        <template v-else-if="preview">
            <div class="mb-3">
                <b>{{ invoice?.documentNumber }}</b> · {{ preview.supplier.name }} ({{ preview.supplier.taxNumber }})
            </div>

            <Message v-if="supplier" severity="success" class="mb-4">Cari: {{ supplier.code }} · {{ supplier.name }}</Message>
            <Message v-else-if="supplierChecked" severity="warn" class="mb-4">
                <div class="flex flex-wrap items-center gap-3">
                    <span>Bu tedarikçi kayıtlı değil. Cari kartı açılsın mı? Açmadan kaydederseniz fatura bir cariye bağlanmaz.</span>
                    <Button v-if="canCreateSupplier" label="Evet, cari aç" icon="pi pi-user-plus" size="small" :loading="creating" @click="createSupplier" />
                </div>
            </Message>

            <AppDataTable table-key="einvoice.purchase-import-lines" :columns="purchaseImportColumns" :value="lines" dataKey="lineNumber" default-density="small" :enable-quick-filter="false">
                <template #cell-description="{ data }">
                    <div>{{ data.description }}</div>
                    <div class="text-xs text-muted-color">
                        <template v-if="data.productCode">Satıcı kodu {{ data.productCode }} · </template>
                        {{ data.quantity }} {{ data.unitCode }} × {{ formatMoney(data.unitPrice, invoice?.currency ?? 'TRY') }}
                    </div>
                </template>
                <template #cell-product="{ data }">
                    <AutoComplete :modelValue="data.product" @update:modelValue="setProduct(data, $event)" :suggestions="suggestions" optionLabel="name"
                        :delay="250" :disabled="data.noProduct" dropdown forceSelection fluid placeholder="Ürün arayın" :aria-label="`${data.description} için ürün`"
                        @complete="searchProducts">
                        <template #option="{ option }">
                            <div class="flex justify-between gap-3 w-full">
                                <span>{{ option.name }}</span>
                                <span class="text-sm text-muted-color">{{ option.sku }}</span>
                            </div>
                        </template>
                    </AutoComplete>
                    <small v-if="unitMissing(data)" class="text-orange-500">
                        Ürün kartında {{ data.unitCode }} birimi yok; stok hareketi oluşmaz. Birimi ürün kartına ekleyin.
                    </small>
                </template>
                <template #cell-noProduct="{ data }">
                    <Checkbox :modelValue="data.noProduct" binary :aria-label="`${data.description} ürünsüz`" @update:modelValue="setNoProduct(data, $event)" />
                </template>
            </AppDataTable>

            <div class="text-sm text-muted-color mt-3">
                Ürün sistemde yoksa önce
                <router-link to="/inventory/products/new" target="_blank" class="text-primary">yeni ürün açın</router-link>,
                sonra burada arayıp eşleştirin. Eşleştirme bu tedarikçi için hatırlanır.
            </div>
            <Message v-if="unmatched" severity="info" class="mt-3">
                {{ unmatched }} kalem eşleşmedi: fatura taslak olarak kaydedilir ve stok hareketi henüz oluşmaz.
            </Message>
        </template>

        <template #footer>
            <Button label="Vazgeç" text @click="emit('close')" />
            <Button :label="unmatched ? 'Taslak kaydet' : 'Kaydet'" icon="pi pi-file-import" :disabled="!preview || creating" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
