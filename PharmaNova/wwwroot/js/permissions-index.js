// @ts-nocheck
(function () {
    'use strict';

    // ---------- Searchable role dropdown (no library needed) ----------
    function initRolePicker() {
        var select = document.getElementById('roleId');

        if (!select || !select.form) {
            return;
        }

        var css =
            '.sp-wrap{position:relative;min-width:320px;max-width:100%;}' +
            '.sp-toggle{text-align:left;cursor:pointer;width:100%;}' +
            '.sp-panel{position:absolute;top:100%;left:0;right:0;z-index:1050;' +
            'margin-top:4px;padding:8px;background:var(--bs-body-bg,#fff);' +
            'border:1px solid var(--bs-border-color,#dee2e6);border-radius:8px;' +
            'box-shadow:0 8px 24px rgba(0,0,0,.15);}' +
            '.sp-panel[hidden]{display:none;}' +
            '.sp-list{list-style:none;margin:8px 0 0;padding:0;max-height:260px;overflow-y:auto;}' +
            '.sp-item{padding:8px 10px;border-radius:6px;cursor:pointer;}' +
            '.sp-item:hover,.sp-item.sp-active{background:rgba(13,110,253,.1);}' +
            '.sp-item.sp-selected{font-weight:600;}' +
            '.sp-empty{padding:10px;color:#6c757d;text-align:center;}';

        var style = document.createElement('style');
        style.textContent = css;
        document.head.appendChild(style);

        var options = Array.prototype.map.call(select.options, function (o) {
            return { value: o.value, text: o.text };
        });

        var wrap = document.createElement('div');
        wrap.className = 'sp-wrap';

        var toggle = document.createElement('button');
        toggle.type = 'button';
        toggle.className = 'form-select sp-toggle';

        var panel = document.createElement('div');
        panel.className = 'sp-panel';
        panel.hidden = true;

        var search = document.createElement('input');
        search.type = 'text';
        search.className = 'form-control';
        search.placeholder = 'Search role...';
        search.autocomplete = 'off';

        var list = document.createElement('ul');
        list.className = 'sp-list';

        panel.appendChild(search);
        panel.appendChild(list);
        wrap.appendChild(toggle);
        wrap.appendChild(panel);

        select.style.display = 'none';
        select.parentNode.insertBefore(wrap, select.nextSibling);

        var filtered = [];
        var activeIndex = 0;

        function selectedText() {
            var opt = select.options[select.selectedIndex];
            return opt ? opt.text : 'Select role';
        }

        function render() {
            var term = search.value.trim().toLowerCase();

            filtered = options.filter(function (o) {
                return o.text.toLowerCase().indexOf(term) > -1;
            });

            if (activeIndex >= filtered.length) {
                activeIndex = 0;
            }

            list.innerHTML = '';

            if (!filtered.length) {
                var empty = document.createElement('li');
                empty.className = 'sp-empty';
                empty.textContent = 'No roles found';
                list.appendChild(empty);
                return;
            }

            filtered.forEach(function (o, index) {
                var li = document.createElement('li');
                li.className = 'sp-item';

                if (o.value === select.value) {
                    li.className += ' sp-selected';
                }

                if (index === activeIndex) {
                    li.className += ' sp-active';
                }

                li.textContent = o.text;

                li.addEventListener('mousedown', function (e) {
                    e.preventDefault();
                    choose(o.value);
                });

                list.appendChild(li);
            });
        }

        function open() {
            panel.hidden = false;
            search.value = '';
            activeIndex = 0;
            render();
            search.focus();
        }

        function close() {
            panel.hidden = true;
        }

        function choose(value) {
            close();

            if (value === select.value) {
                return;
            }

            select.value = value;
            toggle.textContent = selectedText();
            select.form.submit();
        }

        toggle.textContent = selectedText();

        toggle.addEventListener('click', function () {
            if (panel.hidden) {
                open();
            } else {
                close();
            }
        });

        search.addEventListener('input', function () {
            activeIndex = 0;
            render();
        });

        search.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowDown') {
                e.preventDefault();
                activeIndex = Math.min(activeIndex + 1, filtered.length - 1);
                render();
            } else if (e.key === 'ArrowUp') {
                e.preventDefault();
                activeIndex = Math.max(activeIndex - 1, 0);
                render();
            } else if (e.key === 'Enter') {
                e.preventDefault();
                if (filtered[activeIndex]) {
                    choose(filtered[activeIndex].value);
                }
            } else if (e.key === 'Escape') {
                close();
                toggle.focus();
            }
        });

        document.addEventListener('click', function (e) {
            if (!wrap.contains(e.target)) {
                close();
            }
        });
    }

    // ---------- Permission checkbox rules ----------
    function initCheckboxes() {
        var rows = document.querySelectorAll('.permission-table tbody tr');

        rows.forEach(function (row) {
            var view = row.querySelector('.perm-view');
            var actions = row.querySelectorAll('.perm-action');

            if (!view) {
                return;
            }

            actions.forEach(function (element) {
                element.addEventListener('change', function () {
                    if (element.checked) {
                        view.checked = true;
                    }
                });
            });

            view.addEventListener('change', function () {
                if (!view.checked) {
                    actions.forEach(function (element) {
                        element.checked = false;
                    });
                }
            });
        });
    }

    initRolePicker();
    initCheckboxes();
})();