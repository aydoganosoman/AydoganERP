import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import { useAuthStore } from '@/stores/auth';
import { tenantApi, tenantErrorMessage } from '@/lib/tenants';

interface TenantRef {
    id: string;
    name: string;
    isActive: boolean;
}

/** Suspend, reactivate and enter: the actions the tenant list and detail screens share. */
export function useTenantActions(onChanged: () => void | Promise<void>) {
    const confirm = useConfirm();
    const toast = useToast();
    const router = useRouter();
    const auth = useAuthStore();
    const busy = ref<string | null>(null);

    async function run(tenant: TenantRef, action: () => Promise<unknown>, success: string) {
        busy.value = tenant.id;
        try {
            await action();
            toast.add({ severity: 'success', summary: success, life: 3000 });
            await onChanged();
        } catch (error) {
            toast.add({ severity: 'error', summary: 'İşlem tamamlanamadı', detail: tenantErrorMessage(error), life: 6000 });
        } finally {
            busy.value = null;
        }
    }

    function toggleActive(tenant: TenantRef) {
        if (!tenant.isActive) {
            return run(tenant, () => tenantApi.reactivate(tenant.id), `${tenant.name} yeniden etkinleştirildi.`);
        }

        confirm.require({
            header: 'Kiracıyı askıya al',
            message: `${tenant.name} askıya alınsın mı? Kullanıcıları, açık oturumları da dahil olmak üzere erişimlerini hemen kaybeder. Siz kiracıya girmeye devam edebilirsiniz.`,
            icon: 'pi pi-exclamation-triangle',
            rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
            acceptProps: { label: 'Askıya al', severity: 'danger' },
            accept: () => run(tenant, () => tenantApi.suspend(tenant.id), `${tenant.name} askıya alındı.`)
        });
    }

    /** Opens the tenant with full rights; the SuperAdmin needs no membership. */
    async function enter(tenant: TenantRef) {
        busy.value = tenant.id;
        try {
            await auth.exchangeToken(tenant.id);
            toast.add({ severity: 'info', summary: `${tenant.name} kiracısına girildi.`, life: 3000 });
            await router.push({ name: 'dashboard' });
        } catch (error) {
            toast.add({ severity: 'error', summary: 'Kiracıya girilemedi', detail: tenantErrorMessage(error), life: 6000 });
        } finally {
            busy.value = null;
        }
    }

    return { busy, toggleActive, enter };
}
