<script setup>
import { useLayout } from '@/layout/composables/layout';
import { useAuthStore } from '@/stores/auth';
import { computed } from 'vue';
import AppFooter from './AppFooter.vue';
import AppSidebar from './AppSidebar.vue';
import AppTopbar from './AppTopbar.vue';

const { layoutConfig, layoutState, hideMobileMenu } = useLayout();
const auth = useAuthStore();

const licenseBanner = computed(() => {
    if (!auth.isAuthenticated) return null;
    const status = auth.licenseStatus;
    const days = auth.licenseRemainingDays;
    if (status === 'GracePeriod') {
        const suffix = days != null && days > 0 ? ` Ek sürenizin bitmesine ${days} gün kaldı.` : ' Ek süreniz dolmak üzere.';
        return { severity: 'error', text: `Lisans süreniz dolmuştur.${suffix} Kesinti yaşamamak için lütfen yenileme yapın.` };
    }
    if (status === 'Trial' && days != null && days <= 7) {
        return { severity: 'warn', text: `Deneme sürenizin bitmesine ${Math.max(days, 0)} gün kaldı.` };
    }
    if (status === 'Active' && days != null && days <= 14) {
        return { severity: 'warn', text: `Lisans sürenizin bitmesine ${Math.max(days, 0)} gün kaldı.` };
    }
    return null;
});

const containerClass = computed(() => {
    return {
        'layout-overlay': layoutConfig.menuMode === 'overlay',
        'layout-static': layoutConfig.menuMode === 'static',
        'layout-overlay-active': layoutState.overlayMenuActive,
        'layout-mobile-active': layoutState.mobileMenuActive,
        'layout-static-inactive': layoutState.staticMenuInactive
    };
});
</script>

<template>
    <div class="layout-wrapper" :class="containerClass">
        <AppTopbar />
        <AppSidebar />
        <div class="layout-main-container">
            <div class="layout-main">
                <Message v-if="licenseBanner" :severity="licenseBanner.severity" class="mb-4" closable>
                    {{ licenseBanner.text }}
                </Message>
                <router-view />
            </div>
            <AppFooter />
        </div>
        <div class="layout-mask animate-fadein" @click="hideMobileMenu" />
    </div>
    <Toast />
    <ConfirmDialog />
</template>
