function showReading(r) {
    const el = document.querySelector(`.sensor[data-topic="${r.topic}"]`);
    if (!el) return;
    const valEl = el.querySelector('.value');
    if (valEl) {
        if (r.unit === 'state') {
            valEl.textContent = r.value >= 0.5 ? 'ВІДЧИНЕНО (1)' : 'ЗАЧИНЕНО (0)';
        } else {
            valEl.textContent = `${r.value} ${r.unit}`;
        }
        el.classList.toggle('alarm', r.value > Number(el.dataset.max));
    }
}

async function refreshReadings() {
    try {
        const res = await fetch('/Scheme/Current');
        if (res.redirected) {
            window.location.reload();
            return;
        }
        if (!res.ok) return;
        const list = await res.json();
        for (const r of list) {
            showReading(r);
        }
    } catch (e) {
        console.warn('Failed to fetch readings', e);
    }
}

function showActuator(a) {
    const mode = a.mode || 'AUTO';
    const stateText = a.isOn ? 'УВІМК' : 'ВИМК';

    document.querySelectorAll(`.actuator[data-topic="${a.topic}"]`).forEach(el => {
        el.classList.toggle('on', a.isOn);
        el.classList.toggle('off', !a.isOn);
        el.querySelector('.state').textContent = `${stateText} [${mode}]`;
        el.title = a.reason || '';
    });

    document.querySelectorAll(`[data-control-topic="${a.topic}"]`).forEach(card => {
        const badge = card.querySelector('.mode-badge');
        if (badge) {
            badge.textContent = `${stateText} • ${mode}`;
            badge.className = 'badge mode-badge ' + (mode === 'MANUAL' ? 'bg-warning text-dark' : (a.isOn ? 'bg-success' : 'bg-secondary'));
        }
    });
}

async function refreshActuators() {
    try {
        const res = await fetch('/Scheme/Actuators');
        if (res.redirected) {
            window.location.reload();
            return;
        }
        if (!res.ok) return;
        const list = await res.json();
        list.forEach(showActuator);
    } catch (e) {
        console.error('Помилка оновлення механізмів', e);
    }
}

refreshReadings();
refreshActuators();
setInterval(refreshReadings, 1500);
setInterval(refreshActuators, 1000);
