/**
 * Sparkline.js
 * Mini trend graf s ApexCharts
 */

export class Sparkline {
    constructor(containerSelector, data, options = {}) {
        this.containerSelector = containerSelector;
        this.data = data;
        this.options = this._mergeOptions(options);
        this.chart = null;
    }

    _mergeOptions(userOptions) {
        const trendColor = this._getTrendColor(this.data);

        const defaultOptions = {
            chart: {
                type: 'line',
                sparkline: {
                    enabled: true
                },
                height: 30,
                width: '100%',
                animations: {
                    enabled: false
                }
            },
            stroke: {
                width: 2,
                curve: 'smooth',
                colors: [trendColor]
            },
            tooltip: {
                enabled: false
            },
            series: [{
                data: this.data
            }],
            xaxis: {
                labels: { show: false },
                axisBorder: { show: false },
                axisTicks: { show: false }
            },
            yaxis: {
                labels: { show: false },
                axisBorder: { show: false },
                axisTicks: { show: false }
            },
            grid: {
                show: false,
                padding: {
                    top: 0,
                    right: 0,
                    bottom: 0,
                    left: 0
                }
            }
        };

        return this._deepMerge(defaultOptions, userOptions);
    }

    _getTrendColor(data) {
        if (!data || data.length < 2) {
            return '#626976'; // neutral gray
        }
        const first = data[0];
        const last = data[data.length - 1];
        return last > first ? '#2fb344' : '#dc2626'; // green : red
    }

    _deepMerge(target, source) {
        const output = { ...target };
        if (this._isObject(target) && this._isObject(source)) {
            Object.keys(source).forEach(key => {
                if (this._isObject(source[key])) {
                    if (!(key in target)) {
                        Object.assign(output, { [key]: source[key] });
                    } else {
                        output[key] = this._deepMerge(target[key], source[key]);
                    }
                } else {
                    Object.assign(output, { [key]: source[key] });
                }
            });
        }
        return output;
    }

    _isObject(item) {
        return item && typeof item === 'object' && !Array.isArray(item);
    }

    render() {
        const container = document.querySelector(this.containerSelector);
        if (!container) {
            console.warn(`Sparkline: container not found: ${this.containerSelector}`);
            return;
        }

        if (this.chart) {
            this.chart.destroy();
        }

        this.chart = new ApexCharts(container, this.options);
        this.chart.render();
    }

    update(newData) {
        if (!this.chart) {
            console.warn('Sparkline: chart not initialized, call render() first');
            return;
        }

        this.data = newData;
        const newColor = this._getTrendColor(newData);

        this.chart.updateOptions({
            stroke: {
                colors: [newColor]
            }
        }, false, false);

        this.chart.updateSeries([{
            data: newData
        }], false);
    }

    destroy() {
        if (this.chart) {
            this.chart.destroy();
            this.chart = null;
        }
    }

    static renderAll(selector = '[data-sparkline]') {
        const elements = document.querySelectorAll(selector);
        const instances = [];

        elements.forEach((el, index) => {
            const dataAttr = el.getAttribute('data-sparkline');
            if (!dataAttr) {
                return;
            }

            let data;
            try {
                data = JSON.parse(dataAttr);
            } catch (e) {
                console.error('Sparkline: invalid JSON in data-sparkline attribute', e);
                return;
            }

            const containerId = el.id || `sparkline-${index}`;
            if (!el.id) {
                el.id = containerId;
            }

            const sparkline = new Sparkline(`#${containerId}`, data);
            sparkline.render();
            instances.push(sparkline);
        });

        return instances;
    }
}
