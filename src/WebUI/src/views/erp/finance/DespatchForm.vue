<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import EDocumentPanel from '@/components/einvoice/EDocumentPanel.vue';
import { errorMessage, type Taxpayer } from '@/lib/einvoice';

// A despatch advice: who receives the goods, how they travel, what is in them. Issued, it goes out as an e-İrsaliye.
const route = useRoute();
const router = useRouter();
const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const isNew = computed(() => !route.params.id);
const saving = ref(false);
const issuing = ref(false);
const despatch = ref<any>(null);

// datetime-local works in local time; the API takes and gives UTC.
function toLocalInput(value: string | Date) {
    const d = new Date(value);
    return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function emptyParty() {
    return { taxNumber: '', name: '', taxOffice: '', country: 'Türkiye', city: '', district: '', addressLine: '', email: '', phone: '', pkAlias: '' };
}
function emptyTransport() {
    return { carrierTaxNumber: '', carrierName: '', carrierCity: '', carrierDistrict: '', driverName: '', driverSurname: '', driverIdNumber: '', vehiclePlate: '', trailerPlate: '' };
}

const form = ref({
    despatchDate: toLocalInput(new Date()),
    shipmentDate: toLocalInput(new Date()),
    party: emptyParty(),
    transport: emptyTransport(),
    byCarrier: false,
    otherDeliveryAddress: false,
    deliveryAddress: { city: '', district: '', addressLine: '' },
    deliveryPostalCode: '',
    notes: '',
    lines: [] as any[]
});

onMounted(async () => {
    if (!isNew.value) {
        await load();
    } else {
        addLine();
    }
});

async function load() {
    const { data } = await api.get(`/finance/despatches/${route.params.id}`);
    despatch.value = data;
    form.value = {
        despatchDate: toLocalInput(data.despatchDate),
        shipmentDate: toLocalInput(data.shipmentDate),
        party: { ...emptyParty(), ...data.party },
        transport: { ...emptyTransport(), ...Object.fromEntries(Object.entries(data.transport).map(([k, v]) => [k, v ?? ''])) },
        byCarrier: !!data.transport.carrierTaxNumber,
        otherDeliveryAddress: !!data.deliveryAddress,
        deliveryAddress: { city: '', district: '', addressLine: '', ...(data.deliveryAddress ?? {}) },
        deliveryPostalCode: data.deliveryPostalCode ?? '',
        notes: data.notes ?? '',
        lines: data.lines.map((l: any) => ({ ...l }))
    };
}

function addLine() {
    form.value.lines.push({ productCode: '', description: '', unitCode: 'C62', quantity: 1, unitPrice: null });
}

const blankToNull = (o: any) => Object.fromEntries(Object.entries(o).map(([k, v]) => [k, v === '' ? null : v]));

function payload() {
    const t = form.value.transport;
    // Only the chosen way of carrying is sent: a carrier company, or a driver with a plate.
    const transport = form.value.byCarrier
        ? { carrierTaxNumber: t.carrierTaxNumber, carrierName: t.carrierName, carrierCity: t.carrierCity, carrierDistrict: t.carrierDistrict }
        : { driverName: t.driverName, driverSurname: t.driverSurname, driverIdNumber: t.driverIdNumber, vehiclePlate: t.vehiclePlate, trailerPlate: t.trailerPlate };
    return {
        despatchDate: new Date(form.value.despatchDate).toISOString(),
        shipmentDate: new Date(form.value.shipmentDate).toISOString(),
        party: blankToNull(form.value.party),
        transport: blankToNull(transport),
        deliveryAddress: form.value.otherDeliveryAddress ? blankToNull(form.value.deliveryAddress) : null,
        deliveryPostalCode: form.value.deliveryPostalCode.trim() || null,
        notes: form.value.notes || null,
        lines: form.value.lines.map((l) => blankToNull({ productId: l.productId ?? null, productCode: l.productCode, description: l.description, unitCode: l.unitCode, quantity: l.quantity, unitPrice: l.unitPrice }))
    };
}

async function save() {
    saving.value = true;
    try {
        if (isNew.value) {
            const { data } = await api.post('/finance/despatches', payload());
            router.replace({ name: 'despatch-detail', params: { id: data.id } });
            despatch.value = data;
        } else {
            const { data } = await api.put(`/finance/despatches/${route.params.id}`, payload());
            despatch.value = data;
        }
        toast.add({ severity: 'success', summary: 'İrsaliye kaydedildi', life: 2500 });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'İrsaliye kaydedilemedi', detail: errorMessage(error), life: 8000 });
    } finally {
        saving.value = false;
    }
}

async function issue() {
    issuing.value = true;
    try {
        const { data } = await api.post(`/finance/despatches/${route.params.id}/issue`);
        despatch.value = data;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'İrsaliye kesilemedi', detail: errorMessage(error), life: 8000 });
    } finally {
        issuing.value = false;
    }
}

function remove() {
    confirm.require({
        message: 'Taslak irsaliye silinecek.',
        header: 'İrsaliyeyi sil',
        icon: 'pi pi-trash',
        acceptProps: { label: 'Sil', severity: 'danger' },
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        accept: async () => {
            try {
                await api.delete(`/finance/despatches/${route.params.id}`);
                router.push({ name: 'despatches' });
            } catch (error) {
                toast.add({ severity: 'error', summary: 'İrsaliye silinemedi', detail: errorMessage(error), life: 6000 });
            }
        }
    });
}

const isDraft = computed(() => !despatch.value || despatch.value.status === 0);
const showEDocument = computed(() => !isNew.value && despatch.value?.status === 1 && auth.hasPermission('einvoice.read'));
const total = computed(() => {
    const priced = form.value.lines.filter((l) => l.unitPrice != null);
    return priced.length === form.value.lines.length && priced.length ? priced.reduce((s, l) => s + l.quantity * l.unitPrice, 0).toFixed(2) : null;
});

// e-İrsaliye goes only to a registered receiver's despatch mailbox; GİB's registry gives its aliases.
const taxpayer = ref<Taxpayer | null>(null);
const taxpayerNote = ref<{ severity: string; text: string } | null>(null);
let lastLookup = '';
async function lookUpTaxpayer() {
    const taxNumber = form.value.party.taxNumber?.trim() ?? '';
    if (!isDraft.value || !/^(\d{10}|\d{11})$/.test(taxNumber) || taxNumber === lastLookup || !auth.hasPermission('einvoice.read')) {
        return;
    }
    lastLookup = taxNumber;
    taxpayerNote.value = null;
    try {
        const { data } = await api.get<Taxpayer>(`/einvoice/taxpayers/${taxNumber}`);
        taxpayer.value = data;
        if (!form.value.party.name) {
            form.value.party.name = data.name;
        }
        taxpayerNote.value = { severity: 'info', text: `${data.name} kayıtlı mükellef. İrsaliye posta kutusu etiketini (PK) kontrol edin.` };
    } catch (error: any) {
        taxpayer.value = null;
        taxpayerNote.value = error?.response?.status === 404
            ? { severity: 'warn', text: 'Alıcı GİB listesinde yok; e-İrsaliye gönderilemez.' }
            : { severity: 'warn', text: `Mükellef sorgulanamadı: ${errorMessage(error)}` };
        lastLookup = error?.response?.status === 404 ? lastLookup : '';
    }
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold">{{ isNew ? 'Yeni İrsaliye' : `İrsaliye: ${despatch?.documentNumber ?? 'Taslak'}` }}</h2>
                <span v-if="despatch" class="text-sm text-muted-color">
                    {{ despatch.status === 1 ? 'Kesildi' : 'Taslak' }}<template v-if="despatch.ettn"> · ETTN: {{ despatch.ettn }}</template>
                </span>
            </div>
            <div class="flex gap-2">
                <Button label="Geri" icon="pi pi-arrow-left" text @click="router.push({ name: 'despatches' })" />
                <Button v-if="!isNew && isDraft" label="Sil" icon="pi pi-trash" severity="danger" outlined @click="remove" />
                <Button v-if="isDraft" label="Kaydet" icon="pi pi-save" :loading="saving" @click="save" />
                <Button v-if="!isNew && isDraft" label="İrsaliye Kes" icon="pi pi-check" severity="success" :loading="issuing"
                    :disabled="despatch?.issueProblems?.length > 0" @click="issue" />
            </div>
        </div>

        <Message v-if="isDraft && despatch?.issueProblems?.length" severity="warn" class="mb-4">
            <div class="font-semibold mb-1">İrsaliyeyi kesmeden önce tamamlanması gerekenler:</div>
            <ul class="list-disc ml-5">
                <li v-for="problem in despatch.issueProblems" :key="problem">{{ problem }}</li>
            </ul>
        </Message>

        <EDocumentPanel v-if="showEDocument" :invoiceId="String(route.params.id)" basePath="/einvoice/despatches" :documentNumber="despatch?.documentNumber" />

        <div class="grid grid-cols-4 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">İrsaliye Tarihi *</label>
                <InputText v-model="form.despatchDate" type="datetime-local" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Sevk Tarihi *</label>
                <InputText v-model="form.shipmentDate" type="datetime-local" :disabled="!isDraft" />
            </div>
        </div>

        <h3 class="text-lg font-semibold mb-2">Alıcı</h3>
        <Message v-if="taxpayerNote && isDraft" :severity="taxpayerNote.severity" class="mb-3">{{ taxpayerNote.text }}</Message>
        <div class="grid grid-cols-4 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">VKN / TCKN *</label>
                <InputText v-model="form.party.taxNumber" maxlength="11" :disabled="!isDraft" @blur="lookUpTaxpayer" @keydown.enter="lookUpTaxpayer" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold">Unvan / Ad Soyad *</label>
                <InputText v-model="form.party.name" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Vergi Dairesi</label>
                <InputText v-model="form.party.taxOffice" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">İl *</label>
                <InputText v-model="form.party.city" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">İlçe *</label>
                <InputText v-model="form.party.district" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold">PK Etiketi *</label>
                <Select v-if="taxpayer?.aliases.length" v-model="form.party.pkAlias" :options="taxpayer.aliases" editable :disabled="!isDraft" />
                <InputText v-else v-model="form.party.pkAlias" placeholder="urn:mail:irsaliyepk@..." :disabled="!isDraft" />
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
                <label class="font-semibold" for="delivery-postal-code">Teslimat Posta Kodu *</label>
                <InputText id="delivery-postal-code" v-model="form.deliveryPostalCode" maxlength="5" inputmode="numeric" :disabled="!isDraft" />
            </div>
            <div class="flex items-end gap-2 pb-2">
                <Checkbox v-model="form.otherDeliveryAddress" binary inputId="other-delivery" :disabled="!isDraft" />
                <label for="other-delivery">Teslimat adresi farklı</label>
            </div>
            <template v-if="form.otherDeliveryAddress">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Teslimat İli</label>
                    <InputText v-model="form.deliveryAddress.city" :disabled="!isDraft" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Teslimat İlçesi</label>
                    <InputText v-model="form.deliveryAddress.district" :disabled="!isDraft" />
                </div>
                <div class="flex flex-col gap-1 col-span-2">
                    <label class="font-semibold">Teslimat Adresi</label>
                    <InputText v-model="form.deliveryAddress.addressLine" :disabled="!isDraft" />
                </div>
            </template>
        </div>

        <div class="flex items-center gap-4 mb-2">
            <h3 class="text-lg font-semibold">Taşıma</h3>
            <SelectButton v-model="form.byCarrier" :options="[{ label: 'Şoför ve araç', value: false }, { label: 'Taşıyıcı firma', value: true }]"
                optionLabel="label" optionValue="value" :allowEmpty="false" :disabled="!isDraft" />
        </div>
        <div v-if="form.byCarrier" class="grid grid-cols-4 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Taşıyıcı VKN *</label>
                <InputText v-model="form.transport.carrierTaxNumber" maxlength="11" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Taşıyıcı Unvanı *</label>
                <InputText v-model="form.transport.carrierName" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Taşıyıcı İli *</label>
                <InputText v-model="form.transport.carrierCity" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Taşıyıcı İlçesi *</label>
                <InputText v-model="form.transport.carrierDistrict" :disabled="!isDraft" />
            </div>
        </div>
        <div v-else class="grid grid-cols-5 gap-4 mb-6">
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Şoför Adı *</label>
                <InputText v-model="form.transport.driverName" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Şoför Soyadı *</label>
                <InputText v-model="form.transport.driverSurname" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Şoför TCKN *</label>
                <InputText v-model="form.transport.driverIdNumber" maxlength="11" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Araç Plakası *</label>
                <InputText v-model="form.transport.vehiclePlate" :disabled="!isDraft" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold">Dorse Plakası</label>
                <InputText v-model="form.transport.trailerPlate" :disabled="!isDraft" />
            </div>
        </div>

        <div class="flex flex-col gap-1 mb-6">
            <label class="font-semibold">Not</label>
            <Textarea v-model="form.notes" rows="2" :disabled="!isDraft" />
        </div>

        <div class="mb-2 flex justify-between items-center">
            <h3 class="text-lg font-semibold">Kalemler</h3>
            <Button v-if="isDraft" label="Kalem Ekle" icon="pi pi-plus" size="small" @click="addLine" />
        </div>
        <DataTable :value="form.lines">
            <Column header="Ürün Kodu" style="min-width: 9rem">
                <template #body="{ data }"><InputText v-model="data.productCode" :disabled="!isDraft" class="w-full" /></template>
            </Column>
            <Column header="Açıklama" style="min-width: 16rem">
                <template #body="{ data }"><InputText v-model="data.description" :disabled="!isDraft" class="w-full" /></template>
            </Column>
            <Column header="Birim" style="min-width: 6rem">
                <template #body="{ data }"><InputText v-model="data.unitCode" :disabled="!isDraft" class="w-full" /></template>
            </Column>
            <Column header="Miktar" style="width: 9rem">
                <template #body="{ data }"><InputNumber v-model="data.quantity" :maxFractionDigits="4" :disabled="!isDraft" /></template>
            </Column>
            <Column header="Birim Fiyat (isteğe bağlı)" style="width: 11rem">
                <template #body="{ data }"><InputNumber v-model="data.unitPrice" :minFractionDigits="2" :disabled="!isDraft" /></template>
            </Column>
            <Column v-if="isDraft" style="width: 4rem">
                <template #body="{ index }">
                    <Button icon="pi pi-trash" text rounded severity="danger" aria-label="Kalemi sil" @click="form.lines.splice(index, 1)" />
                </template>
            </Column>
        </DataTable>
        <div v-if="total" class="flex justify-end mt-4 text-lg font-semibold">Mal bedeli: {{ total }} ₺</div>
    </div>
</template>
