<script setup lang="ts">
import { ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import {
    licenseStatusLabel,
    licenseStatusOptions,
    tenantApi,
    tenantErrorMessage,
    type LicenseStatusCode,
    type TenantDetail
} from '@/lib/tenants';

const props = defineProps<{ tenant: TenantDetail | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ saved: [] }>();

const toast = useToast();
const status = ref<LicenseStatusCode>(1);
const startsAt = ref<Date | null>(null);
const endsAt = ref<Date | null>(null);
const trialEndsAt = ref<Date | null>(null);
const gracePeriodDays = ref<number>(7);
const saving = ref(false);
const error = ref('');

watch(visible, (open) => {
    if (!open || !props.tenant) return;
    status.value = props.tenant.licenseStatus;
    startsAt.value = props.tenant.licenseStartsAt ? new Date(props.tenant.licenseStartsAt) : null;
    endsAt.value = props.tenant.licenseEndsAt ? new Date(props.tenant.licenseEndsAt) : null;
    trialEndsAt.value = props.tenant.trialEndsAt ? new Date(props.tenant.trialEndsAt) : null;
    gracePeriodDays.value = props.tenant.gracePeriodDays ?? 7;
    error.value = '';
});

function extendByMonths(months: number) {
    const base = status.value === 0
        ? (trialEndsAt.value && trialEndsAt.value > new Date() ? new Date(trialEndsAt.value) : new Date())
        : (endsAt.value && endsAt.value > new Date() ? new Date(endsAt.value) : new Date());
    base.setMonth(base.getMonth() + months);
    if (status.value === 0) {
        trialEndsAt.value = base;
    } else {
        if (status.value === 2 || status.value === 3) status.value = 1;
        endsAt.value = base;
    }
}

function setTrialDays(days: number) {
    const d = new Date();
    d.setDate(d.getDate() + days);
    status.value = 0;
    trialEndsAt.value = d;
}

function setPerpetual() {
    if (status.value === 2 || status.value === 3) status.value = 1;
    endsAt.value = null;
}

async function save() {
    if (!props.tenant) return;
    saving.value = true;
    error.value = '';
    try {
        const result = await tenantApi.updateLicense(props.tenant.id, {
            licenseStatus: status.value,
            licenseStartsAt: startsAt.value ? startsAt.value.toISOString() : null,
            licenseEndsAt: endsAt.value ? endsAt.value.toISOString() : null,
            trialEndsAt: trialEndsAt.value ? trialEndsAt.value.toISOString() : null,
            gracePeriodDays: gracePeriodDays.value ?? 0
        });
        toast.add({
            severity: 'success',
            summary: `${props.tenant.name}: lisans durumu ${licenseStatusLabel(result.effectiveLicenseStatus)}.`,
            life: 3000
        });
        visible.value = false;
        emit('saved');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Lisans bilgileri güncellenemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Lisans & Süre Yönetimi" modal :style="{ width: '32rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>

            <div class="flex flex-col gap-2">
                <label for="lic-status" class="font-medium">Lisans Durumu</label>
                <Select id="lic-status" v-model="status" :options="licenseStatusOptions" optionLabel="label" optionValue="value" />
            </div>

            <div class="flex flex-wrap gap-2">
                <Button label="+14 Gün Deneme" size="small" severity="info" outlined type="button" @click="setTrialDays(14)" />
                <Button label="+1 Ay Uzat" size="small" severity="secondary" outlined type="button" @click="extendByMonths(1)" />
                <Button label="+3 Ay Uzat" size="small" severity="secondary" outlined type="button" @click="extendByMonths(3)" />
                <Button label="+1 Yıl Uzat" size="small" severity="secondary" outlined type="button" @click="extendByMonths(12)" />
                <Button label="Süresiz Yap" size="small" severity="secondary" text type="button" @click="setPerpetual" />
            </div>

            <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                <div class="flex flex-col gap-2">
                    <label for="lic-start" class="font-medium">Başlangıç Tarihi</label>
                    <DatePicker id="lic-start" v-model="startsAt" dateFormat="dd.mm.yy" showIcon showButtonBar fluid />
                </div>
                <div v-if="status === 0" class="flex flex-col gap-2">
                    <label for="lic-trial-end" class="font-medium">Deneme Bitiş Tarihi</label>
                    <DatePicker id="lic-trial-end" v-model="trialEndsAt" dateFormat="dd.mm.yy" showIcon showButtonBar fluid />
                </div>
                <div v-else class="flex flex-col gap-2">
                    <label for="lic-end" class="font-medium">Lisans Bitiş Tarihi</label>
                    <DatePicker id="lic-end" v-model="endsAt" dateFormat="dd.mm.yy" showIcon showButtonBar fluid placeholder="Boş = Süresiz" />
                </div>
            </div>

            <div class="flex flex-col gap-2">
                <label for="lic-grace" class="font-medium">Ek Süre (Grace Period — Gün)</label>
                <InputNumber id="lic-grace" v-model="gracePeriodDays" :min="0" :max="90" showButtons fluid />
                <small class="text-muted-color">Lisans süresi dolduğunda erişim kesilmeden önce tanınacak ek süre (0-90 gün).</small>
            </div>

            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" />
            </div>
        </form>
    </Dialog>
</template>
