window.adresseAutoComplete = {
    initializedElements: new WeakSet(),
};

function waitForElement(selector) {
    const element = document.querySelector(selector);
    if (element) {
        return Promise.resolve(element);
    }

    return new Promise((resolve) => {
        const observer = new MutationObserver(() => {
            const element = document.querySelector(selector);
            if (!element) {
                return;
            }

            observer.disconnect();
            resolve(element);
        });

        observer.observe(document.documentElement, { childList: true, subtree: true });
    });
}

function waitForGoogleMaps() {
    if (window.google?.maps?.importLibrary) {
        return Promise.resolve();
    }

    return new Promise((resolve) => {
        const check = () => {
            if (window.google?.maps?.importLibrary) {
                resolve();
                return;
            }

            window.setTimeout(check, 50);
        };

        check();
    });
}

async function init(elementId, dotNetReference) {
    await waitForGoogleMaps();
    const addressAutocomplete = await waitForElement(`#${elementId}`);
    await google.maps.importLibrary('places');

    if (window.adresseAutoComplete.initializedElements.has(addressAutocomplete)) {
        return;
    }

    window.adresseAutoComplete.initializedElements.add(addressAutocomplete);
    addressAutocomplete.addEventListener('gmp-select', async ({ placePrediction }) => {
        const place = placePrediction.toPlace();
        await place.fetchFields({ fields: ['formattedAddress', 'location'] });

        if (place.formattedAddress) {
            await dotNetReference.invokeMethodAsync(
                'SetAddress',
                place.formattedAddress,
                place.location?.lat() ?? null,
                place.location?.lng() ?? null);
        }
    });
}

window.adresseAutoComplete.initialize = (elementId, dotNetReference) =>
    init(elementId, dotNetReference);