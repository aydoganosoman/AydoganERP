import { createI18n } from 'vue-i18n';

const messages = {
    tr: {
        common: {
            save: 'Kaydet',
            cancel: 'İptal',
            delete: 'Sil',
            edit: 'Düzenle',
            add: 'Ekle',
            search: 'Ara',
            loading: 'Yükleniyor...',
            noData: 'Veri bulunamadı',
            confirm: 'Onayla',
            yes: 'Evet',
            no: 'Hayır',
            success: 'Başarılı',
            error: 'Hata',
            warning: 'Uyarı'
        },
        auth: {
            login: 'Giriş Yap',
            logout: 'Çıkış Yap',
            email: 'E-posta',
            password: 'Şifre',
            loginTitle: 'AydoganERP\'e Hoş Geldiniz',
            loginSubtitle: 'Devam etmek için giriş yapın',
            selectTenant: 'Firma Seçin',
            selectCompany: 'Şirket Seçin'
        },
        menu: {
            dashboard: 'Gösterge Paneli',
            customers: 'Müşteriler',
            inventory: 'Stok',
            products: 'Ürünler',
            finance: 'Finans',
            invoices: 'Faturalar',
            settings: 'Ayarlar',
            company: 'Firma Ayarları',
            users: 'Kullanıcılar',
            roles: 'Roller',
            bankAccounts: 'Banka Hesapları',
            documentSeries: 'Belge Serileri'
        }
    },
    en: {
        common: {
            save: 'Save',
            cancel: 'Cancel',
            delete: 'Delete',
            edit: 'Edit',
            add: 'Add',
            search: 'Search',
            loading: 'Loading...',
            noData: 'No data found',
            confirm: 'Confirm',
            yes: 'Yes',
            no: 'No',
            success: 'Success',
            error: 'Error',
            warning: 'Warning'
        },
        auth: {
            login: 'Login',
            logout: 'Logout',
            email: 'Email',
            password: 'Password',
            loginTitle: 'Welcome to AydoganERP',
            loginSubtitle: 'Sign in to continue',
            selectTenant: 'Select Organization',
            selectCompany: 'Select Company'
        },
        menu: {
            dashboard: 'Dashboard',
            customers: 'Customers',
            inventory: 'Inventory',
            products: 'Products',
            finance: 'Finance',
            invoices: 'Invoices',
            settings: 'Settings',
            company: 'Company Settings',
            users: 'Users',
            roles: 'Roles',
            bankAccounts: 'Bank Accounts',
            documentSeries: 'Document Series'
        }
    }
};

export default createI18n({
    legacy: false,
    locale: 'tr',
    fallbackLocale: 'en',
    messages
});
