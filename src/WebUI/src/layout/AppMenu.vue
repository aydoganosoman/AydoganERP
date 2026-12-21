<script setup lang="ts">
import { computed } from 'vue';
import { useAuthStore } from '@/stores/auth';
import AppMenuItem from './AppMenuItem.vue';

const auth = useAuthStore();

// An item with a permission shows only to users who hold it; a group left empty is hidden.
// Platform items show only to the global SuperAdmin; tenant items only once a tenant is open.
interface MenuItem {
    label: string;
    icon?: string;
    to?: string;
    permission?: string;
    feature?: string;
    superAdmin?: boolean;
    separator?: boolean;
    items?: MenuItem[];
}

function allowed(item: MenuItem, topLevel: boolean): boolean {
    if (item.superAdmin) return auth.isGlobalSuperAdmin;
    if (topLevel && !auth.isAuthenticated) return false;
    if (item.feature && !auth.hasFeature(item.feature)) return false;
    return !item.permission || auth.hasPermission(item.permission);
}

function visible(items: MenuItem[], topLevel = false): MenuItem[] {
    return items
        .filter((item) => allowed(item, topLevel))
        .map((item) => (item.items ? { ...item, items: visible(item.items) } : item))
        .filter((item) => !item.items || item.items.length > 0);
}

const items: MenuItem[] = [
    {
        label: 'Ana Sayfa',
        items: [
            { label: 'Gösterge Paneli', icon: 'pi pi-fw pi-home', to: '/' }
        ]
    },
    {
        label: 'Kartlar',
        items: [
            { label: 'Müşteriler', icon: 'pi pi-fw pi-users', to: '/customers' }
        ]
    },
    {
        label: 'Stok',
        items: [
            { label: 'Ürünler', icon: 'pi pi-fw pi-box', to: '/inventory/products', feature: 'module.inventory' },
            { label: 'Stok Hareketleri', icon: 'pi pi-fw pi-arrows-v', to: '/inventory/stock-movements', feature: 'module.inventory' },
            { label: 'Seri No Takip', icon: 'pi pi-fw pi-barcode', to: '/inventory/serial-inventory', feature: 'module.inventory.serial_tracking' }
        ]
    },
    {
        label: 'Finans',
        items: [
            { label: 'Faturalar', icon: 'pi pi-fw pi-file-edit', to: '/finance/invoices', feature: 'module.finance' },
            { label: 'İrsaliyeler', icon: 'pi pi-fw pi-truck', to: '/finance/despatches', feature: 'module.finance' }
        ]
    },
    {
        label: 'E-Belge',
        items: [
            { label: 'Gönderimler', icon: 'pi pi-fw pi-send', to: '/einvoice/submissions', permission: 'einvoice.read', feature: 'module.einvoice' },
            { label: 'Gelen Faturalar', icon: 'pi pi-fw pi-inbox', to: '/einvoice/inbox', permission: 'einvoice.read', feature: 'module.einvoice' },
            { label: 'Gelen İrsaliyeler', icon: 'pi pi-fw pi-truck', to: '/einvoice/despatch-inbox', permission: 'einvoice.read', feature: 'module.einvoice' }
        ]
    },
    {
        label: 'Referans Veriler',
        items: [
            { label: 'Kategoriler', icon: 'pi pi-fw pi-sitemap', to: '/shared/categories' },
            { label: 'Gruplar', icon: 'pi pi-fw pi-th-large', to: '/shared/groups' },
            { label: 'Klasörler', icon: 'pi pi-fw pi-folder', to: '/shared/folders' },
            { label: 'Etiket Grupları', icon: 'pi pi-fw pi-tags', to: '/shared/tag-groups' }
        ]
    },
    {
        label: 'Ayarlar',
        items: [
            { label: 'Firma Ayarları', icon: 'pi pi-fw pi-building', to: '/settings/company' },
            { label: 'Banka Hesapları', icon: 'pi pi-fw pi-credit-card', to: '/settings/bank-accounts' },
            { label: 'Belge Serileri', icon: 'pi pi-fw pi-file', to: '/settings/document-series' },
            { label: 'Şoför ve Araçlar', icon: 'pi pi-fw pi-truck', to: '/settings/drivers-vehicles', permission: 'finance.read', feature: 'module.finance' },
            { label: 'E-Fatura Hesabı', icon: 'pi pi-fw pi-key', to: '/settings/einvoice', permission: 'einvoice.settings.manage', feature: 'module.einvoice' },
            { label: 'Kullanıcılar', icon: 'pi pi-fw pi-user', to: '/settings/users', permission: 'user.read' },
            { label: 'Roller', icon: 'pi pi-fw pi-lock', to: '/settings/roles', permission: 'role.read' }
        ]
    }
];

const platformItems: MenuItem[] = [
    {
        label: 'Yönetim',
        superAdmin: true,
        items: [
            { label: 'Kiracılar', icon: 'pi pi-fw pi-globe', to: '/admin/tenants', superAdmin: true },
            { label: 'Outbox / Dead-Letter', icon: 'pi pi-fw pi-envelope', to: '/admin/outbox', superAdmin: true }
        ]
    }
];

const model = computed(() => visible([...items, ...platformItems], true));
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
