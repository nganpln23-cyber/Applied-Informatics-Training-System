// Member 3 - exam matrix editor: add/remove rules, renumber field names, show available questions.
(function () {
    var table = document.getElementById('rules-table');
    if (!table) return;
    var body = table.querySelector('tbody');
    var availability = window.examAvailability || {};

    function renumber() {
        Array.prototype.forEach.call(body.querySelectorAll('.rule-row'), function (row, i) {
            row.querySelector('.rule-topic').name = 'Rules[' + i + '].TopicId';
            row.querySelector('.rule-difficulty').name = 'Rules[' + i + '].Difficulty';
            row.querySelector('.rule-count').name = 'Rules[' + i + '].QuestionCount';
        });
    }

    function refresh() {
        var total = 0;
        Array.prototype.forEach.call(body.querySelectorAll('.rule-row'), function (row) {
            var count = Number(row.querySelector('.rule-count').value) || 0;
            total += count;
            var a = availability[row.querySelector('.rule-topic').value];
            var cell = row.querySelector('.rule-available');
            if (!a) { cell.textContent = '—'; cell.classList.remove('text-danger'); return; }
            var d = row.querySelector('.rule-difficulty').value;
            var have = d === 'Easy' ? a.easy : d === 'Medium' ? a.medium : d === 'Hard' ? a.hard : a.total;
            cell.textContent = 'có ' + have + ' câu';
            cell.classList.toggle('text-danger', count > have);
        });
        var t = document.getElementById('matrix-total');
        t.textContent = String(total);
        t.classList.toggle('text-danger', total > 200 || total < 1);
    }

    document.getElementById('rule-add').addEventListener('click', function () {
        var row = document.getElementById('rule-template').content.firstElementChild.cloneNode(true);
        body.appendChild(row);
        renumber();
        refresh();
    });

    body.addEventListener('click', function (e) {
        if (!e.target.closest('.rule-remove')) return;
        if (body.querySelectorAll('.rule-row').length <= 1) return; // keep at least one row
        e.target.closest('.rule-row').remove();
        renumber();
        refresh();
    });

    body.addEventListener('input', refresh);
    body.addEventListener('change', refresh);
    renumber();
    refresh();
})();

// Selection mode (random matrix / manual pick) and the manual question picker.
(function () {
    var radios = document.querySelectorAll('[data-mode-radio]');
    if (!radios.length) return;

    function applyMode() {
        var checked = document.querySelector('[data-mode-radio]:checked');
        var mode = checked ? checked.value : 'Random';
        Array.prototype.forEach.call(document.querySelectorAll('[data-mode-panel]'), function (panel) {
            var active = panel.getAttribute('data-mode-panel') === mode;
            panel.hidden = !active;
            // Inputs of the hidden mode are not posted, so the server only sees the chosen mode's data.
            Array.prototype.forEach.call(panel.querySelectorAll('input, select'), function (el) {
                if (el.id && el.id.indexOf('picker-') === 0) return;
                el.disabled = !active;
            });
        });
    }
    Array.prototype.forEach.call(radios, function (r) { r.addEventListener('change', applyMode); });
    applyMode();

    var table = document.getElementById('picker-table');
    if (!table) return;
    var search = document.getElementById('picker-search');
    var topic = document.getElementById('picker-topic');
    var only = document.getElementById('picker-only');
    var total = document.getElementById('picked-total');

    function filter() {
        var text = (search.value || '').trim().toLowerCase();
        Array.prototype.forEach.call(table.tBodies[0].rows, function (row) {
            var box = row.querySelector('.picker-check');
            var show = (!topic.value || row.getAttribute('data-topic') === topic.value)
                && (!text || row.querySelector('.picker-text').textContent.toLowerCase().indexOf(text) >= 0)
                && (!only.checked || box.checked);
            row.hidden = !show;
        });
    }
    function count() {
        var n = table.querySelectorAll('.picker-check:checked').length;
        total.textContent = String(n);
        total.classList.toggle('text-danger', n > 200);
    }
    search.addEventListener('input', filter);
    topic.addEventListener('change', filter);
    only.addEventListener('change', filter);
    table.addEventListener('change', function () { count(); if (only.checked) filter(); });
    count();
})();
