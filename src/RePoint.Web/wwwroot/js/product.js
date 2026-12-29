const menu = document.querySelector(".menu-button");
const links = document.getElementById("primary");
menu.hidden = false;
function toggleMenu(open) {
    menu.setAttribute("aria-expanded",String(open));
    links.classList.toggle("visible",open);
}
menu.onclick = () => toggleMenu(!links.classList.contains("visible"));
document.addEventListener("keydown",event=>{
    if(event.key==="Escape" && links.classList.contains("visible")) {toggleMenu(false); menu.focus();}
});
document.addEventListener("click",event=>{
    if (!menu.contains(event.target) && !links.contains(event.target)) toggleMenu(false);
});
const passwordField = document.querySelector("#Input_Password[autocomplete='new-password']");
if(passwordField){
    const meter = document.createElement("meter");
    meter.max=5;
    meter.setAttribute("aria-label","Изпълнени изисквания за паролата");
    document.querySelector("#password-hint").after(meter);
    passwordField.addEventListener("input",()=>{
        const s=passwordField.value;
        meter.value=[s.length>=10,/[A-Z]/.test(s),/[a-z]/.test(s),/[0-9]/.test(s),/[^A-Za-z0-9]/.test(s)].filter(Boolean).length;
    });
}
document.querySelectorAll("[data-filter]").forEach(input=>{
    let timer;
    input.addEventListener("input",()=>{
        clearTimeout(timer);
        timer=setTimeout(()=>{
            const query=input.value.toLocaleLowerCase("bg").trim();
            const items=[...document.querySelectorAll(input.dataset.filter)];
            items.forEach(el=>{
                const period=document.getElementById("period")?.value;
                const day=document.getElementById("day")?.value;
                el.hidden=!(el.textContent+" "+(el.dataset.tags||"")).toLocaleLowerCase("bg").includes(query)
                    || Boolean(period && period!==el.dataset.period) || Boolean(day && (day<el.dataset.start||day>el.dataset.end));
            });
            const status=document.getElementById(input.getAttribute("aria-describedby"));
            if(status) status.textContent=items.some(el=>!el.hidden)?"":"Няма съвпадения. Опитай с друга дума.";
        },160);
    });
});
const confirmDialog = document.createElement("dialog");
confirmDialog.innerHTML='<form method="dialog"><h2>Потвърди действието</h2><p></p><div class="form-actions"><button class="btn btn-secondary" value="back">Назад</button><button class="btn" value="yes">Потвърди</button></div></form>';
document.body.append(confirmDialog);
document.querySelectorAll("form[data-confirm]").forEach(form=>{
    form.addEventListener("submit",event=>{
        event.preventDefault();
        confirmDialog.querySelector("p").textContent=form.dataset.confirm;
        confirmDialog.returnValue="";
        confirmDialog.onclose=()=>{if(confirmDialog.returnValue==="yes") HTMLFormElement.prototype.submit.call(form);};
        confirmDialog.showModal();
    });
});

const eventsList = document.querySelector(".campaign-cards");
if(eventsList) {
    ["period","day"].forEach(id=>document.getElementById(id).onchange=()=>
        document.querySelector("[data-filter]").dispatchEvent(new Event("input")));
    const order=document.getElementById("order");
    order.onclick=()=>{
        [...eventsList.children].reverse().forEach(item=>eventsList.append(item));
        order.textContent=order.textContent.startsWith("Най-ранни")?"Най-нови първо":"Най-ранни първо";
    };
}
