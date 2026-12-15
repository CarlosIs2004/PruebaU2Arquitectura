// Mashup: Leaflet/OpenStreetMap map + OSRM routes from the user to the origin airport.
(function () {
    const el = document.getElementById("mapa");
    if (!el || typeof L === "undefined") return;

    const origen = [parseFloat(el.dataset.olat), parseFloat(el.dataset.olon)];
    const destino = [parseFloat(el.dataset.dlat), parseFloat(el.dataset.dlon)];
    const info = document.getElementById("rutaInfo");

    const map = L.map(el);
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; OpenStreetMap contributors"
    }).addTo(map);

    L.marker(origen).addTo(map).bindPopup("Salida: " + el.dataset.oname);
    L.marker(destino).addTo(map).bindPopup("Llegada: " + el.dataset.dname);
    L.polyline([origen, destino], { color: "#0b3d91", dashArray: "8 8", weight: 2 }).addTo(map);
    map.fitBounds([origen, destino], { padding: [40, 40] });

    let capa = L.layerGroup().addTo(map);
    let esperandoClic = false;

    async function calcular(desde) {
        info.textContent = "Calculando rutas con OSRM...";
        capa.clearLayers();
        const url = "https://router.project-osrm.org/route/v1/driving/" +
            desde[1] + "," + desde[0] + ";" + origen[1] + "," + origen[0] +
            "?overview=full&geometries=geojson&alternatives=true";
        try {
            const resp = await fetch(url);
            const data = await resp.json();
            if (data.code !== "Ok" || !data.routes.length) throw new Error(data.code);
            const rutas = data.routes.slice().sort((a, b) => a.duration - b.duration);
            rutas.slice(1).forEach(r => L.geoJSON(r.geometry, { style: { color: "#9e9e9e", weight: 5, opacity: .8 } }).addTo(capa));
            const mejor = L.geoJSON(rutas[0].geometry, { style: { color: "#1565c0", weight: 7 } }).addTo(capa);
            L.circleMarker(desde, { radius: 8, color: "#2e7d32" }).addTo(capa).bindPopup("Tu ubicacion");
            map.fitBounds(mejor.getBounds(), { padding: [30, 30] });
            info.innerHTML = rutas.map((r, i) =>
                (i === 0 ? "<strong>Ruta recomendada</strong>" : "Alternativa " + i) + ": " +
                (r.distance / 1000).toFixed(1) + " km, " + Math.round(r.duration / 60) + " min").join(" &middot; ");
        } catch (e) {
            info.textContent = "No se pudo calcular la ruta (OSRM no disponible o sin ruta por carretera).";
        }
    }

    map.on("click", e => {
        if (!esperandoClic) return;
        esperandoClic = false;
        calcular([e.latlng.lat, e.latlng.lng]);
    });

    document.getElementById("btnRuta")?.addEventListener("click", () => {
        if (!navigator.geolocation) {
            esperandoClic = true;
            info.textContent = "Tu navegador no comparte ubicacion. Haz clic en el mapa para elegir el punto de partida.";
            return;
        }
        info.textContent = "Obteniendo tu ubicacion...";
        navigator.geolocation.getCurrentPosition(
            pos => calcular([pos.coords.latitude, pos.coords.longitude]),
            () => {
                esperandoClic = true;
                map.setView(origen, 11);
                info.textContent = "No se obtuvo tu ubicacion. Haz clic en el mapa para elegir el punto de partida.";
            },
            { timeout: 8000 });
    });
})();
