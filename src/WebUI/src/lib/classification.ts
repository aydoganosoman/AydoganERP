import { ref } from 'vue';
import api from '@/lib/axios';

// Belge sınıfları: the shared module's categories, folders and tags on invoices and despatches.

/** Shared.Domain.Entities.UsageArea (flags); 0 means everywhere. */
export const usageAreaOptions = [
    { label: 'Cari', value: 1 },
    { label: 'Stok', value: 2 },
    { label: 'Belge', value: 4 }
];

export const toUsageFlags = (values: number[] | null | undefined) => (values ?? []).reduce((sum, v) => sum | v, 0);
export const fromUsageFlags = (flags: number | null | undefined) => usageAreaOptions.filter((o) => ((flags ?? 0) & o.value) !== 0).map((o) => o.value);
export const usageLabel = (flags: number | null | undefined) =>
    flags ? usageAreaOptions.filter((o) => (flags & o.value) !== 0).map((o) => o.label).join(', ') : 'Her yerde';

/** The shared lists' state filter: 'true' active, 'false' passive, null all. */
export const activeFilterOptions = [
    { label: 'Aktif', value: 'true' },
    { label: 'Pasif', value: 'false' },
    { label: 'Tümü', value: null }
];

export interface ClassificationCategory {
    id: string;
    name: string;
    path: string;
    parentId: string | null;
    isActive: boolean;
}

export interface ClassificationFolder {
    id: string;
    name: string;
    path: string;
    parentId: string | null;
    isActive: boolean;
}

export interface ClassificationTag {
    id: string;
    name: string;
    color: string | null;
    tagGroupId: string;
    tagGroupName: string;
    isActive: boolean;
}

export interface ClassificationOptions {
    categories: ClassificationCategory[];
    folders: ClassificationFolder[];
    tags: ClassificationTag[];
}

export interface DocumentTag {
    id: string;
    name: string;
    color: string | null;
    groupName: string;
}

/** The names a list row shows; null when the document is not classified. */
export interface ClassificationLabels {
    category: string | null;
    folder: string | null;
    tags: DocumentTag[];
}

export interface Classification {
    categoryId: string | null;
    folderId: string | null;
    tagIds: string[];
}

export const emptyClassification = (): Classification => ({ categoryId: null, folderId: null, tagIds: [] });

/** The options offered on invoices and despatches (only groups and tag groups for documents), read once per screen. */
export function useClassificationOptions() {
    const options = ref<ClassificationOptions>({ categories: [], folders: [], tags: [] });
    const loaded = ref(false);
    const ready = (async () => {
        try {
            const { data } = await api.get<ClassificationOptions>('/finance/classification-options');
            options.value = data;
        } catch {
            options.value = { categories: [], folders: [], tags: [] };
        } finally {
            loaded.value = true;
        }
    })();
    return { options, loaded, ready };
}

/** Active options, plus the passive ones already chosen so they still show. */
export function selectableCategories(options: ClassificationOptions, chosen?: string | null) {
    return options.categories.filter((c) => c.isActive || c.id === chosen).map((c) => ({ label: c.path, value: c.id }));
}

export function selectableFolders(options: ClassificationOptions, chosen?: string | null) {
    return options.folders.filter((f) => f.isActive || f.id === chosen).map((f) => ({ label: f.path, value: f.id }));
}

/** Tags grouped by their tag group, for a grouped MultiSelect. */
export function groupedTags(options: ClassificationOptions, chosen: string[] = []) {
    const groups = new Map<string, { label: string; items: { label: string; value: string; color: string | null }[] }>();
    for (const tag of options.tags) {
        if (!tag.isActive && !chosen.includes(tag.id)) continue;
        if (!groups.has(tag.tagGroupId)) groups.set(tag.tagGroupId, { label: tag.tagGroupName, items: [] });
        groups.get(tag.tagGroupId)!.items.push({ label: tag.name, value: tag.id, color: tag.color });
    }
    return [...groups.values()];
}

/** Comma-joined ids, as list filters keep them in the URL and send them to the API. */
export const joinIds = (ids: string[] | null | undefined) => (ids ?? []).join(',');
export const splitIds = (value: string | null | undefined) => (value ? value.split(',').filter(Boolean) : []);
