/**
 * history-module.js
 * Inicializace History stránky - performance chart a interakce
 */

import { Sparkline } from '../charts/Sparkline.js';
import { getChangeColor, getHeatmapColor } from '../core/color-utils.js';

class HistoryPage {
    constructor(context) {
        this.context = context;
        this.initPerformanceChart();
    }

    initPerformanceChart() {
        const chartElement = document.getElementById('performance-chart');
        if (!chartElement) {
            console.warn('HistoryPage: performance-chart element not found');
            return;
        }

        const dataElement = document.getElementById('performance-data');
        if (!dataElement) {
            console.warn('HistoryPage: performance-data element not found');
            return;
        }

        let chartData;
        try {
            chartData = JSON.parse(dataElement.textContent);
        } catch (e) {
            console.error('HistoryPage: failed to parse performance data', e);
            return;
        }

        const months = chartData.months || [];
        const totalReturns = chartData.total || [];
        const fallenAngelReturns = chartData.fallenAngel || [];
        const forexTrendReturns = chartData.forexTrend || [];

        // Prepare series data
        const series = [
            {
                name: 'Celkem',
                data: totalReturns
            },
            {
                name: 'Fallen Angel',
                data: fallenAngelReturns
            },
            {
                name: 'Forex Trend',
                data: forexTrendReturns
            }
        ];

        const options = {
            chart: {
                type: 'area',
                height: 200,
                width: '100%',
                animations: {
                    enabled: false
                },
                toolbar: {
                    show: false
                }
            },
            series: series,
            colors: ['#206bc4', '#4299e1', '#2fb344'],
            stroke: {
                width: 2,
                curve: 'smooth'
            },
            fill: {
                type: 'gradient',
                gradient: {
                    shadeIntensity: 0.9,
                    opacityFrom: 0.7,
                    opacityTo: 0.1,
                    stops: [0, 100]
                }
            },
            dataLabels: {
                enabled: false
            },
            markers: {
                size: 0,
                hoverSize: 4
            },
            xaxis: {
                categories: months,
                labels: {
                    style: {
                        fontSize: '10px'
                    }
                },
                axisBorder: {
                    show: false
                },
                axisTicks: {
                    show: false
                }
            },
            yaxis: {
                title: {
                    text: 'Kumulativní return (%)',
                    style: {
                        fontSize: '12px'
                    }
                },
                labels: {
                    formatter: (value) => {
                        return value.toFixed(1) + '%';
                    }
                }
            },
            grid: {
                show: true,
                borderColor: '#e5e7eb',
                strokeDashArray: 4
            },
            tooltip: {
                enabled: true,
                y: {
                    formatter: (value, { seriesIndex, dataPointIndex }) => {
                        const month = months[dataPointIndex];
                        const count = chartData.counts ? chartData.counts[dataPointIndex] : 0;
                        return `${value.toFixed(2)}% (${count} signalů)`;
                    }
                },
                fixed: {
                    enabled: true,
                    position: 'topLeft',
                    offsetX: 0,
                    offsetY: 35
                }
            },
            legend: {
                show: true,
                position: 'bottom',
                horizontalAlign: 'center'
            }
        };

        const chart = new ApexCharts(chartElement, options);
        chart.render();
    }
}

export default (context) => new HistoryPage(context);
