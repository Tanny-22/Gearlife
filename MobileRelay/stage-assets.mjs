import { mkdir, copyFile } from 'node:fs/promises';

const source = new URL('../Assets/StreamingAssets/MobileController/', import.meta.url);
const target = new URL('./public/', import.meta.url);
await mkdir(target, { recursive: true });
for (const file of ['index.html', 'controller.js', 'relay.js', 'styles.css', 'logo.png', 'Dangrek-Regular.ttf', 'Mitr-Medium.ttf'])
  await copyFile(new URL(file, source), new URL(file, target));
