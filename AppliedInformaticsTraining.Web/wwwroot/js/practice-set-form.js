// Practice set form: filter the practical bank picker by application / text and count the picked exercises.
(function () {
    var table = document.getElementById('picker-table');
    if (!table) return;
    var search = document.getElementById('picker-search');
    var app = document.getElementById('picker-app');
    var only = document.getElementById('picker-only');
    var total = document.getElementById('picked-total');

    function filter() {
        var text = (search.value || '').trim().toLowerCase();
        Array.prototype.forEach.call(table.tBodies[0].rows, function (row) {
            var box = row.querySelector('.picker-check');
            row.hidden = !((!app.value || row.getAttribute('data-app') === app.value)
                && (!text || row.textContent.toLowerCase().indexOf(text) >= 0)
                && (!only.checked || box.checked));
        });
    }
    function count() {
        var n = table.querySelectorAll('.picker-check:checked').length;
        total.textContent = String(n);
        total.classList.toggle('text-danger', n > 50 || n === 0);
    }
    search.addEventListener('input', filter);
    app.addEventListener('change', filter);
    only.addEventListener('change', filter);
    table.addEventListener('change', function () { count(); if (only.checked) filter(); });
    count();
})();
