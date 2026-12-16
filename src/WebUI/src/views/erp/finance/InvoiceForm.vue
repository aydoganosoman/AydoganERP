<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '@/lib/axios';

const route = useRoute();
const router = useRouter();
const isNew = computed(() => !route.params.id);
const saving = ref(false);
const issuing = ref(false);

const invoiceTypeOptions = [
    { label: 'Satis Faturasi', value: 0 },
    { label: 'Alis Faturasi', value: 1 }
];

const form = ref({
    invoiceType: 0,
    invoiceDate: new Date().toISOString().split('T')[0],
    dueDate: '',
    customerName: '',
    notes: '',
    lines: [] as any[]
});

const invoice = ref<any>(null);

onMounted(async () => {
    if (!isNew.value) {
        const { data } = await api.get(`/finance/invoices/${route.params.id}`);
        invoice.value = data;
        form.value = {
            invoiceType: data.invoiceType,
            invoiceDate: data.invoiceDate?.split('T')[0] ?? '',
            dueDate: data.dueDate?.split('T')[0] ?? '',
            customerName: data.customerName ?? '',
            notes: data.notes ?? '',
            lines: data.lines?.map((l: any) => ({ ...l })) ?? []
        };
    }
});

function addLine() {
    form.value.lines.push({ description: '', quantity: 1, unitPrice: 0, vatRate: 20 });
}

function removeLine(i: number) {
    form.value.lines.splice(i, 1);
}

function lineTotal(line: any) {
    return (line.quantity * line.unitPrice * (1 + line.vatRate / 100)).toFixed(2);
}

const grandTotal = computed(() =>
    form.value.lines.reduce((s, l) => s + l.quantity * l.unitPrice * (1 + l.vatRate / 100), 0).toFixed(2)
);

async function save() {
    saving.value = true;
    try {
        if (isNew.value) {
            const { data } = await api.post('/finance/invoices', form.value);
            router.replace({ name: 'invoice-detail', params: { id: data.id } });
        } else {
            await api.put(`/finance/invoices/${route.params.id}`, form.value);
        }
    } finally {
        saving.value = false;
    }
}

async function issueInvoice() {
    issuing.value = true;
    try {
        await api.post(`/finance/invoices/${route.params.id}/issue`);
        const { data } = await api.get(`/finance/invoices/${route.params.id}`);
        invoice.value = data;
    } finally {
        issuing.value = false;
    }
}

const isDraft = computed(() => !invoice.value || invoice.value.status === 0);
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <div>
                <h2 class="text-2xl font-bold">{{ isNew ? 'Yeni Fatura' : `Fatura: ${invoice?.documentNumber ?? 'Taslak'}` }}</h2>
                <span v-if="invoice" class="text-sm text-gray-500">
                    {{ invoice.status === 0 ? 'Taslak' : invoice.status === 1 ? 'Kesildi' : 'Iptal' }}
                </span>
            </div>
            <div class="flex gap-2">
                <Button label="Geri" icon="pi pi-arrow-left" text @click="router.push({ name: 'invoices' })" />
                <Button v-if="isDraft" label="Kaydet" icon="pi pi-save" :loading="saving" @click="save" />
                <Button v-if="!isNew && isDraft" label="Fatura Kes" icon="pi pi-send" severity="success" :loading="issuing" @click="issueInvoice" />
            </div>
        </div>

        <div class="grid grid-cols-2 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Fatura Turu</label>
                <Select v-model="form.invoiceType" :options="invoiceTypeOptions" optionLabel="label" optionValue="value" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Musteri / Tedarikci</label>
                <InputText v-model="form.customerName" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Fatura Tarihi *</label>
                <InputText v-model="form.invoiceDate" type="date" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Vade Tarihi</label>
                <InputText v-model="form.dueDate" type="date" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold">Not</label>
                <Textarea v-model="form.notes" rows="2" :disabled="!isDraft" />
            </div>
        </div>

        <div class="mb-2 flex justify-between items-center">
            <h3 class="text-lg font-semibold">Kalemler</h3>
            <Button v-if="isDraft" label="Kalem Ekle" icon="pi pi-plus" size="small" @click="addLine" />
        </div>

        <DataTable :value="form.lines" dataKey="description">
            <Column header="Aciklama" style="min-width: 14rem">
                <template #body="{ data }">
                    <InputText v-model="data.description" :disabled="!isDraft" class="w-full" />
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
            <Column header="KDV (%)" style="width: 8rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.vatRate" :disabled="!isDraft" />
                </template>
            </Column>
            <Column header="Toplam" style="width: 10rem">
                <template #body="{ data }">{{ lineTotal(data) }} ₺</template>
            </Column>
            <Column v-if="isDraft" style="width: 4rem">
                <template #body="{ index }">
                    <Button icon="pi pi-trash" text rounded severity="danger" @click="removeLine(index)" />
                </template>
            </Column>
        </DataTable>

        <div class="flex justify-end mt-4">
            <div class="text-xl font-bold">Genel Toplam: {{ grandTotal }} ₺</div>
        </div>
    </div>
</template>
