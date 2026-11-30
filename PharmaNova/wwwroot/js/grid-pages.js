(function (window, document) {
    'use strict';

    var host = document.getElementById('grid');
    var grid = window.PharmaGrid;
    if (!host || !grid) { return; }

    var data = host.dataset;
    var fmt = grid.fmt;
    var canEdit = data.canEdit === 'true';
    var canDelete = data.canDelete === 'true';
    var singular = data.singular || 'record';

    function buildActions(options) {
        var actions = [];

        if (canEdit) {
            actions.push({
                key: 'edit',
                label: 'Edit',
                cls: 'btn-outline-primary',
                href: data.editUrl + '/__ID__'
            });
            actions.push({
                key: 'toggle',
                label: function (row) { return row.isActive ? 'Disable' : 'Enable'; },
                cls: 'btn-outline-warning',
                post: data.toggleUrl + '/__ID__',
                show: options.show,
                confirm: function (row) { return row.isActive ? options.disableText : options.enableText; }
            });
        }

        if (canDelete) {
            actions.push({
                key: 'delete',
                label: 'Delete',
                cls: 'btn-outline-danger',
                post: data.deleteUrl + '/__ID__',
                show: options.show,
                confirm: function () { return options.deleteText; }
            });
        }

        return actions;
    }

    function simpleColumns(nameTitle) {
        return [
            { title: nameTitle, field: 'name', minWidth: 190, formatter: fmt.bold },
            { title: 'Description', field: 'description', minWidth: 240, formatter: fmt.text },
            { title: 'Status', field: 'isActive', width: 110, formatter: fmt.status }
        ];
    }

    var pages = {
        users: {
            sort: [{ column: 'fullName', dir: 'asc' }],
            actions: buildActions({
                show: function (row) { return !row.isSelf; },
                disableText: 'Disable this user? The user will be signed out.',
                enableText: 'Enable this user?',
                deleteText: 'Delete this user permanently?'
            }),
            columns: [
                { title: 'Full Name', field: 'fullName', minWidth: 160, formatter: fmt.bold },
                { title: 'Username', field: 'username', minWidth: 130 },
                { title: 'Email', field: 'email', minWidth: 200, formatter: fmt.text },
                { title: 'Role', field: 'roleName', minWidth: 130 },
                { title: 'Status', field: 'isActive', width: 110, formatter: fmt.status },
                { title: 'Last Login', field: 'lastLoginAt', minWidth: 190, formatter: fmt.dateTime }
            ]
        },

        roles: {
            sort: [{ column: 'roleName', dir: 'asc' }],
            actions: buildActions({
                show: function (row) { return !row.isSystem; },
                disableText: 'Disable this role? Users in this role will not be able to sign in.',
                enableText: 'Enable this role?',
                deleteText: 'Delete this role permanently?'
            }),
            columns: [
                {
                    title: 'Role Name', field: 'roleName', minWidth: 170,
                    formatter: function (cell) {
                        var row = cell.getRow().getData();
                        var html = '<span class="fw-semibold">' + grid.esc(row.roleName) + '</span>';
                        if (row.isSystem) { html += ' <span class="badge text-bg-info ms-1">System</span>'; }
                        return html;
                    }
                },
                { title: 'Description', field: 'description', minWidth: 220, formatter: fmt.text },
                { title: 'Users', field: 'userCount', width: 100, hozAlign: 'center', headerHozAlign: 'center', cssClass: 'cell-center' },
                { title: 'Status', field: 'isActive', width: 110, formatter: fmt.status }
            ]
        },

        categories: {
            sort: [{ column: 'name', dir: 'asc' }],
            actions: buildActions({
                disableText: 'Disable this category? It will no longer appear when adding medicines.',
                enableText: 'Enable this category?',
                deleteText: 'Delete this category permanently?'
            }),
            columns: simpleColumns('Category Name')
        },

        lookup: {
            sort: [{ column: 'name', dir: 'asc' }],
            actions: buildActions({
                disableText: 'Disable this ' + singular + '? It will no longer appear when adding medicines.',
                enableText: 'Enable this ' + singular + '?',
                deleteText: 'Delete this ' + singular + ' permanently?'
            }),
            columns: simpleColumns('Name')
        }
    };

    var page = pages[data.page];
    if (!page) { return; }

    grid.create({
        element: '#grid',
        url: data.url,
        exportUrl: data.exportUrl,
        exportContainer: '#gridExport',
        searchInput: '#gridSearch',
        clearButton: '#gridSearchClear',
        errorBox: '#gridError',
        initialSort: page.sort,
        actionsWidth: 250,
        actions: page.actions,
        columns: page.columns
    });
})(window, document);