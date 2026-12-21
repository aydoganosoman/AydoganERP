<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import {
    formatStorageMb,
    planLabel,
    planOptions,
    tenantApi,
    tenantErrorMessage,
    userLimitLabel,
    type PlanDefinition
} from '@/lib/tenants';

const props = defineProps<{
    plans: string[];
    planCatalog?: PlanDefinition[];
    tenant: { id: string; name: string; plan: string } | null;
    currentUsage?: { users: number; companies: number };
}>();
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

const selectedDef = computed(() => props.planCatalog?.find((p) => p.key === plan.value) ?? null);

const downgradeWarnings = computed(() => {
    if (!selectedDef.value || !props.currentUsage) return [];
    const list: string[] = [];
    if (selectedDef.value.userLimit !== null && props.currentUsage.users > selectedDef.value.userLimit) {
        list.push(`Mevcut kullanıcı sayısı (${props.currentUsage.users}) yeni plan sınırını (${selectedDef.value.userLimit}) aşıyor.`);
    }
    if (selectedDef.value.companyLimit !== null && props.currentUsage.companies > selectedDef.value.companyLimit) {
        list.push(`Mevcut firma sayısı (${props.currentUsage.companies}) yeni plan sınırını (${selectedDef.value.companyLimit}) aşıyor.`);
    }
    return list;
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
    <Dialog v-model:visible="visible" header="Planı Değiştir" modal :style="{ width: '30rem' }" :breakpoints="{ '640px': '95vw' }">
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

            <div v-if="selectedDef" class="rounded-lg border border-surface p-3 bg-surface-50 dark:bg-surface-900">
                <div class="text-xs font-semibold text-muted-color uppercase mb-2">{{ planLabel(selectedDef.key) }} Plan Varsayılan Kotaları</div>
                <div class="grid grid-cols-2 gap-2 text-sm">
                    <div class="flex justify-between">
                        <span class="text-muted-color">Kullanıcı:</span>
                        <span class="font-medium">{{ userLimitLabel(selectedDef.userLimit) }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted-color">Aktif Firma:</span>
                        <span class="font-medium">{{ userLimitLabel(selectedDef.companyLimit) }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted-color">Depolama:</span>
                        <span class="font-medium">{{ formatStorageMb(selectedDef.storageQuotaMb) }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted-color">Aylık e-Belge:</span>
                        <span class="font-medium">{{ userLimitLabel(selectedDef.monthlyEInvoiceLimit) }}</span>
                    </div>
                </div>
            </div>

            <Message v-for="w in downgradeWarnings" :key="w" severity="warn">{{ w }}</Message>

            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="!plan || plan === tenant?.plan" @click="save" />
            </div>
        </div>
    </Dialog>
</template>
