if (window.L) {
    const lat = document.getElementById("Latitude"), lng = document.getElementById("Longitude");
    const map = L.map("picker",{scrollWheelZoom:false}).setView([42.69,23.32],12);
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png",{
        maxZoom:19, attribution:'&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
    }).addTo(map);
    let dot;
    function refresh() {
        const a = Number(lat.value.replace(",", ".")), b = Number(lng.value.replace(",", "."));
        dot?.remove();
        if (lat.value && lng.value && Math.abs(a)<=90 && Math.abs(b)<=180) {
            dot = L.circleMarker([a,b],{color:"#086747"}).addTo(map);
            map.setView([a,b],16,{animate:false});
        }
    }
    map.on("click", e=>{
        lat.value = e.latlng.lat.toFixed(6);
        lng.value = e.latlng.lng.toFixed(6);
        refresh();
    });
    [lat,lng].forEach(field=>field.addEventListener("change",refresh));
    refresh();
}
