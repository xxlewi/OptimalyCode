/**
 * IndicatorOverlay.js
 * Overlays pro technické indikátory na Lightweight Charts
 */

// Barvy pro SMA podle periody
const SMA_COLORS = {
    20: '#2fb344',  // zelená
    50: '#f59e0b',  // oranžová
    200: '#dc2626'  // červená
};

// Reference na aktivní overlays pro cleanup
const activeOverlays = new Map();

/**
 * Odstranit všechny overlays z grafu
 * @param {string} chartId - ID grafu pro identifikaci overlays
 */
export function removeOverlay(chartId) {
    if (activeOverlays.has(chartId)) {
        const overlays = activeOverlays.get(chartId);
        overlays.forEach(overlay => {
            try {
                overlay.chart.removeSeries(overlay.series);
            } catch (e) {
                // Series již mohla být odstraněna
            }
        });
        activeOverlays.delete(chartId);
    }
}

/**
 * Přidat SMA linii na graf
 * @param {object} chart - Lightweight Charts instance
 * @param {Array} smaData - [{time, value}]
 * @param {number} period - SMA perioda (20, 50, 200)
 * @param {string} chartId - ID grafu pro správu overlays
 */
export function applySmaOverlay(chart, smaData, period, chartId = 'default') {
    if (!chart || !smaData || !Array.isArray(smaData) || smaData.length === 0) {
        console.warn('IndicatorOverlay: invalid SMA data');
        return;
    }

    const color = SMA_COLORS[period] || '#626976';

    const smaSeries = chart.addLineSeries({
        color: color,
        lineWidth: 2,
        lineStyle: 0, // solid
        crosshairMarkerVisible: true,
        crosshairMarkerRadius: 4,
        lastValueVisible: true,
        priceLineVisible: false,
        title: `SMA${period}`
    });

    smaSeries.setData(smaData);

    // Uložit referenci pro pozdější odstranění
    if (!activeOverlays.has(chartId)) {
        activeOverlays.set(chartId, []);
    }
    activeOverlays.get(chartId).push({ chart, series: smaSeries, type: 'sma', period });
}

/**
 * Přidat Bollinger Bands na graf
 * @param {object} chart - Lightweight Charts instance
 * @param {Array} bbData - [{time, upper, middle, lower}]
 * @param {string} chartId - ID grafu pro správu overlays
 */
export function applyBollingerBands(chart, bbData, chartId = 'default') {
    if (!chart || !bbData || !Array.isArray(bbData) || bbData.length === 0) {
        console.warn('IndicatorOverlay: invalid Bollinger Bands data');
        return;
    }

    const bbColor = '#4299e1'; // info modrá

    // Upper band
    const upperSeries = chart.addLineSeries({
        color: bbColor,
        lineWidth: 1,
        lineStyle: 2, // dashed
        crosshairMarkerVisible: false,
        lastValueVisible: false,
        priceLineVisible: false,
        title: 'BB Upper'
    });
    upperSeries.setData(bbData.map(d => ({ time: d.time, value: d.upper })));

    // Middle band
    const middleSeries = chart.addLineSeries({
        color: bbColor,
        lineWidth: 1,
        lineStyle: 0, // solid
        crosshairMarkerVisible: true,
        crosshairMarkerRadius: 3,
        lastValueVisible: false,
        priceLineVisible: false,
        title: 'BB Middle'
    });
    middleSeries.setData(bbData.map(d => ({ time: d.time, value: d.middle })));

    // Lower band
    const lowerSeries = chart.addLineSeries({
        color: bbColor,
        lineWidth: 1,
        lineStyle: 2, // dashed
        crosshairMarkerVisible: false,
        lastValueVisible: false,
        priceLineVisible: false,
        title: 'BB Lower'
    });
    lowerSeries.setData(bbData.map(d => ({ time: d.time, value: d.lower })));

    // Filled area mezi upper/lower (Lightweight Charts nepodporuje přímo area mezi dvěma liniemi,
    // takže použijeme area series s custom data)
    const areaSeries = chart.addAreaSeries({
        topColor: `rgba(66, 153, 225, 0.1)`,
        bottomColor: `rgba(66, 153, 225, 0.05)`,
        lineColor: 'transparent',
        lineWidth: 0,
        crosshairMarkerVisible: false,
        lastValueVisible: false,
        priceLineVisible: false,
        title: ''
    });

    // Area series zobrazí upper band jako top line
    areaSeries.setData(bbData.map(d => ({ time: d.time, value: d.upper })));

    // Uložit reference
    if (!activeOverlays.has(chartId)) {
        activeOverlays.set(chartId, []);
    }
    const overlays = activeOverlays.get(chartId);
    overlays.push({ chart, series: upperSeries, type: 'bb', band: 'upper' });
    overlays.push({ chart, series: middleSeries, type: 'bb', band: 'middle' });
    overlays.push({ chart, series: lowerSeries, type: 'bb', band: 'lower' });
    overlays.push({ chart, series: areaSeries, type: 'bb', band: 'area' });
}

/**
 * Přidat Volume histogram pod graf
 * @param {object} chart - Lightweight Charts instance
 * @param {Array} volumeData - [{time, value, color}] - color: 'green' | 'red'
 * @param {string} chartId - ID grafu pro správu overlays
 */
export function applyVolumeHistogram(chart, volumeData, chartId = 'default') {
    if (!chart || !volumeData || !Array.isArray(volumeData) || volumeData.length === 0) {
        console.warn('IndicatorOverlay: invalid Volume data');
        return;
    }

    const volumeSeries = chart.addHistogramSeries({
        color: '#26a69a',
        priceFormat: {
            type: 'volume',
        },
        priceScaleId: 'volume',
        scaleMargins: {
            top: 0.8,
            bottom: 0,
        },
        lastValueVisible: false,
        priceLineVisible: false,
        title: 'Volume'
    });

    // Mapovat data s barvami
    const formattedData = volumeData.map(d => ({
        time: d.time,
        value: d.value,
        color: d.color === 'green' ? '#2fb344' : (d.color === 'red' ? '#dc2626' : '#626976')
    }));

    volumeSeries.setData(formattedData);

    // Uložit referenci
    if (!activeOverlays.has(chartId)) {
        activeOverlays.set(chartId, []);
    }
    activeOverlays.get(chartId).push({ chart, series: volumeSeries, type: 'volume' });
}

/**
 * Odstranit konkrétní typ overlays (SMA/BB/Volume)
 * @param {string} chartId - ID grafu
 * @param {string} type - Typ overlay ('sma', 'bb', 'volume')
 * @param {number} period - (Optional) Pro SMA - konkrétní perioda k odstranění
 */
export function removeOverlayByType(chartId, type, period = null) {
    if (!activeOverlays.has(chartId)) {
        return;
    }

    const overlays = activeOverlays.get(chartId);
    const toRemove = overlays.filter(o => {
        if (type === 'sma' && period !== null) {
            return o.type === type && o.period === period;
        }
        return o.type === type;
    });

    toRemove.forEach(overlay => {
        try {
            overlay.chart.removeSeries(overlay.series);
        } catch (e) {
            // Series již mohla být odstraněna
        }
    });

    // Aktualizovat activeOverlays - ponechat pouze ne-removed
    const remaining = overlays.filter(o => !toRemove.includes(o));
    if (remaining.length > 0) {
        activeOverlays.set(chartId, remaining);
    } else {
        activeOverlays.delete(chartId);
    }
}
