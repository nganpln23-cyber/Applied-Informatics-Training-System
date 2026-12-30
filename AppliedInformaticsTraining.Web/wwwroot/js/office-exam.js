// Office exam page: countdown, one project at a time, the learner's own ticks. The server owns the deadline and the marks.
(function () {
    var root = document.getElementById('office-exam');
    if (!root) return;
    var deadline = Date.now() + Number(root.dataset.remaining) * 1000;
    var key = 'office-exam-' + root.dataset.attempt;
    var projects = Array.from(root.querySelectorAll('.office-project'));
    var links = Array.from(root.querySelectorAll('.office-list button'));
    var timer = document.getElementById('timer');
    var form = document.getElementById('submit-form');
    var sending = false, finished = false;

    function show(n) {
        projects.forEach(function (p, i) { p.hidden = i !== n - 1; });
        links.forEach(function (b, i) {
            b.classList.toggle('current', i === n - 1);
            if (i === n - 1) b.setAttribute('aria-current', 'true'); else b.removeAttribute('aria-current');
        });
        history.replaceState(null, '', '#du-an-' + n);
    }
    root.addEventListener('click', function (e) {
        var b = e.target.closest('[data-go]');
        if (b) { show(Number(b.dataset.go)); window.scrollTo({ top: 0 }); }
    });
    var asked = Number((location.hash.match(/^#du-an-(\d+)$/) || [])[1]);
    show(asked >= 1 && asked <= projects.length ? asked : 1);
    window.scrollTo({ top: 0 });

    // Ticks stay on this computer only.
    var marks = {};
    try { marks = JSON.parse(localStorage.getItem(key)) || {}; } catch (e) { /* private mode */ }
    var boxes = Array.from(root.querySelectorAll('[data-mark]'));
    function count() {
        projects.forEach(function (p, i) {
            root.querySelector('[data-done="' + (i + 1) + '"]').textContent = p.querySelectorAll('[data-mark^="done"]:checked').length;
        });
    }
    boxes.forEach(function (box) {
        box.checked = !!marks[box.dataset.mark];
        box.addEventListener('change', function () {
            marks[box.dataset.mark] = box.checked;
            try { localStorage.setItem(key, JSON.stringify(marks)); } catch (e) { /* private mode */ }
            count();
        });
    });
    count();

    root.querySelectorAll('.office-upload').forEach(function (f) {
        var input = f.querySelector('input[type=file]');
        input.addEventListener('change', function () {
            if (!input.files.length || sending || finished) return;
            sending = true;
            f.classList.add('is-sending');
            f.querySelector('label span').textContent = 'Đang tải lên…';
            f.submit();
        });
    });
    form.addEventListener('submit', function (e) {
        if (finished) { e.preventDefault(); return; }
        finished = true;
        form.querySelector('button').disabled = true;
    });

    function tick() {
        var left = Math.max(0, Math.ceil((deadline - Date.now()) / 1000));
        timer.textContent = String(Math.floor(left / 60)).padStart(2, '0') + ':' + String(left % 60).padStart(2, '0');
        timer.classList.toggle('warning', left <= 600 && left > 120);
        timer.classList.toggle('danger', left <= 120);
        // An upload that is on its way ends on this page again, which closes the exam on the server.
        if (left === 0 && !sending && !finished) { finished = true; form.submit(); }
    }
    tick();
    setInterval(tick, 500);
    // Back button after an upload: the page from the cache would show an old state.
    window.addEventListener('pageshow', function (e) { if (e.persisted) location.reload(); });
})();
