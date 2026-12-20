import { createRouter, createWebHistory } from 'vue-router';
import AppLayout from '@/layout/AppLayout.vue';
import { useAuthStore } from '@/stores/auth';

const router = createRouter({
    history: createWebHistory(),
    routes: [
        {
            path: '/',
            component: AppLayout,
            meta: { requiresAuth: true },
            children: [
                {
                    path: '/',
                    name: 'dashboard',
                    component: () => import('@/views/Dashboard.vue')
                },
                // Customers
                {
                    path: '/customers',
                    name: 'customers',
                    component: () => import('@/views/erp/customers/CustomerList.vue')
                },
                {
                    path: '/customers/new',
                    name: 'customer-new',
                    component: () => import('@/views/erp/customers/CustomerDetail.vue'),
                    meta: { permission: 'customer.create' }
                },
                {
                    path: '/customers/:id',
                    name: 'customer-detail',
                    component: () => import('@/views/erp/customers/CustomerDetail.vue')
                },
                // Inventory
                {
                    path: '/inventory/products',
                    name: 'products',
                    component: () => import('@/views/erp/inventory/ProductList.vue')
                },
                {
                    path: '/inventory/products/new',
                    name: 'product-new',
                    component: () => import('@/views/erp/inventory/ProductDetail.vue'),
                    meta: { permission: 'product.create' }
                },
                {
                    path: '/inventory/products/:id',
                    name: 'product-detail',
                    component: () => import('@/views/erp/inventory/ProductDetail.vue')
                },
                {
                    path: '/inventory/stock-movements',
                    name: 'stock-movements',
                    component: () => import('@/views/erp/inventory/StockMovementList.vue')
                },
                {
                    path: '/inventory/serial-inventory',
                    name: 'serial-inventory',
                    component: () => import('@/views/erp/inventory/SerialInventoryList.vue')
                },
                // Finance
                {
                    path: '/finance/invoices',
                    name: 'invoices',
                    component: () => import('@/views/erp/finance/InvoiceList.vue')
                },
                {
                    path: '/finance/invoices/new',
                    name: 'invoice-new',
                    component: () => import('@/views/erp/finance/InvoiceForm.vue')
                },
                {
                    path: '/finance/invoices/:id',
                    name: 'invoice-detail',
                    component: () => import('@/views/erp/finance/InvoiceForm.vue')
                },
                {
                    path: '/finance/despatches',
                    name: 'despatches',
                    component: () => import('@/views/erp/finance/DespatchList.vue')
                },
                {
                    path: '/finance/despatches/new',
                    name: 'despatch-new',
                    component: () => import('@/views/erp/finance/DespatchForm.vue')
                },
                {
                    path: '/finance/despatches/:id',
                    name: 'despatch-detail',
                    component: () => import('@/views/erp/finance/DespatchForm.vue')
                },
                // E-documents
                {
                    path: '/einvoice/submissions',
                    name: 'einvoice-submissions',
                    component: () => import('@/views/erp/einvoice/SubmissionList.vue'),
                    meta: { permission: 'einvoice.read' }
                },
                {
                    path: '/einvoice/inbox',
                    name: 'einvoice-inbox',
                    component: () => import('@/views/erp/einvoice/IncomingInvoiceList.vue'),
                    meta: { permission: 'einvoice.read' }
                },
                {
                    path: '/einvoice/despatch-inbox',
                    name: 'einvoice-despatch-inbox',
                    component: () => import('@/views/erp/einvoice/IncomingDespatchList.vue'),
                    meta: { permission: 'einvoice.read' }
                },
                // Shared / Reference Data
                {
                    path: '/shared/categories',
                    name: 'categories',
                    component: () => import('@/views/erp/shared/CategoriesList.vue')
                },
                {
                    path: '/shared/groups',
                    name: 'groups',
                    component: () => import('@/views/erp/shared/GroupsList.vue')
                },
                {
                    path: '/shared/folders',
                    name: 'folders',
                    component: () => import('@/views/erp/shared/FoldersList.vue')
                },
                {
                    path: '/shared/tag-groups',
                    name: 'tag-groups',
                    component: () => import('@/views/erp/shared/TagGroupsList.vue')
                },
                // Company Settings
                {
                    path: '/settings/company',
                    name: 'company-settings',
                    component: () => import('@/views/erp/settings/CompanySettings.vue')
                },
                {
                    path: '/settings/bank-accounts',
                    name: 'bank-accounts',
                    component: () => import('@/views/erp/settings/BankAccounts.vue')
                },
                {
                    path: '/settings/einvoice',
                    name: 'einvoice-settings',
                    component: () => import('@/views/erp/settings/EInvoiceSettings.vue'),
                    meta: { permission: 'einvoice.settings.manage' }
                },
                {
                    path: '/settings/drivers-vehicles',
                    name: 'drivers-vehicles',
                    component: () => import('@/views/erp/settings/DriversVehicles.vue'),
                    meta: { permission: 'finance.read' }
                },
                {
                    path: '/settings/document-series',
                    name: 'document-series',
                    component: () => import('@/views/erp/settings/DocumentSeries.vue')
                },
                // Identity / Access
                {
                    path: '/settings/users',
                    name: 'users',
                    meta: { permission: 'user.read' },
                    component: () => import('@/views/erp/access/Users.vue')
                },
                {
                    path: '/settings/roles',
                    name: 'roles',
                    meta: { permission: 'role.read' },
                    component: () => import('@/views/erp/access/Roles.vue')
                },
                // Platform administration: the global SuperAdmin only, with or without a tenant open.
                {
                    path: '/admin/tenants',
                    name: 'admin-tenants',
                    component: () => import('@/views/admin/TenantList.vue'),
                    meta: { requiresAuth: false, requiresUserAuth: true, superAdmin: true }
                },
                {
                    path: '/admin/tenants/:id',
                    name: 'admin-tenant-detail',
                    component: () => import('@/views/admin/TenantDetail.vue'),
                    meta: { requiresAuth: false, requiresUserAuth: true, superAdmin: true }
                },
                {
                    path: '/admin/outbox',
                    name: 'admin-outbox',
                    component: () => import('@/views/admin/OutboxMonitor.vue'),
                    meta: { requiresAuth: false, requiresUserAuth: true, superAdmin: true }
                },
                // Pages
                {
                    path: '/pages/notfound',
                    name: 'notfound',
                    component: () => import('@/views/pages/NotFound.vue')
                }
            ]
        },
        // Auth - tenant selection (user logged in but no tenant token yet)
        {
            path: '/select-tenant',
            name: 'select-tenant',
            component: () => import('@/views/auth/SelectTenant.vue'),
            meta: { requiresUserAuth: true }
        },
        {
            path: '/auth/login',
            name: 'login',
            component: () => import('@/views/auth/Login.vue')
        },
        {
            path: '/auth/accept-invitation',
            name: 'accept-invitation',
            component: () => import('@/views/auth/AcceptInvitation.vue')
        },
        {
            path: '/auth/register',
            name: 'register',
            component: () => import('@/views/auth/Register.vue')
        },
        {
            path: '/auth/access',
            name: 'accessDenied',
            component: () => import('@/views/pages/auth/Access.vue')
        },
        {
            path: '/auth/error',
            name: 'error',
            component: () => import('@/views/pages/auth/Error.vue')
        },
        {
            path: '/:pathMatch(.*)*',
            redirect: '/pages/notfound'
        }
    ]
});

router.beforeEach((to) => {
    const auth = useAuthStore();

    if (to.meta.requiresAuth && !auth.isAuthenticated) {
        if (auth.isUserAuthenticated) {
            return { name: 'select-tenant' };
        }
        return { name: 'login' };
    }

    if (to.meta.requiresUserAuth && !auth.isUserAuthenticated) {
        return { name: 'login' };
    }

    // The server refuses these calls anyway; the guard keeps the screens out of reach.
    if (to.meta.superAdmin && !auth.isGlobalSuperAdmin) {
        return { name: 'accessDenied' };
    }

    // Pages that need a permission the user lacks would only show errors.
    if (typeof to.meta.permission === 'string' && to.meta.requiresAuth !== false && auth.isAuthenticated && !auth.hasPermission(to.meta.permission)) {
        return { name: 'accessDenied' };
    }

    // Already authenticated, redirect away from login
    if (to.name === 'login' && auth.isAuthenticated) {
        return { name: 'dashboard' };
    }

    return true;
});

export default router;
