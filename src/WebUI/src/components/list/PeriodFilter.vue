<script setup lang="ts">
import { computed } from 'vue';
import { fromIsoDay, periodPresets, toIsoDay, type Period, type PeriodPreset } from '@/lib/period';

// A period picker for list screens: a preset, or a custom range of days. v-model is a Period.
const props = withDefaults(defineProps<{ modelValue: Period; placeholder?: string }>(), { placeholder: 'Dönem' });
const emit = defineEmits<{ 'update:modelValue': [value: Period]; change: [value: Period] }>();

const range = computed<Date[] | null>(() => {
    const from = fromIsoDay(props.modelValue.from);
    if (!from) return null;
    const to = fromIsoDay(props.modelValue.to);
    return to ? [from, to] : [from];
});

function update(value: Period) {
    emit('update:modelValue', value);
    emit('change', value);
}

function onPreset(preset: PeriodPreset) {
    if (preset === 'custom') {
        // Keeps the range open until both days are picked.
        emit('update:modelValue', { preset, from: props.modelValue.from ?? null, to: props.modelValue.to ?? null });
        return;
    }
    update({ preset });
}

function onRange(value: Date | Date[] | (Date | null)[] | null | undefined) {
    const days = Array.isArray(value) ? value : value ? [value] : [];
    const [from, to] = days;
    if (from && !to) {
        emit('update:modelValue', { preset: 'custom', from: toIsoDay(from), to: null });
        return;
    }
    update({ preset: 'custom', from: from ? toIsoDay(from) : null, to: to ? toIsoDay(to) : null });
}
</script>

<template>
    <div class="flex flex-wrap gap-2 items-center">
        <Select :modelValue="modelValue.preset" :options="periodPresets" optionLabel="label" optionValue="value" :placeholder="placeholder"
            :aria-label="placeholder" class="w-40" @update:modelValue="onPreset" />
        <DatePicker v-if="modelValue.preset === 'custom'" :modelValue="range" selectionMode="range" dateFormat="dd.mm.yy" showIcon
            :manualInput="false" placeholder="Başlangıç – bitiş" class="w-64" aria-label="Tarih aralığı" @update:modelValue="onRange" />
    </div>
</template>
