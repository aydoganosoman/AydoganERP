import { computed, toValue, type MaybeRefOrGetter } from 'vue';
import { useToast } from 'primevue/usetoast';
import { useUserPreference } from '@/composables/useUserPreference';
import { apiErrorMessage } from '@/lib/errors';

export type TableDensity = 'small' | 'normal';

const MIN_COLUMN_WIDTH = 60;
const MAX_COLUMN_WIDTH = 800;

export interface TableColumnDef {
    key: string;
    defaultLabel: string;
    defaultVisible?: boolean; // default true
    locked?: boolean; // cannot be hidden (e.g. required/action columns)
}

export interface ResolvedTableColumn {
    key: string;
    label: string;
    defaultLabel: string;
    visible: boolean;
    locked: boolean;
    order: number;
    width?: number;
}

export interface TableColumnPreferenceItem {
    key: string;
    visible: boolean;
    label?: string;
    order: number;
    width?: number;
}

export interface TableColumnsPreference {
    columns: TableColumnPreferenceItem[];
    density?: TableDensity;
}

export interface TableColumnsOptions {
    isGlobal?: boolean;
    defaultDensity?: TableDensity;
    onError?: (error: unknown) => void;
}

function tryUseToast() {
    try {
        return useToast();
    } catch {
        return null;
    }
}

function clampWidth(width: number): number {
    return Math.min(MAX_COLUMN_WIDTH, Math.max(MIN_COLUMN_WIDTH, Math.round(width)));
}

function normalizeWidth(width: unknown): number | undefined {
    if (typeof width !== 'number' || !Number.isFinite(width)) return undefined;
    return clampWidth(width);
}

function extractStoredItems(raw: unknown): TableColumnPreferenceItem[] {
    if (Array.isArray(raw)) return raw as TableColumnPreferenceItem[];
    if (raw && typeof raw === 'object' && Array.isArray((raw as TableColumnsPreference).columns)) {
        return (raw as TableColumnsPreference).columns;
    }
    return [];
}

function extractStoredDensity(raw: unknown, fallback: TableDensity): TableDensity {
    if (raw && typeof raw === 'object' && !Array.isArray(raw)) {
        const d = (raw as TableColumnsPreference).density;
        if (d === 'small' || d === 'normal') return d;
    }
    return fallback;
}

export function useTableColumns(tableKey: string, defaultColumns: MaybeRefOrGetter<TableColumnDef[]>, options?: TableColumnsOptions) {
    const toast = tryUseToast();
    const defaultDensity: TableDensity = options?.defaultDensity ?? 'normal';
    const pref = useUserPreference<TableColumnsPreference>(`table.${tableKey}`, { columns: [] }, { isGlobal: options?.isGlobal });

    const defs = computed(() => toValue(defaultColumns));

    const density = computed<TableDensity>(() => extractStoredDensity(pref.value.value, defaultDensity));

    const columns = computed<ResolvedTableColumn[]>(() => {
        const currentDefs = defs.value;
        const storedItems = extractStoredItems(pref.value.value);
        const storedByKey = new Map<string, TableColumnPreferenceItem>();

        for (const item of storedItems) {
            if (item && typeof item.key === 'string' && !storedByKey.has(item.key)) {
                storedByKey.set(item.key, item);
            }
        }

        // Resolve known columns in stored order; ignore stale stored keys; append newly added defaults at the end.
        const withStored = currentDefs
            .map((def, defaultIndex) => ({ def, defaultIndex, stored: storedByKey.get(def.key) }))
            .sort((a, b) => {
                if (a.stored && b.stored) {
                    const orderDiff = (a.stored.order ?? a.defaultIndex) - (b.stored.order ?? b.defaultIndex);
                    return orderDiff !== 0 ? orderDiff : a.defaultIndex - b.defaultIndex;
                }
                if (a.stored) return -1;
                if (b.stored) return 1;
                return a.defaultIndex - b.defaultIndex;
            });

        return withStored.map(({ def, stored }, order) => {
            const locked = def.locked ?? false;
            const customLabel = typeof stored?.label === 'string' ? stored.label.trim() : '';
            const visible = locked ? true : typeof stored?.visible === 'boolean' ? stored.visible : (def.defaultVisible ?? true);
            const width = normalizeWidth(stored?.width);

            return {
                key: def.key,
                label: customLabel || def.defaultLabel,
                defaultLabel: def.defaultLabel,
                visible,
                locked,
                order,
                ...(width !== undefined ? { width } : {})
            };
        });
    });

    const visibleColumns = computed<ResolvedTableColumn[]>(() => columns.value.filter((c) => c.visible));

    const columnMap = computed(() => new Map(columns.value.map((c) => [c.key, c])));

    function isVisible(key: string): boolean {
        return columnMap.value.get(key)?.visible ?? true;
    }

    function labelOf(key: string): string {
        return columnMap.value.get(key)?.label ?? key;
    }

    function orderOf(key: string): number {
        return columnMap.value.get(key)?.order ?? -1;
    }

    const hasCustomizations = computed(() => {
        if (density.value !== defaultDensity) return true;
        const currentDefs = defs.value;
        if (columns.value.length !== currentDefs.length) return true;
        return columns.value.some((col, index) => {
            const def = currentDefs[index];
            if (!def || col.key !== def.key) return true;
            if (col.visible !== (def.defaultVisible ?? true)) return true;
            if (col.label !== def.defaultLabel) return true;
            if (col.width !== undefined) return true;
            return false;
        });
    });

    function handleError(summary: string, error: unknown) {
        if (options?.onError) {
            options.onError(error);
            return;
        }
        toast?.add({ severity: 'error', summary, detail: apiErrorMessage(error), life: 5000 });
    }

    async function persistState(nextCols: ResolvedTableColumn[], nextDensity: TableDensity, preserveExistingWidths: boolean): Promise<boolean> {
        const defByKey = new Map(defs.value.map((d) => [d.key, d]));
        const ordered = [...nextCols]
            .filter((c) => defByKey.has(c.key))
            .sort((a, b) => a.order - b.order);

        // Append any newly added defaults that were not present in the submitted list.
        const seen = new Set(ordered.map((c) => c.key));
        for (const def of defs.value) {
            if (!seen.has(def.key)) {
                ordered.push({
                    key: def.key,
                    label: def.defaultLabel,
                    defaultLabel: def.defaultLabel,
                    visible: def.locked ? true : (def.defaultVisible ?? true),
                    locked: def.locked ?? false,
                    order: ordered.length,
                    width: columnMap.value.get(def.key)?.width
                });
            }
        }

        const minimal: TableColumnPreferenceItem[] = ordered.map((col, index) => {
            const def = defByKey.get(col.key)!;
            const trimmedLabel = col.label.trim();
            const resolvedWidth = preserveExistingWidths
                ? normalizeWidth(col.width ?? columnMap.value.get(col.key)?.width)
                : normalizeWidth(col.width);

            const item: TableColumnPreferenceItem = {
                key: col.key,
                visible: def.locked ? true : col.visible,
                order: index
            };
            if (trimmedLabel && trimmedLabel !== def.defaultLabel) {
                item.label = trimmedLabel;
            }
            if (resolvedWidth !== undefined) {
                item.width = resolvedWidth;
            }
            return item;
        });

        const payload: TableColumnsPreference = { columns: minimal };
        if (nextDensity !== defaultDensity) {
            payload.density = nextDensity;
        }

        try {
            await pref.save(payload);
            return true;
        } catch (error) {
            handleError('Sütun ayarları kaydedilemedi', error);
            return false;
        }
    }

    async function saveColumns(next: ResolvedTableColumn[]): Promise<boolean> {
        return persistState(next, density.value, true);
    }

    async function setDensity(next: TableDensity): Promise<boolean> {
        if (next === density.value) return true;
        return persistState(columns.value, next, false);
    }

    async function renameColumn(key: string, nextLabel: string): Promise<boolean> {
        const target = columnMap.value.get(key);
        if (!target) return false;
        const resolved = nextLabel.trim() || target.defaultLabel;
        if (resolved === target.label) return true;
        const next = columns.value.map((col) => (col.key === key ? { ...col, label: resolved } : col));
        return persistState(next, density.value, false);
    }

    async function hideColumn(key: string): Promise<boolean> {
        const target = columnMap.value.get(key);
        if (!target || target.locked || !target.visible || visibleColumns.value.length <= 1) return false;
        const next = columns.value.map((col) => (col.key === key ? { ...col, visible: false } : col));
        return persistState(next, density.value, false);
    }

    async function moveColumn(key: string, direction: -1 | 1): Promise<boolean> {
        const vis = visibleColumns.value;
        const visIdx = vis.findIndex((c) => c.key === key);
        if (visIdx === -1) return false;
        const targetVisIdx = visIdx + direction;
        if (targetVisIdx < 0 || targetVisIdx >= vis.length) return false;

        const targetKey = vis[targetVisIdx].key;
        const next = [...columns.value];
        const idxA = next.findIndex((c) => c.key === key);
        const idxB = next.findIndex((c) => c.key === targetKey);
        if (idxA === -1 || idxB === -1) return false;

        [next[idxA], next[idxB]] = [next[idxB], next[idxA]];
        const reindexed = next.map((col, order) => ({ ...col, order }));
        return persistState(reindexed, density.value, false);
    }

    async function reorderVisibleByKeys(visibleKeysInOrder: string[]): Promise<boolean> {
        const currentVis = visibleColumns.value;
        const visByKey = new Map(currentVis.map((c) => [c.key, c]));
        const reorderedVisible: ResolvedTableColumn[] = [];
        const seen = new Set<string>();

        for (const key of visibleKeysInOrder) {
            const col = visByKey.get(key);
            if (col && !seen.has(key)) {
                reorderedVisible.push(col);
                seen.add(key);
            }
        }
        for (const col of currentVis) {
            if (!seen.has(col.key)) {
                reorderedVisible.push(col);
                seen.add(col.key);
            }
        }

        const unchanged = reorderedVisible.every((col, idx) => currentVis[idx]?.key === col.key);
        if (unchanged) return true;

        let visCursor = 0;
        const next = columns.value.map((col, order) => {
            if (!col.visible) return { ...col, order };
            const replacement = reorderedVisible[visCursor++];
            return { ...replacement, order };
        });

        return persistState(next, density.value, false);
    }

    async function setColumnWidth(key: string, widthPx: number | undefined): Promise<boolean> {
        const target = columnMap.value.get(key);
        if (!target) return false;
        const nextWidth = widthPx === undefined ? undefined : normalizeWidth(widthPx);
        if (target.width === nextWidth) return true;
        const next = columns.value.map((col) => {
            if (col.key !== key) return col;
            if (nextWidth === undefined) {
                const { width: _removed, ...rest } = col;
                return rest;
            }
            return { ...col, width: nextWidth };
        });
        return persistState(next, density.value, false);
    }

    async function resetColumns(): Promise<boolean> {
        try {
            await pref.reset();
            return true;
        } catch (error) {
            handleError('Sütun ayarları sıfırlanamadı', error);
            return false;
        }
    }

    return {
        columns,
        visibleColumns,
        density,
        isVisible,
        labelOf,
        orderOf,
        hasCustomizations,
        loading: pref.loading,
        saving: pref.saving,
        loaded: pref.loaded,
        saveColumns,
        resetColumns,
        setDensity,
        renameColumn,
        hideColumn,
        moveColumn,
        reorderVisibleByKeys,
        setColumnWidth
    };
}
