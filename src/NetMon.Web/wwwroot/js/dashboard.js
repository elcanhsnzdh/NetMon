// Panel grafikleri ve otomatik yenileme
(function () {
    const dev = document.getElementById('deviceChart');
    if (dev) {
        new Chart(dev, {
            type: 'doughnut',
            data: {
                labels: ['Çevrimiçi', 'Çevrimdışı'],
                datasets: [{ data: [+dev.dataset.up, +dev.dataset.down], backgroundColor: ['#198754', '#dc3545'] }]
            }
        });
    }
    const sys = document.getElementById('syslogChart');
    if (sys) {
        new Chart(sys, {
            type: 'bar',
            data: {
                labels: JSON.parse(sys.dataset.labels),
                datasets: [{ label: 'Mesaj sayısı', data: JSON.parse(sys.dataset.values), backgroundColor: '#0d6efd' }]
            },
            options: { scales: { y: { beginAtZero: true, ticks: { precision: 0 } } } }
        });
    }
    setTimeout(() => location.reload(), 30000);
})();
