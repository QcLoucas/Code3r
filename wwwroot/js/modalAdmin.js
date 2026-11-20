window.activityModalInterop = {
    show: function (modalId) {
        const modalElement = document.getElementById(modalId);
        if (!modalElement || !window.bootstrap) return;
        bootstrap.Modal.getOrCreateInstance(modalElement).show();
    },
    close: function (modalId) {
        const modalElement = document.getElementById(modalId);
        if (!modalElement || !window.bootstrap) return;
        const modal = bootstrap.Modal.getInstance(modalElement);
        if (modal) modal.hide();
    }
};
