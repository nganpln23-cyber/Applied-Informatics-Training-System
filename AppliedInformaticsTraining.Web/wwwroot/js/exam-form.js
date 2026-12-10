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
