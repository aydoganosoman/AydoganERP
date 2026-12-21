<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { tenantApi, tenantErrorMessage } from '@/lib/tenants';

const props = defineProps<{
    tenant: { id: string; name: string; subdomain: string; customDomain: string | null } | null;
}>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ saved: [] }>();

const toast = useToast();
const name = ref('');
const customDomain = ref('');
const saving = ref(false);
const error = ref('');

watch(visible, (open) => {
    if (!open || !props.tenant) return;
    name.value = props.tenant.name;
    customDomain.value = props.tenant.customDomain ?? '';
    error.value = '';
});

const canSave = computed(() => name.value.trim().length > 0);

async function save() {
    if (!props.tenant || !canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        await tenantApi.updateProfile(props.tenant.id, {
            name: name.value.trim(),
            customDomain: customDomain.value.trim() || null
        });
        toast.add({ severity: 'success', summary: 'Kiracı bilgileri güncellendi.', life: 3000 });
        visible.value = false;
        emit('saved');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kiracı bilgileri güncellenemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Kiracı Bilgilerini Düzenle" modal :style="{ width: '28rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="flex flex-col gap-2">
                <label for="edit-tenant-name" class="font-medium">Kiracı adı</label>
                <InputText id="edit-tenant-name" v-model="name" maxlength="150" autofocus />
            </div>
            <div class="flex flex-col gap-2">
                <label class="font-medium">Alt alan adı</label>
                <InputText :modelValue="tenant?.subdomain ?? ''" disabled />
                <small class="text-muted-color">Alt alan adı oluşturulduktan sonra değiştirilemez.</small>
            </div>
            <div class="flex flex-col gap-2">
                <label for="edit-tenant-domain" class="font-medium">Özel alan adı <span class="text-muted-color font-normal">(isteğe bağlı)</span></label>
                <InputText id="edit-tenant-domain" v-model="customDomain" maxlength="150" placeholder="erp.ornekfirma.com" />
            </div>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
