// Member 5 - AI assistant panel. Works with Views/Shared/_AssistantPanel.cshtml.
// Usage on any learner page:  <partial name="_AssistantPanel" model="new AssistantPanelModel(questionId, allowHint, allowExplain)" />
// For "Explain", the page may set data-selected="12,15" on the panel with the learner's chosen option ids.
(function () {
    function token() {
        var input = document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    async function ask(panel, mode) {
        var output = panel.querySelector('.assistant-output');
        var source = panel.querySelector('.assistant-source');
        var error = panel.querySelector('.assistant-error');
        var buttons = panel.querySelectorAll('button');
        output.textContent = ''; source.textContent = ''; error.textContent = '';
        buttons.forEach(function (b) { b.disabled = true; });
        output.textContent = 'Thinking…';

        var selected = (panel.dataset.selected || '').split(',').map(Number).filter(function (n) { return n > 0; });
        try {
            var response = await fetch('/Assistant/' + mode, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token() },
                body: JSON.stringify({ questionId: Number(panel.dataset.questionId), selectedOptionIds: selected })
            });
            var data = await response.json();
            output.textContent = data.text || '';
            if (!data.ok) { error.textContent = data.message || 'Trợ lý không trả lời được.'; }
            else {
                source.textContent = data.source === 'ai' ? 'Câu trả lời do AI tạo - hãy đối chiếu với tài liệu môn học.'
                    : (data.message || 'Gợi ý có sẵn.');
            }
        } catch (e) {
            output.textContent = '';
            error.textContent = 'Không kết nối được trợ lý. Vui lòng thử lại.';
        } finally {
            buttons.forEach(function (b) { b.disabled = false; });
        }
    }

    document.addEventListener('click', function (e) {
        var button = e.target.closest('[data-assistant]');
        if (!button) return;
        e.preventDefault();
        ask(button.closest('.assistant-panel'), button.dataset.assistant);
    });
})();
