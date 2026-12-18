// Cascading dropdowns for the appointment booking form: Service -> Vet -> Time.
$(function () {
    var $service = $('#ServiceId');
    var $vet = $('#VetId');
    var $date = $('#Date');
    var $time = $('#Time');

    function resetSelect($select, placeholder) {
        $select.empty().append($('<option></option>').val('').text(placeholder));
    }

    function loadVets() {
        var serviceId = $service.val();
        resetSelect($vet, '-- Select a vet --');
        resetSelect($time, '-- Select a service, vet and date first --');
        if (!serviceId) return;

        $.getJSON('/Appointment/GetAvailableVets', { serviceId: serviceId }, function (vets) {
            resetSelect($vet, '-- Select a vet --');
            $.each(vets, function (i, vet) {
                $vet.append($('<option></option>').val(vet.id).text(vet.name));
            });
        });
    }

    function loadSlots() {
        var vetId = $vet.val();
        var serviceId = $service.val();
        var date = $date.val();
        resetSelect($time, '-- Select a service, vet and date first --');
        if (!vetId || !serviceId || !date) return;

        $.getJSON('/Appointment/GetAvailableSlots', { vetId: vetId, serviceId: serviceId, date: date }, function (slots) {
            if (!slots.length) {
                resetSelect($time, 'No available times for this day');
                return;
            }
            resetSelect($time, '-- Select a time --');
            $.each(slots, function (i, slot) {
                $time.append($('<option></option>').val(slot).text(slot));
            });
        });
    }

    $service.on('change', loadVets);
    $vet.on('change', loadSlots);
    $date.on('change', loadSlots);
});
