import axios from 'axios';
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
    const refreshToken = ref<string | null>(localStorage.getItem('refreshToken'));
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
    const features = ref<string[]>(JSON.parse(localStorage.getItem('features') || '[]'));
    const hasFeaturesPayload = ref<boolean>(localStorage.getItem('features') !== null);
    const licenseStatus = ref<string | null>(localStorage.getItem('licenseStatus'));
    const licenseRemainingDays = ref<number | null>(
        localStorage.getItem('licenseRemainingDays') !== null ? Number(localStorage.getItem('licenseRemainingDays')) : null
    );

    let inFlightRefresh: Promise<boolean> | null = null;

    const isAuthenticated = computed(() => !!tenantToken.value);
    const isUserAuthenticated = computed(() => !!userToken.value);
    const isGlobalSuperAdmin = computed(() => isUserAuthenticated.value && !!user.value?.isGlobalSuperAdmin);

    function applyTenantAccess(data: any) {
        tenantToken.value = data.accessToken;
        currentTenantId.value = data.tenantId;
        currentTenantName.value = data.tenantName;
        currentCompanyId.value = data.companyId;
        currentCompanyName.value = data.companyName;
        companies.value = data.companies;
        permissions.value = data.permissions;
        roles.value = data.roles;
        features.value = data.features ?? [];
        hasFeaturesPayload.value = Array.isArray(data.features);
        licenseStatus.value = data.licenseStatus ?? null;
        licenseRemainingDays.value = data.remainingDays ?? null;

        localStorage.setItem('tenantToken', data.accessToken);
        localStorage.setItem('currentTenantId', data.tenantId);
        localStorage.setItem('currentTenantName', data.tenantName);
        localStorage.setItem('currentCompanyId', data.companyId);
        localStorage.setItem('currentCompanyName', data.companyName);
        localStorage.setItem('companies', JSON.stringify(data.companies));
        localStorage.setItem('permissions', JSON.stringify(data.permissions));
        localStorage.setItem('roles', JSON.stringify(data.roles));
        if (Array.isArray(data.features)) localStorage.setItem('features', JSON.stringify(data.features));
        else localStorage.removeItem('features');
        if (data.licenseStatus) localStorage.setItem('licenseStatus', data.licenseStatus);
        else localStorage.removeItem('licenseStatus');
        if (data.remainingDays !== null && data.remainingDays !== undefined)
            localStorage.setItem('licenseRemainingDays', String(data.remainingDays));
        else localStorage.removeItem('licenseRemainingDays');
    }

    async function login(email: string, password: string) {
        const { data } = await api.post('/identity/login', { email, password });
        userToken.value = data.userToken;
        refreshToken.value = data.refreshToken ?? null;
        user.value = { userId: data.userId, email: data.email, isGlobalSuperAdmin: data.isGlobalSuperAdmin };
        tenantMemberships.value = data.tenantMemberships;

        localStorage.setItem('userToken', data.userToken);
        if (data.refreshToken) localStorage.setItem('refreshToken', data.refreshToken);
        else localStorage.removeItem('refreshToken');
        localStorage.setItem('user', JSON.stringify(user.value));
        localStorage.setItem('tenantMemberships', JSON.stringify(data.tenantMemberships));

        return data;
    }

    async function exchangeToken(tenantId: string, companyId?: string) {
        // Always exchange the user token: a tenant token belongs to the tenant being left.
        const headers = userToken.value ? { Authorization: `Bearer ${userToken.value}` } : undefined;
        const { data } = await api.post('/identity/token', { tenantId, companyId }, { headers });
        applyTenantAccess(data);
        return data;
    }

    /** Deduplicated refresh using raw axios so it bypasses the 401 interceptor. */
    async function refreshSession(): Promise<boolean> {
        if (!refreshToken.value) return false;
        if (inFlightRefresh) return inFlightRefresh;

        const hadTenantId = currentTenantId.value;
        const hadCompanyId = currentCompanyId.value;
        const tokenToUse = refreshToken.value;

        inFlightRefresh = axios
            .post('/api/identity/refresh', {
                refreshToken: tokenToUse,
                tenantId: hadTenantId || undefined,
                companyId: hadCompanyId || undefined
            })
            .then(({ data }) => {
                userToken.value = data.userToken;
                refreshToken.value = data.refreshToken ?? null;
                user.value = { userId: data.userId, email: data.email, isGlobalSuperAdmin: data.isGlobalSuperAdmin };
                tenantMemberships.value = data.tenantMemberships ?? [];

                localStorage.setItem('userToken', data.userToken);
                if (data.refreshToken) localStorage.setItem('refreshToken', data.refreshToken);
                else localStorage.removeItem('refreshToken');
                localStorage.setItem('user', JSON.stringify(user.value));
                localStorage.setItem('tenantMemberships', JSON.stringify(tenantMemberships.value));

                if (data.tenantAccess) {
                    applyTenantAccess(data.tenantAccess);
                } else if (
                    hadTenantId &&
                    (data.tenantDenialCode === 'tenant_suspended' || data.tenantDenialCode === 'tenant_license_expired')
                ) {
                    leaveTenant();
                    const err: any = new Error(data.tenantDenialMessage || 'Tenant access blocked');
                    err.code = data.tenantDenialCode;
                    err.tenantBlocked = true;
                    throw err;
                } else if (hadTenantId && data.tenantDenialCode === 'tenant_access_revoked') {
                    leaveTenant();
                    const err: any = new Error(data.tenantDenialMessage || 'Tenant access revoked');
                    err.code = data.tenantDenialCode;
                    err.tenantBlocked = true;
                    throw err;
                }

                return true;
            })
            .finally(() => {
                inFlightRefresh = null;
            });

        return inFlightRefresh;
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

    function hasFeature(featureKey: string): boolean {
        if (isGlobalSuperAdmin.value) return true;
        if (!hasFeaturesPayload.value) return true;
        return features.value.includes(featureKey);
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
        features.value = [];
        hasFeaturesPayload.value = false;
        licenseStatus.value = null;
        licenseRemainingDays.value = null;

        for (const key of [
            'tenantToken',
            'currentTenantId',
            'currentTenantName',
            'currentCompanyId',
            'currentCompanyName',
            'companies',
            'permissions',
            'roles',
            'features',
            'licenseStatus',
            'licenseRemainingDays'
        ]) {
            localStorage.removeItem(key);
        }
    }

    function logout() {
        const currentRefresh = refreshToken.value;

        userToken.value = null;
        refreshToken.value = null;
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
        features.value = [];
        hasFeaturesPayload.value = false;
        licenseStatus.value = null;
        licenseRemainingDays.value = null;

        localStorage.removeItem('userToken');
        localStorage.removeItem('refreshToken');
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
        localStorage.removeItem('features');
        localStorage.removeItem('licenseStatus');
        localStorage.removeItem('licenseRemainingDays');

        if (currentRefresh) {
            axios.post('/api/identity/logout', { refreshToken: currentRefresh }).catch(() => undefined);
        }
    }

    return {
        userToken,
        refreshToken,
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
        features,
        licenseStatus,
        licenseRemainingDays,
        isAuthenticated,
        isUserAuthenticated,
        isGlobalSuperAdmin,
        login,
        exchangeToken,
        refreshSession,
        refreshMemberships,
        hasPermission,
        hasFeature,
        leaveTenant,
        logout
    };
});
