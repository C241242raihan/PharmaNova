(function (window, document) {
    'use strict';

    var host = document.getElementById('grid');
    var grid = window.PharmaGrid;
    if (!host || !grid || host.dataset.page !== 'medicines') { return; }

    var data = host.dataset;
    var fmt = grid.fmt;
    var canEdit = data.canEdit === 'true';
    var canDelete = data.canDelete === 'true';
    var currency = data.currency || '';

    function money(cell) {
        var value = Number(cell.getValue());
        return grid.esc(currency) + ' ' + (isNaN(value) ? '0.00' : value.toFixed(2));
    }

    function nameFormatter(cell) {
        var row = cell.getRow().getData();
        var html = '<span class="fw-semibold">' + grid.esc(row.name) + '</span>';
        if (row.strength) { html += ' <span class="text-muted ms-1">' + grid.esc(row.strength) + '</span>'; }
        return html;
    }

    function stockFormatter(cell) {
        var row = cell.getRow().getData();
        var html = '<span class="fw-semibold">' + grid.esc(row.stock) + '</span>';
        if (row.stockStatus === 'out') { html += ' <span class="badge text-bg-danger ms-2">Out of stock</span>'; }
        if (row.stockStatus === 'low') { html += ' <span class="badge text-bg-warning ms-2">Low</span>'; }
        return html;
    }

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
            confirm: function (row) {
                return row.isActive
                    ? 'Disable this medicine? It will no longer be available for sale.'
                    : 'Enable this medicine?';
            }
        });
    }

    if (canDelete) {
        actions.push({
            key: 'delete',
            label: 'Delete',
            cls: 'btn-outline-danger',
            post: data.deleteUrl + '/__ID__',
            confirm: function () { return 'Delete this medicine permanently?'; }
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
        initialSort: [{ column: 'name', dir: 'asc' }],
        actionsWidth: 250,
        actions: actions,
        columns: [
            { title: 'Medicine', field: 'name', minWidth: 190, formatter: nameFormatter },
            { title: 'Generic', field: 'genericName', minWidth: 130, formatter: fmt.text },
            { title: 'Category', field: 'categoryName', minWidth: 120 },
            { title: 'Type', field: 'typeName', minWidth: 100 },
            { title: 'Unit', field: 'unitName', width: 90 },
            { title: 'Price', field: 'sellingPrice', width: 110, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right', formatter: money },
            { title: 'Stock', field: 'stock', width: 150, formatter: stockFormatter },
            { title: 'Status', field: 'isActive', width: 100, formatter: fmt.status }
        ]
    });
})(window, document);