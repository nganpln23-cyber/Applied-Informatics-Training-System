// Member 3 - exam taking page. The server owns the deadline; this countdown is only a display.
// Answers are auto-saved (changed questions only) and sent again with the final submit.
(function () {
    var root = document.getElementById('exam');
    if (!root) return;

    var attemptId = Number(root.dataset.attemptId);
    var autosaveMs = Number(root.dataset.autosave || 15) * 1000;
    var deadline = Date.now() + Number(root.dataset.remaining) * 1000;
    var token = document.querySelector('#submit-form input[name="__RequestVerificationToken"]').value;
    var sections = Array.prototype.slice.call(root.querySelectorAll('.exam-question'));
    var palette = Array.prototype.slice.call(root.querySelectorAll('.palette-btn'));
    var dirty = {};          // attemptQuestionId -> true when changed since the last successful save
    var submitting = false;
    var saving = false;
    var current = 1;
    var saveSoon = null;
    var spent = {};          // attemptQuestionId -> seconds the question has been on screen
    sections.forEach(function (s) { spent[s.dataset.aq] = Number(s.dataset.spent || 0); });
    setInterval(function () {
        if (!submitting && document.visibilityState === 'visible') spent[sections[current - 1].dataset.aq]++;
    }, 1000);

    function selectionOf(section) {
        return Array.prototype.map.call(section.querySelectorAll('input[type=radio]:checked, input[type=checkbox][name^="aq-"]:checked'),
            function (i) { return Number(i.value); });
    }

    function allAnswers() {
        var map = {};
        sections.forEach(function (s) { map[s.dataset.aq] = selectionOf(s); });
        return map;
    }

    function refreshPalette() {
        var answered = 0;
        sections.forEach(function (s, i) {
            var has = selectionOf(s).length > 0;
            if (has) answered++;
            palette[i].classList.toggle('answered', has);
            palette[i].classList.toggle('flagged', s.querySelector('.flag-toggle').checked);
            palette[i].classList.toggle('current', Number(s.dataset.number) === current);
        });
        document.getElementById('answered-count').textContent = String(answered);
        return answered;
    }

    function go(n) {
        if (n < 1 || n > sections.length) return;
        sections[current - 1].hidden = true;
        current = n;
        sections[current - 1].hidden = false;
        refreshPalette();
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }

    function setStatus(text, isError) {
        var el = document.getElementById('save-status');
        el.textContent = text;
        el.classList.toggle('text-danger', !!isError);
    }

    async function save() {
        var ids = Object.keys(dirty);
        if (ids.length === 0 || saving || submitting) return;
        saving = true;
        var answers = {};
        ids.forEach(function (id) {
            var s = root.querySelector('.exam-question[data-aq="' + id + '"]');
            answers[id] = selectionOf(s);
            delete dirty[id];
        });
        setStatus('Đang lưu…');
        try {
            var res = await fetch('/Examination/Save', {
                method: 'POST', keepalive: true, // still sent when the page is being left
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ attemptId: attemptId, answers: answers, times: spent })
            });
            var data = await res.json();
            if (data.expired) { submitting = true; window.location.href = '/Examination/Result/' + attemptId; return; }
            if (!data.ok) { ids.forEach(function (id) { dirty[id] = true; }); setStatus(data.message || 'Không lưu được.', true); }
            else {
                deadline = Date.now() + data.remainingSeconds * 1000; // re-sync with the server clock
                setStatus('Đã lưu tất cả câu trả lời lúc ' + new Date().toLocaleTimeString());
            }
        } catch (e) {
            ids.forEach(function (id) { dirty[id] = true; });
            setStatus('Mất kết nối - câu trả lời sẽ được lưu khi có mạng trở lại.', true);
        } finally {
            saving = false;
        }
    }

    function submit() {
        if (submitting) return;
        submitting = true;
        document.getElementById('answersJson').value = JSON.stringify(allAnswers());
        document.getElementById('timesJson').value = JSON.stringify(spent);
        document.getElementById('submit-form').submit();
    }

    function askSubmit() {
        var answered = refreshPalette();
        var left = sections.length - answered;
        document.getElementById('confirm-text').textContent = left > 0
            ? 'Bạn còn ' + left + ' câu chưa trả lời. Câu chưa trả lời sẽ bị tính sai. Vẫn nộp bài?'
            : 'Bạn đã trả lời tất cả câu hỏi. Sau khi nộp sẽ không thể sửa câu trả lời.';
        bootstrap.Modal.getOrCreateInstance(document.getElementById('confirm-submit')).show();
    }

    function tick() {
        var remaining = Math.max(0, Math.round((deadline - Date.now()) / 1000));
        var h = Math.floor(remaining / 3600), m = Math.floor(remaining % 3600 / 60), s = remaining % 60;
        var text = (h > 0 ? h + ':' + String(m).padStart(2, '0') : String(m).padStart(2, '0')) + ':' + String(s).padStart(2, '0');
        var timer = document.getElementById('timer');
        timer.textContent = text;
        timer.classList.toggle('warning', remaining <= 300 && remaining > 60);
        timer.classList.toggle('danger', remaining <= 60);
        if (remaining <= 0) {
            setStatus('Hết giờ - đang nộp bài…');
            submit();
            return;
        }
        setTimeout(tick, 1000);
    }

    root.addEventListener('change', function (e) {
        var section = e.target.closest('.exam-question');
        if (!section) return;
        if (!e.target.classList.contains('flag-toggle')) {
            dirty[section.dataset.aq] = true;
            setStatus('Có thay đổi chưa lưu…');
            clearTimeout(saveSoon);
            saveSoon = setTimeout(save, 500); // save right after a change, not only every autosave interval
        }
        refreshPalette();
    });

    root.addEventListener('click', function (e) {
        var target = e.target.closest('[data-go]');
        if (target) { go(Number(target.dataset.go)); return; }
        if (e.target.closest('[data-submit]')) askSubmit();
    });

    document.getElementById('confirm-yes').addEventListener('click', submit);

    // Warn before leaving; browsers cannot fully prevent it, the server timer keeps running anyway.
    // The "Quay lại" button (_NavButtons, WarnUnsaved) asks through site.js with this message, then sets aitLeaveConfirmed.
    window.aitHasUnsaved = function () { return !submitting; };
    window.aitUnsavedMessage = 'Bài thi đang diễn ra và đồng hồ vẫn tiếp tục chạy khi bạn rời trang. '
        + 'Các câu đã chọn sẽ được lưu, nhưng hết giờ bài sẽ tự nộp. Vẫn rời trang làm bài?';
    window.addEventListener('beforeunload', function (e) {
        if (submitting) return;
        if (Object.keys(dirty).length > 0) save();
        if (window.aitLeaveConfirmed) return;
        e.preventDefault();
        e.returnValue = '';
    });

    // Integrity signal: record when the exam tab is hidden (shown to instructors, not proof of cheating).
    document.addEventListener('visibilitychange', function () {
        if (document.visibilityState !== 'hidden' || submitting) return;
        save();
        fetch('/Examination/TabHidden', {
            method: 'POST', keepalive: true,
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ attemptId: attemptId })
        }).catch(function () { });
    });

    // Integrity signal: when the connection comes back, report it (with the offline time) and save at once.
    var offlineSince = null;
    window.addEventListener('offline', function () { offlineSince = Date.now(); });
    window.addEventListener('online', function () {
        var seconds = offlineSince ? Math.round((Date.now() - offlineSince) / 1000) : 0;
        offlineSince = null;
        fetch('/Examination/Reconnected', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ attemptId: attemptId, offlineSeconds: seconds })
        }).catch(function () { });
        save();
    });
    setInterval(save, autosaveMs);
    refreshPalette();
    tick();
})();
