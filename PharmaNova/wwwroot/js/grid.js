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

    function dash(value) {
        if (value === null || value === undefined || String(value).trim() === '') {
            return '<span class="text-muted">-</span>';
        }
        return esc(value);
    }

    function antiForgeryToken() {
        var input = document.querySelector('#antiForgeryForm input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function postTo(url) {
        var form = document.createElement('form');
        form.method = 'post';
        form.action = url;
        form.style.display = 'none';

        var token = document.createElement('input');
        token.type = 'hidden';
        token.name = '__RequestVerificationToken';
        token.value = antiForgeryToken();
        form.appendChild(token);

        document.body.appendChild(form);
        form.submit();
    }

    function confirmThen(message, onConfirm) {
        var modalEl = document.getElementById('confirmModal');
        var messageEl = document.getElementById('confirmMessage');
        var confirmBtn = document.getElementById('confirmButton');

        if (!modalEl || !messageEl || !confirmBtn || !window.bootstrap) {
            if (window.confirm(message)) { onConfirm(); }
            return;
        }

        var modal = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        messageEl.textContent = message;

        function cleanup() {
            confirmBtn.removeEventListener('click', onClick);
            modalEl.removeEventListener('hidden.bs.modal', cleanup);
        }
        function onClick() {
            cleanup();
            modal.hide();
            onConfirm();
        }

        confirmBtn.addEventListener('click', onClick);
        modalEl.addEventListener('hidden.bs.modal', cleanup);
        modal.show();
    }

    var fmt = {
        bold: function (cell) {
            return '<span class="fw-semibold">' + esc(cell.getValue()) + '</span>';
        },
        text: function (cell) {
            return dash(cell.getValue());
        },
        status: function (cell) {
            return cell.getValue()
                ? '<span class="badge text-bg-success">Active</span>'
                : '<span class="badge text-bg-secondary">Disabled</span>';
        },
        dateTime: function (cell) {
            var value = cell.getValue();
            if (!value) { return 'Never'; }

            var text = String(value);
            if (!/[zZ]$|[+-]\d{2}:?\d{2}$/.test(text)) { text += 'Z'; }
            var date = new Date(text);
            if (isNaN(date.getTime())) { return esc(value); }

            return '<span class="text-nowrap">' + esc(date.toLocaleString('en-GB', {
                day: '2-digit', month: 'short', year: 'numeric',
                hour: '2-digit', minute: '2-digit', hour12: true
            })) + '</span>';
        }
    };

    var downloadIcon =
        '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' +
        '<path d="M12 3v12" /><path d="M7 11l5 5 5-5" /><path d="M4 21h16" /></svg>';

    function create(cfg) {
        var host = document.querySelector(cfg.element);
        if (!host || !window.Tabulator) { return null; }

        var searchInput = cfg.searchInput ? document.querySelector(cfg.searchInput) : null;
        var clearButton = cfg.clearButton ? document.querySelector(cfg.clearButton) : null;
        var errorBox = cfg.errorBox ? document.querySelector(cfg.errorBox) : null;
        var exportBox = cfg.exportContainer ? document.querySelector(cfg.exportContainer) : null;
        var defaultSize = cfg.pageSize || 10;
        var actions = cfg.actions || [];
        var searchTerm = '';
        var searchTimer = null;
        var table = null;

        function showError(message) {
            if (!errorBox) { return; }
            errorBox.textContent = message || '';
            errorBox.hidden = !message;
        }

        function actionsFormatter(cell) {
            var row = cell.getRow().getData();
            var html = '<div class="action-group">';

            actions.forEach(function (action) {
                if (typeof action.show === 'function' && !action.show(row)) { return; }
                var label = typeof action.label === 'function' ? action.label(row) : action.label;

                if (action.href) {
                    html += '<a class="btn btn-sm ' + action.cls + '" href="' +
                        esc(action.href.replace('__ID__', row.id)) + '">' + esc(label) + '</a>';
                } else {
                    html += '<button type="button" class="btn btn-sm ' + action.cls +
                        '" data-grid-action="' + esc(action.key) + '" data-id="' + esc(row.id) + '">' +
                        esc(label) + '</button>';
                }
            });

            return html + '</div>';
        }

        var columns = [{
            title: '#', field: '_sn', width: 70, headerSort: false, cssClass: 'cell-muted'
        }].concat(cfg.columns || []);

        if (actions.length) {
            columns.push({
                title: 'Actions', field: '_actions', width: cfg.actionsWidth || 240,
                headerSort: false, hozAlign: 'right', headerHozAlign: 'right', cssClass: 'cell-right',
                formatter: actionsFormatter
            });
        }

        table = new window.Tabulator(host, {
            layout: 'fitColumns',
            columns: columns,
            columnDefaults: { resizable: false, headerSortTristate: false },
            initialSort: cfg.initialSort || [],
            placeholder: cfg.emptyText || 'No records found',

            ajaxURL: cfg.url,
            ajaxURLGenerator: function (url, config, params) {
                var query = new URLSearchParams();
                query.set('page', params.page || 1);
                query.set('size', params.size || defaultSize);
                if (searchTerm) { query.set('search', searchTerm); }
                if (params.sort && params.sort.length) {
                    query.set('sortField', params.sort[0].field);
                    query.set('sortDir', params.sort[0].dir);
                }
                return url + (url.indexOf('?') > -1 ? '&' : '?') + query.toString();
            },
            ajaxResponse: function (url, params, response) {
                var page = params.page || 1;
                var size = params.size || defaultSize;
                (response.data || []).forEach(function (row, index) {
                    row._sn = (page - 1) * size + index + 1;
                });
                return response;
            },
            dataLoaderLoading: '<span>Loading...</span>',
            dataLoaderError: '<span>Could not load data</span>',

            pagination: true,
            paginationMode: 'remote',
            sortMode: 'remote',
            paginationSize: defaultSize,
            paginationSizeSelector: [10, 25, 50, 100],
            paginationButtonCount: 5,
            paginationCounter: function (pageSize, currentRow, currentPage, totalRows) {
                if (!totalRows) { return 'No records'; }
                var last = Math.min(currentRow + pageSize - 1, totalRows);
                return 'Showing ' + currentRow + '-' + last + ' of ' + totalRows + ' records';
            }
        });

        table.on('dataLoaded', function () { showError(''); });
        table.on('dataLoadError', function () {
            showError('Could not load data. Please refresh the page or sign in again.');
        });

        host.addEventListener('click', function (event) {
            var button = event.target.closest('[data-grid-action]');
            if (!button) { return; }

            var key = button.getAttribute('data-grid-action');
            var id = button.getAttribute('data-id');
            var action = actions.filter(function (a) { return a.key === key; })[0];
            var row = table.getData().filter(function (r) { return String(r.id) === id; })[0];
            if (!action || !row || !action.post) { return; }

            var url = action.post.replace('__ID__', row.id);
            if (typeof action.confirm === 'function') {
                confirmThen(action.confirm(row), function () { postTo(url); });
            } else {
                postTo(url);
            }
        });

        function exportUrlFor(format) {
            var query = new URLSearchParams();
            query.set('format', format);
            if (searchTerm) { query.set('search', searchTerm); }

            var sorters = table.getSorters();
            if (sorters.length) {
                query.set('sortField', sorters[0].field);
                query.set('sortDir', sorters[0].dir);
            }
            query.set('tz', new Date().getTimezoneOffset());

            return cfg.exportUrl + '?' + query.toString();
        }

        function startDownload(button, format) {
            if (button.disabled) { return; }
            button.disabled = true;
            window.setTimeout(function () { button.disabled = false; }, 2000);
            window.location.assign(exportUrlFor(format));
        }

        var previewEl = null;
        var previewModal = null;
        var previewBody = null;
        var previewTitle = null;
        var previewNote = null;
        var previewDownload = null;
        var previewKind = 'xlsx';
        var previewToken = 0;

        function ensurePreview() {
            if (previewEl) { return; }

            previewEl = document.createElement('div');
            previewEl.className = 'modal fade';
            previewEl.tabIndex = -1;
            previewEl.setAttribute('aria-hidden', 'true');
            previewEl.innerHTML =
                '<div class="modal-dialog modal-xl modal-dialog-centered modal-dialog-scrollable">' +
                '<div class="modal-content">' +
                '<div class="modal-header">' +
                '<h5 class="modal-title" data-preview="title">Preview</h5>' +
                '<button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>' +
                '</div>' +
                '<div class="modal-body preview-body" data-preview="body"></div>' +
                '<div class="modal-footer">' +
                '<span class="preview-footer-note" data-preview="note"></span>' +
                '<button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Close</button>' +
                '<button type="button" class="btn btn-primary" data-preview="download">' + downloadIcon + ' Download</button>' +
                '</div>' +
                '</div></div>';
            document.body.appendChild(previewEl);

            previewBody = previewEl.querySelector('[data-preview="body"]');
            previewTitle = previewEl.querySelector('[data-preview="title"]');
            previewNote = previewEl.querySelector('[data-preview="note"]');
            previewDownload = previewEl.querySelector('[data-preview="download"]');
            previewModal = window.bootstrap.Modal.getOrCreateInstance(previewEl);

            previewDownload.addEventListener('click', function () {
                startDownload(previewDownload, previewKind);
            });

            previewEl.addEventListener('hidden.bs.modal', function () {
                previewToken++;
                previewBody.innerHTML = '';
                previewNote.textContent = '';
            });
        }

        function renderExcelPreview(data) {
            var headers = data.headers || [];
            var rows = data.rows || [];

            var html = '<div class="preview-meta">' +
                '<div class="preview-shop">' + esc(data.shopName) + '</div>' +
                '<div class="preview-title">' + esc(data.title) + '</div>' +
                '<div class="preview-sub">Generated ' + esc(data.generatedAt) +
                (data.generatedBy ? ' by ' + esc(data.generatedBy) : '') +
                (data.filter ? ' | Filter: ' + esc(data.filter) : '') +
                ' | ' + esc(data.total) + ' records</div></div>';

            html += '<div class="preview-scroll"><table class="table table-sm preview-table"><thead><tr>';
            headers.forEach(function (header) { html += '<th>' + esc(header) + '</th>'; });
            html += '</tr></thead><tbody>';

            if (!rows.length) {
                html += '<tr><td class="preview-empty" colspan="' + (headers.length || 1) + '">No records found</td></tr>';
            }

            rows.forEach(function (row) {
                html += '<tr>';
                for (var i = 0; i < headers.length; i++) {
                    html += '<td>' + esc(row[i]) + '</td>';
                }
                html += '</tr>';
            });

            html += '</tbody></table></div>';
            previewBody.innerHTML = html;

            if (data.total > rows.length) {
                previewNote.textContent = 'Showing the first ' + rows.length + ' of ' + data.total +
                    ' records. Download the file to get all rows.';
            }
        }

        function openPreview(kind) {
            if (!window.bootstrap) { window.location.assign(exportUrlFor(kind)); return; }

            ensurePreview();
            previewKind = kind;
            var token = ++previewToken;

            previewTitle.textContent = kind === 'pdf' ? 'PDF Preview' : 'Excel Preview';
            previewNote.textContent = '';
            previewBody.className = 'modal-body preview-body' + (kind === 'pdf' ? ' preview-body-pdf' : '');
            previewModal.show();

            if (kind === 'pdf') {
                previewBody.innerHTML = '<iframe class="preview-frame" title="PDF preview" src="' +
                    esc(exportUrlFor('pdfview')) + '"></iframe>';
                return;
            }

            previewBody.innerHTML = '<div class="preview-state">Loading preview...</div>';

            window.fetch(exportUrlFor('preview'), {
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' }
            })
                .then(function (response) {
                    if (!response.ok) { throw new Error('failed'); }
                    return response.json();
                })
                .then(function (data) {
                    if (token !== previewToken) { return; }
                    renderExcelPreview(data);
                })
                .catch(function () {
                    if (token !== previewToken) { return; }
                    previewBody.innerHTML =
                        '<div class="preview-state text-danger">Could not load the preview. Please try again.</div>';
                });
        }

        if (exportBox && cfg.exportUrl) {
            exportBox.classList.add('export-group');
            exportBox.innerHTML =
                '<div class="btn-group btn-group-sm" role="group">' +
                '<button type="button" class="btn btn-outline-secondary" data-view="xlsx" title="View Excel preview">Excel</button>' +
                '<button type="button" class="btn btn-outline-secondary" data-download="xlsx" title="Download Excel" aria-label="Download Excel">' + downloadIcon + '</button>' +
                '</div>' +
                '<div class="btn-group btn-group-sm" role="group">' +
                '<button type="button" class="btn btn-outline-secondary" data-view="pdf" title="View PDF preview">PDF</button>' +
                '<button type="button" class="btn btn-outline-secondary" data-download="pdf" title="Download PDF" aria-label="Download PDF">' + downloadIcon + '</button>' +
                '</div>';

            exportBox.addEventListener('click', function (event) {
                var viewButton = event.target.closest('[data-view]');
                if (viewButton) {
                    openPreview(viewButton.getAttribute('data-view'));
                    return;
                }

                var downloadButton = event.target.closest('[data-download]');
                if (downloadButton) {
                    startDownload(downloadButton, downloadButton.getAttribute('data-download'));
                }
            });
        }

        function reload() {
            if (table.getPage() === 1) {
                table.replaceData();
            } else {
                table.setPage(1);
            }
        }

        function applySearch(value) {
            searchTerm = (value || '').trim();
            if (clearButton) { clearButton.hidden = !searchTerm; }
            reload();
        }

        if (searchInput) {
            searchInput.addEventListener('input', function () {
                window.clearTimeout(searchTimer);
                searchTimer = window.setTimeout(function () { applySearch(searchInput.value); }, 350);
            });
            searchInput.addEventListener('keydown', function (event) {
                if (event.key === 'Enter') {
                    event.preventDefault();
                    window.clearTimeout(searchTimer);
                    applySearch(searchInput.value);
                }
            });
        }

        if (clearButton) {
            clearButton.addEventListener('click', function () {
                if (searchInput) { searchInput.value = ''; searchInput.focus(); }
                applySearch('');
            });
        }

        return { table: table, reload: reload };
    }

    window.PharmaGrid = { create: create, fmt: fmt, esc: esc, dash: dash };
})(window, document);