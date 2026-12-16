<script setup lang="ts">
import { ref } from 'vue';
import AppMenuItem from './AppMenuItem.vue';

const model = ref([
    {
        label: 'Ana Sayfa',
        items: [
            { label: 'Gosterge Paneli', icon: 'pi pi-fw pi-home', to: '/' }
        ]
    },
    {
        label: 'Kartlar',
        items: [
            { label: 'Musteriler', icon: 'pi pi-fw pi-users', to: '/customers' }
        ]
    },
    {
        label: 'Stok',
        items: [
            { label: 'Urunler', icon: 'pi pi-fw pi-box', to: '/inventory/products' },
            { label: 'Stok Hareketleri', icon: 'pi pi-fw pi-arrows-v', to: '/inventory/stock-movements' },
            { label: 'Seri No Takip', icon: 'pi pi-fw pi-barcode', to: '/inventory/serial-inventory' }
        ]
    },
    {
        label: 'Finans',
        items: [
            { label: 'Faturalar', icon: 'pi pi-fw pi-file-edit', to: '/finance/invoices' }
        ]
    },
    {
        label: 'Referans Veriler',
        items: [
            { label: 'Kategoriler', icon: 'pi pi-fw pi-sitemap', to: '/shared/categories' },
            { label: 'Gruplar', icon: 'pi pi-fw pi-th-large', to: '/shared/groups' },
            { label: 'Klasorler', icon: 'pi pi-fw pi-folder', to: '/shared/folders' },
            { label: 'Etiket Gruplari', icon: 'pi pi-fw pi-tags', to: '/shared/tag-groups' }
        ]
    },
    {
        label: 'Ayarlar',
        items: [
            { label: 'Firma Ayarlari', icon: 'pi pi-fw pi-building', to: '/settings/company' },
            { label: 'Banka Hesaplari', icon: 'pi pi-fw pi-credit-card', to: '/settings/bank-accounts' },
            { label: 'Belge Serileri', icon: 'pi pi-fw pi-file', to: '/settings/document-series' },
            {
                label: 'Yonetim',
                icon: 'pi pi-fw pi-shield',
                items: [
                    { label: 'Kullanicilar', icon: 'pi pi-fw pi-user', to: '/settings/users' },
                    { label: 'Roller', icon: 'pi pi-fw pi-lock', to: '/settings/roles' }
                ]
            }
        ]
    }
]);
</script>

<template>
    <ul class="layout-menu">
        <template v-for="(item, i) in model" :key="item">
            <app-menu-item v-if="!item.separator" :item="item" :index="i"></app-menu-item>
            <li v-if="item.separator" class="menu-separator"></li>
        </template>
    </ul>
</template>

<style lang="scss" scoped></style>
