<script setup lang="ts">
import { computed } from 'vue';
import { groupedTags, selectableCategories, selectableFolders, type ClassificationOptions } from '@/lib/classification';

// Kategori, klasör and etiketler of a document. Used in the invoice and despatch forms.
const props = defineProps<{ options: ClassificationOptions; disabled?: boolean }>();
const categoryId = defineModel<string | null>('categoryId', { default: null });
const folderId = defineModel<string | null>('folderId', { default: null });
const tagIds = defineModel<string[]>('tagIds', { default: () => [] });

const categories = computed(() => selectableCategories(props.options, categoryId.value));
const folders = computed(() => selectableFolders(props.options, folderId.value));
const tags = computed(() => groupedTags(props.options, tagIds.value));
</script>

<template>
    <div class="flex flex-col gap-1">
        <label class="font-semibold text-sm" for="cls-category">Kategori</label>
        <Select inputId="cls-category" v-model="categoryId" :options="categories" optionLabel="label" optionValue="value" placeholder="Seçilmedi"
            showClear filter :disabled="disabled" fluid emptyMessage="Belgeler için kategori yok" />
    </div>
    <div class="flex flex-col gap-1">
        <label class="font-semibold text-sm" for="cls-folder">Klasör</label>
        <Select inputId="cls-folder" v-model="folderId" :options="folders" optionLabel="label" optionValue="value" placeholder="Seçilmedi" showClear
            filter :disabled="disabled" fluid emptyMessage="Klasör yok" />
    </div>
    <div class="flex flex-col gap-1 col-span-2">
        <label class="font-semibold text-sm" for="cls-tags">Etiketler</label>
        <MultiSelect inputId="cls-tags" v-model="tagIds" :options="tags" optionLabel="label" optionValue="value" optionGroupLabel="label"
            optionGroupChildren="items" display="chip" placeholder="Etiket yok" filter :disabled="disabled" fluid emptyMessage="Belgeler için etiket yok">
            <template #optiongroup="{ option }">
                <span class="font-semibold">{{ option.label }}</span>
            </template>
            <template #option="{ option }">
                <span class="inline-flex items-center gap-2">
                    <span class="inline-block w-2 h-2 rounded-full" :style="{ background: option.color || 'var(--p-primary-color)' }" />
                    {{ option.label }}
                </span>
            </template>
        </MultiSelect>
    </div>
</template>
