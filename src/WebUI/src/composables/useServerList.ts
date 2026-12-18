import { computed, reactive, ref, watch, type Ref, type UnwrapRef } from 'vue';
import { useRoute, useRouter, type LocationQuery, type LocationQueryRaw } from 'vue-router';
import api from '@/lib/axios';
import { isPeriodPreset, periodRange, type Period } from '@/lib/period';

// A server-paged list: page and page size, filters that start from the URL (so a link such as
// /finance/invoices?status=1 opens the list filtered) and are written back to it when applied, and the rows
// selected for bulk actions.
//
// Filters are a flat object. A Period goes in a filter named `period`; it reaches the API as from/to and the URL
// as period=<preset> (plus from/to for a custom range). Strings are trimmed; empty strings and nulls are left out.

export const rowsPerPageOptions = [20, 50, 100];
export const paginatorTemplate = 'FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport';
export const currentPageReportTemplate = '{totalRecords} kayıttan {first}–{last}';

export type FilterValue = string | number | boolean | null | Period;
export type Filters = Record<string, FilterValue>;

export interface Paged<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

export interface ServerListOptions<F extends Filters> {
    /** API path under /api, e.g. '/finance/invoices'. */
    url: string;
    /** The filters' starting values; "Temizle" returns to them. */
    filters: () => F;
    /** Turns filters into API parameters; the default sends the period as from/to and the rest as they are. */
    toParams?: (filters: F) => Record<string, unknown>;
    /** Writes applied filters to the URL; default true. */
    syncUrl?: boolean;
    pageSize?: number;
    onError?: (error: unknown) => void;
}

export function defaultParams(filters: Filters): Record<string, unknown> {
    const params: Record<string, unknown> = {};
    for (const [key, value] of Object.entries(filters)) {
        if (isPeriod(value)) {
            Object.assign(params, periodRange(value));
        } else if (typeof value === 'string') {
            if (value.trim()) params[key] = value.trim();
        } else if (value !== null && value !== undefined) {
            params[key] = value;
        }
    }
    return params;
}

export function useServerList<T, F extends Filters>(options: ServerListOptions<F>) {
    const route = useRoute();
    const router = useRouter();
    const syncUrl = options.syncUrl ?? true;

    const rows = ref<T[]>([]) as Ref<T[]>;
    const total = ref(0);
    const loading = ref(false);
    const page = ref(1);
    const pageSize = ref(options.pageSize ?? rowsPerPageOptions[0]);
    const filters = reactive(options.filters()) as UnwrapRef<F>;
    const selection = ref<T[]>([]) as Ref<T[]>;
    const first = computed(() => (page.value - 1) * pageSize.value);

    let requestId = 0;
    let writtenQuery = '';

    if (syncUrl) readQuery(route.query);

    function current(): F {
        return filters as F;
    }

    /** The API parameters of the current filters, without paging; for exports. */
    function params(): Record<string, unknown> {
        return (options.toParams ?? defaultParams)(current());
    }

    async function load() {
        const id = ++requestId;
        loading.value = true;
        try {
            const { data } = await api.get<Paged<T>>(options.url, { params: { ...params(), page: page.value, pageSize: pageSize.value } });
            if (id !== requestId) return;
            rows.value = data.items;
            total.value = data.totalCount;
            selection.value = [];
        } catch (error) {
            if (id === requestId) options.onError?.(error);
        } finally {
            if (id === requestId) loading.value = false;
        }
    }

    /** Applies the filters from the first page and writes them to the URL. */
    function apply() {
        page.value = 1;
        writeQuery();
        return load();
    }

    function clear() {
        Object.assign(filters, options.filters());
        return apply();
    }

    function onPage(event: { page: number; rows: number }) {
        page.value = event.page + 1;
        pageSize.value = event.rows;
        load();
    }

    /** Puts a changed row in place, e.g. after an action on it. */
    function replaceRow(updated: T, key: keyof T = 'id' as keyof T) {
        rows.value = rows.value.map((r) => (r[key] === updated[key] ? updated : r));
    }

    /** How many of these filters differ from their starting values; for the "Detaylı filtre" badge. */
    function countChanged(keys: (keyof F)[]): number {
        const defaults = options.filters();
        return keys.filter((k) => JSON.stringify(current()[k]) !== JSON.stringify(defaults[k])).length;
    }

    function writeQuery() {
        if (!syncUrl) return;
        const defaults = options.filters();
        const query: LocationQueryRaw = {};
        for (const [key, value] of Object.entries(current())) {
            if (JSON.stringify(value) === JSON.stringify(defaults[key])) continue;
            if (isPeriod(value)) {
                query.period = value.preset;
                if (value.preset === 'custom') {
                    if (value.from) query.from = value.from;
                    if (value.to) query.to = value.to;
                }
            } else if (value === null || value === '') {
                query[key] = '';
            } else {
                query[key] = String(value);
            }
        }
        writtenQuery = JSON.stringify(query);
        router.replace({ query });
    }

    function readQuery(query: LocationQuery) {
        const defaults = options.filters();
        const target = filters as Filters;
        for (const [key, fallback] of Object.entries(defaults)) {
            if (isPeriod(fallback)) {
                const preset = firstValue(query.period);
                if (isPeriodPreset(preset)) {
                    target[key] = preset === 'custom' ? { preset, from: firstValue(query.from) ?? null, to: firstValue(query.to) ?? null } : { preset };
                }
                continue;
            }
            const raw = firstValue(query[key]);
            if (raw === undefined) continue;
            if (raw === '') {
                target[key] = typeof fallback === 'string' ? '' : null;
            } else if (typeof fallback === 'string') {
                target[key] = raw;
            } else if (typeof fallback === 'boolean') {
                target[key] = raw === 'true';
            } else if (/^-?\d+(\.\d+)?$/.test(raw)) {
                target[key] = Number(raw);
            } else {
                target[key] = raw;
            }
        }
    }

    // A link to this same screen with other filters (e.g. from the dashboard) reuses the component.
    const routeName = route.name;
    watch(
        () => route.query,
        (query) => {
            if (!syncUrl || route.name !== routeName || JSON.stringify(query) === writtenQuery) return;
            Object.assign(filters, options.filters());
            readQuery(query);
            writtenQuery = JSON.stringify(query);
            page.value = 1;
            load();
        }
    );

    return { rows, total, loading, page, pageSize, first, filters, selection, load, apply, clear, onPage, params, replaceRow, countChanged };
}

function isPeriod(value: unknown): value is Period {
    return typeof value === 'object' && value !== null && 'preset' in value;
}

function firstValue(value: LocationQuery[string] | undefined): string | undefined {
    const one = Array.isArray(value) ? value[0] : value;
    return one ?? undefined;
}
