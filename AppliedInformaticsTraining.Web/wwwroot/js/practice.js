// Member 3 - practice mode. One question at a time; answers are graded on the server (/Practice/Check).
(function () {
    var root = document.getElementById('practice');
    if (!root) return;

    var token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    var sections = Array.prototype.slice.call(root.querySelectorAll('.practice-question'));
    var total = sections.length, answered = 0, correct = 0, current = 0;
    var shownAt = Date.now();

    // The AI "Explain" button only makes sense after the learner has answered (the server checks this too).
    sections.forEach(function (s) {
        var explain = s.querySelector('[data-assistant="Explain"]');
        if (explain) explain.hidden = true;
    });

    function show(index) {
        sections[current].hidden = true;
        current = index;
        sections[current].hidden = false;
        shownAt = Date.now();
        document.getElementById('pr-current').textContent = String(current + 1);
        sections[current].scrollIntoView({ behavior: 'smooth', block: 'start' });
    }

    function updateStats() {
        document.getElementById('pr-answered').textContent = String(answered);
        document.getElementById('pr-correct').textContent = String(correct);
        document.getElementById('pr-bar').style.width = (answered * 100 / total) + '%';
    }

    function finish() {
        sections[current].hidden = true;
        root.querySelector('.practice-summary').hidden = false;
        document.getElementById('sum-correct').textContent = String(correct);
        document.getElementById('sum-total').textContent = String(answered);
        document.getElementById('sum-percent').textContent = answered ? Math.round(correct * 100 / answered) : '0';
    }

    async function check(section) {
        var selected = Array.prototype.map.call(section.querySelectorAll('input:checked'), function (i) { return Number(i.value); });
        var feedback = section.querySelector('.practice-feedback');
        var title = feedback.querySelector('.feedback-title');
        if (selected.length === 0) {
            feedback.hidden = false;
            feedback.className = 'practice-feedback is-info';
            title.textContent = 'Hãy chọn đáp án trước.';
            return;
        }

        var button = section.querySelector('[data-check]');
        button.disabled = true;
        try {
            var response = await fetch('/Practice/Check', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({
                    questionId: Number(section.dataset.questionId),
                    selectedOptionIds: selected,
                    seconds: Math.round((Date.now() - shownAt) / 1000)
                })
            });
            var data = await response.json();
            feedback.hidden = false;
            if (!data.ok) {
                feedback.className = 'practice-feedback is-info';
                title.textContent = data.message || 'Không kiểm tra được câu trả lời này.';
                button.disabled = false;
                return;
            }

            answered++;
            if (data.isCorrect) correct++;
            updateStats();

            feedback.className = 'practice-feedback ' + (data.isCorrect ? 'is-correct' : 'is-wrong');
            title.textContent = data.isCorrect ? '✔ Correct!' : '✘ Not quite. The correct answer is highlighted.';
            var explanation = feedback.querySelector('.explanation');
            if (data.explanation) { explanation.hidden = false; explanation.textContent = 'Giải thích: ' + data.explanation; }

            section.querySelectorAll('.answer-option').forEach(function (label) {
                var id = Number(label.dataset.optionId);
                label.querySelector('input').disabled = true;
                if (data.correctOptionIds.indexOf(id) >= 0) label.classList.add('opt-correct');
                else if (data.selectedOptionIds.indexOf(id) >= 0) label.classList.add('opt-wrong');
            });

            button.hidden = true;
            section.querySelector('[data-nav="next"]').hidden = false;

            var panel = section.querySelector('.assistant-panel');
            if (panel) {
                panel.dataset.selected = data.selectedOptionIds.join(',');
                var explain = panel.querySelector('[data-assistant="Explain"]');
                if (explain) explain.hidden = false;
                var hint = panel.querySelector('[data-assistant="Hint"]');
                if (hint) hint.hidden = true;
            }
        } catch (e) {
            feedback.hidden = false;
            feedback.className = 'practice-feedback is-info';
            title.textContent = 'Lỗi kết nối - vui lòng thử lại.';
            button.disabled = false;
        }
    }

    root.addEventListener('click', function (e) {
        var section = e.target.closest('.practice-question');
        if (!section) return;
        if (e.target.closest('[data-check]')) { check(section); return; }
        var nav = e.target.closest('[data-nav]');
        if (!nav) return;
        if (nav.dataset.nav === 'prev' && current > 0) show(current - 1);
        if (nav.dataset.nav === 'next') { if (current < total - 1) show(current + 1); else finish(); }
    });
})();
