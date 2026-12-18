<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';
import { groupedTags, selectableCategories, selectableFolders, type ClassificationOptions } from '@/lib/classification';

// "Sınıflandır": sets the category and folder of the selected documents and adds or removes tags.
const props = defineProps<{ ids: string[]; options: ClassificationOptions; url: string; noun: string }>();
const visible = defineModel<boolean>('visible', { default: false });
const emit = defineEmits<{ done: [] }>();
const toast = useToast();

type Mode = 'keep' | 'set' | 'clear';
const modes = [
    { label: 'Değiştirme', value: 'keep' },
    { label: 'Ata', value: 'set' },
    { label: 'Temizle', value: 'clear' }
];

const categoryMode = ref<Mode>('keep');
const categoryId = ref<string | null>(null);
const folderMode = ref<Mode>('keep');
const folderId = ref<string | null>(null);
const addTagIds = ref<string[]>([]);
const removeTagIds = ref<string[]>([]);
const saving = ref(false);

watch(visible, (open) => {
    if (!open) return;
    categoryMode.value = 'keep';
    categoryId.value = null;
    folderMode.value = 'keep';
    folderId.value = null;
    addTagIds.value = [];
    removeTagIds.value = [];
});

const categories = computed(() => selectableCategories(props.options));
const folders = computed(() => selectableFolders(props.options));
const tags = computed(() => groupedTags(props.options));
const allTags = computed(() => groupedTags(props.options, props.options.tags.map((t) => t.id)));

const tooMany = computed(() => props.ids.length > 200);
const canSave = computed(
    () =>
        !tooMany.value &&
        ((categoryMode.value === 'set' && !!categoryId.value) ||
            categoryMode.value === 'clear' ||
            (folderMode.value === 'set' && !!folderId.value) ||
            folderMode.value === 'clear' ||
            addTagIds.value.length > 0 ||
            removeTagIds.value.length > 0)
);

async function save() {
    saving.value = true;
    try {
        const { data } = await api.post<{ updated: number; notFound: number }>(props.url, {
            ids: props.ids,
            setCategory: categoryMode.value !== 'keep',
            categoryId: categoryMode.value === 'set' ? categoryId.value : null,
            setFolder: folderMode.value !== 'keep',
            folderId: folderMode.value === 'set' ? folderId.value : null,
            addTagIds: addTagIds.value,
            removeTagIds: removeTagIds.value
        });
        toast.add({
            severity: data.notFound ? 'warn' : 'success',
            summary: `${data.updated} ${props.noun} sınıflandırıldı`,
            detail: data.notFound ? `${data.notFound} kayıt bulunamadı.` : undefined,
            life: 4000
        });
        visible.value = false;
        emit('done');
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Sınıflandırılamadı', detail: errorMessage(error), life: 6000 });
    } finally {
        saving.value = false;
    }
}
</script>

<template>
    <Dialog v-model:visible="visible" header="Sınıflandır" modal class="w-full max-w-lg">
        <div class="flex flex-col gap-4">
            <span class="text-muted-color">{{ ids.length }} {{ noun }} seçili.</span>
            <Message v-if="tooMany" severity="warn">Bir seferde en fazla 200 kayıt sınıflandırılabilir.</Message>
            <div class="flex flex-col gap-2">
                <span class="font-semibold">Kategori</span>
                <SelectButton v-model="categoryMode" :options="modes" optionLabel="label" optionValue="value" :allowEmpty="false" />
                <Select v-if="categoryMode === 'set'" v-model="categoryId" :options="categories" optionLabel="label" optionValue="value" placeholder="Kategori seçin"
                    filter fluid aria-label="Kategori" />
            </div>
            <div class="flex flex-col gap-2">
                <span class="font-semibold">Klasör</span>
                <SelectButton v-model="folderMode" :options="modes" optionLabel="label" optionValue="value" :allowEmpty="false" />
                <Select v-if="folderMode === 'set'" v-model="folderId" :options="folders" optionLabel="label" optionValue="value" placeholder="Klasör seçin"
                    filter fluid aria-label="Klasör" />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="bulk-add-tags">Etiket ekle</label>
                <MultiSelect inputId="bulk-add-tags" v-model="addTagIds" :options="tags" optionLabel="label" optionValue="value" optionGroupLabel="label"
                    optionGroupChildren="items" display="chip" placeholder="Eklenecek etiketler" filter fluid />
            </div>
            <div class="flex flex-col gap-1">
                <label class="font-semibold" for="bulk-remove-tags">Etiket çıkar</label>
                <MultiSelect inputId="bulk-remove-tags" v-model="removeTagIds" :options="allTags" optionLabel="label" optionValue="value"
                    optionGroupLabel="label" optionGroupChildren="items" display="chip" placeholder="Çıkarılacak etiketler" filter fluid />
            </div>
        </div>
        <template #footer>
            <Button label="Vazgeç" text severity="secondary" @click="visible = false" />
            <Button label="Uygula" icon="pi pi-check" :disabled="!canSave" :loading="saving" @click="save" />
        </template>
    </Dialog>
</template>
