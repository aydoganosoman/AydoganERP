import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import api from '@/lib/axios';

export interface TenantMembership {
    tenantId: string;
    tenantName: string;
    subdomain: string;
    /** False while the tenant is suspended; its users cannot enter it. */
    isActive: boolean;
}

export interface CompanyInfo {
    id: string;
    name: string;
    isDefault: boolean;
}

export interface AuthUser {
    userId: string;
    email: string;
    isGlobalSuperAdmin: boolean;
}

export const useAuthStore = defineStore('auth', () => {
    const userToken = ref<string | null>(localStorage.getItem('userToken'));
    const tenantToken = ref<string | null>(localStorage.getItem('tenantToken'));
    const user = ref<AuthUser | null>(JSON.parse(localStorage.getItem('user') || 'null'));
    const tenantMemberships = ref<TenantMembership[]>(JSON.parse(localStorage.getItem('tenantMemberships') || '[]'));
    const currentTenantId = ref<string | null>(localStorage.getItem('currentTenantId'));
    const currentTenantName = ref<string | null>(localStorage.getItem('currentTenantName'));
    const currentCompanyId = ref<string | null>(localStorage.getItem('currentCompanyId'));
    const currentCompanyName = ref<string | null>(localStorage.getItem('currentCompanyName'));
    const companies = ref<CompanyInfo[]>(JSON.parse(localStorage.getItem('companies') || '[]'));
    const permissions = ref<string[]>(JSON.parse(localStorage.getItem('permissions') || '[]'));
    const roles = ref<string[]>(JSON.parse(localStorage.getItem('roles') || '[]'));

    const isAuthenticated = computed(() => !!tenantToken.value);
    const isUserAuthenticated = computed(() => !!userToken.value);
    const isGlobalSuperAdmin = computed(() => isUserAuthenticated.value && !!user.value?.isGlobalSuperAdmin);

    async function login(email: string, password: string) {
        const { data } = await api.post('/identity/login', { email, password });
        userToken.value = data.userToken;
        user.value = { userId: data.userId, email: data.email, isGlobalSuperAdmin: data.isGlobalSuperAdmin };
        tenantMemberships.value = data.tenantMemberships;

        localStorage.setItem('userToken', data.userToken);
        localStorage.setItem('user', JSON.stringify(user.value));
        localStorage.setItem('tenantMemberships', JSON.stringify(data.tenantMemberships));

        return data;
    }

    async function exchangeToken(tenantId: string, companyId?: string) {
        // Always exchange the user token: a tenant token belongs to the tenant being left.
        const headers = userToken.value ? { Authorization: `Bearer ${userToken.value}` } : undefined;
        const { data } = await api.post('/identity/token', { tenantId, companyId }, { headers });
        tenantToken.value = data.accessToken;
        currentTenantId.value = data.tenantId;
        currentTenantName.value = data.tenantName;
        currentCompanyId.value = data.companyId;
        currentCompanyName.value = data.companyName;
        companies.value = data.companies;
        permissions.value = data.permissions;
        roles.value = data.roles;

        localStorage.setItem('tenantToken', data.accessToken);
        localStorage.setItem('currentTenantId', data.tenantId);
        localStorage.setItem('currentTenantName', data.tenantName);
        localStorage.setItem('currentCompanyId', data.companyId);
        localStorage.setItem('currentCompanyName', data.companyName);
        localStorage.setItem('companies', JSON.stringify(data.companies));
        localStorage.setItem('permissions', JSON.stringify(data.permissions));
        localStorage.setItem('roles', JSON.stringify(data.roles));

        return data;
    }

    /** Reloads the memberships, so a tenant granted since login can be chosen without signing in again. */
    async function refreshMemberships() {
        if (!userToken.value) return;
        const { data } = await api.get<TenantMembership[]>('/identity/memberships', { headers: { Authorization: `Bearer ${userToken.value}` } });
        tenantMemberships.value = data;
        localStorage.setItem('tenantMemberships', JSON.stringify(data));
    }

    function hasPermission(permission: string): boolean {
        return permissions.value.includes(permission);
    }

    /** Drops the tenant session and keeps the user signed in, e.g. when the tenant was suspended. */
    function leaveTenant() {
        tenantToken.value = null;
        currentTenantId.value = null;
        currentTenantName.value = null;
        currentCompanyId.value = null;
        currentCompanyName.value = null;
        companies.value = [];
        permissions.value = [];
        roles.value = [];

        for (const key of ['tenantToken', 'currentTenantId', 'currentTenantName', 'currentCompanyId', 'currentCompanyName', 'companies', 'permissions', 'roles']) {
            localStorage.removeItem(key);
        }
    }

    function logout() {
        userToken.value = null;
        tenantToken.value = null;
        user.value = null;
        tenantMemberships.value = [];
        currentTenantId.value = null;
        currentTenantName.value = null;
        currentCompanyId.value = null;
        currentCompanyName.value = null;
        companies.value = [];
        permissions.value = [];
        roles.value = [];

        localStorage.removeItem('userToken');
        localStorage.removeItem('tenantToken');
        localStorage.removeItem('user');
        localStorage.removeItem('tenantMemberships');
        localStorage.removeItem('currentTenantId');
        localStorage.removeItem('currentTenantName');
        localStorage.removeItem('currentCompanyId');
        localStorage.removeItem('currentCompanyName');
        localStorage.removeItem('companies');
        localStorage.removeItem('permissions');
        localStorage.removeItem('roles');
    }

    return {
        userToken,
        tenantToken,
        user,
        tenantMemberships,
        currentTenantId,
        currentTenantName,
        currentCompanyId,
        currentCompanyName,
        companies,
        permissions,
        roles,
        isAuthenticated,
        isUserAuthenticated,
        isGlobalSuperAdmin,
        login,
        exchangeToken,
        refreshMemberships,
        hasPermission,
        leaveTenant,
        logout
    };
});
