<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import CityDistrictSelect from '@/components/common/CityDistrictSelect.vue';
import api from '@/lib/axios';
import { apiErrorMessage, currencyOptions } from '@/lib/errors';
import {
    customerStatuses,
    customerTypes,
    numberTypes,
    partyTypes,
    statusOf,
    type Customer,
    type CustomerBankAccount,
    type CustomerBranch,
    type CustomerContact,
    type CustomerNote,
    type CustomerNumber
} from '@/lib/customers';
import { useAuthStore } from '@/stores/auth';

const route = useRoute();
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const isNew = computed(() => route.name === 'customer-new');
const canEdit = computed(() => auth.hasPermission(isNew.value ? 'customer.create' : 'customer.update'));

const loading = ref(true);
const saving = ref(false);
const error = ref('');
const codeWarning = ref('');
const status = ref(0);
const changingStatus = ref(false);
const activeTab = ref('banks');

function emptyForm() {
    return {
        code: '',
        customerName: '',
        name: '' as string | null,
        surName: '' as string | null,
        type: 0,
        partyType: 2,
        taxNumber: '' as string | null,
        taxOffice: '' as string | null,
        email: '' as string | null,
        phone: '' as string | null,
        fax: '' as string | null,
        website: '' as string | null,
        cityId: null as string | null,
        districtId: null as string | null,
        addressLine: '' as string | null,
        bankAccounts: [] as CustomerBankAccount[],
        branches: [] as CustomerBranch[],
        contacts: [] as CustomerContact[],
        numbers: [] as CustomerNumber[],
        notes: [] as CustomerNote[]
    };
}

const form = ref(emptyForm());

onMounted(load);
watch(() => route.params.id, () => route.name?.toString().startsWith('customer-') && load());

async function load() {
    loading.value = true;
    error.value = '';
    codeWarning.value = '';
    try {
        if (isNew.value) {
            form.value = emptyForm();
            const { data } = await api.get('/customers/next-code');
            form.value.code = data.code;
        } else {
            const { data } = await api.get<Customer>(`/customers/${route.params.id}`);
            fill(data);
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Müşteri yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function fill(c: Customer) {
    status.value = c.status;
    form.value = {
        code: c.code,
        customerName: c.customerName,
        name: c.name,
        surName: c.surName,
        type: c.type,
        partyType: c.partyType,
        taxNumber: c.taxInfo?.taxNumber,
        taxOffice: c.taxInfo?.taxOffice,
        email: c.contact?.email,
        phone: c.contact?.phone,
        fax: c.contact?.fax ?? null,
        website: c.contact?.website ?? null,
        cityId: c.address?.cityId,
        districtId: c.address?.districtId,
        addressLine: c.address?.line,
        bankAccounts: c.bankAccounts.map((b) => ({ ...b })),
        branches: c.branches.map((b) => ({ ...b, contact: { ...b.contact }, address: { ...b.address } })),
        contacts: c.contacts.map((p) => ({ ...p })),
        numbers: c.numbers.map((n) => ({ ...n })),
        notes: c.notes.map((n) => ({ ...n, date: n.date.slice(0, 10) }))
    };
}

async function checkCode() {
    codeWarning.value = '';
    const code = form.value.code.trim();
    if (!code || !isNew.value) return;
    try {
        const { data } = await api.get('/customers/check-code', { params: { code } });
        if (data.exists) codeWarning.value = `Bu kod "${data.existingCustomerName}" için kullanılıyor.`;
    } catch {
        // The save reports a taken code anyway.
    }
}

const blank = (v: string | null | undefined) => (v && v.trim() ? v.trim() : null);

function payload() {
    const f = form.value;
    return {
        customerName: f.customerName.trim(),
        name: blank(f.name),
        surName: blank(f.surName),
        type: f.type,
        partyType: f.partyType,
        taxNumber: blank(f.taxNumber),
        taxOffice: blank(f.taxOffice),
        email: blank(f.email),
        phone: blank(f.phone),
        fax: blank(f.fax),
        website: blank(f.website),
        cityId: f.cityId,
        districtId: f.districtId,
        addressLine: blank(f.addressLine),
        bankAccounts: f.bankAccounts.map((b, i) => ({ id: b.id ?? null, iban: b.iban.replace(/\s+/g, '').toUpperCase(), bankName: b.bankName.trim(), currencyType: b.currencyType, sortOrder: i })),
        branches: f.branches.map((b) => ({
            id: b.id ?? null,
            name: b.name.trim(),
            email: blank(b.contact.email),
            phone: blank(b.contact.phone),
            cityId: b.address.cityId,
            districtId: b.address.districtId,
            addressLine: blank(b.address.line)
        })),
        contacts: f.contacts.map((p) => ({ id: p.id ?? null, name: p.name.trim(), surname: p.surname.trim(), title: blank(p.title), gsm: blank(p.gsm), email: blank(p.email) })),
        numbers: f.numbers.map((n) => ({ id: n.id ?? null, numberType: n.numberType, description: n.description.trim() })),
        notes: f.notes.map((n) => ({ id: n.id ?? null, date: n.date, note: n.note.trim() }))
    };
}

const canSave = computed(() => form.value.customerName.trim().length > 0 && (!isNew.value || form.value.code.trim().length > 0));

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        if (isNew.value) {
            const { data } = await api.post<Customer>('/customers', { code: form.value.code.trim(), ...payload() });
            toast.add({ severity: 'success', summary: `${data.customerName} kaydedildi.`, life: 3000 });
            router.replace({ name: 'customer-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put<Customer>(`/customers/${route.params.id}`, payload());
            fill(data);
            toast.add({ severity: 'success', summary: 'Değişiklikler kaydedildi.', life: 3000 });
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Müşteri kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

async function changeStatus(value: number) {
    const previous = status.value;
    status.value = value;
    changingStatus.value = true;
    try {
        await api.patch(`/customers/${route.params.id}/status`, { status: value });
        toast.add({ severity: 'success', summary: `Durum: ${statusOf(value).label}`, life: 3000 });
    } catch (e) {
        status.value = previous;
        toast.add({ severity: 'error', summary: 'Durum değiştirilemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        changingStatus.value = false;
    }
}

const today = () => new Date().toISOString().slice(0, 10);

function addBank() {
    form.value.bankAccounts.push({ id: null, iban: '', bankName: '', currencyType: 0, sortOrder: form.value.bankAccounts.length });
}
function addBranch() {
    form.value.branches.push({ id: null, name: '', contact: { email: null, phone: null }, address: { cityId: null, districtId: null, line: null } });
}
function addContact() {
    form.value.contacts.push({ id: null, name: '', surname: '', title: null, gsm: null, email: null });
}
function addNumber() {
    form.value.numbers.push({ id: null, numberType: 1, description: '' });
}
function addNote() {
    form.value.notes.unshift({ id: null, date: today(), note: '' });
}
function removeAt<T>(list: T[], index: number) {
    list.splice(index, 1);
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div>
            <Button label="Müşteriler" icon="pi pi-arrow-left" text size="small" class="-ml-2" @click="router.push({ name: 'customers' })" />
        </div>

        <div v-if="loading" class="card flex justify-center py-12">
            <ProgressSpinner style="width: 3rem; height: 3rem" aria-label="Yükleniyor" />
        </div>

        <form v-else class="flex flex-col gap-4" @submit.prevent="save">
            <div class="card">
                <div class="flex flex-wrap justify-between items-start gap-3 mb-4">
                    <div>
                        <h2 class="text-2xl font-bold m-0">{{ isNew ? 'Yeni Müşteri' : form.customerName }}</h2>
                        <p v-if="!isNew" class="text-muted-color m-0 mt-1">{{ form.code }}</p>
                    </div>
                    <div class="flex items-center gap-2">
                        <Select v-if="!isNew" :modelValue="status" :options="customerStatuses" optionLabel="label" optionValue="value"
                            :disabled="!canEdit || changingStatus" aria-label="Durum" @update:modelValue="changeStatus">
                            <template #value="{ value }">
                                <Tag :value="statusOf(value).label" :severity="statusOf(value).severity" />
                            </template>
                        </Select>
                        <Button v-if="canEdit" type="submit" label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!canSave" />
                    </div>
                </div>

                <Message v-if="error" severity="error" class="mb-4">{{ error }}</Message>

                <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 grid grid-cols-1 md:grid-cols-2 gap-4">
                    <div v-if="isNew" class="flex flex-col gap-2">
                        <label for="c-code" class="font-medium">Kod</label>
                        <InputText id="c-code" v-model="form.code" maxlength="50" @blur="checkCode" />
                        <small v-if="codeWarning" class="text-orange-500">{{ codeWarning }}</small>
                    </div>
                    <div class="flex flex-col gap-2" :class="{ 'md:col-span-2': !isNew }">
                        <label for="c-title" class="font-medium">Ad / Unvan</label>
                        <InputText id="c-title" v-model="form.customerName" maxlength="250" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-type" class="font-medium">Tür</label>
                        <Select inputId="c-type" v-model="form.type" :options="customerTypes" optionLabel="label" optionValue="value" fluid />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label class="font-medium">Kişi türü</label>
                        <SelectButton v-model="form.partyType" :options="partyTypes" optionLabel="label" optionValue="value" :allowEmpty="false" />
                    </div>
                    <template v-if="form.partyType === 1">
                        <div class="flex flex-col gap-2">
                            <label for="c-name" class="font-medium">Ad</label>
                            <InputText id="c-name" v-model="form.name" maxlength="100" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="c-surname" class="font-medium">Soyad</label>
                            <InputText id="c-surname" v-model="form.surName" maxlength="100" />
                        </div>
                    </template>
                    <div class="flex flex-col gap-2">
                        <label for="c-taxno" class="font-medium">{{ form.partyType === 1 ? 'TCKN / Vergi no' : 'Vergi no' }}</label>
                        <InputText id="c-taxno" v-model="form.taxNumber" maxlength="20" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-taxoffice" class="font-medium">Vergi dairesi</label>
                        <InputText id="c-taxoffice" v-model="form.taxOffice" maxlength="100" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-email" class="font-medium">E-posta</label>
                        <InputText id="c-email" v-model="form.email" type="email" maxlength="150" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-phone" class="font-medium">Telefon</label>
                        <InputText id="c-phone" v-model="form.phone" maxlength="30" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-fax" class="font-medium">Faks</label>
                        <InputText id="c-fax" v-model="form.fax" maxlength="30" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="c-web" class="font-medium">Web sitesi</label>
                        <InputText id="c-web" v-model="form.website" maxlength="250" />
                    </div>
                    <div class="md:col-span-2">
                        <CityDistrictSelect v-model:cityId="form.cityId" v-model:districtId="form.districtId" idPrefix="c" :disabled="!canEdit" />
                    </div>
                    <div class="flex flex-col gap-2 md:col-span-2">
                        <label for="c-address" class="font-medium">Adres</label>
                        <Textarea id="c-address" v-model="form.addressLine" rows="2" maxlength="500" autoResize />
                    </div>
                </fieldset>
            </div>

            <div class="card">
                <Tabs v-model:value="activeTab">
                    <TabList>
                        <Tab value="banks">Banka hesapları ({{ form.bankAccounts.length }})</Tab>
                        <Tab value="branches">Şubeler ({{ form.branches.length }})</Tab>
                        <Tab value="contacts">Yetkililer ({{ form.contacts.length }})</Tab>
                        <Tab value="numbers">Numaralar ({{ form.numbers.length }})</Tab>
                        <Tab value="notes">Notlar ({{ form.notes.length }})</Tab>
                    </TabList>
                    <TabPanels>
                        <TabPanel value="banks">
                            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-for="(b, i) in form.bankAccounts" :key="b.id ?? `new-bank-${i}`" class="grid grid-cols-1 md:grid-cols-[2fr_1.5fr_7rem_auto] gap-2 items-end">
                                    <div class="flex flex-col gap-1">
                                        <label :for="`bank-iban-${i}`" class="text-sm">IBAN</label>
                                        <InputText :id="`bank-iban-${i}`" v-model="b.iban" placeholder="TR00 0000 0000 0000 0000 0000 00" class="font-mono" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`bank-name-${i}`" class="text-sm">Banka</label>
                                        <InputText :id="`bank-name-${i}`" v-model="b.bankName" maxlength="150" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`bank-cur-${i}`" class="text-sm">Döviz</label>
                                        <Select :inputId="`bank-cur-${i}`" v-model="b.currencyType" :options="currencyOptions" optionLabel="label" optionValue="value" fluid />
                                    </div>
                                    <Button v-if="canEdit" icon="pi pi-trash" text severity="danger" aria-label="Banka hesabını sil" @click="removeAt(form.bankAccounts, i)" />
                                </div>
                                <p v-if="!form.bankAccounts.length" class="text-muted-color m-0">Banka hesabı yok.</p>
                                <div v-if="canEdit"><Button label="Banka hesabı ekle" icon="pi pi-plus" text size="small" @click="addBank" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="branches">
                            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-4">
                                <div v-for="(b, i) in form.branches" :key="b.id ?? `new-branch-${i}`" class="border border-surface rounded-lg p-4 flex flex-col gap-3">
                                    <div class="grid grid-cols-1 md:grid-cols-[2fr_2fr_1.5fr_auto] gap-2 items-end">
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-name-${i}`" class="text-sm">Şube adı</label>
                                            <InputText :id="`br-name-${i}`" v-model="b.name" maxlength="150" />
                                        </div>
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-email-${i}`" class="text-sm">E-posta</label>
                                            <InputText :id="`br-email-${i}`" v-model="b.contact.email" type="email" maxlength="150" />
                                        </div>
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-phone-${i}`" class="text-sm">Telefon</label>
                                            <InputText :id="`br-phone-${i}`" v-model="b.contact.phone" maxlength="30" />
                                        </div>
                                        <Button v-if="canEdit" icon="pi pi-trash" text severity="danger" aria-label="Şubeyi sil" @click="removeAt(form.branches, i)" />
                                    </div>
                                    <CityDistrictSelect v-model:cityId="b.address.cityId" v-model:districtId="b.address.districtId" :idPrefix="`br-${i}`" :disabled="!canEdit" />
                                    <div class="flex flex-col gap-1">
                                        <label :for="`br-addr-${i}`" class="text-sm">Adres</label>
                                        <InputText :id="`br-addr-${i}`" v-model="b.address.line" maxlength="500" />
                                    </div>
                                </div>
                                <p v-if="!form.branches.length" class="text-muted-color m-0">Şube yok.</p>
                                <div v-if="canEdit"><Button label="Şube ekle" icon="pi pi-plus" text size="small" @click="addBranch" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="contacts">
                            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-for="(p, i) in form.contacts" :key="p.id ?? `new-contact-${i}`" class="grid grid-cols-1 md:grid-cols-[1fr_1fr_1fr_1fr_1.3fr_auto] gap-2 items-end">
                                    <div class="flex flex-col gap-1">
                                        <label :for="`ct-name-${i}`" class="text-sm">Ad</label>
                                        <InputText :id="`ct-name-${i}`" v-model="p.name" maxlength="100" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`ct-surname-${i}`" class="text-sm">Soyad</label>
                                        <InputText :id="`ct-surname-${i}`" v-model="p.surname" maxlength="100" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`ct-title-${i}`" class="text-sm">Unvan</label>
                                        <InputText :id="`ct-title-${i}`" v-model="p.title" maxlength="100" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`ct-gsm-${i}`" class="text-sm">GSM</label>
                                        <InputText :id="`ct-gsm-${i}`" v-model="p.gsm" maxlength="30" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`ct-email-${i}`" class="text-sm">E-posta</label>
                                        <InputText :id="`ct-email-${i}`" v-model="p.email" type="email" maxlength="150" />
                                    </div>
                                    <Button v-if="canEdit" icon="pi pi-trash" text severity="danger" aria-label="Yetkiliyi sil" @click="removeAt(form.contacts, i)" />
                                </div>
                                <p v-if="!form.contacts.length" class="text-muted-color m-0">Yetkili yok.</p>
                                <div v-if="canEdit"><Button label="Yetkili ekle" icon="pi pi-plus" text size="small" @click="addContact" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="numbers">
                            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-for="(n, i) in form.numbers" :key="n.id ?? `new-number-${i}`" class="grid grid-cols-1 md:grid-cols-[12rem_1fr_auto] gap-2 items-end">
                                    <div class="flex flex-col gap-1">
                                        <label :for="`nr-type-${i}`" class="text-sm">Tür</label>
                                        <Select :inputId="`nr-type-${i}`" v-model="n.numberType" :options="numberTypes" optionLabel="label" optionValue="value" fluid />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`nr-desc-${i}`" class="text-sm">Numara</label>
                                        <InputText :id="`nr-desc-${i}`" v-model="n.description" maxlength="100" />
                                    </div>
                                    <Button v-if="canEdit" icon="pi pi-trash" text severity="danger" aria-label="Numarayı sil" @click="removeAt(form.numbers, i)" />
                                </div>
                                <p v-if="!form.numbers.length" class="text-muted-color m-0">Numara yok.</p>
                                <div v-if="canEdit"><Button label="Numara ekle" icon="pi pi-plus" text size="small" @click="addNumber" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="notes">
                            <fieldset :disabled="!canEdit" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-if="canEdit"><Button label="Not ekle" icon="pi pi-plus" text size="small" @click="addNote" /></div>
                                <div v-for="(n, i) in form.notes" :key="n.id ?? `new-note-${i}`" class="grid grid-cols-1 md:grid-cols-[10rem_1fr_auto] gap-2 items-start">
                                    <InputText v-model="n.date" type="date" aria-label="Not tarihi" />
                                    <Textarea v-model="n.note" rows="2" maxlength="2000" autoResize aria-label="Not" />
                                    <Button v-if="canEdit" icon="pi pi-trash" text severity="danger" aria-label="Notu sil" @click="removeAt(form.notes, i)" />
                                </div>
                                <p v-if="!form.notes.length" class="text-muted-color m-0">Not yok.</p>
                            </fieldset>
                        </TabPanel>
                    </TabPanels>
                </Tabs>
                <p v-if="canEdit" class="text-sm text-muted-color mb-0">Sekmelerdeki değişiklikler "Kaydet" ile birlikte kaydedilir.</p>
            </div>
        </form>
    </div>
</template>
