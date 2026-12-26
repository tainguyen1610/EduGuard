(() => {
    if (!window.Chart) return;
    const number = new Intl.NumberFormat('vi-VN', {maximumFractionDigits:2});
    const pointLabels = {
        id: 'pointLabels',
        afterDatasetsDraw(chart) {
            const ctx = chart.ctx;
            ctx.save();
            ctx.font = '600 12px "Segoe UI", sans-serif';
            ctx.fillStyle = '#12354b';
            ctx.textAlign = 'center';
            chart.getDatasetMeta(0).data.forEach((p, i) => {
                const value = chart.data.datasets[0].data[i];
                if (value !== null) ctx.fillText(number.format(value), p.x, p.y - 9);
            });
            ctx.restore();
        }
    };
    document.querySelectorAll('[data-gpa-history]').forEach(panel => {
        const canvas = panel.querySelector('[data-gpa-chart]');
        if (!canvas) return;
        const rows = Array.from(panel.querySelectorAll('[data-gpa-term]'));
        const labels = rows.map(row => row.dataset.gpaTerm);
        const data = rows.map(row => {
            const v = Number(row.dataset.gpa);
            return row.dataset.gpa && Number.isFinite(v) && v >= 0 && v <= 4 ? v : null;
        });
        const frame = document.createElement('div');
        frame.style.height = '245px';
        frame.style.minWidth = Math.max(320, labels.length * Math.max(68, ...labels.map(s => s.length * 8 + 18))) + 'px';
        canvas.before(frame);
        frame.append(canvas);
        new Chart(canvas, {type:'line', plugins:[pointLabels], data:{labels, datasets:[{
            label:'GPA', data, fill:'origin', spanGaps:false, cubicInterpolationMode:'monotone', tension:0.35,
            pointRadius:4, pointHoverRadius:6, pointBackgroundColor:'#fff', borderColor:'#087762',
            backgroundColor: ({chart}) => {
                const fill = chart.ctx.createLinearGradient(0, 0, 0, chart.height || 245);
                fill.addColorStop(0, '#29ad917a'); fill.addColorStop(1, '#29ad9105'); return fill;
            }
        }]}, options:{responsive:true, maintainAspectRatio:false, animation:false, locale:'vi-VN',
            layout:{padding:{top:20,left:8,right:8}}, plugins:{legend:{display:false},tooltip:{callbacks:{label:c=>'GPA: '+number.format(c.parsed.y)}}},
            scales:{y:{min:0,max:4,ticks:{stepSize:1}},x:{offset:true,ticks:{autoSkip:false,maxRotation:0},grid:{display:false}}}
        }});
    });
    const donut = document.querySelector('[data-donut]');
    if (donut) {
        const rows = Array.from(document.querySelectorAll('.dashboard-legend li'));
        const counts = rows.map(row => Number(row.querySelector('strong').textContent));
        if (!counts.some(Boolean)) return;
        new Chart(donut,{type:'doughnut',data:{labels:rows.map(row=>row.children[1].textContent),
            datasets:[{data:counts,backgroundColor:rows.map(row=>getComputedStyle(row.firstElementChild).backgroundColor),borderWidth:2}]},
            options:{cutout:'74%',animation:false,plugins:{legend:{display:false},tooltip:{callbacks:{
                label:c=>c.label+' · '+c.raw+' sinh viên ('+number.format(100*c.raw/counts.reduce((a,b)=>a+b,0))+'%)'
            }}}}});
    }
})();
