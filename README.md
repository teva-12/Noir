# RΛZZMN | Release 97

This is a static storefront. Orders are handed off to WhatsApp. An optional .NET backend in `backend/` (see `backend/README.md`) adds live stock, saved orders and an admin page; without it the storefront works exactly as before.

## Preview
From the extracted folder run:

    python3 -m http.server 8080 --bind 127.0.0.1 --directory dist

Open http://127.0.0.1:8080/ in your browser. No build is needed for the first preview.

## Edit and rebuild
Edit source92.html and the individual CSS and JS files referenced there under dist/. Keep those files in place. Run:

    node build92.cjs

No npm installation is required. This regenerates dist/index.html, dist/noir96.css and dist/noir96.js. Direct edits to those outputs will be overwritten. File suffixes reflect component revisions, not the site release.

- dist/shop-v87.js — catalog, prices, stock and shopping bag
- dist/care84.js — checkout and customer care
- dist/structure88.js and dist/noir87.glb — interactive wallet
- dist/photos/ and dist/fonts/ — product images and typefaces

## Deploy
Serve the contents of dist/ at the site root. The .openai/hosting.json file identifies the original hosting project and is not needed for other static hosts.
