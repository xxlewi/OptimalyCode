// market-overview-module.js - Market Overview page initialization
// SRP: Orchestrace UI inicializace - rendering delegován na chart třídy

// Import chart classes (budou implementovány v dalších úkolech)
// import { Sparkline } from '../charts/Sparkline.js';
// import { Heatmap } from '../charts/Heatmap.js';

/**
 * Initialize Market Overview page
 * ScriptModule entry point pro DotVVM
 */
export function initMarketOverview() {
    console.log('Market Overview: Inicializace...');

    // DOMContentLoaded listener
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
}

/**
 * Main initialization function
 */
function init() {
    initSparklines();
    initCorrelationHeatmap();
    initTabChangeListener();
    initCurrencyStrengthListener();
    restoreActiveTab();
}

/**
 * Initialize all sparkline charts
 */
function initSparklines() {
    // TODO: Bude implementováno po vytvoření Sparkline.js
    // Sparkline.renderAll('.sparkline-container');
    console.log('Market Overview: Sparkline grafy budou inicializovány po implementaci Sparkline.js');
}

/**
 * Initialize correlation heatmap
 */
function initCorrelationHeatmap() {
    const heatmapElement = document.getElementById('correlation-heatmap');
    if (!heatmapElement) {
        return;
    }

    // Načíst data z data-correlation-matrix atributu
    const matrixData = heatmapElement.getAttribute('data-correlation-matrix');
    const labelsData = heatmapElement.getAttribute('data-correlation-labels');

    if (!matrixData || !labelsData) {
        console.warn('Market Overview: Chybí data pro korelační matici');
        return;
    }

    try {
        const matrix = JSON.parse(matrixData);
        const labels = JSON.parse(labelsData);

        // TODO: Bude implementováno po vytvoření Heatmap.js
        // Heatmap.render('#correlation-heatmap', matrix, labels);
        console.log('Market Overview: Heatmap bude renderován po implementaci Heatmap.js', { matrix, labels });
    } catch (error) {
        console.error('Market Overview: Chyba při parsování dat korelační matice:', error);
    }
}

/**
 * Tab change listener - lazy load grafů při přepnutí
 */
function initTabChangeListener() {
    const tabButtons = document.querySelectorAll('[data-tab-target]');

    tabButtons.forEach(button => {
        button.addEventListener('click', (e) => {
            const targetTab = e.currentTarget.getAttribute('data-tab-target');

            if (!targetTab) {
                return;
            }

            // Uložit aktivní tab do localStorage
            localStorage.setItem('market-overview-active-tab', targetTab);

            // Re-render grafů pro aktivní tab (lazy load)
            setTimeout(() => {
                if (targetTab === 'forex') {
                    initSparklines();
                    initCorrelationHeatmap();
                } else if (targetTab === 'stocks') {
                    initSparklines();
                } else if (targetTab === 'sectors') {
                    // Sektorová tabulka nemá grafy (zatím)
                }
            }, 100);
        });
    });
}

/**
 * Currency strength click listener - highlight forex párů
 */
function initCurrencyStrengthListener() {
    const currencyBars = document.querySelectorAll('[data-currency]');

    currencyBars.forEach(bar => {
        bar.addEventListener('click', (e) => {
            const currency = e.currentTarget.getAttribute('data-currency');

            if (!currency) {
                return;
            }

            // Zvýraznit forex páry obsahující danou měnu
            highlightForexPairs(currency);
        });
    });
}

/**
 * Highlight forex pairs containing given currency
 * @param {string} currency - Currency code (USD, EUR, GBP, ...)
 */
function highlightForexPairs(currency) {
    const forexRows = document.querySelectorAll('[data-forex-pair]');

    forexRows.forEach(row => {
        const pair = row.getAttribute('data-forex-pair');

        if (!pair) {
            return;
        }

        // Zkontrolovat, zda pár obsahuje měnu (např. EUR/USD obsahuje EUR i USD)
        if (pair.includes(currency)) {
            row.classList.add('table-active');
        } else {
            row.classList.remove('table-active');
        }
    });

    // Auto-clear highlight po 3 sekundách
    setTimeout(() => {
        forexRows.forEach(row => row.classList.remove('table-active'));
    }, 3000);
}

/**
 * Restore active tab from localStorage
 */
function restoreActiveTab() {
    const savedTab = localStorage.getItem('market-overview-active-tab');

    if (!savedTab) {
        return;
    }

    // Najít tlačítko pro uložený tab
    const tabButton = document.querySelector(`[data-tab-target="${savedTab}"]`);

    if (tabButton && !tabButton.classList.contains('active')) {
        tabButton.click();
    }
}

// Export jako ScriptModule entry point
export default { initMarketOverview };
