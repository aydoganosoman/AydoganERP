<script setup lang="ts">
import { computed } from 'vue';
import type { InvoiceTotals } from '@/lib/invoiceTotals';

/** The invoice-level discount as typed: a rate, or an amount when the rate is empty. */
const discountRate = defineModel<number | null>('discountRate', { default: null });
const discountAmount = defineModel<number | null>('discountAmount', { default: null });
const rounding = defineModel<number | null>('rounding', { default: 0 });
const props = defineProps<{ totals: InvoiceTotals; currency: string; disabled?: boolean }>();

const money = (v: number) => `${v.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${props.currency}`;

// Choosing how the discount is given clears the other way, so only one reaches the server.
const byRate = computed({
    get: () => discountRate.value !== null && discountRate.value !== undefined,
    set: (rate: boolean) => {
        if (rate) {
            discountRate.value = 0;
            discountAmount.value = null;
        } else {
            discountRate.value = null;
            discountAmount.value = 0;
        }
    }
});
const modes = [
    { label: '%', value: true },
    { label: 'Tutar', value: false }
];
</script>

<template>
    <div class="card mb-0 p-4 flex flex-col gap-2 text-sm min-w-[24rem]">
        <div class="flex justify-between">
            <span>Mal/Hizmet Toplamı</span>
            <span>{{ money(totals.subTotal) }}</span>
        </div>
        <div class="flex justify-between">
            <span>Kalem İskontoları</span>
            <span>{{ money(totals.lineDiscountTotal) }}</span>
        </div>
        <div class="flex justify-between items-center gap-3">
            <span>Fatura Altı İskonto</span>
            <div v-if="!disabled" class="flex items-center gap-2">
                <SelectButton v-model="byRate" :options="modes" optionLabel="label" optionValue="value" :allowEmpty="false" size="small" />
                <InputNumber v-if="byRate" v-model="discountRate" :min="0" :max="100" :maxFractionDigits="2" suffix=" %" locale="tr-TR"
                    inputClass="w-24 text-right" size="small" />
                <InputNumber v-else v-model="discountAmount" :min="0" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR"
                    inputClass="w-28 text-right" size="small" />
            </div>
            <span>{{ money(totals.invoiceDiscount) }}</span>
        </div>
        <Divider class="my-1" />
        <div v-for="group in totals.vatGroups" :key="group.rate" class="flex justify-between">
            <span>KDV %{{ group.rate.toLocaleString('tr-TR') }} <span class="text-muted-color">({{ money(group.base) }} üzerinden)</span></span>
            <span>{{ money(group.vat) }}</span>
        </div>
        <div v-if="totals.withholdingTotal > 0" class="flex justify-between">
            <span>Tevkifat</span>
            <span>−{{ money(totals.withholdingTotal) }}</span>
        </div>
        <div class="flex justify-between font-semibold">
            <span>Vergi Dahil Toplam</span>
            <span>{{ money(totals.total) }}</span>
        </div>
        <div class="flex justify-between items-center gap-3">
            <span>Yuvarlama</span>
            <InputNumber v-if="!disabled" v-model="rounding" :min="-1" :max="1" :minFractionDigits="2" :maxFractionDigits="2" locale="tr-TR"
                inputClass="w-24 text-right" size="small" />
            <span>{{ money(totals.rounding) }}</span>
        </div>
        <Divider class="my-1" />
        <div class="flex justify-between items-baseline text-primary">
            <span class="text-lg font-semibold">Ödenecek Tutar</span>
            <span class="text-2xl font-bold">{{ money(totals.payableTotal) }}</span>
        </div>
    </div>
</template>
