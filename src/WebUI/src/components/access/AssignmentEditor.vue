<script setup lang="ts">
import { computed } from 'vue';
import type { CompanyOption, RoleAssignment, Role } from '@/lib/access';

const props = defineProps<{ roles: Role[]; companies: CompanyOption[]; idPrefix: string }>();
const assignments = defineModel<RoleAssignment[]>({ required: true });

const ALL = '__all__';
const companyOptions = computed(() => [{ id: ALL, name: 'Tüm firmalar' }, ...props.companies]);

function add() {
    assignments.value = [...assignments.value, { roleId: props.roles[0]?.id ?? '', companyId: null }];
}

function removeAt(index: number) {
    assignments.value = assignments.value.filter((_, i) => i !== index);
}

function setRole(index: number, roleId: string) {
    assignments.value = assignments.value.map((a, i) => (i === index ? { ...a, roleId } : a));
}

function setCompany(index: number, companyId: string) {
    assignments.value = assignments.value.map((a, i) => (i === index ? { ...a, companyId: companyId === ALL ? null : companyId } : a));
}
</script>

<template>
    <div class="flex flex-col gap-2">
        <div v-for="(a, index) in assignments" :key="index" class="flex gap-2 items-center">
            <Select :modelValue="a.roleId" :options="roles" optionLabel="name" optionValue="id" placeholder="Rol" class="grow basis-0"
                :aria-label="`Rol ${index + 1}`" :inputId="`${idPrefix}-role-${index}`" @update:modelValue="setRole(index, $event)" />
            <Select :modelValue="a.companyId ?? ALL" :options="companyOptions" optionLabel="name" optionValue="id" class="grow basis-0"
                :aria-label="`Geçerli olduğu firma ${index + 1}`" @update:modelValue="setCompany(index, $event)" />
            <Button icon="pi pi-times" text rounded severity="secondary" aria-label="Rolü kaldır" @click="removeAt(index)" />
        </div>
        <div>
            <Button label="Rol ekle" icon="pi pi-plus" text size="small" :disabled="!roles.length" @click="add" />
        </div>
        <small class="text-muted-color">"Tüm firmalar" rolü kiracının bütün firmalarında geçerli kılar; bir firma seçerseniz yalnızca o firmada geçerli olur.</small>
    </div>
</template>
