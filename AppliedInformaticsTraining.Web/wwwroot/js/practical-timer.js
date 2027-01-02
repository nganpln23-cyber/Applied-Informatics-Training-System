// Countdown of a practical exercise. The server owns the deadline; this is a display that also hands in the work at zero.
(function () {
    var el = document.querySelector('[data-practical-timer]'), panel = document.getElementById('submit-panel');
    if (!el) return;
    var deadline = Date.now() + Number(el.dataset.practicalTimer) * 1000, form = panel && panel.querySelector('form');
    var expiredOnLoad = Number(el.dataset.practicalTimer) <= 0;
    (function tick() {
        var left = Math.max(0, Math.round((deadline - Date.now()) / 1000));
        el.textContent = String(Math.floor(left / 60)).padStart(2, '0') + ':' + String(left % 60).padStart(2, '0');
        el.classList.toggle('warning', left <= 300 && left > 60);
        el.classList.toggle('danger', left <= 60);
        if (left > 0) { setTimeout(tick, 1000); return; }
        // requestSubmit runs the editors' submit handlers, so the online answer is included.
        if (form && !expiredOnLoad) form.requestSubmit();
    })();
})();
