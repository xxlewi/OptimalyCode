/**
 * screen-config-module.js
 * Real-time počítadlo tickerů pro Screen Config stránku
 */

export default (context) => {
    return {
        $init() {
            this.setupTickerCounter();
            this.showToastIfPresent();
        },

        showToastIfPresent() {
            const messageEl = document.getElementById('toast-message');
            const typeEl = document.getElementById('toast-type');
            
            if (!messageEl || !typeEl) return;
            
            const message = messageEl.textContent?.trim();
            const type = typeEl.textContent?.trim() || 'info';
            
            if (message && message.length > 0) {
                this.showToast(message, type);
                // Vyčištění hodnot po zobrazení
                messageEl.textContent = '';
                typeEl.textContent = '';
            }
        },

        showToast(message, type = 'info') {
            const container = document.getElementById('toast-container');
            if (!container) return;

            const toast = document.createElement('div');
            toast.className = `toast show align-items-center text-white bg-${type === 'success' ? 'success' : type === 'error' ? 'danger' : 'info'}`;
            toast.setAttribute('role', 'alert');
            toast.setAttribute('aria-live', 'assertive');
            toast.setAttribute('aria-atomic', 'true');
            
            toast.innerHTML = `
                <div class="d-flex">
                    <div class="toast-body">${message}</div>
                    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
                </div>
            `;
            
            container.appendChild(toast);
            
            // Auto-hide po 5 vteřinách
            setTimeout(() => {
                toast.remove();
            }, 5000);
        },

        setupTickerCounter() {
            const textarea = document.querySelector('.custom-tickers-input');
            const countDisplay = document.getElementById('ticker-count-live');
            if (!textarea || !countDisplay) return;

            // Inicializace z aktuální hodnoty textarey (pro stránku editace)
            countDisplay.textContent = this.computeCount(textarea.value);

            // Real-time aktualizace při psaní bez server round-tripu
            textarea.addEventListener('input', () => {
                countDisplay.textContent = this.computeCount(textarea.value);
            });
        },

        computeCount(value) {
            if (!value) return 0;
            return value.split(',').filter(t => t.trim() !== '').length;
        }
    };
};
