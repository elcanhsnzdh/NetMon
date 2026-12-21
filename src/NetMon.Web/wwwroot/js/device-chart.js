// Cihaz detay sayfası: arayüz trafik grafiği (Chart.js)
(function () {
    const canvas = document.getElementById('trafficChart');
    if (!canvas) return;
    const ifaceSel = document.getElementById('ifaceSelect');
    const rangeSel = document.getElementById('rangeSelect');
    let chart;

    async function load() {
        const resp = await fetch(`${canvas.dataset.url}&hours=${rangeSel.value}`, { credentials: 'same-origin' });
        if (!resp.ok) return;
        const series = await resp.json();
        const ifaceId = +ifaceSel.value;

        // API sayaç metriklerini saniyelik artış (oktet/sn) olarak verir; bit/sn'ye çevrilir
        const toPoints = name => {
            const s = series.find(x => x.name === name && x.interfaceId === ifaceId);
            return s ? s.points.filter(p => p.value !== null).map(p => ({ x: new Date(p.timestamp).getTime(), y: p.value * 8 })) : [];
        };

        const data = {
            datasets: [
                { label: 'Gelen (bit/sn)', data: toPoints('ifInOctets'), borderColor: '#0d6efd', tension: 0.2, pointRadius: 1 },
                { label: 'Giden (bit/sn)', data: toPoints('ifOutOctets'), borderColor: '#fd7e14', tension: 0.2, pointRadius: 1 }
            ]
        };
        const options = {
            parsing: false,
            scales: {
                x: { type: 'linear', ticks: { callback: v => new Date(v).toLocaleTimeString('tr-TR') } },
                y: { beginAtZero: true }
            },
            plugins: { tooltip: { callbacks: { title: items => new Date(items[0].parsed.x).toLocaleString('tr-TR') } } }
        };

        if (chart) { chart.data = data; chart.update(); }
        else chart = new Chart(canvas, { type: 'line', data, options });
    }

    ifaceSel.addEventListener('change', load);
    rangeSel.addEventListener('change', load);
    load();
    setInterval(load, 60000);
})();
