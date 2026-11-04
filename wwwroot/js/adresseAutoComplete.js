window.adresseAutoComplete = {
    initialized: false,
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

async function init(dotNetReference) {
    if (window.adresseAutoComplete.initialized) {
        return;
    }

    await waitForGoogleMaps();
    const addressAutocomplete = await waitForElement('#adresse-autocomplete');
    await google.maps.importLibrary('places');

    window.adresseAutoComplete.initialized = true;
    addressAutocomplete.addEventListener('gmp-select', async ({ placePrediction }) => {
        const place = placePrediction.toPlace();
        await place.fetchFields({ fields: ['formattedAddress'] });

        if (place.formattedAddress) {
            await dotNetReference.invokeMethodAsync('SetAddress', place.formattedAddress);
        }
    });
}

window.adresseAutoComplete.initialize = (dotNetReference) => init(dotNetReference);