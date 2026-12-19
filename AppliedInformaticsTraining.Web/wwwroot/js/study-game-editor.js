// Review game form (Views/Shared/StudyGames/Form.cshtml): column labels and hints per game type,
// add / remove / reorder rows, then renumber Items[i].* names.
(function () {
    'use strict';
    var list = document.getElementById('game-items');
    var tpl = document.getElementById('item-template');
    var form = document.getElementById('game-form');
    var typeSelect = document.getElementById('game-type');
    if (!list || !tpl || !form || !typeSelect) return;

    // 1 Flashcard, 2 Matching, 3 FillBlank, 4 TrueFalse, 5 Ordering (Models/StudyGame.cs)
    var types = {
        1: { prompt: 'Mặt trước (thuật ngữ / câu hỏi)', answer: 'Mặt sau (giải nghĩa)', truth: false, max: 60,
             hint: 'Flashcard: học viên lật thẻ để xem mặt sau, rồi tự đánh dấu "Đã nhớ" hoặc "Chưa nhớ". Cần ít nhất 2 thẻ.' },
        2: { prompt: 'Vế trái', answer: 'Vế phải (khớp với vế trái)', truth: false, max: 12,
             hint: 'Ghép cặp: học viên nối mỗi vế trái với vế phải tương ứng. 3–12 cặp; các vế không được trùng nhau.' },
        3: { prompt: 'Câu có chỗ trống ___ (3 dấu gạch dưới)', answer: 'Đáp án (nhiều đáp án cách nhau bởi |)', truth: false, max: 60,
             hint: 'Điền khuyết: mỗi câu có đúng một chỗ trống "___". Chấm không phân biệt hoa thường và khoảng trắng thừa. Ví dụ: "Phím tắt in đậm là ___" – đáp án "Ctrl+B|Ctrl + B".' },
        4: { prompt: 'Nhận định', answer: 'Giải thích (hiện sau khi nộp, không bắt buộc)', truth: true, max: 60,
             hint: 'Đúng / Sai: đánh dấu ô "Đúng" nếu nhận định đúng, bỏ trống nếu sai.' },
        5: { prompt: 'Bước (nhập theo ĐÚNG thứ tự)', answer: '', truth: false, max: 12,
             hint: 'Sắp xếp: nhập các bước theo đúng thứ tự; học viên nhận các bước bị xáo trộn và phải sắp xếp lại. 3–12 bước, không trùng nhau.' }
    };

    function current() { return types[typeSelect.value] || types[1]; }

    function applyType() {
        var t = current();
        list.setAttribute('data-type', typeSelect.value);
        document.getElementById('type-hint').textContent = t.hint;
        document.getElementById('head-prompt').textContent = t.prompt;
        document.getElementById('head-answer').textContent = t.answer;
        document.getElementById('head-answer').hidden = !t.answer;
        document.getElementById('head-truth').hidden = !t.truth;
        list.querySelectorAll('.game-item-row').forEach(function (row) {
            row.querySelector('.game-answer').hidden = !t.answer;
            row.querySelector('.game-answer').placeholder = t.answer;
            row.querySelector('.game-prompt').placeholder = t.prompt;
            row.querySelector('.game-truth').hidden = !t.truth;
        });
    }

    function renumber() {
        list.querySelectorAll('.game-item-row').forEach(function (row, i) {
            row.querySelector('.game-item-no').textContent = String(i + 1);
            row.querySelectorAll('[name^="Items["]').forEach(function (input) {
                input.name = input.name.replace(/^Items\[[^\]]*\]/, 'Items[' + i + ']');
            });
        });
    }

    function addRow() {
        if (list.querySelectorAll('.game-item-row').length >= current().max) { alert('Dạng này tối đa ' + current().max + ' mục.'); return null; }
        list.insertAdjacentHTML('beforeend', tpl.innerHTML.replace(/__i__/g, String(list.children.length)));
        renumber();
        applyType();
        return list.lastElementChild;
    }

    document.getElementById('add-item').addEventListener('click', function () {
        var row = addRow();
        if (row) row.querySelector('.game-prompt').focus();
    });

    list.addEventListener('click', function (e) {
        var btn = e.target.closest('button');
        if (!btn) return;
        var row = btn.closest('.game-item-row');
        if (btn.hasAttribute('data-row-remove')) {
            if (list.querySelectorAll('.game-item-row').length <= 1) return;
            row.remove();
        } else if (btn.hasAttribute('data-row-move')) {
            var dir = parseInt(btn.getAttribute('data-row-move'), 10);
            var other = dir < 0 ? row.previousElementSibling : row.nextElementSibling;
            if (!other) return;
            if (dir < 0) list.insertBefore(row, other); else list.insertBefore(other, row);
        }
        renumber();
    });

    typeSelect.addEventListener('change', applyType);
    applyType();

    var submitting = false;
    form.addEventListener('submit', function () { submitting = true; renumber(); }, true);
    window.aitHasUnsaved = function () { return !submitting; };
    window.aitUnsavedMessage = 'Trò chơi chưa được lưu. Rời trang sẽ mất các thay đổi?';
})();
