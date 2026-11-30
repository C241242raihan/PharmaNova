(function (window, document) {
    'use strict';

    var host = document.getElementById('grid');
    var grid = window.PharmaGrid;
    if (!host || !grid || host.dataset.page !== 'stock') { return; }

    var data = host.dataset;
    var canEdit = data.canEdit === 'true';
    var canDelete = data.canDelete === 'true';
    var currency = data.currency || '';
    var months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    function formatDate(value) {
        var parts = String(value || '').split('-');
        if (parts.length !== 3) { return grid.esc(value); }
        return parts[2] + ' ' + (months[parseInt(parts[1], 10) - 1] || '') + ' ' + parts[0];
    }

    function money(cell) {
        var value = Number(cell.getValue());
        return grid.esc(currency) + ' ' + (isNaN(value) ? '0.00' : value.toFixed(2));
    }

    function nameFormatter(cell) {
        var row = cell.getRow().getData();
        var html = '<span class="fw-semibold">' + grid.esc(row.medicineName) + '</span>';
        if (row.strength) { html += ' <span class="text-muted ms-1">' + grid.esc(row.strength) + '</span>'; }
        return html;
    }

    function dateFormatter(cell) {
        return '<span class="text-nowrap">' + formatDate(cell.getValue()) + '</span>';
    }

    function statusFormatter(cell) {
        var row = cell.getRow().getData();

        if (row.status === 'empty') { return '<span class="badge text-bg-secondary">Empty</span>'; }
        if (row.status === 'expired') { return '<span class="badge text-bg-danger">Expired</span>'; }
        if (row.status === 'expiring') {
            var text = row.daysLeft === 0 ? 'Expires today' : 'Expires in ' + row.daysLeft + ' days';
            return '<span class="badge text-bg-warning">' + grid.esc(text) + '</span>';
        }
        return '<span class="badge text-bg-success">OK</span>';
    }

    var actions = [];

    if (canEdit) {
        actions.push({
            key: 'edit',
            label: 'Edit',
            cls: 'btn-outline-primary',
            href: data.editUrl + '/__ID__'
        });
    }

    if (canDelete) {
        actions.push({
            key: 'delete',
            label: 'Delete',
            cls: 'btn-outline-danger',
            post: data.deleteUrl + '/__ID__',
            confirm: function () { return 'Delete this stock batch permanently?'; }
        });
    }

    grid.create({
        element: '#grid',
        url: data.url,
        exportUrl: data.exportUrl,
        exportContainer: '#gridExport',
        searchInput: '#gridSearch',
        clearButton: '#gridSearchClear',
        errorBox: '#gridError',
        initialSort: [{ column: 'expiryDate', dir: 'asc' }],
        actionsWidth: 180,
        actions: actions,
        columns: [
            { title: 'Medicine', field: 'medicineName', minWidth: 200, formatter: nameFormatter },
            { title: 'Batch No', field: 'batchNumber', minWidth: 120 },
            { title: 'Expiry Date', field: 'expiryDate', minWidth: 130, formatter: dateFormatter },
            { title: 'Quantity', field: 'quantity', width: 110, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right' },
            { title: 'Purchase Price', field: 'purchasePrice', width: 150, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right', formatter: money },
            { title: 'Status', field: 'status', width: 180, headerSort: false, formatter: statusFormatter }
        ]
    });
})(window, document);