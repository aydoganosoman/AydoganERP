<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { planOptions, tenantApi, tenantErrorMessage } from '@/lib/tenants';

const props = defineProps<{ plans: string[] }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ created: [id: string] }>();

const toast = useToast();
const saving = ref(false);
const error = ref('');
const form = ref({ name: '', subdomain: '', customDomain: '', plan: 'Basic' });
const subdomainTouched = ref(false);

watch(visible, (open) => {
    if (open) {
        form.value = { name: '', subdomain: '', customDomain: '', plan: props.plans[0] ?? 'Basic' };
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
const canSave = computed(() => form.value.name.trim().length > 0 && subdomainValid.value && !!form.value.plan);

async function save() {
    if (!canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        const { id } = await tenantApi.create({
            name: form.value.name.trim(),
            subdomain: form.value.subdomain,
            customDomain: form.value.customDomain.trim() || null,
            plan: form.value.plan
        });
        toast.add({ severity: 'success', summary: `${form.value.name.trim()} oluşturuldu.`, life: 3000 });
        visible.value = false;
        emit('created', id);
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kiracı oluşturulamadı.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Yeni Kiracı" modal :style="{ width: '32rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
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
                <label for="tenant-plan" class="font-medium">Plan</label>
                <Select id="tenant-plan" v-model="form.plan" :options="planOptions(plans)" optionLabel="label" optionValue="value" />
            </div>
            <p class="text-sm text-muted-color m-0">Varsayılan firma kiracıyla birlikte oluşturulur. Kiracının henüz kullanıcısı olmaz; ilk kullanıcıyı içeri girip davet edebilirsiniz.</p>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Oluştur" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
