(function () {
    const chartElementId = 'userRegistrationsChart';
    const statusElementId = 'userRegistrationsChartStatus';

    function setStatus(message) {
        const statusEl = document.getElementById(statusElementId);
        if (statusEl) {
            statusEl.textContent = message || '';
        }
    }

    function normalizeData(raw) {
        if (!Array.isArray(raw)) {
            return [];
        }

        return raw.map(item => {
            const timestamp = Date.parse(item?.date);
            return {
                date: isNaN(timestamp) ? Date.now() : timestamp,
                count: Number(item?.count ?? 0)
            };
        });
    }

    function renderChart(data) {
        if (typeof am5 === 'undefined' || typeof am5xy === 'undefined' || typeof am5themes_Animated === 'undefined') {
            setStatus('amCharts scripts failed to load.');
            return;
        }

        const normalized = normalizeData(data);
        if (normalized.length === 0) {
            setStatus('No registration data available yet.');
            return;
        }

        setStatus('');

        const root = am5.Root.new(chartElementId);
        root.setThemes([am5themes_Animated.new(root)]);

        const chart = root.container.children.push(am5xy.XYChart.new(root, {
            layout: root.verticalLayout,
            paddingLeft: 20,
            paddingRight: 20
        }));

        const xAxis = chart.xAxes.push(am5xy.DateAxis.new(root, {
            baseInterval: { timeUnit: 'day', count: 1 },
            renderer: am5xy.AxisRendererX.new(root, { minGridDistance: 60 }),
            tooltip: am5.Tooltip.new(root, {})
        }));

        const yAxis = chart.yAxes.push(am5xy.ValueAxis.new(root, {
            renderer: am5xy.AxisRendererY.new(root, {}),
            min: 0,
            extraMax: 1
        }));

        const series = chart.series.push(am5xy.ColumnSeries.new(root, {
            name: 'Registrations',
            xAxis,
            yAxis,
            valueYField: 'count',
            valueXField: 'date',
            tooltip: am5.Tooltip.new(root, {
                labelText: '{valueY} user(s)'
            })
        }));

        series.columns.template.setAll({
            cornerRadiusTL: 6,
            cornerRadiusTR: 6,
            strokeOpacity: 0
        });

        series.data.setAll(normalized);
        series.appear(1000);
        chart.appear(1000, 100);

        window.addEventListener('beforeunload', () => {
            if (!root.isDisposed()) {
                root.dispose();
            }
        }, { once: true });
    }

    function loadChart() {
        const chartEl = document.getElementById(chartElementId);
        if (!chartEl) {
            return;
        }

        setStatus('Loading chart...');

        fetch('/Account/UserRegistrationTrend')
            .then(response => {
                if (!response.ok) {
                    throw new Error('Request failed');
                }
                return response.json();
            })
            .then(renderChart)
            .catch(() => {
                setStatus('Unable to load chart data right now.');
            });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', loadChart);
    } else {
        loadChart();
    }
})();
