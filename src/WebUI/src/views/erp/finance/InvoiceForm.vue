<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '@/lib/axios';

const route = useRoute();
const router = useRouter();
const isNew = computed(() => !route.params.id);
const saving = ref(false);
const issuing = ref(false);
const supplierDocumentNumber = ref('');

const invoiceTypeOptions = [
    { label: 'Satış Faturası', value: 0 },
    { label: 'Alış Faturası', value: 1 }
];
const documentTypeOptions = [
    { label: 'Kağıt / Elektronik Değil', value: 0 },
    { label: 'E-Fatura', value: 1 },
    { label: 'E-Arşiv', value: 2 }
];
const scenarioOptions = [
    { label: 'Temel Fatura', value: 1 },
    { label: 'Ticari Fatura', value: 2 },
    { label: 'Yolcu Beraber', value: 3 },
    { label: 'İhracat', value: 4 },
    { label: 'Kamu', value: 6 }
];
const kindOptions = [
    { label: 'Satış', value: 1 },
    { label: 'İade', value: 2 },
    { label: 'Tevkifat', value: 3 },
    { label: 'İstisna', value: 4 },
    { label: 'Özel Matrah', value: 5 },
    { label: 'İhraç Kayıtlı', value: 6 }
];
const currencyOptions = [
    { label: 'TRY', value: 0 },
    { label: 'USD', value: 1 },
    { label: 'EUR', value: 2 },
    { label: 'GBP', value: 3 }
];

function emptyParty() {
    return { taxNumber: '', name: '', taxOffice: '', country: 'Türkiye', city: '', district: '', addressLine: '', email: '', phone: '', pkAlias: '' };
}

const form = ref({
    invoiceType: 0,
    invoiceDate: new Date().toISOString().split('T')[0],
    dueDate: '',
    documentType: 1,
    scenario: 1 as number | null,
    kind: 1,
    currency: 0,
    exchangeRate: 1,
    returnInvoiceNumber: '',
    returnInvoiceDate: '',
    party: emptyParty(),
    notes: '',
    lines: [] as any[]
});

const invoice = ref<any>(null);

onMounted(async () => {
    if (!isNew.value) {
        await load();
    }
});

async function load() {
    const { data } = await api.get(`/finance/invoices/${route.params.id}`);
    invoice.value = data;
    form.value = {
        invoiceType: data.invoiceType,
        invoiceDate: data.invoiceDate?.split('T')[0] ?? '',
        dueDate: data.dueDate?.split('T')[0] ?? '',
        documentType: data.documentType,
        scenario: data.scenario,
        kind: data.kind,
        currency: data.currency,
        exchangeRate: data.exchangeRate,
        returnInvoiceNumber: data.returnInvoiceNumber ?? '',
        returnInvoiceDate: data.returnInvoiceDate?.split('T')[0] ?? '',
        party: { ...emptyParty(), ...data.party },
        notes: data.notes ?? '',
        lines: data.lines?.map((l: any) => ({ ...l })) ?? []
    };
}

function addLine() {
    form.value.lines.push({ productCode: '', description: '', unitCode: 'C62', quantity: 1, unitPrice: 0, discountRate: 0, vatRate: 20, vatExemptionCode: '' });
}

function removeLine(i: number) {
    form.value.lines.splice(i, 1);
}

// Mirrors the server: every amount is rounded on the line, totals are sums.
const round = (v: number) => Math.round((v + Number.EPSILON) * 100) / 100;
function lineNet(line: any) {
    const gross = round(line.quantity * line.unitPrice);
    return gross - round((gross * (line.discountRate ?? 0)) / 100);
}
function lineTotal(line: any) {
    const net = lineNet(line);
    return net + round((net * line.vatRate) / 100);
}
const grandTotal = computed(() => form.value.lines.reduce((s, l) => s + lineTotal(l), 0).toFixed(2));

// Empty strings would fail server-side formats, so they are sent as null.
function payload() {
    const blankToNull = (o: any) => Object.fromEntries(Object.entries(o).map(([k, v]) => [k, v === '' ? null : v]));
    return {
        ...blankToNull(form.value),
        scenario: form.value.documentType === 1 ? form.value.scenario : null,
        party: blankToNull(form.value.party),
        lines: form.value.lines.map(blankToNull)
    };
}

async function save() {
    saving.value = true;
    try {
        if (isNew.value) {
            const { data } = await api.post('/finance/invoices', payload());
            router.replace({ name: 'invoice-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put(`/finance/invoices/${route.params.id}`, payload());
            invoice.value = data;
        }
    } finally {
        saving.value = false;
    }
}

async function issueInvoice() {
    issuing.value = true;
    try {
        const body = form.value.invoiceType === 1 ? { documentNumber: supplierDocumentNumber.value || null } : {};
        const { data } = await api.post(`/finance/invoices/${route.params.id}/issue`, body);
        invoice.value = data;
    } finally {
        issuing.value = false;
    }
}

const isDraft = computed(() => !invoice.value || invoice.value.status === 0);
const isEInvoice = computed(() => form.value.documentType === 1);
const isReturn = computed(() => form.value.kind === 2);
const statusLabel = computed(() => ['Taslak', 'Kesildi', 'İptal'][invoice.value?.status ?? 0]);
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold">{{ isNew ? 'Yeni Fatura' : `Fatura: ${invoice?.documentNumber ?? 'Taslak'}` }}</h2>
                <span v-if="invoice" class="text-sm text-gray-500">
                    {{ statusLabel }}<template v-if="invoice.ettn"> · ETTN: {{ invoice.ettn }}</template>
                </span>
            </div>
            <div class="flex gap-2 items-center">
                <Button label="Geri" icon="pi pi-arrow-left" text @click="router.push({ name: 'invoices' })" />
                <Button v-if="isDraft" label="Kaydet" icon="pi pi-save" :loading="saving" @click="save" />
                <InputText v-if="!isNew && isDraft && form.invoiceType === 1" v-model="supplierDocumentNumber" placeholder="Tedarikçi belge no" />
                <Button v-if="!isNew && isDraft" label="Fatura Kes" icon="pi pi-send" severity="success" :loading="issuing" :disabled="invoice?.issueProblems?.length > 0" @click="issueInvoice" />
            </div>
        </div>

        <Message v-if="isDraft && invoice?.issueProblems?.length" severity="warn" class="mb-4">
            <div class="font-semibold mb-1">Faturayı kesmeden önce tamamlanması gerekenler:</div>
            <ul class="list-disc ml-5">
                <li v-for="problem in invoice.issueProblems" :key="problem">{{ problem }}</li>
            </ul>
        </Message>

        <div class="grid grid-cols-4 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Fatura Yönü</label>
                <Select v-model="form.invoiceType" :options="invoiceTypeOptions" optionLabel="label" optionValue="value" :disabled="!isNew" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Belge Türü</label>
                <Select v-model="form.documentType" :options="documentTypeOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" />
            </div>
            <div v-if="isEInvoice" class="flex flex-col gap-1">
                <label class="font-semibold">Senaryo</label>
                <Select v-model="form.scenario" :options="scenarioOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Fatura Tipi</label>
                <Select v-model="form.kind" :options="kindOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Fatura Tarihi *</label>
                <InputText v-model="form.invoiceDate" type="date" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Vade Tarihi</label>
                <InputText v-model="form.dueDate" type="date" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Para Birimi</label>
                <Select v-model="form.currency" :options="currencyOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Kur</label>
                <InputNumber v-model="form.exchangeRate" :minFractionDigits="4" :disabled="!isDraft || form.currency === 0" />
            </div>
            <template v-if="isReturn">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">İade Edilen Fatura No</label>
                    <InputText v-model="form.returnInvoiceNumber" :disabled="!isDraft" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">İade Edilen Fatura Tarihi</label>
                    <InputText v-model="form.returnInvoiceDate" type="date" :disabled="!isDraft" />
                </div>
            </template>
        </div>

        <h3 class="text-lg font-semibold mb-2">{{ form.invoiceType === 0 ? 'Alıcı' : 'Satıcı' }}</h3>
        <div class="grid grid-cols-4 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">VKN / TCKN</label>
                <InputText v-model="form.party.taxNumber" maxlength="11" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold">Unvan / Ad Soyad</label>
                <InputText v-model="form.party.name" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Vergi Dairesi</label>
                <InputText v-model="form.party.taxOffice" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Ülke</label>
                <InputText v-model="form.party.country" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">İl</label>
                <InputText v-model="form.party.city" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">İlçe</label>
                <InputText v-model="form.party.district" :disabled="!isDraft" />
            </div>
            <div v-if="isEInvoice" class="flex flex-col gap-1">
                <label class="font-semibold">PK Etiketi</label>
                <InputText v-model="form.party.pkAlias" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold">Adres</label>
                <InputText v-model="form.party.addressLine" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">E-posta</label>
                <InputText v-model="form.party.email" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Telefon</label>
                <InputText v-model="form.party.phone" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1 col-span-4">
                <label class="font-semibold">Not</label>
                <Textarea v-model="form.notes" rows="2" :disabled="!isDraft" />
            </div>
        </div>

        <div class="mb-2 flex justify-between items-center">
            <h3 class="text-lg font-semibold">Kalemler</h3>
            <Button v-if="isDraft" label="Kalem Ekle" icon="pi pi-plus" size="small" @click="addLine" />
        </div>

        <DataTable :value="form.lines">
            <Column header="Ürün Kodu" style="width: 9rem">
                <template #body="{ data }">
                    <InputText v-model="data.productCode" :disabled="!isDraft" class="w-full" />
                </template>
            </Column>
            <Column header="Açıklama" style="min-width: 14rem">
                <template #body="{ data }">
                    <InputText v-model="data.description" :disabled="!isDraft" class="w-full" />
                </template>
            </Column>
            <Column header="Birim" style="width: 6rem">
                <template #body="{ data }">
                    <InputText v-model="data.unitCode" :disabled="!isDraft" class="w-full" />
                </template>
            </Column>
            <Column header="Miktar" style="width: 8rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.quantity" :minFractionDigits="2" :disabled="!isDraft" />
                </template>
            </Column>
            <Column header="Birim Fiyat" style="width: 10rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.unitPrice" :minFractionDigits="2" :disabled="!isDraft" />
                </template>
            </Column>
            <Column header="İsk. (%)" style="width: 7rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.discountRate" :disabled="!isDraft" />
                </template>
            </Column>
            <Column header="KDV (%)" style="width: 7rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.vatRate" :disabled="!isDraft" />
                </template>
            </Column>
            <Column header="İstisna Kodu" style="width: 8rem">
                <template #body="{ data }">
                    <InputText v-model="data.vatExemptionCode" :disabled="!isDraft || data.vatRate !== 0" class="w-full" />
                </template>
            </Column>
            <Column header="Toplam" style="width: 9rem">
                <template #body="{ data }">{{ lineTotal(data).toFixed(2) }}</template>
            </Column>
            <Column v-if="isDraft" style="width: 4rem">
                <template #body="{ index }">
                    <Button icon="pi pi-trash" text rounded severity="danger" @click="removeLine(index)" />
                </template>
            </Column>
        </DataTable>

        <div class="flex justify-end mt-4 gap-8">
            <template v-if="invoice">
                <div>KDV: {{ invoice.vatTotal.toFixed(2) }}</div>
                <div v-if="invoice.withholdingTotal > 0">Tevkifat: {{ invoice.withholdingTotal.toFixed(2) }}</div>
            </template>
            <div class="text-xl font-bold">Genel Toplam: {{ grandTotal }}</div>
        </div>
    </div>
</template>
