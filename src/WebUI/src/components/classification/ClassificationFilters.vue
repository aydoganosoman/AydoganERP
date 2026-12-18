<script setup lang="ts">
import { computed } from 'vue';
import { groupedTags, joinIds, selectableCategories, selectableFolders, splitIds, type ClassificationOptions } from '@/lib/classification';

// The "Detaylı filtre" fields for category, folder and tags (any of them). Tags are kept comma-joined, as the URL holds them.
const props = defineProps<{ options: ClassificationOptions }>();
const categoryId = defineModel<string | null>('categoryId', { default: null });
const folderId = defineModel<string | null>('folderId', { default: null });
const tagIds = defineModel<string | null>('tagIds', { default: null });

const tagList = computed({
    get: () => splitIds(tagIds.value),
    set: (ids: string[]) => (tagIds.value = ids.length ? joinIds(ids) : null)
});
const categories = computed(() => selectableCategories({ ...props.options, categories: props.options.categories.map((c) => ({ ...c, isActive: true })) }));
const folders = computed(() => selectableFolders({ ...props.options, folders: props.options.folders.map((f) => ({ ...f, isActive: true })) }));
const tags = computed(() => groupedTags(props.options, props.options.tags.map((t) => t.id)));
</script>

<template>
    <div class="flex flex-col gap-1">
        <label class="font-semibold" for="f-category">Kategori</label>
        <Select inputId="f-category" v-model="categoryId" :options="categories" optionLabel="label" optionValue="value" placeholder="Tümü" showClear filter />
    </div>
    <div class="flex flex-col gap-1">
        <label class="font-semibold" for="f-folder">Klasör</label>
        <Select inputId="f-folder" v-model="folderId" :options="folders" optionLabel="label" optionValue="value" placeholder="Tümü" showClear filter />
    </div>
    <div class="flex flex-col gap-1">
        <label class="font-semibold" for="f-tags">Etiketler (herhangi biri)</label>
        <MultiSelect inputId="f-tags" v-model="tagList" :options="tags" optionLabel="label" optionValue="value" optionGroupLabel="label"
            optionGroupChildren="items" display="chip" placeholder="Tümü" filter />
    </div>
</template>
