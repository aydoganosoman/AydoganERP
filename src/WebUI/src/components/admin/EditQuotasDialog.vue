<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import {
    formatStorageMb,
    planLabel,
    tenantApi,
    tenantErrorMessage,
    userLimitLabel,
    type PlanDefinition,
    type TenantDetail
} from '@/lib/tenants';

const props = defineProps<{ tenant: TenantDetail | null; planCatalog: PlanDefinition[] }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ saved: [] }>();

type Mode = 'plan' | 'custom' | 'unlimited';
const modes = [
    { value: 'plan' as Mode, label: 'Plan varsayılanı' },
    { value: 'custom' as Mode, label: 'Özel sınır' },
    { value: 'unlimited' as Mode, label: 'Sınırsız' }
];

interface QuotaFieldState {
    mode: Mode;
    custom: number | null;
}

const toast = useToast();
const saving = ref(false);
const error = ref('');

const users = ref<QuotaFieldState>({ mode: 'plan', custom: 5 });
const companies = ref<QuotaFieldState>({ mode: 'plan', custom: 1 });
const storageMb = ref<QuotaFieldState>({ mode: 'plan', custom: 1024 });
const einvoices = ref<QuotaFieldState>({ mode: 'plan', custom: 100 });

const planDef = computed(() => props.planCatalog.find((p) => p.key === props.tenant?.plan) ?? null);

function toState(overrideVal: number | null, effectiveVal: number | null, fallback: number): QuotaFieldState {
    if (overrideVal === null) return { mode: 'plan', custom: effectiveVal ?? fallback };
    if (overrideVal === 0) return { mode: 'unlimited', custom: fallback };
    return { mode: 'custom', custom: overrideVal };
}

function toOverride(state: QuotaFieldState): number | null {
    if (state.mode === 'plan') return null;
    if (state.mode === 'unlimited') return 0;
    return state.custom ?? 1;
}

watch(visible, (open) => {
    if (!open || !props.tenant) return;
    const q = props.tenant.quotas;
    users.value = toState(q.userLimitOverride, q.userLimit, 5);
    companies.value = toState(q.companyLimitOverride, q.companyLimit, 1);
    storageMb.value = toState(q.storageQuotaMbOverride, q.storageQuotaMb, 1024);
    einvoices.value = toState(q.monthlyEInvoiceLimitOverride, q.monthlyEInvoiceLimit, 100);
    error.value = '';
});

async function save() {
    if (!props.tenant) return;
    saving.value = true;
    error.value = '';
    try {
        await tenantApi.updateQuotas(props.tenant.id, {
            userLimitOverride: toOverride(users.value),
            companyLimitOverride: toOverride(companies.value),
            storageQuotaMbOverride: toOverride(storageMb.value),
            monthlyEInvoiceLimitOverride: toOverride(einvoices.value)
        });
        toast.add({ severity: 'success', summary: `${props.tenant.name}: kotalar güncellendi.`, life: 3000 });
        visible.value = false;
        emit('saved');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Kotalar güncellenemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Kotaları Düzenle" modal :style="{ width: '36rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
            <p class="m-0 text-sm text-muted-color">
                <span class="font-medium text-color">{{ tenant?.name }}</span> — {{ planLabel(tenant?.plan ?? '') }} planı.
                "Plan varsayılanı" seçildiğinde plan değiştiğinde kota da otomatik güncellenir.
            </p>
            <Message v-if="error" severity="error">{{ error }}</Message>

            <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div class="flex flex-col gap-2">
                    <label class="font-medium">
                        Kullanıcı Sınırı
                        <span v-if="planDef" class="text-xs text-muted-color font-normal">(Plan: {{ userLimitLabel(planDef.userLimit) }})</span>
                    </label>
                    <Select v-model="users.mode" :options="modes" optionLabel="label" optionValue="value" />
                    <InputNumber v-if="users.mode === 'custom'" v-model="users.custom" :min="1" :max="100000" showButtons fluid />
                </div>

                <div class="flex flex-col gap-2">
                    <label class="font-medium">
                        Aktif Firma Sınırı
                        <span v-if="planDef" class="text-xs text-muted-color font-normal">(Plan: {{ userLimitLabel(planDef.companyLimit) }})</span>
                    </label>
                    <Select v-model="companies.mode" :options="modes" optionLabel="label" optionValue="value" />
                    <InputNumber v-if="companies.mode === 'custom'" v-model="companies.custom" :min="1" :max="10000" showButtons fluid />
                </div>

                <div class="flex flex-col gap-2">
                    <label class="font-medium">
                        Depolama Kotası (MB)
                        <span v-if="planDef" class="text-xs text-muted-color font-normal">(Plan: {{ formatStorageMb(planDef.storageQuotaMb) }})</span>
                    </label>
                    <Select v-model="storageMb.mode" :options="modes" optionLabel="label" optionValue="value" />
                    <InputNumber v-if="storageMb.mode === 'custom'" v-model="storageMb.custom" :min="1" :max="10000000" showButtons fluid suffix=" MB" />
                </div>

                <div class="flex flex-col gap-2">
                    <label class="font-medium">
                        Aylık e-Belge Kotası
                        <span v-if="planDef" class="text-xs text-muted-color font-normal">(Plan: {{ userLimitLabel(planDef.monthlyEInvoiceLimit) }})</span>
                    </label>
                    <Select v-model="einvoices.mode" :options="modes" optionLabel="label" optionValue="value" />
                    <InputNumber v-if="einvoices.mode === 'custom'" v-model="einvoices.custom" :min="1" :max="10000000" showButtons fluid />
                </div>
            </div>

            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" />
            </div>
        </form>
    </Dialog>
</template>
