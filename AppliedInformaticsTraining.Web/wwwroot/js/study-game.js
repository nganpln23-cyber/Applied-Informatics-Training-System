// Learner game page (Views/StudyGames/Play.cshtml). Builds the form fields; grading is done on the server.
(function () {
    'use strict';
    var form = document.getElementById('game-form');
    if (!form) return;
    var type = parseInt(form.getAttribute('data-type'), 10);
    var started = Date.now();
    var clock = document.getElementById('game-clock');
    var submitting = false;

    function elapsed() { return Math.round((Date.now() - started) / 1000); }
    setInterval(function () {
        var s = elapsed();
        if (clock) clock.textContent = Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0');
    }, 1000);

    function hidden(container, name, value) {
        var input = document.createElement('input');
        input.type = 'hidden'; input.name = name; input.value = value;
        container.appendChild(input);
    }

    form.addEventListener('submit', function () {
        submitting = true;
        document.getElementById('game-seconds').value = String(elapsed());
    });
    window.aitHasUnsaved = function () { return !submitting; };
    window.aitUnsavedMessage = 'Bạn chưa nộp bài. Rời trang sẽ mất kết quả lượt chơi này?';

    // ---------------------------------------------------------------- 1. Flashcard
    if (type === 1) {
        var cards = Array.prototype.slice.call(form.querySelectorAll('.flashcard'));
        var index = 0, known = 0, unknown = 0;
        var knownBox = document.getElementById('fc-known-inputs');

        var show = function () {
            cards.forEach(function (c, i) { c.hidden = i !== index; });
            document.getElementById('fc-index').textContent = String(Math.min(index + 1, cards.length));
            document.getElementById('fc-bar').style.width = Math.round(index * 100 / cards.length) + '%';
        };
        var flip = function () { if (cards[index]) cards[index].classList.toggle('flipped'); };
        var mark = function (remembered) {
            var card = cards[index];
            if (!card) return;
            if (remembered) { known++; hidden(knownBox, 'Known', card.getAttribute('data-id')); } else { unknown++; }
            document.getElementById('fc-known').textContent = String(known);
            document.getElementById('fc-unknown').textContent = String(unknown);
            index++;
            if (index >= cards.length) {
                document.getElementById('fc-bar').style.width = '100%';
                submitting = true;
                document.getElementById('game-seconds').value = String(elapsed());
                form.submit();
                return;
            }
            show();
        };

        form.addEventListener('click', function (e) {
            if (e.target.closest('.flashcard-inner')) { flip(); return; }
            var btn = e.target.closest('[data-fc]');
            if (!btn) return;
            var a = btn.getAttribute('data-fc');
            if (a === 'flip') flip(); else mark(a === 'yes');
        });
        document.addEventListener('keydown', function (e) {
            if (e.target.matches('input, textarea')) return;
            if (e.key === ' ') { e.preventDefault(); flip(); }
            else if (e.key === 'ArrowRight') mark(true);
            else if (e.key === 'ArrowLeft') mark(false);
        });
        show();
    }

    // ---------------------------------------------------------------- 2. Matching
    if (type === 2) {
        var inputs = document.getElementById('match-inputs');
        var selected = null;
        var pairs = {}; // left id -> right button
        var colors = 8, nextColor = 0;

        var unpair = function (leftId) {
            var right = pairs[leftId];
            if (!right) return;
            var left = form.querySelector('.match-left[data-id="' + leftId + '"]');
            [left, right].forEach(function (b) { b.classList.remove('paired'); b.removeAttribute('data-color'); });
            right.removeAttribute('data-left');
            delete pairs[leftId];
        };
        var sync = function () {
            inputs.innerHTML = '';
            Object.keys(pairs).forEach(function (id) { hidden(inputs, 'Answers[' + id + ']', pairs[id].getAttribute('data-text')); });
        };

        form.addEventListener('click', function (e) {
            var b = e.target.closest('.match-item');
            if (!b) return;
            if (b.classList.contains('match-left')) {
                var id = b.getAttribute('data-id');
                if (pairs[id]) { unpair(id); sync(); return; }
                if (selected) selected.classList.remove('selected');
                selected = b === selected ? null : b;
                if (selected) selected.classList.add('selected');
            } else {
                var owner = b.getAttribute('data-left');
                if (owner) { unpair(owner); sync(); return; }
                if (!selected) { b.classList.add('shake'); setTimeout(function () { b.classList.remove('shake'); }, 300); return; }
                var leftId = selected.getAttribute('data-id');
                var color = String(nextColor++ % colors);
                [selected, b].forEach(function (x) { x.classList.add('paired'); x.classList.remove('selected'); x.setAttribute('data-color', color); });
                b.setAttribute('data-left', leftId);
                pairs[leftId] = b;
                selected = null;
                sync();
            }
        });
        form.addEventListener('submit', function (e) {
            var left = form.querySelectorAll('.match-left').length - Object.keys(pairs).length;
            if (left > 0 && !confirm('Còn ' + left + ' ô chưa ghép. Vẫn nộp bài?')) { e.preventDefault(); submitting = false; }
        }, true);
    }

    // ---------------------------------------------------------------- 3 / 4. Fill in the blank, true / false
    if (type === 3 || type === 4) {
        form.addEventListener('submit', function (e) {
            var empty = 0;
            form.querySelectorAll('.game-list > li').forEach(function (li) {
                var filled = type === 3 ? li.querySelector('input').value.trim() !== '' : !!li.querySelector('input:checked');
                if (!filled) empty++;
            });
            if (empty > 0 && !confirm('Còn ' + empty + ' câu chưa trả lời. Vẫn nộp bài?')) { e.preventDefault(); submitting = false; }
        }, true);
        if (type === 3) {
            // Enter jumps to the next blank instead of submitting.
            form.addEventListener('keydown', function (e) {
                if (e.key !== 'Enter' || !e.target.classList.contains('fill-input')) return;
                e.preventDefault();
                var all = Array.prototype.slice.call(form.querySelectorAll('.fill-input'));
                var next = all[all.indexOf(e.target) + 1];
                if (next) next.focus(); else document.getElementById('game-submit').focus();
            });
        }
    }

    // ---------------------------------------------------------------- 5. Ordering
    if (type === 5) {
        var list = document.getElementById('order-list');
        var dragging = null;
        var renumber = function () {
            list.querySelectorAll('.order-item').forEach(function (li, i) {
                li.querySelector('.order-no').textContent = String(i + 1);
                li.querySelector('input').name = 'Order[' + i + ']';
            });
        };
        list.addEventListener('click', function (e) {
            var btn = e.target.closest('[data-order-move]');
            if (!btn) return;
            var li = btn.closest('.order-item');
            var dir = parseInt(btn.getAttribute('data-order-move'), 10);
            var other = dir < 0 ? li.previousElementSibling : li.nextElementSibling;
            if (!other) return;
            if (dir < 0) list.insertBefore(li, other); else list.insertBefore(other, li);
            renumber();
            btn.focus();
        });
        list.addEventListener('dragstart', function (e) {
            dragging = e.target.closest('.order-item');
            if (dragging) { dragging.classList.add('dragging'); e.dataTransfer.effectAllowed = 'move'; }
        });
        list.addEventListener('dragend', function () { if (dragging) dragging.classList.remove('dragging'); dragging = null; renumber(); });
        list.addEventListener('dragover', function (e) {
            if (!dragging) return;
            e.preventDefault();
            var over = e.target.closest('.order-item');
            if (!over || over === dragging) return;
            var rect = over.getBoundingClientRect();
            list.insertBefore(dragging, e.clientY > rect.top + rect.height / 2 ? over.nextElementSibling : over);
        });
    }
})();
