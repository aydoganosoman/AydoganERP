<script setup lang="ts">
import { todayInTurkey } from '@/lib/turkeyTime';
import { computed, onMounted, ref, watch, nextTick } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import CityDistrictSelect from '@/components/common/CityDistrictSelect.vue';
import TaxOfficeSelect from '@/components/common/TaxOfficeSelect.vue';
import AddressDetailFields from './AddressDetailFields.vue';
import CustomerDocumentList from '@/components/customers/CustomerDocumentList.vue';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import { findTaxpayer } from '@/lib/einvoice';
import {
    customerStatuses,
    customerTypes,
    documentKinds,
    numberTypes,
    partyTypes,
    statusOf,
    type Customer,
    type CustomerBankAccount,
    type CustomerBranch,
    type CustomerContact,
    type CustomerEInvoiceAlias,
    type CustomerNote,
    type CustomerNumber,
    type EInvoiceDocumentKind
} from '@/lib/customers';
import { useAuthStore } from '@/stores/auth';

const route = useRoute();
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const { options: currencyOptions } = useCurrencies();

const isNew = computed(() => route.name === 'customer-new');
const canEdit = computed(() => auth.hasPermission(isNew.value ? 'customer.create' : 'customer.update'));
const canCreate = computed(() => auth.hasPermission('customer.create'));
const canLookUpTaxpayer = computed(() => auth.hasPermission('einvoice.read'));

const loading = ref(true);
const saving = ref(false);
const error = ref('');
const codeWarning = ref('');
const status = ref(0);
const changingStatus = ref(false);
const activeTab = ref('aliases');

// A saved customer opens read-only; "Düzenle" unlocks the form and "Vazgeç" puts the saved values back.
const editing = ref(false);
const saved = ref<Customer | null>(null);
const copiedFrom = ref('');
const readonly = computed(() => !canEdit.value || !editing.value);

function emptyForm() {
    return {
        code: '',
        customerName: '',
        name: '' as string | null,
        surName: '' as string | null,
        type: 0,
        partyType: 2,
        taxNumber: '' as string | null,
        taxOffice: null as string | null,
        taxOfficeCode: null as string | null,
        email: '' as string | null,
        phone: '' as string | null,
        fax: '' as string | null,
        website: '' as string | null,
        cityId: null as string | null,
        districtId: null as string | null,
        addressLine: '' as string | null,
        neighborhood: null as string | null,
        street: null as string | null,
        buildingNumber: null as string | null,
        doorNumber: null as string | null,
        postalCode: null as string | null,
        salesDueDays: null as number | null,
        purchaseDueDays: null as number | null,
        categoryId1: null as string | null,
        categoryId2: null as string | null,
        categoryId3: null as string | null,
        eInvoiceAliases: [] as CustomerEInvoiceAlias[],
        bankAccounts: [] as CustomerBankAccount[],
        branches: [] as CustomerBranch[],
        contacts: [] as CustomerContact[],
        numbers: [] as CustomerNumber[],
        notes: [] as CustomerNote[]
    };
}

const form = ref(emptyForm());

onMounted(() => {
    load();
    loadCategories();
});
// New, copy and detail share this component, so a route change within it reloads the form.
watch(
    () => route.fullPath,
    () => (route.name === 'customer-new' || route.name === 'customer-detail') && load()
);

async function load() {
    loading.value = true;
    attempted.value = false;
    error.value = '';
    codeWarning.value = '';
    copiedFrom.value = '';
    try {
        if (isNew.value) {
            editing.value = true;
            saved.value = null;
            form.value = emptyForm();
            const copyFrom = typeof route.query.copyFrom === 'string' ? route.query.copyFrom : '';
            if (copyFrom) {
                const { data } = await api.get<Customer>(`/customers/${copyFrom}`);
                fill(data);
                clearForCopy();
                copiedFrom.value = data.customerName;
            } else {
                const { data } = await api.get('/customers/next-code');
                form.value.code = data.code;
            }
        } else {
            editing.value = false;
            const { data } = await api.get<Customer>(`/customers/${route.params.id}`);
            saved.value = data;
            fill(data);
        }
    } catch (e) {
        error.value = apiErrorMessage(e, 'Müşteri yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

// A real person's title follows the first and last name for as long as it is still exactly those; a title typed by hand stays.
function setPersonName(field: 'name' | 'surName', value: string) {
    const fullName = () => [form.value.name, form.value.surName].map((part) => part?.trim()).filter(Boolean).join(' ');
    const title = form.value.customerName.trim();
    const follows = !title || title === fullName();
    form.value[field] = value;
    if (follows) form.value.customerName = fullName();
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
        taxOfficeCode: c.taxInfo?.taxOfficeCode ?? null,
        email: c.contact?.email,
        phone: c.contact?.phone,
        fax: c.contact?.fax ?? null,
        website: c.contact?.website ?? null,
        cityId: c.address?.cityId,
        districtId: c.address?.districtId,
        addressLine: c.address?.line,
        neighborhood: c.address?.neighborhood ?? null,
        street: c.address?.street ?? null,
        buildingNumber: c.address?.buildingNumber ?? null,
        doorNumber: c.address?.doorNumber ?? null,
        postalCode: c.address?.postalCode ?? null,
        salesDueDays: c.salesDueDays ?? null,
        purchaseDueDays: c.purchaseDueDays ?? null,
        categoryId1: c.categoryId1 ?? null,
        categoryId2: c.categoryId2 ?? null,
        categoryId3: c.categoryId3 ?? null,
        eInvoiceAliases: (c.eInvoiceAliases ?? []).map((a) => ({ ...a })),
        bankAccounts: c.bankAccounts.map((b) => ({ ...b })),
        branches: c.branches.map((b) => ({ ...b, contact: { ...b.contact }, address: { ...b.address } })),
        contacts: c.contacts.map((p) => ({ ...p })),
        numbers: c.numbers.map((n) => ({ ...n })),
        notes: c.notes.map((n) => ({ ...n, date: n.date.slice(0, 10) }))
    };
}

/** A copy is a new customer: no code, no ids, and the notes stay with the original. */
function clearForCopy() {
    const f = form.value;
    f.code = '';
    f.eInvoiceAliases.forEach((a) => (a.id = null));
    f.bankAccounts.forEach((b) => (b.id = null));
    f.branches.forEach((b) => (b.id = null));
    f.contacts.forEach((p) => (p.id = null));
    f.numbers.forEach((n) => (n.id = null));
    f.notes = [];
}

function startEditing() {
    editing.value = true;
}

function cancelEditing() {
    attempted.value = false;
    error.value = '';
    if (isNew.value) {
        router.push({ name: 'customers' });
        return;
    }
    if (saved.value) fill(saved.value);
    editing.value = false;
}

function copyCustomer() {
    router.push({ name: 'customer-new', query: { copyFrom: String(route.params.id) } });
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
        taxOfficeCode: blank(f.taxOffice) ? f.taxOfficeCode : null,
        email: blank(f.email),
        phone: blank(f.phone),
        fax: blank(f.fax),
        website: blank(f.website),
        cityId: f.cityId,
        districtId: f.districtId,
        addressLine: blank(f.addressLine),
        neighborhood: blank(f.neighborhood),
        street: blank(f.street),
        buildingNumber: blank(f.buildingNumber),
        doorNumber: blank(f.doorNumber),
        postalCode: blank(f.postalCode),
        salesDueDays: f.salesDueDays,
        purchaseDueDays: f.purchaseDueDays,
        categoryId1: f.categoryId1,
        categoryId2: f.categoryId2,
        categoryId3: f.categoryId3,
        eInvoiceAliases: f.eInvoiceAliases.map((a) => ({ alias: a.alias.trim(), documentKind: a.documentKind, isDefault: a.isDefault })),
        bankAccounts: f.bankAccounts.map((b, i) => ({ id: b.id ?? null, iban: b.iban.replace(/\s+/g, '').toUpperCase(), bankName: b.bankName.trim(), currencyType: b.currencyType, sortOrder: i })),
        branches: f.branches.map((b) => ({
            id: b.id ?? null,
            name: b.name.trim(),
            email: blank(b.contact.email),
            phone: blank(b.contact.phone),
            cityId: b.address.cityId,
            districtId: b.address.districtId,
            addressLine: blank(b.address.line),
            neighborhood: blank(b.address.neighborhood),
            street: blank(b.address.street),
            buildingNumber: blank(b.address.buildingNumber),
            doorNumber: blank(b.address.doorNumber),
            postalCode: blank(b.address.postalCode)
        })),
        contacts: f.contacts.map((p) => ({ id: p.id ?? null, name: p.name.trim(), surname: p.surname.trim(), title: blank(p.title), gsm: blank(p.gsm), email: blank(p.email) })),
        numbers: f.numbers.map((n) => ({ id: n.id ?? null, numberType: n.numberType, description: n.description.trim() })),
        notes: f.notes.map((n) => ({ id: n.id ?? null, date: n.date, note: n.note.trim() }))
    };
}

// --- Field messages: shown under each field once saving has been tried, and cleared as the field is corrected. ---
const attempted = ref(false);
const emailPattern = /^[^@\s]+@[^@\s]+$/;

/** What is wrong, by the id of the field's input, in the order the fields appear on the page. */
const fieldErrors = computed(() => {
    const f = form.value;
    const errors: Record<string, string> = {};
    const checkEmail = (id: string, value: string | null | undefined) => {
        if (value?.trim() && !emailPattern.test(value.trim())) errors[id] = 'E-posta adresi geçerli değil.';
    };
    if (isNew.value && !f.code.trim()) errors['c-code'] = 'Kod gerekli.';
    if (!f.customerName.trim()) errors['c-title'] = 'Ad / Unvan gerekli.';
    if (f.taxNumber?.trim() && !/^(\d{10}|\d{11})$/.test(f.taxNumber.trim())) errors['c-taxno'] = 'VKN 10, TCKN 11 haneli bir sayı olmalı.';
    checkEmail('c-email', f.email);
    f.branches.forEach((b, i) => checkEmail(`br-email-${i}`, b.contact.email));
    f.contacts.forEach((c, i) => checkEmail(`ct-email-${i}`, c.email));
    return errors;
});
const shownErrors = computed<Record<string, string>>(() => (attempted.value && editing.value ? fieldErrors.value : {}));

/** Opens the tab that holds the field, if it is in one, and puts the cursor there. */
async function showField(id: string) {
    if (id.startsWith('br-')) activeTab.value = 'branches';
    if (id.startsWith('ct-')) activeTab.value = 'contacts';
    await nextTick();
    const input = document.getElementById(id);
    input?.scrollIntoView({ block: 'center' });
    input?.focus();
}

async function save() {
    if (readonly.value) return;
    attempted.value = true;
    const [first] = Object.keys(fieldErrors.value);
    if (first) {
        await showField(first);
        return;
    }
    saving.value = true;
    error.value = '';
    try {
        if (isNew.value) {
            const { data } = await api.post<Customer>('/customers', { code: form.value.code.trim(), ...payload() });
            toast.add({ severity: 'success', summary: `${data.customerName} kaydedildi.`, life: 3000 });
            router.replace({ name: 'customer-detail', params: { id: data.id } });
        } else {
            const { data } = await api.put<Customer>(`/customers/${route.params.id}`, payload());
            saved.value = data;
            fill(data);
            editing.value = false;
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
        if (saved.value) saved.value.status = value;
        toast.add({ severity: 'success', summary: `Durum: ${statusOf(value).label}`, life: 3000 });
    } catch (e) {
        status.value = previous;
        toast.add({ severity: 'error', summary: 'Durum değiştirilemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        changingStatus.value = false;
    }
}

// Category groups: the Shared categories offered for customers (their group is unmarked or marked "Cari"), shown
// with their parents' names.
const categories = ref<{ value: string; label: string }[]>([]);
async function loadCategories() {
    if (!auth.hasPermission('shared.categories.read')) return;
    try {
        const { data } = await api.get<{ id: string; name: string; parentId: string | null }[]>('/shared/categories', {
            params: { usage: 'Customer' }
        });
        const byId = new Map(data.map((c) => [c.id, c]));
        const path = (id: string, seen = new Set<string>()): string => {
            const c = byId.get(id);
            if (!c) return '';
            if (!c.parentId || seen.has(c.parentId)) return c.name;
            seen.add(id);
            const parent = path(c.parentId, seen);
            return parent ? `${parent} / ${c.name}` : c.name;
        };
        categories.value = data.map((c) => ({ value: c.id, label: path(c.id) })).sort((a, b) => a.label.localeCompare(b.label, 'tr'));
    } catch {
        categories.value = [];
    }
}

// Mailbox aliases: one default per document kind, kept by unticking the others.
function addAlias() {
    const kind: EInvoiceDocumentKind = 1;
    form.value.eInvoiceAliases.push({ id: null, alias: 'urn:mail:', documentKind: kind, isDefault: !hasDefault(kind) });
}
function hasDefault(kind: EInvoiceDocumentKind, except?: CustomerEInvoiceAlias) {
    return form.value.eInvoiceAliases.some((a) => a !== except && a.documentKind === kind && a.isDefault);
}
function onDefaultChange(alias: CustomerEInvoiceAlias) {
    if (!alias.isDefault) return;
    form.value.eInvoiceAliases.forEach((a) => {
        if (a !== alias && a.documentKind === alias.documentKind) a.isDefault = false;
    });
}
function onKindChange(alias: CustomerEInvoiceAlias) {
    if (alias.isDefault && hasDefault(alias.documentKind, alias)) alias.isDefault = false;
}
const aliasKey = (alias: string, kind: number) => `${kind}|${alias.trim().toLocaleLowerCase('tr')}`;
const duplicateAliases = computed(() => {
    const seen = new Set<string>();
    const duplicates = new Set<string>();
    for (const a of form.value.eInvoiceAliases) {
        const key = aliasKey(a.alias, a.documentKind);
        if (seen.has(key)) duplicates.add(key);
        seen.add(key);
    }
    return duplicates;
});

// GİB's registry lists the taxpayer's mailboxes; despatch mailboxes are told apart by their name.
const fetchingAliases = ref(false);
async function fetchAliases() {
    const taxNumber = form.value.taxNumber?.trim() ?? '';
    if (!/^(\d{10}|\d{11})$/.test(taxNumber)) {
        toast.add({ severity: 'warn', summary: 'Önce 10 haneli VKN ya da 11 haneli TCKN girin.', life: 4000 });
        return;
    }
    fetchingAliases.value = true;
    try {
        const data = await findTaxpayer(taxNumber);
        const existing = new Set(form.value.eInvoiceAliases.map((a) => aliasKey(a.alias, a.documentKind)));
        let added = 0;
        // Where the integrator does not say which document a box is for, its name is the only clue.
        const found = data.despatchAliases
            ? [...data.aliases.map((alias) => ({ alias, kind: 1 })), ...data.despatchAliases.map((alias) => ({ alias, kind: 2 }))]
            : data.aliases.map((alias) => ({ alias, kind: /irsaliye|despatch/i.test(alias) ? 2 : 1 }));
        for (const { alias, kind } of found as { alias: string; kind: EInvoiceDocumentKind }[]) {
            if (existing.has(aliasKey(alias, kind))) continue;
            existing.add(aliasKey(alias, kind));
            form.value.eInvoiceAliases.push({ id: null, alias, documentKind: kind, isDefault: false });
            added++;
        }
        for (const kind of [1, 2] as EInvoiceDocumentKind[]) {
            const first = form.value.eInvoiceAliases.find((a) => a.documentKind === kind);
            if (first && !hasDefault(kind)) first.isDefault = true;
        }
        if (!form.value.customerName.trim()) form.value.customerName = data.name;
        toast.add(
            added
                ? { severity: 'success', summary: `${added} posta kutusu eklendi.`, detail: data.name, life: 4000 }
                : { severity: 'info', summary: 'Yeni posta kutusu yok; hepsi listede.', life: 4000 }
        );
    } catch (e: any) {
        toast.add(
            e?.response?.status === 404
                ? { severity: 'warn', summary: 'Bu numara GİB e-Fatura mükellef listesinde yok.', life: 6000 }
                : { severity: 'error', summary: 'Mükellef sorgulanamadı', detail: apiErrorMessage(e), life: 6000 }
        );
    } finally {
        fetchingAliases.value = false;
    }
}

const today = () => todayInTurkey();
const formatDateTime = (value: string | null | undefined) =>
    value ? new Date(value).toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' }) : '';

function addBank() {
    form.value.bankAccounts.push({ id: null, iban: '', bankName: '', currencyType: DEFAULT_CURRENCY, sortOrder: form.value.bankAccounts.length });
}
function addBranch() {
    form.value.branches.push({
        id: null,
        name: '',
        contact: { email: null, phone: null },
        address: { cityId: null, districtId: null, line: null, neighborhood: null, street: null, buildingNumber: null, doorNumber: null, postalCode: null }
    });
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

        <form v-else class="flex flex-col gap-4" novalidate @submit.prevent="save">
            <div class="card">
                <div class="flex flex-wrap justify-between items-start gap-3 mb-4">
                    <div>
                        <h2 class="text-2xl font-bold m-0">{{ isNew ? 'Yeni Müşteri' : form.customerName }}</h2>
                        <p v-if="!isNew" class="text-muted-color m-0 mt-1">{{ form.code }}</p>
                    </div>
                    <div class="flex flex-wrap items-center gap-2">
                        <Select v-if="!isNew" :modelValue="status" :options="customerStatuses" optionLabel="label" optionValue="value"
                            :disabled="!canEdit || changingStatus || editing" aria-label="Durum" @update:modelValue="changeStatus">
                            <template #value="{ value }">
                                <Tag :value="statusOf(value).label" :severity="statusOf(value).severity" />
                            </template>
                        </Select>
                        <template v-if="editing">
                            <Button type="button" label="Vazgeç" icon="pi pi-times" severity="secondary" text :disabled="saving" @click="cancelEditing" />
                            <Button v-if="canEdit" type="submit" label="Kaydet" icon="pi pi-check" :loading="saving" />
                        </template>
                        <template v-else-if="!isNew">
                            <Button v-if="canCreate" type="button" label="Kopyala" icon="pi pi-copy" severity="secondary" outlined @click="copyCustomer" />
                            <Button v-if="canEdit" type="button" label="Düzenle" icon="pi pi-pencil" @click="startEditing" />
                        </template>
                    </div>
                </div>

                <Message v-if="copiedFrom" severity="info" class="mb-4">"{{ copiedFrom }}" kaydından kopyalandı. Kodu girip kaydedin; notlar kopyalanmaz.</Message>
                <Message v-if="error" severity="error" class="mb-4">{{ error }}</Message>
                <Message v-if="Object.keys(shownErrors).length" severity="error" class="mb-4">
                    Kaydedilmedi: {{ Object.keys(shownErrors).length }} alanı düzeltin.
                </Message>

                <fieldset :disabled="readonly" class="border-0 p-0 m-0 grid grid-cols-1 lg:grid-cols-2 gap-6">
                    <!-- Left: identity, tax and contact -->
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4 content-start">
                        <div v-if="isNew" class="flex flex-col gap-2 md:col-span-2">
                            <label for="c-code" class="font-medium">Kod</label>
                            <InputText id="c-code" v-model="form.code" maxlength="50" @blur="checkCode" :invalid="!!shownErrors['c-code']" />
                            <small v-if="shownErrors['c-code']" class="text-red-500">{{ shownErrors['c-code'] }}</small>
                            <small v-if="codeWarning" class="text-orange-500">{{ codeWarning }}</small>
                        </div>
                        <div class="flex flex-col gap-2 md:col-span-2">
                            <label for="c-title" class="font-medium">Ad / Unvan</label>
                            <InputText id="c-title" v-model="form.customerName" maxlength="250" :invalid="!!shownErrors['c-title']" />
                            <small v-if="shownErrors['c-title']" class="text-red-500">{{ shownErrors['c-title'] }}</small>
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="c-type" class="font-medium">Tür</label>
                            <Select inputId="c-type" v-model="form.type" :options="customerTypes" optionLabel="label" optionValue="value" :disabled="readonly" fluid />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label class="font-medium">Kişi türü</label>
                            <SelectButton v-model="form.partyType" :options="partyTypes" optionLabel="label" optionValue="value" :allowEmpty="false" :disabled="readonly" />
                        </div>
                        <template v-if="form.partyType === 1">
                            <div class="flex flex-col gap-2">
                                <label for="c-name" class="font-medium">Ad</label>
                                <InputText id="c-name" :modelValue="form.name" maxlength="100" @update:modelValue="(value) => setPersonName('name', value ?? '')" />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="c-surname" class="font-medium">Soyad</label>
                                <InputText id="c-surname" :modelValue="form.surName" maxlength="100" @update:modelValue="(value) => setPersonName('surName', value ?? '')" />
                            </div>
                        </template>
                        <div class="flex flex-col gap-2">
                            <label for="c-taxno" class="font-medium">{{ form.partyType === 1 ? 'TCKN / VKN' : 'VKN' }}</label>
                            <InputText id="c-taxno" v-model="form.taxNumber" maxlength="20" :invalid="!!shownErrors['c-taxno']" />
                            <small v-if="shownErrors['c-taxno']" class="text-red-500">{{ shownErrors['c-taxno'] }}</small>
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="c-taxoffice" class="font-medium">Vergi dairesi</label>
                            <TaxOfficeSelect v-model:name="form.taxOffice" v-model:code="form.taxOfficeCode" inputId="c-taxoffice" :cityId="form.cityId" :disabled="readonly" />
                        </div>
                        <div class="flex flex-col gap-2">
                            <label for="c-email" class="font-medium">E-posta</label>
                            <InputText id="c-email" v-model="form.email" type="email" maxlength="150" :invalid="!!shownErrors['c-email']" />
                            <small v-if="shownErrors['c-email']" class="text-red-500">{{ shownErrors['c-email'] }}</small>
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
                    </div>

                    <!-- Right: address, payment terms and category groups -->
                    <div class="flex flex-col gap-4">
                        <CityDistrictSelect v-model:cityId="form.cityId" v-model:districtId="form.districtId" idPrefix="c" :disabled="readonly" />
                        <AddressDetailFields
                            v-model:neighborhood="form.neighborhood"
                            v-model:street="form.street"
                            v-model:buildingNumber="form.buildingNumber"
                            v-model:doorNumber="form.doorNumber"
                            v-model:postalCode="form.postalCode"
                            idPrefix="c"
                            :disabled="readonly"
                        />
                        <div class="flex flex-col gap-2">
                            <label for="c-address" class="font-medium">Adres</label>
                            <Textarea id="c-address" v-model="form.addressLine" rows="2" maxlength="500" autoResize />
                        </div>
                        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                            <div class="flex flex-col gap-2">
                                <label for="c-sales-due" class="font-medium">Satış vadesi</label>
                                <InputNumber inputId="c-sales-due" v-model="form.salesDueDays" :min="0" :max="365" suffix=" gün" :disabled="readonly" fluid />
                            </div>
                            <div class="flex flex-col gap-2">
                                <label for="c-purchase-due" class="font-medium">Alış vadesi</label>
                                <InputNumber inputId="c-purchase-due" v-model="form.purchaseDueDays" :min="0" :max="365" suffix=" gün" :disabled="readonly" fluid />
                            </div>
                        </div>
                        <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                            <div v-for="n in 3" :key="n" class="flex flex-col gap-2">
                                <label :for="`c-category-${n}`" class="font-medium">Kategori grubu {{ n }}</label>
                                <Select
                                    v-if="n === 1"
                                    :inputId="`c-category-${n}`"
                                    v-model="form.categoryId1"
                                    :options="categories"
                                    optionLabel="label"
                                    optionValue="value"
                                    showClear
                                    filter
                                    placeholder="Seçin"
                                    :disabled="readonly"
                                    fluid
                                />
                                <Select
                                    v-else-if="n === 2"
                                    :inputId="`c-category-${n}`"
                                    v-model="form.categoryId2"
                                    :options="categories"
                                    optionLabel="label"
                                    optionValue="value"
                                    showClear
                                    filter
                                    placeholder="Seçin"
                                    :disabled="readonly"
                                    fluid
                                />
                                <Select
                                    v-else
                                    :inputId="`c-category-${n}`"
                                    v-model="form.categoryId3"
                                    :options="categories"
                                    optionLabel="label"
                                    optionValue="value"
                                    showClear
                                    filter
                                    placeholder="Seçin"
                                    :disabled="readonly"
                                    fluid
                                />
                            </div>
                        </div>
                    </div>
                </fieldset>
            </div>

            <div class="card">
                <Tabs v-model:value="activeTab">
                    <TabList>
                        <Tab value="aliases">Posta kutuları ({{ form.eInvoiceAliases.length }})</Tab>
                        <Tab value="banks">Banka hesapları ({{ form.bankAccounts.length }})</Tab>
                        <Tab value="branches">Şubeler ({{ form.branches.length }})</Tab>
                        <Tab value="contacts">Yetkililer ({{ form.contacts.length }})</Tab>
                        <Tab value="numbers">Numaralar ({{ form.numbers.length }})</Tab>
                        <Tab value="notes">Notlar ({{ form.notes.length }})</Tab>
                        <Tab v-if="!isNew" value="documents">Belgeler</Tab>
                    </TabList>
                    <TabPanels>
                        <TabPanel value="aliases">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-for="(a, i) in form.eInvoiceAliases" :key="a.id ?? `new-alias-${i}`" class="grid grid-cols-1 md:grid-cols-[2fr_10rem_8rem_auto] gap-2 items-end">
                                    <div class="flex flex-col gap-1">
                                        <label :for="`al-alias-${i}`" class="text-sm">Etiket</label>
                                        <InputText :id="`al-alias-${i}`" v-model="a.alias" maxlength="250" placeholder="urn:mail:defaultpk@firma.com.tr" class="font-mono"
                                            :invalid="duplicateAliases.has(aliasKey(a.alias, a.documentKind))" />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`al-kind-${i}`" class="text-sm">Belge türü</label>
                                        <Select :inputId="`al-kind-${i}`" v-model="a.documentKind" :options="documentKinds" optionLabel="label" optionValue="value" :disabled="readonly" fluid
                                            @change="onKindChange(a)" />
                                    </div>
                                    <div class="flex items-center gap-2 pb-2">
                                        <Checkbox v-model="a.isDefault" :inputId="`al-default-${i}`" binary :disabled="readonly" @change="onDefaultChange(a)" />
                                        <label :for="`al-default-${i}`" class="text-sm">Varsayılan</label>
                                    </div>
                                    <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Posta kutusunu sil" @click="removeAt(form.eInvoiceAliases, i)" />
                                </div>
                                <small v-if="duplicateAliases.size" class="text-red-500">Aynı etiket aynı belge türü için birden fazla kez girilmiş.</small>
                                <p v-if="!form.eInvoiceAliases.length" class="text-muted-color m-0">Posta kutusu yok.</p>
                                <div v-if="!readonly" class="flex flex-wrap gap-2">
                                    <Button label="Posta kutusu ekle" icon="pi pi-plus" text size="small" @click="addAlias" />
                                    <Button v-if="canLookUpTaxpayer" label="VKN'den getir" icon="pi pi-download" text size="small" :loading="fetchingAliases" @click="fetchAliases" />
                                </div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="banks">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-3">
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
                                        <Select :inputId="`bank-cur-${i}`" v-model="b.currencyType" :options="currencyOptions" optionLabel="label" optionValue="value" filter :disabled="readonly" fluid />
                                    </div>
                                    <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Banka hesabını sil" @click="removeAt(form.bankAccounts, i)" />
                                </div>
                                <p v-if="!form.bankAccounts.length" class="text-muted-color m-0">Banka hesabı yok.</p>
                                <div v-if="!readonly"><Button label="Banka hesabı ekle" icon="pi pi-plus" text size="small" @click="addBank" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="branches">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-4">
                                <div v-for="(b, i) in form.branches" :key="b.id ?? `new-branch-${i}`" class="border border-surface rounded-lg p-4 flex flex-col gap-3">
                                    <div class="grid grid-cols-1 md:grid-cols-[2fr_2fr_1.5fr_auto] gap-2 items-end">
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-name-${i}`" class="text-sm">Şube adı</label>
                                            <InputText :id="`br-name-${i}`" v-model="b.name" maxlength="150" />
                                        </div>
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-email-${i}`" class="text-sm">E-posta</label>
                                            <InputText :id="`br-email-${i}`" v-model="b.contact.email" type="email" maxlength="150" :invalid="!!shownErrors[`br-email-${i}`]" />
                                            <small v-if="shownErrors[`br-email-${i}`]" class="text-red-500">{{ shownErrors[`br-email-${i}`] }}</small>
                                        </div>
                                        <div class="flex flex-col gap-1">
                                            <label :for="`br-phone-${i}`" class="text-sm">Telefon</label>
                                            <InputText :id="`br-phone-${i}`" v-model="b.contact.phone" maxlength="30" />
                                        </div>
                                        <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Şubeyi sil" @click="removeAt(form.branches, i)" />
                                    </div>
                                    <CityDistrictSelect v-model:cityId="b.address.cityId" v-model:districtId="b.address.districtId" :idPrefix="`br-${i}`" :disabled="readonly" />
                                    <AddressDetailFields
                                        v-model:neighborhood="b.address.neighborhood"
                                        v-model:street="b.address.street"
                                        v-model:buildingNumber="b.address.buildingNumber"
                                        v-model:doorNumber="b.address.doorNumber"
                                        v-model:postalCode="b.address.postalCode"
                                        :idPrefix="`br-${i}`"
                                        :disabled="readonly"
                                    />
                                    <div class="flex flex-col gap-1">
                                        <label :for="`br-addr-${i}`" class="text-sm">Adres</label>
                                        <InputText :id="`br-addr-${i}`" v-model="b.address.line" maxlength="500" />
                                    </div>
                                </div>
                                <p v-if="!form.branches.length" class="text-muted-color m-0">Şube yok.</p>
                                <div v-if="!readonly"><Button label="Şube ekle" icon="pi pi-plus" text size="small" @click="addBranch" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="contacts">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-3">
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
                                        <InputText :id="`ct-email-${i}`" v-model="p.email" type="email" maxlength="150" :invalid="!!shownErrors[`ct-email-${i}`]" />
                                        <small v-if="shownErrors[`ct-email-${i}`]" class="text-red-500">{{ shownErrors[`ct-email-${i}`] }}</small>
                                    </div>
                                    <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Yetkiliyi sil" @click="removeAt(form.contacts, i)" />
                                </div>
                                <p v-if="!form.contacts.length" class="text-muted-color m-0">Yetkili yok.</p>
                                <div v-if="!readonly"><Button label="Yetkili ekle" icon="pi pi-plus" text size="small" @click="addContact" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="numbers">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-for="(n, i) in form.numbers" :key="n.id ?? `new-number-${i}`" class="grid grid-cols-1 md:grid-cols-[12rem_1fr_auto] gap-2 items-end">
                                    <div class="flex flex-col gap-1">
                                        <label :for="`nr-type-${i}`" class="text-sm">Tür</label>
                                        <Select :inputId="`nr-type-${i}`" v-model="n.numberType" :options="numberTypes" optionLabel="label" optionValue="value" :disabled="readonly" fluid />
                                    </div>
                                    <div class="flex flex-col gap-1">
                                        <label :for="`nr-desc-${i}`" class="text-sm">Numara</label>
                                        <InputText :id="`nr-desc-${i}`" v-model="n.description" maxlength="100" />
                                    </div>
                                    <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Numarayı sil" @click="removeAt(form.numbers, i)" />
                                </div>
                                <p v-if="!form.numbers.length" class="text-muted-color m-0">Numara yok.</p>
                                <div v-if="!readonly"><Button label="Numara ekle" icon="pi pi-plus" text size="small" @click="addNumber" /></div>
                            </fieldset>
                        </TabPanel>
                        <TabPanel value="notes">
                            <fieldset :disabled="readonly" class="border-0 p-0 m-0 flex flex-col gap-3">
                                <div v-if="!readonly"><Button label="Not ekle" icon="pi pi-plus" text size="small" @click="addNote" /></div>
                                <div v-for="(n, i) in form.notes" :key="n.id ?? `new-note-${i}`" class="flex flex-col gap-1">
                                    <div class="grid grid-cols-1 md:grid-cols-[10rem_1fr_auto] gap-2 items-start">
                                        <InputText v-model="n.date" type="date" aria-label="Not tarihi" />
                                        <Textarea v-model="n.note" rows="2" maxlength="2000" autoResize aria-label="Not" />
                                        <Button v-if="!readonly" icon="pi pi-trash" text severity="danger" aria-label="Notu sil" @click="removeAt(form.notes, i)" />
                                    </div>
                                    <small v-if="n.id && (n.createdBy || n.createdAt)" class="text-muted-color md:ml-[10.5rem]">
                                        <i class="pi pi-user text-xs" /> {{ n.createdBy || 'Bilinmeyen kullanıcı' }}<template v-if="n.createdAt"> · {{ formatDateTime(n.createdAt) }}</template>
                                    </small>
                                    <small v-else-if="!n.id" class="text-muted-color md:ml-[10.5rem]">Yeni not; kaydedince yazan ve saat eklenir.</small>
                                </div>
                                <p v-if="!form.notes.length" class="text-muted-color m-0">Not yok.</p>
                            </fieldset>
                        </TabPanel>
                        <TabPanel v-if="!isNew" value="documents">
                            <CustomerDocumentList :customer-id="String(route.params.id)" :can-edit="canEdit" />
                        </TabPanel>
                    </TabPanels>
                </Tabs>
                <p v-if="editing" class="text-sm text-muted-color mb-0">Sekmelerdeki değişiklikler "Kaydet" ile birlikte kaydedilir.</p>
            </div>
        </form>
    </div>
</template>
