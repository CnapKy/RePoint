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
            dot = L.marker([a,b],{draggable:true,alt:"Премести маркера на пункта",
                icon:L.icon({iconUrl:"/images/repoint.png",iconSize:[40,40],iconAnchor:[20,40]})}).addTo(map);
            dot.on("dragend",()=>{
                const position=dot.getLatLng();
                lat.value=position.lat.toFixed(6);
                lng.value=position.lng.toFixed(6);
            });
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
