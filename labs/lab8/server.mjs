import { readFileSync } from 'node:fs';
import { createServer } from 'node:http';

const homepage = readFileSync(new URL('./index.html', import.meta.url));
const port = Number(process.env.PORT ?? 3000);

const server = createServer((request, response) => {
  const path = request.url.split('?', 1)[0];
  if (request.method !== 'GET') {
    response.writeHead(405, { Allow: 'GET' }).end();
    return;
  }
  if (path === '/') {
    response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }).end(homepage);
    return;
  }
  if (path === '/health') {
    response.writeHead(200, { 'Content-Type': 'application/json' }).end(JSON.stringify({ status: 'ok' }));
    return;
  }
  response.writeHead(404, { 'Content-Type': 'application/json' }).end(JSON.stringify({ error: 'not found' }));
});

server.listen(port, '0.0.0.0', () => console.log(`Forest Defenders status app listening on port ${port}`));
process.on('SIGTERM', () => server.close());
