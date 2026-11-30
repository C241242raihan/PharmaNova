(function () {
    'use strict';

    var sidebar = document.getElementById('appSidebar');
    var backdrop = document.getElementById('sidebarBackdrop');
    var toggle = document.getElementById('sidebarToggle');

    if (sidebar && backdrop && toggle) {
        function setOpen(isOpen) {
            sidebar.classList.toggle('open', isOpen);
            backdrop.classList.toggle('show', isOpen);
        }

        toggle.addEventListener('click', function () {
            setOpen(!sidebar.classList.contains('open'));
        });

        backdrop.addEventListener('click', function () {
            setOpen(false);
        });
    }

    var groups = document.querySelectorAll('.sidebar-group');
    groups.forEach(function (group) {
        var button = group.querySelector('[data-sidebar-group]');
        if (!button) {
            return;
        }

        var key = 'pn_sidebar_' + (group.getAttribute('data-group-key') || '');
        var forceOpen = group.getAttribute('data-force-open') === 'true';

        if (!forceOpen && window.sessionStorage) {
            var saved = window.sessionStorage.getItem(key);
            if (saved === 'open') {
                group.classList.add('open');
                button.setAttribute('aria-expanded', 'true');
            }
        }

        button.addEventListener('click', function () {
            var willOpen = !group.classList.contains('open');
            group.classList.toggle('open', willOpen);
            button.setAttribute('aria-expanded', willOpen ? 'true' : 'false');

            if (window.sessionStorage) {
                window.sessionStorage.setItem(key, willOpen ? 'open' : 'closed');
            }
        });
    });
})();