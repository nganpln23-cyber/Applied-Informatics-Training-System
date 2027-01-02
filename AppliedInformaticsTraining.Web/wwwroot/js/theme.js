// AIT theme: collapsible sidebar, page progress bar, scroll reveal, counters, parallax, tilt and tabs.
// Progressive enhancement only: every page works the same without this file.
(function () {
    'use strict';
    var root = document.documentElement;
    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    function store(key, value) { try { localStorage.setItem(key, value); } catch (e) { } }
    function all(sel, ctx) { return Array.prototype.slice.call((ctx || document).querySelectorAll(sel)); }

    // ---- Collapsible sidebar (desktop) ----
    document.addEventListener('click', function (e) {
        if (e.target.closest && e.target.closest('[data-menu-toggle]')) { // phone menu: the CSS reads the hidden checkbox
            var menu = document.getElementById('sidebar-toggle');
            menu.checked = !menu.checked;
            return;
        }
        if (!(e.target.closest && e.target.closest('[data-sidebar-collapse]'))) return;
        var collapsed = root.classList.toggle('sidebar-collapsed');
        store('ait-sidebar', collapsed ? 'collapsed' : 'open');
    });

    // ---- Menu trees (learner): "collapse all", and open the full menu when a tree is clicked in the icon-only rail ----
    document.addEventListener('click', function (e) {
        if (!e.target.closest) return;
        if (e.target.closest('[data-nav-collapse]')) {
            all('.sidebar-nav details[open]').forEach(function (d) { d.open = false; });
            return;
        }
        var summary = e.target.closest('.nav-tree > summary');
        if (summary && root.classList.contains('sidebar-collapsed') && window.innerWidth >= 992) {
            root.classList.remove('sidebar-collapsed');
            store('ait-sidebar', 'open');
            if (summary.parentNode.open) e.preventDefault(); // already open: only widen the menu
        }
    });

    // ---- Thin progress bar while the next page loads ----
    var bar = document.querySelector('.page-progress');
    function startBar() { if (bar) { bar.classList.remove('is-done'); bar.classList.add('is-loading'); } }
    document.addEventListener('click', function (e) {
        var a = e.target.closest && e.target.closest('a[href]');
        if (!a || e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || a.target === '_blank' || a.hasAttribute('download')) return;
        var href = a.getAttribute('href');
        if (!href || href.charAt(0) === '#' || href.indexOf('javascript:') === 0 || a.host !== location.host) return;
        if (/\/(MyFile|Sample|SampleFile|SubmissionFile|Download)\b/i.test(a.pathname)) return; // file downloads do not navigate
        startBar();
    });
    document.addEventListener('submit', function (e) {
        // Run after other submit handlers (e.g. data-confirm) so a cancelled submit does not start the bar.
        setTimeout(function () { if (!e.defaultPrevented) startBar(); }, 0);
    });
    window.addEventListener('pageshow', function () { if (bar) { bar.classList.remove('is-loading'); bar.classList.add('is-done'); } });

    // ---- Header shadow (dashboard) / solid header (public pages) on scroll ----
    var topbar = document.querySelector('.topbar, .site-header:not(.page-solid)');
    function onScroll() {
        if (!topbar) return;
        topbar.classList.toggle(topbar.classList.contains('site-header') ? 'is-solid' : 'is-scrolled', window.scrollY > 12);
    }
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    function ready(fn) { if (document.readyState !== 'loading') fn(); else document.addEventListener('DOMContentLoaded', fn); }

    ready(function () {
        // ---- Count-up numbers: [data-count] and plain-number .kpi-value (keeps prefix/suffix such as % or /10) ----
        var counters = all('[data-count], .kpi-value').filter(function (el) { return !el.children.length; });
        function animateCount(el) {
            var text = el.getAttribute('data-count') || el.textContent.trim();
            var m = /^([^\d-]*)(-?\d[\d,]*(?:\.\d+)?)(.*)$/.exec(text);
            if (!m) return;
            var target = parseFloat(m[2].replace(/,/g, '')), decimals = (m[2].split('.')[1] || '').length;
            if (!isFinite(target) || reduceMotion) { el.textContent = text; return; }
            var start = null, dur = 1200;
            function step(t) {
                if (!start) start = t;
                var p = Math.min((t - start) / dur, 1), eased = 1 - Math.pow(1 - p, 3);
                el.textContent = p < 1
                    ? m[1] + (target * eased).toLocaleString('en-US', { minimumFractionDigits: decimals, maximumFractionDigits: decimals }) + m[3]
                    : text;
                if (p < 1) requestAnimationFrame(step);
            }
            requestAnimationFrame(step);
        }

        // ---- Progress bars grow from 0 to their width ----
        var bars = all('.progress-ait > span, .progress-bar').filter(function (b) { return !!b.style.width; });
        bars.forEach(function (b) { b.dataset.w = b.style.width; b.style.width = '0'; });

        // ---- Scroll reveal for panels and cards (and anything marked .reveal) ----
        var revealables = all('.reveal, .content .panel, .content .form-card, .content .card, .feature-card, .stat-strip .stat');
        revealables.forEach(function (el, i) {
            el.classList.add('reveal');
            if (!el.style.getPropertyValue('--reveal-delay')) el.style.setProperty('--reveal-delay', ((i % 4) * 0.07) + 's');
        });

        if (!('IntersectionObserver' in window) || reduceMotion) {
            revealables.forEach(function (el) { el.classList.add('is-visible'); });
            bars.forEach(function (b) { b.style.width = b.dataset.w; });
        } else {
            // threshold 0: a box much taller than the screen never shows 10% of itself at once
            var io = new IntersectionObserver(function (entries) {
                entries.forEach(function (en) {
                    if (!en.isIntersecting) return;
                    var el = en.target;
                    if (el.classList.contains('reveal')) el.classList.add('is-visible');
                    if (el.dataset.w) el.style.width = el.dataset.w;
                    if (counters.indexOf(el) >= 0) animateCount(el);
                    io.unobserve(el);
                });
            }, { threshold: 0, rootMargin: '0px 0px -30px 0px' });
            revealables.concat(bars, counters).forEach(function (el) { io.observe(el); });
        }

        // ---- Hero headline appears word by word ----
        if (!reduceMotion) {
            all('[data-split-words]').forEach(function (h) {
                var i = 0;
                (function walk(node) {
                    Array.prototype.slice.call(node.childNodes).forEach(function (n) {
                        if (n.nodeType === 3) {
                            var frag = document.createDocumentFragment();
                            n.textContent.split(/(\s+)/).forEach(function (part) {
                                if (!part) return;
                                if (/^\s+$/.test(part)) { frag.appendChild(document.createTextNode(part)); return; }
                                var s = document.createElement('span');
                                s.className = 'hero-word'; s.style.animationDelay = (0.15 + i++ * 0.08) + 's'; s.textContent = part;
                                frag.appendChild(s);
                            });
                            node.replaceChild(frag, n);
                        } else if (n.nodeType === 1) { walk(n); }
                    });
                })(h);
            });
        }

        // ---- Parallax background blobs ----
        var blobs = all('.hero .hero-blob');
        if (blobs.length && !reduceMotion) {
            window.addEventListener('scroll', function () {
                var y = window.scrollY;
                blobs.forEach(function (b, i) { b.style.transform = 'translate3d(0,' + (y * (i ? -0.15 : 0.25)) + 'px,0)'; });
            }, { passive: true });
        }

        // ---- 3D tilt on hover ----
        if (!reduceMotion) {
            all('[data-tilt]').forEach(function (card) {
                card.addEventListener('mousemove', function (e) {
                    var r = card.getBoundingClientRect(), x = (e.clientX - r.left) / r.width - 0.5, y = (e.clientY - r.top) / r.height - 0.5;
                    card.style.transform = 'rotateY(' + (x * 10) + 'deg) rotateX(' + (-y * 10) + 'deg)';
                });
                card.addEventListener('mouseleave', function () { card.style.transform = ''; });
            });
        }

        // ---- Print button and filter forms that submit when a list changes ----
        all('[data-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });
        all('form[data-auto-submit]').forEach(function (f) {
            f.addEventListener('change', function (e) { if (e.target.tagName === 'SELECT') f.submit(); });
        });

        // ---- Tabs: [data-tabs] > [data-tab="x"]  shows  [data-tab-panel="x"] ----
        all('[data-tabs]').forEach(function (tabs) {
            tabs.addEventListener('click', function (e) {
                var b = e.target.closest('[data-tab]');
                if (!b) return;
                all('[data-tab]', tabs).forEach(function (x) { x.classList.toggle('active', x === b); x.setAttribute('aria-selected', x === b ? 'true' : 'false'); });
                all('[data-tab-panel]').forEach(function (p) { p.classList.toggle('active', p.getAttribute('data-tab-panel') === b.getAttribute('data-tab')); });
            });
        });
    });
})();
