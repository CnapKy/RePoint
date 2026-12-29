const {chromium}=require('playwright-core');
(async()=>{
 let failed=false;
 const browser=await chromium.launch();
 try {
 const p=await browser.newPage({baseURL:"https://localhost:"+(process.argv[2]||7266),ignoreHTTPSErrors:true,reducedMotion:'reduce'});
 p.on("pageerror",err=>(failed=true,console.log("JS",err.message)));
 p.on("response",r=>{if(r.status()>=400 && !r.url().includes('tile.')){failed=true;console.log('HTTP',r.status(),r.url())}});
 for(const route of ['/','/Points','/Guide','/Materials','/Campaigns','/Points/Details/3','/Identity/Account/Login','/Identity/Account/Register','/Home/Sources']){
 await p.goto(route,{waitUntil:"domcontentloaded"});
 await p.waitForTimeout(500);
 console.log(route, await p.title(), await p.locator('.leaflet-container').count());
 for(const width of [1440,320,360,390,430,768,1024,1280,1920,2560]){
 await p.setViewportSize({width,height:900});
 await p.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));
 const bad=await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1 ? [...document.querySelectorAll('body *:not(.leaflet-container *)')].filter(el=>el.getBoundingClientRect().right>innerWidth+1).slice(0,6).map(el=>el.tagName+'.'+el.className):null);
 if(bad){failed=true;console.log(width,bad);}
 }
 await p.setViewportSize({width:1280,height:850});await p.evaluate(require('axe-core').source);
 const issues=await p.evaluate(async()=>(await axe.run(document,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa']}})).violations.map(v=>[v.id,v.nodes.length,v.nodes[0].target.join()]));
 if(issues.length){failed=true;console.log(issues);}
 }
 if(failed) process.exitCode=1;
 }finally{await browser.close()}
})()