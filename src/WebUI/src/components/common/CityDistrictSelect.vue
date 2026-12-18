<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { getCities, getDistricts, type Place } from '@/lib/reference';

const cityId = defineModel<string | null>('cityId', { default: null });
const districtId = defineModel<string | null>('districtId', { default: null });
defineProps<{ idPrefix: string; disabled?: boolean }>();

const cities = ref<Place[]>([]);
const districts = ref<Place[]>([]);

onMounted(async () => {
    cities.value = await getCities().catch(() => []);
    await loadDistricts(cityId.value);
});

async function loadDistricts(id: string | null) {
    districts.value = id ? await getDistricts(id).catch(() => []) : [];
}

// A district belongs to one city: changing the city clears it.
watch(cityId, async (id, previous) => {
    await loadDistricts(id);
    if (previous !== undefined && id !== previous && !districts.value.some((d) => d.id === districtId.value)) {
        districtId.value = null;
    }
});
</script>

<template>
    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div class="flex flex-col gap-2">
            <label :for="`${idPrefix}-city`" class="font-medium">İl</label>
            <Select :inputId="`${idPrefix}-city`" v-model="cityId" :options="cities" optionLabel="name" optionValue="id" showClear filter
                placeholder="Seçin" :disabled="disabled" fluid />
        </div>
        <div class="flex flex-col gap-2">
            <label :for="`${idPrefix}-district`" class="font-medium">İlçe</label>
            <Select :inputId="`${idPrefix}-district`" v-model="districtId" :options="districts" optionLabel="name" optionValue="id" showClear filter
                :placeholder="cityId ? 'Seçin' : 'Önce il seçin'" :disabled="disabled || !cityId" fluid />
        </div>
    </div>
</template>
