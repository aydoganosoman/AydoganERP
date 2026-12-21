<script setup lang="ts">
import { ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { tenantApi, tenantErrorMessage } from '@/lib/tenants';

const props = defineProps<{ tenant: { id: string; name: string } | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ suspended: [] }>();

const toast = useToast();
const reason = ref('');
const saving = ref(false);
const error = ref('');

watch(visible, (open) => {
    if (open) {
        reason.value = '';
        error.value = '';
    }
});

async function submit() {
    if (!props.tenant) return;
    saving.value = true;
    error.value = '';
    try {
        await tenantApi.suspend(props.tenant.id, reason.value.trim() || null);
        toast.add({ severity: 'success', summary: `${props.tenant.name} askıya alındı.`, life: 3000 });
        visible.value = false;
        emit('suspended');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kiracı askıya alınamadı.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Kiracıyı Askıya Al" modal :style="{ width: '28rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="submit">
            <Message v-if="error" severity="error">{{ error }}</Message>
            <p class="m-0 text-muted-color">
                <span class="font-medium text-color">{{ tenant?.name }}</span> askıya alınsın mı? Kullanıcıları açık oturumları dahil hemen erişim kaybeder.
                Siz sistem yöneticisi olarak girmeye devam edebilirsiniz.
            </p>
            <div class="flex flex-col gap-2">
                <label for="suspend-reason" class="font-medium">Askıya alma nedeni <span class="text-muted-color font-normal">(isteğe bağlı)</span></label>
                <Textarea id="suspend-reason" v-model="reason" rows="2" maxlength="500" autoResize placeholder="Örn. Ödeme gecikmesi, müşteri talebi..." />
            </div>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Askıya Al" icon="pi pi-ban" severity="danger" type="submit" :loading="saving" />
            </div>
        </form>
    </Dialog>
</template>
