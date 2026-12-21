import { computed, toValue, type MaybeRefOrGetter } from 'vue';
import { useToast } from 'primevue/usetoast';
import { useUserPreference } from '@/composables/useUserPreference';
import { apiErrorMessage } from '@/lib/errors';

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
}

export interface TableColumnPreferenceItem {
    key: string;
    visible: boolean;
    label?: string;
    order: number;
}

export interface TableColumnsPreference {
    columns: TableColumnPreferenceItem[];
}

export interface TableColumnsOptions {
    isGlobal?: boolean;
    onError?: (error: unknown) => void;
}

function tryUseToast() {
    try {
        return useToast();
    } catch {
        return null;
    }
}

function extractStoredItems(raw: unknown): TableColumnPreferenceItem[] {
    if (Array.isArray(raw)) return raw as TableColumnPreferenceItem[];
    if (raw && typeof raw === 'object' && Array.isArray((raw as TableColumnsPreference).columns)) {
        return (raw as TableColumnsPreference).columns;
    }
    return [];
}

export function useTableColumns(tableKey: string, defaultColumns: MaybeRefOrGetter<TableColumnDef[]>, options?: TableColumnsOptions) {
    const toast = tryUseToast();
    const pref = useUserPreference<TableColumnsPreference>(`table.${tableKey}`, { columns: [] }, { isGlobal: options?.isGlobal });

    const defs = computed(() => toValue(defaultColumns));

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

            return {
                key: def.key,
                label: customLabel || def.defaultLabel,
                defaultLabel: def.defaultLabel,
                visible,
                locked,
                order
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
        const currentDefs = defs.value;
        if (columns.value.length !== currentDefs.length) return true;
        return columns.value.some((col, index) => {
            const def = currentDefs[index];
            if (!def || col.key !== def.key) return true;
            if (col.visible !== (def.defaultVisible ?? true)) return true;
            if (col.label !== def.defaultLabel) return true;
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

    async function saveColumns(next: ResolvedTableColumn[]): Promise<boolean> {
        const defByKey = new Map(defs.value.map((d) => [d.key, d]));
        const ordered = [...next]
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
                    order: ordered.length
                });
            }
        }

        const minimal: TableColumnPreferenceItem[] = ordered.map((col, index) => {
            const def = defByKey.get(col.key)!;
            const trimmedLabel = col.label.trim();
            const item: TableColumnPreferenceItem = {
                key: col.key,
                visible: def.locked ? true : col.visible,
                order: index
            };
            if (trimmedLabel && trimmedLabel !== def.defaultLabel) {
                item.label = trimmedLabel;
            }
            return item;
        });

        try {
            await pref.save({ columns: minimal });
            return true;
        } catch (error) {
            handleError('Sütun ayarları kaydedilemedi', error);
            return false;
        }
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
        isVisible,
        labelOf,
        orderOf,
        hasCustomizations,
        loading: pref.loading,
        saving: pref.saving,
        loaded: pref.loaded,
        saveColumns,
        resetColumns
    };
}
