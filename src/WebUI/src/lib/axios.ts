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
    if (auth.tenantToken) {
        config.headers.Authorization = `Bearer ${auth.tenantToken}`;
    } else if (auth.userToken) {
        config.headers.Authorization = `Bearer ${auth.userToken}`;
    }
    return config;
});

api.interceptors.response.use(
    (response) => response,
    async (error) => {
        if (error.response?.status === 401) {
            const auth = useAuthStore();
            auth.logout();
            router.push({ name: 'login' });
        }
        return Promise.reject(error);
    }
);

export default api;
