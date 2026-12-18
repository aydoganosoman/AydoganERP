<script setup lang="ts">
import { ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { planLabel, tenantApi, tenantErrorMessage, userLimitLabel, type TenantDetail } from '@/lib/tenants';

const props = defineProps<{ tenant: TenantDetail | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ changed: [] }>();

type Mode = 'plan' | 'unlimited' | 'custom';
const modes = [
    { value: 'plan', label: 'Planın varsayılanı' },
    { value: 'custom', label: 'Özel sınır' },
    { value: 'unlimited', label: 'Sınırsız' }
];

const toast = useToast();
const mode = ref<Mode>('plan');
const custom = ref<number | null>(5);
const saving = ref(false);
const error = ref('');

watch(visible, (open) => {
    if (!open || !props.tenant) return;
    const current = props.tenant.userLimitOverride;
    mode.value = current === null ? 'plan' : current === 0 ? 'unlimited' : 'custom';
    custom.value = current && current > 0 ? current : (props.tenant.userLimit ?? 5);
    error.value = '';
});

async function save() {
    if (!props.tenant) return;
    saving.value = true;
    error.value = '';
    const limit = mode.value === 'plan' ? null : mode.value === 'unlimited' ? 0 : custom.value;
    try {
        const result = await tenantApi.changeUserLimit(props.tenant.id, limit);
        toast.add({ severity: 'success', summary: `${props.tenant.name}: kullanıcı sınırı ${userLimitLabel(result.userLimit)}.`, life: 3000 });
        visible.value = false;
        emit('changed');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kullanıcı sınırı değiştirilemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Kullanıcı Sınırı" modal :style="{ width: '26rem' }" :breakpoints="{ '640px': '95vw' }">
        <div class="flex flex-col gap-4">
            <p class="m-0 text-muted-color">
                <span class="font-medium text-color">{{ tenant?.name }}</span>, {{ planLabel(tenant?.plan ?? '') }} planında; kullanıcı sınırı şu an
                {{ userLimitLabel(tenant?.userLimit ?? null) }}. Bekleyen davetler de sınırdan sayılır.
            </p>
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="flex flex-col gap-2">
                <label for="limit-mode" class="font-medium">Sınır</label>
                <Select id="limit-mode" v-model="mode" :options="modes" optionLabel="label" optionValue="value" />
            </div>
            <div v-if="mode === 'custom'" class="flex flex-col gap-2">
                <label for="limit-custom" class="font-medium">En çok kullanıcı</label>
                <InputNumber id="limit-custom" v-model="custom" :min="1" :max="100000" showButtons fluid />
            </div>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="mode === 'custom' && !custom" @click="save" />
            </div>
        </div>
    </Dialog>
</template>
