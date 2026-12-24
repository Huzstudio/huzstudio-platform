import { createServer } from 'node:http';

const issuer = 'http://127.0.0.1:5081/';
const metadata = {
  issuer,
  authorization_endpoint: `${issuer}connect/authorize`,
  token_endpoint: `${issuer}connect/token`,
  jwks_uri: `${issuer}.well-known/jwks`,
  response_types_supported: ['code'],
  grant_types_supported: ['authorization_code'],
  subject_types_supported: ['public'],
  id_token_signing_alg_values_supported: ['RS256'],
  code_challenge_methods_supported: ['S256'],
  token_endpoint_auth_methods_supported: ['none'],
};

createServer((request, response) => {
  if (request.method === 'GET' && request.url === '/.well-known/openid-configuration') {
    response.writeHead(200, {
      'Cache-Control': 'no-store',
      'Content-Type': 'application/json',
    });
    response.end(JSON.stringify(metadata));
    return;
  }
  if (request.method === 'POST' && request.url === '/auth/v1/sessions') {
    response.writeHead(400, { 'Content-Type': 'application/problem+json' });
    response.end('{}');
    return;
  }
  if (request.method === 'GET' && request.url === '/auth/v1/profile') {
    response.writeHead(401, { 'Content-Type': 'application/problem+json' });
    response.end('{}');
    return;
  }
  response.writeHead(404, { 'Content-Type': 'application/json' });
  response.end('{}');
}).listen(5081, '127.0.0.1');
