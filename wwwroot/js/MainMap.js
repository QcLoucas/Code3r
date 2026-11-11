window.activityMap = {
    map: null,
    markersLayer: null,

    initialize: function () {
        this.map = L.map('map').setView([46.342869, -72.585811], 13);


        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap contributors'
        }).addTo(this.map);

        this.markersLayer = L.layerGroup().addTo(this.map);
    },

    addMarkers: function (activities) {
        
        // Clear existing markers before adding new ones
        this.markersLayer.clearLayers();

        activities.forEach(activity => {
            const marker = L.marker([activity.latitude, activity.longitude]).addTo(this.markersLayer);
            marker.bindPopup(`<b>${this.escapeHtml(activity.name)}</b><br>${this.escapeHtml(activity.address)}<br><a href="/register/${activity.id}">Lien vers les détails</a>`);
        });
    },

    escapeHtml: function (value) {
        const element = document.createElement('div');
        element.textContent = value;
        return element.innerHTML;
    }
};

window.activityLocationMap = {
    maps: {},

    initializeFromElement: function (element) {
        const latitude = Number.parseFloat(element.dataset.mapLatitude);
        const longitude = Number.parseFloat(element.dataset.mapLongitude);

        if (!Number.isFinite(latitude) || !Number.isFinite(longitude)) {
            return;
        }

        this.initialize(
            element.id,
            latitude,
            longitude,
            element.dataset.mapName || '',
            element.dataset.mapAddress || '');
    },

    observe: function () {
        const initializeMaps = (root = document) => {
            if (root.matches?.('[data-map-latitude][data-map-longitude]')) {
                this.initializeFromElement(root);
            }

            root.querySelectorAll?.('[data-map-latitude][data-map-longitude]').forEach(element => {
                this.initializeFromElement(element);
            });
        };

        initializeMaps();
        new MutationObserver(mutations => {
            mutations.forEach(mutation => {
                mutation.addedNodes.forEach(node => {
                    if (node.nodeType === Node.ELEMENT_NODE) {
                        initializeMaps(node);
                    }
                });
            });
        }).observe(document.body, {
            childList: true,
            subtree: true
        });
    },

    initialize: function (elementId, latitude, longitude, name, address) {
        const element = document.getElementById(elementId);
        const existingMap = this.maps[elementId];

        if (existingMap && existingMap.getContainer() !== element) {
            existingMap.remove();
            delete this.maps[elementId];
        }

        if (this.maps[elementId]) {
            this.maps[elementId].setView([latitude, longitude], 16);
            this.maps[elementId].invalidateSize();
            return;
        }

        const map = L.map(elementId).setView([latitude, longitude], 16);
        this.maps[elementId] = map;

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap contributors'
        }).addTo(map);

        const marker = L.marker([latitude, longitude]).addTo(map);
        marker.bindPopup(`<b>${this.escapeHtml(name)}</b><br>${this.escapeHtml(address)}`);
        setTimeout(() => map.invalidateSize(), 0);
    },

    escapeHtml: function (value) {
        const element = document.createElement('div');
        element.textContent = value;
        return element.innerHTML;
    }
};

window.activityLocationMap.observe();