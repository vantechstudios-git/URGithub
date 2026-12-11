import http from 'node:http';

const PORT = Number(process.env.PORT) || 3000;

const html = `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Circle Royale — C# Scripts Workspace</title>
  <style>
    body {
      margin: 0;
      min-height: 100vh;
      display: grid;
      place-items: center;
      font-family: system-ui, -apple-system, sans-serif;
      background: #0f1115;
      color: #e6e8ec;
    }
    main {
      padding: 1.5rem 2rem;
      border: 1px solid #262a33;
      border-radius: 10px;
      background: #161920;
      max-width: 420px;
    }
    h1 { font-size: 1.1rem; margin: 0 0 0.5rem; }
    p { font-size: 0.9rem; margin: 0; color: #9aa1ae; line-height: 1.45; }
    code { color: #c7d2fe; }
  </style>
</head>
<body>
  <main>
    <h1>C# Scripts Workspace</h1>
    <p>Minimal dev server active on port ${PORT}. Edit files under <code>/Scripts</code>.</p>
  </main>
</body>
</html>`;

const server = http.createServer((_req, res) => {
  res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
  res.end(html);
});

server.listen(PORT, '0.0.0.0', () => {
  console.log(`Minimal dev server listening on http://0.0.0.0:${PORT}`);
});
