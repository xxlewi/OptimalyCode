/**
 * CandlestickChart.js - Lightweight Charts wrapper pro OptimalyTrading
 * Poskytuje API pro candlestick grafy s technickými indikátory
 */

export class CandlestickChart {
    constructor(containerId, options = {}) {
        const container = document.getElementById(containerId);
        if (!container) {
            throw new Error(`Container with id "${containerId}" not found`);
        }

        this.container = container;
        this.options = {
            width: container.clientWidth,
            height: options.height || 400,
            layout: {
                background: { color: options.backgroundColor || '#ffffff' },
                textColor: options.textColor || '#333',
            },
            grid: {
                vertLines: { color: '#e5e7eb' },
                horzLines: { color: '#e5e7eb' },
            },
            crosshair: {
                mode: window.LightweightCharts.CrosshairMode.Normal,
            },
            rightPriceScale: {
                borderColor: '#e5e7eb',
            },
            timeScale: {
                borderColor: '#e5e7eb',
                timeVisible: true,
                secondsVisible: false,
            },
            ...options.chartOptions
        };

        this.chart = window.LightweightCharts.createChart(container, this.options);
        this.candlestickSeries = this.chart.addCandlestickSeries({
            upColor: '#2fb344',
            downColor: '#dc2626',
            borderUpColor: '#2fb344',
            borderDownColor: '#dc2626',
            wickUpColor: '#2fb344',
            wickDownColor: '#dc2626',
        });

        this.indicators = {
            sma: {},
            bollingerBands: null,
            volume: null
        };

        this._setupResponsive();
    }

    setData(candles) {
        if (!Array.isArray(candles) || candles.length === 0) {
            console.warn('CandlestickChart: No data provided');
            return;
        }

        const formattedData = candles.map(candle => ({
            time: candle.time,
            open: candle.open,
            high: candle.high,
            low: candle.low,
            close: candle.close
        }));

        this.candlestickSeries.setData(formattedData);
        this.chart.timeScale().fitContent();
    }

    addSmaOverlay(period, data, color) {
        if (this.indicators.sma[period]) {
            this.chart.removeSeries(this.indicators.sma[period]);
        }

        const smaSeries = this.chart.addLineSeries({
            color: color,
            lineWidth: 2,
            priceLineVisible: false,
            lastValueVisible: false,
            crosshairMarkerVisible: true,
            title: `SMA ${period}`
        });

        const formattedData = data.map(point => ({
            time: point.time,
            value: point.value
        }));

        smaSeries.setData(formattedData);
        this.indicators.sma[period] = smaSeries;

        return smaSeries;
    }

    removeSmaOverlay(period) {
        if (this.indicators.sma[period]) {
            this.chart.removeSeries(this.indicators.sma[period]);
            delete this.indicators.sma[period];
        }
    }

    addBollingerBands(upper, middle, lower) {
        this.removeBollingerBands();

        const upperSeries = this.chart.addLineSeries({
            color: 'rgba(33, 150, 243, 0.5)',
            lineWidth: 1,
            priceLineVisible: false,
            lastValueVisible: false,
            title: 'BB Upper'
        });

        const middleSeries = this.chart.addLineSeries({
            color: 'rgba(33, 150, 243, 0.8)',
            lineWidth: 1,
            priceLineVisible: false,
            lastValueVisible: false,
            title: 'BB Middle'
        });

        const lowerSeries = this.chart.addLineSeries({
            color: 'rgba(33, 150, 243, 0.5)',
            lineWidth: 1,
            priceLineVisible: false,
            lastValueVisible: false,
            title: 'BB Lower'
        });

        const formatData = (data) => data.map(point => ({
            time: point.time,
            value: point.value
        }));

        upperSeries.setData(formatData(upper));
        middleSeries.setData(formatData(middle));
        lowerSeries.setData(formatData(lower));

        this.indicators.bollingerBands = {
            upper: upperSeries,
            middle: middleSeries,
            lower: lowerSeries
        };

        return this.indicators.bollingerBands;
    }

    removeBollingerBands() {
        if (this.indicators.bollingerBands) {
            this.chart.removeSeries(this.indicators.bollingerBands.upper);
            this.chart.removeSeries(this.indicators.bollingerBands.middle);
            this.chart.removeSeries(this.indicators.bollingerBands.lower);
            this.indicators.bollingerBands = null;
        }
    }

    addVolume(data) {
        if (this.indicators.volume) {
            this.chart.removeSeries(this.indicators.volume);
        }

        const volumeSeries = this.chart.addHistogramSeries({
            color: '#26a69a',
            priceFormat: {
                type: 'volume',
            },
            priceScaleId: '',
            scaleMargins: {
                top: 0.8,
                bottom: 0,
            },
        });

        const formattedData = data.map(point => ({
            time: point.time,
            value: point.value,
            color: point.color || (point.direction === 'up' ? '#2fb344' : '#dc2626')
        }));

        volumeSeries.setData(formattedData);
        this.indicators.volume = volumeSeries;

        return volumeSeries;
    }

    removeVolume() {
        if (this.indicators.volume) {
            this.chart.removeSeries(this.indicators.volume);
            this.indicators.volume = null;
        }
    }

    updateTimeframe(newData) {
        this.clearIndicators();
        this.setData(newData);
    }

    clearIndicators() {
        Object.keys(this.indicators.sma).forEach(period => {
            this.removeSmaOverlay(period);
        });
        this.removeBollingerBands();
        this.removeVolume();
    }

    _setupResponsive() {
        const resizeObserver = new ResizeObserver(entries => {
            if (entries.length === 0) return;
            const { width, height } = entries[0].contentRect;
            this.chart.applyOptions({ width, height: height || this.options.height });
            this.chart.timeScale().fitContent();
        });

        resizeObserver.observe(this.container);
        this.resizeObserver = resizeObserver;
    }

    resize(width, height) {
        this.chart.applyOptions({
            width: width || this.container.clientWidth,
            height: height || this.options.height
        });
        this.chart.timeScale().fitContent();
    }

    getChart() {
        return this.chart;
    }

    destroy() {
        if (this.resizeObserver) {
            this.resizeObserver.disconnect();
        }
        this.chart.remove();
    }
}
