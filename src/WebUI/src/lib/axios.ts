import axios from 'axios';
import { useAuthStore } from '@/stores/auth';
import router from '@/router';

const api = axios.create({
    baseURL: '/api',
    headers: {
        'Content-Type': 'application/json'
    }
});

api.interceptors.request.use((config) => {
    const auth = useAuthStore();
    if (config.headers.Authorization) {
        // The caller chose the token, e.g. the user token for switching tenants.
    } else if (auth.tenantToken) {
        config.headers.Authorization = `Bearer ${auth.tenantToken}`;
    } else if (auth.userToken) {
        config.headers.Authorization = `Bearer ${auth.userToken}`;
    }
    return config;
});

api.interceptors.response.use(
    (response) => response,
    async (error) => {
        const auth = useAuthStore();
        if (error.response?.status === 401) {
            auth.logout();
            router.push({ name: 'login' });
        } else if (error.response?.status === 403 && auth.tenantToken && isTenantAccessBlocked(error.response.data)) {
            // The tenant was suspended or its license expired while this session was open.
            const blockedId = auth.currentTenantId;
            const expired = error.response.data?.code === 'tenant_license_expired';
            auth.leaveTenant();
            auth.tenantMemberships = auth.tenantMemberships.map((m) => (m.tenantId === blockedId ? { ...m, isActive: false } : m));
            localStorage.setItem('tenantMemberships', JSON.stringify(auth.tenantMemberships));
            router.push({ name: 'select-tenant', query: expired ? { expired: '1' } : { suspended: '1' } });
        }
        return Promise.reject(error);
    }
);

/** The server marks the refusal of a suspended or expired tenant with these codes. */
export function isTenantSuspended(data: any): boolean {
    return data?.code === 'tenant_suspended';
}

export function isTenantAccessBlocked(data: any): boolean {
    return data?.code === 'tenant_suspended' || data?.code === 'tenant_license_expired';
}

export default api;
