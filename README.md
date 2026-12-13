# Stitch the Sky

HD-2D Pixel-Art Magical Girl Puppeteer Aerial Wire-Action Prototype built in Unity 6 (URP 17).

## Controls
- **Move**: `A` / `D` or `←` / `→`
- **Jump**: `Space` / `W` / `↑`
- **Building Wire Swing (Hold) / ODM Zip (Tap)**: `Mouse Aim + Q`
- **Air / Ground Dash & Perfect Dodge**: `C` or `Shift`
- **Aerial 3-Hit Silk Slash & Projectile Deflect**: `J` or `Left Click`
- **Puppeteer Capture → Throw (Light Enemy) / Approach & Slow-Mo Ricochet (Heavy Enemy)**: `U` or `Right Click`
- **Transform (Before / After)**: `T`
- **Toggle Camera Work / Day-Night / 2.5D**: `O` / `N` / `P`

## WebGL Deployment (Vercel)
The compiled WebGL build lives in `WebGLBuild/` with `WebGLBuild/vercel.json` configured for native Gzip streaming headers (`Content-Encoding: gzip`, `application/wasm`).
Vercel serves `WebGLBuild` as the project Root Directory automatically on every push to `main`.
