// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// ---- Shared helpers (Member 1) ----
(function () {
    // <form data-confirm="Bạn có chắc không?"> asks before submitting.
    document.addEventListener('submit', function (e) {
        var message = e.target.getAttribute && e.target.getAttribute('data-confirm');
        if (message && !window.confirm(message)) {
            e.preventDefault();
            return;
        }
        // A submitted form is saved: the "Quay lại" warning below no longer applies.
        if ((e.target.method || '').toLowerCase() === 'post') { unsaved = false; }
    });

    // <button data-confirm-click="..."> asks before that one button submits (for forms with several buttons).
    document.addEventListener('click', function (e) {
        var btn = e.target.closest ? e.target.closest('[data-confirm-click]') : null;
        if (btn && !window.confirm(btn.getAttribute('data-confirm-click'))) {
            e.preventDefault();
        }
    });

    // ---- "Quay lại" with unsaved changes (Views/Shared/_NavButtons.cshtml, WarnUnsaved = true) ----
    // Typing in a POST form marks the page as unsaved. A page may also provide window.aitHasUnsaved()
    // (the exam page does) to decide itself.
    var unsaved = false;
    document.addEventListener('input', function (e) {
        var form = e.target.form;
        if (form && (form.method || '').toLowerCase() === 'post') { unsaved = true; }
    });
    document.addEventListener('click', function (e) {
        var link = e.target.closest ? e.target.closest('[data-warn-unsaved="true"]') : null;
        if (!link) { return; }
        var hasUnsaved = typeof window.aitHasUnsaved === 'function' ? window.aitHasUnsaved() : unsaved;
        if (!hasUnsaved) { return; }
        if (window.confirm(link.getAttribute('data-warn-message') || window.aitUnsavedMessage ||
            'Bạn có thay đổi chưa lưu. Rời trang này thì các thay đổi sẽ mất. Vẫn quay lại?')) {
            window.aitLeaveConfirmed = true; // the page's own beforeunload warning must not ask a second time
        } else {
            e.preventDefault();
        }
    });

    // <button type="button" data-toggle-password="#inputId"> shows / hides a password field.
    document.addEventListener('click', function (e) {
        var btn = e.target.closest ? e.target.closest('[data-toggle-password]') : null;
        if (!btn) { return; }
        var input = document.querySelector(btn.getAttribute('data-toggle-password'));
        if (!input) { return; }
        var show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        btn.textContent = show ? 'Ẩn' : 'Hiện';
    });

    // ---- File inputs: refuse a wrong file at once, before the form is sent ----
    // The server checks again (Helpers/FileUploadHelper.cs), but a refused upload there loses what was typed in the form.
    var MAX_FILE = 20 * 1024 * 1024;
    var ZIP = [0x50, 0x4B, 0x03, 0x04];
    var SIGNATURES = { docx: ZIP, xlsx: ZIP, pptx: ZIP, pdf: [0x25, 0x50, 0x44, 0x46] };
    document.addEventListener('change', function (e) {
        var input = e.target;
        if (!input || input.type !== 'file' || !input.files || !input.files[0]) { return; }
        var file = input.files[0];
        var ext = (file.name.split('.').pop() || '').toLowerCase();
        var refuse = function (message) { input.value = ''; window.alert(message); };
        var accepted = (input.accept || '').toLowerCase().split(',').map(function (a) { return a.trim(); })
            .filter(function (a) { return a.charAt(0) === '.'; });
        if (accepted.length && accepted.indexOf('.' + ext) < 0) { refuse('Chỉ chấp nhận tệp ' + accepted.join(', ') + '.'); return; }
        if (file.size > MAX_FILE) { refuse('Tệp vượt quá giới hạn 20MB. Hãy chọn tệp nhỏ hơn.'); return; }
        var signature = SIGNATURES[ext];
        if (!signature) { return; }
        file.slice(0, 4).arrayBuffer().then(function (buffer) {
            var bytes = new Uint8Array(buffer);
            var ok = signature.every(function (b, k) { return bytes[k] === b; });
            if (!ok && input.files[0] === file) { refuse('Nội dung tệp không đúng định dạng .' + ext + ' (tệp hỏng hoặc bị đổi đuôi).'); }
        });
    });
})();