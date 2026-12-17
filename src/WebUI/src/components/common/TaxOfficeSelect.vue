<script setup lang="ts">
import { computed, ref } from 'vue';
import type { AutoCompleteCompleteEvent, AutoCompleteOptionSelectEvent } from 'primevue/autocomplete';
import api from '@/lib/axios';

interface TaxOffice {
    code: string;
    name: string;
    cityPlateCode: string;
    cityName: string;
}

/** The office name is always kept; the code only when an office is picked from the GİB list. */
const name = defineModel<string | null>('name', { default: null });
const code = defineModel<string | null>('code', { default: null });
const props = defineProps<{ inputId: string; cityId?: string | null; disabled?: boolean }>();

const suggestions = ref<TaxOffice[]>([]);

// Typing replaces the picked office, so a hand-written name never carries another office's code.
const text = computed<string | TaxOffice | null>({
    get: () => name.value,
    set: (value) => {
        if (value && typeof value === 'object') return;
        name.value = value || null;
        code.value = null;
    }
});

async function search(event: AutoCompleteCompleteEvent) {
    const params = { q: event.query.trim() || undefined, cityId: props.cityId || undefined };
    try {
        const { data } = await api.get<TaxOffice[]>('/system-reference/tax-offices', { params });
        // A city with no listed offices still lets the user search every city.
        suggestions.value = data.length || !params.cityId ? data : (await api.get<TaxOffice[]>('/system-reference/tax-offices', { params: { q: params.q } })).data;
    } catch {
        suggestions.value = [];
    }
}

function select(event: AutoCompleteOptionSelectEvent) {
    const office = event.value as TaxOffice;
    name.value = office.name;
    code.value = office.code;
}
</script>

<template>
    <div class="flex flex-col gap-1">
        <AutoComplete
            v-model="text"
            :inputId="inputId"
            :suggestions="suggestions"
            optionLabel="name"
            :disabled="disabled"
            :minLength="0"
            :delay="250"
            completeOnFocus
            placeholder="Arayın ya da yazın"
            fluid
            @complete="search"
            @option-select="select"
        >
            <template #option="{ option }">
                <div class="flex justify-between gap-3 w-full">
                    <span>{{ option.name }}</span>
                    <span class="text-sm text-muted-color">{{ option.cityName }} · {{ option.code }}</span>
                </div>
            </template>
        </AutoComplete>
        <small v-if="code" class="text-muted-color">GİB kodu: {{ code }}</small>
        <small v-else-if="name" class="text-muted-color">Listede seçilmedi; ad olduğu gibi kaydedilir.</small>
    </div>
</template>
