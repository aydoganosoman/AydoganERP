import { computed, effectScope, reactive, ref, watch } from 'vue';
import axios from 'axios';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/auth';

export interface UserPreferenceOptions {
    isGlobal?: boolean;
}

interface CacheEntry {
    value: unknown;
    loaded: boolean;
}

const preferenceCache = reactive(new Map<string, CacheEntry>());
const inFlight = new Map<string, Promise<void>>();
let watcherInitialized = false;

export function clearUserPreferenceCache() {
    preferenceCache.clear();
    inFlight.clear();
}

function ensureAuthWatcher() {
    if (watcherInitialized) return;
    watcherInitialized = true;
    const scope = effectScope(true);
    scope.run(() => {
        const auth = useAuthStore();
        watch(
            () => [auth.userToken, auth.currentTenantId, auth.currentCompanyId] as const,
            ([userToken, tenantId, companyId], [, prevTenantId, prevCompanyId]) => {
                if (!userToken) {
                    clearUserPreferenceCache();
                    return;
                }
                if (tenantId !== prevTenantId || companyId !== prevCompanyId) {
                    for (const entryKey of [...preferenceCache.keys()]) {
                        if (!entryKey.startsWith('global:')) {
                            preferenceCache.delete(entryKey);
                        }
                    }
                    inFlight.clear();
                }
            }
        );
    });
}

function cloneValue<T>(value: T): T {
    if (value === null || typeof value !== 'object') return value;
    try {
        return structuredClone(value);
    } catch {
        return JSON.parse(JSON.stringify(value)) as T;
    }
}

function parseEntryValue(entry: unknown): unknown {
    if (entry && typeof entry === 'object') {
        const record = entry as Record<string, unknown>;
        if ('value' in record && record.value !== undefined) return record.value;
        if (typeof record.valueJson === 'string') {
            try {
                return JSON.parse(record.valueJson);
            } catch {
                return undefined;
            }
        }
    }
    return undefined;
}

function extractPreferenceValue(data: unknown, key: string): { found: boolean; value: unknown } {
    if (Array.isArray(data)) {
        const match = data.find((item) => item && typeof item === 'object' && (item as Record<string, unknown>).key === key);
        if (!match) return { found: false, value: undefined };
        const parsed = parseEntryValue(match);
        return parsed !== undefined ? { found: true, value: parsed } : { found: false, value: undefined };
    }

    if (data && typeof data === 'object') {
        const record = data as Record<string, unknown>;
        if (Array.isArray(record.items)) {
            return extractPreferenceValue(record.items, key);
        }
        if ('key' in record && record.key === key) {
            const parsed = parseEntryValue(record);
            return parsed !== undefined ? { found: true, value: parsed } : { found: false, value: undefined };
        }
        if (Object.prototype.hasOwnProperty.call(record, key)) {
            return { found: true, value: record[key] };
        }
    }

    return { found: false, value: undefined };
}

function isNotFoundError(error: unknown): boolean {
    return axios.isAxiosError(error) && error.response?.status === 404;
}

export function useUserPreference<T>(key: string, defaultValue: T, options?: UserPreferenceOptions) {
    ensureAuthWatcher();
    const auth = useAuthStore();
    const isGlobal = options?.isGlobal ?? false;
    const fallback = cloneValue(defaultValue);

    const loading = ref(false);
    const saving = ref(false);

    const cacheKey = computed(() => {
        const userId = auth.user?.userId ?? '';
        const scope = isGlobal ? `global:${userId}` : `${auth.currentTenantId ?? ''}:${auth.currentCompanyId ?? ''}:${userId}`;
        return `${scope}::${key}`;
    });

    const value = computed<T>(() => {
        const entry = preferenceCache.get(cacheKey.value);
        return entry ? (entry.value as T) : fallback;
    });

    const loaded = computed(() => preferenceCache.get(cacheKey.value)?.loaded ?? false);

    async function fetchAndCache(targetCacheKey: string, force = false): Promise<void> {
        if (!auth.userToken && !auth.tenantToken) {
            preferenceCache.set(targetCacheKey, { value: cloneValue(defaultValue), loaded: true });
            return;
        }
        if (!isGlobal && !auth.tenantToken) {
            preferenceCache.set(targetCacheKey, { value: cloneValue(defaultValue), loaded: true });
            return;
        }

        if (!force && preferenceCache.get(targetCacheKey)?.loaded) return;

        const existing = inFlight.get(targetCacheKey);
        if (existing && !force) {
            loading.value = true;
            try {
                await existing;
            } finally {
                loading.value = false;
            }
            return;
        }

        loading.value = true;
        const request = (async () => {
            try {
                const { data } = await api.get('/preferences', {
                    params: isGlobal ? { prefix: key, globalOnly: true } : { prefix: key }
                });
                const extracted = extractPreferenceValue(data, key);
                preferenceCache.set(targetCacheKey, {
                    value: extracted.found ? cloneValue(extracted.value as T) : cloneValue(defaultValue),
                    loaded: true
                });
            } catch {
                // Gracefully fall back to defaultValue when the API is unavailable or returns 404.
                preferenceCache.set(targetCacheKey, {
                    value: cloneValue(defaultValue),
                    loaded: true
                });
            } finally {
                inFlight.delete(targetCacheKey);
            }
        })();

        inFlight.set(targetCacheKey, request);
        try {
            await request;
        } finally {
            loading.value = false;
        }
    }

    async function reload(): Promise<void> {
        await fetchAndCache(cacheKey.value, true);
    }

    async function save(nextValue: T): Promise<void> {
        const targetKey = cacheKey.value;
        saving.value = true;
        try {
            const payloadValue = cloneValue(nextValue);
            await api.put(`/preferences/${encodeURIComponent(key)}`, {
                value: payloadValue,
                isGlobal
            });
            preferenceCache.set(targetKey, {
                value: cloneValue(payloadValue),
                loaded: true
            });
        } finally {
            saving.value = false;
        }
    }

    async function reset(): Promise<void> {
        const targetKey = cacheKey.value;
        saving.value = true;
        try {
            try {
                await api.delete(`/preferences/${encodeURIComponent(key)}`, {
                    params: isGlobal ? { isGlobal: true } : undefined
                });
            } catch (error) {
                if (!isNotFoundError(error)) throw error;
            }
            preferenceCache.set(targetKey, {
                value: cloneValue(defaultValue),
                loaded: true
            });
        } finally {
            saving.value = false;
        }
    }

    if (!preferenceCache.get(cacheKey.value)?.loaded) {
        void fetchAndCache(cacheKey.value);
    }

    watch(cacheKey, (nextKey) => {
        if (!preferenceCache.get(nextKey)?.loaded) {
            void fetchAndCache(nextKey);
        }
    });

    return { value, loading, saving, loaded, save, reset, reload };
}
