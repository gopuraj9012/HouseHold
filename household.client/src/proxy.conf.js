const { env } = require('process');

// Forwards API calls from `ng serve` to the ASP.NET Core server.
const target = env.ASPNETCORE_HTTPS_PORT
  ? `https://localhost:${env.ASPNETCORE_HTTPS_PORT}`
  : env.ASPNETCORE_URLS
    ? env.ASPNETCORE_URLS.split(';')[0]
    : 'http://localhost:5050';

module.exports = [
  {
    context: ['/api', '/health', '/hubs', '/openapi'],
    target,
    secure: false,
    ws: true,
  },
];
