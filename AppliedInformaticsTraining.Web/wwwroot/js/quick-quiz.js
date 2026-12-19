// Quick quiz page (Views/QuickQuiz/Play.cshtml): one question at a time, countdown, auto-submit when time is up.
// The server keeps the start time, so reloading the page does not give more time.
(function () {
    'use strict';
    var form = document.getElementById('quiz-form');
    var timer = document.getElementById('quiz-timer');
    if (!form || !timer) return;
    var sections = Array.prototype.slice.call(form.querySelectorAll('.quiz-question'));
    var palette = Array.prototype.slice.call(form.querySelectorAll('.palette-btn'));
    var bar = document.getElementById('quiz-time-bar');
    var limit = parseInt(timer.getAttribute('data-limit'), 10) || 1;
    var deadline = Date.now() + (parseInt(timer.getAttribute('data-remaining'), 10) || 0) * 1000;
    var current = 0, submitting = false;

    function go(i) {
        current = Math.max(0, Math.min(sections.length - 1, i));
        sections.forEach(function (s, k) { s.hidden = k !== current; });
        palette.forEach(function (b, k) { b.classList.toggle('current', k === current); });
    }
    function mark() {
        sections.forEach(function (s, k) { palette[k].classList.toggle('answered', !!s.querySelector('input:checked')); });
    }
    function submit() {
        if (submitting) return;
        submitting = true;
        form.submit();
    }

    form.addEventListener('change', function (e) {
        if (e.target.type !== 'radio') return;
        mark();
        var next = sections.findIndex(function (s, k) { return k > current && !s.querySelector('input:checked'); });
        if (next < 0) next = sections.findIndex(function (s) { return !s.querySelector('input:checked'); });
        if (next < 0) { setTimeout(submit, 300); return; } // all answered: hand in at once (faster = more bonus)
        setTimeout(function () { go(next); }, 250);
    });
    form.addEventListener('click', function (e) {
        var b = e.target.closest('[data-go]');
        if (b) { go(parseInt(b.getAttribute('data-go'), 10) - 1); return; }
        if (e.target.closest('[data-skip]')) go(current + 1 < sections.length ? current + 1 : 0);
    });
    document.addEventListener('keydown', function (e) {
        var n = parseInt(e.key, 10);
        if (n >= 1 && n <= 9) {
            var opt = sections[current].querySelectorAll('input[type=radio]')[n - 1];
            if (opt) { opt.checked = true; opt.dispatchEvent(new Event('change', { bubbles: true })); }
        }
    });
    form.addEventListener('submit', function () { submitting = true; });
    window.aitHasUnsaved = function () { return !submitting; };
    window.aitUnsavedMessage = 'Bạn đang thi nhanh. Rời trang thì đồng hồ vẫn chạy và bài có thể không được tính điểm.';

    function tick() {
        var left = Math.max(0, Math.ceil((deadline - Date.now()) / 1000));
        timer.textContent = left + 's';
        timer.classList.toggle('text-danger', left <= 10);
        if (bar) bar.style.width = Math.round(left * 100 / limit) + '%';
        if (left <= 0) { submit(); return; }
        setTimeout(tick, 250);
    }
    go(0);
    tick();
})();
