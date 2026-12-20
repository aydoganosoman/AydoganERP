import { ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';

interface StockDocument {
    status: 'Pending' | 'Posted' | 'SettingOff' | 'Cancelled' | 'CoveredByDespatches';
    warnings: string[];
    enabled: boolean;
    incomplete: boolean;
}

export const STOCK_PENDING_MESSAGE =
    'Belge kesildi ama stok hareketi henüz oluşmadı. Bağlantı sorunu olabilir; gecikme birkaç dakikayı aşarsa sistem yöneticinize bildirin.';

/**
 * What an issued document did to stock. The inventory module acts on it a moment after the document is issued,
 * so the answer is asked for separately.
 */
export function useDocumentStock(sourceType: 'Invoice' | 'Despatch') {
    const toast = useToast();
    const completingStock = ref(false);
    /** The issued document whose stock is still waiting to be processed, if the one last asked about is. */
    const stockPendingFor = ref<string | null>(null);
    /** Whether some goods of the document last asked about have not moved, so completing has something to do. */
    const stockIncomplete = ref(false);

    const fetchStock = async (id: string) => (await api.get<StockDocument>(`/stock-documents/${sourceType}/${id}`)).data;

    async function checkStock(id: string) {
        stockPendingFor.value = null;
        stockIncomplete.value = false;
        try {
            const data = await fetchStock(id);
            stockIncomplete.value = data.incomplete;
            if (data.status === 'Pending' && data.enabled) stockPendingFor.value = id;
        } catch {
            // A user who may not read stock gets no warning.
        }
    }

    function showStockWarnings(warnings: string[]) {
        if (!warnings.length) return;
        toast.add({ severity: 'warn', summary: 'Stok uyarısı', detail: warnings.join('  ·  '), life: 12000 });
    }

    // Shows shortages and units the product card lacks, once the inventory module has handled the document.
    async function followStock(id: string) {
        stockPendingFor.value = null;
        for (let attempt = 0; attempt < 15; attempt++) {
            await new Promise((resolve) => setTimeout(resolve, 700));
            try {
                const data = await fetchStock(id);
                if (data.status !== 'Pending') {
                    stockIncomplete.value = data.incomplete;
                    showStockWarnings(data.warnings);
                    return;
                }
            } catch {
                return; // The document is issued; a user who may not read stock just gets no warnings.
            }
        }
        stockPendingFor.value = id;
        stockIncomplete.value = true;
        toast.add({ severity: 'warn', summary: 'Stok henüz güncellenmedi', detail: STOCK_PENDING_MESSAGE, life: 12000 });
    }

    // Posts the stock of an issued document that has none yet, or only some of its products (e.g. after a unit was added to a card).
    async function completeStock(id: string) {
        completingStock.value = true;
        try {
            const { data } = await api.post<StockDocument>(`/stock-documents/${sourceType}/${id}/apply`);
            stockIncomplete.value = data.incomplete;
            if (!data.enabled) {
                toast.add({ severity: 'info', summary: 'Stok hareketi oluşmadı', detail: 'Firma ayarlarında "Belgeler stoğu etkilesin" kapalı.', life: 8000 });
            } else if (data.status === 'Pending') {
                stockPendingFor.value = id;
                toast.add({ severity: 'warn', summary: 'Stok henüz güncellenmedi', detail: STOCK_PENDING_MESSAGE, life: 12000 });
            } else if (data.status === 'CoveredByDespatches') {
                stockPendingFor.value = null;
                toast.add({ severity: 'info', summary: 'Stok irsaliyelerle hareket etti', detail: 'Bu faturanın stok hareketi, faturalanan irsaliyelerde oluştu.', life: 8000 });
            } else if (data.warnings.length) {
                stockPendingFor.value = null;
                showStockWarnings(data.warnings);
            } else {
                stockPendingFor.value = null;
                toast.add({ severity: 'success', summary: 'Stok hareketleri güncel.', life: 4000 });
            }
        } catch (error) {
            toast.add({ severity: 'error', summary: 'Stok hareketi tamamlanamadı', detail: errorMessage(error), life: 8000 });
        } finally {
            completingStock.value = false;
        }
    }

    return { completingStock, stockPendingFor, stockIncomplete, checkStock, completeStock, followStock };
}
