<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { AutoCompleteCompleteEvent, AutoCompleteOptionSelectEvent } from 'primevue/autocomplete';
import { defaultAlias, lookupCustomers, type CustomerLookup, type EInvoiceDocumentKind } from '@/lib/customers';
import { customerAddressLine, emptyParty, type DocumentParty } from '@/lib/documentParty';

const party = defineModel<DocumentParty>('party', { required: true });
const customerId = defineModel<string | null>('customerId', { default: null });
const props = withDefaults(
    defineProps<{
        /** 0 customers, 1 suppliers; customers that are both always match. */
        customerType: number;
        /** Which of the card's GİB aliases are offered: 1 e-Fatura, 2 e-İrsaliye. */
        aliasKind?: EInvoiceDocumentKind;
        showAlias?: boolean;
        /** Aliases found by a taxpayer lookup, offered with the card's own. */
        extraAliases?: string[];
        lookingUp?: boolean;
        disabled?: boolean;
        title?: string;
        /** Marks the fields a document needs with the global field-required style. */
        required?: boolean;
        /** A buyer abroad: no tax number or district is asked for, but the country and address are. */
        foreign?: boolean;
    }>(),
    { aliasKind: 1, showAlias: false, extraAliases: () => [], lookingUp: false, disabled: false, title: 'Alıcı', required: true }
);
const emit = defineEmits<{
    /** A customer card was picked and copied into the party. */
    selected: [customer: CustomerLookup];
    /** The tax number was typed by hand; the parent may look it up at GİB. */
    taxNumberEntered: [taxNumber: string];
}>();

const selected = ref<CustomerLookup | null>(null);
const suggestions = ref<CustomerLookup[]>([]);
const editing = ref(false);

// A saved document shows the card it was written for; the party itself stays as saved.
watch(
    customerId,
    async (id) => {
        if (!id) {
            selected.value = null;
            return;
        }
        if (selected.value?.id === id) return;
        try {
            selected.value = (await lookupCustomers({ id }))[0] ?? null;
        } catch {
            selected.value = null;
        }
    },
    { immediate: true }
);

const query = computed<string | CustomerLookup | null>({
    get: () => selected.value,
    set: (value) => {
        if (value && typeof value === 'object') return;
        // Typing over a picked card drops it: the party is then entered by hand.
        if (selected.value) {
            selected.value = null;
            customerId.value = null;
        }
    }
});

const label = (c: CustomerLookup) => `${c.taxNumber ?? '—'} - ${c.name}`;

async function search(event: AutoCompleteCompleteEvent) {
    try {
        suggestions.value = await lookupCustomers({ q: event.query.trim() || undefined, type: props.customerType });
    } catch {
        suggestions.value = [];
    }
}

function select(event: AutoCompleteOptionSelectEvent) {
    const c = event.value as CustomerLookup;
    selected.value = c;
    customerId.value = c.id;
    party.value = {
        taxNumber: c.taxNumber ?? '',
        name: c.name,
        taxOffice: c.taxOffice ?? '',
        country: c.country || 'Türkiye',
        city: c.cityName ?? '',
        district: c.districtName ?? '',
        addressLine: customerAddressLine(c),
        email: c.email ?? '',
        phone: c.phone ?? '',
        pkAlias: defaultAlias(c.aliases, props.aliasKind) ?? ''
    };
    editing.value = false;
    emit('selected', c);
}

function clear() {
    selected.value = null;
    customerId.value = null;
    party.value = emptyParty();
    editing.value = true;
}

const aliasOptions = computed(() => {
    const own = selected.value?.aliases.filter((a) => a.documentKind === props.aliasKind).map((a) => a.alias) ?? [];
    const all = [...new Set([...own, ...props.extraAliases])];
    if (party.value.pkAlias && !all.includes(party.value.pkAlias)) all.unshift(party.value.pkAlias);
    return all;
});

// With a card picked or a saved party, a summary is shown; the fields open with "Düzenle".
const hasParty = computed(() => !!(party.value.name || party.value.taxNumber));
const showFields = computed(() => editing.value || !hasParty.value);
const address = computed(() =>
    [party.value.addressLine, [party.value.district, party.value.city].filter(Boolean).join(' / '), party.value.country !== 'Türkiye' ? party.value.country : null]
        .filter(Boolean)
        .join(', ')
);
const req = computed(() => (props.required ? 'field-required' : ''));

function taxNumberBlur() {
    const taxNumber = party.value.taxNumber?.trim() ?? '';
    if (/^(\d{10}|\d{11})$/.test(taxNumber)) emit('taxNumberEntered', taxNumber);
}
</script>

<template>
    <div class="flex flex-col gap-3">
        <div class="flex items-center justify-between">
            <h3 class="text-lg font-semibold m-0">{{ title }}</h3>
            <div v-if="!disabled" class="flex gap-1">
                <Button v-if="hasParty && !editing" label="Düzenle" icon="pi pi-pencil" text size="small" @click="editing = true" />
                <Button v-if="hasParty && editing" label="Tamam" icon="pi pi-check" text size="small" @click="editing = false" />
                <Button v-if="hasParty" label="Temizle" icon="pi pi-times" text size="small" severity="secondary" @click="clear" />
            </div>
        </div>

        <AutoComplete
            v-if="!disabled"
            v-model="query"
            :suggestions="suggestions"
            :optionLabel="label"
            :minLength="0"
            :delay="250"
            completeOnFocus
            placeholder="VKN/TCKN - Unvan ile cari arayın"
            fluid
            @complete="search"
            @option-select="select"
        >
            <template #option="{ option }">
                <div class="flex justify-between gap-3 w-full">
                    <span>{{ option.taxNumber ?? '—' }} - {{ option.name }}</span>
                    <span class="text-sm text-muted-color">{{ option.code }}<template v-if="option.cityName"> · {{ option.cityName }}</template></span>
                </div>
            </template>
        </AutoComplete>

        <div v-if="hasParty && !showFields" class="rounded-border border border-surface p-3 text-sm flex flex-col gap-1">
            <div class="font-semibold text-base">{{ party.name || '—' }}</div>
            <div>
                <span class="text-muted-color">VKN/TCKN:</span> {{ party.taxNumber || '—' }}
                <template v-if="party.taxOffice"> · <span class="text-muted-color">VD:</span> {{ party.taxOffice }}</template>
            </div>
            <div v-if="address">{{ address }}</div>
            <div v-if="party.email || party.phone" class="text-muted-color">{{ [party.email, party.phone].filter(Boolean).join(' · ') }}</div>
            <div v-if="showAlias && party.pkAlias" class="text-muted-color">PK: {{ party.pkAlias }}</div>
            <small v-if="selected" class="text-muted-color">Cari: {{ selected.code }}</small>
        </div>

        <div v-if="showAlias && hasParty && !showFields && !disabled && aliasOptions.length > 1" class="flex flex-col gap-1">
            <label class="font-semibold text-sm">PK Etiketi</label>
            <Select v-model="party.pkAlias" :options="aliasOptions" fluid />
        </div>

        <div v-if="showFields" class="grid grid-cols-2 gap-3">
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">VKN / TCKN</label>
                <IconField>
                    <InputText :modelValue="party.taxNumber" @update:modelValue="party.taxNumber = $event ?? ''" :maxlength="foreign ? 20 : 11" :disabled="disabled" :class="['w-full', foreign ? '' : req]"
                        @blur="taxNumberBlur" @keydown.enter="taxNumberBlur" />
                    <InputIcon v-if="lookingUp" class="pi pi-spin pi-spinner" />
                </IconField>
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">Vergi Dairesi</label>
                <InputText v-model="party.taxOffice" :disabled="disabled" :class="party.taxNumber?.length === 10 ? req : ''" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold text-sm">Unvan / Ad Soyad</label>
                <InputText v-model="party.name" :disabled="disabled" :class="req" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">İl</label>
                <InputText v-model="party.city" :disabled="disabled" :class="req" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">İlçe</label>
                <InputText v-model="party.district" :disabled="disabled" :class="foreign ? '' : req" />
            </div>
            <div class="flex flex-col gap-1 col-span-2">
                <label class="font-semibold text-sm">Adres</label>
                <InputText v-model="party.addressLine" :disabled="disabled" :class="foreign ? req : ''" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">Ülke</label>
                <InputText v-model="party.country" :disabled="disabled" :class="foreign ? req : ''" />
            </div>
            <div v-if="showAlias" class="flex flex-col gap-1">
                <label class="font-semibold text-sm">PK Etiketi</label>
                <Select v-if="aliasOptions.length" v-model="party.pkAlias" :options="aliasOptions" editable :disabled="disabled" fluid />
                <InputText v-else v-model="party.pkAlias" :disabled="disabled" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">E-posta</label>
                <InputText v-model="party.email" :disabled="disabled" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold text-sm">Telefon</label>
                <InputText v-model="party.phone" :disabled="disabled" />
            </div>
        </div>
    </div>
</template>
