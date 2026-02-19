/**
 * chart-bridge.js
 * Entry point pro registraci všech chart modulů do window.OptimalyCharts
 */

import instrumentDetailModule from '../pages/instrument-detail-module.js';
import marketOverviewModule from '../pages/market-overview-module.js';

// Inicializace globálního namespace
if (typeof window !== 'undefined') {
    window.OptimalyCharts = window.OptimalyCharts || {};

    // Registrace instrument-detail-module
    window.OptimalyCharts.InstrumentDetail = {
        init: instrumentDetailModule.init,
        rerenderChart: instrumentDetailModule.rerenderChart
    };

    // Registrace market-overview-module (DotVVM context-based)
    window.OptimalyCharts.MarketOverview = marketOverviewModule;

    console.log('OptimalyCharts bridge initialized');
}
