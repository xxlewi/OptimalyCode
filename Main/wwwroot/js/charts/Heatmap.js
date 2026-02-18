/**
 * Heatmap.js - Korelační matice renderer
 * Použití ApexCharts pro zobrazení korelační heatmapy
 */

export class Heatmap {
    constructor(containerSelector, matrix, labels, options = {}) {
        this.containerSelector = containerSelector;
        this.matrix = matrix;
        this.labels = labels;
        this.options = {
            ...this._getDefaultOptions(),
            ...options
        };
        this.chart = null;
    }

    /**
     * Výchozí konfigurace heatmapy
     */
    _getDefaultOptions() {
        return {
            minValue: -1.0,
            maxValue: 1.0,
            negativeColor: '#dc2626', // --ot-danger
            neutralColor: '#ffffff',
            positiveColor: '#2fb344'  // --ot-success
        };
    }

    /**
     * Transformace 2D array na ApexCharts series format
     * Input: matrix[i][j] = korelace mezi labels[i] a labels[j]
     * Output: [{name: label1, data: [{x: label1, y: val}, {x: label2, y: val}, ...]}, ...]
     */
    _transformMatrixToSeries() {
        const series = [];

        for (let i = 0; i < this.labels.length; i++) {
            const rowData = [];
            for (let j = 0; j < this.labels.length; j++) {
                rowData.push({
                    x: this.labels[j],
                    y: this.matrix[i][j]
                });
            }
            series.push({
                name: this.labels[i],
                data: rowData
            });
        }

        return series;
    }

    /**
     * Generování korelačního popisu pro tooltip
     */
    _getCorrelationDescription(value) {
        const absValue = Math.abs(value);
        const type = value >= 0 ? 'pozitivní' : 'negativní';

        let strength;
        if (absValue >= 0.8) {
            strength = 'silná';
        } else if (absValue >= 0.5) {
            strength = 'střední';
        } else if (absValue >= 0.3) {
            strength = 'slabá';
        } else {
            strength = 'velmi slabá';
        }

        return `${strength} ${type} korelace`;
    }

    /**
     * Renderování heatmapy
     */
    render() {
        const container = document.querySelector(this.containerSelector);
        if (!container) {
            console.error(`Container ${this.containerSelector} not found`);
            return;
        }

        const series = this._transformMatrixToSeries();

        const chartOptions = {
            series: series,
            chart: {
                height: 350,
                type: 'heatmap',
                toolbar: {
                    show: false
                }
            },
            dataLabels: {
                enabled: true,
                style: {
                    fontSize: '11px',
                    fontFamily: 'inherit',
                    colors: ['#000']
                },
                formatter: function(val) {
                    return val.toFixed(2);
                }
            },
            colors: [this.options.positiveColor],
            plotOptions: {
                heatmap: {
                    shadeIntensity: 0.5,
                    radius: 0,
                    useFillColorAsStroke: false,
                    colorScale: {
                        ranges: [
                            {
                                from: -1.0,
                                to: -0.5,
                                color: this.options.negativeColor,
                                name: 'Silně negativní'
                            },
                            {
                                from: -0.5,
                                to: -0.01,
                                color: this._blendColors(this.options.negativeColor, this.options.neutralColor, 0.5),
                                name: 'Negativní'
                            },
                            {
                                from: -0.01,
                                to: 0.01,
                                color: this.options.neutralColor,
                                name: 'Neutrální'
                            },
                            {
                                from: 0.01,
                                to: 0.5,
                                color: this._blendColors(this.options.neutralColor, this.options.positiveColor, 0.5),
                                name: 'Pozitivní'
                            },
                            {
                                from: 0.5,
                                to: 1.0,
                                color: this.options.positiveColor,
                                name: 'Silně pozitivní'
                            }
                        ]
                    }
                }
            },
            xaxis: {
                type: 'category',
                categories: this.labels,
                labels: {
                    style: {
                        fontSize: '12px',
                        fontFamily: 'inherit'
                    }
                }
            },
            yaxis: {
                labels: {
                    style: {
                        fontSize: '12px',
                        fontFamily: 'inherit'
                    }
                }
            },
            tooltip: {
                custom: ({ series, seriesIndex, dataPointIndex, w }) => {
                    const value = series[seriesIndex][dataPointIndex];
                    const label1 = this.labels[seriesIndex];
                    const label2 = this.labels[dataPointIndex];
                    const description = this._getCorrelationDescription(value);

                    return `
                        <div class="apexcharts-tooltip-custom p-2">
                            <div class="fw-bold">${label1} vs ${label2}</div>
                            <div>${value.toFixed(2)} (${description})</div>
                        </div>
                    `;
                }
            },
            legend: {
                show: false
            }
        };

        this.chart = new ApexCharts(container, chartOptions);
        this.chart.render();
    }

    /**
     * Update heatmap s novými daty
     */
    update(newMatrix, newLabels) {
        this.matrix = newMatrix;
        this.labels = newLabels || this.labels;

        if (this.chart) {
            const series = this._transformMatrixToSeries();
            this.chart.updateOptions({
                series: series,
                xaxis: {
                    categories: this.labels
                }
            });
        }
    }

    /**
     * Pomocná metoda pro blending barev (lineární interpolace)
     */
    _blendColors(color1, color2, ratio) {
        const hex1 = color1.replace('#', '');
        const hex2 = color2.replace('#', '');

        const r1 = parseInt(hex1.substring(0, 2), 16);
        const g1 = parseInt(hex1.substring(2, 4), 16);
        const b1 = parseInt(hex1.substring(4, 6), 16);

        const r2 = parseInt(hex2.substring(0, 2), 16);
        const g2 = parseInt(hex2.substring(2, 4), 16);
        const b2 = parseInt(hex2.substring(4, 6), 16);

        const r = Math.round(r1 + (r2 - r1) * ratio);
        const g = Math.round(g1 + (g2 - g1) * ratio);
        const b = Math.round(b1 + (b2 - b1) * ratio);

        return `#${((1 << 24) + (r << 16) + (g << 8) + b).toString(16).slice(1)}`;
    }

    /**
     * Destroy chart instance
     */
    destroy() {
        if (this.chart) {
            this.chart.destroy();
            this.chart = null;
        }
    }
}
