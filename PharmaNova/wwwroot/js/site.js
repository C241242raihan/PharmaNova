document.addEventListener('DOMContentLoaded', function () {
    var modalElement = document.getElementById('confirmModal');
    if (!modalElement) {
        return;
    }

    var modal = new bootstrap.Modal(modalElement);
    var messageElement = document.getElementById('confirmMessage');
    var confirmButton = document.getElementById('confirmButton');
    var pendingForm = null;

    document.querySelectorAll('form.js-confirm').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            event.preventDefault();
            pendingForm = form;
            messageElement.textContent = form.dataset.message || 'Are you sure?';
            modal.show();
        });
    });

    confirmButton.addEventListener('click', function () {
        if (!pendingForm) {
            return;
        }
        modal.hide();
        pendingForm.submit();
    });
});