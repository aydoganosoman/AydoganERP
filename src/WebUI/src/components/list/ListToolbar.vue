<script setup lang="ts">
import { ref, useSlots } from 'vue';

// The bar above a list: quick filters and "Filtrele" on the left; "Detaylı filtre" (a drawer filled by the
// #detail slot) and screen actions on the right; under it, when rows are selected, their count and the #bulk
// actions. "Filtrele" and "Uygula" emit filter; "Temizle" emits clear.
const props = withDefaults(
    defineProps<{
        selectedCount?: number;
        /** How many detailed filters are set; shown on the button. */
        detailCount?: number;
        detailTitle?: string;
        loading?: boolean;
    }>(),
    { selectedCount: 0, detailCount: 0, detailTitle: 'Detaylı filtre', loading: false }
);
const emit = defineEmits<{ filter: []; clear: []; 'clear-selection': [] }>();
const slots = useSlots();
const drawerOpen = ref(false);

function apply() {
    drawerOpen.value = false;
    emit('filter');
}

function clear() {
    drawerOpen.value = false;
    emit('clear');
}

defineExpose({ openDetail: () => (drawerOpen.value = true) });
</script>

<template>
    <div class="flex flex-col gap-2 mb-3">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <form class="flex flex-wrap items-center gap-2" @submit.prevent="emit('filter')">
                <slot name="quick" />
                <Button type="submit" label="Filtrele" icon="pi pi-filter" :loading="props.loading" />
            </form>
            <div class="flex flex-wrap items-center gap-2">
                <slot name="actions" />
                <Button v-if="slots.detail" type="button" label="Detaylı filtre" icon="pi pi-sliders-h" outlined
                    :badge="props.detailCount ? String(props.detailCount) : undefined" @click="drawerOpen = true" />
                <Button type="button" icon="pi pi-filter-slash" text severity="secondary" v-tooltip.bottom="'Filtreleri temizle'"
                    aria-label="Filtreleri temizle" @click="clear" />
            </div>
        </div>

        <div v-if="props.selectedCount > 0"
            class="flex flex-wrap items-center gap-2 px-3 py-2 rounded-border bg-primary-50 dark:bg-primary-950 border border-primary-200 dark:border-primary-800">
            <span class="font-medium">{{ props.selectedCount }} kayıt seçildi</span>
            <Button type="button" label="Seçimi kaldır" text size="small" severity="secondary" @click="emit('clear-selection')" />
            <span class="grow" />
            <slot name="bulk" />
        </div>

        <Drawer v-if="slots.detail" v-model:visible="drawerOpen" position="right" :header="props.detailTitle" class="!w-full md:!w-[28rem]">
            <form class="flex flex-col gap-4" @submit.prevent="apply">
                <slot name="detail" />
                <div class="flex justify-end gap-2 pt-2">
                    <Button type="button" label="Temizle" severity="secondary" outlined @click="clear" />
                    <Button type="submit" label="Uygula" icon="pi pi-check" />
                </div>
            </form>
        </Drawer>
    </div>
</template>
