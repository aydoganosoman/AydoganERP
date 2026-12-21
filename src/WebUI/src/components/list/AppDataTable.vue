<script setup lang="ts">
import { computed, nextTick, ref, useSlots } from 'vue';
import type {
    DataTableColumnReorderEvent,
    DataTableColumnResizeEndEvent,
    DataTablePageEvent,
    DataTableRowClickEvent,
    DataTableRowDoubleClickEvent,
    DataTableSortEvent
} from 'primevue/datatable';
import type Popover from 'primevue/popover';
import ColumnSettingsButton from '@/components/list/ColumnSettingsButton.vue';
import { useTableColumns, type ResolvedTableColumn, type TableColumnDef, type TableDensity } from '@/composables/useTableColumns';

export interface AppTableColumn<T = any> extends TableColumnDef {
    field?: string;
    format?: (row: T) => string;
    width?: string;
    minWidth?: string;
    align?: 'left' | 'right' | 'center';
    bodyClass?: string;
    headerClass?: string;
    sortable?: boolean;
    filterable?: boolean; // default true
    filterValue?: (row: T) => string;
}

defineOptions({ inheritAttrs: false });

const selection = defineModel<any>('selection');

const emit = defineEmits<{
    page: [event: DataTablePageEvent];
    sort: [event: DataTableSortEvent];
    'row-click': [event: DataTableRowClickEvent];
    'row-dblclick': [event: DataTableRowDoubleClickEvent];
}>();

const props = withDefaults(
    defineProps<{
        tableKey: string;
        columns: AppTableColumn[];
        value: any[];
        defaultDensity?: TableDensity;
        resizable?: boolean;
        reorderable?: boolean;
        showHeaderBar?: boolean;
        enableQuickFilter?: boolean;
        isGlobal?: boolean;
    }>(),
    {
        defaultDensity: 'normal',
        resizable: true,
        reorderable: true,
        showHeaderBar: true,
        enableQuickFilter: true,
        isGlobal: false
    }
);

const slots = useSlots();

const {
    columns: resolvedColumns,
    visibleColumns,
    density,
    saving,
    hasCustomizations,
    saveColumns,
    resetColumns,
    setDensity,
    renameColumn,
    hideColumn,
    moveColumn,
    reorderVisibleByKeys,
    setColumnWidth
} = useTableColumns(props.tableKey, () => props.columns, {
    isGlobal: props.isGlobal,
    defaultDensity: props.defaultDensity
});

interface EffectiveColumn extends ResolvedTableColumn {
    def: AppTableColumn;
}

const defByKey = computed(() => new Map(props.columns.map((c) => [c.key, c])));

const effectiveVisibleColumns = computed<EffectiveColumn[]>(() =>
    visibleColumns.value
        .map((col) => {
            const def = defByKey.value.get(col.key);
            return def ? { ...col, def } : null;
        })
        .filter((c): c is EffectiveColumn => c !== null)
);

const dtRef = ref<any>(null);
const tableRenderKey = ref(0);

function syncTableAfterColumnMutation() {
    if (dtRef.value) {
        dtRef.value.d_columnOrder = null;
        dtRef.value.destroyStyleElement?.();
    }
    tableRenderKey.value += 1;
}

// --- Quick filter row ---
const quickFilterOpen = ref(false);
const quickFilters = ref<Record<string, string>>({});

const filterableVisibleColumns = computed(() => effectiveVisibleColumns.value.filter((c) => c.def.filterable !== false));

const activeFilterEntries = computed(() =>
    Object.entries(quickFilters.value)
        .map(([key, term]) => [key, term.trim().toLocaleLowerCase('tr-TR')] as const)
        .filter(([, term]) => term.length > 0)
);

const hasActiveQuickFilters = computed(() => activeFilterEntries.value.length > 0);

function resolveField(row: unknown, field?: string): unknown {
    if (!row || typeof row !== 'object' || !field) return '';
    let current: unknown = row;
    for (const part of field.split('.')) {
        if (current === null || current === undefined || typeof current !== 'object') return '';
        current = (current as Record<string, unknown>)[part];
    }
    return current ?? '';
}

const filteredValue = computed(() => {
    const rows = props.value ?? [];
    if (!props.enableQuickFilter || !activeFilterEntries.value.length) return rows;
    return rows.filter((row) =>
        activeFilterEntries.value.every(([key, needle]) => {
            const def = defByKey.value.get(key);
            if (!def || def.filterable === false) return true;
            const raw = def.filterValue ? def.filterValue(row) : def.format ? def.format(row) : resolveField(row, def.field ?? def.key);
            const text = raw === null || raw === undefined ? '' : String(raw);
            return text.toLocaleLowerCase('tr-TR').includes(needle);
        })
    );
});

function clearQuickFilters() {
    quickFilters.value = {};
}

function toggleQuickFilter() {
    quickFilterOpen.value = !quickFilterOpen.value;
}

function formatCellValue(col: EffectiveColumn, row: any): string {
    if (col.def.format) return col.def.format(row);
    const val = resolveField(row, col.def.field ?? col.key);
    return val === null || val === undefined ? '' : String(val);
}

// --- Density ---
const isSmall = computed(() => density.value === 'small');

async function toggleDensity() {
    await setDensity(isSmall.value ? 'normal' : 'small');
}

// --- Column styles & alignment ---
function columnStyle(col: EffectiveColumn): Record<string, string> | undefined {
    if (col.width !== undefined) {
        const px = `${col.width}px`;
        return { width: px, minWidth: px, maxWidth: px };
    }
    const style: Record<string, string> = {};
    if (col.def.width) style.width = col.def.width;
    if (col.def.minWidth) style.minWidth = col.def.minWidth;
    return Object.keys(style).length ? style : undefined;
}

function alignClass(align?: 'left' | 'right' | 'center'): string | undefined {
    if (align === 'right') return 'text-right';
    if (align === 'center') return 'text-center';
    if (align === 'left') return 'text-left';
    return undefined;
}

function resolvedBodyClass(col: EffectiveColumn): string | undefined {
    const classes = [alignClass(col.def.align), col.def.bodyClass].filter(Boolean);
    return classes.length ? classes.join(' ') : undefined;
}

function resolvedHeaderClass(col: EffectiveColumn): string | undefined {
    const classes = [col.def.align === 'right' ? 'justify-end' : col.def.align === 'center' ? 'justify-center' : undefined, col.def.headerClass].filter(Boolean);
    return classes.length ? classes.join(' ') : undefined;
}

// --- Resize & Reorder ---
function onColumnResizeEnd(event: DataTableColumnResizeEndEvent) {
    const key = event.element?.getAttribute?.('data-col-key');
    if (!key) return;
    const width = Math.round(event.element.offsetWidth);
    if (!Number.isFinite(width) || width <= 0) return;
    void setColumnWidth(key, width);
}

function onColumnReorder(event: DataTableColumnReorderEvent & { columns?: any[] }) {
    const currentVisibleKeys = effectiveVisibleColumns.value.map((c) => c.key);
    const visibleKeySet = new Set(currentVisibleKeys);
    let nextVisibleKeys: string[] | null = null;

    const extractKey = (col: any): string | undefined => col?.props?.columnKey ?? col?.props?.['column-key'] ?? col?.columnKey ?? col?.key;

    if (Array.isArray(event.columns) && event.columns.length > 0) {
        const keys = event.columns.map(extractKey).filter((k): k is string => !!k && visibleKeySet.has(k));
        if (keys.length === currentVisibleKeys.length) {
            nextVisibleKeys = keys;
        }
    }

    if (!nextVisibleKeys && Array.isArray(dtRef.value?.columns)) {
        const keys = (dtRef.value.columns as any[]).map(extractKey).filter((k): k is string => !!k && visibleKeySet.has(k));
        if (keys.length === currentVisibleKeys.length) {
            nextVisibleKeys = keys;
        }
    }

    if (!nextVisibleKeys && typeof event.dragIndex === 'number' && typeof event.dropIndex === 'number') {
        const ths = dtRef.value?.$el?.querySelectorAll?.('thead > tr > th') as NodeListOf<HTMLElement> | undefined;
        let leadingCount = 0;
        if (ths) {
            for (const th of Array.from(ths)) {
                if (th.hasAttribute('data-col-key')) break;
                leadingCount++;
            }
        }
        const from = event.dragIndex - leadingCount;
        const to = Math.max(0, Math.min(currentVisibleKeys.length - 1, event.dropIndex - leadingCount));
        if (from >= 0 && from < currentVisibleKeys.length) {
            const reordered = [...currentVisibleKeys];
            const [moved] = reordered.splice(from, 1);
            reordered.splice(to, 0, moved);
            nextVisibleKeys = reordered;
        }
    }

    if (nextVisibleKeys) {
        void reorderVisibleByKeys(nextVisibleKeys).then(() => {
            syncTableAfterColumnMutation();
        });
    } else {
        syncTableAfterColumnMutation();
    }
}

async function onSaveSettings(next: ResolvedTableColumn[]) {
    const ok = await saveColumns(next);
    if (ok) syncTableAfterColumnMutation();
}

async function onResetSettings() {
    const ok = await resetColumns();
    if (ok) syncTableAfterColumnMutation();
}

// --- Per-column header menu (⋮) ---
const colMenuRef = ref<InstanceType<typeof Popover> | null>(null);
const activeMenuColKey = ref<string | null>(null);
const draftLabel = ref('');

const activeMenuIndex = computed(() => (activeMenuColKey.value ? effectiveVisibleColumns.value.findIndex((c) => c.key === activeMenuColKey.value) : -1));
const activeMenuCol = computed(() => (activeMenuIndex.value >= 0 ? effectiveVisibleColumns.value[activeMenuIndex.value] : null));
const canMoveLeft = computed(() => activeMenuIndex.value > 0);
const canMoveRight = computed(() => activeMenuIndex.value >= 0 && activeMenuIndex.value < effectiveVisibleColumns.value.length - 1);
const canHideActive = computed(() => !!activeMenuCol.value && !activeMenuCol.value.locked && effectiveVisibleColumns.value.length > 1);

async function openColumnMenu(event: Event, col: EffectiveColumn) {
    const wasSame = activeMenuColKey.value === col.key;
    activeMenuColKey.value = col.key;
    draftLabel.value = col.label;
    if (wasSame) {
        colMenuRef.value?.toggle(event);
        return;
    }
    colMenuRef.value?.hide();
    await nextTick();
    colMenuRef.value?.show(event);
}

function onMenuHide() {
    activeMenuColKey.value = null;
}

async function applyRename() {
    if (!activeMenuCol.value) return;
    const key = activeMenuCol.value.key;
    const ok = await renameColumn(key, draftLabel.value);
    if (ok) colMenuRef.value?.hide();
}

async function onMoveActive(direction: -1 | 1) {
    if (!activeMenuCol.value) return;
    const key = activeMenuCol.value.key;
    colMenuRef.value?.hide();
    const ok = await moveColumn(key, direction);
    if (ok) syncTableAfterColumnMutation();
}

async function onResetActiveWidth() {
    if (!activeMenuCol.value) return;
    const key = activeMenuCol.value.key;
    colMenuRef.value?.hide();
    const ok = await setColumnWidth(key, undefined);
    if (ok) syncTableAfterColumnMutation();
}

async function onHideActive() {
    if (!activeMenuCol.value) return;
    const key = activeMenuCol.value.key;
    colMenuRef.value?.hide();
    const ok = await hideColumn(key);
    if (ok) syncTableAfterColumnMutation();
}
</script>

<template>
    <div class="app-data-table">
        <DataTable
            :key="tableRenderKey"
            ref="dtRef"
            v-bind="$attrs"
            v-model:selection="selection"
            :value="filteredValue"
            :size="isSmall ? 'small' : undefined"
            :resizableColumns="props.resizable"
            columnResizeMode="expand"
            :reorderableColumns="props.reorderable"
            @page="(e) => emit('page', e)"
            @sort="(e) => emit('sort', e)"
            @row-click="(e) => emit('row-click', e)"
            @row-dblclick="(e) => emit('row-dblclick', e)"
            @column-resize-end="onColumnResizeEnd"
            @column-reorder="onColumnReorder"
        >
            <template v-if="props.showHeaderBar" #header>
                <div class="flex flex-col gap-2">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                        <div class="flex flex-wrap items-center gap-2 min-w-0">
                            <slot name="header-left" />
                            <span
                                v-if="hasActiveQuickFilters"
                                class="inline-flex items-center gap-1.5 px-2 py-0.5 text-xs font-medium rounded-full bg-primary-50 dark:bg-primary-950 text-primary border border-primary-200 dark:border-primary-800"
                            >
                                <span>Filtrelenen: {{ filteredValue.length }} / {{ (props.value ?? []).length }}</span>
                                <button
                                    type="button"
                                    class="inline-flex items-center justify-center w-4 h-4 rounded-full hover:bg-primary-100 dark:hover:bg-primary-900 border-0 bg-transparent p-0 cursor-pointer text-current"
                                    aria-label="Hızlı filtreleri temizle"
                                    @click="clearQuickFilters"
                                >
                                    <i class="pi pi-times text-[10px]" />
                                </button>
                            </span>
                        </div>
                        <div class="flex items-center gap-1.5 ml-auto shrink-0">
                            <Button
                                v-if="props.enableQuickFilter"
                                type="button"
                                icon="pi pi-filter"
                                :outlined="!quickFilterOpen && !hasActiveQuickFilters"
                                :severity="quickFilterOpen || hasActiveQuickFilters ? 'primary' : 'secondary'"
                                v-tooltip.bottom="'Sütun içi hızlı filtre'"
                                aria-label="Sütun içi hızlı filtre"
                                @click="toggleQuickFilter"
                            />
                            <Button
                                type="button"
                                :icon="isSmall ? 'pi pi-align-justify' : 'pi pi-bars'"
                                outlined
                                severity="secondary"
                                v-tooltip.bottom="isSmall ? 'Normal görünüm' : 'Kompakt görünüm'"
                                :aria-label="isSmall ? 'Normal görünüm' : 'Kompakt görünüm'"
                                :disabled="saving"
                                @click="toggleDensity"
                            />
                            <ColumnSettingsButton
                                :columns="resolvedColumns"
                                :saving="saving"
                                :hasCustomizations="hasCustomizations"
                                @save="onSaveSettings"
                                @reset="onResetSettings"
                            />
                        </div>
                    </div>

                    <div v-if="props.enableQuickFilter && quickFilterOpen" class="flex flex-wrap items-end gap-2 pt-2 border-t border-surface">
                        <div
                            v-for="col in filterableVisibleColumns"
                            :key="`qf-${col.key}`"
                            class="flex flex-col gap-0.5 min-w-32 flex-1 max-w-56"
                        >
                            <span class="text-[11px] font-medium text-muted-color truncate">{{ col.label }}</span>
                            <InputText
                                v-model="quickFilters[col.key]"
                                size="small"
                                :placeholder="`${col.label}...`"
                                class="w-full"
                                :aria-label="`${col.label} hızlı filtre`"
                                @keydown.esc="quickFilters[col.key] = ''"
                            />
                        </div>
                        <Button
                            v-if="hasActiveQuickFilters"
                            type="button"
                            icon="pi pi-times"
                            label="Temizle"
                            size="small"
                            text
                            severity="secondary"
                            @click="clearQuickFilters"
                        />
                    </div>
                </div>
            </template>

            <template v-if="slots.empty" #empty>
                <slot name="empty" />
            </template>

            <slot name="leading-columns" />

            <Column
                v-for="col in effectiveVisibleColumns"
                :key="col.key"
                :columnKey="col.key"
                :field="col.def.field ?? col.key"
                :sortable="col.def.sortable"
                :style="columnStyle(col)"
                :bodyClass="resolvedBodyClass(col)"
                :headerClass="resolvedHeaderClass(col)"
                :pt="{ headerCell: { 'data-col-key': col.key }, columnHeaderContent: { class: 'w-full min-w-0' } }"
            >
                <template #header>
                    <div class="flex items-center justify-between gap-1 w-full min-w-0 group/col">
                        <span
                            class="truncate flex-1"
                            :class="alignClass(col.def.align)"
                            :title="col.label"
                        >
                            {{ col.label }}
                        </span>
                        <button
                            type="button"
                            class="inline-flex items-center justify-center w-6 h-6 rounded hover:bg-surface-200 dark:hover:bg-surface-700 text-muted-color hover:text-color opacity-50 group-hover/col:opacity-100 focus:opacity-100 transition-opacity shrink-0 cursor-pointer border-0 bg-transparent p-0"
                            :aria-label="`${col.label} sütun menüsü`"
                            @mousedown.stop
                            @click.stop="openColumnMenu($event, col)"
                        >
                            <i class="pi pi-ellipsis-v text-xs" />
                        </button>
                    </div>
                </template>

                <template #body="{ data, index }">
                    <slot v-if="slots[`cell-${col.key}`]" :name="`cell-${col.key}`" :data="data" :index="index" :column="col" />
                    <template v-else>{{ formatCellValue(col, data) }}</template>
                </template>
            </Column>

            <slot name="trailing-columns" />
        </DataTable>

        <Popover ref="colMenuRef" @hide="onMenuHide">
            <div v-if="activeMenuCol" class="flex flex-col gap-1.5 w-56">
                <div class="flex flex-col gap-1">
                    <label class="text-xs font-semibold text-muted-color" :for="`${props.tableKey}-col-label`">Başlık</label>
                    <div class="flex items-center gap-1">
                        <InputText
                            :id="`${props.tableKey}-col-label`"
                            v-model="draftLabel"
                            size="small"
                            maxlength="80"
                            :placeholder="activeMenuCol.defaultLabel"
                            class="flex-1 min-w-0"
                            @keydown.enter.prevent="applyRename"
                        />
                        <Button
                            type="button"
                            icon="pi pi-check"
                            size="small"
                            text
                            severity="primary"
                            v-tooltip.top="'Başlığı kaydet'"
                            aria-label="Başlığı kaydet"
                            :disabled="saving"
                            @click="applyRename"
                        />
                    </div>
                </div>

                <div class="border-t border-surface my-0.5" />

                <Button
                    type="button"
                    label="Sola Taşı"
                    icon="pi pi-arrow-left"
                    text
                    size="small"
                    severity="secondary"
                    class="justify-start"
                    :disabled="!canMoveLeft || saving"
                    @click="onMoveActive(-1)"
                />
                <Button
                    type="button"
                    label="Sağa Taşı"
                    icon="pi pi-arrow-right"
                    text
                    size="small"
                    severity="secondary"
                    class="justify-start"
                    :disabled="!canMoveRight || saving"
                    @click="onMoveActive(1)"
                />
                <Button
                    v-if="activeMenuCol.width !== undefined"
                    type="button"
                    label="Genişliği Sıfırla"
                    icon="pi pi-arrows-h"
                    text
                    size="small"
                    severity="secondary"
                    class="justify-start"
                    :disabled="saving"
                    @click="onResetActiveWidth"
                />
                <Button
                    type="button"
                    label="Sütunu Gizle"
                    icon="pi pi-eye-slash"
                    text
                    size="small"
                    severity="danger"
                    class="justify-start"
                    :disabled="!canHideActive || saving"
                    @click="onHideActive"
                />
            </div>
        </Popover>
    </div>
</template>

<style scoped>
.app-data-table :deep(.p-datatable-header) {
    padding: 0.625rem 0.75rem;
}

.app-data-table :deep(.p-datatable-thead > tr > th) {
    user-select: none;
}

.app-data-table :deep(.p-datatable-column-resizer) {
    width: 0.5rem;
}

.app-data-table :deep(.p-datatable-column-resizer:hover) {
    background-color: var(--p-primary-400);
    opacity: 0.45;
}
</style>
