import lighthouse from 'lighthouse';
import {chromium} from 'playwright-core';
import fs from 'node:fs';
const browser=await chromium.launch({args:['--remote-debugging-port=9338','--ignore-certificate-errors']});
try {
  const {lhr}=await lighthouse("https://localhost:"+process.argv[2]+"/",{port:9338,logLevel:"error",output:"json",onlyCategories:["performance","accessibility","best-practices","seo"]});
  console.log(lhr.lighthouseVersion,lhr.runtimeError,Object.entries(lhr.categories).map(([k,v])=>[k,v.score]),["first-contentful-paint","largest-contentful-paint","total-blocking-time","cumulative-layout-shift"].map(k=>[k,lhr.audits[k].displayValue]));
  console.log(Object.keys(lhr.audits).filter(k=>lhr.audits[k].score===0).slice(0,20));
  fs.writeFileSync("lighthouse.local.json",JSON.stringify(lhr));
}finally{await browser.close()}