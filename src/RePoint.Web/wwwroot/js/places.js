(() => {
    document.querySelectorAll("[data-schedule]").forEach(node=>{
        const state=openNow(node.dataset.schedule);
        if(state!==null) node.textContent=state?" · Отворено сега":" · Затворено";
    });
    const root = document.querySelector("[data-explorer]");
    if (!root) return;
    const find = key => root.querySelector("[data-" + key + "]");
    const list = find("results");
    const rows = [...list.querySelectorAll("[data-point]")];
    const compact = root.classList.contains("compact");
    const message = find("message");
    const tools = find("tools");
    const box = find("map");
    const frame = box.parentElement;
    const reduced = matchMedia("(prefers-reduced-motion: reduce)").matches;
    const markers = new Map();
    const located = rows.filter(r => r.dataset.lat && r.dataset.lng);
    let map, group, bounds, origin, fetching = false;
    const coords = row => [Number(row.dataset.lat), Number(row.dataset.lng)];
    const sort = find("sort"), book = find("book"), opened = find("open"), radius = find("radius");
    const extras = [...root.querySelectorAll("[data-extra]")];
    const toggle = find("toggle");
    const overlay = document.createElement("section");
    overlay.className = "map-sheet";
    overlay.hidden = true;
    frame.append(overlay);

    function show(row) {
        const marker = markers.get(row);
        if (!marker) return;
        root.classList.add("show-map");
        root.classList.remove("grid-mode");
        if (toggle) toggle.textContent = "Списък";
        map.invalidateSize();
        map.setView(marker.getLatLng(), Math.max(16, map.getZoom()), {animate: !reduced});
        const link = document.createElement("a");
        link.href = row.href || row.querySelector("a")?.href || location.href;
        link.textContent = row.dataset.name;
        const directions = document.createElement("a");
        directions.href = "https://www.google.com/maps/dir/?api=1&destination=" + coords(row).join(",");
        directions.textContent = "Навигация";
        directions.rel = "noreferrer";
        const close = document.createElement("button");
        close.type = "button";
        close.textContent = "Затвори";
        close.onclick = () => { overlay.hidden = true; marker.getElement()?.focus(); };
        overlay.replaceChildren(link, directions, close);
        overlay.hidden = false;
        rows.forEach(r => r.classList.toggle("selected", r === row));
        if (tools && matchMedia("(min-width: 901px)").matches)
            list.scrollTop = row.offsetTop - list.offsetTop;
        if (tools && matchMedia("(max-width: 900px)").matches) frame.scrollIntoView({block:"center"});
    }

    let pending;
    function loadMap() {
        if (window.L?.markerClusterGroup) return Promise.resolve();
        const script = file => new Promise((resolve,reject) => {
            const tag=document.createElement("script");
            tag.src="/vendor/leaflet/"+file+".js";
            tag.onload=resolve;
            tag.onerror=reject;
            document.head.append(tag);
        });
        return pending ??= script("leaflet").then(()=>script("leaflet.markercluster")).catch(()=>{
            frame.querySelector(".map-error").hidden=false;
        });
    }
    function initialize() {
        if (map || !window.L || !L.markerClusterGroup || !located.length) return;
        map = L.map(box, {scrollWheelZoom:false, zoomAnimation:!reduced, fadeAnimation:!reduced});
        const tiles = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom:19, attribution:'&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        });
        let success = false;
        tiles.on("tileload", () => { success = true; frame.querySelector(".map-error").hidden = true; });
        tiles.on("tileerror", () => { if (!success) frame.querySelector(".map-error").hidden = false; });
        tiles.addTo(map);
        group = L.markerClusterGroup({animate:!reduced, maxClusterRadius:38,
            iconCreateFunction: cluster => L.divIcon({className:"cluster", html:String(cluster.getChildCount()), iconSize:[38,38]})});
        located.forEach(row => {
            const marker = L.marker(coords(row), {title:row.dataset.name, alt:row.dataset.name,
                icon:L.icon({iconUrl:"/images/repoint.png",iconSize:[40,40],iconAnchor:[20,40]})});
            marker.on("click", () => show(row));
            markers.set(row, marker);
            const action = row.querySelector("[data-show]");
            if (action) { action.hidden = false; action.onclick = () => show(row); }
        });
        map.fitBounds(located.map(coords),{maxZoom:16,padding:[30,30]});
        group.addTo(map);
        find("full").hidden = false;
        find("full").onclick = () => {
            frame.classList.toggle("expanded");
            find("full").setAttribute("aria-label",frame.classList.contains("expanded")?"Изход от цял екран":"Цял екран");
            map.invalidateSize();
        };
        document.addEventListener("keydown", e => {
            if (e.key === "Escape") { overlay.hidden = true; frame.classList.remove("expanded"); map.invalidateSize(); }
        });
        if (tools) {
            find("bounds").hidden = find("reset").hidden = false;
            find("bounds").onclick = () => { bounds = map.getBounds(); render(); };
            find("reset").onclick = () => { bounds = null; render(); map.fitBounds(located.map(coords),{maxZoom:16}); };
        }
        new ResizeObserver(() => map.invalidateSize()).observe(box);
        render();
    }

    function openNow(hours) {
        const match = /^Пон–(Пет|Съб|Нед) (\d\d):(\d\d)–(\d\d):(\d\d)$/.exec(hours);
        if (!match) return null;
        const clock = new Intl.DateTimeFormat("en-GB",{timeZone:"Europe/Sofia", weekday:"short",hour:"2-digit",minute:"2-digit",hourCycle:"h23"});
        const parts = Object.fromEntries(clock.formatToParts(new Date()).map(x=>[x.type,x.value]));
        const day = ["Mon","Tue","Wed","Thu","Fri","Sat","Sun"].indexOf(parts.weekday);
        const t = Number(parts.hour)*60+Number(parts.minute);
        return day <= {Пет:4,Съб:5,Нед:6}[match[1]] && t >= +match[2]*60 + +match[3] && t < +match[4]*60 + +match[5];
    }

    function render() {
        overlay.hidden = true;
        const types = extras.filter(el => el.checked).map(el=>el.value);
        const filtered = rows.filter(row => {
            const data = row.dataset;
            row.hidden = Boolean((bounds && (!data.lat || !bounds.contains(coords(row)))) ||
                (book?.checked && data.bookable !== "yes") || (opened?.checked && !openNow(data.hours)) ||
                (radius?.value && origin && !(row.distance <= Number(radius.value))) ||
                types.some(id => !data.types.split(",").includes(id)));
            return !row.hidden;
        });
        const order = sort?.value || "near";
        if (origin && order === "near") filtered.sort((a,b)=>(a.distance ?? Infinity)-(b.distance ?? Infinity));
        if (order === "asc" || order === "desc")
            filtered.sort((a,b)=>a.dataset.name.localeCompare(b.dataset.name,"bg",{numeric:true})*(order==="desc"?-1:1));
        if (order === "hours") filtered.sort((a,b)=>Number(openNow(b.dataset.hours) ?? -1)-Number(openNow(a.dataset.hours) ?? -1));
        if (order === "new") filtered.sort((a,b)=>b.dataset.point-a.dataset.point);
        rows.forEach(row=>list.append(row));
        filtered.forEach((row,i)=>{list.append(row); if(compact) row.hidden = i>=3;});
        const pins = filtered.filter(r=>markers.has(r)).map(r=>markers.get(r));
        if (map) { group.clearLayers(); group.addLayers(pins); }
        if (tools) {
            document.querySelector("#point-results").textContent = filtered.length === 1 ? "1 намерен пункт" : filtered.length + " намерени пункта";
            message.textContent = !filtered.length ? "Промени филтрите или върни всички райони." :
                (origin ? "Разстояния по права линия. " : "") + (opened.checked ? "Само обекти с известен график." :
                "На картата се показват само обекти с координати.");
        }
    }

    async function locate() {
        if (fetching) return;
        if (compact) root.scrollIntoView({block:"center"});
        function failure() {
            fetching = false;
            if (radius) radius.value = "";
            if (sort?.value === "near") sort.value = "default";
            render();
            message.textContent = "Местоположението е недостъпно. Потърси ръчно по град или адрес.";
        }
        fetching = true;
        await loadMap();
        if (!navigator.geolocation || !window.L || !located.length) return failure();
        message.textContent = "Определяме разстоянието…";
        navigator.geolocation.getCurrentPosition(pos=>{
            fetching = false;
            origin = L.latLng(pos.coords.latitude,pos.coords.longitude);
            located.forEach(row=>{
                row.distance=origin.distanceTo(coords(row))/1000;
                row.querySelector("[data-distance]").textContent=row.distance.toLocaleString("bg-BG",{maximumFractionDigits:2})+" км";
            });
            if (sort) sort.value="near";
            bounds = null;
            initialize();
            render();
            message.textContent = "Разстояния по права линия от твоето местоположение.";
            const nearest = list.querySelector("[data-lat]:not([hidden]):not([data-lat=''])");
            if (nearest && map) map.setView(coords(nearest),15,{animate:!reduced});
        },failure,{timeout:8500,maximumAge:60000});
    }
    document.querySelectorAll("[data-locate]").forEach(b=>{b.hidden=false;b.onclick=locate;});
    if (!located.length) document.querySelectorAll("[data-locate]").forEach(b=>b.hidden=true);
    if (tools) {
        tools.hidden=false;
        const url=new URL(location.href);
        book.checked=url.searchParams.has("book");
        opened.checked=url.searchParams.has("now");
        extras.forEach(e=>e.checked=url.searchParams.getAll("also").includes(e.value));
        if(["asc","desc","new","hours"].includes(url.searchParams.get("sort"))) sort.value=url.searchParams.get("sort");
        tools.onchange=()=>{
            if ((sort.value==="near"||radius.value)&&!origin) locate();
            ["book","now","also","sort"].forEach(k=>url.searchParams.delete(k));
            if(book.checked) url.searchParams.set("book","1");
            if(opened.checked) url.searchParams.set("now","1");
            if(sort.value!=="near") url.searchParams.set("sort",sort.value);
            extras.filter(e=>e.checked).forEach(e=>url.searchParams.append("also",e.value));
            history.replaceState(null,"",url);
            render();
        };
        toggle.onclick=()=>{
            root.classList.remove("grid-mode");
            find("grid").textContent="Мрежа";
            const showing=root.classList.toggle("show-map");
            toggle.textContent=showing?"Списък":"Карта";
            initialize();
            map?.invalidateSize();
        };
        find("grid").onclick=()=>{
            root.classList.remove("show-map");
            toggle.textContent="Карта";
            root.classList.toggle("grid-mode");
            find("grid").textContent=root.classList.contains("grid-mode")?"Списък":"Мрежа";
        };
        render();
    }
    if (!located.length || (!compact && !window.L?.markerClusterGroup)) {
        frame.hidden = true;
        if (toggle) toggle.hidden=true;
        root.classList.add("grid-mode");
        return;
    }
    const observer = new IntersectionObserver(entries=>{
        if(entries.some(entry=>entry.isIntersecting)){loadMap().then(initialize);observer.disconnect();}
    });
    observer.observe(box);
})();
