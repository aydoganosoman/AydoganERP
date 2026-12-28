<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import AdminGrantResult from '@/components/admin/AdminGrantResult.vue';
import {
    customerTypeOptions,
    isEmail,
    planOptions,
    tenantApi,
    tenantErrorMessage,
    type CustomerTypeCode,
    type LicenseStatusCode,
    type TenantAdminGrant
} from '@/lib/tenants';

const props = defineProps<{ plans: string[] }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ created: [id: string] }>();

const toast = useToast();
const saving = ref(false);
const error = ref('');
const includeBilling = ref(false);
const form = ref({
    name: '',
    subdomain: '',
    customDomain: '',
    plan: 'Basic',
    adminEmail: '',
    licenseMode: 'Active' as 'Active' | 'Trial',
    endsAt: null as Date | null,
    customerType: 0 as CustomerTypeCode,
    legalTitle: '',
    taxNumber: '',
    taxOffice: '',
    billingEmail: '',
    phone: '',
    addressLine: ''
});

// After creation the dialog shows how the administrator was set up before it hands over to the detail screen.
const created = ref<{ id: string; admin: TenantAdminGrant } | null>(null);
const subdomainTouched = ref(false);

const licenseModeOptions = [
    { value: 'Active', label: 'Aktif Lisans' },
    { value: 'Trial', label: 'Deneme (Trial)' }
];

watch(visible, (open) => {
    if (open) {
        form.value = {
            name: '',
            subdomain: '',
            customDomain: '',
            plan: props.plans[0] ?? 'Basic',
            adminEmail: '',
            licenseMode: 'Active',
            endsAt: null,
            customerType: 0,
            legalTitle: '',
            taxNumber: '',
            taxOffice: '',
            billingEmail: '',
            phone: '',
            addressLine: ''
        };
        includeBilling.value = false;
        created.value = null;
        subdomainTouched.value = false;
        error.value = '';
    }
});

watch(
    () => form.value.licenseMode,
    (mode) => {
        if (mode === 'Trial' && !form.value.endsAt) {
            const d = new Date();
            d.setDate(d.getDate() + 14);
            form.value.endsAt = d;
        }
    }
);

// Suggest a subdomain from the name until the user types one.
watch(
    () => form.value.name,
    (name) => {
        if (!subdomainTouched.value) form.value.subdomain = slugify(name);
    }
);

function slugify(text: string): string {
    const map: Record<string, string> = { ç: 'c', ğ: 'g', ı: 'i', ö: 'o', ş: 's', ü: 'u' };
    return text
        .toLocaleLowerCase('tr-TR')
        .replace(/[çğıöşü]/g, (c) => map[c])
        .replace(/[^a-z0-9]+/g, '-')
        .replace(/^-+|-+$/g, '')
        .slice(0, 63);
}

const subdomainValid = computed(() => /^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$/.test(form.value.subdomain));
const emailValid = computed(() => isEmail(form.value.adminEmail));
const billingTaxValid = computed(() => !includeBilling.value || !form.value.taxNumber.trim() || /^[0-9]{10,11}$/.test(form.value.taxNumber.trim()));
const billingEmailValid = computed(() => !includeBilling.value || !form.value.billingEmail.trim() || isEmail(form.value.billingEmail));
const canSave = computed(
    () =>
        form.value.name.trim().length > 0 &&
        subdomainValid.value &&
        !!form.value.plan &&
        emailValid.value &&
        billingTaxValid.value &&
        billingEmailValid.value
);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        const isTrial = form.value.licenseMode === 'Trial';
        const licenseStatus: LicenseStatusCode = isTrial ? 0 : 1;
        created.value = await tenantApi.create({
            name: form.value.name.trim(),
            subdomain: form.value.subdomain,
            customDomain: form.value.customDomain.trim() || null,
            plan: form.value.plan,
            adminEmail: form.value.adminEmail.trim(),
            licenseStatus,
            licenseEndsAt: !isTrial && form.value.endsAt ? form.value.endsAt.toISOString() : null,
            trialEndsAt: isTrial && form.value.endsAt ? form.value.endsAt.toISOString() : null,
            billing: includeBilling.value
                ? {
                      customerType: form.value.customerType,
                      legalTitle: form.value.legalTitle.trim() || form.value.name.trim(),
                      taxNumber: form.value.taxNumber.trim() || null,
                      taxOffice: form.value.taxOffice.trim() || null,
                      billingEmail: form.value.billingEmail.trim() || form.value.adminEmail.trim(),
                      phone: form.value.phone.trim() || null,
                      addressLine: form.value.addressLine.trim() || null
                  }
                : null
        });
        toast.add({ severity: 'success', summary: `${form.value.name.trim()} oluşturuldu.`, life: 3000 });
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kiracı oluşturulamadı.');
    } finally {
        saving.value = false;
    }
}

// Closing the dialog any way after creation opens the new tenant, once.
function finish() {
    const id = created.value?.id;
    created.value = null;
    visible.value = false;
    if (id) emit('created', id);
}
</script>

<template>
    <Dialog v-model:visible="visible" :header="created ? 'Kiracı oluşturuldu' : 'Yeni Kiracı / Müşteri'" modal :style="{ width: '38rem' }"
        :breakpoints="{ '640px': '95vw' }" @hide="created && finish()">
        <div v-if="created" class="flex flex-col gap-4">
            <AdminGrantResult :grant="created.admin" email-dispatched />
            <div class="flex justify-end">
                <Button label="Kiracıya git" icon="pi pi-arrow-right" iconPos="right" @click="finish" />
            </div>
        </div>
        <form v-else class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                <div class="flex flex-col gap-2">
                    <label for="tenant-name" class="font-medium">Kiracı adı *</label>
                    <InputText id="tenant-name" v-model="form.name" maxlength="150" autofocus />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="tenant-subdomain" class="font-medium">Alt alan adı *</label>
                    <InputText id="tenant-subdomain" v-model="form.subdomain" maxlength="63" :invalid="form.subdomain.length > 0 && !subdomainValid"
                        @input="subdomainTouched = true" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="tenant-admin" class="font-medium">Açılış yöneticisi e-postası *</label>
                    <InputText id="tenant-admin" v-model="form.adminEmail" type="email" maxlength="150" placeholder="yonetici@ornekfirma.com"
                        :invalid="form.adminEmail.length > 0 && !emailValid" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="tenant-domain" class="font-medium">Özel alan adı <span class="text-muted-color font-normal">(isteğe bağlı)</span></label>
                    <InputText id="tenant-domain" v-model="form.customDomain" maxlength="150" placeholder="erp.ornekfirma.com" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="tenant-plan" class="font-medium">Plan</label>
                    <Select id="tenant-plan" v-model="form.plan" :options="planOptions(plans)" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="tenant-lic-mode" class="font-medium">Başlangıç Lisansı</label>
                    <Select id="tenant-lic-mode" v-model="form.licenseMode" :options="licenseModeOptions" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2 md:col-span-2">
                    <label for="tenant-lic-end" class="font-medium">
                        {{ form.licenseMode === 'Trial' ? 'Deneme Bitiş Tarihi' : 'Lisans Bitiş Tarihi (boş = süresiz)' }}
                    </label>
                    <DatePicker id="tenant-lic-end" v-model="form.endsAt" dateFormat="dd.mm.yy" showIcon showButtonBar fluid />
                </div>
            </div>

            <div class="border-t border-surface pt-3">
                <div class="flex items-center gap-2 mb-3">
                    <Checkbox id="include-billing" v-model="includeBilling" binary />
                    <label for="include-billing" class="font-medium cursor-pointer">Müşteri fatura bilgilerini şimdi gir</label>
                </div>

                <div v-if="includeBilling" class="grid grid-cols-1 md:grid-cols-2 gap-3">
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-type" class="font-medium">Mükellef Tipi</label>
                        <Select id="new-bill-type" v-model="form.customerType" :options="customerTypeOptions" optionLabel="label" optionValue="value" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-title" class="font-medium">Resmi Ünvan</label>
                        <InputText id="new-bill-title" v-model="form.legalTitle" maxlength="250" :placeholder="form.name || 'Resmi ünvan'" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-tax" class="font-medium">VKN / TCKN</label>
                        <InputText id="new-bill-tax" v-model="form.taxNumber" maxlength="11" :invalid="!billingTaxValid" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-office" class="font-medium">Vergi Dairesi</label>
                        <InputText id="new-bill-office" v-model="form.taxOffice" maxlength="100" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-email" class="font-medium">Fatura E-posta</label>
                        <InputText id="new-bill-email" v-model="form.billingEmail" type="email" maxlength="150" :invalid="!billingEmailValid"
                            :placeholder="form.adminEmail || 'muhasebe@firma.com'" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="new-bill-phone" class="font-medium">Telefon</label>
                        <InputText id="new-bill-phone" v-model="form.phone" maxlength="30" />
                    </div>
                    <div class="flex flex-col gap-2 md:col-span-2">
                        <label for="new-bill-addr" class="font-medium">Fatura Adresi</label>
                        <InputText id="new-bill-addr" v-model="form.addressLine" maxlength="500" />
                    </div>
                </div>
            </div>

            <p class="text-sm text-muted-color m-0">Varsayılan firma kiracıyla birlikte oluşturulur.</p>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Oluştur" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
