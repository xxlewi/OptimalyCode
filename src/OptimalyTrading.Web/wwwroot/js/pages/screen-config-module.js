/**
 * screen-config-module.js
 * Real-time počítadlo tickerů pro Screen Config stránku
 */

export default (context) => {
    return {
        $init() {
            this.setupTickerCounter();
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
