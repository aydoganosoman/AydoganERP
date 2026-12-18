<script setup lang="ts">
import { ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { planLabel, planOptions, tenantApi, tenantErrorMessage } from '@/lib/tenants';

const props = defineProps<{ plans: string[]; tenant: { id: string; name: string; plan: string } | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ changed: [plan: string] }>();

const toast = useToast();
const plan = ref('');
const saving = ref(false);
const error = ref('');

watch(visible, (open) => {
    if (open) {
        plan.value = props.tenant?.plan ?? '';
        error.value = '';
    }
});

async function save() {
    if (!props.tenant) return;
    saving.value = true;
    error.value = '';
    try {
        const result = await tenantApi.changePlan(props.tenant.id, plan.value);
        toast.add({ severity: 'success', summary: `${props.tenant.name}: plan ${planLabel(result.plan)} oldu.`, life: 3000 });
        visible.value = false;
        emit('changed', result.plan);
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Plan değiştirilemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Planı Değiştir" modal :style="{ width: '26rem' }" :breakpoints="{ '640px': '95vw' }">
        <div class="flex flex-col gap-4">
            <p class="m-0">
                <span class="font-medium">{{ tenant?.name }}</span>
                <span class="text-muted-color"> şu an {{ planLabel(tenant?.plan ?? '') }} planında.</span>
            </p>
            <Message v-if="error" severity="error">{{ error }}</Message>
            <div class="flex flex-col gap-2">
                <label for="new-plan" class="font-medium">Yeni plan</label>
                <Select id="new-plan" v-model="plan" :options="planOptions(plans)" optionLabel="label" optionValue="value" />
            </div>
            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!plan || plan === tenant?.plan" @click="save" />
            </div>
        </div>
    </Dialog>
</template>
