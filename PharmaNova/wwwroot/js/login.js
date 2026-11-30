(function () {
    'use strict';

    var toggleButton = document.getElementById('togglePassword');
    var passwordInput = document.getElementById('passwordInput');

    if (!toggleButton || !(passwordInput instanceof HTMLInputElement)) {
        return;
    }

    toggleButton.addEventListener('click', function () {
        var show = passwordInput.type === 'password';
        passwordInput.type = show ? 'text' : 'password';
        toggleButton.textContent = show ? 'Hide' : 'Show';
    });
})();