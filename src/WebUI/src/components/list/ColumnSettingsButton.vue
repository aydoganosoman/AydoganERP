<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue';
import type { ResolvedTableColumn } from '@/composables/useTableColumns';

const props = withDefaults(
    defineProps<{
        columns: ResolvedTableColumn[];
        saving?: boolean;
        hasCustomizations?: boolean;
        label?: string;
    }>(),
    {
        saving: false,
        hasCustomizations: false
    }
);

const emit = defineEmits<{
    save: [columns: ResolvedTableColumn[]];
    reset: [];
}>();

interface DraftColumn {
    key: string;
    defaultLabel: string;
    labelInput: string;
    visible: boolean;
    locked: boolean;
}

const visible = ref(false);
const draft = ref<DraftColumn[]>([]);
const awaitingClose = ref(false);

function syncDraftFromProps() {
    draft.value = [...props.columns]
        .sort((a, b) => a.order - b.order)
        .map((col) => ({
            key: col.key,
            defaultLabel: col.defaultLabel,
            labelInput: col.label === col.defaultLabel ? '' : col.label,
            visible: col.locked ? true : col.visible,
            locked: col.locked
        }));
}

watch(visible, (open) => {
    if (open) {
        awaitingClose.value = false;
        syncDraftFromProps();
    }
});

watch(
    () => props.saving,
    (isSaving, wasSaving) => {
        if (wasSaving && !isSaving && awaitingClose.value) {
            awaitingClose.value = false;
            visible.value = false;
        }
    }
);

const visibleCount = computed(() => draft.value.filter((c) => c.visible).length);

const isDirty = computed(() => {
    const current = [...props.columns].sort((a, b) => a.order - b.order);
    if (draft.value.length !== current.length) return true;
    return draft.value.some((row, index) => {
        const orig = current[index];
        if (!orig || row.key !== orig.key) return true;
        if (row.visible !== orig.visible) return true;
        const resolvedLabel = row.labelInput.trim() || row.defaultLabel;
        return resolvedLabel !== orig.label;
    });
});

function move(index: number, delta: -1 | 1) {
    const target = index + delta;
    if (target < 0 || target >= draft.value.length) return;
    const next = [...draft.value];
    const [item] = next.splice(index, 1);
    next.splice(target, 0, item);
    draft.value = next;
}

async function onSave() {
    const next: ResolvedTableColumn[] = draft.value.map((row, index) => ({
        key: row.key,
        defaultLabel: row.defaultLabel,
        label: row.labelInput.trim() || row.defaultLabel,
        visible: row.locked ? true : row.visible,
        locked: row.locked,
        order: index
    }));
    awaitingClose.value = true;
    emit('save', next);
    await nextTick();
    if (!props.saving && awaitingClose.value) {
        awaitingClose.value = false;
        visible.value = false;
    }
}

async function onReset() {
    awaitingClose.value = true;
    emit('reset');
    await nextTick();
    if (!props.saving && awaitingClose.value) {
        awaitingClose.value = false;
        visible.value = false;
    }
}
</script>

<template>
    <Button
        type="button"
        icon="pi pi-cog"
        :label="props.label"
        outlined
        severity="secondary"
        :badge="props.hasCustomizations ? '•' : undefined"
        v-tooltip.bottom="'Sütun Ayarları'"
        aria-label="Sütun Ayarları"
        @click="visible = true"
    />

    <Dialog v-model:visible="visible" header="Sütun Ayarları" modal class="w-full max-w-xl">
        <div class="flex flex-col gap-3">
            <p class="text-sm text-muted-color m-0">Görünür sütunları seçin, başlıklarını özelleştirin veya sırasını değiştirin.</p>

            <div class="flex flex-col divide-y divide-surface border border-surface rounded-border max-h-[60vh] overflow-y-auto">
                <div v-for="(col, index) in draft" :key="col.key" class="flex items-center gap-3 px-3 py-2">
                    <Checkbox
                        v-model="col.visible"
                        binary
                        :inputId="`col-vis-${col.key}`"
                        :disabled="col.locked || (col.visible && visibleCount <= 1) || props.saving"
                        v-tooltip.top="col.locked ? 'Bu sütun gizlenemez' : undefined"
                        :aria-label="`${col.defaultLabel} görünürlüğü`"
                    />
                    <div class="flex-1 min-w-0">
                        <InputText
                            v-model="col.labelInput"
                            :placeholder="col.defaultLabel"
                            :disabled="props.saving"
                            size="small"
                            maxlength="80"
                            fluid
                            :aria-label="`${col.defaultLabel} başlığı`"
                        />
                    </div>
                    <div class="flex items-center gap-1 shrink-0">
                        <Button
                            type="button"
                            icon="pi pi-arrow-up"
                            text
                            rounded
                            size="small"
                            severity="secondary"
                            :disabled="index === 0 || props.saving"
                            aria-label="Yukarı taşı"
                            @click="move(index, -1)"
                        />
                        <Button
                            type="button"
                            icon="pi pi-arrow-down"
                            text
                            rounded
                            size="small"
                            severity="secondary"
                            :disabled="index === draft.length - 1 || props.saving"
                            aria-label="Aşağı taşı"
                            @click="move(index, 1)"
                        />
                    </div>
                </div>
            </div>
        </div>

        <template #footer>
            <div class="flex w-full items-center justify-between gap-2">
                <Button
                    type="button"
                    label="Varsayılana Sıfırla"
                    icon="pi pi-refresh"
                    text
                    severity="secondary"
                    :disabled="props.saving || (!props.hasCustomizations && !isDirty)"
                    @click="onReset"
                />
                <div class="flex items-center gap-2">
                    <Button type="button" label="Vazgeç" text severity="secondary" :disabled="props.saving" @click="visible = false" />
                    <Button type="button" label="Kaydet" icon="pi pi-check" :loading="props.saving" @click="onSave" />
                </div>
            </div>
        </template>
    </Dialog>
</template>
