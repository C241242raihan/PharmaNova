// @ts-nocheck
(function (window, document) {
    'use strict';

    var root = document.getElementById('pos');
    if (!root) { return; }

    var searchUrl = root.getAttribute('data-search-url');
    var completeUrl = root.getAttribute('data-complete-url');
    var sslStartUrl = root.getAttribute('data-ssl-start-url') || '/OnlinePayment/Start';
    var currency = root.getAttribute('data-currency') || '';
    var vatPercent = parseFloat(root.getAttribute('data-vat')) || 0;

    var searchInput = document.getElementById('posSearch');
    var resultsBox = document.getElementById('posResults');
    var cartBody = document.getElementById('posCart');
    var discountInput = document.getElementById('posDiscount');
    var methodSelect = document.getElementById('posMethod');
    var sslBox = document.getElementById('posSslBox');
    var digitalBox = document.getElementById('posDigitalBox');
    var cashBox = document.getElementById('posCashBox');
    var payInfo = document.getElementById('posPayInfo');
    var payRefLabel = document.getElementById('posPayRefLabel');
    var payRefInput = document.getElementById('posPayRef');
    var paidInput = document.getElementById('posPaid');
    var exactButton = document.getElementById('posExact');
    var completeButton = document.getElementById('posComplete');
    var clearButton = document.getElementById('posClear');
    var errorBox = document.getElementById('posError');
    var customerName = document.getElementById('posCustomerName');
    var customerPhone = document.getElementById('posCustomerPhone');

    var subTotalEl = document.getElementById('posSubTotal');
    var vatEl = document.getElementById('posVat');
    var grandEl = document.getElementById('posGrand');
    var changeEl = document.getElementById('posChange');
    var changeLabel = document.getElementById('posChangeLabel');
    var changeBox = document.getElementById('posChangeBox');

    var CART_STORAGE_KEY = 'pharmanova_pos_cart_v1';

    function saveCartToStorage() {
        try {
            window.sessionStorage.setItem(CART_STORAGE_KEY, JSON.stringify(cart));
        } catch (e) { }
    }

    function clearCartStorage() {
        try {
            window.sessionStorage.removeItem(CART_STORAGE_KEY);
        } catch (e) { }
    }

    function loadCartFromStorage() {
        try {
            var raw = window.sessionStorage.getItem(CART_STORAGE_KEY);
            var parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed : [];
        } catch (e) {
            return [];
        }
    }

    var cart = loadCartFromStorage();
    var results = [];
    var activeIndex = -1;
    var searchTimer = null;
    var searchToken = 0;
    var submitting = false;
    var finished = false;

    function esc(value) {
        if (value === null || value === undefined) { return ''; }
        return String(value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function round(value) {
        return Math.round((value + Number.EPSILON) * 100) / 100;
    }

    function money(value) {
        return round(value).toFixed(2);
    }

    function labelOf(item) {
        return item.strength ? item.name + ' ' + item.strength : item.name;
    }

    function selectedMethodName() {
        if (!methodSelect) { return ''; }
        var opt = methodSelect.options[methodSelect.selectedIndex];
        return opt ? opt.text.trim() : '';
    }

    function isSslCommerz() {
        return selectedMethodName().toLowerCase().indexOf('sslcommerz') !== -1;
    }

    function updateButtonAppearance() {
        if (submitting) { return; }
        if (isSslCommerz()) {
            completeButton.textContent = 'Pay Online via SSLCommerz';
            completeButton.style.background = 'linear-gradient(135deg, #0f4c5c 0%, #0d9488 100%)';
            completeButton.style.borderColor = '#0f4c5c';
        } else {
            completeButton.textContent = 'Complete Sale';
            completeButton.style.background = '';
            completeButton.style.borderColor = '';
        }
    }

    function updatePaymentMethodUI() {
        if (!methodSelect) { return; }

        var methodName = selectedMethodName();
        var lower = methodName.toLowerCase();

        if (isSslCommerz()) {
            if (sslBox) { sslBox.hidden = false; }
            if (digitalBox) { digitalBox.hidden = true; }
            if (cashBox) { cashBox.hidden = true; }
            if (payRefInput) { payRefInput.value = ''; }
            updateButtonAppearance();
            return;
        }

        if (sslBox) { sslBox.hidden = true; }
        if (cashBox) { cashBox.hidden = false; }
        updateButtonAppearance();

        var isDigital = methodName !== '' && lower !== 'cash';
        if (!isDigital) {
            if (digitalBox) { digitalBox.hidden = true; }
            if (payRefInput) { payRefInput.value = ''; }
            return;
        }

        if (!digitalBox) { return; }
        digitalBox.hidden = false;

        var bkash = digitalBox.getAttribute('data-bkash') || '';
        var nagad = digitalBox.getAttribute('data-nagad') || '';
        var qr = digitalBox.getAttribute('data-qr') || '';

        var isBkash = lower.indexOf('bkash') !== -1;
        var isNagad = lower.indexOf('nagad') !== -1;
        var isCard = lower.indexOf('card') !== -1;

        var badgeColor = isBkash ? '#e2136e' : (isNagad ? '#f6921e' : '#0f4c5c');
        var numberText = '';

        if (isBkash) {
            numberText = bkash
                ? '<div class="small mt-1">bKash Number: <strong class="user-select-all">' + esc(bkash) + '</strong></div>'
                : '<div class="small text-muted mt-1">Tip: Add your bKash number in Settings</div>';
            if (payRefLabel) { payRefLabel.textContent = 'bKash Transaction ID (TrxID)'; }
            if (payRefInput) { payRefInput.placeholder = 'e.g. 9H7A2K1M8P or last 4 digits'; }
        } else if (isNagad) {
            numberText = nagad
                ? '<div class="small mt-1">Nagad Number: <strong class="user-select-all">' + esc(nagad) + '</strong></div>'
                : '<div class="small text-muted mt-1">Tip: Add your Nagad number in Settings</div>';
            if (payRefLabel) { payRefLabel.textContent = 'Nagad Transaction ID (TrxID)'; }
            if (payRefInput) { payRefInput.placeholder = 'e.g. 72A9K81M or last 4 digits'; }
        } else if (isCard) {
            if (payRefLabel) { payRefLabel.textContent = 'Card Approval / Last 4 Digits'; }
            if (payRefInput) { payRefInput.placeholder = 'e.g. Auth code or last 4 digits'; }
        } else {
            if (payRefLabel) { payRefLabel.textContent = methodName + ' Reference / TrxID'; }
            if (payRefInput) { payRefInput.placeholder = 'Enter transaction ID or reference'; }
        }

        var qrHtml = (!isCard && qr)
            ? '<div class="mt-2 text-center"><a href="' + esc(qr) + '" target="_blank" title="Click to enlarge QR"><img src="' + esc(qr) + '" alt="Payment QR" class="border rounded bg-white p-1" style="max-height:110px; max-width:110px;" /></a></div>'
            : '';

        if (payInfo) {
            payInfo.innerHTML =
                '<div class="d-flex align-items-center justify-content-between">' +
                '<span class="badge" style="background-color:' + badgeColor + ';">' + esc(methodName) + ' Payment</span>' +
                '<span class="small text-muted">Counter</span>' +
                '</div>' +
                numberText +
                qrHtml;
        }
    }

    function totals() {
        var subTotal = 0;
        cart.forEach(function (line) { subTotal += round(line.price * line.qty); });
        subTotal = round(subTotal);

        var discount = parseFloat(discountInput.value);
        if (isNaN(discount) || discount < 0) { discount = 0; }
        if (discount > subTotal) {
            discount = subTotal;
            discountInput.value = money(subTotal);
        }
        discount = round(discount);

        var taxable = round(subTotal - discount);
        var vat = round(taxable * vatPercent / 100);
        var grand = round(taxable + vat);

        return { subTotal: subTotal, discount: discount, vat: vat, grand: grand };
    }

    function showError(message) {
        if (!message) {
            errorBox.hidden = true;
            errorBox.textContent = '';
            return;
        }
        errorBox.textContent = message;
        errorBox.hidden = false;
    }

    function renderCart() {
        if (!cart.length) {
            cartBody.innerHTML = '<tr><td colspan="5" class="empty-state">The cart is empty</td></tr>';
            return;
        }

        var html = '';
        cart.forEach(function (line, index) {
            html += '<tr data-index="' + index + '">' +
                '<td><span class="fw-semibold">' + esc(labelOf(line)) + '</span>' +
                '<span class="pos-line-sub">' + esc(line.unitName) + ' | In stock: ' + esc(line.stock) + '</span></td>' +
                '<td class="text-end text-nowrap">' + esc(currency) + ' ' + money(line.price) + '</td>' +
                '<td class="text-center"><div class="pos-qty">' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-act="dec" aria-label="Decrease">-</button>' +
                '<input type="number" class="form-control form-control-sm text-center" data-act="qty" min="1" max="' + esc(line.stock) + '" step="1" value="' + esc(line.qty) + '" />' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-act="inc" aria-label="Increase">+</button>' +
                '</div></td>' +
                '<td class="text-end text-nowrap fw-semibold">' + esc(currency) + ' ' + money(line.price * line.qty) + '</td>' +
                '<td class="col-actions"><button type="button" class="btn btn-sm btn-outline-danger" data-act="remove">Remove</button></td>' +
                '</tr>';
        });
        cartBody.innerHTML = html;
    }

    function refreshTotals() {
        var t = totals();
        subTotalEl.textContent = money(t.subTotal);
        vatEl.textContent = money(t.vat);
        grandEl.textContent = money(t.grand);

        if (isSslCommerz()) {
            completeButton.disabled = submitting || !cart.length || t.grand <= 0 || !methodSelect.value;
            return;
        }

        var paid = parseFloat(paidInput.value);
        var hasPaid = !isNaN(paid);
        var diff = hasPaid ? round(paid - t.grand) : 0;

        changeBox.classList.remove('is-short', 'is-ok');

        if (!cart.length || !hasPaid) {
            changeLabel.textContent = 'Change';
            changeEl.textContent = '0.00';
        } else if (diff < 0) {
            changeLabel.textContent = 'Short by';
            changeEl.textContent = money(-diff);
            changeBox.classList.add('is-short');
        } else {
            changeLabel.textContent = 'Change';
            changeEl.textContent = money(diff);
            changeBox.classList.add('is-ok');
        }

        completeButton.disabled = submitting || !cart.length || !hasPaid || diff < 0 || !methodSelect.value;
    }

    function refresh() {
        saveCartToStorage();
        renderCart();
        refreshTotals();
    }

    function resetPosForm() {
        cart = [];
        clearCartStorage();
        finished = false;
        submitting = false;
        discountInput.value = '0';
        paidInput.value = '';
        customerName.value = '';
        customerPhone.value = '';
        if (payRefInput) { payRefInput.value = ''; }
        updatePaymentMethodUI();
        showError('');
        refresh();
        if (searchInput) { searchInput.focus(); }
    }

    function addToCart(item) {
        if (!item || item.stock <= 0) { return; }

        var existing = cart.filter(function (line) { return line.id === item.id; })[0];

        if (existing) {
            if (existing.qty < existing.stock) {
                existing.qty += 1;
            } else {
                showError('Only ' + existing.stock + ' of ' + labelOf(existing) + ' are in stock.');
                return;
            }
        } else {
            cart.push({
                id: item.id,
                name: item.name,
                strength: item.strength,
                unitName: item.unitName || '',
                price: Number(item.price),
                stock: Number(item.stock),
                qty: 1
            });
        }

        showError('');
        refresh();
    }

    function closeResults() {
        resultsBox.hidden = true;
        resultsBox.innerHTML = '';
        results = [];
        activeIndex = -1;
    }

    function highlight() {
        var nodes = resultsBox.querySelectorAll('.pos-result');
        for (var i = 0; i < nodes.length; i++) {
            nodes[i].classList.toggle('active', i === activeIndex);
            if (i === activeIndex) { nodes[i].scrollIntoView({ block: 'nearest' }); }
        }
    }

    function renderResults() {
        if (!results.length) {
            resultsBox.innerHTML = '<div class="pos-result-empty">No medicines found</div>';
            resultsBox.hidden = false;
            return;
        }

        var html = '';
        results.forEach(function (item, index) {
            var sub = [item.typeName, item.genericName].filter(Boolean).join(' | ');
            var out = item.stock <= 0;
            html += '<button type="button" class="pos-result' + (out ? ' is-out' : '') + '" data-index="' + index + '"' + (out ? ' disabled' : '') + '>' +
                '<span class="pos-result-main"><span class="pos-result-name">' + esc(labelOf(item)) + '</span>' +
                '<span class="pos-result-sub">' + esc(sub) + '</span></span>' +
                '<span class="pos-result-side"><span class="pos-result-price">' + esc(currency) + ' ' + money(item.price) + '</span>' +
                (out ? '<span class="badge text-bg-danger">Out of stock</span>' : '<span class="pos-result-stock">Stock: ' + esc(item.stock) + '</span>') +
                '</span></button>';
        });

        resultsBox.innerHTML = html;
        resultsBox.hidden = false;
        activeIndex = -1;
    }

    function search(autoAdd) {
        var term = searchInput.value.trim();
        if (!term) { closeResults(); return Promise.resolve(); }

        var token = ++searchToken;

        return window.fetch(searchUrl + '?term=' + encodeURIComponent(term), {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' }
        })
            .then(function (response) {
                if (!response.ok) { throw new Error('failed'); }
                return response.json();
            })
            .then(function (data) {
                if (token !== searchToken) { return; }
                results = data || [];

                if (autoAdd) {
                    var lower = term.toLowerCase();
                    var exact = results.filter(function (r) { return r.barcode && String(r.barcode).toLowerCase() === lower; })[0];
                    var pick = exact || (results.length === 1 ? results[0] : null);

                    if (pick) {
                        addToCart(pick);
                        searchInput.value = '';
                        closeResults();
                        return;
                    }
                }

                renderResults();
            })
            .catch(function () {
                if (token !== searchToken) { return; }
                resultsBox.innerHTML = '<div class="pos-result-empty text-danger">Could not load medicines</div>';
                resultsBox.hidden = false;
            });
    }

    searchInput.addEventListener('input', function () {
        window.clearTimeout(searchTimer);
        searchTimer = window.setTimeout(function () { search(false); }, 220);
    });

    searchInput.addEventListener('keydown', function (event) {
        if (event.key === 'ArrowDown' && results.length) {
            event.preventDefault();
            activeIndex = Math.min(activeIndex + 1, results.length - 1);
            highlight();
        } else if (event.key === 'ArrowUp' && results.length) {
            event.preventDefault();
            activeIndex = Math.max(activeIndex - 1, 0);
            highlight();
        } else if (event.key === 'Enter') {
            event.preventDefault();

            if (activeIndex >= 0 && results[activeIndex]) {
                addToCart(results[activeIndex]);
                searchInput.value = '';
                closeResults();
            } else {
                window.clearTimeout(searchTimer);
                search(true);
            }
        } else if (event.key === 'Escape') {
            closeResults();
        }
    });

    resultsBox.addEventListener('click', function (event) {
        var button = event.target.closest('.pos-result');
        if (!button || button.disabled) { return; }

        addToCart(results[parseInt(button.getAttribute('data-index'), 10)]);
        searchInput.value = '';
        closeResults();
        searchInput.focus();
    });

    document.addEventListener('click', function (event) {
        if (!event.target.closest('.pos-search')) { closeResults(); }
    });

    cartBody.addEventListener('click', function (event) {
        var button = event.target.closest('[data-act]');
        if (!button) { return; }

        var row = button.closest('tr');
        var line = cart[parseInt(row.getAttribute('data-index'), 10)];
        if (!line) { return; }

        var act = button.getAttribute('data-act');

        if (act === 'inc') {
            if (line.qty < line.stock) { line.qty += 1; } else { showError('Only ' + line.stock + ' of ' + labelOf(line) + ' are in stock.'); return; }
        } else if (act === 'dec') {
            if (line.qty > 1) { line.qty -= 1; }
        } else if (act === 'remove') {
            cart.splice(cart.indexOf(line), 1);
        } else {
            return;
        }

        showError('');
        refresh();
    });

    cartBody.addEventListener('change', function (event) {
        var input = event.target.closest('input[data-act="qty"]');
        if (!input) { return; }

        var row = input.closest('tr');
        var line = cart[parseInt(row.getAttribute('data-index'), 10)];
        if (!line) { return; }

        var value = parseInt(input.value, 10);
        if (isNaN(value) || value < 1) { value = 1; }
        if (value > line.stock) {
            value = line.stock;
            showError('Only ' + line.stock + ' of ' + labelOf(line) + ' are in stock.');
        } else {
            showError('');
        }

        line.qty = value;
        refresh();
    });

    function onMethodChanged() {
        updatePaymentMethodUI();
        refreshTotals();
    }

    discountInput.addEventListener('input', refreshTotals);
    paidInput.addEventListener('input', refreshTotals);
    methodSelect.addEventListener('change', onMethodChanged);
    if (window.jQuery) { window.jQuery(methodSelect).on('change', onMethodChanged); }

    exactButton.addEventListener('click', function () {
        paidInput.value = money(totals().grand);
        refreshTotals();
    });

    clearButton.addEventListener('click', resetPosForm);

    function antiForgeryToken() {
        var input = document.querySelector('#antiForgeryForm input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function redirectToSslCommerz(saleId) {
        clearCartStorage();
        var form = document.createElement('form');
        form.method = 'POST';
        form.action = sslStartUrl;

        var saleInput = document.createElement('input');
        saleInput.type = 'hidden';
        saleInput.name = 'saleId';
        saleInput.value = String(saleId);
        form.appendChild(saleInput);

        var tokenInput = document.createElement('input');
        tokenInput.type = 'hidden';
        tokenInput.name = '__RequestVerificationToken';
        tokenInput.value = antiForgeryToken();
        form.appendChild(tokenInput);

        document.body.appendChild(form);
        form.submit();
    }

    function startSslCommerzPayment(saleId, grandTotal) {
        if (typeof window.showSslCommerzQrModal !== 'function') {
            redirectToSslCommerz(saleId);
            return;
        }

        var formData = new FormData();
        formData.append('saleId', String(saleId));
        formData.append('__RequestVerificationToken', antiForgeryToken());

        window.fetch(sslStartUrl, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' },
            body: formData
        })
            .then(function (response) {
                var contentType = response.headers.get('content-type') || '';
                if (!response.ok || contentType.indexOf('application/json') === -1) {
                    redirectToSslCommerz(saleId);
                    return null;
                }
                return response.json();
            })
            .then(function (data) {
                if (!data) { return; }
                if (data.success && data.gatewayUrl) {
                    var modalEl = document.getElementById('sslQrModal');
                    var directBtn = document.getElementById('sslQrDirectBtn');

                    if (directBtn) {
                        directBtn.addEventListener('click', clearCartStorage, { once: true });
                    }

                    if (modalEl) {
                        modalEl.addEventListener('hidden.bs.modal', function () {
                            finished = false;
                            submitting = false;
                            updateButtonAppearance();
                            refreshTotals();
                        }, { once: true });
                    }

                    var fullUrl = data.gatewayUrl.indexOf('http') === 0
                        ? data.gatewayUrl
                        : window.location.origin + data.gatewayUrl;

                    window.showSslCommerzQrModal(fullUrl, currency + ' ' + money(grandTotal));
                } else {
                    finished = false;
                    submitting = false;
                    updateButtonAppearance();
                    refreshTotals();
                    showError(data.error || 'Could not start SSLCommerz payment.');
                }
            })
            .catch(function () {
                redirectToSslCommerz(saleId);
            });
    }

    completeButton.addEventListener('click', function () {
        if (submitting || !cart.length) { return; }

        var useSsl = isSslCommerz();
        var t = totals();

        if (useSsl && t.grand <= 0) {
            showError('Payable total must be greater than 0 for SSLCommerz.');
            return;
        }

        submitting = true;
        completeButton.disabled = true;
        completeButton.textContent = useSsl ? 'Generating Payment QR...' : 'Saving...';
        showError('');

        var payload = {
            items: cart.map(function (line) { return { medicineId: line.id, quantity: line.qty }; }),
            discountAmount: t.discount,
            paymentMethodId: parseInt(methodSelect.value, 10),
            paymentReference: useSsl ? 'Pending SSLCommerz' : (payRefInput ? payRefInput.value : ''),
            amountPaid: useSsl ? t.grand : (parseFloat(paidInput.value) || 0),
            customerName: customerName.value,
            customerPhone: customerPhone.value
        };

        window.fetch(completeUrl, {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'application/json',
                'RequestVerificationToken': antiForgeryToken()
            },
            body: JSON.stringify(payload)
        })
            .then(function (response) {
                if (!response.ok) { throw new Error('failed'); }
                return response.json();
            })
            .then(function (result) {
                if (result && result.success) {
                    finished = true;
                    if (useSsl && result.saleId) {
                        startSslCommerzPayment(result.saleId, t.grand);
                    } else {
                        clearCartStorage();
                        window.location.assign(result.invoiceUrl);
                    }
                    return;
                }
                showError((result && result.error) || 'The sale could not be completed.');
            })
            .catch(function () {
                showError('The sale could not be completed. Please check your connection and try again.');
            })
            .then(function () {
                if (finished) { return; }
                submitting = false;
                updateButtonAppearance();
                refreshTotals();
            });
    });

    window.addEventListener('beforeunload', function (event) {
        if (cart.length && !finished) {
            event.preventDefault();
            event.returnValue = '';
        }
    });

    updatePaymentMethodUI();
    refresh();
})(window, document);