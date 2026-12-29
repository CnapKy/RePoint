// Isolated LocalDB only. The test creates persistent, synthetic data.
const {chromium}=require("playwright-core");
const {execFileSync}=require("node:child_process");
const assert=require("node:assert/strict");
const crypto=require("node:crypto");
if(process.env.REPOINT_ISOLATED_QA!=="RePointProductQA")throw Error("Use a dedicated RePointProductQA database and local QA instance");
const baseURL="https://localhost:"+Number(process.argv[2]||7266);
const key=crypto.randomUUID().slice(0,8);
const pass=crypto.randomBytes(24).toString("base64")+"aA9!";
const email=role=>role+key+"@example.test";
const query=sql=>execFileSync("sqlcmd",["-b","-h","-1","-W","-S","(localdb)\\MSSQLLocalDB","-d","RePointProductQA","-Q","SET NOCOUNT ON; "+sql],{encoding:"utf8"}).trim();
(async()=>{
 const browser=await chromium.launch();
 const errors=[];
 try{
 async function page(){
  const p=await browser.newPage({baseURL,ignoreHTTPSErrors:true,locale:"bg-BG",reducedMotion:"reduce"});
  p.setDefaultTimeout(9000);
  p.on("pageerror",err=>errors.push(err.message));
  p.on("response",r=>{if(r.status()>=500 && !r.url().includes('tile.'))errors.push(r.status()+" "+r.url())});
  return p;
 }
 async function go(p,path,status=200){
  const r=await p.goto(path,{waitUntil:"domcontentloaded"});
  assert.equal(r.status(),status,path+" "+r.status());
 }
 async function submit(p,selector,confirm=false){
  if(confirm)await p.locator(selector).first().click();
  await Promise.all([p.waitForNavigation({waitUntil:"domcontentloaded"}),p.locator(confirm?'dialog [value="yes"]':selector).first().click()]);
 }
 async function sign(role,register){
  const p=await page();
  await go(p,"/Identity/Account/"+(register?"Register":"Login"));
  await p.fill("#Input_Email",email(role));
  await p.fill("#Input_Password",pass);
  if(register)await p.fill("#Input_ConfirmPassword",pass);
  await submit(p,"main form button[type=submit]");
  assert.ok(!p.url().includes("Identity/Account/"+(register?"Register":"Login")),role);
  return p;
 }
 async function capture(p,path){
  const data=await p.locator(path).first().evaluate(f=>Object.fromEntries(new FormData(f)));
  return (url,extra={})=>p.request.post(url,{form:{...data,...extra},maxRedirects:0});
 }
 const user=await sign("user",true);
 for(const role of ["admin","operator","organizer"])await (await sign(role,true)).close();
 query("INSERT INTO AspNetUserRoles(UserId,RoleId) SELECT Id,'repoint-role-administrator' FROM AspNetUsers WHERE Email='"+email("admin")+"'");
 const admin=await sign("admin",false);
 await go(user,"/Manage",403);
 await go(user,"/Desk/Queue",403);
 await go(user,"/Desk/Export?all=true",403);
 assert.equal((await user.request.post("/Desk/Favorite/1")).status(),400);
 console.log("Registration, login, restricted routes and antiforgery OK");
 await go(admin,"/Manage");
 for(const role of ["Operator","Organizer"]){
  await admin.fill("[name=email]",email(role.toLowerCase()));
  await admin.selectOption("[name=role]",role);
  await submit(admin,'form[action*="/Role"] button',true);
  assert.match(await admin.innerText("main"),/Промяната е записана/);
 }
 const op=await sign("operator",false),org=await sign("organizer",false);
 await go(op,"/Manage",403); await go(org,"/Desk/Queue",403);
 await go(admin,"/Guide");
 assert.ok(await admin.locator('form[action*="Rule"]').count()>=8);
 await go(admin,"/Manage/Point/1");
 await admin.selectOption("#OperatorId",{label:email("operator")});
 await submit(admin,".editor button.btn",true);
 assert.match(await admin.innerText("main"),/Промяната е записана/);
 console.log("Role grants, operator assignment OK");
 await go(user,"/Requests/Create?pointId=3",404);
 await go(user,"/Requests/Create?pointId=1&materialId=1");
 const post=await capture(user,"form.request-form");
 const create="/Requests/Create";
 assert.equal((await post(create,{EstimatedKg:"501"})).status(),200);
 const replies=await Promise.all([1,2].map(()=>post(create,{EstimatedKg:"2,3",Note:key})));
 assert.deepEqual(replies.map(r=>r.status()),[302,302]);
 const id=query("select Id from HandoverRequests where Note='"+key+"'");
 assert.match(id,/^\d+$/);
 await go(org,"/Desk");
 const foreign=await capture(org,"form[action*='Logout']");
 await foreign("/Desk/Cancel/"+id);
 await go(op,"/Desk/Queue");
 const target='form[action$="/Confirm/'+id+'"]';
 const confirm=await capture(op,target);
 await confirm("/Desk/Confirm/"+id,{actual:"0"});
 assert.equal(query("select Status from HandoverRequests where Id="+id),"Submitted");
 await op.fill(target+" input[name=actual]","1,125");
 await submit(op,target+" button",true);
 await confirm("/Desk/Confirm/"+id,{actual:"10"});
 assert.equal(query("select ActualKg from ConfirmedDeliveries where HandoverRequestId="+id),"1.125");
 await go(user,"/Desk");
 assert.match(await (await user.request.get("/Desk/Export")).text(),/1,125/);
 await go(user,"/Requests/Create?pointId=1&materialId=1");
 await user.fill("#EstimatedKg","3");
 await submit(user,".request-submit button");
 await submit(user,'form[action*="/Cancel"] button',true);
 assert.ok(await user.locator('[data-status="Cancelled"]').count());
 console.log("Double submission, foreign cancellation, invalid weight, confirmation, replay, CSV and owner cancellation OK");
 await go(user,"/Points/Details/3");
 await submit(user,'form[action*="Favorite"] button');
 assert.ok(await user.locator('main a[href*="/Points/Details/3"]').count());
 await go(user,"/Points/Details/3");
 await user.locator("main details").filter({hasText:"Съобщи"}).locator("summary").click();
 await user.fill("textarea",key);
 await submit(user,'form[action*="Report"] button');
 await go(admin,"/Manage?days=30");
 const issue=admin.locator('form[action*="Resolve"]').filter({hasText:key});
 await issue.locator("button").click();
 await submit(admin,'dialog [value="yes"]');
 assert.equal(await issue.count(),0);
 await go(org,"/Manage/Event");
 const title="Демо инициатива "+key;
 await org.fill("[name=title]",title);
 await org.fill("textarea[name=description]","Тестово събитие в изолирана база.");
 await org.selectOption("[name=point]","3");
 const day=new Date(Date.now()+86400000).toISOString().slice(0,10);
 await org.fill("[name=start]",day+"T10:00"); await org.fill("[name=end]",day+"T11:00");
 await submit(org,".editor button.btn",true);
 await go(user,"/Campaigns");
 const card=user.locator("article").filter({hasText:title});
 const link=await card.locator('[href*="Calendar"]').getAttribute("href");
 assert.match(await (await user.request.get(link)).text(),/BEGIN:VEVENT/);
 await card.locator("button").click();
 await submit(user,'dialog [value="yes"]');
 assert.ok((await user.innerText("main")).includes(title));
 for (const [p,path] of [[user,"/Desk"],[user,"/Requests"],[user,"/Requests/Create"],[op,"/Desk/Queue"],[admin,"/Manage"],[admin,"/Manage/Point/1"],[org,"/Manage/Event"],[user,"/Identity/Account/Manage/Profile"]]){
  await go(p,path);
  for(const width of [320,360,390,430,768,1024,1280,1440,1920,2560]){
    await p.setViewportSize({width,height:810});
    const excess=await p.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
    if(excess>1)errors.push(["Overflow",path,width,excess]);
  }
  await p.setViewportSize({width:1280,height:850});
  await p.evaluate(require("axe-core").source);
  const violations=await p.evaluate(async()=>(await axe.run(document,{runOnly:{type:"tag",values:["wcag2a","wcag2aa","wcag21a","wcag21aa","wcag22aa"]}})).violations.map(v=>[v.id,v.nodes[0].target.join()]));
  if(violations.length)errors.push([path,violations]);
 }
 console.log("Favorites, report and resolution, organizer campaign, iCalendar, participation OK");
 assert.deepEqual(errors,[]);
 }finally{await browser.close()}
})().catch(err=>{console.error(err.message.split('Call log')[0],err.stack.split('\n').filter(l=>l.includes('flow.cjs')));process.exitCode=1});
