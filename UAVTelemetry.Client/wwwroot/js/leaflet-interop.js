function initMap(elementId, lat, lon, zoom) {
    var map = L.map(elementId).setView([lat, lon], zoom);

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '© OpenStreetMap contributors'
    }).addTo(map);

    var marker = L.marker([lat, lon]).addTo(map);
    var trackPoints = [[lat, lon]];
    var polyline = L.polyline(trackPoints, { color: '#667eea', weight: 3 }).addTo(map);

    map.marker = marker;
    map.trackPoints = trackPoints;
    map.polyline = polyline;

    return true;
}

function updateMarker(lat, lon) {
    var mapElement = document.getElementById('gps-map');
    if (mapElement && mapElement._leaflet_map) {
        var map = mapElement._leaflet_map;
        if (map.marker) {
            map.marker.setLatLng([lat, lon]);
            map.setView([lat, lon], map.getZoom());
        }
    }
}

function addTrackPoint(lat, lon) {
    var mapElement = document.getElementById('gps-map');
    if (mapElement && mapElement._leaflet_map) {
        var map = mapElement._leaflet_map;
        if (map.polyline) {
            map.trackPoints.push([lat, lon]);
            map.polyline.setLatLngs(map.trackPoints);
        }
    }
}

function clearTrack() {
    var mapElement = document.getElementById('gps-map');
    if (mapElement && mapElement._leaflet_map) {
        var map = mapElement._leaflet_map;
        if (map.polyline) {
            map.trackPoints = [];
            map.polyline.setLatLngs(map.trackPoints);
        }
    }
}