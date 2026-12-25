(() => {
    const history = document.querySelector("[data-gpa-history]");
    const canvas = history?.querySelector("[data-gpa-chart]");
    const context = canvas?.getContext("2d");
    if (!context) {
        return;
    }

    const points = Array.from(history.querySelectorAll("[data-gpa-term]"), row => {
        const raw = row.dataset.gpa;
        const gpa = raw == null || raw === "" ? null : Number(raw);
        return { term: row.dataset.gpaTerm, gpa: gpa !== null && gpa >= 0 && gpa <= 4 ? gpa : null };
    });
    const viewport = canvas.parentElement;
    const colors = getComputedStyle(canvas);
    const ink = colors.getPropertyValue("--muted").trim();
    const line = colors.getPropertyValue("--line").trim();
    const teal = colors.getPropertyValue("--teal").trim();
    const paper = colors.getPropertyValue("--paper").trim();

    function draw() {
        const width = Math.max(viewport.clientWidth, 250, 72 + (points.length - 1) * 78);
        const height = 225;
        const scale = window.devicePixelRatio || 1;
        canvas.width = Math.round(width * scale);
        canvas.height = Math.round(height * scale);
        canvas.style.width = `${width}px`;
        canvas.style.height = `${height}px`;
        context.setTransform(scale, 0, 0, scale, 0, 0);

        const left = 39;
        const right = width - 36;
        const top = 18;
        const bottom = height - 38;
        const step = (right - left) / Math.max(1, points.length - 1);
        const x = index => points.length === 1 ? (left + right) / 2 : left + index * step;
        const y = gpa => bottom - gpa / 4 * (bottom - top);

        context.font = "12px system-ui, sans-serif";
        context.fillStyle = ink;
        context.textBaseline = "middle";
        context.textAlign = "right";
        context.strokeStyle = line;
        context.lineWidth = 1;
        for (let tick = 0; tick <= 4; tick++) {
            context.beginPath();
            context.moveTo(left, y(tick));
            context.lineTo(right, y(tick));
            context.stroke();
            context.fillText(String(tick), left - 8, y(tick));
        }

        context.textAlign = "center";
        points.forEach((point, index) => context.fillText(point.term, x(index), bottom + 20, Math.max(64, step - 8)));

        context.strokeStyle = teal;
        context.lineWidth = 2.5;
        context.lineJoin = "round";
        context.beginPath();
        let preceding = false;
        points.forEach((point, index) => {
            if (point.gpa === null) {
                preceding = false;
                return;
            }

            if (preceding) {
                context.lineTo(x(index), y(point.gpa));
            } else {
                context.moveTo(x(index), y(point.gpa));
            }
            preceding = true;
        });
        context.stroke();

        context.fillStyle = teal;
        context.strokeStyle = paper;
        context.lineWidth = 1.5;
        points.forEach((point, index) => {
            if (point.gpa !== null) {
                context.beginPath();
                context.arc(x(index), y(point.gpa), 4.5, 0, Math.PI * 2);
                context.fill();
                context.stroke();
            }
        });
    }

    draw();
    new ResizeObserver(draw).observe(viewport);
})();
