const {chromium}=require("playwright-core");
const assert=require("node:assert/strict");
(async()=>{
 const browser=await chromium.launch();
 try {
  const page=await browser.newPage({baseURL:"https://localhost:"+Number(process.argv[2]||7266),
   geolocation:{latitude:42.69,longitude:23.32},permissions:["geolocation"],reducedMotion:"reduce"});
  const errors=[];
  page.on("pageerror",err=>errors.push(err.message));
  page.setDefaultTimeout(7500);
  await page.goto("/");
  await page.locator(".point-search [data-locate]").click();
  await page.waitForSelector(".leaflet-container");
  await page.waitForFunction(()=>document.querySelector("[data-distance]").textContent.includes("км"));
  await page.fill("#point-city","сОфИЯ");
  await page.selectOption("#point-material","3");
  await page.click(".point-search [type=submit]");
  await page.waitForSelector(".leaflet-container");
  assert.equal(await page.locator("[data-point]").count(),21);
  await page.check("[data-book]");
  assert.equal(await page.locator("[data-point]:visible").count(),1);
  await page.reload();
  assert.ok(await page.isChecked("[data-book]"));
  await page.uncheck("[data-book]");
  await page.locator("[data-show]").first().click();
  assert.ok(await page.isVisible(".map-sheet"));
  await page.click("[data-full]");
  await page.keyboard.press("Escape");
  assert.equal(await page.locator(".map-frame.expanded").count(),0);
  await page.click("[data-bounds]");await page.click("[data-reset]");
  await page.setViewportSize({width:360,height:800});
  await page.goto("/Points");
  await page.click("[data-toggle]");
  await page.waitForSelector(".leaflet-container");
  await page.click("[data-toggle]");
  const cdp=await page.context().newCDPSession(page);
  await cdp.send("Browser.setPermission",{permission:{name:"geolocation"},setting:"denied",origin:new URL(page.url()).origin,browserContextId:(await cdp.send("Target.getTargetInfo")).targetInfo.browserContextId});
  await page.reload();
  await page.click(".point-search [data-locate]");
  await page.waitForFunction(()=>document.querySelector("[data-message]").textContent.includes("недостъпно"));
  await page.route("https://tile.openstreetmap.org/**",route=>route.abort());
  await page.setViewportSize({width:1280,height:800});
  await page.goto("/Points");
  await page.waitForSelector(".map-error:visible");
  assert.ok(await page.locator("[data-point]:visible").count());
  await page.goto("/Points?city="+encodeURIComponent("БуРкАн"));
  assert.equal(await page.locator("[data-point]").count(),21);
  await page.goto("/Points/Details/3");
  assert.ok(await page.locator("main .nearby a").count());
  await page.goto("/Guide");
  for (const word of ["Пластмасова бутилка","Батерия","Стара автомобилна гума","Мобилен телефон","Кутия от пица","Стъклен буркан","Електроуред","Стар текстил","непознат предмет"]){
   await page.fill("[data-filter]",word);
   await page.waitForTimeout(300);
   assert.equal(await page.locator(".guide-item:visible").count(),word.startsWith("непознат")?0:1,word);
  }
  for(const code of [403,404,500])assert.equal((await page.goto("/Home/Error/"+code)).status(),code);
  assert.deepEqual(errors,[]);
  console.log("OK map, coordinates, denial, tile fallback, search, guide and error views");
 }finally{await browser.close()}
})()