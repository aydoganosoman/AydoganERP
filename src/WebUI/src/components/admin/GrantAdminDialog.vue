<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import AdminGrantResult from '@/components/admin/AdminGrantResult.vue';
import { isEmail, tenantApi, tenantErrorMessage, type TenantAdminGrant } from '@/lib/tenants';

const props = defineProps<{ tenant: { id: string; name: string } | null; email?: string }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ granted: [] }>();

const email = ref('');
const saving = ref(false);
const error = ref('');
const grant = ref<TenantAdminGrant | null>(null);

watch(visible, (open) => {
    if (open) {
        email.value = props.email ?? '';
        error.value = '';
        grant.value = null;
    }
});

const emailValid = computed(() => isEmail(email.value));

async function save() {
    if (!props.tenant || !emailValid.value) return;
    saving.value = true;
    error.value = '';
    try {
        grant.value = await tenantApi.grantAdmin(props.tenant.id, email.value.trim());
        emit('granted');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Yönetici eklenemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" :header="grant ? 'Yönetici eklendi' : 'Kiracı yöneticisi ekle'" modal :style="{ width: '34rem' }"
        :breakpoints="{ '640px': '95vw' }">
        <div v-if="grant" class="flex flex-col gap-4">
            <AdminGrantResult :grant="grant" />
            <div class="flex justify-end">
                <Button label="Kapat" @click="visible = false" />
            </div>
        </div>
        <form v-else class="flex flex-col gap-4" @submit.prevent="save">
            <p class="m-0 text-muted-color">
                Adres <span class="font-medium text-color">{{ tenant?.name }}</span> kiracısının yöneticisi (TenantAdmin) olur. Bu adrese açık bir davet
                varsa yenisiyle değiştirilir.
            </p>
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="flex flex-col gap-2">
                <label for="grant-email" class="font-medium">E-posta</label>
                <InputText id="grant-email" v-model="email" type="email" maxlength="150" autofocus :invalid="email.length > 0 && !emailValid" />
            </div>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Ekle" icon="pi pi-check" type="submit" :loading="saving" :disabled="!emailValid" />
            </div>
        </form>
    </Dialog>
</template>
