<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import AdminGrantResult from '@/components/admin/AdminGrantResult.vue';
import { isEmail, planOptions, tenantApi, tenantErrorMessage, type TenantAdminGrant } from '@/lib/tenants';

const props = defineProps<{ plans: string[] }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ created: [id: string] }>();

const toast = useToast();
const saving = ref(false);
const error = ref('');
const form = ref({ name: '', subdomain: '', customDomain: '', plan: 'Basic', adminEmail: '' });
// After creation the dialog shows how the administrator was set up before it hands over to the detail screen.
const created = ref<{ id: string; admin: TenantAdminGrant } | null>(null);
const subdomainTouched = ref(false);

watch(visible, (open) => {
    if (open) {
        form.value = { name: '', subdomain: '', customDomain: '', plan: props.plans[0] ?? 'Basic', adminEmail: '' };
        created.value = null;
        subdomainTouched.value = false;
        error.value = '';
    }
});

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
const canSave = computed(() => form.value.name.trim().length > 0 && subdomainValid.value && !!form.value.plan && emailValid.value);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        created.value = await tenantApi.create({
            name: form.value.name.trim(),
            subdomain: form.value.subdomain,
            customDomain: form.value.customDomain.trim() || null,
            plan: form.value.plan,
            adminEmail: form.value.adminEmail.trim()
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
    <Dialog v-model:visible="visible" :header="created ? 'Kiracı oluşturuldu' : 'Yeni Kiracı'" modal :style="{ width: '34rem' }"
        :breakpoints="{ '640px': '95vw' }" @hide="created && finish()">
        <div v-if="created" class="flex flex-col gap-4">
            <AdminGrantResult :grant="created.admin" />
            <div class="flex justify-end">
                <Button label="Kiracıya git" icon="pi pi-arrow-right" iconPos="right" @click="finish" />
            </div>
        </div>
        <form v-else class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="flex flex-col gap-2">
                <label for="tenant-name" class="font-medium">Kiracı adı</label>
                <InputText id="tenant-name" v-model="form.name" maxlength="150" autofocus />
            </div>
            <div class="flex flex-col gap-2">
                <label for="tenant-subdomain" class="font-medium">Alt alan adı</label>
                <InputText id="tenant-subdomain" v-model="form.subdomain" maxlength="63" :invalid="form.subdomain.length > 0 && !subdomainValid"
                    @input="subdomainTouched = true" />
                <small class="text-muted-color">Küçük harf, rakam ve tire. Sonradan değiştirilemez.</small>
            </div>
            <div class="flex flex-col gap-2">
                <label for="tenant-domain" class="font-medium">Özel alan adı <span class="text-muted-color font-normal">(isteğe bağlı)</span></label>
                <InputText id="tenant-domain" v-model="form.customDomain" maxlength="150" placeholder="erp.ornekfirma.com" />
            </div>
            <div class="flex flex-col gap-2">
                <label for="tenant-admin" class="font-medium">Açılış e-postası</label>
                <InputText id="tenant-admin" v-model="form.adminEmail" type="email" maxlength="150" placeholder="yonetici@ornekfirma.com"
                    :invalid="form.adminEmail.length > 0 && !emailValid" />
                <small class="text-muted-color">Bu adres kiracının yöneticisi (TenantAdmin) olur. Kayıtlı değilse davet bağlantısı oluşturulur.</small>
            </div>
            <div class="flex flex-col gap-2">
                <label for="tenant-plan" class="font-medium">Plan</label>
                <Select id="tenant-plan" v-model="form.plan" :options="planOptions(plans)" optionLabel="label" optionValue="value" />
            </div>
            <p class="text-sm text-muted-color m-0">Varsayılan firma kiracıyla birlikte oluşturulur.</p>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Oluştur" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
