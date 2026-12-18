<script setup lang="ts">
/** The detailed parts of an address that e-documents carry: neighbourhood, street, building, door and postal code. */
const neighborhood = defineModel<string | null | undefined>('neighborhood');
const street = defineModel<string | null | undefined>('street');
const buildingNumber = defineModel<string | null | undefined>('buildingNumber');
const doorNumber = defineModel<string | null | undefined>('doorNumber');
const postalCode = defineModel<string | null | undefined>('postalCode');
defineProps<{ idPrefix: string; disabled?: boolean }>();

const postalCodeInvalid = (value: string | null | undefined) => !!value && !/^\d{5}$/.test(value.trim());
</script>

<template>
    <div class="grid grid-cols-2 sm:grid-cols-6 gap-3">
        <div class="flex flex-col gap-1 col-span-2 sm:col-span-3">
            <label :for="`${idPrefix}-neighborhood`" class="text-sm">Mahalle</label>
            <InputText :id="`${idPrefix}-neighborhood`" v-model="neighborhood" maxlength="150" :disabled="disabled" />
        </div>
        <div class="flex flex-col gap-1 col-span-2 sm:col-span-3">
            <label :for="`${idPrefix}-street`" class="text-sm">Cadde / sokak</label>
            <InputText :id="`${idPrefix}-street`" v-model="street" maxlength="150" :disabled="disabled" />
        </div>
        <div class="flex flex-col gap-1 sm:col-span-2">
            <label :for="`${idPrefix}-building`" class="text-sm">Bina no</label>
            <InputText :id="`${idPrefix}-building`" v-model="buildingNumber" maxlength="20" :disabled="disabled" />
        </div>
        <div class="flex flex-col gap-1 sm:col-span-2">
            <label :for="`${idPrefix}-door`" class="text-sm">Kapı no</label>
            <InputText :id="`${idPrefix}-door`" v-model="doorNumber" maxlength="20" :disabled="disabled" />
        </div>
        <div class="flex flex-col gap-1 col-span-2 sm:col-span-2">
            <label :for="`${idPrefix}-postal`" class="text-sm">Posta kodu</label>
            <InputText :id="`${idPrefix}-postal`" v-model="postalCode" maxlength="5" inputmode="numeric" :invalid="postalCodeInvalid(postalCode)" :disabled="disabled" />
            <small v-if="postalCodeInvalid(postalCode)" class="text-red-500">5 haneli olmalı.</small>
        </div>
    </div>
</template>
