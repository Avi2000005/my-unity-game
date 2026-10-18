const http = require('http');

const req = http.request({
  hostname: '127.0.0.1',
  port: 7800,
  path: '/tools/get_scene_hierarchy',
  method: 'POST',
  headers: { 'Content-Type': 'application/json' }
}, (res) => {
  let data = '';
  res.on('data', chunk => data += chunk);
  res.on('end', () => {
    try {
      const json = JSON.parse(data);
      console.log("ROOTS:", json.result.rootObjects.map(o => o.name));
      const ari = json.result.rootObjects.find(o => o.name === 'Ari');
      console.log("ARI COMPONENTS:", ari ? ari.components : "ARI NOT FOUND");
      const mono = json.result.rootObjects.find(o => o.name === 'Mono');
      console.log("MONO COMPONENTS:", mono ? mono.components : "MONO NOT FOUND");
      const term = json.result.rootObjects.find(o => o.name === 'TERMINAL_SUBGAME_SYSTEM');
      console.log("TERMINAL COMPONENTS:", term ? term.components : "TERMINAL NOT FOUND");
      const stage = json.result.rootObjects.find(o => o.name === 'MINIGAME_ISOLATED_STAGE');
      console.log("STAGE COMPONENTS:", stage ? stage.components : "STAGE NOT FOUND");
    } catch (e) {
      console.error(e);
    }
  });
});

req.write('{}');
req.end();
