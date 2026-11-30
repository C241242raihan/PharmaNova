(function (window, document) {
    'use strict';

    var host = document.getElementById('grid');
    var grid = window.PharmaGrid;
    if (!host || !grid) { return; }

    var page = host.dataset.page;
    if (page !== 'sales' && page !== 'movements') { return; }

    var data = host.dataset;
    var fmt = grid.fmt;
    var currency = data.currency || '';

    function money(cell) {
        var value = Number(cell.getValue());
        return '<span class="text-nowrap">' + grid.esc(currency) + ' ' + (isNaN(value) ? '0.00' : value.toFixed(2)) + '</span>';
    }

    function medicineFormatter(cell) {
        var row = cell.getRow().getData();
        var html = '<span class="fw-semibold">' + grid.esc(row.medicineName) + '</span>';
        if (row.strength) { html += ' <span class="text-muted ms-1">' + grid.esc(row.strength) + '</span>'; }
        return html;
    }

    function typeFormatter(cell) {
        var type = cell.getValue();
        var cls = 'text-bg-secondary';
        if (type === 'Sale') { cls = 'text-bg-primary'; }
        if (type === 'Opening' || type === 'Purchase') { cls = 'text-bg-success'; }
        if (type === 'Return') { cls = 'text-bg-info'; }
        if (type === 'Adjustment') { cls = 'text-bg-warning'; }
        return '<span class="badge ' + cls + '">' + grid.esc(type) + '</span>';
    }

    function changeFormatter(cell) {
        var value = Number(cell.getValue());
        if (value > 0) { return '<span class="fw-semibold text-success">+' + value + '</span>'; }
        if (value < 0) { return '<span class="fw-semibold text-danger">' + value + '</span>'; }
        return '<span>' + value + '</span>';
    }

    var config = {
        element: '#grid',
        url: data.url,
        exportUrl: data.exportUrl,
        exportContainer: '#gridExport',
        searchInput: '#gridSearch',
        clearButton: '#gridSearchClear',
        errorBox: '#gridError'
    };

    if (page === 'sales') {
        config.initialSort = [{ column: 'saleDate', dir: 'desc' }];
        config.actionsWidth = 120;
        config.actions = [{
            key: 'view',
            label: 'View',
            cls: 'btn-outline-primary',
            href: data.invoiceUrl + '/__ID__'
        }];
        config.columns = [
            { title: 'Invoice', field: 'invoiceNumber', minWidth: 130, formatter: fmt.bold },
            { title: 'Date', field: 'saleDate', minWidth: 190, formatter: fmt.dateTime },
            { title: 'Customer', field: 'customerName', minWidth: 150, formatter: fmt.text },
            { title: 'Lines', field: 'itemCount', width: 90, hozAlign: 'center', headerHozAlign: 'center', cssClass: 'cell-center' },
            { title: 'Total', field: 'grandTotal', width: 140, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right', formatter: money },
            { title: 'Payment', field: 'paymentMethodName', minWidth: 110 },
            { title: 'Sold By', field: 'createdBy', minWidth: 110 }
        ];
    } else {
        config.initialSort = [{ column: 'createdAt', dir: 'desc' }];
        config.columns = [
            { title: 'Date', field: 'createdAt', minWidth: 190, formatter: fmt.dateTime },
            { title: 'Medicine', field: 'medicineName', minWidth: 200, formatter: medicineFormatter },
            { title: 'Batch No', field: 'batchNumber', minWidth: 120 },
            { title: 'Type', field: 'movementType', width: 120, formatter: typeFormatter },
            { title: 'Change', field: 'quantityChange', width: 100, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right', formatter: changeFormatter },
            { title: 'Balance', field: 'balanceAfter', width: 100, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right' },
            { title: 'Reference', field: 'reference', minWidth: 130, formatter: fmt.text },
            { title: 'By', field: 'createdBy', minWidth: 100, formatter: fmt.text }
        ];
    }

    grid.create(config);
})(window, document);