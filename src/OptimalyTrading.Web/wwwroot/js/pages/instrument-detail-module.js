/**
 * instrument-detail-module.js
 * Inicializace grafu a event handling pro InstrumentDetail stránku
 */

import { CandlestickChart } from '../charts/CandlestickChart.js';
import { applySmaOverlay, applyBollingerBands, applyVolumeHistogram, removeOverlayByType } from '../charts/IndicatorOverlay.js';

let chartInstance = null;
const CHART_ID = 'candlestickChart';

export function init() {
    try {
        const chartContainer = document.getElementById(CHART_ID);
        if (!chartContainer) {
            console.warn('InstrumentDetail: chart container not found');
            return;
        }

        const candlesData = loadCandlesData(chartContainer);
        if (!candlesData || candlesData.length === 0) {
            console.warn('InstrumentDetail: no candles data available');
            return;
        }

        if (chartInstance) {
            chartInstance.destroy();
        }

        chartInstance = new CandlestickChart(CHART_ID, {
            height: 400
        });

        chartInstance.setData(candlesData);

        setupIndicatorCheckboxes();

        applyActiveIndicators(candlesData);
    } catch (error) {
        console.error('InstrumentDetail init error:', error);
    }
}

function loadCandlesData(container) {
    try {
        const candlesJson = container.getAttribute('data-candles');
        if (!candlesJson) {
            return [];
        }
        return JSON.parse(candlesJson);
    } catch (error) {
        console.error('Failed to parse candles data:', error);
        return [];
    }
}

function setupIndicatorCheckboxes() {
    const smaCheckbox = document.querySelector('input[data-indicator="sma"]');
    const bbCheckbox = document.querySelector('input[data-indicator="bb"]');
    const volumeCheckbox = document.querySelector('input[data-indicator="volume"]');

    if (smaCheckbox) {
        smaCheckbox.addEventListener('change', handleSmaToggle);
    }

    if (bbCheckbox) {
        bbCheckbox.addEventListener('change', handleBollingerBandsToggle);
    }

    if (volumeCheckbox) {
        volumeCheckbox.addEventListener('change', handleVolumeToggle);
    }
}

function handleSmaToggle(event) {
    const show = event.target.checked;
    toggleSma(show);
}

function handleBollingerBandsToggle(event) {
    const show = event.target.checked;
    toggleBollingerBands(show);
}

function handleVolumeToggle(event) {
    const show = event.target.checked;
    toggleVolume(show);
}

function toggleSma(show) {
    if (!chartInstance) return;

    if (show) {
        const chartContainer = document.getElementById(CHART_ID);
        const candlesData = loadCandlesData(chartContainer);
        if (!candlesData || candlesData.length === 0) return;

        const sma20Data = calculateSMA(candlesData, 20);
        const sma50Data = calculateSMA(candlesData, 50);
        const sma200Data = calculateSMA(candlesData, 200);

        chartInstance.addSmaOverlay(20, sma20Data, '#2fb344');
        chartInstance.addSmaOverlay(50, sma50Data, '#f59e0b');
        chartInstance.addSmaOverlay(200, sma200Data, '#dc2626');
    } else {
        chartInstance.removeSmaOverlay(20);
        chartInstance.removeSmaOverlay(50);
        chartInstance.removeSmaOverlay(200);
    }
}

function toggleBollingerBands(show) {
    if (!chartInstance) return;

    if (show) {
        const chartContainer = document.getElementById(CHART_ID);
        const candlesData = loadCandlesData(chartContainer);
        if (!candlesData || candlesData.length === 0) return;

        const bbData = calculateBollingerBands(candlesData, 20, 2);
        chartInstance.addBollingerBands(bbData.upper, bbData.middle, bbData.lower);
    } else {
        chartInstance.removeBollingerBands();
    }
}

function toggleVolume(show) {
    if (!chartInstance) return;

    if (show) {
        const chartContainer = document.getElementById(CHART_ID);
        const candlesData = loadCandlesData(chartContainer);
        if (!candlesData || candlesData.length === 0) return;

        const volumeData = candlesData.map((candle, index) => {
            let direction = 'up';
            if (index > 0) {
                direction = candle.close > candlesData[index - 1].close ? 'up' : 'down';
            }
            return {
                time: candle.time,
                value: candle.volume || 1000000,
                direction: direction
            };
        });

        chartInstance.addVolume(volumeData);
    } else {
        chartInstance.removeVolume();
    }
}

function applyActiveIndicators(candlesData) {
    const smaCheckbox = document.querySelector('input[data-indicator="sma"]');
    const bbCheckbox = document.querySelector('input[data-indicator="bb"]');
    const volumeCheckbox = document.querySelector('input[data-indicator="volume"]');

    if (smaCheckbox && smaCheckbox.checked) {
        toggleSma(true);
    }

    if (bbCheckbox && bbCheckbox.checked) {
        toggleBollingerBands(true);
    }

    if (volumeCheckbox && volumeCheckbox.checked) {
        toggleVolume(true);
    }
}

export function rerenderChart(newData) {
    if (!chartInstance) {
        init();
        return;
    }

    try {
        const candlesData = typeof newData === 'string' ? JSON.parse(newData) : newData;

        chartInstance.updateTimeframe(candlesData);

        applyActiveIndicators(candlesData);
    } catch (error) {
        console.error('Failed to rerender chart:', error);
    }
}

function calculateSMA(data, period) {
    if (!data || data.length < period) return [];

    const smaData = [];

    for (let i = period - 1; i < data.length; i++) {
        let sum = 0;
        for (let j = 0; j < period; j++) {
            sum += data[i - j].close;
        }
        const avg = sum / period;
        smaData.push({
            time: data[i].time,
            value: avg
        });
    }

    return smaData;
}

function calculateBollingerBands(data, period, stdDev) {
    if (!data || data.length < period) {
        return { upper: [], middle: [], lower: [] };
    }

    const upperData = [];
    const middleData = [];
    const lowerData = [];

    for (let i = period - 1; i < data.length; i++) {
        let sum = 0;
        for (let j = 0; j < period; j++) {
            sum += data[i - j].close;
        }
        const avg = sum / period;

        let variance = 0;
        for (let j = 0; j < period; j++) {
            const diff = data[i - j].close - avg;
            variance += diff * diff;
        }
        const stdDeviation = Math.sqrt(variance / period);

        const upper = avg + (stdDev * stdDeviation);
        const lower = avg - (stdDev * stdDeviation);

        upperData.push({ time: data[i].time, value: upper });
        middleData.push({ time: data[i].time, value: avg });
        lowerData.push({ time: data[i].time, value: lower });
    }

    return { upper: upperData, middle: middleData, lower: lowerData };
}

// ES6 default export pro chart-bridge
export default {
    init,
    rerenderChart
};

// Zachovat backward compatibility s přímým window objektem
if (typeof window !== 'undefined') {
    window.InstrumentDetailModule = {
        init,
        rerenderChart
    };
}
