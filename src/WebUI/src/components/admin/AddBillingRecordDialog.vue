<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import { DEFAULT_CURRENCY, useCurrencies } from '@/lib/useCurrencies';
import {
    formatMoney,
    paymentMethodOptions,
    paymentStatusOptions,
    tenantApi,
    tenantErrorMessage,
    type BillingPaymentMethodCode,
    type BillingPaymentStatusCode,
    type TenantDetail
} from '@/lib/tenants';

const props = defineProps<{ tenant: TenantDetail | null }>();
const visible = defineModel<boolean>('visible', { required: true });
const emit = defineEmits<{ saved: [] }>();

const toast = useToast();
const { options: billingCurrencyOptions } = useCurrencies();
const saving = ref(false);
const error = ref('');

const periodStart = ref<Date>(new Date());
const periodEnd = ref<Date>(new Date());
const amount = ref<number>(0);
const vatRate = ref<number>(20);
const currency = ref<string>(DEFAULT_CURRENCY);
const paymentStatus = ref<BillingPaymentStatusCode>(1);
const paymentMethod = ref<BillingPaymentMethodCode>(0);
const invoiceNumber = ref('');
const ettn = ref('');
const notes = ref('');
const extendLicense = ref(true);

function setMonths(months: number) {
    const start = props.tenant?.licenseEndsAt && new Date(props.tenant.licenseEndsAt) > new Date()
        ? new Date(props.tenant.licenseEndsAt)
        : new Date();
    const end = new Date(start);
    end.setMonth(end.getMonth() + months);
    periodStart.value = start;
    periodEnd.value = end;
}

watch(visible, (open) => {
    if (!open || !props.tenant) return;
    error.value = '';
    currency.value = props.tenant.billingProfile?.billingCurrency ?? DEFAULT_CURRENCY;
    const isYearly = props.tenant.billingProfile?.billingCycle === 1;
    setMonths(isYearly ? 12 : 1);
    amount.value = 0;
    vatRate.value = 20;
    paymentStatus.value = 1;
    paymentMethod.value = 0;
    invoiceNumber.value = '';
    ettn.value = '';
    notes.value = '';
    extendLicense.value = true;
});

const totalAmount = computed(() => Math.round((amount.value || 0) * (1 + (vatRate.value || 0) / 100) * 100) / 100);
const canSave = computed(() => periodEnd.value >= periodStart.value && amount.value >= 0);

async function save() {
    if (!props.tenant || !canSave.value) return;
    saving.value = true;
    error.value = '';
    try {
        await tenantApi.createBillingRecord(props.tenant.id, {
            periodStart: periodStart.value.toISOString(),
            periodEnd: periodEnd.value.toISOString(),
            amount: amount.value ?? 0,
            vatRate: vatRate.value ?? 0,
            currency: currency.value,
            paymentStatus: paymentStatus.value,
            paymentMethod: paymentMethod.value,
            paidAt: paymentStatus.value === 1 ? new Date().toISOString() : null,
            invoiceNumber: invoiceNumber.value.trim() || null,
            ettn: ettn.value.trim() || null,
            notes: notes.value.trim() || null,
            extendLicenseToPeriodEnd: extendLicense.value
        });
        toast.add({
            severity: 'success',
            summary: extendLicense.value ? 'Ödeme kaydı eklendi ve lisans uzatıldı.' : 'Ödeme kaydı eklendi.',
            life: 3000
        });
        visible.value = false;
        emit('saved');
    } catch (e) {
        error.value = tenantErrorMessage(e, 'Ödeme kaydı eklenemedi.');
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Abonelik Ödeme / Yenileme Kaydı" modal :style="{ width: '38rem' }" :breakpoints="{ '640px': '95vw' }">
        <form class="flex flex-col gap-4" @submit.prevent="save">
            <Message v-if="error" severity="error">{{ error }}</Message>

            <div class="flex flex-wrap gap-2">
                <Button label="1 Aylık Dönem" size="small" severity="secondary" outlined type="button" @click="setMonths(1)" />
                <Button label="3 Aylık Dönem" size="small" severity="secondary" outlined type="button" @click="setMonths(3)" />
                <Button label="1 Yıllık Dönem" size="small" severity="secondary" outlined type="button" @click="setMonths(12)" />
            </div>

            <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                <div class="flex flex-col gap-2">
                    <label for="br-start" class="font-medium">Dönem Başlangıcı</label>
                    <DatePicker id="br-start" v-model="periodStart" dateFormat="dd.mm.yy" showIcon fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-end" class="font-medium">Dönem Bitişi</label>
                    <DatePicker id="br-end" v-model="periodEnd" dateFormat="dd.mm.yy" showIcon fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-amount" class="font-medium">Tutar (KDV Hariç)</label>
                    <InputNumber id="br-amount" v-model="amount" :min="0" :minFractionDigits="2" :maxFractionDigits="2" fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-vat" class="font-medium">KDV (%)</label>
                    <InputNumber id="br-vat" v-model="vatRate" :min="0" :max="100" suffix="%" fluid />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-curr" class="font-medium">Para Birimi</label>
                    <Select id="br-curr" v-model="currency" :options="billingCurrencyOptions" optionLabel="label" optionValue="value" filter />
                </div>
                <div class="flex flex-col justify-end">
                    <div class="rounded-lg border border-surface p-2.5 bg-surface-50 dark:bg-surface-900 flex justify-between items-center">
                        <span class="text-sm text-muted-color">KDV Dahil Toplam</span>
                        <span class="font-bold text-lg">{{ formatMoney(totalAmount, currency) }}</span>
                    </div>
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-status" class="font-medium">Ödeme Durumu</label>
                    <Select id="br-status" v-model="paymentStatus" :options="paymentStatusOptions" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-method" class="font-medium">Ödeme Yöntemi</label>
                    <Select id="br-method" v-model="paymentMethod" :options="paymentMethodOptions" optionLabel="label" optionValue="value" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-inv" class="font-medium">Fatura No</label>
                    <InputText id="br-inv" v-model="invoiceNumber" maxlength="50" placeholder="Örn. AYD2026000000001" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="br-ettn" class="font-medium">ETTN <span class="text-muted-color font-normal">(isteğe bağlı)</span></label>
                    <InputText id="br-ettn" v-model="ettn" maxlength="50" />
                </div>
            </div>

            <div class="flex flex-col gap-2">
                <label for="br-notes" class="font-medium">Not / Dekont Referansı</label>
                <Textarea id="br-notes" v-model="notes" rows="2" maxlength="500" autoResize />
            </div>

            <div class="flex items-center gap-2 pt-1">
                <Checkbox id="br-extend" v-model="extendLicense" binary />
                <label for="br-extend" class="font-medium cursor-pointer">Lisans bitiş tarihini dönem sonuna otomatik uzat (Aktif yap)</label>
            </div>

            <div class="flex justify-end gap-2">
                <Button label="Vazgeç" severity="secondary" outlined type="button" @click="visible = false" />
                <Button label="Kaydet" icon="pi pi-check" type="submit" :loading="saving" :disabled="!canSave" />
            </div>
        </form>
    </Dialog>
</template>
