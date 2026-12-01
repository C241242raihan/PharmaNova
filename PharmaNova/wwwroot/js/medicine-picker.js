// @ts-nocheck
(function (window, document) {
    'use strict';

    function esc(value) {
        if (value === null || value === undefined) { return ''; }
        return String(value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function init(root) {
        var input = root.querySelector('input[type="text"]');
        var idInput = root.querySelector('input[name="MedicineId"]');
        var nameInput = root.querySelector('input[name="MedicineName"]');
        var menu = root.querySelector('.picker-menu');
        var url = root.getAttribute('data-url');
        if (!input || !idInput || !menu || !url) { return; }

        var items = [];
        var activeIndex = -1;
        var timer = null;
        var requestId = 0;

        function labelOf(item) {
            return item.strength ? item.name + ' ' + item.strength : item.name;
        }

        function open() { menu.hidden = false; }

        function close() {
            menu.hidden = true;
            activeIndex = -1;
        }

        function highlight() {
            var nodes = menu.querySelectorAll('.picker-item');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].classList.toggle('active', i === activeIndex);
                if (i === activeIndex) { nodes[i].scrollIntoView({ block: 'nearest' }); }
            }
        }

        function render() {
            if (!items.length) {
                menu.innerHTML = '<div class="picker-empty">No medicines found</div>';
                open();
                return;
            }

            var html = '';
            items.forEach(function (item, index) {
                var sub = [item.typeName, item.genericName].filter(Boolean).join(' | ');
                html += '<button type="button" class="picker-item" data-index="' + index + '">' +
                    '<span class="picker-name">' + esc(labelOf(item)) + '</span>' +
                    '<span class="picker-sub">' + esc(sub) + (sub ? ' | ' : '') + 'Stock: ' + esc(item.stock) + '</span>' +
                    '</button>';
            });

            menu.innerHTML = html;
            activeIndex = -1;
            open();
        }

        function choose(index) {
            var item = items[index];
            if (!item) { return; }

            var label = labelOf(item);
            input.value = label;
            idInput.value = item.id;
            if (nameInput) { nameInput.value = label; }
            close();
            idInput.dispatchEvent(new Event('change', { bubbles: true }));
        }

        function search() {
            var term = input.value.trim();
            var current = ++requestId;

            window.fetch(url + '?term=' + encodeURIComponent(term), {
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' }
            })
                .then(function (response) {
                    if (!response.ok) { throw new Error('failed'); }
                    return response.json();
                })
                .then(function (result) {
                    if (current !== requestId) { return; }
                    items = result || [];
                    render();
                })
                .catch(function () {
                    if (current !== requestId) { return; }
                    menu.innerHTML = '<div class="picker-empty text-danger">Could not load medicines</div>';
                    open();
                });
        }

        input.addEventListener('focus', function () {
            if (!idInput.value) {
                search();
            }
        });

        input.addEventListener('click', function () {
            if (menu.hidden) {
                search();
            }
        });

        input.addEventListener('input', function () {
            idInput.value = '';
            if (nameInput) { nameInput.value = ''; }
            window.clearTimeout(timer);
            timer = window.setTimeout(search, 200);
        });

        input.addEventListener('keydown', function (event) {
            if (menu.hidden || !items.length) { return; }

            if (event.key === 'ArrowDown') {
                event.preventDefault();
                activeIndex = Math.min(activeIndex + 1, items.length - 1);
                highlight();
            } else if (event.key === 'ArrowUp') {
                event.preventDefault();
                activeIndex = Math.max(activeIndex - 1, 0);
                highlight();
            } else if (event.key === 'Enter' && activeIndex >= 0) {
                event.preventDefault();
                choose(activeIndex);
            } else if (event.key === 'Escape') {
                close();
            }
        });

        menu.addEventListener('click', function (event) {
            var button = event.target.closest('.picker-item');
            if (button) { choose(parseInt(button.getAttribute('data-index'), 10)); }
        });

        document.addEventListener('click', function (event) {
            if (!root.contains(event.target)) { close(); }
        });
    }

    var roots = document.querySelectorAll('[data-picker]');
    for (var i = 0; i < roots.length; i++) { init(roots[i]); }
})(window, document);