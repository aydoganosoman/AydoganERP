<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useConfirm } from 'primevue/useconfirm';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';
import EDocumentPanel from '@/components/einvoice/EDocumentPanel.vue';
import DespatchAnswersDialog from '@/components/einvoice/DespatchAnswersDialog.vue';
import PartyPicker from './invoice/PartyPicker.vue';
import DocumentLinesGrid from './invoice/DocumentLinesGrid.vue';
import { errorMessage, type Taxpayer } from '@/lib/einvoice';
import { emptyParty, type DocumentParty } from '@/lib/documentParty';
import { lookupCustomers, type CustomerLookup, type CustomerLookupBranch } from '@/lib/customers';
import { newLine, type EditableLine } from '@/lib/invoiceTotals';
import { listDrivers, listVehicles, normalizePlate, type Driver, type Vehicle } from '@/lib/transport';
import ClassificationFields from '@/components/classification/ClassificationFields.vue';
import { useClassificationOptions } from '@/lib/classification';

// A despatch advice: who receives the goods and where, how they travel, what is in them. Issued, it goes out as an
// e-İrsaliye.
const route = useRoute();
const router = useRouter();
const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();
const isNew = computed(() => !route.params.id);
const saving = ref(false);
const issuing = ref(false);
const despatch = ref<any>(null);
const activeTab = ref('info');

// datetime-local works in local time; the API takes and gives UTC.
function toLocalInput(value: string | Date) {
    const d = new Date(value);
    return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function emptyTransport() {
    return { carrierTaxNumber: '', carrierName: '', carrierCity: '', carrierDistrict: '', driverName: '', driverSurname: '', driverIdNumber: '', vehiclePlate: '', trailerPlate: '' };
}

/** A despatch line is the grid's line whose price is optional: null when none is given. */
function emptyLine(): EditableLine {
    return { ...newLine(), unitPrice: null as unknown as number };
}

const form = ref({
    despatchDate: toLocalInput(new Date()),
    shipmentDate: toLocalInput(new Date()),
    customerId: null as string | null,
    party: emptyParty() as DocumentParty,
    deliveryBranchId: null as string | null,
    transport: emptyTransport(),
    byCarrier: false,
    otherDeliveryAddress: false,
    deliveryAddress: { city: '', district: '', addressLine: '' },
    deliveryPostalCode: '',
    notes: '',
    categoryId: null as string | null,
    folderId: null as string | null,
    tagIds: [] as string[],
    lines: [] as EditableLine[]
});

onMounted(async () => {
    loadTransportChoices();
    if (!isNew.value) {
        await load();
    } else {
        form.value.lines.push(emptyLine());
    }
});

async function load() {
    const { data } = await api.get(`/finance/despatches/${route.params.id}`);
    despatch.value = data;
    form.value = {
        despatchDate: toLocalInput(data.despatchDate),
        shipmentDate: toLocalInput(data.shipmentDate),
        customerId: data.customerId ?? null,
        party: { ...emptyParty(), ...Object.fromEntries(Object.entries(data.party).map(([k, v]) => [k, v ?? ''])) } as DocumentParty,
        deliveryBranchId: data.deliveryBranchId ?? null,
        transport: { ...emptyTransport(), ...Object.fromEntries(Object.entries(data.transport).map(([k, v]) => [k, v ?? ''])) },
        byCarrier: !!(data.transport.carrierTaxNumber || data.transport.carrierName),
        otherDeliveryAddress: !!data.deliveryAddress,
        deliveryAddress: { city: '', district: '', addressLine: '', ...(data.deliveryAddress ?? {}) },
        deliveryPostalCode: data.deliveryPostalCode ?? '',
        notes: data.notes ?? '',
        categoryId: data.categoryId ?? null,
        folderId: data.folderId ?? null,
        tagIds: [...(data.tagIds ?? [])],
        lines: data.lines.map((l: any) => ({
            ...emptyLine(),
            productId: l.productId,
            productCode: l.productCode ?? '',
            description: l.description,
            unitCode: l.unitCode,
            quantity: l.quantity,
            unitPrice: l.unitPrice
        }))
    };
}

// --- Receiver and delivery place (sevk yeri): the card's own address or one of its branches. ---
const customer = ref<CustomerLookup | null>(null);

watch(
    () => form.value.customerId,
    async (id) => {
        if (!id) {
            customer.value = null;
            return;
        }
        if (customer.value?.id === id) return;
        try {
            customer.value = (await lookupCustomers({ id }))[0] ?? null;
        } catch {
            customer.value = null;
        }
    }
);

const branchOptions = computed(() => [
    { label: 'Ana adres', value: null as string | null },
    ...(customer.value?.branches ?? []).map((b) => ({ label: [b.name, b.districtName, b.cityName].filter(Boolean).join(' · '), value: b.id as string | null }))
]);

function branchAddressLine(b: CustomerLookupBranch): string {
    if (b.addressLine) return b.addressLine;
    return [b.neighborhood, b.street, b.buildingNumber ? `No: ${b.buildingNumber}` : null, b.doorNumber ? `D: ${b.doorNumber}` : null].filter(Boolean).join(' ');
}

function onCustomerSelected(c: CustomerLookup) {
    customer.value = c;
    form.value.deliveryBranchId = null;
    form.value.otherDeliveryAddress = false;
    form.value.deliveryPostalCode = c.postalCode ?? '';
    taxpayer.value = null;
    taxpayerNote.value = null;
}

function onBranchChange(id: string | null) {
    const branch = customer.value?.branches.find((b) => b.id === id);
    if (!branch) {
        form.value.otherDeliveryAddress = false;
        form.value.deliveryAddress = { city: '', district: '', addressLine: '' };
        form.value.deliveryPostalCode = customer.value?.postalCode ?? form.value.deliveryPostalCode;
        return;
    }
    form.value.otherDeliveryAddress = true;
    form.value.deliveryAddress = { city: branch.cityName ?? '', district: branch.districtName ?? '', addressLine: branchAddressLine(branch) };
    form.value.deliveryPostalCode = branch.postalCode ?? '';
}

// --- Saved drivers and vehicles ---
const drivers = ref<Driver[]>([]);
const vehicles = ref<Vehicle[]>([]);

async function loadTransportChoices() {
    if (!auth.hasPermission('finance.read')) return;
    try {
        [drivers.value, vehicles.value] = await Promise.all([listDrivers(true), listVehicles(true)]);
    } catch {
        // The fields can still be typed by hand.
    }
}

const driverOptions = computed(() => drivers.value.map((d) => ({ label: `${d.firstName} ${d.lastName} · ${d.idNumber}`, value: d.id })));
const vehiclePlates = computed(() => vehicles.value.filter((v) => v.kind === 1).map((v) => v.plateNumber));
const trailerPlates = computed(() => vehicles.value.filter((v) => v.kind === 2).map((v) => v.plateNumber));
const selectedDriver = computed({
    get: () => drivers.value.find((d) => d.idNumber === form.value.transport.driverIdNumber)?.id ?? null,
    set: (id: string | null) => {
        const d = drivers.value.find((x) => x.id === id);
        if (!d) return;
        form.value.transport.driverName = d.firstName;
        form.value.transport.driverSurname = d.lastName;
        form.value.transport.driverIdNumber = d.idNumber;
    }
});

const blankToNull = (o: any) => Object.fromEntries(Object.entries(o).map(([k, v]) => [k, v === '' ? null : v]));

function payload() {
    const t = form.value.transport;
    // Only the chosen way of carrying is sent: a carrier company, or a driver with a plate.
    const transport = form.value.byCarrier
        ? { carrierTaxNumber: t.carrierTaxNumber, carrierName: t.carrierName, carrierCity: t.carrierCity, carrierDistrict: t.carrierDistrict }
        : {
              driverName: t.driverName,
              driverSurname: t.driverSurname,
              driverIdNumber: t.driverIdNumber,
              vehiclePlate: normalizePlate(t.vehiclePlate ?? ''),
              trailerPlate: normalizePlate(t.trailerPlate ?? '')
          };
    return {
        despatchDate: new Date(form.value.despatchDate).toISOString(),
        shipmentDate: new Date(form.value.shipmentDate).toISOString(),
        customerId: form.value.customerId,
        party: blankToNull(form.value.party),
        deliveryBranchId: form.value.deliveryBranchId,
        transport: blankToNull(transport),
        deliveryAddress: form.value.otherDeliveryAddress ? blankToNull(form.value.deliveryAddress) : null,
        deliveryPostalCode: form.value.deliveryPostalCode.trim() || null,
        notes: form.value.notes || null,
        categoryId: form.value.categoryId,
        folderId: form.value.folderId,
        tagIds: form.value.tagIds,
        lines: form.value.lines.map((l) =>
            blankToNull({
                productId: l.productId ?? null,
                productCode: l.productCode,
                description: l.description,
                unitCode: l.unitCode,
                quantity: l.quantity,
                // A zero price prints nothing useful; the line is then billed at its product's price.
                unitPrice: l.unitPrice ? l.unitPrice : null
            })
        )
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

// What issuing did to stock that needs a look (shortages, units the product card lacks); the document itself is issued.
function showStockWarnings(warnings: string[] | undefined) {
    if (!warnings?.length) return;
    toast.add({ severity: 'warn', summary: 'Stok uyarısı', detail: warnings.join('  ·  '), life: 12000 });
}

// Posts the stock of an issued document that has none yet, or only some of its products (e.g. after a unit was added to a card).
const completingStock = ref(false);
async function completeStock() {
    completingStock.value = true;
    try {
        const { data } = await api.post<{ enabled: boolean; warnings: string[] }>(`/finance/despatches/${route.params.id}/stock`);
        if (!data.enabled) {
            toast.add({ severity: 'info', summary: 'Stok hareketi oluşmadı', detail: 'Firma ayarlarında "Belgeler stoğu etkilesin" kapalı.', life: 8000 });
        } else if (data.warnings.length) {
            showStockWarnings(data.warnings);
        } else {
            toast.add({ severity: 'success', summary: 'Stok hareketleri güncel.', life: 4000 });
        }
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Stok hareketi tamamlanamadı', detail: errorMessage(error), life: 8000 });
    } finally {
        completingStock.value = false;
    }
}

const canCompleteStock = computed(
    () => despatch.value?.status === 1 && form.value.lines.some((l) => l.productId) && auth.hasPermission('finance.update')
);

async function issue() {
    issuing.value = true;
    try {
        const { data } = await api.post(`/finance/despatches/${route.params.id}/issue`);
        despatch.value = data;
        showStockWarnings(data?.stockWarnings);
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

// --- Classification: internal, so it is saved on its own once the despatch is issued ------------------------
const { options: classificationOptions } = useClassificationOptions();
const canClassify = computed(() => auth.hasPermission('finance.update'));
const savingClassification = ref(false);
const classificationChanged = computed(
    () =>
        !!despatch.value &&
        ((despatch.value.categoryId ?? null) !== form.value.categoryId ||
            (despatch.value.folderId ?? null) !== form.value.folderId ||
            JSON.stringify(despatch.value.tagIds ?? []) !== JSON.stringify(form.value.tagIds))
);

async function saveClassification() {
    savingClassification.value = true;
    try {
        const { data } = await api.put(`/finance/despatches/${route.params.id}/classification`, {
            categoryId: form.value.categoryId,
            folderId: form.value.folderId,
            tagIds: form.value.tagIds
        });
        despatch.value = { ...despatch.value, categoryId: data.categoryId, folderId: data.folderId, tagIds: data.tagIds };
        form.value.tagIds = [...data.tagIds];
        toast.add({ severity: 'success', summary: 'Sınıflandırma kaydedildi', life: 2500 });
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Sınıflandırma kaydedilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        savingClassification.value = false;
    }
}
const showEDocument = computed(() => !isNew.value && despatch.value?.status === 1 && auth.hasPermission('einvoice.read'));
const answersVisible = ref(false);
const total = computed(() => {
    const priced = form.value.lines.filter((l) => l.unitPrice != null);
    return priced.length === form.value.lines.length && priced.length
        ? priced.reduce((s, l) => s + l.quantity * (l.unitPrice ?? 0), 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
        : null;
});

// e-İrsaliye goes only to a registered receiver's despatch mailbox; GİB's registry gives its aliases.
const taxpayer = ref<Taxpayer | null>(null);
const taxpayerNote = ref<{ severity: string; text: string } | null>(null);
const lookingUp = ref(false);
let lastLookup = '';
async function lookUpTaxpayer(taxNumber: string) {
    if (!isDraft.value || taxNumber === lastLookup || !auth.hasPermission('einvoice.read')) {
        return;
    }
    lastLookup = taxNumber;
    taxpayerNote.value = null;
    lookingUp.value = true;
    try {
        const { data } = await api.get<Taxpayer>(`/einvoice/taxpayers/${taxNumber}`);
        taxpayer.value = data;
        if (!form.value.party.name) {
            form.value.party.name = data.name;
        }
        taxpayerNote.value = { severity: 'info', text: `${data.name} kayıtlı mükellef. İrsaliye posta kutusu etiketini (PK) kontrol edin.` };
    } catch (error: any) {
        taxpayer.value = null;
        taxpayerNote.value =
            error?.response?.status === 404
                ? { severity: 'warn', text: 'Alıcı GİB listesinde yok; e-İrsaliye gönderilemez.' }
                : { severity: 'warn', text: `Mükellef sorgulanamadı: ${errorMessage(error)}` };
        lastLookup = error?.response?.status === 404 ? lastLookup : '';
    } finally {
        lookingUp.value = false;
    }
}

const req = (on: boolean) => (on ? 'field-required' : '');
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold">{{ isNew ? 'Yeni İrsaliye' : `İrsaliye: ${despatch?.documentNumber ?? 'Taslak'}` }}</h2>
                <span v-if="despatch" class="text-sm text-muted-color">
                    {{ despatch.status === 1 ? 'Kesildi' : 'Taslak' }}<template v-if="despatch.ettn"> · ETTN: {{ despatch.ettn }}</template>
                </span>
                <div v-if="despatch?.invoiceId" class="text-sm mt-1">
                    <i class="pi pi-check-circle text-green-600 mr-1" />Faturalandırıldı:
                    <router-link :to="{ name: 'invoice-detail', params: { id: despatch.invoiceId } }" class="font-semibold text-primary">
                        {{ despatch.invoiceNumber ?? 'Taslak fatura' }}
                    </router-link>
                </div>
            </div>
            <div class="flex gap-2">
                <Button label="Geri" icon="pi pi-arrow-left" text @click="router.push({ name: 'despatches' })" />
                <Button v-if="canCompleteStock" label="Stok hareketini tamamla" icon="pi pi-box" outlined :loading="completingStock" @click="completeStock" />
                <Button v-if="showEDocument" label="Yanıtı görüntüle" icon="pi pi-inbox" outlined @click="answersVisible = true" />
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
        <DespatchAnswersDialog v-if="showEDocument" v-model:visible="answersVisible" :despatchId="String(route.params.id)" :documentNumber="despatch?.documentNumber" />

        <Tabs v-model:value="activeTab">
            <TabList>
                <Tab value="info">İrsaliye Bilgileri</Tab>
                <Tab value="shipment">Sevk Bilgileri</Tab>
            </TabList>
            <TabPanels>
                <TabPanel value="info">
                    <div class="grid grid-cols-1 xl:grid-cols-3 gap-6 mb-6">
                        <div>
                            <Message v-if="taxpayerNote && isDraft" :severity="taxpayerNote.severity" class="mb-3">{{ taxpayerNote.text }}</Message>
                            <PartyPicker v-model:party="form.party" v-model:customerId="form.customerId" :customerType="0" title="Alıcı" showAlias
                                :aliasKind="2" :extraAliases="taxpayer?.aliases ?? []" :lookingUp="lookingUp" :disabled="!isDraft" required
                                @selected="onCustomerSelected" @taxNumberEntered="lookUpTaxpayer" />
                            <small v-if="isDraft && !form.party.pkAlias" class="text-muted-color">E-irsaliye, alıcının irsaliye posta kutusuna (PK) gider.</small>
                        </div>

                        <div class="flex flex-col gap-3">
                            <h3 class="text-lg font-semibold m-0">Sevk Yeri</h3>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm" for="delivery-branch">Teslimat Adresi</label>
                                <Select inputId="delivery-branch" v-model="form.deliveryBranchId" :options="branchOptions" optionLabel="label" optionValue="value"
                                    :disabled="!isDraft || !customer" :placeholder="customer ? 'Ana adres' : 'Önce cari seçin'" fluid
                                    @update:modelValue="onBranchChange" />
                                <small v-if="customer && !customer.branches.length" class="text-muted-color">Carinin kayıtlı şubesi yok.</small>
                            </div>
                            <div class="flex items-center gap-2">
                                <Checkbox v-model="form.otherDeliveryAddress" binary inputId="other-delivery" :disabled="!isDraft || !!form.deliveryBranchId" />
                                <label for="other-delivery" class="text-sm">Teslimat adresi alıcı adresinden farklı</label>
                            </div>
                            <div v-if="form.otherDeliveryAddress" class="grid grid-cols-2 gap-3">
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Teslimat İli</label>
                                    <InputText v-model="form.deliveryAddress.city" :disabled="!isDraft" :class="req(!!form.deliveryAddress.district)" />
                                </div>
                                <div class="flex flex-col gap-1">
                                    <label class="font-semibold text-sm">Teslimat İlçesi</label>
                                    <InputText v-model="form.deliveryAddress.district" :disabled="!isDraft" :class="req(!!form.deliveryAddress.city)" />
                                </div>
                                <div class="flex flex-col gap-1 col-span-2">
                                    <label class="font-semibold text-sm">Adres</label>
                                    <InputText v-model="form.deliveryAddress.addressLine" :disabled="!isDraft" />
                                </div>
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm" for="delivery-postal-code">Teslimat Posta Kodu</label>
                                <InputText id="delivery-postal-code" v-model="form.deliveryPostalCode" maxlength="5" inputmode="numeric" :disabled="!isDraft"
                                    class="field-required" />
                            </div>
                        </div>

                        <div class="grid grid-cols-2 gap-3 content-start">
                            <div class="flex flex-col gap-1 col-span-2">
                                <label class="font-semibold text-sm" for="despatch-date">İrsaliye Tarihi ve Saati</label>
                                <InputText id="despatch-date" v-model="form.despatchDate" type="datetime-local" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1 col-span-2">
                                <label class="font-semibold text-sm" for="shipment-date">Fiili Sevk Tarihi ve Saati</label>
                                <InputText id="shipment-date" v-model="form.shipmentDate" type="datetime-local" :disabled="!isDraft" class="field-required" />
                            </div>
                            <ClassificationFields v-model:categoryId="form.categoryId" v-model:folderId="form.folderId" v-model:tagIds="form.tagIds"
                                :options="classificationOptions" :disabled="!isDraft && !canClassify" />
                            <div v-if="!isDraft && canClassify" class="col-span-2 flex items-center justify-end gap-2">
                                <small class="text-muted-color">Sınıflandırma iç bilgidir; kesilmiş irsaliyede de değiştirilebilir.</small>
                                <Button label="Sınıflandırmayı kaydet" icon="pi pi-tags" size="small" outlined :disabled="!classificationChanged"
                                    :loading="savingClassification" @click="saveClassification" />
                            </div>
                        </div>
                    </div>

                    <h3 class="text-lg font-semibold mb-2">Kalemler</h3>
                    <DocumentLinesGrid v-model="form.lines" :priced="false" optionalPrice :disabled="!isDraft" />
                    <div v-if="total" class="flex justify-end mt-4 text-lg font-semibold">Mal bedeli: {{ total }} ₺</div>

                    <div class="flex flex-col gap-1 mt-6">
                        <label class="font-semibold" for="despatch-notes">Notlar</label>
                        <Textarea id="despatch-notes" v-model="form.notes" rows="2" maxlength="2000" :disabled="!isDraft" />
                    </div>
                </TabPanel>

                <TabPanel value="shipment">
                    <div class="flex flex-wrap items-center gap-4 mb-4">
                        <span class="font-semibold">Taşıma Şekli</span>
                        <SelectButton v-model="form.byCarrier" :options="[{ label: 'Şoför ve araç', value: false }, { label: 'Taşıyıcı firma', value: true }]"
                            optionLabel="label" optionValue="value" :allowEmpty="false" :disabled="!isDraft" />
                    </div>

                    <div v-if="form.byCarrier" class="grid grid-cols-1 md:grid-cols-4 gap-4">
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Taşıyıcı VKN / TCKN</label>
                            <InputText v-model="form.transport.carrierTaxNumber" maxlength="11" :disabled="!isDraft" class="field-required" />
                        </div>
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Taşıyıcı Unvanı</label>
                            <InputText v-model="form.transport.carrierName" :disabled="!isDraft" class="field-required" />
                        </div>
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Taşıyıcı İli</label>
                            <InputText v-model="form.transport.carrierCity" :disabled="!isDraft" class="field-required" />
                        </div>
                        <div class="flex flex-col gap-1">
                            <label class="font-semibold text-sm">Taşıyıcı İlçesi</label>
                            <InputText v-model="form.transport.carrierDistrict" :disabled="!isDraft" class="field-required" />
                        </div>
                    </div>

                    <div v-else class="flex flex-col gap-4">
                        <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
                            <div class="flex flex-col gap-1 md:col-span-4 xl:col-span-2">
                                <label class="font-semibold text-sm" for="saved-driver">Kayıtlı Şoför</label>
                                <Select inputId="saved-driver" v-model="selectedDriver" :options="driverOptions" optionLabel="label" optionValue="value" filter
                                    :disabled="!isDraft || !driverOptions.length" :placeholder="driverOptions.length ? 'Şoför seçin' : 'Kayıtlı şoför yok'" fluid />
                                <small class="text-muted-color">
                                    Şoförler ve plakalar <router-link :to="{ name: 'drivers-vehicles' }" class="text-primary">Ayarlar › Şoför ve Araçlar</router-link>
                                    ekranında tutulur.
                                </small>
                            </div>
                        </div>
                        <div class="grid grid-cols-1 md:grid-cols-5 gap-4">
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Şoför Adı</label>
                                <InputText v-model="form.transport.driverName" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Şoför Soyadı</label>
                                <InputText v-model="form.transport.driverSurname" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Şoför TCKN</label>
                                <InputText v-model="form.transport.driverIdNumber" maxlength="11" inputmode="numeric" :disabled="!isDraft" class="field-required" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Araç Plakası</label>
                                <Select v-model="form.transport.vehiclePlate" :options="vehiclePlates" editable :disabled="!isDraft" fluid class="field-required"
                                    placeholder="34ABC123" />
                            </div>
                            <div class="flex flex-col gap-1">
                                <label class="font-semibold text-sm">Dorse Plakası</label>
                                <Select v-model="form.transport.trailerPlate" :options="trailerPlates" editable showClear :disabled="!isDraft" fluid />
                            </div>
                        </div>
                    </div>
                </TabPanel>
            </TabPanels>
        </Tabs>
    </div>
</template>
