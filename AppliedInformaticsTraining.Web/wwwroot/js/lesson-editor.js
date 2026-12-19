// Lesson form (Views/Shared/Lessons/Form.cshtml): add / remove / reorder slides, then renumber Slides[i].* names.
(function () {
    'use strict';
    var list = document.getElementById('slides');
    var tpl = document.getElementById('slide-template');
    var form = document.getElementById('lesson-form');
    if (!list || !tpl || !form) return;

    function renumber() {
        list.querySelectorAll('.slide-card').forEach(function (card, i) {
            card.querySelector('.slide-number').textContent = 'Slide ' + (i + 1);
            card.querySelectorAll('[name^="Slides["]').forEach(function (input) {
                input.name = input.name.replace(/^Slides\[[^\]]*\]/, 'Slides[' + i + ']');
            });
        });
    }

    document.getElementById('add-slide').addEventListener('click', function () {
        if (list.querySelectorAll('.slide-card').length >= 40) { alert('Một bài học tối đa 40 slide.'); return; }
        var html = tpl.innerHTML.replace(/__i__/g, String(list.children.length));
        list.insertAdjacentHTML('beforeend', html);
        var card = list.lastElementChild;
        var editor = card.querySelector('[data-template]');
        editor.removeAttribute('data-template');
        editor.setAttribute('data-online-editor', '');
        window.aitInitOnlineEditor(editor);
        renumber();
        card.querySelector('.slide-title').focus();
    });

    list.addEventListener('click', function (e) {
        var btn = e.target.closest('button');
        if (!btn) return;
        var card = btn.closest('.slide-card');
        if (btn.hasAttribute('data-slide-remove')) {
            if (list.querySelectorAll('.slide-card').length <= 1) { alert('Bài học cần ít nhất một slide.'); return; }
            if (!confirm('Xoá slide này?')) return;
            card.remove();
        } else if (btn.hasAttribute('data-slide-move')) {
            var dir = parseInt(btn.getAttribute('data-slide-move'), 10);
            var other = dir < 0 ? card.previousElementSibling : card.nextElementSibling;
            if (!other) return;
            if (dir < 0) list.insertBefore(card, other); else list.insertBefore(other, card);
        }
        renumber();
    });

    // Leaving the page by the "back" button asks first (site.js reads window.aitHasUnsaved).
    var submitting = false;
    form.addEventListener('submit', function () { submitting = true; renumber(); }, true);
    window.aitHasUnsaved = function () { return !submitting; };
    window.aitUnsavedMessage = 'Bài học chưa được lưu. Rời trang sẽ mất các thay đổi?';
})();
