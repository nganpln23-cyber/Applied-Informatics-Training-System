// Online answer of a practical exercise (Quill 2, wwwroot/lib/quill).
//  [data-online-editor]  editable; writes the Delta JSON into the hidden input named by data-target on submit.
//  [data-online-view]    read-only rendering of a stored Delta (learner's own answer, instructor grading page).
// The stored JSON is checked again on the server (Helpers/OnlineAnswerHelper.cs).
(function () {
    'use strict';
    if (typeof Quill === 'undefined') return;

    var MAX_SIDE = 1280;          // images are resized so the answer stays well below the 4 MB limit
    var MAX_TOTAL = 3900000;
    var MAX_IMAGES = 10;

    function parse(json) {
        if (!json) return null;
        try { return JSON.parse(json); } catch (e) { return null; }
    }

    function resizeImage(file) {
        return new Promise(function (resolve, reject) {
            if (!/^image\/(png|jpeg|gif|webp)$/.test(file.type)) { reject('Chỉ chèn được ảnh PNG, JPEG, GIF hoặc WEBP.'); return; }
            var reader = new FileReader();
            reader.onerror = function () { reject('Không đọc được ảnh.'); };
            reader.onload = function () {
                var img = new Image();
                img.onerror = function () { reject('Không đọc được ảnh.'); };
                img.onload = function () {
                    var scale = Math.min(1, MAX_SIDE / Math.max(img.width, img.height));
                    var canvas = document.createElement('canvas');
                    canvas.width = Math.round(img.width * scale);
                    canvas.height = Math.round(img.height * scale);
                    var ctx = canvas.getContext('2d');
                    ctx.fillStyle = '#fff';
                    ctx.fillRect(0, 0, canvas.width, canvas.height);
                    ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
                    resolve(canvas.toDataURL('image/jpeg', 0.82));
                };
                img.src = reader.result;
            };
            reader.readAsDataURL(file);
        });
    }

    function countImages(delta) {
        return delta.ops.filter(function (op) { return op.insert && op.insert.image; }).length;
    }

    document.querySelectorAll('[data-online-view]').forEach(function (el) {
        var q = new Quill(el, { theme: 'snow', readOnly: true, modules: { toolbar: false } });
        var content = parse(el.getAttribute('data-content'));
        if (content) q.setContents(content);
    });

    function initEditor(el) {
        if (el.aitQuill) return el.aitQuill;
        var form = el.closest('form');
        var scope = el.closest('[data-online-scope]') || form;
        // Resolved once: the lesson editor renumbers input names (Slides[i].Content) when slides move.
        var hidden = scope.querySelector('input[name="' + el.getAttribute('data-target') + '"]');
        var counter = scope.querySelector('[data-online-size]');

        var quill = new Quill(el, {
            theme: 'snow',
            placeholder: el.getAttribute('data-placeholder') || 'Viết bài làm của bạn tại đây...',
            modules: {
                toolbar: {
                    container: [
                        [{ header: [1, 2, 3, false] }],
                        ['bold', 'italic', 'underline', 'strike'],
                        [{ color: [] }, { background: [] }],
                        [{ list: 'ordered' }, { list: 'bullet' }, { align: [] }],
                        ['blockquote', 'code-block', 'link', 'image'],
                        ['clean']
                    ],
                    handlers: {
                        image: function () {
                            var input = document.createElement('input');
                            input.type = 'file';
                            input.accept = 'image/png,image/jpeg,image/gif,image/webp';
                            input.onchange = function () {
                                var file = input.files && input.files[0];
                                if (!file) return;
                                if (countImages(quill.getContents()) >= MAX_IMAGES) { alert('Chỉ được chèn tối đa ' + MAX_IMAGES + ' ảnh.'); return; }
                                resizeImage(file).then(function (dataUrl) {
                                    var range = quill.getSelection(true);
                                    quill.insertEmbed(range ? range.index : quill.getLength(), 'image', dataUrl, 'user');
                                }, function (msg) { alert(msg); });
                            };
                            input.click();
                        }
                    }
                }
            }
        });

        var initial = parse(el.getAttribute('data-content'));
        if (initial) quill.setContents(initial);

        // Pasted / dropped images can be large originals: re-encode them like the toolbar button does.
        quill.root.addEventListener('paste', function (e) {
            var items = (e.clipboardData && e.clipboardData.files) || [];
            if (!items.length) return;
            e.preventDefault();
            Array.prototype.forEach.call(items, function (file) {
                resizeImage(file).then(function (dataUrl) {
                    var range = quill.getSelection(true);
                    quill.insertEmbed(range ? range.index : quill.getLength(), 'image', dataUrl, 'user');
                }, function (msg) { alert(msg); });
            });
        }, true);

        function serialize() {
            var delta = quill.getContents();
            var empty = quill.getText().trim().length === 0 && countImages(delta) === 0;
            return empty ? '' : JSON.stringify(delta);
        }

        function updateSize() {
            if (!counter) return;
            var kb = Math.round(serialize().length / 1024);
            counter.textContent = kb > 0 ? 'Dung lượng bài làm: ' + kb + ' KB / ~3800 KB' : '';
            counter.classList.toggle('text-danger', kb * 1024 > MAX_TOTAL);
        }
        quill.on('text-change', updateSize);
        updateSize();

        form.addEventListener('submit', function (e) {
            var json = serialize();
            if (json.length > MAX_TOTAL) {
                e.preventDefault();
                alert('Bài làm trực tuyến quá lớn. Hãy bớt ảnh hoặc dùng ảnh nhỏ hơn.');
                return;
            }
            hidden.value = json;
        });
        el.aitQuill = quill;
        return quill;
    }

    window.aitInitOnlineEditor = initEditor;
    document.querySelectorAll('[data-online-editor]').forEach(initEditor);
})();
