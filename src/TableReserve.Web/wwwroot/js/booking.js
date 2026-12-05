// Booking page: Ajax availability check + slot -> table picker.
(function () {
    'use strict';

    const form = document.getElementById('booking-form');
    if (!form) return;

    const results = document.getElementById('availability-results');
    const slotInput = document.getElementById('TimeSlotId');
    const tableSelect = document.getElementById('DiningTableId');
    const partyInput = document.getElementById('PartySize');
    const dateInput = document.getElementById('Date');
    const restaurantId = document.getElementById('RestaurantId').value;
    const placeholder = '-- choose a time first --';

    function resetTables() {
        tableSelect.innerHTML = '';
        tableSelect.add(new Option(placeholder, ''));
    }

    function fillTables(radio, selectedId) {
        const tables = JSON.parse(radio.dataset.tables || '[]');
        tableSelect.innerHTML = '';
        tableSelect.add(new Option('-- choose a table --', ''));
        tables.forEach(function (t) { tableSelect.add(new Option(t.label, t.id)); });
        if (selectedId) tableSelect.value = selectedId;
    }

    function bindSlots() {
        results.querySelectorAll('input[name="slotChoice"]').forEach(function (radio) {
            radio.addEventListener('change', function () {
                slotInput.value = radio.value;
                fillTables(radio);
            });
            if (radio.checked) fillTables(radio, tableSelect.dataset.selected);
        });
    }

    async function loadAvailability() {
        slotInput.value = '';
        resetTables();
        if (!partyInput.value || !dateInput.value) { results.innerHTML = ''; return; }

        const query = new URLSearchParams({
            restaurantId: restaurantId,
            date: dateInput.value,
            partySize: partyInput.value
        });
        results.textContent = 'Checking availability...';
        try {
            const response = await fetch(form.dataset.availabilityUrl + '?' + query, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (!response.ok) {
                results.textContent = 'Could not check availability. Party size must be 1-20.';
                return;
            }
            results.innerHTML = await response.text();
            bindSlots();
        } catch (e) {
            results.textContent = 'Could not check availability. Please try again.';
        }
    }

    partyInput.addEventListener('change', loadAvailability);
    dateInput.addEventListener('change', loadAvailability);

    if (results.querySelector('input[name="slotChoice"]')) {
        bindSlots();               // page re-rendered after a failed submit
    } else {
        loadAvailability();        // first visit: show availability for the defaults
    }
})();
