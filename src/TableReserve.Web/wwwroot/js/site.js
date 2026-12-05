// Ajax helpers shared by the restaurant search and the menu dietary filter.
(function () {
    'use strict';

    function debounce(fn, ms) {
        let timer;
        return function () {
            clearTimeout(timer);
            timer = setTimeout(fn, ms);
        };
    }

    // Re-submits a GET form in the background and swaps the returned partial into a container.
    function ajaxForm(formId, targetId) {
        const form = document.getElementById(formId);
        const target = document.getElementById(targetId);
        if (!form || !target) return;

        const run = debounce(async function () {
            const query = new URLSearchParams(new FormData(form)).toString();
            try {
                const response = await fetch(form.action + '?' + query, {
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                if (response.ok) target.innerHTML = await response.text();
            } catch (e) {
                console.error('Ajax update failed', e);
            }
        }, 250);

        form.addEventListener('input', run);
        form.addEventListener('change', run);
        form.addEventListener('submit', function (e) { e.preventDefault(); run(); });
    }

    ajaxForm('restaurant-search', 'restaurant-results');
    ajaxForm('menu-filter', 'menu-results');
})();
