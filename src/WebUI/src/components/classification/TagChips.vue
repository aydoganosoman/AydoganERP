<script setup lang="ts">
import type { DocumentTag } from '@/lib/classification';

// A document's tags as small coloured chips.
defineProps<{ tags: DocumentTag[] | null | undefined }>();
</script>

<template>
    <span v-if="tags?.length" class="inline-flex flex-wrap gap-1">
        <span v-for="tag in tags" :key="tag.id" v-tooltip.bottom="tag.groupName"
            class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-xs border border-surface-200 dark:border-surface-700">
            <span class="inline-block w-2 h-2 rounded-full" :style="{ background: tag.color || 'var(--p-primary-color)' }" />
            {{ tag.name }}
        </span>
    </span>
</template>
