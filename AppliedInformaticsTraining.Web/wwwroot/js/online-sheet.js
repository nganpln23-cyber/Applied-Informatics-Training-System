// Online spreadsheet (Jspreadsheet CE 4 + jSuites, MIT, wwwroot/lib/jspreadsheet).
//  [data-sheet-editor]   data-target: name of the hidden input receiving {"cells":[[...]]} on submit
//                        data-content: starting data (same JSON)   data-readonly="true": view only
//                        data-check-url: optional URL to POST {exerciseId, sheet} for an automatic check
// Formulas typed by the learner ("=SUM(B2:D2)") are kept as text; the server checks them with ClosedXML.
(function () {
    'use strict';
    if (typeof jspreadsheet === 'undefined') return;

    var MIN_COLS = 10, MIN_ROWS = 20, MAX_COLS = 30, MAX_ROWS = 200;

    function parse(json) {
        try { var o = JSON.parse(json || ''); return o && Array.isArray(o.cells) ? o.cells : []; } catch (e) { return []; }
    }

    function token() {
        var el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    function serialize(sheet) {
        var data = sheet.getData(false);
        var rows = data.slice(0, MAX_ROWS).map(function (r) {
            return r.slice(0, MAX_COLS).map(function (c) { return c === null || c === undefined ? '' : String(c); });
        });
        while (rows.length && rows[rows.length - 1].every(function (c) { return c.trim() === ''; })) rows.pop();
        return rows.length ? JSON.stringify({ cells: rows }) : '';
    }

    function renderResults(box, results) {
        box.innerHTML = '';
        if (!results.length) { box.textContent = 'Bài này chưa có tiêu chí tự kiểm tra.'; return; }
        var passed = results.filter(function (r) { return r.passed; }).length;
        var head = document.createElement('div');
        head.className = 'fw-semibold mb-1';
        head.textContent = 'Kết quả tự kiểm tra: đạt ' + passed + '/' + results.length + ' tiêu chí';
        box.appendChild(head);
        results.forEach(function (r) {
            var line = document.createElement('div');
            line.className = 'sheet-check-line ' + (r.passed ? 'ok' : 'fail');
            line.textContent = (r.passed ? '✔ ' : '✘ ') + r.criterion + ' — ' + r.message;
            box.appendChild(line);
        });
    }

    document.querySelectorAll('[data-sheet-editor]').forEach(function (el) {
        var readOnly = el.getAttribute('data-readonly') === 'true';
        var data = parse(el.getAttribute('data-content'));
        var cols = Math.max(MIN_COLS, data.reduce(function (m, r) { return Math.max(m, r.length); }, 0));

        var sheet = jspreadsheet(el, {
            data: data.length ? data : [[]],
            minDimensions: [cols, Math.max(MIN_ROWS, data.length + 5)],
            defaultColWidth: 100,
            tableOverflow: true,
            tableWidth: '100%',
            tableHeight: '420px',
            editable: !readOnly,
            allowInsertColumn: !readOnly,
            allowInsertRow: !readOnly,
            allowDeleteRow: !readOnly,
            allowDeleteColumn: !readOnly,
            parseFormulas: true,
            text: { noRecordsFound: 'Không có dữ liệu' }
        });
        el.aitSheet = sheet;

        var form = el.closest('form');
        var targetName = el.getAttribute('data-target');
        if (form && targetName) {
            form.addEventListener('submit', function () {
                var hidden = form.querySelector('input[name="' + targetName + '"]');
                if (hidden) hidden.value = serialize(sheet);
            });
        }

        var checkUrl = el.getAttribute('data-check-url');
        var checkBtn = checkUrl && document.querySelector('[data-sheet-check="' + el.id + '"]');
        var box = checkUrl && document.querySelector('[data-sheet-results="' + el.id + '"]');
        if (checkBtn && box) {
            checkBtn.addEventListener('click', function () {
                checkBtn.disabled = true;
                box.textContent = 'Đang kiểm tra...';
                fetch(checkUrl, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token() },
                    body: JSON.stringify({ exerciseId: parseInt(el.getAttribute('data-exercise-id'), 10), sheet: serialize(sheet) })
                }).then(function (r) { return r.json(); }).then(function (res) {
                    if (!res.ok) { box.textContent = res.message || 'Không kiểm tra được.'; return; }
                    renderResults(box, res.results || []);
                }).catch(function () { box.textContent = 'Không kết nối được máy chủ.'; })
                  .finally(function () { checkBtn.disabled = false; });
            });
        }
    });
})();
