window.addressCompleteInterop = {

    getValue: function (elementId) {
        var input = document.getElementById(elementId);
        return input ? input.value : "";
    },

    init: function (dotNetHelper, apiKey) {

        var fields = [
            {
                element: "adresse",
                field: "",
                mode: pca.fieldMode.SEARCH
            }
        ];

        var options = {
            key: apiKey,
            culture: "fr-CA",
            languagePreference: "fra",
            suppressAutocomplete: true
        };

        var control = new pca.Address(fields, options);

        control.listen("populate", function (address) {

            var adresseComplete = "";

            if (address.Line1) {
                adresseComplete = address.Line1;
            }

            if (address.Line2) {
                adresseComplete += ", " + address.Line2;
            }

            if (address.City) {
                adresseComplete += ", " + address.City;
            }

            if (address.ProvinceName) {
                adresseComplete += ", " + address.ProvinceName;
            }

            if (address.PostalCode) {
                adresseComplete += ", " + address.PostalCode;
            }

            var input = document.getElementById("adresse");
            if (input) {
                input.value = adresseComplete;
                input.dispatchEvent(new Event("input", { bubbles: true }));
                input.dispatchEvent(new Event("change", { bubbles: true }));
            }

            dotNetHelper.invokeMethodAsync(
                "AdresseSelectionnee",
                adresseComplete
            );

        });

        return control;

    }
};