// Practical exercise form: automatic file check of each grading criterion (Word, PowerPoint, Excel).
(function () {
    var app = document.getElementById('OfficeApp'), box = document.getElementById('checklist-container');
    if (!app || !box) return;
    var ids = { Word: '1', Excel: '2', PowerPoint: '3' };
    var appIds = ids[app.value] ? function () { return ids[app.value]; } : function () { return app.value; };

    window.syncRules = function () {
        box.querySelectorAll('.checklist-row').forEach(function (row, i) {
            var select = row.querySelector('.rule-check select'), value = row.querySelector('.rule-value'), cells = row.querySelector('.auto-check');
            select.name = 'Checklists[' + i + '].CheckRule';
            value.name = 'Checklists[' + i + '].ExpectedValue';
            Array.prototype.forEach.call(select.options, function (o) {
                var other = !!o.dataset.app && o.dataset.app !== appIds();
                o.hidden = o.disabled = other;
                if (other && o.selected) select.value = '';
            });
            var example = select.selectedOptions[0] ? select.selectedOptions[0].dataset.example : '';
            // A disabled input is not posted, so the row sends one ExpectedValue only.
            value.hidden = value.disabled = !select.value || !example;
            value.placeholder = example || '';
            var useCells = appIds() === '2' && !select.value;
            cells.hidden = !useCells;
            cells.querySelectorAll('input').forEach(function (x) { x.disabled = !useCells; });
        });
    };
    app.addEventListener('change', window.syncRules);
    box.addEventListener('change', function (e) { if (e.target.closest('.rule-check')) window.syncRules(); });
    window.syncRules();
})();
