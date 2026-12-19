<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { barcodeSymbologies } from '@/lib/products';
import { labelPage, labelSizes, MIN_SHELF_HEIGHT_FOR_CODE, type LabelItem, type LabelKind } from '@/lib/labels';

const props = defineProps<{ items: LabelItem[] }>();
const visible = defineModel<boolean>('visible', { required: true });

const kinds = [
    { value: 'barcode', label: 'Barkod etiketi' },
    { value: 'shelf', label: 'Raf etiketi (fiyatlı)' }
];
const kind = ref<LabelKind>('barcode');
const sizeValue = ref(labelSizes[0].value);
const quantities = ref<Record<string, number>>({});
const svgs = ref<Record<string, string>>({});
const error = ref('');
const preview = ref<HTMLIFrameElement>();

const size = computed(() => labelSizes.find((s) => s.value === sizeValue.value)!);
const noRoomForCode = computed(() => kind.value === 'shelf' && size.value.height < MIN_SHELF_HEIGHT_FOR_CODE);
const withoutBarcode = computed(() => props.items.filter((i) => !i.barcode || !svgs.value[i.barcode.value]));
const total = computed(() =>
    props.items.filter((i) => kind.value === 'shelf' || !withoutBarcode.value.includes(i)).reduce((sum, i) => sum + (quantities.value[i.key] ?? 0), 0)
);
const page = computed(() => labelPage(props.items, quantities.value, kind.value, size.value, svgs.value));

watch(visible, async (open) => {
    if (!open) return;
    error.value = '';
    quantities.value = Object.fromEntries(props.items.map((i) => [i.key, 1]));
    svgs.value = {};
    const drawn: Record<string, string> = {};
    for (const item of props.items) {
        if (!item.barcode || drawn[item.barcode.value]) continue;
        const type = barcodeSymbologies.find((s) => s.value === item.barcode!.symbology)?.api ?? 'Code128';
        try {
            // Short bars: a label runs out of height first, and a squat symbol keeps its bars wide enough to scan.
            const { data } = await api.get<string>('/barcodes/render', { params: { type, value: item.barcode.value, height: 40 }, responseType: 'text' });
            drawn[item.barcode.value] = data.slice(data.indexOf('<svg'));
        } catch (e) {
            error.value = `${item.name}: ${apiErrorMessage(e, 'Barkod çizilemedi.')}`;
        }
    }
    svgs.value = drawn;
});

function print() {
    preview.value?.contentWindow?.focus();
    preview.value?.contentWindow?.print();
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Etiket yazdır" modal style="width: 52rem">
        <div class="flex flex-col gap-4">
            <div class="flex flex-wrap gap-3">
                <SelectButton v-model="kind" :options="kinds" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Etiket türü" />
                <Select v-model="sizeValue" :options="labelSizes" optionLabel="label" optionValue="value" class="flex-1 min-w-64" aria-label="Etiket boyutu" />
            </div>

            <div class="flex flex-col gap-2 max-h-48 overflow-auto">
                <div v-for="item in items" :key="item.key" class="flex items-center gap-3">
                    <div class="flex-1">
                        <div>{{ item.name }}</div>
                        <small class="text-muted-color">{{ item.sku }} · {{ item.barcode?.value ?? 'barkodu yok' }}</small>
                    </div>
                    <InputNumber v-model="quantities[item.key]" :min="0" :max="500" showButtons :inputStyle="{ width: '5rem' }" :aria-label="`${item.name} etiket adedi`" />
                </div>
            </div>

            <Message v-if="error" severity="error">{{ error }}</Message>
            <Message v-if="kind === 'barcode' && withoutBarcode.length" severity="warn">{{ withoutBarcode.length }} ürünün barkodu yok, etiketi basılmayacak.</Message>

            <small v-if="noRoomForCode" class="text-muted-color">Bu boyuttaki raf etiketine okunabilir bir barkod sığmadığı için barkod basılmaz.</small>

            <iframe ref="preview" :srcdoc="page" title="Etiket önizlemesi" class="w-full h-80 border border-surface rounded" />
            <small class="text-muted-color">Yazdırma penceresinde ölçeği %100, kenar boşluğunu “Yok” seçin.</small>
        </div>
        <template #footer>
            <Button label="Kapat" text @click="visible = false" />
            <Button :label="`${total} etiket yazdır`" icon="pi pi-print" :disabled="!total" @click="print" />
        </template>
    </Dialog>
</template>
