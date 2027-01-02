const fs=require('fs')
process.chdir(__dirname+'/dist')
let html=fs.readFileSync('../source92.html','utf8'),js=[],css=[]
html=html.replace(/<script defer src="([^"?]+)(?:\?[^"]*)?"><\/script>/g,(_,f)=>{js.push(f);return ''}).replace(/<link rel="stylesheet" href="([^"?]+)(?:\?[^"]*)?">/g,(_,f)=>{css.push(f);return ''})
for(const [files,ext] of [[js,'js'],[css,'css']]){
 const bundle=files.map(f=>'/* '+f+' */\n'+fs.readFileSync(f,'utf8')).join(ext==='js'?'\n;\n':'\n')
 if(ext==='js')new Function(bundle)
 fs.writeFileSync('noir96.'+ext,bundle)
}
console.log(js.length,css.length)
html=html.replace(/<link rel="preload" as="image"[^>]*>/g,'').replace('<title>',`<script>if(!new URLSearchParams(location.search).has('collection')){const img=document.createElement('link');img.rel='preload';img.as='image';img.href=matchMedia('(max-width:760px)').matches?'hero-mobile-v41.webp':'hero-wide-v41.webp';img.fetchPriority='high';document.head.append(img)}</script><link rel="stylesheet" href="noir96.css"><script defer src="noir96.js"></script><title>`)
fs.writeFileSync('index.html',html)

// Optional: SITE_URL=https://example.com node build92.cjs  makes canonical/OG URLs absolute and writes robots.txt + sitemap.xml
if(process.env.SITE_URL){
 const u=process.env.SITE_URL.replace(/\/$/,'')
 let h=fs.readFileSync('index.html','utf8').replace('href="./"',`href="${u}/"`).replace('content="og-image.png"',`content="${u}/og-image.png"`).replace('<meta property="og:type"',`<meta property="og:url" content="${u}/"><meta property="og:type"`)
 fs.writeFileSync('index.html',h)
 fs.writeFileSync('robots.txt',`User-agent: *\nAllow: /\nDisallow: /admin/\nDisallow: /api/\nSitemap: ${u}/sitemap.xml\n`)
 fs.writeFileSync('sitemap.xml',`<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>${u}/</loc></url><url><loc>${u}/?collection=all</loc></url><url><loc>${u}/privacy.html</loc></url></urlset>\n`)
}
