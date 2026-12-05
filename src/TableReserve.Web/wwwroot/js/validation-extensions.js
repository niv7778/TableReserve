// Client-side twin of the server-side [FutureOrToday] attribute (data-val-futureortoday).
(function ($) {
    'use strict';
    if (!$ || !$.validator) return;

    $.validator.addMethod('futureortoday', function (value) {
        if (!value) return true;                       // [Required] handles empties
        const chosen = new Date(value + 'T00:00:00');
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        return chosen >= today;
    });
    $.validator.unobtrusive.adapters.addBool('futureortoday');
})(window.jQuery);
